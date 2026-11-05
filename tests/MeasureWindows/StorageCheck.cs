using System.Diagnostics;
using System.Reflection;
using LanMessenger;

static class StorageCheck
{
 sealed class ControlledProtector:IStorageProtector
 {
  readonly TestProtector inner;
  public readonly ManualResetEventSlim Entered=new(),Release=new();
  public bool Block,Fail;
  public ControlledProtector(string root)=>inner=new(root);
  public byte[] Protect(byte[] value){bool fail=Fail;if(Block){Entered.Set();if(!Release.Wait(15000))throw new TimeoutException("Test barrier");}if(fail)throw new IOException("Injected protection failure");return inner.Protect(value);}
  public byte[] Unprotect(byte[] value)=>inner.Unprotect(value);
 }
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);Console.WriteLine("PASS|storage|"+message);}
 public static void Run(string output)
 {
  string root=Path.GetFullPath(Path.Combine(output,"storage-check-"+Guid.NewGuid().ToString("N")));
  var protector=new ControlledProtector(root);
  using(var e=new PeerEngine(root,"Original",protector)){
   string peer=Guid.NewGuid().ToString();e.Remember(peer,"Peer","127.0.0.1",1);
   var gate=typeof(PeerEngine).GetField("gate",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(e)!;
   protector.Block=true;protector.Fail=true;
   var first=Task.Run(()=>{try{e.Rename("Rejected");throw new Exception("Failure missing");}catch(IOException){}});
   Check(protector.Entered.Wait(5000),"writer reaches protection barrier");
   var reader=Task.Run(()=>{lock(gate){Check(e.Name=="Original","readers see committed state during failed save");_ = e.Messages(peer);}});
   Check(reader.Wait(1000),"reader gate is available during protection and disk write");
   var second=Task.Run(()=>e.Queue(peer,"Committed after failed rename"));
   Check(!second.Wait(100),"a later writer waits for the active writer");
   protector.Block=false;protector.Fail=false;
   protector.Release.Set();first.GetAwaiter().GetResult();second.GetAwaiter().GetResult();
   Check(e.Name=="Original","rename rollback retains the committed name");
   Check(e.Messages(peer).Count(x=>x.Text=="Committed after failed rename")==1,"ordered writer retains exactly one committed send");
   var confirmed=File.ReadAllBytes(root+"/state.txt");
   // Ordinary filesystem failures must propagate through the original rollback handler.
   File.Delete(root+"/state.txt.tmp");Directory.CreateDirectory(root+"/state.txt.tmp");
   try{e.Rename("Temp failure");throw new Exception("Temporary path failure missing");}catch(IOException){}catch(UnauthorizedAccessException){}
   Directory.Delete(root+"/state.txt.tmp");Check(e.Name=="Original","temporary-file failure rolls back");
   File.Delete(root+"/state.txt.bak");Directory.CreateDirectory(root+"/state.txt.bak");
   try{e.Rename("Backup failure");throw new Exception("Backup replacement failure missing");}catch(IOException){}catch(UnauthorizedAccessException){}
   Directory.Delete(root+"/state.txt.bak");Check(e.Name=="Original","backup replacement failure rolls back");
   Check(File.ReadAllBytes(root+"/state.txt").SequenceEqual(confirmed),"filesystem failures preserve confirmed primary bytes");
   e.Rename("Committed");
  }
  using(var recovered=new PeerEngine(root,"Ignored",new TestProtector(root))){Check(recovered.Name=="Committed","primary restart preserves last confirmed commit");Check(recovered.Messages(recovered.Peers.Single().Id).Length==1,"restart preserves confirmed send");}
  File.WriteAllBytes(root+"/state.txt",new byte[]{1,2,3});
  using(var backup=new PeerEngine(root,"Ignored",new TestProtector(root)))Check(backup.Name=="Committed","corrupt primary recovers durable backup");
  foreach(string phase in new[]{"temporary","replacement"})CrashRecovery(output,phase);
  ReceiveFailure(output).GetAwaiter().GetResult();
 }
 static async Task ReceiveFailure(string output)
 {
  string root=Path.GetFullPath(Path.Combine(output,"storage-ack-"+Guid.NewGuid().ToString("N")));
  var protector=new ControlledProtector(root+"/a");
  using var a=new PeerEngine(root+"/a","Receiver",protector);using var b=new PeerEngine(root+"/b","Sender",new TestProtector(root+"/b"));
  a.Start("127.0.0.5",47972,47971);b.Start("127.0.0.7",47972,47971);
  await a.AddAddress("127.0.0.7:47972");await b.AddAddress("127.0.0.5:47972");a.Verify(b.Id,a.PairingCode(b.Id));b.Verify(a.Id,b.PairingCode(a.Id));
  protector.Fail=true;b.Queue(a.Id,"No ACK before durability");await Task.Delay(2500);
  Check(b.Messages(a.Id).Single().Status=="Queued"&&a.Messages(b.Id).Length==0,"failed incoming save neither acknowledges nor exposes an incoming message");
  protector.Fail=false;var deadline=DateTime.UtcNow.AddSeconds(15);while(b.Messages(a.Id).Single().Status=="Queued"&&DateTime.UtcNow<deadline)await Task.Delay(50);
  Check(b.Messages(a.Id).Single().Status=="Delivered"&&a.Messages(b.Id).Length==1,"retry commits once before the sender receives its durable ACK");
  a.GoOffline();using var recovered=new PeerEngine(root+"/a","Ignored",new TestProtector(root+"/a"));Check(recovered.Messages(b.Id).Length==1,"acknowledged incoming message survives restart");
 }
 public static void CrashChild(string root,string phase)
 {
  var protector=new ControlledProtector(root);
  using var e=new PeerEngine(root,"Crash baseline",protector);
  string peer=Guid.NewGuid().ToString();e.Remember(peer,"Peer","127.0.0.1",1);e.Queue(peer,"Confirmed before interruption");
  File.WriteAllText(root+"/ready",e.Id);
  while(!File.Exists(root+"/go"))Thread.Sleep(10);
  if(phase=="temporary")protector.Block=true;
  for(int i=0;i<1000;i++)e.Rename("Candidate "+i);
 }
 static void CrashRecovery(string output,string phase)
 {
  string root=Path.GetFullPath(Path.Combine(output,"storage-crash-"+phase+"-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
  var start=new ProcessStartInfo("dotnet"){UseShellExecute=false,CreateNoWindow=true};
  start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);start.ArgumentList.Add(root);start.ArgumentList.Add("--storage-crash-child");start.ArgumentList.Add(phase);
  using var child=Process.Start(start)!;
  try{
   var deadline=DateTime.UtcNow.AddSeconds(20);while(!File.Exists(root+"/ready")&&DateTime.UtcNow<deadline&&!child.HasExited)Thread.Sleep(10);
   Check(File.Exists(root+"/ready"),phase+" interruption child initialized");string id=File.ReadAllText(root+"/ready");
   using var watcher=new FileSystemWatcher(root,phase=="temporary"?"state.txt.tmp":"state.txt.bak");
   var waiting=Task.Run(()=>watcher.WaitForChanged(WatcherChangeTypes.All,15000));Thread.Sleep(50);File.WriteAllText(root+"/go","");
   var change=waiting.GetAwaiter().GetResult();Check(!change.TimedOut,phase+" file boundary observed");
   child.Kill();child.WaitForExit();
   Console.WriteLine($"CRASH|{phase}|pid={child.Id}|exit={child.ExitCode}|primary={File.Exists(root+"/state.txt")}|backup={File.Exists(root+"/state.txt.bak")}|temporary={File.Exists(root+"/state.txt.tmp")}|root={root}");
   using var recovered=new PeerEngine(root,"Ignored",new TestProtector(root));
   Check(recovered.Id==id,phase+" interruption preserves identity");
   Check(recovered.Messages(recovered.Peers.Single().Id).Count(m=>m.Text=="Confirmed before interruption")==1,phase+" interruption preserves confirmed send exactly once");
  }finally{if(!child.HasExited){child.Kill();child.WaitForExit();}}
 }
}
