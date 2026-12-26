package net.lanmsg.chat;

import java.io.*;
import java.nio.file.Files;
import java.text.SimpleDateFormat;
import java.util.*;
import java.util.concurrent.atomic.AtomicReference;
import java.util.function.BooleanSupplier;

/** Android engine: reply/search text rules, cached summaries, search, delete-for-me and forwarding,
 *  against real engines on loopback with portable test protection. Counterpart of
 *  tests/MeasureWindows/MessageToolsCheck.cs. */
public final class MessageToolsCheck {
  static int passed;
  static void check(boolean value,String label){if(!value)throw new AssertionError("FAIL: "+label);passed++;}
  static void until(BooleanSupplier condition,String label,int seconds)throws Exception {long end=System.nanoTime()+seconds*1_000_000_000L;while(!condition.getAsBoolean()){if(System.nanoTime()>end)throw new AssertionError("TIMEOUT: "+label);Thread.sleep(40);}passed++;}
  static PeerEngine.Message text(String from,String to,String text,String group,String status){return new PeerEngine.Message(UUID.randomUUID().toString(),from,to,text,System.currentTimeMillis(),status,group,"",0,"");}
  static PeerEngine.Message file(String from,String to,String name){return new PeerEngine.Message(UUID.randomUUID().toString(),from,to,"",System.currentTimeMillis(),"Seen","",name,3,String.join("",Collections.nCopies(64,"a")));}
  static boolean has(PeerEngine e,String conversation,String id){for(PeerEngine.Message m:e.messages(conversation))if(m.id.equals(id))return true;return false;}
  static PeerEngine.Message find(PeerEngine e,String conversation,java.util.function.Predicate<PeerEngine.Message> wanted){PeerEngine.Message found=null;for(PeerEngine.Message m:e.messages(conversation))if(wanted.test(m))found=m;return found;}
  static byte[] state(File root,String name)throws Exception{return Files.readAllBytes(new File(root,name).toPath());}

  public static void main(String[] args)throws Exception {
    File root=new File(args[0],"android-message-tools-"+UUID.randomUUID());
    rules();localState(new File(root,"local"));windows(new File(root,"window"));network(new File(root,"net"));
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
    check(MessageText.reply("> Sam: hi"," yes ").equals("> Sam: hi\nyes")&&MessageText.reply(null,"a").equals("a")&&MessageText.reply("> Sam: hi"," ").isEmpty(),"reply text");
    check(PeerEngine.foldSearch("أَهْلاً إلى المدرسةِ").equals(PeerEngine.foldSearch("اهلا الي المدرسه")),"Arabic variants and vowel marks fold together");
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
    final TestProtector inner;volatile int failAfter=-1;
    FailingProtector(File root)throws Exception{inner=new TestProtector(root);}
    public byte[] protect(byte[] data)throws Exception{if(failAfter==0)throw new IOException("Injected save failure");if(failAfter>0)failAfter--;return inner.protect(data);}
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
