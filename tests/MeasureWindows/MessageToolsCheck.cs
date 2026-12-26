using System.Reflection;
using LanMessenger;

// Delivery pacing, reply/search text rules, delete-for-me and forwarding, against real engines on
// loopback with portable test protection.
static class MessageToolsCheck
{
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static int passed;
 static void Check(bool value,string label){if(!value)throw new Exception("FAIL: "+label);Interlocked.Increment(ref passed);}
 static async Task Until(Func<bool> condition,string label,int seconds=20){var end=DateTime.UtcNow.AddSeconds(seconds);while(!condition()){if(DateTime.UtcNow>end)throw new TimeoutException("FAIL: "+label);await Task.Delay(50);}Interlocked.Increment(ref passed);}
 static List<PeerEngine.Message> Store(PeerEngine e)=>(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",Flags)!.GetValue(e)!;
 static HashSet<string> Hidden(PeerEngine e)=>(HashSet<string>)typeof(PeerEngine).GetField("hidden",Flags)!.GetValue(e)!;
 static string AttachmentPath(PeerEngine e,PeerEngine.Message m)=>(string)typeof(PeerEngine).GetMethod("AttachmentPath",Flags)!.Invoke(e,[m])!;
 static PeerEngine.Message Text(string from,string to,string text,string group="",string status="Seen",string? id=null)=>new(id??Guid.NewGuid().ToString(),from,to,text,PeerEngine.Now,status,group);

 public static async Task Run(string output)
 {
  var root=Path.GetFullPath(Path.Combine(output,"message-tools-"+Guid.NewGuid().ToString("N")));
  Pacing();Rules();LocalState(Path.Combine(root,"local"));Waiting(Path.Combine(root,"waiting"));await Task.WhenAll(Task.Run(()=>Network(Path.Combine(root,"net"))),Task.Run(()=>TakeBack(Path.Combine(root,"back"))),Task.Run(()=>Busy(Path.Combine(root,"busy"))));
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
  var answer=m with{Text="> Sam: hi",FileName="a.pdf"};
  Check(MessageText.SplitQuote(answer)==("Sam: hi","")&&MessageText.SplitQuote(answer with{FileName=""})==("","> Sam: hi")&&MessageText.SplitQuote(answer with{Text="> Sam: hi\nyes"})==("Sam: hi","yes")&&MessageText.SplitQuote(answer with{Text="> "}).Quote=="","a file can answer a quote without words");
  Check(MessageText.Reply("> Sam: hi"," ")==""&&MessageText.Reply("> Sam: hi"," ",true)=="> Sam: hi"&&MessageText.Reply("> Sam: hi"," yes ",true)=="> Sam: hi\nyes"&&MessageText.Reply("","a",true)=="a","reply text");
  var cut=MessageText.Excerpt(m with{Text=new string('a',98)+"😀😀😀"});
  Check(cut.Length<=100&&cut.EndsWith('…')&&!char.IsHighSurrogate(cut[^2]),"excerpt is cut without breaking an emoji");
  Check(MessageText.Excerpt(m with{FileName=VoiceMarker.FileName("1")})=="Voice message"&&MessageText.Excerpt(m with{FileName="a.pdf"})=="a.pdf","file and voice excerpts");
  Check(MessageText.Fold("أَهْلاً إلى المدرسةِ")==MessageText.Fold("اهلا الي المدرسه"),"Arabic variants and vowel marks fold together");
  Check(MessageText.Fold("\u0645\u0633\u0624\u0648\u0644 \u0639\u0646 \u0634\u064A\u0621 \u0628\u0647\u064A\u0626\u0629")==MessageText.Fold("\u0645\u0633\u0648\u0648\u0644 \u0639\u0646 \u0634\u064A \u0628\u0647\u064A\u064A\u0647"),"hamza on waw, on ya and alone folds too");
  Check(MessageText.Fold("HeLLo")=="hello","case folds");
  Check(MessageText.IsRightToLeft("123 - مرحبا hi")&&!MessageText.IsRightToLeft("hi مرحبا")&&!MessageText.IsRightToLeft("12:30 !")&&!MessageText.IsRightToLeft(""),"first strong character decides direction");
  Check(MessageText.IsRightToLeft("שלום")&&!MessageText.IsRightToLeft("😀 ok"),"Hebrew and emoji direction");
  var today=new DateTime(2026,1,1,9,0,0);
  Check(MessageText.DayLabel(today,today)=="Today"&&MessageText.DayLabel(new(2025,12,31,23,59,0),today)=="Yesterday"&&MessageText.DayLabel(new(2025,12,30),today)=="Dec 30, 2025","day labels cross a year boundary");
 }
 sealed class FailingProtector(string root):IStorageProtector{readonly TestProtector inner=new(root);public bool Fail;public Action? During;public byte[] Protect(byte[] d){During?.Invoke();return Fail?throw new IOException("Injected save failure"):inner.Protect(d);}public byte[] Unprotect(byte[] d)=>inner.Unprotect(d);}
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
   Check(e.FromEnd(peer,peer,target.Id)==4&&e.FromEnd(group,e.Id,groupMessage.Id)==1&&e.FromEnd(group,peer,target.Id)==0&&e.FromEnd(peer,e.Id,target.Id)==0,"a message's place is found again");
   store.Add(Text(peer,e.Id,"newer"));Check(e.FromEnd(peer,peer,target.Id)==5,"and follows what arrived since");store.RemoveAt(store.Count-1);
   Check(e.Search(peer,"احمد").Length==1&&e.Search(peer,"lanlog").Length==0&&e.Search(peer,"  ").Length==0&&e.Search(group,"report").Length==0,"search folding and scope");
   Check(e.Search(group,"text").Length==1&&e.Search(peer,"e",1).Length==1,"group copies count once and the limit holds");
   Check(e.ConversationSummaries()[group].Last!.Id==groupMessage.Id&&e.ConversationSummaries()[peer].Last!.FileName=="Quarterly REPORT.pdf","summaries carry the last message");
   Check(ReferenceEquals(e.ConversationSummaries(),e.ConversationSummaries()),"unchanged summaries are reused");
   var before=File.ReadAllBytes(Path.Combine(root,"state.txt"));protector.Fail=true;
   try{e.DeleteMessage(peer,target.Id);throw new Exception("FAIL: delete ignored a failed save");}catch(IOException){}finally{protector.Fail=false;}
   Check(e.Messages(peer).Any(m=>m.Id==target.Id)&&!Hidden(e).Contains(peer+"/"+target.Id)&&File.ReadAllBytes(Path.Combine(root,"state.txt")).SequenceEqual(before),"a failed delete changes nothing");
   int unread=e.ConversationSummaries()[peer].Unread;e.DeleteMessage(peer,target.Id);
   Check(e.FromEnd(peer,peer,target.Id)==0,"a deleted message has no place");
   Check(unread==1&&e.ConversationSummaries()[peer].Unread==0&&e.Messages(peer).Any(m=>m.Id==kept.Id),"delete removes one message and its unread count");
   Check(e.Pending==2,"both group recipients were queued");e.DeleteMessage(e.Id,groupMessage.Id);Check(e.Pending==0&&e.Messages(group).Length==0,"deleting a group message cancels every queued copy");
   e.DeleteMessage(peer,Guid.NewGuid().ToString());
   e.DeleteMessage(peer,hits[0].Message.Id);Check(e.Search(peer,"report").Length==0,"a file that was never downloaded can be deleted");
  }
  foreach(var name in new[]{"state.txt","state.txt.bak"}){
   var text=System.Text.Encoding.UTF8.GetString(protector.Unprotect(File.ReadAllBytes(Path.Combine(root,name))[7..]));
   Check(!text.Contains("M\t"+target.Id)&&text.Contains("H\t"+peer+"/"+target.Id),name+" no longer holds the deleted message");
  }
  // Files that a deleted message could not take with it go at the next start, and only those.
  var files=Path.Combine(root,"attachments");string Stored(string id,string end=".sec")=>Path.Combine(files,peer+"-"+id+end);var unknown=Guid.NewGuid().ToString();
  Directory.CreateDirectory(Stored(target.Id,".sec.parts"));foreach(var path in new[]{Stored(target.Id),Stored(target.Id,".sec.source"),Path.Combine(Stored(target.Id,".sec.parts"),"0.sec"),Stored(kept.Id),Stored(unknown),Path.Combine(files,"notes.sec")})File.WriteAllText(path,"x");
  using var again=new PeerEngine(root,"x",protector);Check(Directory.GetFileSystemEntries(files).Select(Path.GetFileName).Order().SequenceEqual(new[]{Stored(kept.Id),Stored(unknown),Path.Combine(files,"notes.sec")}.Select(Path.GetFileName).Order()),"a start removes what deleted messages left behind, and nothing else");
  Check(again.Messages(peer).All(m=>m.Id!=target.Id)&&Hidden(again).Contains(peer+"/"+target.Id),"delete survives restart");
 }
 [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Field,Name="queueEpoch")] static extern ref long QueueEpoch(PeerEngine e);
 static T Private<T>(PeerEngine e,string method,params object?[] values)=>(T)typeof(PeerEngine).GetMethod(method,Flags)!.Invoke(e,values)!;
 static void Refused(Action action,string words,string label){try{action();}catch(IOException e){Check(e.Message.Contains(words),label+", said: "+e.Message);return;}throw new Exception("FAIL: "+label);}
 // Who a message waits for and why, and taking it back, including around a send in progress.
 static void Waiting(string root)
 {
  var protector=new FailingProtector(root);string sara=Guid.NewGuid().ToString(),omar=Guid.NewGuid().ToString(),lina=Guid.NewGuid().ToString(),gone=Guid.NewGuid().ToString(),group=Guid.NewGuid().ToString();
  using var e=new PeerEngine(root,"Local",protector);var store=Store(e);
  var peers=(Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Flags)!.GetValue(e)!;var groups=(Dictionary<string,PeerEngine.Group>)typeof(PeerEngine).GetField("groups",Flags)!.GetValue(e)!;
  peers[sara]=new(sara,"Sara","127.0.0.9",9,0,"f","f");peers[omar]=new(omar,"Omar","127.0.0.9",9,0,"f","");peers[lina]=new(lina,"Lina","127.0.0.9",9,0,"new","old");
  groups[group]=new(group,e.Id,"Team",[e.Id,sara,omar,lina]);
  var one=Text(e.Id,sara,"> Sara: hi\nmy answer",status:"Queued");var shared=Text(e.Id,sara,"to the team",group,"Delivered") with{Time=one.Time+5};var old=Text(e.Id,gone,"long ago",status:"Queued") with{Time=1700000000000};
  store.AddRange([old,one,shared,shared with{To=omar,Status="Queued"},shared with{To=lina,Status="Queued"},shared with{To=gone,Status="Queued"},Text(sara,e.Id,"incoming",status:"Received"),Text(e.Id,sara,"done",status:"Delivered")]);e.Rename("Local");
  var list=e.WaitingMessages();Check(list.Select(w=>w.Message.Id).SequenceEqual([shared.Id,one.Id,old.Id])&&e.WaitingCount==3&&e.Pending==5,"one entry per message, newest first");
  Check(list[0].Name=="Team"&&list[0].Conversation==group&&list[0].Reached==1&&list[0].Waiting.Select(w=>w.Name+":"+w.Reason).SequenceEqual(["Omar:NotVerified","Lina:KeyChanged","Device "+gone[..8]+":NotAContact"]),"a group entry names who is still missing and why");
  Check(list[0].Detail.StartsWith("1 of 4 have it. Waiting for Omar (not verified), Lina (")&&list[0].Attention&&list[0].Consequence.Contains("can still pass it on"),"a partly delivered group message says it cannot be recalled");
  Check(list[1].Detail=="Sara: this device is offline"&&!list[1].Attention&&list[1].Consequence=="Sara has not received it and will not get it.","a one-to-one entry says why it waits");
  Check(list[2].Waiting[0].Reason==WaitReason.NotAContact&&list[2].Message.Time==1700000000000,"an old message to a removed contact is still listed");
  peers[gone]=new(gone,"Sara","127.0.0.9",9,0);Check(e.WaitingMessages()[1].Name=="Sara · "+sara[..8]&&e.WaitingMessages()[2].Name=="Sara · "+gone[..8],"two contacts with one name can be told apart");
  Check(e.DistinctName(sara)=="Sara · "+sara[..8]&&e.DistinctName(gone)=="Sara · "+gone[..8]&&e.DistinctName(omar)=="Omar"&&e.DistinctName(group)=="Team","also where a recipient is chosen");peers.Remove(gone);
  // An announcement that arrives while the state is being written must not be lost.
  PeerEngine.Peer Shown()=>((Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Flags)!.GetValue(e)!)[sara];
  void Announce(long seen){var shown=(Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Flags)!.GetValue(e)!;lock(typeof(PeerEngine).GetField("gate",Flags)!.GetValue(e)!)shown[sara]=shown[sara] with{Seen=seen};}
  protector.During=()=>{protector.During=null;Announce(12345);};e.Rename("Local");Check(Shown().Seen==12345,"presence seen during a save is kept");
  long during=0;protector.During=()=>{protector.During=null;during=Shown().Seen;};e.Rename("Local");Check(during==12345&&Shown().Seen==12345,"and is still there during the next one");Announce(0);peers=(Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Flags)!.GetValue(e)!;
  // A send in progress wins; one that was cut off leaves a doubt behind.
  Check(Private<bool>(e,"BeginSend",one.Id,sara,false)&&e.Waiting(one.Id)!.Sending,"a send in progress is shown");
  Refused(()=>e.CancelWaiting(one.Id),"being sent right now","a message on its way out is not taken back");Check(e.WaitingCount==3,"and stays in the list");
  typeof(PeerEngine).GetMethod("EndSend",Flags)!.Invoke(e,[one.Id,sara,false]);Check(e.Waiting(one.Id) is {Unconfirmed:true,Sending:false} cut&&cut.Consequence.Contains("may already have it"),"a cut-off send is reported as uncertain");
  // While the removal is being written, a delivery thread must not claim the message.
  bool? claimed=null;protector.During=()=>{protector.During=null;var t=new Thread(()=>claimed=Private<bool>(e,"BeginSend",one.Id,sara,false));t.Start();t.Join(5000);};
  e.CancelWaiting(one.Id);Check(claimed==false&&e.Waiting(one.Id)==null&&Hidden(e).Contains(e.Id+"/"+one.Id),"a delivery cannot start while a message is being taken back");
  Refused(()=>e.CancelWaiting(one.Id),"no longer waiting","taking back twice is refused");Refused(()=>e.CancelWaiting(store[^1].Id),"no longer waiting","a delivered message cannot be taken back");
  protector.Fail=true;try{Refused(()=>e.CancelWaiting(old.Id),"Injected","a failed save is reported");}finally{protector.Fail=false;}
  Check(e.Waiting(old.Id)!=null&&Private<bool>(e,"BeginSend",old.Id,gone,false),"and leaves the message waiting and sendable");typeof(PeerEngine).GetMethod("EndSend",Flags)!.Invoke(e,[old.Id,gone,true]);
  int writes=0;protector.During=()=>{if(++writes==2)throw new System.Security.Cryptography.CryptographicException("Injected encryption failure");};
  var warning=e.CancelWaiting(shared.Id);protector.During=null;Check(writes==2&&warning?.Contains("backup copy")==true&&e.Waiting(shared.Id)==null,"a message that is gone is not reported as still waiting when only the backup failed");
  Check(Private<bool>(e,"BeginSend",old.Id,gone,false),"a send starts");var ending=Task.Run(async()=>{await Task.Delay(200);typeof(PeerEngine).GetMethod("EndSend",Flags)!.Invoke(e,[old.Id,gone,false]);});
  Check(e.CancelWaiting(old.Id)==null&&ending.IsCompleted,"taking back waits for a send that is about to end");Check(e.WaitingMessages().Length==0&&e.Pending==0&&e.WaitingCount==0,"nothing is left waiting");
  var later=Text(e.Id,sara,"before the restart",status:"Queued");store.Add(later);var team=Text(e.Id,sara,"team before the restart",group,"Queued");store.Add(team);e.Rename("Local");e.Dispose();
  using var again=new PeerEngine(root,"x",protector);Check(again.Waiting(later.Id)!.Consequence.StartsWith("Sara has not confirmed receiving it, but it may already")&&again.Waiting(team.Id)!.Consequence.StartsWith("Nobody in the group has confirmed"),"after a restart the app no longer claims to know that nothing arrived");
 }
 // Real devices: what was taken back never arrives, and what one member already had still spreads.
 static async Task TakeBack(string root)
 {
  PeerEngine Make(string name)=>new(Path.Combine(root,name),name,new TestProtector(Path.Combine(root,name)));
  using var a=Make("a");using var b=Make("b");var c=Make("c");
  try{
   a.Start("127.0.0.33",46994,46993);b.Start("127.0.0.34",46994,46993);c.Start("127.0.0.35",46994,46993);
   var all=new[]{a,b,c};string At(PeerEngine e)=>"127.0.0."+(33+Array.IndexOf(all,e))+":46994";
   foreach(var x in all)foreach(var y in all)if(x!=y)await x.AddAddress(At(y));
   foreach(var x in all)foreach(var y in all)if(x!=y)x.Verify(y.Id,x.PairingCode(y.Id));
   var group=a.CreateGroup("Team",[b.Id,c.Id]);await Until(()=>b.Groups.Length==1&&c.Groups.Length==1,"the group reaches everyone");
   c.GoOffline();a.Queue(c.Id,"taken back");a.Queue(c.Id,"kept");a.Queue(group,"half delivered");
   await Until(()=>a.WaitingMessages().FirstOrDefault(w=>w.Group) is {Reached:1}&&b.Messages(group).Length==1,"one member receives the group message");
   var waiting=a.WaitingMessages();Check(waiting.Length==3&&waiting.All(w=>w.Waiting.Single().Id==c.Id),"everything waits for the absent device");
   // A member asking for what it is missing also counts as a send in progress, for a moment.
   foreach(var w in waiting.Where(w=>w.Message.Text!="kept"))for(int i=0;;i++)try{a.CancelWaiting(w.Message.Id);break;}catch(IOException busy)when(i<100&&busy.Message.Contains("right now")){await Task.Delay(100);}
   c.Start("127.0.0.35",46994,46993);await Until(()=>c.Messages(a.Id).Any(m=>m.Text=="kept"),"the rest is still delivered",30);
   Check(c.Messages(a.Id).All(m=>m.Text!="taken back"),"a message taken back never arrives");
   await Until(()=>c.Messages(group).Any(m=>m.Text=="half delivered"),"a member who had the group message passes it on, as the app warns",60);
   // C holds "kept" a moment before its confirmation is stored here.
   await Until(()=>a.WaitingCount==0,"what arrived leaves the list, saw "+string.Join(" / ",a.WaitingMessages().Select(w=>w.Message.Text+": "+w.Detail)),10);
   Check(a.Messages(group).Length==0,"a message taken back does not return to the sender");Check(c.Messages(a.Id).All(m=>m.Text!="taken back"),"and has still not reached the other device");
   // C has left the group but the owner is away, so B still writes to it there and C refuses.
   a.GoOffline();c.DeleteConversation(group);b.Queue(group,"refused by C");b.Queue(c.Id,"direct after a refused one");
   await Until(()=>c.Messages(b.Id).Any(m=>m.Text=="direct after a refused one"),"a refused group message does not hold back direct ones",15);
   await Until(()=>b.WaitingMessages().Any(m=>m.Message.Text=="refused by C"&&m.Waiting.Any(w=>w.Id==c.Id&&w.Reason==WaitReason.Refused)),"and the list says it was not accepted",10);
   // A long queue for a group the other side left must not cost one connection per message.
   var refused=(Dictionary<(string Id,string To),long>)typeof(PeerEngine).GetField("refused",Flags)!.GetValue(b)!;int before=refused.Count;long passes=b.DeliveryPasses;
   for(int i=0;i<8;i++)b.Queue(group,"refused too "+i);b.Queue(c.Id,"direct after many");await Until(()=>c.Messages(b.Id).Any(m=>m.Text=="direct after many"),"direct messages pass a long refused queue",15);
   int added=refused.Count-before;Check(added<=b.DeliveryPasses-passes,"one refusal per group in each pass, saw "+added+" in "+(b.DeliveryPasses-passes));
   // Every refused message gets its turn again, not only the first one.
   var gate=typeof(PeerEngine).GetField("gate",Flags)!.GetValue(b)!;Dictionary<(string Id,string To),long> first;lock(gate)first=new(refused);await Until(()=>{lock(gate)return first.Keys.All(k=>refused.GetValueOrDefault(k)>first[k]);},"refused messages take turns",60);
   c.Revoke(b.Id);b.Queue(c.Id,"not verified back");await Until(()=>b.WaitingMessages().Any(w=>w.Message.Text=="not verified back"&&w.Waiting[0].Reason==WaitReason.NotVerifiedByThem),"a contact who has not verified this device is named as the cause",10);
  }finally{c.Dispose();}
 }
 // Continuous sending must not hold back the regular check of the other device, which also syncs groups.
 // The other side here takes a moment to hang up, and new work arrives during every attempt, so one
 // delivery loop never ends.
 static async Task Busy(string root)
 {
  using var stop=new CancellationTokenSource();var slow=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Parse("127.0.0.37"),46996);slow.Start();
  _=Task.Run(async()=>{try{while(true){var client=await slow.AcceptTcpClientAsync(stop.Token);_=Task.Delay(200).ContinueWith(_=>client.Dispose());}}catch(Exception){}});
  try{
   using var e=new PeerEngine(root,"Busy",new TestProtector(root));var to=Guid.NewGuid().ToString();((Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",Flags)!.GetValue(e)!)[to]=new(to,"Slow","127.0.0.37",46996,0,"f","f");
   e.Start("127.0.0.36",46996,46995);_=Task.Run(async()=>{while(!stop.IsCancellationRequested){Interlocked.Increment(ref QueueEpoch(e));await Task.Delay(10);}});e.Queue(to,"never arrives");
   await Until(()=>e.DeliveryPasses>=3,"a busy loop runs");long probes=e.DeliveryProbes,passes=e.DeliveryPasses;((DeliveryPacing)typeof(PeerEngine).GetField("deliveryPacing",Flags)!.GetValue(e)!).Reset(to);
   await Until(()=>e.DeliveryPasses>=passes+3,"and goes on");Check(e.DeliveryProbes>probes,"a busy contact is still checked");
  }finally{stop.Cancel();slow.Stop();}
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
  // A file sent as the whole answer keeps its quote, which a forward leaves out.
  b.QueueFile(a.Id,"> A: which one?","answer.png",picture);await Until(()=>a.Messages(b.Id).Any(m=>m.FileName=="answer.png"&&a.HasAttachment(m)),"a file answers a quote");
  await a.ForwardAsync(a.Messages(b.Id).Last(m=>m.FileName=="answer.png"),b.Id);Check(a.Messages(b.Id).Last() is {FileName:"answer.png",Text:""} sent&&sent.From==a.Id,"and is forwarded without it");
  // Deleting a message whose file is in use: by this app, by another program, and by its own download.
  async Task<(PeerEngine.Message Message,string Parts)> Arrived(string name){b.QueueFile(a.Id,"",name,picture);await Until(()=>a.Messages(b.Id).Any(m=>m.FileName==name&&a.HasAttachment(m)&&!a.Downloading(m)),name+" arrives");var m=a.Messages(b.Id).Last(m=>m.FileName==name);return (m,AttachmentPath(a,m)+".parts");}
  var (held,heldParts)=await Arrived("held.png");using(var reading=Private<Stream>(a,"OpenContent",held)){Check(reading.ReadByte()==picture[0],"the file is being read");a.DeleteMessage(held.From,held.Id);Check(!Directory.Exists(heldParts),"deleting removes a file this app is reading");}
  var (locked,lockedParts)=await Arrived("locked.png");using(new FileStream(Path.Combine(lockedParts,"0.sec"),FileMode.Open,FileAccess.Read,FileShare.Read)){a.DeleteMessage(locked.From,locked.Id);Check(File.Exists(Path.Combine(lockedParts,"0.sec")),"another program holds the file");}
  await Until(()=>!Directory.Exists(lockedParts),"and it goes once that program lets go",8);
  var large=new byte[60_000_000];b.QueueFile(a.Id,"","large.png",large);await Until(()=>a.Messages(b.Id).Any(m=>m.FileName=="large.png"),"a large picture is offered");var coming=a.Messages(b.Id).Last(m=>m.FileName=="large.png");var comingParts=AttachmentPath(a,coming)+".parts";
  await Until(()=>Directory.Exists(comingParts)&&Directory.EnumerateFiles(comingParts,"*.tmp").Any(),"and is being downloaded");a.DeleteMessage(coming.From,coming.Id);await Until(()=>!a.Downloading(coming)&&!Directory.Exists(comingParts),"deleting it stops the download and leaves nothing",8);
  // Receipts and avatars still travel promptly from an idle state.
  await Task.Delay(3000);a.Queue(b.Id,"receipt check");await Until(()=>b.Messages(a.Id).Any(m=>m.Text=="receipt check"),"message from idle",3);
  b.MarkRead(a.Id);await Until(()=>a.Messages(b.Id).Any(m=>m.Text=="receipt check"&&m.Status=="Seen"),"receipt from idle",6);
  await Task.Delay(1500);b.SetAvatar([1,2,3,4]);await Until(()=>a.PeerAvatar(b.Id)?.Length==4,"new picture from idle",4);
  await Task.Delay(1500);b.SetAvatar(null);await Until(()=>a.PeerAvatar(b.Id)==null,"a removed picture from idle",4);
  await Task.Delay(3000);long probes=a.DeliveryProbes,passes=a.DeliveryPasses;await Task.Delay(16000);
  long idleProbes=a.DeliveryProbes-probes;Check(idleProbes is >=1 and <=3&&a.DeliveryPasses-passes==idleProbes,"16 idle seconds use at most three probes, saw "+idleProbes);
  Check(a.Peers.Single().Online&&b.Peers.Single().Online,"both stay online while idle");
  int changes=0;a.Changed+=()=>Interlocked.Increment(ref changes);b.Dispose();
  await Until(()=>!a.Peers.Single().Online&&changes>0,"leaving is noticed and announced to the UI",18);
 }
}
