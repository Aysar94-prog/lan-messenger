using System.Diagnostics;
using System.Reflection;
using LanMessenger;

// Synthetic, offline fixtures: never opens a user's profile or sends on the LAN.
static class SyntheticPerformance
{
 static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
 static object Field(object value, string name) => value.GetType().GetField(name, Private)!.GetValue(value)!;
 static void Measure(string label, Action action, int repeats = 15)
 {
  action(); // JIT/warmup is excluded; raw samples are retained below.
  var elapsed = new List<double>();
  for (int i=0;i<repeats;i++) {
   long allocated = GC.GetAllocatedBytesForCurrentThread(); var clock = Stopwatch.StartNew();
   action(); clock.Stop(); elapsed.Add(clock.Elapsed.TotalMilliseconds);
   Console.WriteLine($"SAMPLE|{label}|{i}|{clock.Elapsed.TotalMilliseconds:F3}|{GC.GetAllocatedBytesForCurrentThread()-allocated}");
  }
  elapsed.Sort(); Console.WriteLine($"SUMMARY|{label}|p50={elapsed[elapsed.Count/2]:F3}|p95={elapsed[(int)Math.Ceiling(elapsed.Count*.95)-1]:F3}|peakWorkingSet={Process.GetCurrentProcess().PeakWorkingSet64}");
 }
 public static void Run(string output,bool singleChat=false,bool memoryOnly=false)
 {
  ApplicationConfiguration.Initialize();
  foreach (int count in memoryOnly?new[]{100000}:new[]{10000,100000}) {
   string root=Path.GetFullPath(Path.Combine(output,"synthetic-"+count+"-"+Guid.NewGuid().ToString("N")));
   var type=Assembly.Load("LanMessenger").GetType("LanMessenger.ChatWindow")!;
   using var form=(Form)Activator.CreateInstance(type,new object[]{root,new TestProtector(root)})!;
   var engine=(PeerEngine)Field(form,"engine"); engine.GoOffline();
   ((System.Windows.Forms.Timer)Field(form,"timer")).Stop();
   var peers=(Dictionary<string,PeerEngine.Peer>)Field(engine,"peers");
   var messages=(List<PeerEngine.Message>)Field(engine,"messages");
   var gate=Field(engine,"gate"); string[] ids=Enumerable.Range(0,100).Select(_=>Guid.NewGuid().ToString()).ToArray();
   lock(gate) {
    foreach(string id in ids)peers[id]=new(id,"Contact "+id,"127.0.0.1",1,0);
    for(int i=0;i<count;i++)messages.Add(new(Guid.NewGuid().ToString(),ids[singleChat?0:i%100],engine.Id,"Synthetic text "+i,PeerEngine.Now+i,singleChat?"Seen":"Received"));
   }
   Console.WriteLine($"FIXTURE|windows|messages={count}|contacts=100|singleChat={singleChat}|mix=text-only|network=offline|protector=test-AES-GCM|root={root}|runtime={Environment.Version}");
   if(memoryOnly){
    type.GetField("selected",Private)!.SetValue(form,ids[0]);form.ShowInTaskbar=false;form.Opacity=0;form.Show();((System.Windows.Forms.Timer)Field(form,"timer")).Stop();type.GetMethod("Render",Private)!.Invoke(form,null);
    GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
    Console.WriteLine($"LIVE_MEMORY|messages={count}|managedBytes={GC.GetTotalMemory(false)}|workingSet={Process.GetCurrentProcess().WorkingSet64}");
    if(typeof(PeerEngine).GetField("writerBefore",Private)?.GetValue(engine)!=null)throw new Exception("Completed transaction retains a full storage snapshot");
    type.GetField("exiting",Private)!.SetValue(form,true);form.Close();continue;
   }
   void LegacyList(){foreach(string id in ids){var items=engine.Messages(id);_ = items.Length==0?0:items.Max(m=>m.Time);_ = engine.Unread(id);}}
   Measure($"legacy-list/{count}",LegacyList);
   var summaries=typeof(PeerEngine).GetMethod("ConversationSummaries");
   Measure($"list/{count}",()=>{if(summaries==null)LegacyList();else summaries.Invoke(engine,null);});
   Measure($"query/{count}",()=>{_ = engine.Messages(ids[0]);});
   var recent=typeof(PeerEngine).GetMethod("RecentMessages");
   Measure($"recent-page/{count}",()=>{if(recent==null)_=engine.Messages(ids[0]);else recent.Invoke(engine,new object[]{ids[0],10});});
   var invalidate=typeof(PeerEngine).GetMethod("InvalidateMessagePages",Private);
   Measure($"cold-page/{count}",()=>{invalidate?.Invoke(engine,null);if(recent==null)_=engine.Messages(ids[0]);else recent.Invoke(engine,new object[]{ids[0],10});});
   type.GetField("selected",Private)!.SetValue(form,ids[0]);
   var render=type.GetMethod("Render",Private)!;
   form.ShowInTaskbar=false; form.Opacity=0; form.Show();
   ((System.Windows.Forms.Timer)Field(form,"timer")).Stop();
   Measure($"render/{count}",()=>render.Invoke(form,null));
   Measure($"cold-open/{count}",()=>{type.GetField("selected",Private)!.SetValue(form,ids[1]);render.Invoke(form,null);type.GetField("selected",Private)!.SetValue(form,ids[0]);invalidate?.Invoke(engine,null);render.Invoke(form,null);});
   if(!singleChat){
   // Rename uses the actual transaction path (including its reentrant gate and durable Save).
   Measure($"save/{count}",()=>engine.Rename("Synthetic"),7);
   Console.WriteLine($"BYTES|save/{count}|{new FileInfo(Path.Combine(root,"state.txt")).Length}");
   var waits=new List<double>();
   for(int round=0;round<7;round++) {
    using var locked=new ManualResetEventSlim();
    var writer=Task.Run(()=>{locked.Set();engine.Rename("Synthetic");});
    if(!locked.Wait(TimeSpan.FromSeconds(30)))throw new TimeoutException("Writer failed to enter gate");
    var clock=Stopwatch.StartNew(); lock(gate){} clock.Stop(); writer.GetAwaiter().GetResult();
    waits.Add(clock.Elapsed.TotalMilliseconds); Console.WriteLine($"SAMPLE|gate-wait/{count}|{round}|{clock.Elapsed.TotalMilliseconds:F3}");
   }
   waits.Sort();Console.WriteLine($"SUMMARY|gate-wait/{count}|p50={waits[3]:F3}|p95={waits[6]:F3}");
   }
   // Retain the original comparable RESULT/PAGE format for the large fixtures as well.
   var feed=(FlowLayoutPanel)Field(form,"feed");
   long Open(string id){type.GetField("selected",Private)!.SetValue(form,id);var sw=Stopwatch.StartNew();render.Invoke(form,null);feed.PerformLayout();return sw.ElapsedMilliseconds;}
   string target=ids[singleChat?0:1],other=ids[singleChat?1:0];
   Open(other);long first=Open(target); Open(other); long revisit=Open(target);
   var clockOpen=Stopwatch.StartNew();using(var bitmap=new Bitmap(form.Width,form.Height))form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));clockOpen.Stop();
   int Cards()=>feed.Controls.Cast<Control>().Count(c=>c is FlowLayoutPanel);
   Console.WriteLine($"RESULT|synthetic-{count}|{first}|{revisit}|{clockOpen.ElapsedMilliseconds}|{Cards()}|0");
   for(int i=1;i<=4;i++){long ms=Open(target);Console.WriteLine($"PAGE|synthetic-{count}|round{i}|{ms}|{Cards()}");}
   type.GetField("exiting",Private)!.SetValue(form,true);
   form.Close();
  }
 }
}
