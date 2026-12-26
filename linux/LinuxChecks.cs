using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LanMessenger;

// Explicit isolated diagnostic modes; the desktop never exposes a remote command endpoint.
internal static class LinuxChecks
{
    static int passed;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);passed++;}
    static async Task Until(Func<bool> test,string name,int seconds=25){var end=DateTime.UtcNow.AddSeconds(seconds);while(!test()&&DateTime.UtcNow<end)await Task.Delay(100);Check(test(),name);}
    public static async Task<int> Run(string directory){
        try{
            using var protector=new LinuxProtector(directory);
            var plain=Encoding.UTF8.GetBytes("Linux protected text مرحبا");var encrypted=protector.Protect(plain);
            Check(!encrypted.AsSpan().SequenceEqual(plain),"encrypted storage");Check(protector.Unprotect(encrypted).SequenceEqual(plain),"encrypted round trip");
            encrypted[^1]^=1;bool rejected=false;try{protector.Unprotect(encrypted);}catch(CryptographicException){rejected=true;}Check(rejected,"ciphertext tamper rejected");
            using(var same=new LinuxProtector(directory))Check(same.Unprotect(protector.Protect(plain)).SequenceEqual(plain),"keyring key survives protector restart");
            var aDir=Path.Combine(directory,"a");var bDir=Path.Combine(directory,"b");using var ap=new LinuxProtector(aDir);using var bp=new LinuxProtector(bDir);
            using var a=new PeerEngine(aDir,"Mint A",ap);using var b=new PeerEngine(bDir,"Mint B",bp);
            Check(a.Id!=b.Id,"independent identities");
            a.Start("127.0.0.1",45872,45871);b.Start("127.0.0.1",45874,45873);
            await a.AddAddress("127.0.0.1:45874");await b.AddAddress("127.0.0.1:45872");
            Check(a.PairingCode(b.Id)==b.PairingCode(a.Id),"same full safety code");
            a.Verify(b.Id,a.PairingCode(b.Id));b.Verify(a.Id,b.PairingCode(a.Id));
            a.Queue(b.Id,"Hello from Mint — مرحبا");
            await Until(()=>b.Messages(a.Id).Any(m=>m.Text.Contains("مرحبا")),"mutual TLS Unicode delivery");
            b.MarkRead(a.Id);await Until(()=>a.Messages(b.Id).Any(m=>m.Status=="Seen"),"seen receipt");
            b.Queue(a.Id,"Reply from Linux");await Until(()=>a.Messages(b.Id).Any(m=>m.Text=="Reply from Linux"),"bidirectional text");
            var payload=RandomNumberGenerator.GetBytes(256*1024);a.QueueFile(b.Id,"test.bin",payload);
            await Until(()=>b.Messages(a.Id).Any(m=>m.FileName=="test.bin"),"ordinary file offer");
            var offer=b.Messages(a.Id).First(m=>m.FileName=="test.bin");var dest=Path.Combine(directory,"received.bin");await b.DownloadToAsync(offer,dest);
            Check(File.ReadAllBytes(dest).SequenceEqual(payload),"ordinary payload exact bytes");
            var source=Path.Combine(directory,"fast-source.bin");File.WriteAllBytes(source,payload);await b.QueueFastFileAsync(a.Id,"fast",source);
            await Until(()=>a.Messages(b.Id).Any(m=>m.Text=="fast"),"Fast offer");
            var fast=a.Messages(b.Id).First(m=>m.Text=="fast");var fastDest=Path.Combine(directory,"fast-received.bin");await a.DownloadToAsync(fast,fastDest);Check(File.ReadAllBytes(fastDest).SequenceEqual(payload),"Fast payload exact bytes");
            var folder=Path.Combine(directory,"folder");Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"unicode.txt"),"folder مرحبا");
            using(var zip=FolderArchive.Create(folder,Path.Combine(directory,"cache"),PeerEngine.MaxFileSize)){await a.QueueFileFromPathAsync(b.Id,"folder",zip.Path,displayName:zip.Name);}
            await Until(()=>b.Messages(a.Id).Any(m=>m.Text=="folder"),"folder offer");var fm=b.Messages(a.Id).First(m=>m.Text=="folder");var fpath=Path.Combine(directory,"received.zip");await b.DownloadToAsync(fm,fpath);using(var zip=System.IO.Compression.ZipFile.OpenRead(fpath))Check(zip.Entries.Count==2,"folder ZIP verified");
            var draft=a.CreateVoiceDraft(b.Id,false);using(var writer=a.OpenVoiceDraftWriter(draft)){for(int i=0;i<50;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();}
            Check(a.FinalizeVoiceDraft(draft).Pass,"voice draft validation");await a.SendVoiceDraft(draft);
            await Until(()=>b.Messages(a.Id).Any(m=>VoiceMarker.TryParse(m.FileName,out _)),"voice offer");var vm=b.Messages(a.Id).First(m=>VoiceMarker.TryParse(m.FileName,out _));await b.DownloadAttachmentAsync(vm);await Until(()=>b.HasAttachment(vm),"voice automatic download completes");Check(VoiceWav.Validate(b.ReadAttachment(vm)).Pass,"voice payload WAV");
            var cDir=Path.Combine(directory,"c");using var cp=new LinuxProtector(cDir);using var c=new PeerEngine(cDir,"Mint C",cp);c.Start("127.0.0.1",45876,45875);
            await a.AddAddress("127.0.0.1:45876");await c.AddAddress("127.0.0.1:45872");a.Verify(c.Id,a.PairingCode(c.Id));c.Verify(a.Id,c.PairingCode(a.Id));
            await b.AddAddress("127.0.0.1:45876");await c.AddAddress("127.0.0.1:45874");b.Verify(c.Id,b.PairingCode(c.Id));c.Verify(b.Id,c.PairingCode(b.Id));
            var group=a.CreateGroup("Mint group",[b.Id,c.Id]);await Until(()=>b.Groups.Any(g=>g.Id==group)&&c.Groups.Any(g=>g.Id==group),"group synchronization");a.Queue(group,"Group message");await Until(()=>b.Messages(group).Any(m=>m.Text=="Group message")&&c.Messages(group).Any(m=>m.Text=="Group message"),"group delivery");
            a.GoOffline();Check(!a.Running,"offline closes network");a.Queue(b.Id,"Offline queued");Check(a.Messages(b.Id).Any(m=>m.Text=="Offline queued"&&m.Status=="Queued"),"offline compose persists");a.Start("127.0.0.1",45872,45871);await Until(()=>b.Messages(a.Id).Any(m=>m.Text=="Offline queued"),"online resumes queue");
            Check(a.RecentMessages(b.Id,2).Items.Length==2,"bounded message paging");Check(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(aDir,"state.txt"))).Contains("Offline queued"),"history encrypted at rest");
            var original=a.Id;a.Dispose();using(var restarted=new PeerEngine(aDir,"ignored",ap)){Check(restarted.Id==original,"identity survives engine restart");Check(restarted.Peers.Any(p=>p.Id==b.Id&&p.Trusted),"verification survives restart");Check(restarted.Messages(b.Id).Any(m=>m.Text=="Offline queued"),"history survives restart");}
            await AudioTest();await VideoTest();
            Console.WriteLine($"RESULT: {passed} checks passed");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    sealed class Sink : ICallVideoFrameSink {public int Frames;public void OnFrame(object f){if(f is CallVideoFrame v&&v.Bgra.Length==v.Width*v.Height*4)Interlocked.Increment(ref Frames);}}
    static async Task AudioTest(){
        using(var capture=new CallAudioCapture()){
            int frames=0;bool failed=false;capture.FrameReady+=f=>{if(f.Length==640)Interlocked.Increment(ref frames);};capture.DeviceFailed+=()=>failed=true;capture.Start();await Until(()=>frames>=5||failed,"Pulse capture responds",10);Check(!failed&&frames>=5,"physical audio input frames");
        }
        using var a=new WebRtcCallMedia();using var b=new WebRtcCallMedia();bool ar=false,br=false;var ai=new List<(string,string,int)>();var bi=new List<(string,string,int)>();bool setup=false;
        a.OnLocalIceCandidate+=(c,m,i)=>{lock(ai){if(setup)b.AddRemoteIceCandidate(c,m,i);else ai.Add((c,m,i));}};
        b.OnLocalIceCandidate+=(c,m,i)=>{lock(bi){if(setup)a.AddRemoteIceCandidate(c,m,i);else bi.Add((c,m,i));}};
        a.OnMediaReady+=()=>ar=true;b.OnMediaReady+=()=>br=true;
        var offer=await a.CreateOfferAsync();var answer=await b.CreateAnswerAsync(offer);await a.SetRemoteAnswerAsync(answer);lock(ai)lock(bi){setup=true;foreach(var(c,m,i)in ai)b.AddRemoteIceCandidate(c,m,i);foreach(var(c,m,i)in bi)a.AddRemoteIceCandidate(c,m,i);}
        await Until(()=>ar&&br,"audio DTLS/SRTP media connected",30);a.SetMuted(true);Check(a.IsMuted,"microphone mute");a.SetMuted(false);Check(!a.IsMuted,"microphone unmute");await Task.Delay(1200);
    }
    sealed class Listener : ICallVideoMediaListener {public Action<long,string,string,int>? Ice;public bool Ready;public void OnIce(long gen,string candidate,string mid,int index)=>Ice?.Invoke(gen,candidate,mid,index);public void OnReady(long gen)=>Ready=true;public void OnError(long gen,string msg)=>Console.Error.WriteLine("Video test: "+msg);}
    static async Task VideoTest(){
        using var a=new LinuxVideo("testsrc2=size=320x240:rate=10");using var b=new LinuxVideo("testsrc2=size=320x240:rate=10");
        var al=new Listener();var bl=new Listener();var sinkA=new Sink();var sinkB=new Sink();a.SetListener(al);b.SetListener(bl);a.AttachRemote(sinkA);b.AttachRemote(sinkB);
        a.Initialize(1,()=>true);b.Initialize(1,()=>true);
        var iceA=new List<(string,string,int)>();var iceB=new List<(string,string,int)>();bool ready=false;
        al.Ice=(_,c,m,i)=>{lock(iceA){if(ready)b.AddIce(1,c,m,i);else iceA.Add((c,m,i));}};
        bl.Ice=(_,c,m,i)=>{lock(iceB){if(ready)a.AddIce(1,c,m,i);else iceB.Add((c,m,i));}};
        var offer=a.CreateOffer(1);var answer=b.CreateAnswer(1,offer);a.SetRemoteAnswer(1,answer);lock(iceA)lock(iceB){ready=true;foreach(var(c,m,i)in iceA)b.AddIce(1,c,m,i);foreach(var(c,m,i)in iceB)a.AddIce(1,c,m,i);}
        await Until(()=>al.Ready&&bl.Ready,"video DTLS/SRTP connection",30);
        a.StartCamera(1);b.StartCamera(1);await Until(()=>sinkA.Frames>=3&&sinkB.Frames>=3,"VP8 encode RTP decode both directions",40);
        a.StopCamera(1);Check(al.Ready&&bl.Ready,"camera stop preserves transport");
        using var denied=new LinuxVideo("testsrc2=size=320x240:rate=10");denied.Initialize(1,()=>false);bool blocked=false;try{denied.StartCamera(1);}catch(IOException){blocked=true;}Check(blocked,"camera consent gate enforced");
    }
    public static async Task<int> Engine(string directory,string[] args){
        using var protector=new LinuxProtector(directory);using var engine=new PeerEngine(directory,"Mint test peer",protector);
        var calls=new CallController(engine,new CallSettings(directory)){MediaFactory=new WebRtcCallMedia.Factory(),VideoMediaFactory=()=>new LinuxVideo(),VideoEnabled=true};
        engine.CallVideoSupport=()=>calls.VideoEnabled;engine.CallConnectReceived+=(peer,stream,_)=>CallChannel.AdoptIncoming(stream,peer,calls);engine.CallEngineOffline+=calls.OnOffline;
        int p=Array.IndexOf(args,"--port");engine.Start("0.0.0.0",p>=0?int.Parse(args[p+1]):43872,45879);
        Console.WriteLine("READY\t"+engine.Id+"\t"+Environment.ProcessId);
        string? line;while((line=Console.ReadLine())!=null){try{var a=line.Split('\t');switch(a[0]){
            case "STOP":calls.Shutdown();return 0;
            case "ADD":await engine.AddAddress(a[1]);break;
            case "PEERS":Console.WriteLine(JsonSerializer.Serialize(engine.Peers));break;
            case "CODE":Console.WriteLine("CODE\t"+engine.PairingCode(a[1]));break;
            case "VERIFY":engine.Verify(a[1],a[2]);break;
            case "SEND":engine.Queue(a[1],Encoding.UTF8.GetString(Convert.FromBase64String(a[2])));break;
            case "FILE":await engine.QueueFileFromPathAsync(a[1],a[2],a[3]);break;
            case "FAST":await engine.QueueFastFileAsync(a[1],a[2],a[3]);break;
            case "DOWNLOAD":await engine.DownloadToAsync(engine.Messages(a[1]).First(m=>m.Id==a[2]),a[3]);break;
            case "READ":engine.MarkRead(a[1]);break;
            case "MESSAGES":Console.WriteLine(JsonSerializer.Serialize(engine.Messages(a[1])));break;
            case "CALL":calls.StartCall(a[1],new Transport(engine,calls,a[1]),false,true);break;
            case "ACCEPT":await calls.AcceptAsync();break;
            case "HANGUP":calls.Hangup();break;
            case "CALLSTATE":Console.WriteLine(JsonSerializer.Serialize(calls.Snapshot()));break;
        }Console.WriteLine("END");}catch(Exception e){Console.WriteLine("ERROR\t"+e.Message);Console.WriteLine("END");}}
        calls.Shutdown();return 0;
    }
    sealed class Transport(PeerEngine engine,CallController calls,string peer):CallController.ITransportFactory{public CallController.ITransport Open(string id)=>CallChannel.OpenOutgoing(engine.OpenCallConnectionAsync(peer,id).GetAwaiter().GetResult(),peer,id,calls);}
}
