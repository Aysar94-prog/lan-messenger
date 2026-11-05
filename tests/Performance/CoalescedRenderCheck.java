package net.lanmsg.chat;
import java.util.*;
import java.util.concurrent.*;
import java.util.concurrent.atomic.*;
public final class CoalescedRenderCheck {
 public static void main(String[] args)throws Exception{
  Queue<Runnable> queue=new ConcurrentLinkedQueue<>();AtomicInteger renders=new AtomicInteger();AtomicBoolean current=new AtomicBoolean(true);CoalescedRender[] subscription={null};
  subscription[0]=new CoalescedRender(queue::add,queue::remove,current::get,()->{if(renders.incrementAndGet()==1)for(int i=0;i<10000;i++)subscription[0].request();});
  Thread[] workers=new Thread[8];for(int j=0;j<workers.length;j++){workers[j]=new Thread(()->{for(int i=0;i<10000;i++)subscription[0].request();});workers[j].start();}for(Thread t:workers)t.join();
  if(queue.size()!=1)throw new AssertionError("Burst queued "+queue.size());
  queue.remove().run();if(renders.get()!=1||queue.size()!=1)throw new AssertionError("No single follow-up");
  queue.remove().run();if(renders.get()!=2||!queue.isEmpty())throw new AssertionError("Recursive render loop");
  subscription[0].request();Runnable stale=queue.remove();subscription[0].stop();stale.run();subscription[0].request();
  if(renders.get()!=2||!queue.isEmpty())throw new AssertionError("Stopped subscription ran");
  CoalescedRender replaced=new CoalescedRender(queue::add,queue::remove,current::get,renders::incrementAndGet);replaced.request();current.set(false);queue.remove().run();replaced.request();
  if(renders.get()!=2||!queue.isEmpty())throw new AssertionError("Obsolete generation ran");
  // A notification from a thread holding an engine-like monitor cannot wait for
  // the UI: draining later may acquire that monitor without lock-order deadlock.
  Object engine=new Object();current.set(true);CoalescedRender locked=new CoalescedRender(queue::add,queue::remove,current::get,()->{synchronized(engine){renders.incrementAndGet();}});
  Thread notifier=new Thread(()->{synchronized(engine){locked.request();}});notifier.start();notifier.join(2000);if(notifier.isAlive())throw new AssertionError("Blocking callback");queue.remove().run();
  if(renders.get()!=3)throw new AssertionError("Lost notification");
  System.out.println("PASS|coalesced-render|80000 concurrent notifications, one follow-up, stop/generation and lock ordering");
 }
}
