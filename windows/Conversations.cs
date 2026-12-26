using System.Security.Cryptography;
using System.Text;
namespace LanMessenger;
public sealed partial class PeerEngine
{
    public const int MaxFileSize=1024*1024*1024;
    // Chunk size for every streamed read/write (local store, export, network) — attachments up to
    // MaxFileSize are never buffered whole in memory at any step; peak memory stays near this size.
    const int ChunkSize=3*1024*1024;
    static readonly byte[] AttachmentMagic=Encoding.ASCII.GetBytes("LMATCS1");
    // Members is the live, active roster — it shrinks when someone leaves and grows when the owner
    // adds someone, propagated to every active member via MEMBERSUPDATE (see PeerEngine.cs's
    // Deliver/Receive). MembersVersion is a plain monotonic counter, bumped by exactly 1 on every
    // such change; a receiving device only ever adopts a strictly greater version.
    // EverTransferredOwnership stays false for a group whose owner has never changed since creation —
    // exactly like MembersVersion==0, it keeps the wire shape (here, 5-field MEMBERSUPDATE) unchanged
    // for such a group so an unrelated, not-yet-updated device is genuinely unaffected. Once true, every
    // future update for this group sends the 6-field (owner-carrying) form, permanently — same one-way
    // shift as GROUP's own 6-vs-7-field split once MembersVersion>=1.
    public sealed record Group(string Id,string Owner,string Name,string[] Members,int MembersVersion=0,bool EverTransferredOwnership=false);
    Dictionary<string,Group> groups=[];
    HashSet<string> hidden=[];
    // Peer ids we've deleted and still owe a FORGET notice; groups we've left, keyed by the
    // owner id we still owe a LEAVE notice to (captured before the local group record is dropped).
    HashSet<string> forgotten=[];
    Dictionary<string,string> pendingLeaves=[];
    // Owner-only bookkeeping, never sent over the wire: ids who used to be a member of a group,
    // kept purely so the Members dialog can show them and offer Re-invite. Disjoint from the live
    // Members above (a departed id is removed from Members, not merely flagged here).
    Dictionary<string,HashSet<string>> departedHistory=[];
    // Owner-only: per group, the last MembersVersion each active member has acked. Drives Deliver's
    // broadcast/retry loop — a member whose acked version is behind the group's current version is
    // still owed either a first GROUP invite (never acked anything before) or a MEMBERSUPDATE.
    Dictionary<string,Dictionary<string,int>> memberAcked=[];
    // Test-only: makes this engine behave as if it predates group-membership changes entirely —
    // refuses CAPS and MEMBERSUPDATE while HELLO and ordinary messaging behave normally. Used by
    // tests/CsharpHarness and tests/PeerHarness.java to simulate a not-yet-updated peer without a
    // real legacy binary.
    public bool SimulateLegacyBuild;
    // Groups where I've handed off ownership and am waiting for every other active member to catch up
    // before my own departure completes — I stay the delivery/leave-acceptance authority for exactly
    // this one group until then, even though Group.Owner already (correctly) says someone else. See
    // PLAN-GROUP-OWNERSHIP-TRANSFER.md for why this can't be handed off to the new owner instead.
    HashSet<string> pendingOwnershipHandoff=[];
    public Group[] Groups {get{lock(gate)return groups.Values.Select(g=>g with{Members=g.Members.ToArray()}).ToArray();}}
    // True while my own departure from this group is deferred, waiting for every other active member
    // to catch up to a completed ownership handoff — the UI should show this instead of a normal chat.
    public bool PendingOwnershipHandoff(string groupId){lock(gate)return pendingOwnershipHandoff.Contains(groupId);}
    // Union of the live roster and the departed-history record, for the Members dialog — a departed
    // id no longer appears in Groups[].Members, so callers that want to show (and Re-invite) them
    // need this instead.
    public (string Id,bool Active)[] AllKnownMembers(string groupId)
    {
        lock(gate){
            if(!groups.TryGetValue(groupId,out var g))return [];
            var departed=departedHistory.TryGetValue(groupId,out var h)?h:[];
            return g.Members.Select(id=>(id,true)).Concat(departed.Select(id=>(id,false))).ToArray();
        }
    }
    public string DisplayName(string id){lock(gate)return id==Id?Name:groups.TryGetValue(id,out var g)?g.Name:peers.TryGetValue(id,out var p)?p.Name:"Device "+id[..Math.Min(8,id.Length)];}
    public string CreateGroup(string name,IEnumerable<string> members)
    {
        name=name.Trim();var ids=members.Append(Id).Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        using(WriteState()){if(name.Length is <1 or >50||ids.Length is <3 or >16||ids.Any(x=>x!=Id&&(!peers.TryGetValue(x,out var p)||!p.Trusted)))throw new IOException("Name the group and select 2–15 verified contacts.");
        var g=new Group(Guid.NewGuid().ToString(),Id,name,ids);groups.Add(g.Id,g);try{Save();}catch{groups.Remove(g.Id);throw;}Notify();return g.Id;}
    }
    bool AllowedGroup(string id,string sender)=>id.Length==0||(groups.TryGetValue(id,out var g)&&g.Members.Contains(Id)&&g.Members.Contains(sender));
    // Owner-side: a member has told us they left. This is never gated by anyone's capability — it's
    // a fact that already happened, not a request the owner can refuse. Removes them from the live
    // roster (shrinking it), records them in the separate departed history, and bumps the version so
    // Deliver's broadcast loop picks up every remaining active member automatically.
    void HandleLeave(string groupId,string memberId)
    {
        using(WriteState()){
            // Normally only the current owner accepts a LEAVE; while a handoff I started is still
            // pending, I also still accept one from anyone who hasn't caught up to it yet — otherwise
            // their departure would be silently dropped (see PLAN-GROUP-OWNERSHIP-TRANSFER.md).
            if(!groups.TryGetValue(groupId,out var g)||(g.Owner!=Id&&!pendingOwnershipHandoff.Contains(groupId))||!g.Members.Contains(memberId))return;
            var hadHistory=departedHistory.TryGetValue(groupId,out var set)&&set.Contains(memberId);
            groups[groupId]=g with{Members=g.Members.Where(x=>x!=memberId).ToArray(),MembersVersion=g.MembersVersion+1};
            if(!departedHistory.TryGetValue(groupId,out set))departedHistory[groupId]=set=[];
            set.Add(memberId);
            try{Save();}catch{groups[groupId]=g;if(!hadHistory)set.Remove(memberId);throw;}
        }
    }
    void AcceptGroup(string[] a,string sender,string fingerprint)
    {
        var members=a[5].Split(',');var name=Dec(a[4]);var version=a.Length==7?int.Parse(a[6]):0;
        using(WriteState()){
        if(!Trusted(sender,fingerprint)||!Uuid(a[2])||a[3]!=sender||name.Trim().Length==0||name.Length>50||members.Length>16||members.Distinct().Count()!=members.Length||members.Any(x=>!Uuid(x))||!members.Contains(Id)||!members.Contains(sender)||peers.ContainsKey(a[2])||a[2]==Id)throw new IOException("Invalid group invitation");
        if(groups.TryGetValue(a[2],out var old)){
            if(old.Owner!=sender||old.Name!=name)throw new IOException("Group membership cannot be replaced");
            if(version<=old.MembersVersion)return; // stale/duplicate retry; already at least this current
            groups[a[2]]=old with{Members=members,MembersVersion=version};try{Save();}catch{groups[a[2]]=old;throw;}
            return;
        }
        groups[a[2]]=new(a[2],sender,name,members,version);try{Save();}catch{groups.Remove(a[2]);throw;}}
    }
    // Update-only: applies only to a group the recipient already has a local record for. A stray or
    // late MEMBERSUPDATE for a group with no local record (departed, or never a member) is ignored,
    // same as an unknown group id is rejected elsewhere — only a GROUP frame ever creates a record.
    void HandleMembersUpdate(string[] a,string sender,string fingerprint)
    {
        if(!Uuid(a[2])||!int.TryParse(a[3],out var version))throw new IOException("Invalid membership update");
        var members=a[4].Split(',');
        // 6th field (owner) is new (ownership transfer); a 5-field frame from a pre-transfer build
        // means the owner hasn't changed. Once accepted, this receiver's own record of who the owner
        // is moves to whatever the frame says — the sender is still authorized by matching the OLD
        // (pre-adoption) owner below, exactly once, for this specific update.
        var newOwner=a.Length==6&&Uuid(a[5])?a[5]:null;
        using(WriteState()){
            if(!groups.TryGetValue(a[2],out var old))return;
            if(old.Owner!=sender||!Trusted(sender,fingerprint))return;
            if(version<=old.MembersVersion)return;
            if(members.Length>16||members.Distinct().Count()!=members.Length||members.Any(x=>!Uuid(x))||!members.Contains(Id)||!members.Contains(sender))return;
            if(newOwner!=null&&!members.Contains(newOwner))return;
            groups[a[2]]=old with{Members=members,MembersVersion=version,Owner=newOwner??old.Owner,EverTransferredOwnership=old.EverTransferredOwnership||newOwner!=null};try{Save();}catch{groups[a[2]]=old;throw;}
        }
    }
    int MemberAckedVersionLocked(string groupId,string peerId)=>memberAcked.TryGetValue(groupId,out var m)&&m.TryGetValue(peerId,out var v)?v:-1;
    // Owner-only view: the last MembersVersion a specific active member has acked, for the Members
    // dialog's sync-status display — -1 if never (they're not yet caught up to anything).
    public int MemberAckedVersion(string groupId,string peerId){lock(gate)return MemberAckedVersionLocked(groupId,peerId);}
    // Queries a peer live, every time — a past success is never trusted as durable proof, since the
    // same device could have been downgraded, reinstalled, or restored from a backup since. Returns
    // 0 (unsupported) for any failure: unreachable, connection error, or an invalid/missing reply —
    // which is exactly how a build that's never heard of CAPS also looks from here.
    async Task<int> QueryCapability(Peer peer)
    {
        try{
            using var c=await Connect(peer.Host,peer.Port);using var tls=identity.Wrap(c.GetStream());await identity.Authenticate(tls,false);
            var fp=SecureIdentity.Remote(tls);if(!Trusted(peer.Id,fp))return 0;
            await Write(tls,Hello());var hello=(await Read(tls)).Split('\t');if(!ValidHello(hello)||hello[2]!=peer.Id)return 0;
            if(await Read(tls)!="LM4\tREADY")return 0;
            await Write(tls,"LM4\tCAPS");var reply=(await Read(tls)).Split('\t');
            if(reply.Length!=3||reply[0]!="LM4"||reply[1]!="CAPS"||!int.TryParse(reply[2],out var v))return 0;
            return v;
        }catch{return 0;}
    }
    // The one real membership mutation — Re-invite and Accept-on-a-join-request both call this and
    // nothing else. Refuses outright (nothing mutated) unless every id that would end up in Members —
    // every current active member, plus whoever's being added — answers a fresh CAPS query, at this
    // exact moment, confirming support. Never gates an incoming LEAVE; leaving is handled separately
    // in HandleLeave and can never be refused.
    public async Task AddMember(string groupId,string memberId)
    {
        string[] toCheck;bool needV2;
        lock(gate){
            var g=groups[groupId];if(g.Owner!=Id)throw new IOException("Only the group owner can add a member.");
            if(g.Members.Contains(memberId))return;
            if(g.Members.Length>=16)throw new IOException("This group already has 16 members.");
            toCheck=[..g.Members,memberId];
            // Once a group has ever changed owners, its MEMBERSUPDATE wire shape has permanently
            // shifted to carry the owner field — anyone touched by a later growth must support that
            // too, not just the original (lower) bar ordinary growth alone requires.
            needV2=g.EverTransferredOwnership;
        }
        foreach(var id in toCheck.Where(x=>x!=Id)){
            Peer? p;lock(gate)p=peers.TryGetValue(id,out var found)?found:null;
            if(p is null)throw new IOException("Every member must already be a verified contact.");
            var v=await QueryCapability(p);
            if(v<1||(needV2&&v<2))throw new IOException($"Can't change this group's membership: {p.Name} hasn't updated to a version that supports it.");
        }
        using(WriteState()){
            var g=groups[groupId];if(g.Owner!=Id)throw new IOException("Only the group owner can add a member.");
            if(g.Members.Contains(memberId))return;
            if(g.Members.Length>=16)throw new IOException("This group already has 16 members.");
            groups[groupId]=g with{Members=[..g.Members,memberId],MembersVersion=g.MembersVersion+1};
            // Whether brand-new or returning, whoever's added needs a fresh first-time GROUP invite,
            // not a MEMBERSUPDATE — a returning member deleted their own local record when they left
            // (that's how leaving works), so any stale acked-version from before they left must not
            // make Deliver() think they already have a live copy to merely update.
            int? oldAck=memberAcked.TryGetValue(groupId,out var m)&&m.TryGetValue(memberId,out var v)?v:null;
            m?.Remove(memberId);
            try{Save();}catch{groups[groupId]=g;if(oldAck is int restore)m![memberId]=restore;throw;}
        }
        Notify();WakeDelivery();
    }
    // How often each conversation was cleared or deleted. A file can take minutes to prepare; one that was
    // being prepared at that moment belongs to what was cleared and must not be sent afterwards.
    readonly Dictionary<string,int> clears=[];
    void CountClear(string conversation)=>clears[conversation]=clears.GetValueOrDefault(conversation)+1;
    void CheckNotCleared(string conversation,int before){if(clears.GetValueOrDefault(conversation)!=before)throw new IOException("This chat was cleared while the message was being prepared, so it was not sent.");}
    // Who a new message goes to. After everybody else has left a group there is nobody, and a message
    // without a recipient would be stored nowhere.
    (string[] To,string Group,int Clears) SendTarget(string conversation)
    {
        lock(gate){
            int before=clears.GetValueOrDefault(conversation);
            if(!groups.TryGetValue(conversation,out var group))return peers.ContainsKey(conversation)?([conversation],"",before):throw new IOException("Choose a conversation first.");
            var to=group.Members.Where(x=>x!=Id).ToArray();
            return to.Length>0?(to,group.Id,before):throw new IOException("Nobody else is in this group now, so this was not sent.");
        }
    }
    public void QueueFile(string conversation,string name,byte[] data)=>QueueFile(conversation,"",name,data);
    public void QueueFile(string conversation,string caption,string name,byte[] data)
        =>Task.Run(()=>QueueContentAsync(conversation,caption,SafeFileName(name),new MemoryStream(data),data.Length,null)).GetAwaiter().GetResult();
    // Streams straight from disk into the encrypted attachment store — the file is never held
    // whole in memory, so this is what a large (up to 1 GB) attachment must go through.
    // `displayName` lets the caller keep whatever name it already showed the user in the draft
    // preview (e.g. a camera capture's generated name) instead of always re-deriving one from
    // the source path.
    public async Task QueueFileFromPathAsync(string conversation,string caption,string sourcePath,Action<long>? onProgress=null,string? displayName=null)
    {
        var info=new FileInfo(sourcePath);if(!info.Exists)throw new IOException("File not found.");
        var name=SafeFileName(displayName??Path.GetFileName(sourcePath));
        if(info.Length>MaxFileSize)throw new IOException($"Files must be {MaxFileSize/1024/1024} MB or smaller.");
        await QueueContentAsync(conversation,caption,name,File.OpenRead(sourcePath),(int)info.Length,onProgress);
    }
    // `explicitId` lets a caller allocate the message id itself before calling in, needed when
    // the id must also appear inside the attachment's filename (Voice Messages' marked
    // `voice-<message-id>.lanvoice.wav` — see VoiceDrafts.cs SendVoiceDraft). Every other
    // caller leaves it null and gets a freshly generated id, unchanged from before.
    async Task QueueContentAsync(string conversation,string text,string fileName,Stream? data,int declaredSize,Action<long>? onProgress,string? explicitId=null,string? expectedHash=null)
    {
        text=text.Trim();if(text.Length>2000||(data==null&&text.Length==0)){data?.Dispose();throw new IOException("Messages must contain 1–2000 characters.");}
        if(data!=null&&declaredSize>MaxFileSize){data.Dispose();throw new IOException($"Files must be {MaxFileSize/1024/1024} MB or smaller.");}
        string[] recipients;string groupId;int before;
        try{(recipients,groupId,before)=SendTarget(conversation);}catch{data?.Dispose();throw;}
        var id=explicitId??Guid.NewGuid().ToString();var at=Now;var hash="";
        if(data!=null)using(data){
            var placeholder=new Message(id,Id,recipients[0],text,at,"Queued",groupId,fileName,declaredSize,"");
            hash=await StoreAttachmentStream(placeholder,data,declaredSize,onProgress);
            if(expectedHash!=null&&hash!=expectedHash){try{File.Delete(AttachmentPath(placeholder));}catch{}throw new IOException("The saved file is damaged or has changed.");}
        }
        var signature=groupId.Length>0?Convert.ToBase64String(identity.Sign(CanonicalBytes(id,groupId,Id,at,text,fileName,declaredSize,hash))):"";
        var batch=recipients.Select(to=>new Message(id,Id,to,text,at,"Queued",groupId,fileName,declaredSize,hash,signature,groupId.Length>0)).ToArray();
        using(WriteState())try{CheckNotCleared(conversation,before);messages.AddRange(batch);Save();}catch{messages.RemoveAll(m=>m.Id==id&&m.From==Id);if(fileName.Length>0)try{File.Delete(AttachmentPath(batch[0]));}catch{}throw;}
        Notify();WakeDelivery();
    }
    public void ClearConversation(string conversation)
    {
        using(WriteState()){CountClear(conversation);var removed=messages.Where(m=>m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation||m.To==conversation).ToArray();
        var old=messages.ToArray();var oldHidden=hidden.ToArray();foreach(var m in removed)hidden.Add(m.From+"/"+m.Id);messages.RemoveAll(m=>removed.Contains(m));
        try{Save();}catch{messages.Clear();messages.AddRange(old);hidden.Clear();hidden.UnionWith(oldHidden);throw;}
        Save(); // Replace the backup too; cleared content must not return on recovery.
        foreach(var m in removed.Where(m=>m.FileName.Length>0))DeleteTransfer(m);}
        Notify();
    }
    // Like ClearConversation, but also forgets the contact or leaves the group so it drops off the
    // list entirely. A forgotten peer that reappears on the LAN shows up as a brand-new, unverified
    // device — chatting again requires comparing safety codes from scratch. A forget/leave notice
    // is queued for delivery whenever the other side is next reachable (see Deliver).
    public void DeleteConversation(string conversation)
    {
        using(WriteState()){
            CountClear(conversation);
            var removed=messages.Where(m=>m.GroupId.Length>0?m.GroupId==conversation:m.From==conversation||m.To==conversation).ToArray();
            var oldMessages=messages.ToArray();var oldHidden=hidden.ToArray();
            peers.TryGetValue(conversation,out var oldPeer);groups.TryGetValue(conversation,out var oldGroup);
            trustedCallGrants.TryGetValue(conversation,out var oldGrant);
            var wasForgotten=forgotten.Contains(conversation);var hadPendingLeave=pendingLeaves.ContainsKey(conversation);
            foreach(var m in removed)hidden.Add(m.From+"/"+m.Id);
            messages.RemoveAll(m=>removed.Contains(m));
            if(oldPeer!=null){peers.Remove(conversation);trustedCallGrants.Remove(conversation);forgotten.Add(conversation);}
            if(oldGroup!=null){groups.Remove(conversation);pendingLeaves[conversation]=oldGroup.Owner;}
            try{Save();}
            catch{
                messages.Clear();messages.AddRange(oldMessages);hidden.Clear();hidden.UnionWith(oldHidden);
                if(oldPeer!=null){peers[conversation]=oldPeer;if(oldGrant.Fingerprint is not null)trustedCallGrants[conversation]=oldGrant;if(!wasForgotten)forgotten.Remove(conversation);}
                if(oldGroup!=null){groups[conversation]=oldGroup;if(!hadPendingLeave)pendingLeaves.Remove(conversation);}
                throw;
            }
            Save(); // Replace the backup too; deleted content must not return on recovery.
            foreach(var m in removed.Where(m=>m.FileName.Length>0))DeleteTransfer(m);
            if(oldPeer!=null)SetPeerAvatar(conversation,null);
        }
        Notify();WakeDelivery();
    }
    // Wipes every conversation, contact and group — everything except this device's own identity,
    // display name and profile picture. Every forgotten contact still gets a queued forget notice.
    public void DeleteAllData()
    {
        using(WriteState()){
            foreach(var id in peers.Keys.Concat(groups.Keys))CountClear(id);
            var oldMessages=messages.ToArray();var oldHidden=hidden.ToArray();
            var oldPeers=new Dictionary<string,Peer>(peers);var oldGroups=new Dictionary<string,Group>(groups);
            var oldForgotten=forgotten.ToArray();var oldPendingLeaves=new Dictionary<string,string>(pendingLeaves);
            var oldDeparted=departedHistory.ToDictionary(kv=>kv.Key,kv=>new HashSet<string>(kv.Value));
            var oldAcked=memberAcked.ToDictionary(kv=>kv.Key,kv=>new Dictionary<string,int>(kv.Value));
            var oldPendingHandoff=new HashSet<string>(pendingOwnershipHandoff);
            var oldVoiceDrafts=new Dictionary<string,VoiceDraft>(voiceDrafts);
            var oldTrustedCalls=new Dictionary<string,(string Fingerprint,int Mask)>(trustedCallGrants);
            var withFiles=messages.Where(m=>m.FileName.Length>0).ToArray();
            messages.Clear();groups.Clear();hidden.Clear();departedHistory.Clear();memberAcked.Clear();pendingOwnershipHandoff.Clear();voiceDrafts.Clear();trustedCallGrants.Clear();
            foreach(var id in oldPeers.Keys)forgotten.Add(id);
            peers.Clear();
            try{Save();}
            catch{
                messages.AddRange(oldMessages);hidden.UnionWith(oldHidden);
                foreach(var kv in oldPeers)peers[kv.Key]=kv.Value;foreach(var kv in oldGroups)groups[kv.Key]=kv.Value;
                foreach(var kv in oldDeparted)departedHistory[kv.Key]=kv.Value;foreach(var kv in oldAcked)memberAcked[kv.Key]=kv.Value;
                pendingOwnershipHandoff.UnionWith(oldPendingHandoff);
                foreach(var kv in oldVoiceDrafts)voiceDrafts[kv.Key]=kv.Value;
                foreach(var kv in oldTrustedCalls)trustedCallGrants[kv.Key]=kv.Value;
                forgotten.Clear();forgotten.UnionWith(oldForgotten);pendingLeaves.Clear();foreach(var kv in oldPendingLeaves)pendingLeaves[kv.Key]=kv.Value;
                throw;
            }
            Save();
            foreach(var m in withFiles)DeleteTransfer(m);
            // Final sweep for anything orphaned (e.g. a crash before an earlier cleanup finished).
            // Own avatar.sec and identity.sec are siblings of these two folders, never touched.
            try{Directory.Delete(Path.Combine(Path.GetDirectoryName(file)!,"attachments"),true);}catch{}
            try{Directory.Delete(Path.Combine(Path.GetDirectoryName(file)!,"avatars"),true);}catch{}
            try{Directory.Delete(Path.Combine(Path.GetDirectoryName(file)!,"voice-drafts"),true);}catch{}
        }
        Notify();WakeDelivery();
    }
    // Owner-only: brings a departed member back. Same underlying action as AddMember — a fresh
    // capability check, live, every time — just triggered from the Members dialog instead of an
    // incoming join request.
    public Task ReinviteMember(string groupId,string memberId)
    {
        lock(gate)if(groups[groupId].Owner!=Id)throw new IOException("Only the group owner can re-invite a member.");
        return AddMember(groupId,memberId);
    }
    // Owner-only: hands off ownership to another current active member. Requires everyone (not just
    // the incoming owner) to answer a fresh, live CAPS>=2 query — once transferred, every member needs
    // to understand the owner-carrying MEMBERSUPDATE form to keep converging, not just the incoming
    // owner. Also requires nobody still awaiting their very first invite: the GROUP frame requires its
    // claimed owner to equal whoever is actually connecting, so there is no way to deliver a first-time
    // invite "on behalf of" a different owner during a pending handoff.
    // My own local record of who owns the group flips immediately (everyone else adopts this the
    // normal way), but I stay the delivery/leave-acceptance authority for this one group — via
    // pendingOwnershipHandoff — until every other active member has caught up; only then does my own
    // departure (queuing LEAVE to the new owner, same as any other leave) actually happen. See
    // PLAN-GROUP-OWNERSHIP-TRANSFER.md.
    public async Task TransferOwnership(string groupId,string newOwnerId)
    {
        string[] toCheck;
        lock(gate){
            var g=groups[groupId];if(g.Owner!=Id)throw new IOException("Only the group owner can transfer ownership.");
            if(newOwnerId==Id||!g.Members.Contains(newOwnerId))throw new IOException("Choose another current member of the group.");
            if(g.Members.Any(m=>m!=Id&&MemberAckedVersionLocked(groupId,m)<0))throw new IOException("Wait for every member to finish joining before transferring ownership.");
            toCheck=g.Members;
        }
        foreach(var id in toCheck.Where(x=>x!=Id)){
            Peer? p;lock(gate)p=peers.TryGetValue(id,out var found)?found:null;
            if(p is null)throw new IOException("Every member must already be a verified contact.");
            if(await QueryCapability(p)<2)throw new IOException($"Can't transfer ownership: {p.Name} hasn't updated to a version that supports it.");
        }
        using(WriteState()){
            var g=groups[groupId];if(g.Owner!=Id)throw new IOException("Only the group owner can transfer ownership.");
            if(!g.Members.Contains(newOwnerId))throw new IOException("Choose another current member of the group.");
            var hadPending=pendingOwnershipHandoff.Add(groupId);
            groups[groupId]=g with{Owner=newOwnerId,MembersVersion=g.MembersVersion+1,EverTransferredOwnership=true};
            try{Save();}catch{groups[groupId]=g;if(hadPending)pendingOwnershipHandoff.Remove(groupId);throw;}
        }
        Notify();WakeDelivery();
    }
    // Called after recording a member's ack for a group that might be mid ownership-handoff —
    // completes my own deferred departure once every other current active member has caught up.
    void CheckOwnershipHandoffConvergence(string groupId)
    {
        bool converged;
        if(!PendingOwnershipHandoff(groupId))return;
        using(WriteState()){
            if(!pendingOwnershipHandoff.Contains(groupId))return;
            if(!groups.TryGetValue(groupId,out var g))return;
            converged=g.Members.Where(x=>x!=Id).All(m=>MemberAckedVersionLocked(groupId,m)>=g.MembersVersion);
            if(converged){var had=pendingOwnershipHandoff.Remove(groupId);try{Save();}catch{if(had)pendingOwnershipHandoff.Add(groupId);throw;}}
        }
        if(converged)DeleteConversation(groupId);
    }
    public static string SafeFileName(string name)
    {
        name=name.Replace('\\','/').Split('/').Last();name=new string(name.Where(c=>c>=32&&!"<>:\"/\\|?*".Contains(c)).ToArray()).Trim().Trim('.');return name.Length==0?"attachment":name[..Math.Min(120,name.Length)];
    }
    static void ValidateFile(string name,long size,string hash)
    {
        if(size<0||size>MaxFastFileSize||(name.Length==0?(size!=0||hash.Length!=0):(name!=SafeFileName(name)||hash.Length!=64||hash.Any(c=>!"0123456789abcdef".Contains(c)))))throw new IOException("Invalid attachment metadata");
    }
    string AttachmentPath(Message m){if(!Uuid(m.From)||!Uuid(m.Id))throw new IOException("Invalid attachment ID");return Path.Combine(Path.GetDirectoryName(file)!,"attachments",m.From+"-"+m.Id+".sec");}
    // Encrypts a stream of plaintext into the attachment file without ever buffering the whole
    // content in memory — required now that attachments can be up to 1 GB. A random per-attachment
    // AES-256-CBC key/IV (itself wrapped by the small, one-shot OS storage protector) replaces
    // protecting the whole blob at once. This is confidentiality-only at rest (no per-chunk
    // authentication); the existing end-to-end SHA-256 hash still catches corruption/tampering,
    // same as before, and the TLS channel content travels over is itself authenticated.
    // `totalBytes` is read as an exact count, not "until EOF" — required for a network source,
    // which has no natural end-of-stream mid-connection (more protocol frames follow after it).
    // A FileStream/MemoryStream source works the same way since its length is already known too.
    async Task<string> StoreAttachmentStream(Message m,Stream source,long totalBytes,Action<long>? onProgress,string? destination=null)
    {
        var path=destination??AttachmentPath(m);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        using var aes=Aes.Create();aes.KeySize=256;aes.GenerateKey();aes.GenerateIV();
        var header=protector.Protect([..aes.Key,..aes.IV]);
        using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);long total=0;
        try{
        using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write))
        {
            f.Write(AttachmentMagic);
            var lengthBytes=BitConverter.GetBytes(header.Length);if(BitConverter.IsLittleEndian)Array.Reverse(lengthBytes);
            f.Write(lengthBytes);f.Write(header);
            using(var crypto=new CryptoStream(f,aes.CreateEncryptor(),CryptoStreamMode.Write,leaveOpen:true))
            {
                var buffer=new byte[ChunkSize];
                while(total<totalBytes)
                {
                    int want=(int)Math.Min(ChunkSize,totalBytes-total);
                    int n=await source.ReadAsync(buffer.AsMemory(0,want));
                    if(n<=0)throw new EndOfStreamException("Attachment transfer ended early");
                    sha.AppendData(buffer,0,n);await crypto.WriteAsync(buffer.AsMemory(0,n));
                    total+=n;onProgress?.Invoke(total);
                }
                await crypto.FlushFinalBlockAsync();
            }
            f.Flush(true);
        }
        try{File.Move(tmp,path,true);}catch{try{File.Delete(tmp);}catch{}throw;}
        return Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
        }finally{try{File.Delete(tmp);}catch{}}
    }
    void StoreAttachment(Message m,byte[] data)=>StoreAttachmentStream(m,new MemoryStream(data),data.Length,null).GetAwaiter().GetResult();
    static bool IsStreamedFormat(FileStream file)
    {
        if(file.Length<AttachmentMagic.Length)return false;
        var head=new byte[AttachmentMagic.Length];int read=file.Read(head,0,head.Length);file.Position=0;
        return read==head.Length&&head.AsSpan().SequenceEqual(AttachmentMagic);
    }
    // Opens the attachment's decrypted plaintext as a stream, transparently handling both the
    // current streaming format and attachments stored by versions before it (a single whole-file
    // Unprotect — the only way to read those, since they predate the per-attachment key/IV header).
    Stream OpenAttachmentPlaintext(string path)
    {
        var f=OpenStored(path);
        if(!IsStreamedFormat(f)){f.Dispose();return new MemoryStream(protector.Unprotect(File.ReadAllBytes(path)));}
        f.Position=AttachmentMagic.Length;
        var lengthBytes=new byte[4];f.ReadExactly(lengthBytes);if(BitConverter.IsLittleEndian)Array.Reverse(lengthBytes);int headerLen=BitConverter.ToInt32(lengthBytes);
        if(headerLen<1||headerLen>65536)throw new IOException("Invalid attachment header");var header=new byte[headerLen];f.ReadExactly(header);
        var raw=protector.Unprotect(header);
        using var aes=Aes.Create();aes.KeySize=256;aes.Key=raw[..32];aes.IV=raw[32..48];
        return new CryptoStream(f,aes.CreateDecryptor(),CryptoStreamMode.Read);
    }
    // Small attachments and callers that need a byte[] (thumbnails, exports below a threshold,
    // tests). Not used for the actual network send/receive path — that streams, see below.
    public byte[] ReadAttachment(Message m)
    {
        using var plain=OpenContent(m);
        using var buffer=new MemoryStream();plain.CopyTo(buffer);var data=buffer.ToArray();
        if(data.Length!=m.FileSize||SecureIdentity.Hash(data)!=m.FileHash)throw new IOException("Attachment integrity check failed");
        return data;
    }
    // Decrypts straight to `destination` (e.g. an exported file on disk, or the network) without
    // ever buffering the whole attachment in memory. Verifies size+hash only once fully streamed,
    // matching ReadAttachment's guarantee.
    async Task ReadAttachmentStream(Message m,Stream destination,Action<long>? onProgress)
    {
        var path=AttachmentPath(m);
        using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);long total=0;
        using(var plain=OpenContent(m))
        {
            var buffer=new byte[ChunkSize];int n;
            while((n=await plain.ReadAsync(buffer))>0)
            {
                sha.AppendData(buffer,0,n);await destination.WriteAsync(buffer.AsMemory(0,n));
                total+=n;onProgress?.Invoke(total);
            }
        }
        if(total!=m.FileSize||Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant()!=m.FileHash)throw new IOException("Attachment integrity check failed");
    }
    // Exports an attachment straight to a destination file on disk, streaming (no full in-memory
    // buffer) so a near-1 GB export doesn't require the whole thing in RAM either.
    public async Task ExportAttachmentAsync(Message m,string destinationPath,Action<long>? onProgress=null)
    {
        var tmp=destinationPath+".lmtmp";
        try{await using(var dest=new FileStream(tmp,FileMode.Create,FileAccess.Write))await ReadAttachmentStream(m,dest,onProgress);File.Move(tmp,destinationPath,true);}
        catch{try{File.Delete(tmp);}catch{}throw;}
    }
    static async Task<byte[]> ReadBytes(Stream stream,int count){var data=new byte[count];using var timeout=new CancellationTokenSource(TransferTimeout(count));await stream.ReadExactlyAsync(data,timeout.Token);return data;}
}
