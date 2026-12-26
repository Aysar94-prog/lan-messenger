using System.Reflection;
using LanMessenger;

// Delivery pacing, reply/search text rules, delete-for-me and forwarding, against real engines on
// loopback with portable test protection.
static class MessageToolsCheck
{
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static int passed;
 static void Check(bool value,string label){if(!value)throw new Exception("FAIL: "+label);passed++;}
 static async Task Until(Func<bool> condition,string label,int seconds=20){var end=DateTime.UtcNow.AddSeconds(seconds);while(!condition()){if(DateTime.UtcNow>end)throw new TimeoutException("FAIL: "+label);await Task.Delay(50);}passed++;}
 static List<PeerEngine.Message> Store(PeerEngine e)=>(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",Flags)!.GetValue(e)!;
 static HashSet<string> Hidden(PeerEngine e)=>(HashSet<string>)typeof(PeerEngine).GetField("hidden",Flags)!.GetValue(e)!;
 static string AttachmentPath(PeerEngine e,PeerEngine.Message m)=>(string)typeof(PeerEngine).GetMethod("AttachmentPath",Flags)!.Invoke(e,[m])!;
 static PeerEngine.Message Text(string from,string to,string text,string group="",string status="Seen",string? id=null)=>new(id??Guid.NewGuid().ToString(),from,to,text,PeerEngine.Now,status,group);

 public static async Task Run(string output)
 {
  var root=Path.GetFullPath(Path.Combine(output,"message-tools-"+Guid.NewGuid().ToString("N")));
  Pacing();Rules();LocalState(Path.Combine(root,"local"));await Network(Path.Combine(root,"net"));
  Console.WriteLine($"PASS|message-tools|{passed} checks");
 }
 static void Pacing()
 {
  var p=new DeliveryPacing();
  Check(p.Claim("a",0,false,false)==(true,true),"first contact is probed");
  for(int t=2000;t<DeliveryPacing.IdleMs;t+=2000)Check(p.Claim("a",t,false,false)==(false,false),"idle ticks are skipped");
  Check(p.Claim("a",3000,true,false)==(true,false),"work runs at once without a probe");
  Check(p.Claim("a",DeliveryPacing.IdleMs,false,false)==(true,true),"idle probe is bounded");
  Check(p.Claim("b",3000,false,false)==(true,true),"contacts are independent");
  Check(p.Claim("b",3001,false,true)==(true,true),"an unknown certificate is always asked for");
  p.ProbeFailed("b",3001,false);Check(p.Claim("b",5100,false,false)==(false,false),"an absent contact keeps the idle cadence");
  p.ProbeFailed("b",3001,true);Check(p.Claim("b",5100,false,false)==(true,true),"a present contact is retried soon");
  p.Reset("b");Check(p.Claim("b",5101,false,false)==(true,true),"returning contact is probed at once");
  Check(DeliveryPacing.IdleMs+2000<12000,"idle cadence fits the presence window");
 }
 static void Rules()
 {
  var m=Text("x","y","Hello\n  there\tfriend");
  Check(MessageText.QuoteLine("Sam",m)=="> Sam: Hello there friend","quote is one collapsed line");
  Check(MessageText.SplitQuote("> Sam: hi\nyes")==("Sam: hi","yes"),"reply splits");
  foreach(var plain in new[]{"> only a quote","> \nbody",">no space\nbody","normal\n> later","> a\n  "})Check(MessageText.SplitQuote(plain)==("",plain),"not a reply: "+plain.Replace("\n","\\n"));
  var reply=m with{Text="> Sam: first\nsecond"};Check(MessageText.QuoteLine("Al",reply)=="> Al: second","quoting a reply uses its own words");
  var cut=MessageText.Excerpt(m with{Text=new string('a',98)+"😀😀😀"});
  Check(cut.Length<=100&&cut.EndsWith('…')&&!char.IsHighSurrogate(cut[^2]),"excerpt is cut without breaking an emoji");
  Check(MessageText.Excerpt(m with{FileName=VoiceMarker.FileName("1")})=="Voice message"&&MessageText.Excerpt(m with{FileName="a.pdf"})=="a.pdf","file and voice excerpts");
  Check(MessageText.Fold("أَهْلاً إلى المدرسةِ")==MessageText.Fold("اهلا الي المدرسه"),"Arabic variants and vowel marks fold together");
  Check(MessageText.Fold("HeLLo")=="hello","case folds");
  Check(MessageText.IsRightToLeft("123 - مرحبا hi")&&!MessageText.IsRightToLeft("hi مرحبا")&&!MessageText.IsRightToLeft("12:30 !")&&!MessageText.IsRightToLeft(""),"first strong character decides direction");
  Check(MessageText.IsRightToLeft("שלום")&&!MessageText.IsRightToLeft("😀 ok"),"Hebrew and emoji direction");
  var today=new DateTime(2026,1,1,9,0,0);
  Check(MessageText.DayLabel(today,today)=="Today"&&MessageText.DayLabel(new(2025,12,31,23,59,0),today)=="Yesterday"&&MessageText.DayLabel(new(2025,12,30),today)=="Dec 30, 2025","day labels cross a year boundary");
 }
 sealed class FailingProtector(string root):IStorageProtector{readonly TestProtector inner=new(root);public bool Fail;public byte[] Protect(byte[] d)=>Fail?throw new IOException("Injected save failure"):inner.Protect(d);public byte[] Unprotect(byte[] d)=>inner.Unprotect(d);}
 static void LocalState(string root)
 {
  string peer=Guid.NewGuid().ToString(),group=Guid.NewGuid().ToString();var protector=new FailingProtector(root);
  PeerEngine.Message target,groupMessage,kept;
  using(var e=new PeerEngine(root,"Local",protector)){
   var store=Store(e);
   target=Text(peer,e.Id,"The أحمد report",status:"Received");kept=Text(peer,e.Id,"keep me");
   groupMessage=Text(e.Id,"m1","group text",group,"Queued");
   store.AddRange([target,kept,groupMessage,groupMessage with{To="m2"},Text(peer,e.Id,"") with{FileName="call-0-0-0.lanlog"},Text(peer,e.Id,"") with{FileName="Quarterly REPORT.pdf",FileSize=3,FileHash=new string('a',64)}]);
   e.Rename("Local");
   var hits=e.Search(peer,"report");Check(hits.Length==2&&hits[0].Message.FileName.Length>0&&hits[1].Message.Id==target.Id&&hits[1].FromEnd==4,"search covers names and text, newest first, with positions");
   Check(e.Search(peer,"احمد").Length==1&&e.Search(peer,"lanlog").Length==0&&e.Search(peer,"  ").Length==0&&e.Search(group,"report").Length==0,"search folding and scope");
   Check(e.Search(group,"text").Length==1&&e.Search(peer,"e",1).Length==1,"group copies count once and the limit holds");
   Check(e.ConversationSummaries()[group].Last!.Id==groupMessage.Id&&e.ConversationSummaries()[peer].Last!.FileName=="Quarterly REPORT.pdf","summaries carry the last message");
   Check(ReferenceEquals(e.ConversationSummaries(),e.ConversationSummaries()),"unchanged summaries are reused");
   var before=File.ReadAllBytes(Path.Combine(root,"state.txt"));protector.Fail=true;
   try{e.DeleteMessage(peer,target.Id);throw new Exception("FAIL: delete ignored a failed save");}catch(IOException){}finally{protector.Fail=false;}
   Check(e.Messages(peer).Any(m=>m.Id==target.Id)&&!Hidden(e).Contains(peer+"/"+target.Id)&&File.ReadAllBytes(Path.Combine(root,"state.txt")).SequenceEqual(before),"a failed delete changes nothing");
   int unread=e.ConversationSummaries()[peer].Unread;e.DeleteMessage(peer,target.Id);
   Check(unread==1&&e.ConversationSummaries()[peer].Unread==0&&e.Messages(peer).Any(m=>m.Id==kept.Id),"delete removes one message and its unread count");
   Check(e.Pending==2,"both group recipients were queued");e.DeleteMessage(e.Id,groupMessage.Id);Check(e.Pending==0&&e.Messages(group).Length==0,"deleting a group message cancels every queued copy");
   e.DeleteMessage(peer,Guid.NewGuid().ToString());
  }
  foreach(var name in new[]{"state.txt","state.txt.bak"}){
   var text=System.Text.Encoding.UTF8.GetString(protector.Unprotect(File.ReadAllBytes(Path.Combine(root,name))[7..]));
   Check(!text.Contains("M\t"+target.Id)&&text.Contains("H\t"+peer+"/"+target.Id),name+" no longer holds the deleted message");
  }
  using var again=new PeerEngine(root,"x",protector);Check(again.Messages(peer).All(m=>m.Id!=target.Id)&&Hidden(again).Contains(peer+"/"+target.Id),"delete survives restart");
 }
 static async Task Network(string root)
 {
  using var a=new PeerEngine(Path.Combine(root,"a"),"A",new TestProtector(Path.Combine(root,"a")));using var b=new PeerEngine(Path.Combine(root,"b"),"B",new TestProtector(Path.Combine(root,"b")));
  a.Start("127.0.0.31",46992,46991);b.Start("127.0.0.32",46992,46991);
  await a.AddAddress("127.0.0.32:46992");await b.AddAddress("127.0.0.31:46992");
  b.Queue(a.Id,"queued before verification");
  a.Verify(b.Id,a.PairingCode(b.Id));b.Verify(a.Id,b.PairingCode(a.Id));
  await Until(()=>a.Messages(b.Id).Length==1,"verification releases queued work promptly",6);
  // A retransmission of a deleted message must be acknowledged but never return.
  var first=a.Messages(b.Id)[0];await Until(()=>b.Messages(a.Id)[0].Status=="Delivered","delivered");
  a.DeleteMessage(b.Id,first.Id);
  using((IDisposable)typeof(PeerEngine).GetMethod("WriteState",Flags)!.Invoke(b,[true])!){var s=Store(b);s[0]=s[0] with{Status="Queued"};}
  typeof(PeerEngine).GetMethod("WakeDelivery",Flags)!.Invoke(b,null);
  await Until(()=>b.Messages(a.Id)[0].Status=="Delivered","retransmission acknowledged");Check(a.Messages(b.Id).Length==0,"deleted message stays deleted after retransmission");
  // Files: delete drops the private copy; forward creates an independent message.
  var picture=new byte[70000];new Random(5).NextBytes(picture);b.QueueFile(a.Id,"see this","photo.png",picture);
  await Until(()=>a.Messages(b.Id).Any(m=>m.FileName=="photo.png"&&a.HasAttachment(m)),"image arrives");
  var image=a.Messages(b.Id).Single();
  await a.ForwardAsync(image,b.Id);await a.ForwardAsync(Text(b.Id,a.Id,"> B: earlier\nforward body"),b.Id);
  await Until(()=>b.Messages(a.Id).Any(m=>m.From==a.Id&&m.FileName=="photo.png"&&b.HasAttachment(m)),"forwarded file arrives");
  var forwarded=b.Messages(a.Id).Single(m=>m.From==a.Id&&m.FileName=="photo.png");
  Check(forwarded.Id!=image.Id&&forwarded.Text=="see this"&&b.ReadAttachment(forwarded).SequenceEqual(picture),"forwarded file is an identical new message");
  await Until(()=>b.Messages(a.Id).Any(m=>m.Text=="forward body"),"forwarding a reply sends only its own words");
  var path=AttachmentPath(a,image);Check(File.Exists(path)||Directory.Exists(path+".parts"),"private copy exists before delete");
  a.DeleteMessage(image.From,image.Id);Check(!File.Exists(path)&&!Directory.Exists(path+".parts")&&!a.HasAttachment(image),"delete removes the private copy");
  Check(b.Messages(a.Id).Any(m=>m.Id==image.Id)&&b.HasAttachment(image),"the other device keeps its copy");
  try{await a.ForwardAsync(image,b.Id);throw new Exception("FAIL: forwarded a missing file");}catch(IOException){passed++;}
  try{await a.ForwardAsync(Text(b.Id,a.Id,"") with{FileName="call-1-1-5.lanlog"},b.Id);throw new Exception("FAIL: forwarded a call");}catch(IOException){passed++;}
  // Voice: the marker carries the message id, so a forward needs its own.
  var draft=b.CreateVoiceDraft(a.Id,false);using(var writer=b.OpenVoiceDraftWriter(draft)){for(int i=0;i<40;i++)await writer.WriteFrame(new byte[640]);await writer.CloseAsync();}
  Check(b.FinalizeVoiceDraft(draft).Pass,"voice draft");await b.SendVoiceDraft(draft);
  await Until(()=>a.Messages(b.Id).Any(m=>VoiceMarker.TryParse(m.FileName,out _)&&a.HasAttachment(m)),"voice arrives");
  await a.ForwardAsync(a.Messages(b.Id).Last(m=>VoiceMarker.TryParse(m.FileName,out _)),b.Id);
  var voice=a.Messages(b.Id).Last();Check(voice.From==a.Id&&VoiceMarker.Classify(voice.FileName,"Normal",voice.Id)==VoiceMarkerClassification.Candidate,"forwarded voice keeps a valid marker");
  // Damaged private copy must not be passed on as if it were the original.
  var damaged=voice with{FileHash=new string('0',64)};int count=a.Messages(b.Id).Length;
  try{await a.ForwardAsync(damaged,b.Id);throw new Exception("FAIL: forwarded a damaged file");}catch(IOException){Check(a.Messages(b.Id).Length==count,"damaged file is refused");}
  // Receipts and avatars still travel promptly from an idle state.
  await Task.Delay(3000);a.Queue(b.Id,"receipt check");await Until(()=>b.Messages(a.Id).Any(m=>m.Text=="receipt check"),"message from idle",3);
  b.MarkRead(a.Id);await Until(()=>a.Messages(b.Id).Any(m=>m.Text=="receipt check"&&m.Status=="Seen"),"receipt from idle",6);
  await Task.Delay(1500);b.SetAvatar([1,2,3,4]);await Until(()=>a.PeerAvatar(b.Id)?.Length==4,"new picture from idle",4);
  await Task.Delay(3000);long probes=a.DeliveryProbes,passes=a.DeliveryPasses;await Task.Delay(16000);
  long idleProbes=a.DeliveryProbes-probes;Check(idleProbes is >=1 and <=3&&a.DeliveryPasses-passes==idleProbes,"16 idle seconds use at most three probes, saw "+idleProbes);
  Check(a.Peers.Single().Online&&b.Peers.Single().Online,"both stay online while idle");
  int changes=0;a.Changed+=()=>Interlocked.Increment(ref changes);b.Dispose();
  await Until(()=>!a.Peers.Single().Online&&changes>0,"leaving is noticed and announced to the UI",18);
 }
}
