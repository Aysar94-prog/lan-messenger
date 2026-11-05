package net.lanmsg.chat;
import java.io.File;
import java.util.*;
public final class SummaryCheck {
 static int checks;
 static void verify(PeerEngine e,String[] ids,String stage){
  Map<String,PeerEngine.ConversationSummary> summaries=e.conversationSummaries();
  for(String id:ids){long last=0;for(PeerEngine.Message m:e.messages(id))last=Math.max(last,m.time);int unread=e.unread(id);PeerEngine.ConversationSummary s=summaries.get(id);
   if((s==null?0:s.lastActivity)!=last||(s==null?0:s.unread)!=unread)throw new AssertionError(stage+": "+id);
   List<PeerEngine.Message> all=e.messages(id);
   for(int limit:new int[]{0,1,10,30,600,601,10000}){PeerEngine.MessagePage page=e.recentMessages(id,limit);List<PeerEngine.Message> expected=all.subList(Math.max(0,all.size()-limit),all.size());if(page.totalCount!=all.size()||page.items.size()!=expected.size())throw new AssertionError(stage+": page count");for(int i=0;i<expected.size();i++){PeerEngine.Message a=page.items.get(i),b=expected.get(i);if(!a.id.equals(b.id)||!a.from.equals(b.from)||!a.status.equals(b.status)||a.time!=b.time||!a.to.equals(b.to)||!a.text.equals(b.text))throw new AssertionError(stage+": page differs");}}
   PeerEngine.MessagePage returned=e.recentMessages(id,10);if(!returned.items.isEmpty())returned.items.get(0).text="Caller mutation";List<PeerEngine.Message> fresh=e.recentMessages(id,10).items;for(PeerEngine.Message m:fresh)if(m.text.equals("Caller mutation"))throw new AssertionError("Cache exposed mutable messages");
  }checks++;
  for(int i=0;i<8;i++)e.recentMessages(UUID.randomUUID().toString(),10);try{java.lang.reflect.Field cache=e.getClass().getDeclaredField("messagePages");cache.setAccessible(true);if(((Map<?,?>)cache.get(e)).size()>3)throw new AssertionError("Unbounded cache");}catch(ReflectiveOperationException failure){throw new AssertionError(failure);}
 }
 public static void main(String[] args)throws Exception{
  File root=new File(args[0],"android-summary-"+UUID.randomUUID());String peer=UUID.randomUUID().toString(),group=UUID.randomUUID().toString(),other=UUID.randomUUID().toString();String[] ids={peer,group,other};
  try(PeerEngine e=new PeerEngine(root,"Summary",new TestProtector(root))){
   e.peers.put(peer,new PeerEngine.Peer(peer,"Peer","127.0.0.1",1));verify(e,ids,"empty");Random random=new Random(1701);
   for(int i=0;i<2000;i++){
    boolean mine=i%2==0,isGroup=i%3==0;String id=UUID.randomUUID().toString();
    PeerEngine.Message m=new PeerEngine.Message(id,mine?e.id:peer,mine?peer:e.id,"Text",System.currentTimeMillis()+random.nextInt(10000),new String[]{"Received","Read","Seen","Queued","Delivered"}[i%5],isGroup?group:"","",0,"");e.messages.add(m);
    if(isGroup&&mine){PeerEngine.Message copy=m.copy();copy.to=other;copy.status="Seen";copy.time+=100000;e.messages.add(copy);}
   }
   e.rename("Seed committed");verify(e,ids,"arrivals and group recipient duplicates");e.recentMessages(peer,10);e.markRead(peer);verify(e,ids,"mark direct read");e.recentMessages(group,10);e.markRead(group);verify(e,ids,"mark group read");
   for(int i=0;i<e.messages.size();i+=7)e.messages.get(i).status="Seen";e.rename("Receipts committed");verify(e,ids,"receipts");e.messages.removeIf(m->m.time%2==0);e.rename("Expiry committed");verify(e,ids,"expiry/removal");e.rename("Persist fixture");
   try(PeerEngine restored=new PeerEngine(root,"Ignored",new TestProtector(root))){verify(restored,ids,"restart");}
   e.recentMessages(peer,10);e.clearConversation(peer);verify(e,ids,"clear direct");e.recentMessages(group,10);e.clearConversation(group);verify(e,ids,"clear group");e.deleteConversation(peer);verify(e,ids,"delete peer");
  }
  System.out.println("PASS|conversation-summary-and-pages|"+checks+" states (each compared with legacy messages/unread)");
  File failureRoot=new File(root,"save-failure");TestProtector inner=new TestProtector(failureRoot);boolean[] fail={false};SecureIdentity.Protector protector=new SecureIdentity.Protector(){public byte[] protect(byte[] bytes)throws Exception{if(fail[0])throw new java.io.IOException("Injected save failure");return inner.protect(bytes);}public byte[] unprotect(byte[] bytes)throws Exception{return inner.unprotect(bytes);}};
  try(PeerEngine e=new PeerEngine(failureRoot,"Failure",protector)){
   e.messages.add(new PeerEngine.Message(UUID.randomUUID().toString(),peer,e.id,"Durable",System.currentTimeMillis(),"Received"));e.rename("Persisted");e.recentMessages(peer,10);byte[] before=java.nio.file.Files.readAllBytes(new File(failureRoot,"state.txt").toPath());fail[0]=true;
   try{e.markRead(peer);throw new AssertionError("Save failure not propagated");}catch(java.io.IOException expected){}finally{fail[0]=false;}
   if(!e.recentMessages(peer,10).items.get(0).status.equals("Received")||!Arrays.equals(before,java.nio.file.Files.readAllBytes(new File(failureRoot,"state.txt").toPath())))throw new AssertionError("Failed save exposed stale/uncommitted page or changed primary");
  }
  System.out.println("PASS|page-cache|failed-save rollback and primary preservation");
 }
}
