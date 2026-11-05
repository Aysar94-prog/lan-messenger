using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using LanMessenger;

// Real authenticated loopback traffic, synthetic histories and portable test protection.
// No artificial gate ownership or injected writer delay.
static class StorageTraffic
{
 static readonly BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Field(object o,string n)=>o.GetType().GetField(n,Flags)!.GetValue(o)!;
 static void Report(string stage,IEnumerable<double> values){var a=values.Order().ToArray();if(a.Length==0)throw new Exception("No samples: "+stage);Console.WriteLine($"TRAFFIC|{stage}|n={a.Length}|p50={a[a.Length/2]:F3}|p95={a[(int)Math.Ceiling(a.Length*.95)-1]:F3}|max={a[^1]:F3}");}
 public static async Task Run(string output)
 {
  foreach(int count in new[]{10000,100000}){
   var root=Path.GetFullPath(Path.Combine(output,"traffic-"+count+"-"+Guid.NewGuid().ToString("N")));
   using var a=new PeerEngine(root+"/a","Receiver",new TestProtector(root+"/a"));
   using var b=new PeerEngine(root+"/b","Sender",new TestProtector(root+"/b"));
   var messages=(List<PeerEngine.Message>)Field(a,"messages");
   for(int i=0;i<count;i++)messages.Add(new(Guid.NewGuid().ToString(),b.Id,a.Id,"Synthetic history "+i,PeerEngine.Now,"Seen"));
   a.Rename("Receiver");a.Start("127.0.0.5",46972,46971);b.Start("127.0.0.7",46972,46971);
   await a.AddAddress("127.0.0.7:46972");await b.AddAddress("127.0.0.5:46972");
   a.Verify(b.Id,a.PairingCode(b.Id));b.Verify(a.Id,b.PairingCode(a.Id));
   var gate=Field(a,"gate");var waits=new ConcurrentQueue<double>();var holds=new ConcurrentQueue<double>();var arrivals=new ConcurrentDictionary<string,long>();var visible=new ConcurrentQueue<double>();
   a.Received+=m=>arrivals[m.Id]=Stopwatch.GetTimestamp();
   using var stop=new CancellationTokenSource();
   var reader=Task.Run(async()=>{while(!stop.IsCancellationRequested){var sw=Stopwatch.StartNew();Monitor.Enter(gate);var waited=sw.Elapsed.TotalMilliseconds;sw.Restart();try{_ = a.Unread(b.Id);}finally{Monitor.Exit(gate);}waits.Enqueue(waited);holds.Enqueue(sw.Elapsed.TotalMilliseconds);_ = a.RecentMessages(b.Id,10);await Task.Delay(16);}});
   var sends=new ConcurrentBag<double>();var reads=new ConcurrentBag<double>();
   try{
    // Paced traffic followed by a concurrent burst, including durable seen receipts.
    for(int round=0;round<2;round++){
     async Task Send(int i){string text="traffic-"+round+"-"+i;var sw=Stopwatch.StartNew();b.Queue(a.Id,text);sends.Add(sw.Elapsed.TotalMilliseconds);
      var end=DateTime.UtcNow.AddSeconds(30);PeerEngine.Message? m=null;
      while(DateTime.UtcNow<end){m=a.RecentMessages(b.Id,30).Items.FirstOrDefault(x=>x.Text==text);if(m!=null)break;await Task.Delay(10);}if(m==null)throw new Exception("Missing traffic message");
      if(arrivals.TryGetValue(m.Id,out var arrived))visible.Enqueue(Stopwatch.GetElapsedTime(arrived).TotalMilliseconds);
      sw.Restart();a.MarkRead(b.Id);reads.Add(sw.Elapsed.TotalMilliseconds);
     }
     if(round==0){for(int i=0;i<6;i++){await Send(i);await Task.Delay(1000);}}
     else { // Queue concurrently; the engine itself serializes durable commits and delivery.
      await Task.WhenAll(Enumerable.Range(0,6).Select(i=>Task.Run(()=>Send(i))));
     }
    }
    var deadline=DateTime.UtcNow.AddSeconds(30);while(b.Messages(a.Id).Any(x=>x.Status!="Seen")&&DateTime.UtcNow<deadline)await Task.Delay(50);
    if(b.Messages(a.Id).Count(x=>x.Status=="Seen")!=12)throw new Exception("Durable receipt missing");
   }finally{stop.Cancel();await reader;}
   Report("gate-wait/"+count,waits);Report("read-hold/"+count,holds);Report("queue/"+count,sends);Report("mark-read/"+count,reads);Report("arrival-to-query/"+count,visible);
   Console.WriteLine($"PASS|authenticated-arrival-receipt|history={count}|new=12|stateBytes={new FileInfo(root+"/a/state.txt").Length}|root={root}");
  }
 }
}
