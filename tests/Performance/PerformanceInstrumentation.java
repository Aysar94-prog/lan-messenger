package net.lanmsg.performance;

import android.app.*;
import android.content.*;
import android.os.*;
import android.graphics.*;
import java.io.*;
import java.lang.reflect.*;
import java.util.*;

/** Isolated emulator benchmark. Reflection leaves the production APK uninstrumented. */
public class PerformanceInstrumentation extends Instrumentation {
 PrintWriter log; Activity activity; Method render; Object engine;boolean singleChatOnly,imagesOnly,lifecycleOnly,mediaOnly,powerOnly;
 static Object field(Object obj,String name)throws Exception{Field f=obj.getClass().getDeclaredField(name);f.setAccessible(true);return f.get(obj);}
 static void set(Object obj,String name,Object value)throws Exception{Field f=obj.getClass().getDeclaredField(name);f.setAccessible(true);f.set(obj,value);}
 static Object call(Object obj,String name)throws Exception{Method m=obj.getClass().getDeclaredMethod(name);m.setAccessible(true);return m.invoke(obj);}
 void ui(Throwing action){final Throwable[] error={null};runOnMainSync(()->{try{action.run();}catch(Throwable e){error[0]=e;}});if(error[0]!=null)throw new RuntimeException(error[0]);}
 interface Throwing{void run()throws Exception;}
 @Override public void onCreate(Bundle args){super.onCreate(args);singleChatOnly=args!=null&&"true".equals(args.getString("singleChatOnly"));imagesOnly=args!=null&&"true".equals(args.getString("imagesOnly"));lifecycleOnly=args!=null&&"true".equals(args.getString("lifecycleOnly"));mediaOnly=args!=null&&"true".equals(args.getString("mediaOnly"));powerOnly=args!=null&&"true".equals(args.getString("powerOnly"));start();}
 @Override public void onStart(){
  Bundle result=new Bundle();
  try{
   File output=getTargetContext().getExternalFilesDir(null);log=new PrintWriter(new File(output,"performance.txt"));
   getTargetContext().getSharedPreferences("lan_messenger_connection",0).edit().putBoolean("default_online",false).commit();
   log.println("DEVICE|"+Build.MODEL+"|API="+Build.VERSION.SDK_INT+"|ABI="+Build.SUPPORTED_ABIS[0]+"|profile=isolated|fixtures=offline|thermal=see-dumpsys");log.flush();
   Intent launch=getTargetContext().getPackageManager().getLaunchIntentForPackage(getTargetContext().getPackageName());launch.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
   activity=startActivitySync(launch);waitForIdleSync();
   ui(()->activity.getWindow().addFlags(android.view.WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON));
   ui(()->{if(!(Boolean)field(activity,"active"))throw new IllegalStateException("Activity is paused: unlock the device or use an unlocked emulator for foreground measurements");});
   for(int i=0;i<60;i++){ui(()->engine=call(activity,"engine"));if(engine!=null)break;Thread.sleep(500);}
   if(engine==null)throw new IllegalStateException("No service engine after 30 seconds");
   render=activity.getClass().getDeclaredMethod("render");render.setAccessible(true);
   ui(()->{call(engine,"goOffline");set(activity,"showOffline",true);});
   if(mediaOnly)mediaChecks();else if(powerOnly)powerMeasurements();else if(lifecycleOnly){ui(()->seed(40));Object first=((List<?>)field(engine,"messages")).get(0);Method showChat=activity.getClass().getDeclaredMethod("showChat",String.class);showChat.setAccessible(true);ui(()->showChat.invoke(activity,(String)field(first,"from")));lifecycleChecks();}else if(singleChatOnly)singleChatMeasurements();else if(imagesOnly){imageMeasurements(output);lifecycleChecks();}else{
   // Trace actual idle tick/render calls; full method tracing changes timings, so the
   // separate render samples below run only after tracing is stopped.
   String trace=new File(output,"idle.trace").getAbsolutePath();
   Debug.startMethodTracing(trace,32*1024*1024);Thread.sleep(12000);Debug.stopMethodTracing();
   log.println("TRACE|idle|12000ms|"+trace);log.flush();
   for(int count:new int[]{10000,100000}){
    ui(()->seed(count));
    List<Double> samples=new ArrayList<>();
    for(int i=0;i<16;i++){
     final double[] elapsed={0};final long[] bytes={0};
     ui(()->{long before=Debug.getThreadAllocCount(),start=System.nanoTime();render.invoke(activity);elapsed[0]=(System.nanoTime()-start)/1e6;bytes[0]=Debug.getThreadAllocCount()-before;});
     if(i>0){samples.add(elapsed[0]);log.printf(Locale.ROOT,"SAMPLE|render/%d|%d|%.3f|allocCount=%d%n",count,i,elapsed[0],bytes[0]);}
    }
    Collections.sort(samples);log.printf(Locale.ROOT,"SUMMARY|render/%d|p50=%.3f|p95=%.3f|heapUsed=%d%n",count,samples.get(7),samples.get(14),Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());log.flush();
   }
   imageMeasurements(output);
   lifecycleChecks();
   }
   try(android.os.ParcelFileDescriptor descriptor=getUiAutomation().executeShellCommand("dumpsys gfxinfo "+getTargetContext().getPackageName());InputStream input=new android.os.ParcelFileDescriptor.AutoCloseInputStream(descriptor);OutputStream target=new FileOutputStream(new File(output,"live-gfx.txt"))){byte[] buffer=new byte[8192];for(int n;(n=input.read(buffer))>0;)target.write(buffer,0,n);}
   result.putString("stream","PASS: Android performance instrumentation; see performance.txt and requested traces\n");
   if(lifecycleOnly)destroyChecks();
   log.close();ui(()->{if(!activity.isDestroyed())activity.finish();});finish(Activity.RESULT_OK,result);
  }catch(Throwable failure){if(log!=null){failure.printStackTrace(log);log.close();}result.putString("stream","FAIL: "+failure+"\n");finish(Activity.RESULT_CANCELED,result);}
 }
 @SuppressWarnings("unchecked") void singleChatMeasurements()throws Exception{
  Method showChat=activity.getClass().getDeclaredMethod("showChat",String.class);showChat.setAccessible(true);
  Method query=engine.getClass().getMethod("messages",String.class);
  Method candidate;try{candidate=engine.getClass().getMethod("recentMessages",String.class,int.class);}catch(NoSuchMethodException baseline){candidate=null;}final Method recent=candidate;
  for(int count:new int[]{10000,100000}){
   final String[] id={null};
   ui(()->{call(activity,"showPeople");seed(count);id[0]=((Map<String,Object>)field(engine,"peers")).keySet().iterator().next();for(Object m:(List<Object>)field(engine,"messages")){set(m,"from",id[0]);set(m,"status","Seen");}try{call(engine,"invalidateMessagePages");}catch(NoSuchMethodException baseline){}});
   log.println("FIXTURE|single-chat|messages="+count+"|contacts=100|mix=text-only|status=Seen|network=offline");
   for(String stage:new String[]{"single-query","single-page","single-cold-open","single-render"}){
    if(stage.equals("single-render")){final double[] cold={0};ui(()->{try{call(engine,"invalidateMessagePages");}catch(NoSuchMethodException baseline){}long start=System.nanoTime();showChat.invoke(activity,id[0]);cold[0]=(System.nanoTime()-start)/1e6;});log.printf(Locale.ROOT,"COLD|single-open/%d|%.3f%n",count,cold[0]);}
    List<Double> samples=new ArrayList<>();for(int i=0;i<16;i++){final double[] elapsed={0};ui(()->{if(stage.equals("single-cold-open")){call(activity,"showPeople");try{call(engine,"invalidateMessagePages");}catch(NoSuchMethodException baseline){}}long start=System.nanoTime();if(stage.equals("single-query")||stage.equals("single-page")&&recent==null)query.invoke(engine,id[0]);else if(stage.equals("single-page"))recent.invoke(engine,id[0],10);else if(stage.equals("single-cold-open"))showChat.invoke(activity,id[0]);else render.invoke(activity);elapsed[0]=(System.nanoTime()-start)/1e6;});if(i>0){samples.add(elapsed[0]);log.printf(Locale.ROOT,"SAMPLE|%s/%d|%d|%.3f%n",stage,count,i,elapsed[0]);}}
    Collections.sort(samples);log.printf(Locale.ROOT,"SUMMARY|%s/%d|p50=%.3f|p95=%.3f|heapUsed=%d%n",stage,count,samples.get(7),samples.get(14),Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());log.flush();
   }
  }
 }
 @SuppressWarnings("unchecked") void imageMeasurements(File output)throws Exception{
  ui(()->seed(0));String peer=((Map<String,Object>)field(engine,"peers")).keySet().iterator().next();String own=(String)field(engine,"id");
  Class<?> message=activity.getClassLoader().loadClass("net.lanmsg.chat.PeerEngine$Message");Constructor<?> mc=message.getDeclaredConstructor(String.class,String.class,String.class,String.class,long.class,String.class);mc.setAccessible(true);
  Class<?> store=activity.getClassLoader().loadClass("net.lanmsg.chat.AttachmentStore");Method save=store.getDeclaredMethod("storeAttachment",engine.getClass(),message,byte[].class);save.setAccessible(true);
  List<Object> images=new ArrayList<>();
  for(int i=0;i<50;i++){
   int width=new int[]{320,1920,4000}[i%3],height=new int[]{240,1080,3000}[i%3];Bitmap bitmap=Bitmap.createBitmap(width,height,Bitmap.Config.ARGB_8888);bitmap.eraseColor(Color.rgb(i*5,70,120));ByteArrayOutputStream stream=new ByteArrayOutputStream();bitmap.compress(i%2==0?Bitmap.CompressFormat.PNG:Bitmap.CompressFormat.JPEG,90,stream);bitmap.recycle();byte[] bytes=i==49?new byte[]{1,2,3}:stream.toByteArray();
   Object m=mc.newInstance(UUID.randomUUID().toString(),peer,own,"",System.currentTimeMillis()+i,"Seen");set(m,"fileName","image-"+i+(i%2==0?".png":".jpg"));set(m,"fileSize",(long)bytes.length);
   java.security.MessageDigest digest=java.security.MessageDigest.getInstance("SHA-256");StringBuilder hash=new StringBuilder();for(byte b:digest.digest(bytes))hash.append(String.format(Locale.ROOT,"%02x",b&255));set(m,"fileHash",hash.toString());save.invoke(null,engine,m,bytes);images.add(m);
  }
  synchronized(engine){((List<Object>)field(engine,"messages")).addAll(images);}
  Method inline=activity.getClass().getDeclaredMethod("inlineBitmap",engine.getClass(),message);inline.setAccessible(true);
  List<Double> timings=new ArrayList<>();for(int i=0;i<images.size();i++){Object m=images.get(i);final double[] elapsed={0};ui(()->{long start=System.nanoTime();inline.invoke(activity,engine,m);elapsed[0]=(System.nanoTime()-start)/1e6;});timings.add(elapsed[0]);log.printf(Locale.ROOT,"SAMPLE|inline-image|%d|%.3f%n",i,elapsed[0]);}
  ui(()->{((android.util.LruCache<?,?>)field(activity,"thumbnailCache")).evictAll();try{call(activity,"invalidateThumbnailWork");}catch(NoSuchMethodException baseline){}});
  // This short trace isolates worker placement. Pause automatic full repaints so
  // framework inflation of the 100-contact people screen cannot overflow it.
  // The complete 50-image UI and lifecycle checks below run with rendering restored.
  ui(()->{try{Object requests=field(activity,"renderRequests");if(requests!=null)call(requests,"stop");}catch(NoSuchFieldException baseline){}});
  Debug.startMethodTracing(new File(output,"images.trace").getAbsolutePath(),64*1024*1024);
  for(int i=0;i<3;i++){Object m=images.get(i);ui(()->inline.invoke(activity,engine,m));}
  try{field(activity,"pendingThumbnails");for(int i=0;i<200;i++){final boolean[] done={false};ui(()->done[0]=((Map<?,?>)field(activity,"pendingThumbnails")).isEmpty());if(done[0])break;Thread.sleep(50);}}catch(NoSuchFieldException baseline){}
  Debug.stopMethodTracing();
  try(android.os.ParcelFileDescriptor descriptor=getUiAutomation().executeShellCommand("dumpsys gfxinfo "+getTargetContext().getPackageName()+" reset");InputStream input=new android.os.ParcelFileDescriptor.AutoCloseInputStream(descriptor)){while(input.read()!=-1){}}
  try(MemoryWindow memory=new MemoryWindow()){
  ui(()->{try{call(activity,"detachEngineRendering");call(activity,"watchEngineRendering");}catch(NoSuchMethodException baseline){}});
  try{
   field(activity,"liveThumbnails");
   Method showChat=activity.getClass().getDeclaredMethod("showChat",String.class);showChat.setAccessible(true);
   ui(()->{((Map<String,Integer>)field(activity,"visibleMessageCounts")).put(peer,50);showChat.invoke(activity,peer);call(activity,"showPeople");});
   ui(()->{if(!((Map<?,?>)field(activity,"pendingThumbnails")).isEmpty()||!((Map<?,?>)field(activity,"liveThumbnails")).isEmpty())throw new AssertionError("Old chat retained thumbnail work");showChat.invoke(activity,peer);});
   final int[] loaded={0},pending={0},queued={0};
   for(int attempt=0;attempt<360;attempt++){
    ui(()->{loaded[0]=((Map<?,?>)field(activity,"liveThumbnails")).size();pending[0]=((Map<?,?>)field(activity,"pendingThumbnails")).size();queued[0]=((java.util.concurrent.ThreadPoolExecutor)field(activity,"thumbnailWorker")).getQueue().size();});
    if(queued[0]>16)throw new AssertionError("Unbounded thumbnail queue");if(loaded[0]==49&&pending[0]==0)break;Thread.sleep(500);
   }
   if(loaded[0]!=49||pending[0]!=0)throw new AssertionError("Expected 49 valid images, got "+loaded[0]+" pending="+pending[0]);
   ui(()->activity.onTrimMemory(android.content.ComponentCallbacks2.TRIM_MEMORY_RUNNING_LOW));
   log.println("PASS|images|49 valid previews, corrupt input, rapid chat switch, bounded queue, memory-pressure callback");
  }catch(NoSuchFieldException baseline){
   Method showChat=activity.getClass().getDeclaredMethod("showChat",String.class);showChat.setAccessible(true);
   ui(()->{((Map<String,Integer>)field(activity,"visibleMessageCounts")).put(peer,50);showChat.invoke(activity,peer);call(activity,"showPeople");showChat.invoke(activity,peer);});waitForIdleSync();
   final int[] loaded={0};ui(()->loaded[0]=countBitmaps((android.view.View)field(activity,"feed")));
   if(loaded[0]!=49)throw new AssertionError("Baseline expected49 rendered previews, got "+loaded[0]);
   ui(()->activity.onTrimMemory(android.content.ComponentCallbacks2.TRIM_MEMORY_RUNNING_LOW));
   log.println("PASS|images-baseline|49 rendered previews/corrupt input/switch/memory-pressure callback");
  }
  }
  waitForIdleSync();
  try(android.os.ParcelFileDescriptor descriptor=getUiAutomation().executeShellCommand("dumpsys gfxinfo "+getTargetContext().getPackageName());InputStream input=new android.os.ParcelFileDescriptor.AutoCloseInputStream(descriptor);OutputStream target=new FileOutputStream(new File(output,"image-gfx.txt"))){byte[] b=new byte[8192];for(int n;(n=input.read(b))>0;)target.write(b,0,n);}
  Collections.sort(timings);log.printf(Locale.ROOT,"SUMMARY|inline-image-untraced|p50=%.3f|p95=%.3f|heapUsed=%d%n",timings.get(25),timings.get(47),Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());log.flush();
 }
 int countBitmaps(android.view.View view){int count=view instanceof android.widget.ImageView&&((android.widget.ImageView)view).getDrawable() instanceof android.graphics.drawable.BitmapDrawable?1:0;if(view instanceof android.view.ViewGroup){android.view.ViewGroup group=(android.view.ViewGroup)view;for(int i=0;i<group.getChildCount();i++)count+=countBitmaps(group.getChildAt(i));}return count;}
 final class MemoryWindow implements AutoCloseable{
  volatile boolean running=true;long heap,nativeHeap,pss;final long allocated=Long.parseLong(Debug.getRuntimeStat("art.gc.bytes-allocated"));
  final Thread sampler=new Thread(()->{while(running){Debug.MemoryInfo info=new Debug.MemoryInfo();Debug.getMemoryInfo(info);heap=Math.max(heap,Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());nativeHeap=Math.max(nativeHeap,Debug.getNativeHeapAllocatedSize());pss=Math.max(pss,info.getTotalPss()*1024L);try{Thread.sleep(100);}catch(InterruptedException end){break;}}},"test-memory-sampler");
  MemoryWindow(){sampler.setDaemon(true);sampler.start();}
  public void close()throws Exception{running=false;sampler.interrupt();sampler.join(2000);log.println("IMAGE_MEMORY|allocatedBytes="+(Long.parseLong(Debug.getRuntimeStat("art.gc.bytes-allocated"))-allocated)+"|sampledPeakHeap="+heap+"|sampledPeakNative="+nativeHeap+"|sampledPeakPss="+pss+"|window=50-preview-ui-and-switch-after-tracing|intervalMs=100");log.flush();}
 }
 void lifecycleChecks()throws Exception{
  try{field(activity,"renderRequests");}catch(NoSuchFieldException baseline){log.println("LIFECYCLE|baseline|coalesced scheduler absent");log.flush();return;}
  Object first=((List<?>)field(engine,"messages")).get(0);
  ui(()->{set(first,"status","Received");call(engine,"save");render.invoke(activity);});Object callback=field(engine,"changed");
  Method notify=engine.getClass().getDeclaredMethod("notifyChanged");notify.setAccessible(true);
  Thread burst=new Thread(()->{try{synchronized(engine){for(int i=0;i<10000;i++)notify.invoke(engine);}}catch(Exception ex){throw new RuntimeException(ex);}});burst.start();burst.join(10000);if(burst.isAlive())throw new AssertionError("Notification deadlock");waitForIdleSync();
  if(!field(first,"status").equals("Read"))throw new AssertionError("markRead inside render did not settle");
  Object requests=field(activity,"renderRequests");if((Boolean)field(requests,"queued")||(Boolean)field(requests,"running")||(Boolean)field(requests,"dirty"))throw new AssertionError("markRead caused a render loop");
  ui(()->callActivityOnPause(activity));if(field(engine,"changed")==callback)throw new AssertionError("Pause leaked callback");ui(()->callActivityOnResume(activity));
  Object resumed=field(engine,"changed");if(resumed==callback)throw new AssertionError("Resume reused stale generation");
  Runnable other=()->{};set(engine,"changed",other);ui(()->callActivityOnPause(activity));if(field(engine,"changed")!=other)throw new AssertionError("Pause overwrote another owner");ui(()->callActivityOnResume(activity));
  freshnessChecks(first,notify);
  log.println("PASS|lifecycle|10000 engine-monitor notifications, pause/resume, stale generation, ownership preservation");log.flush();
 }
 void destroyChecks()throws Exception{
  Object callback=field(activity,"renderCallback"),requests=field(activity,"renderRequests"),callUi=field(activity,"callUi"),observer=field(activity,"callObserver");
  ui(()->activity.finish());for(int i=0;i<100&&!activity.isDestroyed();i++)Thread.sleep(100);
  if(!activity.isDestroyed()||(Boolean)field(activity,"active")||field(engine,"changed")==callback)throw new AssertionError("Destroy retained render ownership");
  if(!((java.util.concurrent.ThreadPoolExecutor)field(activity,"thumbnailWorker")).isShutdown()||field(activity,"callUi")!=null)throw new AssertionError("Destroy retained worker/call observer");
  if(callUi!=null&&((List<?>)field(callUi,"observers")).contains(observer))throw new AssertionError("Destroyed Activity still observes calls");
  ((Runnable)callback).run();if(requests!=null&&(!(Boolean)field(requests,"stopped")||(Boolean)field(requests,"queued")))throw new AssertionError("Late callback queued a destroyed Activity");
  log.println("PASS|destroy|real Activity finish restores callback ownership, removes call observer, shuts worker, rejects late render");log.flush();
 }
 boolean containsText(android.view.View view,String text){if(view instanceof android.widget.TextView&&((android.widget.TextView)view).getText().toString().contains(text))return true;if(view instanceof android.view.ViewGroup){android.view.ViewGroup group=(android.view.ViewGroup)view;for(int i=0;i<group.getChildCount();i++)if(containsText(group.getChildAt(i),text))return true;}return false;}
 @SuppressWarnings("unchecked") void freshnessChecks(Object first,Method notify)throws Exception{
  String peer=(String)field(first,"from"),own=(String)field(engine,"id");String label="Fallback-"+UUID.randomUUID();
  ui(()->{call(activity,"showPeople");Object p=((Map<?,?>)field(engine,"peers")).get(peer);set(p,"name",label);});
  long start=System.nanoTime();boolean visible=false;for(int i=0;i<32;i++){final boolean[] found={false};ui(()->found[0]=containsText(activity.getWindow().getDecorView(),label));if(found[0]){visible=true;break;}Thread.sleep(250);}
  if(!visible)throw new AssertionError("Fallback missed unnotified peer change");log.printf(Locale.ROOT,"PASS|fallback-visible|ms=%.3f%n",(System.nanoTime()-start)/1e6);
  Method showChat=activity.getClass().getDeclaredMethod("showChat",String.class);showChat.setAccessible(true);ui(()->showChat.invoke(activity,peer));
  Constructor<?> constructor=first.getClass().getDeclaredConstructor(String.class,String.class,String.class,String.class,long.class,String.class);constructor.setAccessible(true);String text="Event-"+UUID.randomUUID();Object arrival=constructor.newInstance(UUID.randomUUID().toString(),peer,own,text,System.currentTimeMillis(),"Received");
  final Throwable[] failure={null};start=System.nanoTime();Thread receive=new Thread(()->{try{synchronized(engine){((List<Object>)field(engine,"messages")).add(arrival);call(engine,"save");notify.invoke(engine);}}catch(Throwable error){failure[0]=error;}});receive.start();receive.join(10000);if(receive.isAlive()||failure[0]!=null)throw new AssertionError("Receive path failed",failure[0]);waitForIdleSync();
  final boolean[] found={false};ui(()->found[0]=containsText(activity.getWindow().getDecorView(),text));if(!found[0]||!field(arrival,"status").equals("Read"))throw new AssertionError("Arrival not visible/read after engine notification");log.printf(Locale.ROOT,"PASS|arrival-visible-read|ms=%.3f%n",(System.nanoTime()-start)/1e6);
  android.content.ServiceConnection connection=(android.content.ServiceConnection)field(activity,"serviceConnection");Object host=field(activity,"host");android.os.IBinder binder=(android.os.IBinder)field(host,"binder");ComponentName component=new ComponentName(getTargetContext(),"net.lanmsg.chat.MessengerService");
  ui(()->{connection.onServiceDisconnected(component);connection.onServiceConnected(component,binder);});waitForIdleSync();
  if(call(activity,"engine")!=engine||field(engine,"changed")!=field(activity,"renderCallback"))throw new AssertionError("Service rebind lost engine subscription");
  log.println("PASS|service-disconnect-rebind|callback and visible engine restored");log.flush();
 }
 Object voice(String type,String method,Class<?>[] parameters,Object... values)throws Exception{Method m=activity.getClassLoader().loadClass("net.lanmsg.chat."+type).getDeclaredMethod(method,parameters);m.setAccessible(true);return m.invoke(null,values);}
 String text(android.view.View view){StringBuilder result=new StringBuilder();if(view instanceof android.widget.TextView)result.append(((android.widget.TextView)view).getText());if(view instanceof android.view.ViewGroup){android.view.ViewGroup group=(android.view.ViewGroup)view;for(int i=0;i<group.getChildCount();i++)result.append('|').append(text(group.getChildAt(i)));}return result.toString();}
 @SuppressWarnings({"unchecked","rawtypes"}) void mediaChecks()throws Exception{
  ui(()->seed(20));Object first=((List<?>)field(engine,"messages")).get(0);String peer=(String)field(first,"from");Method show=activity.getClass().getDeclaredMethod("showChat",String.class);show.setAccessible(true);ui(()->show.invoke(activity,peer));
  Object host=field(activity,"host");String state=(String)field(host,"state");
  try{
   ui(()->{set(host,"state","Online");voice("VoiceUi","startVoiceRecording",new Class<?>[]{activity.getClass()},activity);});
   String id=(String)field(activity,"recordingDraftId");if(id==null)throw new AssertionError("Native recording failed to start");
   final String[] clocks={null,null};Thread.sleep(1200);ui(()->clocks[0]=text((android.view.View)field(activity,"attachmentDraft")));Thread.sleep(2200);ui(()->clocks[1]=text((android.view.View)field(activity,"attachmentDraft")));
   if(!clocks[0].contains("Recording")||clocks[0].equals(clocks[1]))throw new AssertionError("Recording clock did not advance: "+clocks[0]+" -> "+clocks[1]+" active="+field(activity,"active")+" host="+field(host,"state"));
   ui(()->voice("VoiceUi","stopVoiceRecording",new Class<?>[]{activity.getClass()},activity));
   for(int i=0;i<100&&(Boolean)field(activity,"recordingStopping");i++)Thread.sleep(100);
   if((Boolean)field(activity,"recordingStopping"))throw new AssertionError("Recording cleanup stalled");
   byte[] wav=(byte[])engine.getClass().getMethod("readVoiceDraftWav",String.class).invoke(engine,id);if(wav.length<32000)throw new AssertionError("Native recording produced too few frames");
   java.util.concurrent.atomic.AtomicInteger refresh=new java.util.concurrent.atomic.AtomicInteger();java.util.function.Supplier<byte[]> load=()->wav;Runnable refreshUi=()->refresh.incrementAndGet();
   ui(()->voice("VoicePlayback","togglePlayback",new Class<?>[]{activity.getClass(),String.class,java.util.function.Supplier.class,Runnable.class},activity,"media-probe",load,refreshUi));
   Thread.sleep(2100);Object player=field(activity,"activePlayer");if(player==null||(Long)call(player,"positionNs")<=0||refresh.get()<2)throw new AssertionError("Native playback/clock failed");
   ui(()->voice("VoicePlayback","stopActivePlayer",new Class<?>[]{activity.getClass()},activity));
   log.println("PASS|native-record-playback|AudioRecord frames="+(wav.length-44)/2+"|recording clock advanced|AudioTrack position advanced|tick refresh="+refresh.get());
  }finally{ui(()->{if(field(activity,"recordingDraftId")!=null)voice("VoiceUi","stopVoiceRecording",new Class<?>[]{activity.getClass()},activity);voice("VoicePlayback","stopActivePlayer",new Class<?>[]{activity.getClass()},activity);set(host,"state",state);});}
  ClassLoader loader=activity.getClassLoader();Class<?> builder=loader.loadClass("net.lanmsg.chat.CallSession$Builder"),session=loader.loadClass("net.lanmsg.chat.CallSession"),states=loader.loadClass("net.lanmsg.chat.CallProtocol$State"),reason=loader.loadClass("net.lanmsg.chat.CallProtocol$EndReason");
  Constructor<?> bc=builder.getDeclaredConstructor(String.class,String.class,boolean.class,long.class);bc.setAccessible(true);Object b=bc.newInstance(UUID.randomUUID().toString(),peer,false,System.currentTimeMillis());
  Object live=field(activity,"callUi");Class<?> view=loader.loadClass("net.lanmsg.chat.CallUi");Object fake=view.getDeclaredConstructor().newInstance();Method absorb=view.getDeclaredMethod("onSnapshot",session);absorb.setAccessible(true);Method observer=activity.getClass().getDeclaredMethod("onCallChanged",session);observer.setAccessible(true);
  try{
   ui(()->{set(activity,"callUi",fake);set(host,"callUi",fake);});
   for(String stage:new String[]{"OutgoingRinging","IncomingRinging","Connecting","Connected","Ending"}){
    set(b,"state",Enum.valueOf((Class)states,stage));set(b,"connectedAtMs",System.currentTimeMillis()-3000);if(stage.equals("Ending"))set(b,"endReason",Enum.valueOf((Class)reason,"REMOTE_HANGUP"));Object snap=call(b,"snapshot");ui(()->{absorb.invoke(fake,snap);observer.invoke(activity,snap);});waitForIdleSync();
    String expected=stage.equals("IncomingRinging")?"Incoming call":stage.equals("Connecting")?"Connecting":stage.equals("Connected")?"0:03":stage.equals("Ending")?"Call ended":"Ringing";final boolean[] found={false};ui(()->found[0]=containsText(activity.getWindow().getDecorView(),expected));if(!found[0])throw new AssertionError("Missing visible call state: "+stage);
    if(stage.equals("Connected")){final String[] clock={null,null};ui(()->clock[0]=text((android.view.View)field(activity,"callBar")));Thread.sleep(2200);ui(()->clock[1]=text((android.view.View)field(activity,"callBar")));if(clock[0].equals(clock[1]))throw new AssertionError("Connected call clock stale: "+clock[0]+" active="+field(activity,"active"));log.println("CLOCK|call|"+clock[0]+" -> "+clock[1]);}
   }
   log.println("PASS|call-ui-snapshots|outgoing/incoming/connecting/connected-duration/terminal visible; synthetic controller snapshots, no physical call");
  }finally{ui(()->{set(activity,"callUi",live);set(host,"callUi",live);});}
  log.flush();
 }
 void powerMeasurements()throws Exception{
  ui(()->seed(40));android.os.BatteryManager battery=(android.os.BatteryManager)getTargetContext().getSystemService(android.content.Context.BATTERY_SERVICE);
  for(String screen:new String[]{"people","chat"}){
   ui(()->{if(screen.equals("people"))call(activity,"showPeople");else{Object first=((List<?>)field(engine,"messages")).get(0);Method show=activity.getClass().getDeclaredMethod("showChat",String.class);show.setAccessible(true);show.invoke(activity,(String)field(first,"from"));}});waitForIdleSync();
   long allocated=Long.parseLong(Debug.getRuntimeStat("art.gc.bytes-allocated")),cpu=android.os.Process.getElapsedCpuTime(),charge=battery.getLongProperty(android.os.BatteryManager.BATTERY_PROPERTY_CHARGE_COUNTER),start=SystemClock.elapsedRealtime();
   log.println("POWER_BEGIN|"+screen+"|pid="+android.os.Process.myPid()+"|startElapsedMs="+start);log.flush();
   long heap=0,nativeHeap=0,pss=0;
   for(int i=0;i<60;i++){Thread.sleep(500);Debug.MemoryInfo memory=new Debug.MemoryInfo();Debug.getMemoryInfo(memory);heap=Math.max(heap,Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());nativeHeap=Math.max(nativeHeap,Debug.getNativeHeapAllocatedSize());pss=Math.max(pss,memory.getTotalPss()*1024L);}
   long afterCharge=battery.getLongProperty(android.os.BatteryManager.BATTERY_PROPERTY_CHARGE_COUNTER);
   log.println("IDLE|"+screen+"|elapsedMs="+(SystemClock.elapsedRealtime()-start)+"|cpuMs="+(android.os.Process.getElapsedCpuTime()-cpu)+"|allocatedBytes="+(Long.parseLong(Debug.getRuntimeStat("art.gc.bytes-allocated"))-allocated)+"|chargeMicroAh="+(charge==Long.MIN_VALUE||afterCharge==Long.MIN_VALUE?"unavailable":Long.toString(afterCharge-charge))+"|sampledPeakHeap="+heap+"|sampledPeakNative="+nativeHeap+"|sampledPeakPss="+pss);log.flush();
   File[] tids=new File("/proc/self/task").listFiles();if(tids!=null)for(File tid:tids)log.println("POWER_TID|"+screen+"|"+tid.getName());log.flush();
  }
  log.println("LIMIT|idle-power|30s/screen, offline synthetic40 texts; charge counter includes whole-device use; not a battery-life estimate; peaks sampled500ms");
 }
 @SuppressWarnings("unchecked") void seed(int count)throws Exception {
  ClassLoader loader=activity.getClassLoader();Class<?> peer=loader.loadClass("net.lanmsg.chat.PeerEngine$Peer"),message=loader.loadClass("net.lanmsg.chat.PeerEngine$Message");
  Constructor<?> pc=peer.getDeclaredConstructor(String.class,String.class,String.class,int.class);pc.setAccessible(true);
  Constructor<?> mc=message.getDeclaredConstructor(String.class,String.class,String.class,String.class,long.class,String.class);mc.setAccessible(true);
  synchronized(engine){
   Map<String,Object> peers=(Map<String,Object>)field(engine,"peers");List<Object> messages=(List<Object>)field(engine,"messages");peers.clear();messages.clear();String[] ids=new String[100];
   for(int i=0;i<100;i++){ids[i]=UUID.randomUUID().toString();peers.put(ids[i],pc.newInstance(ids[i],"Contact "+i,"127.0.0.1",1));}
   String own=(String)field(engine,"id");long now=System.currentTimeMillis();
   for(int i=0;i<count;i++)messages.add(mc.newInstance(UUID.randomUUID().toString(),ids[i%100],own,"Synthetic text "+i,now+i,"Received"));
   try{call(engine,"invalidateMessagePages");}catch(NoSuchMethodException baseline){}
  }
  log.println("FIXTURE|messages="+count+"|contacts=100|mix=text-only|network=offline");
 }
}
