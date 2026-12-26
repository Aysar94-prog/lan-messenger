package net.lanmsg.chat;

import java.io.*;
import java.nio.file.Files;
import java.text.SimpleDateFormat;
import java.util.*;
import java.util.concurrent.Callable;
import java.util.concurrent.atomic.AtomicReference;
import java.util.function.BooleanSupplier;

/** Android engine: reply/search text rules, cached summaries, search, delete-for-me and forwarding,
 *  against real engines on loopback with portable test protection. Counterpart of
 *  tests/MeasureWindows/MessageToolsCheck.cs. */
public final class MessageToolsCheck {
  static int passed;
  static synchronized void check(boolean value,String label){if(!value)throw new AssertionError("FAIL: "+label);passed++;}
  static void until(BooleanSupplier condition,String label,int seconds)throws Exception {long end=System.nanoTime()+seconds*1_000_000_000L;while(!condition.getAsBoolean()){if(System.nanoTime()>end)throw new AssertionError("TIMEOUT: "+label);Thread.sleep(40);}check(true,label);}
  static PeerEngine.Message text(String from,String to,String text,String group,String status){return new PeerEngine.Message(UUID.randomUUID().toString(),from,to,text,System.currentTimeMillis(),status,group,"",0,"");}
  static PeerEngine.Message file(String from,String to,String name){return new PeerEngine.Message(UUID.randomUUID().toString(),from,to,"",System.currentTimeMillis(),"Seen","",name,3,String.join("",Collections.nCopies(64,"a")));}
  static boolean has(PeerEngine e,String conversation,String id){for(PeerEngine.Message m:e.messages(conversation))if(m.id.equals(id))return true;return false;}
  static PeerEngine.Message find(PeerEngine e,String conversation,java.util.function.Predicate<PeerEngine.Message> wanted){PeerEngine.Message found=null;for(PeerEngine.Message m:e.messages(conversation))if(wanted.test(m))found=m;return found;}
  static byte[] state(File root,String name)throws Exception{return Files.readAllBytes(new File(root,name).toPath());}

  public static void main(String[] args)throws Exception {
    File root=new File(args[0],"android-message-tools-"+UUID.randomUUID());
    rules();localState(new File(root,"local"));waiting(new File(root,"waiting"));windows(new File(root,"window"));AtomicReference<Throwable> other=new AtomicReference<>();Thread back=new Thread(()->{try{takeBack(new File(root,"back"));}catch(Throwable e){other.set(e);}});back.start();try{network(new File(root,"net"));}finally{back.join();}if(other.get()!=null)throw new AssertionError(other.get());
    System.out.println("PASS|message-tools|"+passed+" checks");
  }

  static void rules()throws Exception {
    PeerEngine.Message m=text("x","y","Hello\n  there\tfriend","","Seen");
    check(MessageText.quoteLine("Sam",m).equals("> Sam: Hello there friend"),"quote is one collapsed line");
    check(Arrays.equals(MessageText.splitQuote("> Sam: hi\nyes"),new String[]{"Sam: hi","yes"}),"reply splits");
    for(String plain:new String[]{"> only a quote","> \nbody",">no space\nbody","normal\n> later","> a\n  "})check(Arrays.equals(MessageText.splitQuote(plain),new String[]{"",plain}),"not a reply: "+plain);
    m.text="> Sam: first\nsecond";check(MessageText.quoteLine("Al",m).equals("> Al: second"),"quoting a reply uses its own words");
    m.text=String.join("",Collections.nCopies(98,"a"))+"\uD83D\uDE00\uD83D\uDE00\uD83D\uDE00";String cut=MessageText.excerpt(m);
    check(cut.length()<=100&&cut.endsWith("…")&&!Character.isHighSurrogate(cut.charAt(cut.length()-2)),"excerpt is cut without breaking an emoji");
    m.fileName=VoiceMarker.fileName("1");check(MessageText.excerpt(m).equals("Voice message"),"voice excerpt");m.fileName="a.pdf";check(MessageText.excerpt(m).equals("a.pdf"),"file excerpt");
    check(MessageText.reply("> Sam: hi"," yes ",false).equals("> Sam: hi\nyes")&&MessageText.reply(null,"a",true).equals("a")&&MessageText.reply("> Sam: hi"," ",false).isEmpty()&&MessageText.reply("> Sam: hi"," ",true).equals("> Sam: hi"),"reply text");
    m.text="> Sam: hi";boolean answered=Arrays.equals(MessageText.splitQuote(m),new String[]{"Sam: hi",""});m.fileName="";check(answered&&Arrays.equals(MessageText.splitQuote(m),new String[]{"","> Sam: hi"}),"a file can answer a quote without words");
    check(PeerEngine.foldSearch("أَهْلاً إلى المدرسةِ").equals(PeerEngine.foldSearch("اهلا الي المدرسه")),"Arabic variants and vowel marks fold together");
    check(PeerEngine.foldSearch("\u0645\u0633\u0624\u0648\u0644 \u0639\u0646 \u0634\u064A\u0621 \u0628\u0647\u064A\u0626\u0629").equals(PeerEngine.foldSearch("\u0645\u0633\u0648\u0648\u0644 \u0639\u0646 \u0634\u064A \u0628\u0647\u064A\u064A\u0647")),"hamza on waw, on ya and alone folds too");
    check(PeerEngine.foldSearch("HeLLo").equals("hello"),"case folds");
    SimpleDateFormat at=new SimpleDateFormat("yyyy-MM-dd HH:mm",Locale.ROOT);long now=at.parse("2026-01-01 09:00").getTime();
    check(MessageText.dayLabel(now,now).equals("Today")&&MessageText.dayLabel(at.parse("2025-12-31 23:59").getTime(),now).equals("Yesterday")&&MessageText.dayLabel(at.parse("2025-12-30 00:00").getTime(),now).equals("Dec 30, 2025"),"day labels cross a year boundary");
    check(MessageText.dayLabel(at.parse("2026-06-01 08:00").getTime(),at.parse("2026-06-09 08:00").getTime()).equals("Monday, Jun 1"),"same-year day label");
    check(MessageText.listTime(now,now).equals("09:00")&&MessageText.listTime(at.parse("2025-12-31 23:59").getTime(),now).equals("Yesterday"),"list times");
    PeerEngine.Message mine=file("me","you","IMG.JPG");
    check(MessageText.preview(mine,"me","Sam","").equals("You: Photo")&&MessageText.preview(mine,"other","Sam","Al").equals("Al: Photo"),"photo previews");
    mine.fileName=CallLogMarker.encode(false,false,0);check(MessageText.preview(mine,"me","Sam","").equals("Missed call"),"missed call preview");
    mine.fileName=CallLogMarker.encode(true,true,65000);check(MessageText.preview(mine,"me","Sam","").equals("You called Sam · 1:05"),"outgoing call preview");
  }

  static final class FailingProtector implements SecureIdentity.Protector {
    final TestProtector inner;volatile int failAfter=-1;volatile Runnable during;
    FailingProtector(File root)throws Exception{inner=new TestProtector(root);}
    public byte[] protect(byte[] data)throws Exception{Runnable now=during;if(now!=null)now.run();if(failAfter==0)throw new IOException("Injected save failure");if(failAfter>0)failAfter--;return inner.protect(data);}
    public byte[] unprotect(byte[] data)throws Exception{return inner.unprotect(data);}
  }
  static void localState(File root)throws Exception {
    String peer=UUID.randomUUID().toString(),group=UUID.randomUUID().toString();FailingProtector protector=new FailingProtector(root);
    PeerEngine.Message target,kept,groupMessage,late;
    try(PeerEngine e=new PeerEngine(root,"Local",protector)){
      target=text(peer,e.id,"The أحمد report","","Received");kept=text(peer,e.id,"keep me","","Seen");
      groupMessage=text(e.id,"m1","group text",group,"Queued");PeerEngine.Message copy=groupMessage.copy();copy.to="m2";copy.time+=500000;
      PeerEngine.Message report=file(peer,e.id,"Quarterly REPORT.pdf");target.time+=90000;
      e.messages.addAll(Arrays.asList(target,kept,groupMessage,copy,file(peer,e.id,CallLogMarker.encode(false,false,0)),file(peer,e.id,VoiceMarker.fileName("abc")),report));e.save();
      List<PeerEngine.SearchHit> hits=e.search(peer,"report",200);
      check(hits.size()==2&&hits.get(0).message.id.equals(report.id)&&hits.get(0).fromEnd==1&&hits.get(1).message.id.equals(target.id)&&hits.get(1).fromEnd==5,"search covers names and text, newest first, with positions");
      check(e.fromEnd(peer,peer,target.id)==5&&e.fromEnd(group,e.id,groupMessage.id)==1&&e.fromEnd(group,peer,target.id)==0&&e.fromEnd(peer,e.id,target.id)==0,"a message's place is found again");
      e.messages.add(text(peer,e.id,"newer","","Seen"));check(e.fromEnd(peer,peer,target.id)==6,"and follows what arrived since");e.messages.remove(e.messages.size()-1);
      check(e.search(peer,"احمد",200).size()==1&&e.search(peer,"lanlog",200).isEmpty()&&e.search(peer,"  ",200).isEmpty()&&e.search(group,"report",200).isEmpty(),"search folding and scope");
      check(e.search(peer,"voice MESS",200).size()==1&&e.search(peer,"lanvoice",200).isEmpty(),"voice messages match by their words");
      check(e.search(group,"text",200).size()==1&&e.search(peer,"e",1).size()==1,"group copies count once and the limit holds");
      e.search(peer,"report",200).get(1).message.text="changed";check(e.search(peer,"report",200).size()==2,"results are copies");
      Map<String,PeerEngine.ConversationSummary> summary=e.conversationSummaries();
      check(summary.get(group).last.to.equals("m1")&&summary.get(peer).last.id.equals(report.id),"summaries carry the last inserted distinct message");
      check(summary.get(peer).lastActivity==target.time&&summary.get(group).lastActivity==groupMessage.time,"activity stays the latest first-copy time");
      check(summary==e.conversationSummaries(),"unchanged summaries are reused");
      e.rename("Local again");check(summary!=e.conversationSummaries(),"a save refreshes summaries");
      byte[] before=state(root,"state.txt");protector.failAfter=0;
      try{e.deleteMessage(peer,target.id);throw new AssertionError("FAIL: delete ignored a failed save");}catch(IOException expected){passed++;}finally{protector.failAfter=-1;}
      check(has(e,peer,target.id)&&!e.hidden.contains(peer+"/"+target.id)&&Arrays.equals(before,state(root,"state.txt"))&&e.messages.indexOf(target)==0,"a failed delete changes nothing");
      check(e.conversationSummaries().get(peer).unread==1&&e.recentMessages(peer,10).items.size()==5,"views show the restored message");
      e.deleteMessage(peer,target.id);
      check(e.conversationSummaries().get(peer).unread==0&&!has(e,peer,target.id)&&has(e,peer,kept.id)&&e.recentMessages(peer,10).totalCount==4,"delete removes one message and its unread count");
      check(e.pending()==2,"both group recipients were queued");e.deleteMessage(e.id,groupMessage.id);
      check(e.pending()==0&&e.messages(group).isEmpty()&&!e.conversationSummaries().containsKey(group),"deleting a group message cancels every queued copy");
      e.deleteMessage(peer,UUID.randomUUID().toString());check(e.hidden.size()==2,"an unknown message changes nothing");
      // Primary saved, backup refresh failed: the message is still gone from the view and its data deleted.
      late=file(peer,e.id,"late.pdf");e.messages.add(late);AttachmentStore.storeAttachment(e,late,new byte[]{1,2,3});e.save();protector.failAfter=1;
      try{e.deleteMessage(peer,late.id);throw new AssertionError("FAIL: backup failure hidden");}catch(IOException expected){passed++;}finally{protector.failAfter=-1;}
      check(!has(e,peer,late.id)&&!e.attachmentPath(late).exists(),"a failed backup refresh still removes the message and its file");e.save();
    }
    for(String name:new String[]{"state.txt","state.txt.bak"}){
      byte[] stored=state(root,name);String text=new String(protector.unprotect(Arrays.copyOfRange(stored,PeerEngine.MAGIC.length,stored.length)),"UTF-8");
      check(!text.contains("M\t"+target.id)&&text.contains("H\t"+peer+"/"+target.id),name+" no longer holds the deleted message");
    }
    try(PeerEngine again=new PeerEngine(root,"x",protector)){check(!has(again,peer,target.id)&&!has(again,peer,late.id)&&again.hidden.contains(peer+"/"+target.id),"delete survives restart");}
  }

  static void refused(Callable<?> action,String words,String label)throws Exception{try{action.call();}catch(IOException e){check(e.getMessage().contains(words),label+", said: "+e.getMessage());return;}throw new AssertionError("FAIL: "+label);}
  static PeerEngine.Message to(PeerEngine.Message m,String to,String status){PeerEngine.Message copy=m.copy();copy.to=to;copy.status=status;return copy;}
  static void contact(PeerEngine e,String id,String name,String fingerprint,String verified){PeerEngine.Peer p=new PeerEngine.Peer(id,name,"127.0.0.9",9);p.fingerprint=fingerprint;p.verified=verified;e.peers.put(id,p);}
  // Who a message waits for and why, and taking it back, including around a send in progress.
  static void waiting(File root)throws Exception {
    FailingProtector protector=new FailingProtector(root);String sara=UUID.randomUUID().toString(),omar=UUID.randomUUID().toString(),lina=UUID.randomUUID().toString(),gone=UUID.randomUUID().toString(),group=UUID.randomUUID().toString();PeerEngine.Message later,team2;
    try(PeerEngine e=new PeerEngine(root,"Local",protector)){
      contact(e,sara,"Sara","f","f");contact(e,omar,"Omar","f","");contact(e,lina,"Lina","new","old");
      e.groups.put(group,new PeerEngine.Group(group,e.id,"Team",new String[]{e.id,sara,omar,lina},1));
      PeerEngine.Message one=text(e.id,sara,"> Sara: hi\nmy answer","","Queued"),shared=text(e.id,sara,"to the team",group,"Delivered"),old=text(e.id,gone,"long ago","","Queued"),done=text(e.id,sara,"done","","Delivered");shared.time=one.time+5;old.time=1700000000000L;
      e.messages.addAll(Arrays.asList(old,one,shared,to(shared,omar,"Queued"),to(shared,lina,"Queued"),to(shared,gone,"Queued"),text(sara,e.id,"incoming","","Received"),done));e.save();
      List<WaitingMessages.Item> list=WaitingMessages.list(e);check(list.size()==3&&list.get(0).message.id.equals(shared.id)&&list.get(1).message.id.equals(one.id)&&list.get(2).message.id.equals(old.id)&&WaitingMessages.count(e)==3&&e.pending()==5,"one entry per message, newest first");
      WaitingMessages.Item team=list.get(0);check(team.name.equals("Team")&&team.conversation.equals(group)&&team.reached==1&&team.waiting.size()==3&&team.waiting.get(0).reason==WaitingMessages.Reason.NOT_VERIFIED&&team.waiting.get(1).reason==WaitingMessages.Reason.KEY_CHANGED&&team.waiting.get(2).reason==WaitingMessages.Reason.NOT_A_CONTACT,"a group entry names who is still missing and why");
      check(team.detail().startsWith("1 of 4 have it. Waiting for Omar (not verified), Lina (")&&team.attention()&&team.consequence().contains("can still pass it on"),"a partly delivered group message says it cannot be recalled");
      check(list.get(1).detail().equals("Sara: this device is offline")&&!list.get(1).attention()&&list.get(1).consequence().equals("Sara has not received it and will not get it."),"a one-to-one entry says why it waits");
      contact(e,gone,"Sara","","");check(WaitingMessages.list(e).get(1).name.equals("Sara · "+sara.substring(0,8))&&WaitingMessages.list(e).get(2).name.equals("Sara · "+gone.substring(0,8)),"two contacts with one name can be told apart");
      check(WaitingMessages.distinctName(e,sara).equals("Sara · "+sara.substring(0,8))&&WaitingMessages.distinctName(e,omar).equals("Omar")&&WaitingMessages.distinctName(e,group).equals("Team"),"also where a recipient is chosen");e.peers.remove(gone);
      check(WaitingMessages.beginSend(e,one.id,sara,false)&&WaitingMessages.find(e,one.id).waiting.get(0).reason==WaitingMessages.Reason.SENDING,"a send in progress is shown");
      refused(()->{WaitingMessages.cancel(e,one.id);return null;},"being sent right now","a message on its way out is not taken back");check(WaitingMessages.count(e)==3,"and stays in the list");
      WaitingMessages.endSend(e,one.id,sara,false);check(WaitingMessages.find(e,one.id).unconfirmed&&WaitingMessages.find(e,one.id).consequence().contains("may already have it"),"a cut-off send is reported as uncertain");
      // While the removal is being written, a delivery thread must not claim the message.
      AtomicReference<Boolean> claimed=new AtomicReference<>();Thread[] racing={null};protector.during=()->{protector.during=null;racing[0]=new Thread(()->claimed.set(WaitingMessages.beginSend(e,one.id,sara,false)));racing[0].start();try{racing[0].join(300);}catch(InterruptedException ignored){}};
      WaitingMessages.cancel(e,one.id);racing[0].join(5000);check(Boolean.FALSE.equals(claimed.get())&&WaitingMessages.find(e,one.id)==null&&e.hidden.contains(e.id+"/"+one.id),"a delivery cannot start while a message is being taken back");
      refused(()->{WaitingMessages.cancel(e,one.id);return null;},"no longer waiting","taking back twice is refused");refused(()->{WaitingMessages.cancel(e,done.id);return null;},"no longer waiting","a delivered message cannot be taken back");
      protector.failAfter=0;try{refused(()->{WaitingMessages.cancel(e,old.id);return null;},"encrypt","a failed save is reported");}finally{protector.failAfter=-1;}
      check(WaitingMessages.find(e,old.id)!=null&&WaitingMessages.beginSend(e,old.id,gone,false),"and leaves the message waiting and sendable");WaitingMessages.endSend(e,old.id,gone,true);
      protector.failAfter=1;String warning;try{warning=WaitingMessages.cancel(e,shared.id);}finally{protector.failAfter=-1;}
      check(warning!=null&&warning.contains("backup copy")&&WaitingMessages.find(e,shared.id)==null,"a message that is gone is not reported as still waiting when only the backup failed");
      check(WaitingMessages.beginSend(e,old.id,gone,false),"a send starts");new Thread(()->{try{Thread.sleep(200);}catch(InterruptedException ignored){}WaitingMessages.endSend(e,old.id,gone,false);}).start();
      check(WaitingMessages.cancel(e,old.id)==null&&WaitingMessages.find(e,old.id)==null&&e.cancelling.isEmpty(),"taking back waits for a send that is about to end");check(WaitingMessages.list(e).isEmpty()&&e.pending()==0,"nothing is left waiting");
      later=text(e.id,sara,"before the restart","","Queued");team2=text(e.id,sara,"team before the restart",group,"Queued");e.messages.addAll(Arrays.asList(later,team2));e.save();
    }
    try(PeerEngine again=new PeerEngine(root,"x",protector)){check(WaitingMessages.find(again,later.id).consequence().startsWith("Sara has not confirmed receiving it, but it may already")&&WaitingMessages.find(again,team2.id).consequence().startsWith("Nobody in the group has confirmed"),"after a restart the app no longer claims to know that nothing arrived");}
  }
  // A member asking for what it is missing also counts as a send in progress, for a moment.
  static void takenBack(PeerEngine e,String id)throws Exception{for(int i=0;;i++)try{WaitingMessages.cancel(e,id);return;}catch(IOException busy){if(i==100||!busy.getMessage().contains("right now"))throw busy;Thread.sleep(100);}}
  static boolean waits(PeerEngine e,String text,String to,WaitingMessages.Reason reason){for(WaitingMessages.Item w:WaitingMessages.list(e))if(w.message.text.equals(text))for(WaitingMessages.Recipient r:w.waiting)if(r.id.equals(to)&&r.reason==reason)return true;return false;}
  // Real devices: what was taken back never arrives, and what one member already had still spreads.
  static void takeBack(File root)throws Exception {
    PeerEngine[] all=new PeerEngine[3];
    try{
      for(int i=0;i<3;i++){File dir=new File(root,"e"+i);all[i]=new PeerEngine(dir,"E"+i,new TestProtector(dir));all[i].start("127.0.0."+(43+i),47094,47093);}
      for(PeerEngine x:all)for(int i=0;i<3;i++)if(x!=all[i])x.addAddress("127.0.0."+(43+i)+":47094");
      for(PeerEngine x:all)for(PeerEngine y:all)if(x!=y)x.verify(y.id,x.pairingCode(y.id));
      PeerEngine a=all[0],b=all[1],c=all[2];String group=a.createGroup("Team",Arrays.asList(b.id,c.id));until(()->b.groups().size()==1&&c.groups().size()==1,"the group reaches everyone",30);
      c.goOffline();a.queueLocal(c.id,"taken back");a.queueLocal(c.id,"kept");a.queue(group,"half delivered");
      until(()->{for(WaitingMessages.Item w:WaitingMessages.list(a))if(w.group()&&w.reached==1)return b.messages(group).size()==1;return false;},"one member receives the group message",30);
      check(WaitingMessages.list(a).size()==3,"everything waits for the absent device");
      for(WaitingMessages.Item w:WaitingMessages.list(a))if(!w.message.text.equals("kept"))takenBack(a,w.message.id);
      c.start("127.0.0.45",47094,47093);until(()->find(c,a.id,m->m.text.equals("kept"))!=null,"the rest is still delivered",40);
      check(find(c,a.id,m->m.text.equals("taken back"))==null,"a message taken back never arrives");
      until(()->find(c,group,m->m.text.equals("half delivered"))!=null,"a member who had the group message passes it on, as the app warns",60);
      check(a.messages(group).isEmpty()&&WaitingMessages.list(a).isEmpty()&&find(c,a.id,m->m.text.equals("taken back"))==null,"and it does not come back to the sender");
      // C has left the group but the owner is away, so B still writes to it there and C refuses.
      a.goOffline();c.deleteConversation(group);b.queue(group,"refused by C");b.queue(c.id,"direct after a refused one");
      until(()->find(c,b.id,m->m.text.equals("direct after a refused one"))!=null,"a refused group message does not hold back direct ones",20);
      until(()->waits(b,"refused by C",c.id,WaitingMessages.Reason.REFUSED),"and the list says it was not accepted",20);
      for(int i=0;i<8;i++)b.queue(group,"refused too "+i);b.queue(c.id,"direct after many");
      until(()->find(c,b.id,m->m.text.equals("direct after many"))!=null,"direct messages pass a long refused queue",20);
      c.revoke(b.id);b.queue(c.id,"not verified back");until(()->waits(b,"not verified back",c.id,WaitingMessages.Reason.NOT_VERIFIED_BY_THEM),"a contact who has not verified this device is named as the cause",20);
    }finally{for(PeerEngine e:all)if(e!=null)e.close();}
  }

  // A view opened at an old result reads a slice, which must equal the same slice of the full list.
  static void windows(File root)throws Exception {
    String peer=UUID.randomUUID().toString();
    try(PeerEngine e=new PeerEngine(root,"Window",new TestProtector(root))){
      for(int i=0;i<1500;i++)e.messages.add(text(i%2==0?peer:e.id,i%2==0?e.id:peer,"Message "+i,"","Seen"));e.save();
      List<PeerEngine.Message> all=e.messages(peer);
      for(int[] window:new int[][]{{40,0},{40,20},{1400,1360},{1500,1490},{5000,1499},{30,30},{10,40},{1500,0}}){
        for(int repeat=0;repeat<2;repeat++){PeerEngine.MessagePage page=e.recentMessages(peer,window[0],window[1]);int from=Math.max(0,1500-window[0]),to=Math.max(from,1500-window[1]);
          boolean same=page.totalCount==1500&&page.items.size()==to-from;for(int i=from;same&&i<to;i++)same=page.items.get(i-from).id.equals(all.get(i).id);check(same,"window "+window[0]+"/"+window[1]);}
      }
    }
  }

  static byte[] bytes(int size,int seed){byte[] data=new byte[size];new Random(seed).nextBytes(data);return data;}
  static void network(File root)throws Exception {
    File rootA=new File(root,"a"),rootB=new File(root,"b");
    try(PeerEngine a=new PeerEngine(rootA,"A",new TestProtector(rootA));PeerEngine b=new PeerEngine(rootB,"B",new TestProtector(rootB))){
      a.start("127.0.0.41",47092,47091);b.start("127.0.0.42",47092,47091);
      a.addAddress("127.0.0.42:47092");b.addAddress("127.0.0.41:47092");
      b.queue(a.id,"first");a.verify(b.id,a.pairingCode(b.id));b.verify(a.id,b.pairingCode(a.id));
      until(()->a.messages(b.id).size()==1,"text arrives",20);
      // A retransmission of a deleted message must be acknowledged but never return.
      PeerEngine.Message first=a.messages(b.id).get(0);until(()->b.messages(a.id).get(0).status.equals("Delivered"),"delivered",20);
      a.deleteMessage(b.id,first.id);synchronized(b){b.messages.get(0).status="Queued";b.save();}b.queueEpoch.incrementAndGet();b.flush();
      until(()->b.messages(a.id).get(0).status.equals("Delivered"),"retransmission acknowledged",20);check(a.messages(b.id).isEmpty(),"deleted message stays deleted after retransmission");
      // Files: delete drops the private copy; forward creates an independent message.
      byte[] picture=bytes(70000,5);b.queueFile(a.id,"see this","photo.png",picture);
      until(()->find(a,b.id,m->m.fileName.equals("photo.png")&&a.hasAttachment(m))!=null,"image arrives",30);PeerEngine.Message image=find(a,b.id,m->m.fileName.equals("photo.png"));
      MessageForward.send(a,image,b.id);MessageForward.send(a,text(b.id,a.id,"> B: earlier\nforward body","","Seen"),b.id);a.flush();
      until(()->find(b,a.id,m->m.from.equals(a.id)&&m.fileName.equals("photo.png")&&b.hasAttachment(m))!=null,"forwarded file arrives",30);
      PeerEngine.Message forwarded=find(b,a.id,m->m.from.equals(a.id)&&m.fileName.equals("photo.png"));
      check(!forwarded.id.equals(image.id)&&forwarded.text.equals("see this")&&Arrays.equals(b.readAttachment(forwarded),picture),"forwarded file is an identical new message");
      until(()->find(b,a.id,m->m.text.equals("forward body"))!=null,"forwarding a reply sends only its own words",20);
      check(a.attachmentPath(image).exists(),"private copy exists before delete");a.deleteMessage(image.from,image.id);check(!a.attachmentPath(image).exists()&&!a.hasAttachment(image),"delete removes the private copy");
      check(has(b,a.id,image.id)&&b.hasAttachment(image),"the other device keeps its copy");
      PeerEngine.Message call=file(b.id,a.id,CallLogMarker.encode(true,true,5));int count=a.messages(b.id).size();
      for(PeerEngine.Message refused:new PeerEngine.Message[]{image,call})try{MessageForward.send(a,refused,b.id);throw new AssertionError("FAIL: forwarded "+refused.fileName);}catch(IOException expected){passed++;}
      PeerEngine.Message damaged=find(a,b.id,m->m.from.equals(a.id)&&m.fileName.equals("photo.png")).copy();damaged.fileHash=String.join("",Collections.nCopies(64,"0"));
      try{MessageForward.send(a,damaged,b.id);throw new AssertionError("FAIL: forwarded a damaged file");}catch(IOException expected){check(a.messages(b.id).size()==count,"a damaged file is refused");}
      // Voice: the marker carries the message id, so a forward needs its own.
      String voiceId=UUID.randomUUID().toString();a.queueContentStream(b.id,"",VoiceMarker.fileName(voiceId),new ByteArrayInputStream(picture),picture.length,null,false,voiceId);
      MessageForward.send(a,find(a,b.id,m->m.id.equals(voiceId)),b.id);List<PeerEngine.Message> sent=a.messages(b.id);PeerEngine.Message voice=sent.get(sent.size()-1);
      check(!voice.id.equals(voiceId)&&VoiceMarker.classify(voice.fileName,"Normal",voice.id).equals(VoiceMarker.CANDIDATE),"forwarded voice keeps a valid marker");
      // A file sent as the whole answer keeps its quote, which a forward leaves out.
      b.queueFile(a.id,"> A: which one?","answer.png",picture);until(()->find(a,b.id,m->m.fileName.equals("answer.png")&&a.hasAttachment(m))!=null,"a file answers a quote",30);
      MessageForward.send(a,find(a,b.id,m->m.fileName.equals("answer.png")),b.id);PeerEngine.Message passedOn=find(a,b.id,m->m.fileName.equals("answer.png"));check(passedOn.from.equals(a.id)&&passedOn.text.isEmpty(),"and is forwarded without it");
      deleteWhileDownloading(a,b,new File(root,"chosen.bin"));
    }
  }
  // Delete from inside the transfer, so the download thread is certainly in flight at that moment.
  static void deleteWhileDownloading(PeerEngine a,PeerEngine b,File chosen)throws Exception {
    AtomicReference<String> trap=new AtomicReference<>();AtomicReference<Throwable> failure=new AtomicReference<>();
    a.transferProgress=(id,done,total)->{if(done>0&&done<total&&id.equals(trap.get())){trap.set(null);Thread remove=new Thread(()->{try{a.deleteMessage(b.id,id);}catch(Throwable error){failure.set(error);}});remove.start();try{remove.join(10000);}catch(InterruptedException ignored){}}};
    AtomicReference<PeerEngine.Message> seen=new AtomicReference<>();a.received=m->{if(m.fileName.startsWith("large"))trap.set(m.id);seen.set(m.copy());};
    b.queueFile(a.id,"","large.jpg",bytes(6000000,9));
    until(()->seen.get()!=null&&seen.get().fileName.equals("large.jpg")&&!has(a,b.id,seen.get().id)&&!a.downloading(seen.get()),"an automatic download ends when its message is deleted",30);
    check(failure.get()==null,"delete during a download succeeds");noPrivateFiles(a,seen.get());
    b.queueFile(a.id,"","large.bin",bytes(6000000,10));
    until(()->seen.get().fileName.equals("large.bin")&&has(a,b.id,seen.get().id),"offer arrives",20);PeerEngine.Message offer=seen.get();
    try{a.downloadTo(offer,chosen.getAbsolutePath());throw new AssertionError("FAIL: a deleted message finished downloading");}catch(IOException expected){passed++;}
    check(failure.get()==null&&!has(a,b.id,offer.id),"delete during a chosen-folder download succeeds");noPrivateFiles(a,offer);
    check(chosen.exists(),"a file at a destination the user chose is left alone");
  }
  static void noPrivateFiles(PeerEngine e,PeerEngine.Message m)throws Exception {
    String prefix=e.attachmentPath(m).getName();File[] left=e.attachmentPath(m).getParentFile().listFiles((dir,name)->name.startsWith(prefix));
    check(left==null||left.length==0,"no private data is left behind: "+Arrays.toString(left));check(e.downloadNote(m).isEmpty()&&!e.destinations.containsKey(m.from+"/"+m.id),"no transfer record is left behind");
  }
}
