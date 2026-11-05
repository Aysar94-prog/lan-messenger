using System.Reflection;
using LanMessenger;

static class SummaryCheck
{
 public static void Run(string output)
 {
  string root=Path.Combine(Path.GetFullPath(output),"summary-check-"+Guid.NewGuid().ToString("N"));
  string peer=Guid.NewGuid().ToString(),group=Guid.NewGuid().ToString(),other=Guid.NewGuid().ToString();
  int checks=0;
  using(var e=new PeerEngine(root,"Summary",new TestProtector(root))) {
   var messages=(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(e)!;
   var peers=(Dictionary<string,PeerEngine.Peer>)typeof(PeerEngine).GetField("peers",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(e)!;
   peers[peer]=new(peer,"Peer","127.0.0.1",1,0);
   void Check(string stage){if(stage is "arrivals and group recipient duplicates" or "receipts" or "expiry/removal")typeof(PeerEngine).GetMethod("InvalidateMessagePages",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(e,null);Verify(e,new[]{peer,group,other},stage);checks++;}
   Check("empty");
   var random=new Random(1701);
   for(int i=0;i<2000;i++) {
    bool mine=i%2==0,isGroup=i%3==0;string id=Guid.NewGuid().ToString();
    var m=new PeerEngine.Message(id,mine?e.Id:peer,mine?peer:e.Id,"Text",PeerEngine.Now+random.Next(10000),new[]{"Received","Read","Seen","Queued","Delivered"}[i%5],isGroup?group:"");
    messages.Add(m);
    if(isGroup&&mine)messages.Add(m with{To=other,Status="Seen",Time=m.Time+100000});
   }
   Check("arrivals and group recipient duplicates");
   _=e.RecentMessages(peer,10);e.MarkRead(peer);Check("mark direct read");_=e.RecentMessages(group,10);e.MarkRead(group);Check("mark group read");
   for(int i=0;i<messages.Count;i+=7)messages[i]=messages[i] with{Status="Seen"};Check("receipts");
   // Removes modelled expired/deleted records; the derived snapshot must not retain them.
   messages.RemoveAll(m=>m.Time%2==0);Check("expiry/removal");
   e.Rename("Persist fixture");
   using(var restored=new PeerEngine(root,"Ignored",new TestProtector(root))) {Verify(restored,new[]{peer,group,other},"restart");checks++;}
   _=e.RecentMessages(peer,10);e.ClearConversation(peer);Check("clear direct");_=e.RecentMessages(group,10);e.ClearConversation(group);Check("clear group");
   e.DeleteConversation(peer);Check("delete peer");
  }
  Console.WriteLine($"PASS|conversation-summary-and-pages|{checks} states (each compared with legacy Messages/Unread)");
  var failureRoot=Path.Combine(root,"save-failure");var protector=new FailingProtector(failureRoot);
  using var failed=new PeerEngine(failureRoot,"Failure",protector);
  var rows=(List<PeerEngine.Message>)typeof(PeerEngine).GetField("messages",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(failed)!;
  rows.Add(new(Guid.NewGuid().ToString(),peer,failed.Id,"Durable",PeerEngine.Now,"Received"));failed.Rename("Persisted");_=failed.RecentMessages(peer,10);
  byte[] before=File.ReadAllBytes(Path.Combine(failureRoot,"state.txt"));protector.Fail=true;
  try{failed.MarkRead(peer);throw new Exception("Save failure was not propagated");}catch(IOException){}finally{protector.Fail=false;}
  if(failed.RecentMessages(peer,10).Items.Single().Status!="Received"||!File.ReadAllBytes(Path.Combine(failureRoot,"state.txt")).SequenceEqual(before))throw new Exception("Failed save exposed stale/uncommitted page or changed primary");
  Console.WriteLine("PASS|page-cache|failed-save rollback and primary preservation");
 }
 sealed class FailingProtector(string root):IStorageProtector {
  readonly TestProtector inner=new(root);public bool Fail;
  public byte[] Protect(byte[] data){if(Fail)throw new IOException("Injected save failure");return inner.Protect(data);}
  public byte[] Unprotect(byte[] data)=>inner.Unprotect(data);
 }
 static void Verify(PeerEngine e,IEnumerable<string> ids,string stage)
 {
  var summaries=e.ConversationSummaries();
  foreach(string id in ids) {
   var old=e.Messages(id);long last=old.Length==0?0:old.Max(m=>m.Time);int unread=e.Unread(id);
   var actual=summaries.TryGetValue(id,out var s)?s:new();
   if(actual.LastActivity!=last||actual.Unread!=unread)throw new Exception($"{stage}: {id} expected {last}/{unread}, got {actual}");
   foreach(int limit in new[]{0,1,10,30,600,601,10000}){
    var page=e.RecentMessages(id,limit);var expected=old.TakeLast(limit).ToArray();
    if(page.TotalCount!=old.Length||!page.Items.SequenceEqual(expected))throw new Exception($"{stage}: page {limit} differs from legacy query");
   }
   var returned=e.RecentMessages(id,10);if(returned.Items.Length>0)returned.Items[0]=returned.Items[0] with{Text="Caller mutation"};
   if(!e.RecentMessages(id,10).Items.SequenceEqual(old.TakeLast(10)))throw new Exception("Page cache exposed its array");
  }
  for(int i=0;i<8;i++)e.RecentMessages(Guid.NewGuid().ToString(),10);
  var cache=(System.Collections.IDictionary)typeof(PeerEngine).GetField("messagePages",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(e)!;
  if(cache.Count>3)throw new Exception("Unbounded page cache");
 }
}
