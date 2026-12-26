namespace LanMessenger;

// Decides, per contact, when a delivery pass is worth a TLS connection. Pending work always runs
// immediately; an idle contact is only probed (certificate, presence, group sync) every IdleMs.
// IdleMs stays well inside the 12 s presence window, so a contact whose UDP announcements are
// blocked in one direction still shows as online.
public sealed class DeliveryPacing
{
    public const long IdleMs=7500, RetryMs=2000;
    readonly object gate=new();
    readonly Dictionary<string,long> nextProbe=[];
    // Returns whether to run at all, and whether that run includes the idle probe.
    public (bool Run,bool Probe) Claim(string peer,long now,bool work,bool mustProbe)
    {
        lock(gate){
            bool probe=mustProbe||!nextProbe.TryGetValue(peer,out var due)||now>=due;
            if(probe)nextProbe[peer]=now+IdleMs;
            return (probe||work,probe);
        }
    }
    // A contact that is announcing itself but did not answer is retried soon; one that is away is
    // left to the idle cadence until it announces itself again.
    public void ProbeFailed(string peer,long now,bool online){if(online)lock(gate)nextProbe[peer]=now+RetryMs;}
    public void Reset(string peer){lock(gate)nextProbe.Remove(peer);}
    public void Clear(){lock(gate)nextProbe.Clear();}
}

public sealed partial class PeerEngine
{
    readonly DeliveryPacing deliveryPacing=new();
    long deliveryPasses,deliveryProbes;
    // Diagnostics for tests and measurements only.
    public long DeliveryPasses=>Interlocked.Read(ref deliveryPasses);
    public long DeliveryProbes=>Interlocked.Read(ref deliveryProbes);

    // One scan of the saved state for every contact that is still owed something.
    HashSet<string> PeersWithWork()
    {
        lock(gate){
            var work=new HashSet<string>();
            foreach(var m in messages){
                if(m.Status=="Queued"){if(m.From==Id)work.Add(m.To);}
                else if(m.Status=="Read"&&m.To==Id)work.Add(m.From);
            }
            foreach(var g in groups.Values)if(g.Owner==Id||pendingOwnershipHandoff.Contains(g.Id))
                foreach(var member in g.Members)if(member!=Id&&MemberAckedVersionLocked(g.Id,member)<g.MembersVersion)work.Add(member);
            // Content, receipts and rosters only ever go to a contact we have verified; the idle
            // probe covers everyone else until then.
            work.RemoveWhere(id=>!peers.TryGetValue(id,out var p)||!p.Trusted);
            work.UnionWith(forgotten);work.UnionWith(pendingLeaves.Values);
            return work;
        }
    }
}
