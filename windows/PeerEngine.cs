using System.Net;
using System.Net.Security;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Collections.Concurrent;

namespace LanMessenger;

public sealed partial class PeerEngine : IDisposable
{
    public const int DiscoveryPort=43871, MessagePort=43872;
    public const int TrustedAutoAnswerVoice=1,TrustedAutoAnswerVideo=2,TrustedRemoteCamera=4,TrustedRemoteSpeaker=8;
    public sealed record Peer(string Id,string Name,string Host,int Port,long Seen,string Fingerprint="",string Verified="",string PublicKey="",string SentAvatarHash="",string ReceivedAvatarHash="") { public bool Online=>Now-Seen<12000; public bool Trusted=>Fingerprint.Length>0&&Fingerprint==Verified; public bool KeyChanged=>Verified.Length>0&&Fingerprint!=Verified; public string Security=>KeyChanged?"KEY CHANGED":Trusted?"Verified":"Verify device"; }
    public sealed record Message(string Id,string From,string To,string Text,long Time,string Status,string GroupId="",string FileName="",long FileSize=0,string FileHash="",string Signature="",bool TtlEligible=false);
    const long GroupTtlMs=168L*3600*1000;
    readonly object gate=new();
    readonly string file;
    readonly SecureIdentity identity;
    readonly IStorageProtector protector;
    static readonly byte[] StorageMagic=Encoding.ASCII.GetBytes("LMSEC3\n");
    Dictionary<string,Peer> peers=[];
    Dictionary<string,(string Fingerprint,int Mask)> trustedCallGrants=[];
    List<Message> messages=[];
    CancellationTokenSource stop=new();
    readonly object networkGate=new();
    readonly HashSet<TcpClient> activeClients=[];
    // Call sockets are long-lived (the lifetime of a call), unlike the ordinary short-transaction
    // sockets in `activeClients` above -- tracked separately so GoOffline() still tears them
    // down, but the ordinary `inbound` semaphore budget is never held by one for a call's whole
    // duration. (The rest of the call feature lives in PeerEngine.Calls.cs; this field stays here
    // because PeerEngine.cs alone is also compiled standalone by tests/CsharpHarness.)
    readonly HashSet<TcpClient> activeCallClients=[];
    readonly HashSet<TcpListener> temporaryListeners=[];
    bool disposed;
    readonly ConcurrentDictionary<string,long> sending=new();
    long generation;
    readonly AsyncLocal<long> workerSession=new();
    readonly SemaphoreSlim inbound=new(12);
    TcpListener? listener; UdpClient? udp;
    IPAddress bind=IPAddress.Any;int port=MessagePort,discoveryPort=DiscoveryPort;
    public string Id {get;private set;}="";
    public string Name {get;private set;}="";
    volatile bool running;
    volatile string networkState="Offline";
    public bool Running {get=>running;private set=>running=value;}
    public string NetworkState {get=>networkState;private set=>networkState=value;}
    public string LastConnectionError {get;private set;}="";
    public string LastCallVideoProbeStatus { get; private set; } = "not attempted";
    public event Action? Changed;
    public event Action<Message>? Received;
    // Fired when a contact remotely revokes our verification of them, because we previously
    // deleted them and they've told us so (the FORGET notice). Carries their peer id.
    public event Action<string>? Forgotten;
    // (messageId, bytesTransferred, totalBytes) — fired while streaming an attachment over the
    // network, in either direction. Purely informational/UI, never persisted.
    public event Action<string,long,long>? TransferProgress;
    // Fired synchronously (after the network lock is released) when GoOffline tears down
    // networking, so the call controller can end any active call the same way Android's
    // CallController.onOffline() does -- a call's native sockets must not outlive Offline.
    public event Action? CallEngineOffline;
    readonly ConcurrentDictionary<string,int> lastReportedPercent=new();
    // Throttled to at most ~101 events per transfer regardless of chunk count/size.
    void ReportProgress(string messageId,long done,long total)
    {
        if(total<=0)return;var pct=(int)(done*100/total);
        if(lastReportedPercent.TryGetValue(messageId,out var last)&&pct==last&&done<total)return;
        lastReportedPercent[messageId]=pct;
        try{TransferProgress?.Invoke(messageId,done,total);}catch{}
        if(done>=total)lastReportedPercent.TryRemove(messageId,out _);
    }
    static readonly TimeSpan ChunkTimeout=TimeSpan.FromSeconds(45);
    public static long Now=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public PeerEngine(string directory,string defaultName,IStorageProtector? storageProtector=null)
    {
        protector=storageProtector??new WindowsProtector();Directory.CreateDirectory(directory);file=Path.Combine(directory,"state.txt");
        if(File.Exists(file)||File.Exists(file+".bak")){try{Load(file);}catch{try{Load(file+".bak");}catch{throw new IOException("Saved data could not be read. Keep the data folder for recovery.");}}}
        else{Id=Guid.NewGuid().ToString();Name=CleanName(defaultName);}
        identity=new SecureIdentity(directory,Id,protector);
        PurgeExpired();fromEarlierRun.UnionWith(messages.Where(m=>m.From==Id&&m.Status=="Queued").Select(m=>m.Id));
        ReconcileVoiceDrafts();
        ReconcileFolderSources();ReconcileDeletedTransfers();
        // Two encrypted saves replace the legacy plaintext primary and backup without losing data.
        Save();Save();
    }
    static string Enc(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
    static string Dec(string s)=>Encoding.UTF8.GetString(Convert.FromBase64String(s));
    static bool Uuid(string s)=>Guid.TryParseExact(s,"D",out _);
    static string CleanName(string s){s=s.Trim();return s.Length==0?"My device":s[..Math.Min(s.Length,30)];}
    public Peer[] Peers {get{lock(gate)return peers.Values.ToArray();}}
    public Message[] Messages(string peer){lock(gate){var list=messages.Where(m=>m.GroupId.Length>0?m.GroupId==peer:m.From==peer||m.To==peer);return list.GroupBy(m=>(m.From,m.Id)).Select(g=>{var m=g.First();if(m.From!=Id||m.GroupId.Length==0)return m;
        int total=g.Count(),seen=g.Count(x=>x.Status=="Seen"),delivered=g.Count(x=>x.Status=="Seen"||x.Status=="Delivered");
        return m with{Status=seen==total?"Seen":delivered==total?"Delivered":$"Queued ({delivered}/{total} delivered)"};}).ToArray();}}
    public int Pending {get{lock(gate)return messages.Count(m=>m.Status=="Queued");}}
    public sealed record MessagePage(int TotalCount,Message[] Items);
    sealed record CachedMessagePage(int Limit,MessagePage Page,long Stamp);
    readonly Dictionary<string,CachedMessagePage> messagePages=[];
    long messagePageStamp;
    long messagePageGeneration;
    void InvalidateMessagePages(){messagePages.Clear();messagePageGeneration++;}
    // Cache only three bounded pages, never another unbounded copy of history.
    // A miss scans first-occurrence order and aggregates every recipient of a
    // selected outgoing group message, matching Messages() exactly.
    public MessagePage RecentMessages(string conversation,int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        Message[] source;long generation;
        lock(gate){
            if(messagePages.TryGetValue(conversation,out var cached)&&cached.Limit==limit){messagePages[conversation]=cached with{Stamp=++messagePageStamp};return new(cached.Page.TotalCount,(Message[])cached.Page.Items.Clone());}
            source=messages.ToArray();generation=messagePageGeneration;
        }
            var seen=new HashSet<(string From,string Id)>();
            var order=new Queue<(string From,string Id)>();
            var selected=new Dictionary<(string From,string Id),(Message First,int Total,int Delivered,int Seen)>();
            foreach(var m in source){
                if(!(m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation||m.To==conversation))continue;
                var key=(m.From,m.Id);
                if(seen.Add(key)&&limit>0){if(order.Count==limit)selected.Remove(order.Dequeue());order.Enqueue(key);selected[key]=(m,0,0,0);}
                if(selected.TryGetValue(key,out var item))selected[key]=(item.First,item.Total+1,item.Delivered+(m.Status is "Seen" or "Delivered"?1:0),item.Seen+(m.Status=="Seen"?1:0));
            }
            var items=order.Select(key=>{var x=selected[key];return x.First.From==Id&&x.First.GroupId.Length>0?x.First with{Status=x.Seen==x.Total?"Seen":x.Delivered==x.Total?"Delivered":$"Queued ({x.Delivered}/{x.Total} delivered)"}:x.First;}).ToArray();
            var page=new MessagePage(seen.Count,items);
            lock(gate)if(limit<=600&&generation==messagePageGeneration){if(messagePages.Count>=3&&!messagePages.ContainsKey(conversation))messagePages.Remove(messagePages.MinBy(kv=>kv.Value.Stamp).Key);messagePages[conversation]=new(limit,page,++messagePageStamp);}
            return new(page.TotalCount,(Message[])items.Clone());
    }
    public sealed record ConversationSummary(long LastActivity=0,int Unread=0,Message? Last=null);
    IReadOnlyDictionary<string,ConversationSummary>? summaryCache;long summaryGeneration=-1;
    // One consistent, derived snapshot for the people list. It is reused until the next save
    // attempt, which is the only point at which messages, receipts or expiry become visible.
    public IReadOnlyDictionary<string,ConversationSummary> ConversationSummaries()
    {
        lock(gate){
            if(summaryCache!=null&&summaryGeneration==messagePageGeneration)return summaryCache;
            var totals=new Dictionary<string,(long LastActivity,int Unread,Message? Last)>();
            var seen=new HashSet<(string Conversation,string From,string Id)>();
            foreach(var m in messages){
                string conversation=m.GroupId.Length>0?m.GroupId:m.From==Id?m.To:m.From;
                bool existing=totals.TryGetValue(conversation,out var old);
                bool first=seen.Add((conversation,m.From,m.Id));
                totals[conversation]=(first?(existing?Math.Max(old.LastActivity,m.Time):m.Time):old.LastActivity,
                    old.Unread+(m.To==Id&&m.Status=="Received"?1:0),first?m:old.Last);
            }
            summaryGeneration=messagePageGeneration;
            return summaryCache=totals.ToDictionary(kv=>kv.Key,kv=>new ConversationSummary(kv.Value.LastActivity,kv.Value.Unread,kv.Value.Last));
        }
    }
    public void Rename(string name){using(WriteState()){var old=Name;Name=CleanName(name);try{Save();}catch{Name=old;throw;}}Notify();}
    public void Queue(string peer,string text)
    {
        QueueContentAsync(peer,text,"",null,0,null).GetAwaiter().GetResult();
    }

    public void Start(string bindAddress="0.0.0.0",int tcpPort=MessagePort,int udpPort=DiscoveryPort)
    {
        lock(networkGate){
            if(disposed)throw new ObjectDisposedException(nameof(PeerEngine));
            if(Running)return;
            NetworkState="Starting";
            try{bind=IPAddress.Parse(bindAddress);discoveryPort=udpPort;listener=new TcpListener(bind,tcpPort);listener.Start();port=((IPEndPoint)listener.LocalEndpoint).Port;udp=new UdpClient(AddressFamily.InterNetwork);udp.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);udp.EnableBroadcast=true;udp.Client.Bind(new IPEndPoint(bind,udpPort));}
            catch{listener?.Stop();udp?.Dispose();listener=null;udp=null;NetworkState="Offline";throw;}
            deliveryPacing.Clear();stop=new CancellationTokenSource();generation++;Running=true;NetworkState="Online";
            var token=stop.Token;var tcp=listener;var discovery=udp;
            // Started from a window, these loops would otherwise resume on its UI thread every time.
            _=Task.Run(()=>AcceptLoop(tcp!,token));_=Task.Run(()=>DiscoveryLoop(discovery!,token));_=Task.Run(()=>TimerLoop(token));
        }
        Notify();
    }
    public void GoOffline()
    {
        lock(networkGate){
            if(!Running)return;
            NetworkState="Stopping";Running=false;stop.Cancel();listener?.Stop();udp?.Dispose();listener=null;udp=null;
            foreach(var socket in activeClients)socket.Dispose();activeClients.Clear();
            foreach(var socket in activeCallClients)socket.Dispose();activeCallClients.Clear();
            foreach(var temporary in temporaryListeners)temporary.Stop();temporaryListeners.Clear();
            sending.Clear();NetworkState="Offline";
        }
        try{CallEngineOffline?.Invoke();}catch{}
        Notify();
    }
    void Track(TcpClient client){lock(networkGate){if(!Running){client.Dispose();throw new IOException("Network is offline.");}activeClients.RemoveWhere(c=>c.Client?.SafeHandle.IsClosed??true);activeClients.Add(client);}}
    void Untrack(TcpClient client){lock(networkGate)activeClients.Remove(client);}
    void Track(TcpListener temporary){lock(networkGate){if(!Running){temporary.Stop();throw new IOException("Network is offline.");}temporaryListeners.Add(temporary);}}
    void Untrack(TcpListener temporary){lock(networkGate)temporaryListeners.Remove(temporary);}
    string Hello(){lock(gate)return $"LM4\tHELLO\t{Id}\t{Enc(Name)}\t{port}";}
    static bool ValidHello(string[] h){try{return h.Length==5&&h[0]=="LM4"&&h[1]=="HELLO"&&Uuid(h[2])&&Dec(h[3]).Trim().Length>0&&Dec(h[3]).Length<=30&&int.TryParse(h[4],out var p)&&p is >0 and <=65535;}catch{return false;}}
    public void Remember(string id,string name,string host,int peerPort)
    {
        if(id==Id)return;name=CleanName(name);bool wasOnline;
        // An ordinary announcement only refreshes presence: no store copy, no write, no redraw.
        lock(gate){
            bool same=peers.TryGetValue(id,out var known)&&known.Name==name&&known.Host==host&&known.Port==peerPort;
            wasOnline=known?.Online==true;
            if(same){peers[id]=known! with{Seen=Now};if(wasOnline)return;}
        }
        if(!wasOnline)deliveryPacing.Reset(id);
        using(WriteState()){peers.TryGetValue(id,out var old);var p=new Peer(id,name,host,peerPort,Now,old?.Fingerprint??"",old?.Verified??"",old?.PublicKey??"",old?.SentAvatarHash??"",old?.ReceivedAvatarHash??"");peers[id]=p;
        if(old is null||old.Name!=p.Name||old.Host!=p.Host||old.Port!=p.Port)try{Save();}catch{if(old is null)peers.Remove(id);else peers[id]=old;throw;}}Notify();
    }
    async Task AcceptLoop(TcpListener tcp,CancellationToken token){workerSession.Value=generation;while(!token.IsCancellationRequested)try{var client=await tcp.AcceptTcpClientAsync(token);Track(client);client.NoDelay=true;if(!inbound.Wait(0)){Untrack(client);client.Dispose();continue;}_=Task.Run(async()=>{try{await Receive(client);}finally{Untrack(client);inbound.Release();}});}catch(Exception)when(token.IsCancellationRequested){break;}catch{try{await Task.Delay(200,token);}catch(OperationCanceledException){break;}}}
    async Task DiscoveryLoop(UdpClient socket,CancellationToken token)
    {
        workerSession.Value=generation;while(!token.IsCancellationRequested)try{var packet=await socket.ReceiveAsync(token);if(token.IsCancellationRequested||packet.Buffer.Length>1024)continue;var h=Encoding.UTF8.GetString(packet.Buffer).Trim().Split('\t');if(!ValidHello(h)||h[2]==Id)continue;
        bool fresh;lock(gate)fresh=!peers.TryGetValue(h[2],out var p)||!p.Online;
        Remember(h[2],Dec(h[3]),packet.RemoteEndPoint.Address.ToString(),int.Parse(h[4]));if(fresh)await AnnounceTo(packet.RemoteEndPoint);
        }catch(Exception)when(token.IsCancellationRequested){break;}catch{}
    }
    async Task AnnounceTo(IPEndPoint target){UdpClient socket;CancellationToken token;lock(networkGate){if(!Running||workerSession.Value!=0&&workerSession.Value!=generation)throw new IOException("Network is offline.");socket=udp!;token=stop.Token;}var data=Encoding.UTF8.GetBytes(Hello());await socket.SendAsync(data,target,token);}
    public async Task Announce()
    {
        if(!Running||workerSession.Value!=0&&workerSession.Value!=generation)return;var targets=new HashSet<string>(Peers.Select(p=>p.Host));
        if(bind.Equals(IPAddress.Any)){targets.Add("255.255.255.255");foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up))foreach(var a in n.GetIPProperties().UnicastAddresses.Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork)){var ip=a.Address.GetAddressBytes();var mask=a.IPv4Mask.GetAddressBytes();targets.Add(new IPAddress(ip.Zip(mask,(x,y)=>(byte)(x|~y)).ToArray()).ToString());}}
        foreach(var host in targets)try{await AnnounceTo(new IPEndPoint(IPAddress.Parse(host),discoveryPort));}catch{}
    }
    long queueEpoch;
    void WakeDelivery(){Interlocked.Increment(ref queueEpoch);StartDeliveries();}
    void StartDeliveries(){if(!Running)return;var work=PeersWithWork();foreach(var p in Peers)StartDelivery(p,work.Contains(p.Id));}
    // Announcements no longer redraw anything by themselves, so report the moment someone leaves.
    int lastOnlineCount;
    void NotifyPresence(){int online=Peers.Count(p=>p.Online);if(Interlocked.Exchange(ref lastOnlineCount,online)!=online)Notify();}
    void StartDelivery(Peer p,bool work){long session;bool probe;lock(networkGate){if(!Running||workerSession.Value!=0&&workerSession.Value!=generation)return;session=generation;if(sending.ContainsKey(p.Id))return;
        // Until its certificate is known there is nothing to verify, so a present contact is asked every tick.
        var claim=deliveryPacing.Claim(p.Id,Environment.TickCount64,work,p.Online&&p.Fingerprint.Length==0);if(!claim.Run||!sending.TryAdd(p.Id,session))return;probe=claim.Probe;}_=Task.Run(async()=>{workerSession.Value=session;long observed=-1;try{do{
        // New work keeps this loop going, so it asks for the probe again: group sync must not wait for a pause.
        if(observed>=0)probe=deliveryPacing.Claim(p.Id,Environment.TickCount64,true,false).Probe;
        observed=Interlocked.Read(ref queueEpoch);await Deliver(p,probe);}while(Running&&session==generation&&observed!=Interlocked.Read(ref queueEpoch));}finally{if(sending.TryGetValue(p.Id,out var owner)&&owner==session)sending.TryRemove(p.Id,out _);if(Running&&session==generation&&observed!=Interlocked.Read(ref queueEpoch))StartDelivery(p,true);}});}
    async Task TimerLoop(CancellationToken token){workerSession.Value=generation;while(!token.IsCancellationRequested){try{PurgeExpired();RetryDeletedTransfers();QueueAutomaticMedia();await Announce();NotifyPresence();StartDeliveries();await Task.Delay(2000,token);}catch(OperationCanceledException){break;}catch{try{await Task.Delay(500,token);}catch(OperationCanceledException){break;}}}}
    async Task<TcpClient> Connect(string host,int peerPort){TcpClient client;CancellationToken token;lock(networkGate){if(!Running||workerSession.Value!=0&&workerSession.Value!=generation)throw new IOException("Network is offline.");token=stop.Token;client=new TcpClient(new IPEndPoint(bind,0)){NoDelay=true};activeClients.RemoveWhere(c=>c.Client?.SafeHandle.IsClosed??true);activeClients.Add(client);}try{using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(1800);await client.ConnectAsync(IPAddress.Parse(host),peerPort,timeout.Token);if(token.IsCancellationRequested)throw new IOException("Network is offline.");return client;}catch{client.Dispose();Untrack(client);throw;}}
    static async Task<string> Read(Stream stream)
    {
        using var timeout=new CancellationTokenSource(3500);using var bytes=new MemoryStream();var b=new byte[1];
        while(await stream.ReadAsync(b,timeout.Token)>0){if(b[0]==10)return Encoding.UTF8.GetString(bytes.ToArray());if(bytes.Length>=16384)throw new IOException("Frame too large");bytes.WriteByte(b[0]);}throw new EndOfStreamException();
    }
    static async Task Write(Stream stream,string line){using var timeout=new CancellationTokenSource(3500);await stream.WriteAsync(Encoding.UTF8.GetBytes(line+"\n"),timeout.Token);}
    public async Task AddAddress(string value)
    {
        var a=value.Trim().Split(':');if(a.Length>2||!IPAddress.TryParse(a[0],out var ip)||ip.AddressFamily!=AddressFamily.InterNetwork)throw new IOException("Enter a local IPv4 address.");var b=ip.GetAddressBytes();if(!(IPAddress.IsLoopback(ip)||b[0]==10||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168)||(b[0]==169&&b[1]==254)))throw new IOException("Use a local network address.");
        using var c=await Connect(a[0],a.Length==2?int.Parse(a[1]):MessagePort);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]==Id)throw new IOException("No other LAN Messenger device at this address.");Remember(h[2],Dec(h[3]),a[0],int.Parse(h[4]));RecordCertificate(h[2],SecureIdentity.Remote(tls),SecureIdentity.RemotePublicKey(tls));
    }
    public string PairingCode(string peerId)
    {
        lock(gate){var p=peers[peerId];if(p.Fingerprint.Length==0)throw new IOException("Waiting for the device's secure connection. Keep both apps open.");
        var parts=new[]{Id+":"+identity.Fingerprint,p.Id+":"+p.Fingerprint};Array.Sort(parts,StringComparer.Ordinal);return SecureIdentity.Hash(Encoding.UTF8.GetBytes("LAN Messenger pairing v3\n"+string.Join("\n",parts))).ToUpperInvariant();}
    }
    public void Verify(string peerId,string expectedCode)
    {
        using(WriteState()){var p=peers[peerId];if(p.KeyChanged)throw new IOException("Device key changed. Revoke the old verification explicitly before pairing again.");if(PairingCode(peerId)!=expectedCode)throw new IOException("Device key changed while this dialog was open. Try again.");peers[peerId]=p with{Verified=p.Fingerprint};try{Save();}catch{peers[peerId]=p;throw;}}deliveryPacing.Reset(peerId);Notify();WakeDelivery();
    }
    public void Revoke(string peerId){using(WriteState()){var p=peers[peerId];trustedCallGrants.TryGetValue(peerId,out var oldGrant);peers[peerId]=p with{Verified=""};trustedCallGrants.Remove(peerId);try{Save();}catch{peers[peerId]=p;if(oldGrant.Fingerprint is not null)trustedCallGrants[peerId]=oldGrant;throw;}}Notify();}
    void RecordCertificate(string peerId,string fingerprint,byte[] publicKey){lock(gate){var known=peers[peerId];if(known.Fingerprint==fingerprint&&(publicKey.Length==0||known.PublicKey==Convert.ToBase64String(publicKey)))return;}using(WriteState()){var p=peers[peerId];var encodedKey=publicKey.Length>0?Convert.ToBase64String(publicKey):p.PublicKey;if(p.Fingerprint==fingerprint&&p.PublicKey==encodedKey)return;peers[peerId]=p with{Fingerprint=fingerprint,PublicKey=encodedKey};try{Save();}catch{peers[peerId]=p;throw;}}Notify();}
    bool Trusted(string peerId,string fingerprint){lock(gate)return peers.TryGetValue(peerId,out var p)&&p.Verified.Length>0&&p.Verified==fingerprint;}
    public int TrustedCallMask(string peerId){lock(gate){if(!peers.TryGetValue(peerId,out var p)||!p.Trusted||!trustedCallGrants.TryGetValue(peerId,out var g)||g.Fingerprint!=p.Verified)return 0;return g.Mask;}}
    // A peer's last-answered grant mask. Never persisted and never authoritative: it is bound to the
    // certificate it was answered over and is re-queried rather than remembered across restarts.
    readonly Dictionary<string,(string Fingerprint,int Mask,long CheckedAt)> remoteCallGrants=[];
    public sealed record RemoteCallGrantInfo(int Mask,long CheckedAt,bool Fresh);
    // Whether this build answers CALLCAPS with VP8. The default is FALSE.
    //
    // The previous default of true was wrong on its own terms, and the reason it was tempting is
    // worth keeping in mind: a build with no CALLCAPS responder at all degrades every call against it
    // to voice-only, so "always answer" looks safer than "never answer". But answering *with VP8*
    // when no video backend exists is strictly worse than not answering, because the peer then
    // commits to media=video and waits for a picture that can never arrive -- whereas declining to
    // claim video lets it offer voice from the start, which is a clean v1 call rather than a broken
    // v2 one. This build has no production video adapter, so it must not claim VP8.
    //
    // The app shell overrides this with the controller's own flag, so there is one switch rather than
    // two that can disagree; that switch in turn refuses to report true without an installed media
    // backend. The default only has to be safe for a caller who never wires it up.
    public Func<bool> CallVideoSupport {get;set;}=()=>false;
    // A last-answered grant is presented for at most this long before it counts as unknown, so a
    // stale answer can never keep offering controls the peer has since withdrawn.
    public const long RemoteGrantFreshMs=10_000;

    // A02b capability probe: one short verified transaction before the call starts, so both sides
    // agree on a protocol version before either sends a frame. Every failure mode -- not running,
    // untrusted peer, connect refused, wrong HELLO, a certificate that no longer matches, no READY,
    // or a missing/garbled/oversized/slow reply -- resolves to false, i.e. plain v1 voice.
    //
    // Deliberately never cached across calls (A02b): a peer that was rebuilt, went offline, or had
    // its key change must be re-probed, or a remembered "capable" would produce a v2 INVITE to a
    // peer that can no longer parse one.
    public bool ProbeCallVideo(string peerId)
    {
        Peer? peer;long session;
        lock(networkGate){if(!Running){LastCallVideoProbeStatus="Windows is offline";return false;}session=generation;}
        lock(gate){if(!peers.TryGetValue(peerId,out peer)||!peer.Trusted){LastCallVideoProbeStatus="Peer is not verified";return false;}}
        if(SimulateLegacyBuild){LastCallVideoProbeStatus="Legacy mode";return false;}
        // Bounded twice over: the transaction itself carries the protocol deadline, and this wait is
        // an independent second bound so a wedged socket can never pin the caller for longer than the
        // protocol allows.
        var probe=Task.Run(()=>ProbeCallVideoAsync(peerId,peer,session));
        if(!probe.Wait(CallCapabilities.TimeoutMs+2000)){LastCallVideoProbeStatus="Capability request timed out";return false;}
        return probe.Result;
    }

    async Task<bool> ProbeCallVideoAsync(string peerId,Peer peer,long session)
    {
        TcpClient? client=null;SecureChannel? tls=null;string stage="connect";
        try{
            LastCallVideoProbeStatus="Connecting capability check";
            var started=System.Diagnostics.Stopwatch.StartNew();
            client=await Connect(peer.Host,peer.Port);
            stage="TLS authentication";
            tls=identity.Wrap(client.GetStream());await identity.Authenticate(tls,false);
            stage="HELLO";
            // Outbound LM4 transactions speak first. The inbound Receive path reads our HELLO
            // before it writes its own; waiting to read here deadlocked both peers until timeout.
            await Write(tls,Hello());
            var hello=(await Read(tls)).Split('\t');
            if(!ValidHello(hello)||hello[2]!=peerId){LastCallVideoProbeStatus="Invalid peer greeting";return false;}
            var fingerprint=SecureIdentity.Remote(tls);
            RecordCertificate(peerId,fingerprint,SecureIdentity.RemotePublicKey(tls));
            if(!Trusted(peerId,fingerprint)){LastCallVideoProbeStatus="Peer certificate is not trusted";return false;}
            stage="READY";
            if((await Read(tls))!="LM4\tREADY"){LastCallVideoProbeStatus="Peer did not become ready";return false;}
            stage="write CALLCAPS";
            await CallCapabilities.WriteRequestAsync(tls,stop.Token);
            stage="read CALLCAPS reply";
            var reply=await CallCapabilities.ReadReplyAsync(tls,stop.Token);
            lock(networkGate){if(!Running||session!=generation)return false;}
            bool supported=CallCapabilities.Supports(reply,Trusted(peerId,fingerprint),SimulateLegacyBuild,started.ElapsedMilliseconds);
            LastCallVideoProbeStatus=supported?"Video v2 confirmed":reply.Length==0?"Peer closed the capability request":"Peer replied voice-only";
            return supported;
        }catch(Exception e){
            string detail=e.Message.Replace('\r',' ').Replace('\n',' ').Trim();
            if(detail.Length>70)detail=detail[..70];
            LastCallVideoProbeStatus=$"{stage} failed: {e.GetType().Name}"+(detail.Length==0?"":" · "+detail);
            return false;
        }
        finally{if(tls!=null)tls.Dispose();else if(client!=null)client.Dispose();}
    }

    // Optional, bounded, verified query of a peer's trusted-call grant mask. Presentation only: a
    // remembered mask never authorises anything on its own, and every actual use re-reads
    // TrustedCallMask, which is bound to the certificate the grants were issued against.
    public bool RefreshRemoteCallGrant(string peerId)
    {
        Peer? peer;long session;
        lock(networkGate){if(!Running)return false;session=generation;}
        lock(gate){if(!peers.TryGetValue(peerId,out peer)||!peer.Trusted)return false;}
        var refresh=Task.Run(()=>RefreshRemoteCallGrantAsync(peerId,peer,session));
        if(!refresh.Wait(CallCapabilities.TimeoutMs+2000))return false;
        return refresh.Result;
    }

    async Task<bool> RefreshRemoteCallGrantAsync(string peerId,Peer peer,long session)
    {
        TcpClient? client=null;SecureChannel? tls=null;
        try{
            client=await Connect(peer.Host,peer.Port);
            tls=identity.Wrap(client.GetStream());await identity.Authenticate(tls,false);
            await Write(tls,Hello());
            var hello=(await Read(tls)).Split('\t');
            if(!ValidHello(hello)||hello[2]!=peerId)return false;
            var fingerprint=SecureIdentity.Remote(tls);
            RecordCertificate(peerId,fingerprint,SecureIdentity.RemotePublicKey(tls));
            if(!Trusted(peerId,fingerprint))return false;
            if((await Read(tls))!="LM4\tREADY")return false;
            await Write(tls,CallCapabilities.GrantsRequest);
            var mask=CallCapabilities.ParseGrants(await CallCapabilities.ReadReplyAsync(tls,stop.Token));
            lock(gate){if(mask<0||!Trusted(peerId,fingerprint))return false;}
            lock(networkGate){if(!Running||session!=generation)return false;}
            lock(gate){remoteCallGrants[peerId]=(fingerprint,mask,Now);}
            Notify();
            return true;
        }catch{return false;}
        finally{if(tls!=null)tls.Dispose();else if(client!=null)client.Dispose();}
    }

    // What the recipient-control UI may offer. Deliberately narrower than the raw mask: it is only
    // ever shown for a peer that is currently trusted, whose certificate matches the one the mask was
    // answered over, and whose answer is still fresh.
    public int RemoteControlDisplayMask(string peerId)
    {
        lock(gate){
            if(!remoteCallGrants.TryGetValue(peerId,out var g))return 0;
            if(!peers.TryGetValue(peerId,out var p)||!p.Trusted||p.Verified!=g.Fingerprint)return 0;
            if(g.CheckedAt<=0||Now<g.CheckedAt||Now-g.CheckedAt>=RemoteGrantFreshMs)return 0;
            return g.Mask&(TrustedRemoteCamera|TrustedRemoteSpeaker);
        }
    }
    // Presentation-only snapshot for the Slave permissions list. Unlike
    // RemoteControlDisplayMask this returns all four reported bits and retains an expired answer as
    // visibly stale; it never authorises a controller action. Certificate mismatch or revocation
    // removes the presentation rather than attributing an old device's answer to a new identity.
    public RemoteCallGrantInfo? RemoteCallGrantStatus(string peerId)
    {
        lock(gate){
            if(!remoteCallGrants.TryGetValue(peerId,out var g))return null;
            if(!peers.TryGetValue(peerId,out var p)||!p.Trusted||p.Verified!=g.Fingerprint){remoteCallGrants.Remove(peerId);return null;}
            var fresh=g.CheckedAt>0&&Now>=g.CheckedAt&&Now-g.CheckedAt<RemoteGrantFreshMs;
            return new(g.Mask,g.CheckedAt,fresh);
        }
    }
    public void SetTrustedCallMask(string peerId,int mask){using(WriteState()){if(!peers.TryGetValue(peerId,out var p)||!p.Trusted)throw new IOException("Verify this device before granting trusted call access.");mask&=15;trustedCallGrants.TryGetValue(peerId,out var old);if(mask==0)trustedCallGrants.Remove(peerId);else trustedCallGrants[peerId]=(p.Verified,mask);try{Save();}catch{if(old.Fingerprint is not null)trustedCallGrants[peerId]=old;else trustedCallGrants.Remove(peerId);throw;}}Notify();}
    // Fired when an inbound CALLCONNECT handoff is recognized: (peerId, authenticated stream,
    // callId). The engine's own `Receive` dispatch loop stops owning the socket at that point --
    // whatever handles this event (the call layer) becomes responsible for its lifetime, same as
    // Android's PeerEngine.callHandler hands a raw authenticated socket to CallChannel.adoptIncoming.
    public event Action<string,Stream,string>? CallConnectReceived;
    async Task Receive(TcpClient client)
    {
        SecureChannel? tls=null;bool handedOff=false;
        try{
        tls=identity.Wrap(client.GetStream());await identity.Authenticate(tls,true);var fingerprint=SecureIdentity.Remote(tls);
        var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]==Id)return;Remember(h[2],Dec(h[3]),((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString(),int.Parse(h[4]));RecordCertificate(h[2],fingerprint,SecureIdentity.RemotePublicKey(tls));await Write(tls,Hello());
        if(!Trusted(h[2],fingerprint)){await Write(tls,"LM4\tPAIR");return;}await Write(tls,"LM4\tREADY");
        var a=(await Read(tls)).Split('\t');
        if(a.Length==3&&a[0]=="LM4"&&a[1]=="CALLCONNECT"&&Uuid(a[2])){
            handedOff=true;lock(networkGate){activeClients.Remove(client);activeCallClients.Add(client);}
            tls.UseLongLivedTimeouts();
            try{CallConnectReceived?.Invoke(h[2],tls,a[2]);}catch{}
            return;
        }
        if(!SimulateLegacyBuild&&a.Length==2&&a[0]=="LM4"&&a[1]=="CAPS"){await Write(tls,"LM4\tCAPS\t3");return;}
        // A02b: an optional, bounded, verified query. An older peer closes the connection on a request
        // it does not recognize, which is exactly the safe behaviour -- nothing here is on the path of
        // an ordinary message, so a build without video support still talks to one that has it.
        if(!SimulateLegacyBuild&&a.Length==2&&a[0]=="LM4"&&a[1]=="CALLCAPS"){
            var caps=CallCapabilities.ResponseFor(CallVideoSupport(),SimulateLegacyBuild);
            if(caps!=null)await Write(tls,caps);
            return;
        }
        // Trusted-call grants are a separate query from capability, and are answered for verified peers
        // only -- the mask is meaningless without one, and TrustedCallMask already enforces that.
        if(!SimulateLegacyBuild&&a.Length==3&&a[0]=="LM4"&&a[1]=="CALLGRANTS"&&a[2]=="1"){
            await Write(tls,CallCapabilities.GrantsResponse(TrustedCallMask(h[2])));return;}
        if((a.Length==6||a.Length==7)&&a[0]=="LM4"&&a[1]=="GROUP"){AcceptGroup(a,h[2],fingerprint);await Write(tls,"LM4\tGROUPACK\t"+a[2]);Notify();return;}
        if(!SimulateLegacyBuild&&(a.Length==5||a.Length==6)&&a[0]=="LM4"&&a[1]=="MEMBERSUPDATE"){HandleMembersUpdate(a,h[2],fingerprint);await Write(tls,$"LM4\tMEMBERSUPDATEACK\t{a[2]}\t{a[3]}");Notify();return;}
        if(a.Length==4&&a[0]=="LM4"&&a[1]=="SEEN"&&Uuid(a[2])&&a[3]==h[2]){MarkSeen(a[2],h[2]);await Write(tls,"LM4\tSEENACK\t"+a[2]);Notify();return;}
        if(a.Length==4&&a[0]=="LM4"&&a[1]=="SYNCREQ2"&&Uuid(a[2])){await HandleSync(tls,a[2],a[3].Length>0?a[3].Split(','):[],h[2]);Notify();return;}
        if(!SimulateLegacyBuild&&a.Length==4&&a[0]=="LM4"&&a[1]=="SYNCREQ3"&&Uuid(a[2])){if(await ReadKnown(tls,a[3]) is {} pages){await HandleSync(tls,a[2],pages,h[2]);Notify();}return;}
        if(a.Length==5&&a[0]=="LM4"&&a[1]=="AVATAR"&&a[2]==h[2]){await HandleAvatar(tls,a[2],a[3],a[4]);Notify();return;}
        if(a.Length==3&&a[0]=="LM4"&&a[1]=="FORGET"&&a[2]==h[2]){Revoke(h[2]);try{Forgotten?.Invoke(h[2]);}catch{}await Write(tls,"LM4\tFORGETACK");Notify();return;}
        if(a.Length==4&&a[0]=="LM4"&&a[1]=="LEAVE"&&Uuid(a[2])&&a[3]==h[2]){HandleLeave(a[2],h[2]);await Write(tls,"LM4\tLEAVEACK\t"+a[2]);Notify();return;}
        if(a.Length==5&&a[0]=="LM4"&&a[1]=="FETCHDIRECT"){await ServeDirect(tls,client,a,h[2]);return;}
        if(a.Length==6&&a[0]=="LM4"&&a[1]=="FETCH"){await ServeDownload(tls,a,h[2]);return;}
        if((a.Length!=8&&a.Length!=12&&a.Length!=13)||a[0]!="LM4"||(a[1]!="MSG"&&a[1]!="OFFER")||!Uuid(a[2])||a[3]!=h[2]||a[4]!=Id)return;
        if(!long.TryParse(a[6],out var at)||at<0||at>253402300799999999L/1000)return;
        var text=Dec(a[7]);var group=a.Length>=12?a[8]:"";var name=a.Length>=12?Dec(a[9]):"";long size=a.Length>=12?long.Parse(a[10]):0;var hash=a.Length>=12?a[11]:"";var signature=a.Length==13?a[12]:"";
        if(a.Length==13&&group.Length==0)return;
        if(text.Length>2000||(name.Length==0&&text.Trim().Length==0))return;
        if(group.Length>0&&Now>at+GroupTtlMs)return;
        if(group.Length>0&&signature.Length==0)return;
        if(signature.Length>0){
            string peerKey;lock(gate)peerKey=peers.TryGetValue(h[2],out var sp)?sp.PublicKey:"";
            if(peerKey.Length==0||!SecureIdentity.Verify(Convert.FromBase64String(peerKey),CanonicalBytes(a[2],group,a[3],at,text,name,size,hash),Convert.FromBase64String(signature)))return;
        }
        ValidateFile(name,size,hash);lock(gate){if(!AllowedGroup(group,h[2]))return;}
        var m=new Message(a[2],a[3],Id,text,at,"Received",group,name,size,hash,signature,signature.Length>0);
        if(name.Length>0&&a[1]!="OFFER")return; // No unsolicited attachment bodies.

        Message? incoming=null;
        // A retransmitted duplicate of a message we already have must never delete the attachment
        // we already legitimately stored for it — only a cleared/hidden conversation (never
        // resurrect) or an outright-rejected message should ever remove a file here.
        using(WriteState()){bool stillPresent=messages.Any(x=>x.Id==a[2]&&x.From==a[3]);
            if(!Trusted(h[2],fingerprint)||!AllowedGroup(group,h[2])){if(name.Length>0&&!stillPresent)try{File.Delete(AttachmentPath(m));}catch{}return;}
            if(!hidden.Contains(h[2]+"/"+a[2])&&!stillPresent){messages.Add(m);try{Save();}catch{messages.Remove(m);if(name.Length>0)try{File.Delete(AttachmentPath(m));}catch{}throw;}incoming=m;}
            else if(name.Length>0&&!stillPresent)try{File.Delete(AttachmentPath(m));}catch{}}

        if(incoming is not null)try{Received?.Invoke(incoming);}catch{}
        await Write(tls,$"LM4\tACK\t{a[2]}\t{Id}");QueueAutomaticMedia();Notify();
        }catch(Exception e){LastConnectionError=e.ToString();}
        finally{if(!handedOff){tls?.Dispose();client.Dispose();}}
    }
    // A generous floor plus ~1s/MB tolerates slow Wi-Fi without making small transfers wait needlessly.
    static TimeSpan TransferTimeout(int size)=>TimeSpan.FromSeconds(Math.Max(60,30+size/1_000_000));
    static byte[] CanonicalBytes(string id,string group,string sender,long time,string text,string fileName,long fileSize,string fileHash)
        =>Encoding.UTF8.GetBytes($"{id}\t{group}\t{sender}\t{time}\t{Enc(text)}\t{Enc(fileName)}\t{fileSize}\t{fileHash}");
    // A member tells which messages of the last days it has. One frame holds about 440 ids, so more than a page
    // goes as SYNCREQ3 with several KNOWN frames. A device without it (CAPS below 3) gets the newest page only and
    // offers the older messages again each time; they are ignored here, but asked for at most once a minute.
    const int SyncPage=400,SyncPages=100;const long OnePageSyncMs=60_000;
    readonly HashSet<string> pagedSync=[];readonly Dictionary<(string Peer,string Group),long> nextOnePageSync=[];
    async Task<string[]?> ReadKnown(SecureChannel tls,string count)
    {
        if(!int.TryParse(count,out var pages)||pages<1||pages>SyncPages)return null;
        var known=new List<string>();
        for(int i=0;i<pages;i++){var a=(await Read(tls)).Split('\t');if(a.Length!=3||a[0]!="LM4"||a[1]!="KNOWN")return null;known.AddRange(a[2].Split(','));}
        return known.ToArray();
    }
    // Whether to ask this member now, and if so whether in pages.
    async Task<(bool Ask,bool Paged)> SyncForm(Peer peer,string group,int known)
    {
        if(known<=SyncPage)return (true,false);
        lock(gate){if(pagedSync.Contains(peer.Id))return (true,true);if(nextOnePageSync.GetValueOrDefault((peer.Id,group))>Environment.TickCount64)return (false,false);}
        bool paged=await QueryCapability(peer)>=3;
        lock(gate){if(paged)pagedSync.Add(peer.Id);else nextOnePageSync[(peer.Id,group)]=Environment.TickCount64+OnePageSyncMs;}
        return (true,paged);
    }
    async Task HandleSync(SecureChannel tls,string group,string[] knownIds,string peerId)
    {
        var known=new HashSet<string>(knownIds);
        Message[] offer;
        lock(gate)offer=AllowedGroup(group,peerId)?messages.Where(m=>m.GroupId==group&&m.Signature.Length>0&&Now<=m.Time+GroupTtlMs&&!known.Contains(m.Id)).GroupBy(m=>m.Id).Select(g=>g.First()).ToArray():Array.Empty<Message>();
        foreach(var m in offer){bool mine=m.From==Id;if(mine&&!BeginSend(m.Id,peerId,true))continue;
        try{
            await Write(tls,$"LM4\tMETA\t{m.Id}\t{group}\t{m.From}\t{Enc(DisplayName(m.From))}\t{m.Time}\t{Enc(m.Text)}\t{Enc(m.FileName)}\t{m.FileSize}\t{m.FileHash}\t{m.Signature}");
            // Bytes are sent only in response to FETCH.
            if(await Read(tls)!="LM4\tRELAYACK\t"+m.Id)return;
        }catch{return;}finally{if(mine)EndSend(m.Id,peerId,false);}}
        try{await Write(tls,"LM4\tSYNCDONE");}catch{}
    }
    void MarkSeen(string messageId,string readerId){lock(gate)if(!messages.Any(x=>x.Id==messageId&&x.From==Id&&x.To==readerId&&x.Status!="Seen"))return;using(WriteState()){int i=messages.FindIndex(x=>x.Id==messageId&&x.From==Id&&x.To==readerId&&x.Status!="Seen");if(i<0)return;var old=messages[i];messages[i]=old with{Status="Seen"};try{Save();}catch{messages[i]=old;throw;}}}
    public void MarkRead(string conversation)
    {
        if(Unread(conversation)==0)return;
        using(WriteState()){var idx=new List<int>();for(int i=0;i<messages.Count;i++){var m=messages[i];if(m.To==Id&&m.Status=="Received"&&(m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation))idx.Add(i);}
        if(idx.Count==0)return;var old=idx.Select(i=>messages[i]).ToArray();foreach(var i in idx)messages[i]=messages[i] with{Status="Read"};
        try{Save();}catch{for(int k=0;k<idx.Count;k++)messages[idx[k]]=old[k];throw;}}Notify();
    }
    public int Unread(string conversation){lock(gate)return messages.Count(m=>m.To==Id&&m.Status=="Received"&&(m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation));}
    void PurgeExpired()
    {
        Message[] expired;lock(gate)expired=messages.Where(m=>m.TtlEligible&&m.GroupId.Length>0&&Now>m.Time+GroupTtlMs).ToArray();
        if(expired.Length==0)return;
        using(WriteState()){var old=messages.ToArray();messages.RemoveAll(m=>expired.Contains(m));try{Save();}catch{messages.Clear();messages.AddRange(old);throw;}}
        foreach(var m in expired.Where(m=>m.FileName.Length>0))DeleteTransfer(m);
        Notify();
    }
    async Task Deliver(Peer peer,bool probeFirst)
    {
        Interlocked.Increment(ref deliveryPasses);
        // The periodic probe learns certificates and keeps presence alive without any messages. When
        // there is something to send, the sending connection itself checks the pinned certificate, so
        // the extra handshake is skipped.
        if(probeFirst){Interlocked.Increment(ref deliveryProbes);try{using var probe=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(probe.GetStream());await identity.Authenticate(tls,false);await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]!=peer.Id)return;Remember(h[2],Dec(h[3]),peer.Host,int.Parse(h[4]));RecordCertificate(h[2],SecureIdentity.Remote(tls),SecureIdentity.RemotePublicKey(tls));}catch{deliveryPacing.ProbeFailed(peer.Id,Environment.TickCount64,peer.Online);return;}}
        // Normally only the current owner broadcasts; while a handoff I started is still pending, I
        // also keep pushing this group's (already-decided) snapshot even though Group.Owner now
        // correctly says someone else — see PLAN-GROUP-OWNERSHIP-TRANSFER.md for why the new owner
        // can't take over delivery to a still-lagging member instead.
        foreach(var group in Groups.Where(g=>(g.Owner==Id||PendingOwnershipHandoff(g.Id))&&g.Members.Contains(peer.Id)&&MemberAckedVersion(g.Id,peer.Id)<g.MembersVersion)){bool sent=false;
        try{using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);var fp=SecureIdentity.Remote(tls);if(!Trusted(peer.Id,fp))return;await Write(tls,Hello());var hello=(await Read(tls)).Split('\t');if(!ValidHello(hello)||hello[2]!=peer.Id||await Read(tls)!="LM4\tREADY")return;
            var sentVersion=group.MembersVersion;var neverAcked=MemberAckedVersion(group.Id,peer.Id)<0;
            if(neverAcked){
                var wire=$"LM4\tGROUP\t{group.Id}\t{group.Owner}\t{Enc(group.Name)}\t{string.Join(",",group.Members)}"+(sentVersion>0?$"\t{sentVersion}":"");
                await Write(tls,wire);sent=true;
                if(await Read(tls)!="LM4\tGROUPACK\t"+group.Id||!Trusted(peer.Id,fp))return;
            }else{
                var ownerField=group.EverTransferredOwnership?$"\t{group.Owner}":"";
                await Write(tls,$"LM4\tMEMBERSUPDATE\t{group.Id}\t{sentVersion}\t{string.Join(",",group.Members)}{ownerField}");sent=true;
                if(await Read(tls)!=$"LM4\tMEMBERSUPDATEACK\t{group.Id}\t{sentVersion}"||!Trusted(peer.Id,fp))return;
            }
            sent=false;
            using(WriteState()){if(!memberAcked.TryGetValue(group.Id,out var m))memberAcked[group.Id]=m=[];var had=m.TryGetValue(peer.Id,out var old);m[peer.Id]=sentVersion;try{Save();}catch{if(had)m[peer.Id]=old;else m.Remove(peer.Id);throw;}}
            CheckOwnershipHandoffConvergence(group.Id);
        }catch(IOException)when(sent){} // An invitation it does not accept must not hold back messages.
        catch{return;}}
        // What was refused before goes last, longest ago first, and one refusal in a group ends that group for this pass,
        // so a long queue for a group the other side has left costs one connection and not hundreds.
        Message[] queued;lock(gate)queued=messages.Where(m=>m.To==peer.Id&&m.Status=="Queued").OrderBy(m=>refused.GetValueOrDefault((m.Id,m.To))).ToArray();
        var closedGroups=new HashSet<string>();
        foreach(var m in queued){if(closedGroups.Contains(m.GroupId))continue;bool answered=false;try{using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);var fingerprint=SecureIdentity.Remote(tls);if(!Trusted(peer.Id,fingerprint))return;
        await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]!=peer.Id)return;RecordCertificate(h[2],fingerprint,SecureIdentity.RemotePublicKey(tls));if(!Ready(peer.Id,await Read(tls))||!Trusted(peer.Id,fingerprint))return;
        if(!BeginSend(m.Id,m.To))continue;bool confirmed=false;
        try{
        var wire=$"LM4\t{(m.FileName.Length>0?"OFFER":"MSG")}\t{m.Id}\t{Id}\t{m.To}\t{Enc(Name)}\t{m.Time}\t{Enc(m.Text)}\t{m.GroupId}\t{Enc(m.FileName)}\t{m.FileSize}\t{m.FileHash}"+(m.GroupId.Length>0?$"\t{m.Signature}":"");
        await Write(tls,wire);answered=true;
        // Bytes are sent only in response to FETCH.
        if(await Read(tls)!=$"LM4\tACK\t{m.Id}\t{peer.Id}"||!Trusted(peer.Id,fingerprint))return;
        answered=false;
        using(WriteState()){int i=messages.FindIndex(x=>x.Id==m.Id&&x.To==m.To);if(i<0)continue;var old=messages[i];messages[i]=old with{Status="Delivered"};try{Save();confirmed=true;}catch{messages[i]=old;throw;}}
        }finally{EndSend(m.Id,m.To,confirmed);}
        Notify();}
        // The other side closes the connection on a message it does not accept, such as one for a
        // group it has left. That message keeps waiting; it must not hold back everything behind it.
        // A connection lost at that moment looks the same; then the next attempt fails to connect.
        catch(IOException)when(answered){lock(gate)refused[(m.Id,m.To)]=++refusals;if(m.GroupId.Length>0)closedGroups.Add(m.GroupId);}
        catch{return;}}
        Message[] toConfirm;lock(gate)toConfirm=messages.Where(m=>m.To==Id&&m.From==peer.Id&&m.Status=="Read").ToArray();
        foreach(var m in toConfirm)try{
        using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);var fingerprint=SecureIdentity.Remote(tls);if(!Trusted(peer.Id,fingerprint))return;
        await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]!=peer.Id)return;RecordCertificate(h[2],fingerprint,SecureIdentity.RemotePublicKey(tls));if(await Read(tls)!="LM4\tREADY"||!Trusted(peer.Id,fingerprint))return;
        await Write(tls,$"LM4\tSEEN\t{m.Id}\t{Id}");
        if(await Read(tls)!=$"LM4\tSEENACK\t{m.Id}"||!Trusted(peer.Id,fingerprint))return;
        using(WriteState()){int i=messages.FindIndex(x=>x.Id==m.Id&&x.From==m.From&&x.To==m.To);if(i<0)continue;var old=messages[i];messages[i]=old with{Status="Seen"};try{Save();}catch{messages[i]=old;throw;}}Notify();}catch{return;}
        if(probeFirst)foreach(var group in Groups.Where(g=>g.Members.Contains(Id)&&g.Members.Contains(peer.Id)))
        try{
            string[] known;lock(gate)known=messages.Where(m=>m.GroupId==group.Id&&m.Signature.Length>0&&Now<=m.Time+GroupTtlMs).Select(m=>m.Id).Distinct().ToArray();
            var (ask,paged)=await SyncForm(peer,group.Id,known.Length);if(!ask)continue;
            using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);var fp=SecureIdentity.Remote(tls);if(!Trusted(peer.Id,fp))return;
            await Write(tls,Hello());var hello=(await Read(tls)).Split('\t');if(!ValidHello(hello)||hello[2]!=peer.Id||await Read(tls)!="LM4\tREADY")return;
            if(paged){
                var pages=known.TakeLast(SyncPage*SyncPages).Chunk(SyncPage).ToArray();await Write(tls,$"LM4\tSYNCREQ3\t{group.Id}\t{pages.Length}");
                foreach(var page in pages)await Write(tls,"LM4\tKNOWN\t"+string.Join(",",page));
            }else await Write(tls,$"LM4\tSYNCREQ2\t{group.Id}\t{string.Join(",",known.TakeLast(SyncPage))}");
            while(true){
                var reply=(await Read(tls)).Split('\t');
                if(reply.Length==2&&reply[0]=="LM4"&&reply[1]=="SYNCDONE")break;
                if(reply.Length!=12||reply[0]!="LM4"||reply[1]!="META"||!Uuid(reply[2])||reply[3]!=group.Id)return;
                var id=reply[2];var origSender=reply[4];
                if(!long.TryParse(reply[6],out var at)||at<0||at>Now+300000||!Uuid(origSender)||!long.TryParse(reply[9],out var fileSize)){await Write(tls,$"LM4\tRELAYACK\t{id}");continue;}
                var text=Dec(reply[7]);var fileName=Dec(reply[8]);var fileHash=reply[10];var signature=reply[11];
                if(Now>at+GroupTtlMs){await Write(tls,$"LM4\tRELAYACK\t{id}");continue;}
                if(text.Length>2000||(fileName.Length==0&&text.Trim().Length==0))return;
                ValidateFile(fileName,fileSize,fileHash);
                var m=new Message(id,origSender,Id,text,at,"Received",group.Id,fileName,fileSize,fileHash,signature,true);
                bool fileOk=true;

                Message? incoming=null;
                // As in Receive(): a re-sync of a message we already have must never delete the
                // attachment we already legitimately stored for it.
                if(fileOk){
                    string origKey;lock(gate)origKey=peers.TryGetValue(origSender,out var op)&&op.Trusted?op.PublicKey:"";
                    bool verified=origKey.Length>0&&SecureIdentity.Verify(Convert.FromBase64String(origKey),CanonicalBytes(id,group.Id,origSender,at,text,fileName,fileSize,fileHash),Convert.FromBase64String(signature));
                    using(WriteState()){
                        bool stillPresent=messages.Any(x=>x.Id==id&&x.From==origSender);
                        if(verified&&AllowedGroup(group.Id,origSender)&&!hidden.Contains(origSender+"/"+id)&&!stillPresent){
                            messages.Add(m);try{Save();}catch{messages.Remove(m);if(fileName.Length>0)try{File.Delete(AttachmentPath(m));}catch{}throw;}incoming=m;
                        }else if(fileName.Length>0&&!stillPresent)try{File.Delete(AttachmentPath(m));}catch{}
                    }
                }
                await Write(tls,$"LM4\tRELAYACK\t{id}");
                if(incoming is not null){try{Received?.Invoke(incoming);}catch{}Notify();}
            }
        }catch{lock(gate){pagedSync.Remove(peer.Id);nextOnePageSync.Remove((peer.Id,group.Id));}return;} // It may have gone back to an older version.
        await PushAvatarIfChanged(peer);
        // A deleted contact's forget notice, and a left group's notice to its owner — both queued
        // and retried here exactly like everything else, until acknowledged.
        if(forgotten.Contains(peer.Id))
        try{
            using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);
            await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]!=peer.Id)return;
            if(await Read(tls)=="LM4\tREADY"){
                await Write(tls,$"LM4\tFORGET\t{Id}");
                if(await Read(tls)=="LM4\tFORGETACK"){using(WriteState()){forgotten.Remove(peer.Id);try{Save();}catch{forgotten.Add(peer.Id);throw;}}}
            }
        }catch{return;}
        string[] leavingGroupIds;lock(gate)leavingGroupIds=pendingLeaves.Where(kv=>kv.Value==peer.Id).Select(kv=>kv.Key).ToArray();
        foreach(var groupId in leavingGroupIds)
        try{
            using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);
            await Write(tls,Hello());var h=(await Read(tls)).Split('\t');if(!ValidHello(h)||h[2]!=peer.Id)return;
            if(await Read(tls)=="LM4\tREADY"){
                await Write(tls,$"LM4\tLEAVE\t{groupId}\t{Id}");
                if(await Read(tls)==$"LM4\tLEAVEACK\t{groupId}"){using(WriteState()){pendingLeaves.Remove(groupId);try{Save();}catch{pendingLeaves[groupId]=peer.Id;throw;}}}
            }
        }catch{return;}
    }

    void Notify(){try{Changed?.Invoke();}catch{}}
    public void Dispose(){GoOffline();lock(networkGate)disposed=true;}
}
