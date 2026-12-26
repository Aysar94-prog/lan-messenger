using System.Reflection;
using System.Text;
using LanMessenger;

// Nothing is sent after its chat was cleared, nothing is lost in a group without other members, and a paused
// download never writes over a file the user put in its place. Counterpart: tests/Performance/SafetyCheck.java.
// Every part runs even when another fails, so that one run shows them all.
static class SafetyCheck
{
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static int passed,failed;
 static void Check(bool ok,string label){if(ok){Interlocked.Increment(ref passed);return;}Interlocked.Increment(ref failed);Console.WriteLine("FAIL: "+label);}
 static async Task<string> Error(Func<Task> action){try{await action();return "";}catch(IOException e){return e.Message;}}
 static async Task<bool> Soon(Func<bool> test,int seconds=20){for(int i=0;i<seconds*20&&!test();i++)await Task.Delay(50);return test();}
 sealed class HookProtector(string root):IStorageProtector{readonly TestProtector inner=new(root);public Action? Once;public byte[] Protect(byte[] d){Interlocked.Exchange(ref Once,null)?.Invoke();return inner.Protect(d);}public byte[] Unprotect(byte[] d)=>inner.Unprotect(d);}
 static T Field<T>(PeerEngine e,string name)=>(T)typeof(PeerEngine).GetField(name,Flags)!.GetValue(e)!;
 static string Contact(PeerEngine e,string name){var id=Guid.NewGuid().ToString();Field<Dictionary<string,PeerEngine.Peer>>(e,"peers")[id]=new(id,name,"127.0.0.9",9,0,"f","f");return id;}
 static int Stored(string root){var folder=Path.Combine(root,"attachments");return Directory.Exists(folder)?Directory.GetFileSystemEntries(folder).Length:0;}

 public static async Task Run(string output)
 {
  var root=Path.GetFullPath(Path.Combine(output,"safety-"+Guid.NewGuid().ToString("N")));
  async Task Part(string name,Func<string,Task> test){try{await test(Path.Combine(root,name));}catch(Exception e){Check(false,name+" stopped: "+(e.InnerException??e));}}
  await Task.WhenAll(Part("cleared",Cleared),Part("alone",Alone),Part("replaced",Replaced));
  Console.WriteLine($"{(failed==0?"PASS":"FAIL")}|safety|{passed} checks, {failed} failed");if(failed>0)Environment.ExitCode=1;
 }

 static async Task Cleared(string root)
 {
  var protector=new HookProtector(root);using var e=new PeerEngine(root,"Cleared",protector);
  var source=Path.Combine(root,"source.bin");File.WriteAllBytes(source,new byte[5_000_000]);
  async Task During(string name,Action<string> clear)
  {
   var ordinary=Contact(e,"Ordinary "+name);bool cleared=false;
   var said=await Error(()=>e.QueueFileFromPathAsync(ordinary,"ordinary",source,_=>{if(!cleared){cleared=true;clear(ordinary);}}));
   Check(cleared&&said.Contains("cleared"),$"a file being prepared during {name} is not sent, said: {said}");
   Check(e.Messages(ordinary).Length==0&&e.Pending==0&&Stored(root)==0,$"and nothing of it stays after {name}");
   // The place of a Fast file is protected just before the message is stored.
   var fast=Contact(e,"Fast "+name);protector.Once=()=>clear(fast);said=await Error(()=>e.QueueFastFileAsync(fast,"fast",source));
   Check(protector.Once==null&&said.Contains("cleared"),$"nor a Fast file during {name}, said: {said}");
   Check(e.Messages(fast).Length==0&&e.Pending==0&&Stored(root)==0,$"and nothing of that stays after {name}");
  }
  await During("Clear chat",e.ClearConversation);await During("Delete contact",e.DeleteConversation);await During("Delete all data",_=>e.DeleteAllData());
  var other=Contact(e,"Other");var kept=Contact(e,"Kept");bool once=false;
  await e.QueueFileFromPathAsync(kept,"kept",source,_=>{if(!once){once=true;e.ClearConversation(other);}});
  Check(e.Messages(kept).Length==1,"clearing another chat does not stop a file");
  e.ClearConversation(kept);await e.QueueFileFromPathAsync(kept,"later",source);Check(e.Messages(kept).Single().Text=="later","a file chosen after clearing is sent");
 }

 static async Task Alone(string root)
 {
  using var e=new PeerEngine(root,"Alone",new TestProtector(root));var group=Guid.NewGuid().ToString();var source=Path.Combine(root,"source.bin");File.WriteAllBytes(source,new byte[100]);
  Field<Dictionary<string,PeerEngine.Group>>(e,"groups")[group]=new(group,e.Id,"Everybody left",[e.Id],3);
  foreach(var (name,send) in new (string,Func<Task>)[]{("text",()=>{e.Queue(group,"to nobody");return Task.CompletedTask;}),("a file",()=>e.QueueFileFromPathAsync(group,"",source)),("a Fast file",()=>e.QueueFastFileAsync(group,"",source))}){
   string said;try{said=await Error(send);}catch(Exception wrong){said=wrong.GetType().Name;}
   Check(said.Contains("Nobody else is in this group"),$"{name} to a group without other members is refused, said: {said}");
  }
  Check(e.Messages(group).Length==0&&Stored(root)==0,"and nothing is stored for it");
 }

 static async Task Replaced(string root)
 {
  string sent=Path.Combine(root,"sent"),got=Path.Combine(root,"got");
  using var a=new PeerEngine(sent,"A",new TestProtector(sent));using var b=new PeerEngine(got,"B",new TestProtector(got));
  a.Start("127.0.0.38",46998,46997);b.Start("127.0.0.39",46998,46997);await a.AddAddress("127.0.0.39:46998");await b.AddAddress("127.0.0.38:46998");a.Verify(b.Id,a.PairingCode(b.Id));b.Verify(a.Id,b.PairingCode(a.Id));
  var bytes=new byte[24_000_000];new Random(7).NextBytes(bytes);var source=Path.Combine(root,"source.bin");File.WriteAllBytes(source,bytes);
  string? pause=null;b.TransferProgress+=(id,done,_)=>{if(id==pause&&done>=2_000_000){pause=null;b.CancelDownload(b.Messages(a.Id).First(m=>m.Id==id));}};
  // A download that really was paused part way.
  async Task<(PeerEngine.Message Message,string Place)> Paused(string name)
  {
   await a.QueueFastFileAsync(b.Id,name,source);if(!await Soon(()=>b.Messages(a.Id).Any(m=>m.Text==name)))throw new Exception(name+" was not offered");
   var m=b.Messages(a.Id).First(m=>m.Text==name);var place=Path.Combine(root,name+".bin");pause=m.Id;
   try{await b.DownloadToAsync(m,place);}catch(OperationCanceledException){}
   long size=new FileInfo(place).Length;if(b.PendingDestination(m)!=place||size==0||size>=bytes.Length)throw new Exception(name+" was not paused, "+size);
   return (m,place);
  }
  var (whole,wholePlace)=await Paused("resumed");await b.DownloadToAsync(whole,wholePlace);
  Check(File.ReadAllBytes(wholePlace).AsSpan().SequenceEqual(bytes)&&b.SavedDestination(whole)==wholePlace,"a paused download still resumes");
  // The app or the computer stopped in the middle of a write.
  var (torn,tornPlace)=await Paused("torn");using(var end=new FileStream(tornPlace,FileMode.Append))end.Write(new byte[1000]);
  await b.DownloadToAsync(torn,tornPlace);Check(File.ReadAllBytes(tornPlace).AsSpan().SequenceEqual(bytes),"one that stopped in the middle of a block resumes too");
  // A record as 3.3.3 wrote it.
  var (older,olderPlace)=await Paused("older");
  File.WriteAllBytes((string)typeof(PeerEngine).GetMethod("DestinationRecord",Flags)!.Invoke(b,[older])!,new TestProtector(got).Protect(Encoding.UTF8.GetBytes($"LMDST1\t{Convert.ToBase64String(Encoding.UTF8.GetBytes(olderPlace))}\t0\t1")));
  ((System.Collections.IDictionary)typeof(PeerEngine).GetField("destinations",Flags)!.GetValue(b)!).Clear();
  await b.DownloadToAsync(older,olderPlace);Check(File.ReadAllBytes(olderPlace).AsSpan().SequenceEqual(bytes),"one paused by the previous version resumes too");
  var random=new byte[2*262144];new Random(8).NextBytes(random);
  foreach(var (name,mine) in new[]{("short",Encoding.UTF8.GetBytes("my own notes")),("blocks",random),("long",new byte[bytes.Length+5])}){
   var (m,place)=await Paused(name);File.Delete(place);File.WriteAllBytes(place,mine);var said=await Error(()=>b.DownloadToAsync(m,place));
   Check(File.ReadAllBytes(place).AsSpan().SequenceEqual(mine),$"the user's own file ({name}) is left as it is");
   Check(said.Contains("left as it is")&&b.PendingDestination(m)=="",$"and the next download asks for a place ({name}), said: {said}");
   var again=Path.Combine(root,name+"-again.bin");await b.DownloadToAsync(m,again);Check(File.ReadAllBytes(again).AsSpan().SequenceEqual(bytes),$"which then works ({name})");
  }
 }
}
