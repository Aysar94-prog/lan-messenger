package net.lanmsg.chat;

import java.io.File;
import java.util.*;
import java.util.concurrent.CountDownLatch;

/** JVM-only engine measurements. These are NOT Android UI/frame/battery measurements. */
public final class MeasureAndroid {
 interface Operation {void run() throws Exception;}
 static void measure(String label,Operation op,int repeats)throws Exception {
  op.run();double[] samples=new double[repeats];
  for(int i=0;i<repeats;i++){long start=System.nanoTime();op.run();samples[i]=(System.nanoTime()-start)/1e6;System.out.printf(Locale.ROOT,"SAMPLE|%s|%d|%.3f%n",label,i,samples[i]);}
  Arrays.sort(samples);System.out.printf(Locale.ROOT,"SUMMARY|%s|p50=%.3f|p95=%.3f|heapUsed=%d%n",label,samples[repeats/2],samples[(int)Math.ceil(repeats*.95)-1],Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());
 }
 public static void main(String[] args)throws Exception {
  for(int count:new int[]{10000,100000}) {
   File root=new File(args[0],"android-jvm-"+count+"-"+UUID.randomUUID());
   try(PeerEngine e=new PeerEngine(root,"Synthetic",new TestProtector(root))) {
    String[] ids=new String[100];for(int i=0;i<100;i++){ids[i]=UUID.randomUUID().toString();e.peers.put(ids[i],new PeerEngine.Peer(ids[i],"Contact "+i,"127.0.0.1",1));}
    for(int i=0;i<count;i++)e.messages.add(new PeerEngine.Message(UUID.randomUUID().toString(),ids[i%100],e.id,"Synthetic text "+i,System.currentTimeMillis()+i,"Received"));
    System.out.printf("FIXTURE|android-jvm|messages=%d|contacts=100|mix=text-only|network=offline|protector=test-AES-GCM|root=%s|java=%s%n",count,root,System.getProperty("java.version"));
    measure("legacy-list/"+count,()->{for(String id:ids){long last=0;for(PeerEngine.Message m:e.messages(id))last=Math.max(last,m.time);e.unread(id);}},15);
    measure("list/"+count,()->e.conversationSummaries(),15);
    measure("query/"+count,()->e.messages(ids[0]),15);
    measure("save/"+count,()->e.rename("Synthetic"),7);
    System.out.printf("BYTES|save/%d|%d%n",count,new File(root,"state.txt").length());
    for(int i=0;i<7;i++){
     CountDownLatch locked=new CountDownLatch(1); final Exception[] failure={null};
     Thread writer=new Thread(()->{synchronized(e){locked.countDown();try{e.rename("Synthetic");}catch(Exception ex){failure[0]=ex;}}});writer.start();locked.await();
     long start=System.nanoTime();synchronized(e){}long elapsed=System.nanoTime()-start;writer.join();if(failure[0]!=null)throw failure[0];
     System.out.printf(Locale.ROOT,"SAMPLE|monitor-wait/%d|%d|%.3f%n",count,i,elapsed/1e6);
    }
   }
  }
 }
}
