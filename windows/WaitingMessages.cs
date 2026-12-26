namespace LanMessenger;

// Messages from this device that somebody has not received yet: who they wait for, why, and how to
// take them back. Android has the same rules in its own WaitingMessages class.
public enum WaitReason{Sending,NotAContact,KeyChanged,NotVerified,NotInGroup,ThisDeviceOffline,Offline,NotVerifiedByThem,Refused,Trying}
public sealed record WaitingRecipient(string Id,string Name,WaitReason Reason);
// Reached: members who confirmed a group message. Unconfirmed: a send was cut off after the message
// left, or a member picked it up from this device by group sync, so somebody may have it already.
// Earlier: it was already waiting when the app started, so a cut-off send may have been forgotten.
public sealed record WaitingMessage(PeerEngine.Message Message,string Conversation,string Name,WaitingRecipient[] Waiting,int Reached,bool Unconfirmed,bool Earlier=false)
{
    public bool Group=>Message.GroupId.Length>0;
    public bool Sending=>Waiting.Any(w=>w.Reason==WaitReason.Sending);
    public bool Attention=>Waiting.Any(w=>w.Reason is WaitReason.NotAContact or WaitReason.KeyChanged or WaitReason.NotVerified or WaitReason.NotInGroup or WaitReason.NotVerifiedByThem or WaitReason.Refused);
    public bool CanEdit=>Message.FileName.Length==0;
    static string Why(WaitReason reason)=>reason switch{
        WaitReason.Sending=>"sending now",WaitReason.NotAContact=>"no longer in your contacts",WaitReason.KeyChanged=>"security key changed",
        WaitReason.NotVerified=>"not verified",WaitReason.NotInGroup=>"no longer in this group",WaitReason.ThisDeviceOffline=>"this device is offline",
        WaitReason.Offline=>"offline",WaitReason.NotVerifiedByThem=>"online, but has not verified this device yet",WaitReason.Refused=>"online, but did not confirm it",_=>"connecting"};
    public string Detail
    {
        get{
            if(!Group)return Waiting[0].Name+": "+Why(Waiting[0].Reason);
            bool same=Waiting.All(w=>w.Reason==Waiting[0].Reason);
            var names=same?string.Join(", ",Waiting.Select(w=>w.Name))+" ("+Why(Waiting[0].Reason)+")":string.Join(", ",Waiting.Select(w=>w.Name+" ("+Why(w.Reason)+")"));
            return (Reached>0?$"{Reached} of {Reached+Waiting.Length} have it. ":"")+"Waiting for "+names;
        }
    }
    // What removing it really does. Members of a group pass messages on to each other, so once one
    // of them has it this device can no longer stop it.
    public string Consequence
    {
        get{
            var file=Message.FileName.Length>0&&(Reached>0||Unconfirmed||Earlier)?" Anyone who has not downloaded the file yet may no longer be able to.":"";
            if(!Group)return Unconfirmed?$"The last attempt was cut off, so {Name} may already have it. It will not be sent again."+file:Earlier?$"{Name} has not confirmed receiving it, but it may already have arrived. It will not be sent again."+file:$"{Name} has not received it and will not get it.";
            if(Reached>0)return $"{Reached} of {Reached+Waiting.Length} members already have it and keep it. This device stops sending it, but their devices can still pass it on to the rest."+file;
            if(Unconfirmed)return "A member may already have it. This device stops sending it, but a device that has it can still pass it on to the rest."+file;
            if(Earlier)return "Nobody in the group has confirmed receiving it, but a member may already have it. This device stops sending it, but a device that has it can still pass it on."+file;
            return "Nobody in the group has received it, so nobody will get it.";
        }
    }
}

public sealed partial class PeerEngine
{
    // All of these are guarded by gate. A send is claimed in the same step that checks the message still
    // exists, so a message is either taken back before it leaves or reported as being sent.
    readonly List<(string Id,string To)> sendingNow=[];
    readonly HashSet<(string Id,string To)> unconfirmed=[];
    readonly HashSet<string> cancelling=[];
    // Messages that were already waiting when the app started.
    readonly HashSet<string> fromEarlierRun=[];
    // What the other side last answered: a message it closed the connection on, and contacts who
    // still have to verify this device. Both only explain a wait; every message is still retried.
    // The number is the order of the last refusal, so that retries take turns.
    readonly Dictionary<(string Id,string To),long> refused=[];long refusals;
    readonly HashSet<string> notVerifiedByThem=[];
    // Reads the answer that follows the greeting.
    bool Ready(string peerId,string answer){lock(gate){if(answer=="LM4\tPAIR")notVerifiedByThem.Add(peerId);else if(answer=="LM4\tREADY")notVerifiedByThem.Remove(peerId);}return answer=="LM4\tREADY";}

    // relay: a group member asked for what it is missing, so there may be no row of its own.
    bool BeginSend(string id,string to,bool relay=false)
    {
        lock(gate){
            if(cancelling.Contains(id)||!messages.Any(m=>m.From==Id&&m.Id==id&&(relay||m.To==to)))return false;
            sendingNow.Add((id,to));unconfirmed.Add((id,to));return true;
        }
    }
    void EndSend(string id,string to,bool confirmed){lock(gate){sendingNow.Remove((id,to));if(confirmed){unconfirmed.Remove((id,to));refused.Remove((id,to));}}}

    // Messages rather than recipients: one group message to five absent people is one entry.
    public int WaitingCount{get{lock(gate){HashSet<string>? ids=null;foreach(var m in messages)if(m.Status=="Queued"&&m.From==Id)(ids??=[]).Add(m.Id);return ids?.Count??0;}}}

    // Two contacts or groups can carry the same name; the short id is what tells them apart.
    public string DistinctName(string id)
    {
        lock(gate){
            var name=DisplayName(id);bool twin=peers.Values.Any(p=>p.Id!=id&&p.Name==name)||groups.Values.Any(g=>g.Id!=id&&g.Name==name);
            return twin?name+" · "+id[..Math.Min(8,id.Length)]:name;
        }
    }
    public WaitingMessage[] WaitingMessages()
    {
        bool running=Running;
        lock(gate){
            var ids=messages.Where(m=>m.Status=="Queued"&&m.From==Id).Select(m=>m.Id).ToHashSet();
            unconfirmed.RemoveWhere(u=>!ids.Contains(u.Id)&&!sendingNow.Contains(u));
            foreach(var r in refused.Keys.Where(r=>!ids.Contains(r.Id)).ToArray())refused.Remove(r);if(ids.Count==0)return [];
            WaitReason Why(Message m)
            {
                if(sendingNow.Contains((m.Id,m.To)))return WaitReason.Sending;
                if(!peers.TryGetValue(m.To,out var p))return WaitReason.NotAContact;
                if(m.GroupId.Length>0&&(!groups.TryGetValue(m.GroupId,out var g)||!g.Members.Contains(m.To)))return WaitReason.NotInGroup;
                return p.KeyChanged?WaitReason.KeyChanged:!p.Trusted?WaitReason.NotVerified:!running?WaitReason.ThisDeviceOffline:!p.Online?WaitReason.Offline:notVerifiedByThem.Contains(m.To)?WaitReason.NotVerifiedByThem:refused.ContainsKey((m.Id,m.To))?WaitReason.Refused:WaitReason.Trying;
            }
            return messages.Where(m=>m.From==Id&&ids.Contains(m.Id)).GroupBy(m=>m.Id).Select(rows=>{
                var first=rows.First();var conversation=first.GroupId.Length>0?first.GroupId:first.To;
                return new WaitingMessage(first,conversation,DistinctName(conversation),
                    rows.Where(m=>m.Status=="Queued").Select(m=>new WaitingRecipient(m.To,DistinctName(m.To),Why(m))).ToArray(),
                    rows.Count(m=>m.Status!="Queued"),unconfirmed.Any(u=>u.Id==rows.Key),fromEarlierRun.Contains(rows.Key));
            }).OrderByDescending(w=>w.Message.Time).ToArray();
        }
    }
    bool Gone(string id){lock(gate)return !messages.Any(m=>m.From==Id&&m.Id==id);}
    public WaitingMessage? Waiting(string id)=>WaitingMessages().FirstOrDefault(w=>w.Message.Id==id);

    // Stops sending a message and removes it from this device. Throws only while the message is still
    // waiting. Returns a warning when it is gone but the backup copy could not be replaced yet.
    public string? CancelWaiting(string id)
    {
        const string busy="This message is being sent right now. Try again in a moment.";
        void MustWait(){if(!messages.Any(m=>m.From==Id&&m.Id==id&&m.Status=="Queued"))throw new IOException("This message is no longer waiting. It has been delivered or removed.");}
        lock(gate){MustWait();if(!cancelling.Add(id))throw new IOException(busy);}
        // Saving lets go of the gate while other threads still see the message; cancelling keeps a
        // delivery from claiming it in between.
        try{
            // A send normally takes a few milliseconds, so one in progress is given a moment to end.
            for(int i=0;;i++){lock(gate)if(!sendingNow.Any(s=>s.Id==id)){MustWait();break;}if(i==30)throw new IOException(busy);Thread.Sleep(50);}
            try{DeleteMessage(Id,id);return null;}
            catch(Exception)when(Gone(id)){return "The message was removed, but the backup copy of your history could not be updated. That happens with the next change.";}
        }
        finally{lock(gate)cancelling.Remove(id);}
    }
}
