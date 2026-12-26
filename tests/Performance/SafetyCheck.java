package net.lanmsg.chat;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.*;
import java.util.concurrent.atomic.AtomicReference;
import java.util.function.BooleanSupplier;

/** Android engine: nothing is sent after its chat was cleared, nothing is lost in a group without other members,
 *  and a paused download never writes over a file the user put in its place. Counterpart of
 *  tests/MeasureWindows/SafetyCheck.cs. Every part runs even when another fails. */
public final class SafetyCheck {
  interface Action {void run()throws Exception;}
  interface Clear {void run(String conversation)throws IOException;}
  static int passed,failed;
  static synchronized void check(boolean ok,String label){if(ok)passed++;else{failed++;System.out.println("FAIL: "+label);}}
  static String error(Action action)throws Exception{try{action.run();return "";}catch(IOException e){return String.valueOf(e.getMessage());}}
  static boolean soon(BooleanSupplier test)throws Exception{for(int i=0;i<400&&!test.getAsBoolean();i++)Thread.sleep(50);return test.getAsBoolean();}
  static final class HookProtector implements SecureIdentity.Protector {
    final TestProtector inner;final AtomicReference<Runnable> once=new AtomicReference<>();
    HookProtector(File root)throws Exception{inner=new TestProtector(root);}
    public byte[] protect(byte[] data)throws Exception{Runnable now=once.getAndSet(null);if(now!=null)now.run();return inner.protect(data);}
    public byte[] unprotect(byte[] data)throws Exception{return inner.unprotect(data);}
  }
  static String contact(PeerEngine e,String name){PeerEngine.Peer p=new PeerEngine.Peer(UUID.randomUUID().toString(),name,"127.0.0.9",9);p.fingerprint=p.verified="f";synchronized(e){e.peers.put(p.id,p);}return p.id;}
  static int stored(File root){String[] files=new File(root,"attachments").list();return files==null?0:files.length;}
  static File write(File file,byte[] data)throws IOException{file.getParentFile().mkdirs();Files.write(file.toPath(),data);return file;}
  static PeerEngine.Message offer(PeerEngine e,String from,String text){for(PeerEngine.Message m:e.messages(from))if(m.text.equals(text))return m;return null;}

  public static void main(String[] args)throws Exception {
    File root=new File(args[0],"android-safety-"+UUID.randomUUID());
    Map<String,Action> parts=new LinkedHashMap<>();
    parts.put("cleared",()->cleared(new File(root,"cleared")));parts.put("alone",()->alone(new File(root,"alone")));parts.put("replaced",()->replaced(new File(root,"replaced")));
    List<Thread> running=new ArrayList<>();
    for(Map.Entry<String,Action> part:parts.entrySet()){Thread t=new Thread(()->{try{part.getValue().run();}catch(Throwable e){StringWriter text=new StringWriter();e.printStackTrace(new PrintWriter(text));check(false,part.getKey()+" stopped: "+text);}});t.start();running.add(t);}
    for(Thread t:running)t.join();
    System.out.println((failed==0?"PASS":"FAIL")+"|safety|"+passed+" checks, "+failed+" failed");System.exit(failed==0?0:1);
  }

  static void cleared(File root)throws Exception {
    HookProtector protector=new HookProtector(root);PeerEngine e=new PeerEngine(root,"Cleared",protector);
    e.sourceOpener=reference->new FileInputStream(reference);
    File source=write(new File(root,"source.bin"),new byte[5_000_000]);
    Map<String,Clear> ways=new LinkedHashMap<>();ways.put("Clear chat",e::clearConversation);ways.put("Delete contact",e::deleteConversation);ways.put("Delete all data",c->e.deleteAllData());
    for(Map.Entry<String,Clear> way:ways.entrySet()){
      String name=way.getKey(),ordinary=contact(e,"Ordinary "+name);boolean[] done={false};
      String said=error(()->{try(InputStream in=new FileInputStream(source)){e.queueFileStream(ordinary,"ordinary",in,source.length(),"source.bin",(at,all)->{if(!done[0]){done[0]=true;try{way.getValue().run(ordinary);}catch(IOException x){throw new UncheckedIOException(x);}}});}});
      check(done[0]&&said.contains("cleared"),"a file being prepared during "+name+" is not sent, said: "+said);
      check(e.messages(ordinary).isEmpty()&&e.pending()==0&&stored(root)==0,"and nothing of it stays after "+name);
      // The place of a Fast file is protected just before the message is stored.
      String fast=contact(e,"Fast "+name);protector.once.set(()->{try{way.getValue().run(fast);}catch(IOException x){throw new UncheckedIOException(x);}});
      said=error(()->e.queueFastFile(fast,"fast",source.getPath(),source.length(),"source.bin"));
      check(protector.once.get()==null&&said.contains("cleared"),"nor a Fast file during "+name+", said: "+said);
      check(e.messages(fast).isEmpty()&&e.pending()==0&&stored(root)==0,"and nothing of that stays after "+name);
    }
    String other=contact(e,"Other"),kept=contact(e,"Kept");boolean[] once={false};
    try(InputStream in=new FileInputStream(source)){e.queueFileStream(kept,"kept",in,source.length(),"source.bin",(at,all)->{if(!once[0]){once[0]=true;try{e.clearConversation(other);}catch(IOException x){throw new UncheckedIOException(x);}}});}
    check(e.messages(kept).size()==1,"clearing another chat does not stop a file");
    e.clearConversation(kept);try(InputStream in=new FileInputStream(source)){e.queueFileStream(kept,"later",in,source.length(),"source.bin",null);}
    check(e.messages(kept).size()==1&&e.messages(kept).get(0).text.equals("later"),"a file chosen after clearing is sent");
    e.close();
  }

  static void alone(File root)throws Exception {
    PeerEngine e=new PeerEngine(root,"Alone",new TestProtector(root));e.sourceOpener=reference->new FileInputStream(reference);
    String group=UUID.randomUUID().toString();File source=write(new File(root,"source.bin"),new byte[100]);
    synchronized(e){e.groups.put(group,new PeerEngine.Group(group,e.id,"Everybody left",new String[]{e.id},3));}
    Map<String,Action> ways=new LinkedHashMap<>();ways.put("text",()->e.queue(group,"to nobody"));
    ways.put("a file",()->e.queueFile(group,"source.bin",new byte[100]));ways.put("a Fast file",()->e.queueFastFile(group,"",source.getPath(),100,"source.bin"));
    for(Map.Entry<String,Action> way:ways.entrySet()){String said;try{said=error(way.getValue());}catch(RuntimeException wrong){said=wrong.getClass().getSimpleName();}check(said.contains("Nobody else is in this group"),way.getKey()+" to a group without other members is refused, said: "+said);}
    check(e.messages(group).isEmpty()&&stored(root)==0,"and nothing is stored for it");
    e.close();
  }

  static void replaced(File root)throws Exception {
    File sent=new File(root,"sent"),got=new File(root,"got");
    PeerEngine a=new PeerEngine(sent,"A",new TestProtector(sent)),b=new PeerEngine(got,"B",new TestProtector(got));
    a.sourceOpener=b.sourceOpener=reference->new FileInputStream(reference);b.destinationOpener=DownloadDestination::local;
    a.start("127.0.0.48",47098,47097);b.start("127.0.0.49",47098,47097);a.addAddress("127.0.0.49:47098");b.addAddress("127.0.0.48:47098");a.verify(b.id,a.pairingCode(b.id));b.verify(a.id,b.pairingCode(a.id));
    byte[] bytes=new byte[24_000_000];new Random(7).nextBytes(bytes);File source=write(new File(root,"source.bin"),bytes);
    AtomicReference<PeerEngine.Message> pause=new AtomicReference<>();
    b.transferProgress=(id,done,total)->{PeerEngine.Message m=pause.get();if(m!=null&&m.id.equals(id)&&done>=2_000_000&&pause.compareAndSet(m,null))b.cancelDownload(m);};
    class Paused {
      final PeerEngine.Message message;final File place;
      Paused(String name)throws Exception {
        a.queueFastFile(b.id,name,source.getPath(),source.length(),"source.bin");if(!soon(()->offer(b,a.id,name)!=null))throw new Exception(name+" was not offered");
        message=offer(b,a.id,name);place=new File(root,name+".bin");pause.set(message);
        try{b.downloadTo(message,place.getPath());}catch(IOException expected){}
        if(!b.pendingDestination(message).equals(place.getPath())||place.length()==0||place.length()>=bytes.length)throw new Exception(name+" was not paused, "+place.length());
      }
      void resume()throws IOException{b.downloadTo(message,place.getPath());}
    }
    Paused whole=new Paused("resumed");whole.resume();
    check(Arrays.equals(Files.readAllBytes(whole.place.toPath()),bytes)&&b.savedDestination(whole.message).equals(whole.place.getPath()),"a paused download still resumes");
    // The app or the phone stopped in the middle of a write.
    Paused torn=new Paused("torn");try(FileOutputStream end=new FileOutputStream(torn.place,true)){end.write(new byte[1000]);}
    torn.resume();check(Arrays.equals(Files.readAllBytes(torn.place.toPath()),bytes),"one that stopped in the middle of a block resumes too");
    // A record as 3.3.2 wrote it.
    Paused older=new Paused("older");
    Files.write(DownloadDestination.path(b,older.message).toPath(),b.protector.protect(("LMDST1\t"+PeerEngine.enc(older.place.getPath())+"\t0\t1").getBytes(StandardCharsets.UTF_8)));b.destinations.clear();
    older.resume();check(Arrays.equals(Files.readAllBytes(older.place.toPath()),bytes),"one paused by the previous version resumes too");
    byte[] random=new byte[2*262144];new Random(8).nextBytes(random);
    Map<String,byte[]> own=new LinkedHashMap<>();own.put("short","my own notes".getBytes(StandardCharsets.UTF_8));own.put("blocks",random);own.put("long",new byte[bytes.length+5]);
    for(Map.Entry<String,byte[]> entry:own.entrySet()){
      String name=entry.getKey();Paused p=new Paused(name);Files.delete(p.place.toPath());write(p.place,entry.getValue());String said=error(p::resume);
      check(Arrays.equals(Files.readAllBytes(p.place.toPath()),entry.getValue()),"the user's own file ("+name+") is left as it is");
      check(said.contains("left as it is")&&b.pendingDestination(p.message).isEmpty(),"and the next download asks for a place ("+name+"), said: "+said);
      File again=new File(root,name+"-again.bin");b.downloadTo(p.message,again.getPath());check(Arrays.equals(Files.readAllBytes(again.toPath()),bytes),"which then works ("+name+")");
    }
    a.close();b.close();
  }
}
