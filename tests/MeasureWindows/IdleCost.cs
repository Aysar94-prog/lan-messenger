using System.Diagnostics;
using System.Reflection;
using LanMessenger;

// Cost of three verified devices sitting idle with saved history and two shared groups, over real
// authenticated loopback connections. Also reports how long an idle contact's next message takes
// and whether presence survives the idle cadence. Uses only public API so it also builds on 3.1.
static class IdleCost
{
 public static async Task Run(string output,int history,int seconds)
 {
  var root=Path.GetFullPath(Path.Combine(output,"idle-"+Guid.NewGuid().ToString("N")));
  var names=new[]{"a","b","c"};
  var engines=names.Select(n=>new PeerEngine(Path.Combine(root,n),n,new TestProtector(Path.Combine(root,n)))).ToArray();
  try{
   var store=(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(engines[0])!;
   for(int i=0;i<history;i++)store.Add(new(Guid.NewGuid().ToString(),engines[1].Id,engines[0].Id,"Synthetic history "+i,PeerEngine.Now,"Seen"));
   engines[0].Rename("a");
   for(int i=0;i<3;i++)engines[i].Start("127.0.0."+(20+i),46982,46981);
   for(int i=0;i<3;i++)for(int j=0;j<3;j++)if(i!=j)await engines[i].AddAddress("127.0.0."+(20+j)+":46982");
   for(int i=0;i<3;i++)for(int j=0;j<3;j++)if(i!=j)engines[i].Verify(engines[j].Id,engines[i].PairingCode(engines[j].Id));
   foreach(var name in new[]{"one","two"})engines[0].CreateGroup(name,[engines[1].Id,engines[2].Id]);
   await Until(()=>engines.Skip(1).All(e=>e.Groups.Length==2),"groups shared");
   await Task.Delay(4000);
   using var self=Process.GetCurrentProcess();self.Refresh();
   var cpu=self.TotalProcessorTime;long allocated=GC.GetTotalAllocatedBytes(true);var clock=Stopwatch.StartNew();
   int offlineSamples=0,samples=0;
   while(clock.Elapsed.TotalSeconds<seconds){
    engines[0].MarkRead(engines[1].Id);_=engines[0].ConversationSummaries(); // What an open window does each second.
    await Task.Delay(1000);samples++;if(engines.Any(e=>e.Peers.Any(p=>!p.Online)))offlineSamples++;
   }
   self.Refresh();
   Console.WriteLine($"IDLE|history={history}|seconds={clock.Elapsed.TotalSeconds:F0}|cpuMs={(self.TotalProcessorTime-cpu).TotalMilliseconds:F0}|allocatedMB={(GC.GetTotalAllocatedBytes(true)-allocated)/1048576.0:F1}|offlineSamples={offlineSamples}/{samples}");
   var latencies=new List<double>();
   for(int i=0;i<10;i++){
    string text="idle-latency-"+i;var sent=new TaskCompletionSource();void Got(PeerEngine.Message m){if(m.Text==text)sent.TrySetResult();}
    engines[2].Received+=Got;clock.Restart();engines[1].Queue(engines[2].Id,text);await sent.Task.WaitAsync(TimeSpan.FromSeconds(20));
    latencies.Add(clock.Elapsed.TotalMilliseconds);engines[2].Received-=Got;await Task.Delay(300);
   }
   latencies.Sort();Console.WriteLine($"LATENCY|send-to-received|n=10|p50={latencies[5]:F1}ms|max={latencies[^1]:F1}ms");
  }finally{foreach(var e in engines)e.Dispose();}
 }
 static async Task Until(Func<bool> condition,string label){var end=DateTime.UtcNow.AddSeconds(30);while(!condition()){if(DateTime.UtcNow>end)throw new TimeoutException(label);await Task.Delay(100);}}
}
