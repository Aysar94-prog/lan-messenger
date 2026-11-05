package net.lanmsg.performance;

import android.app.*;
import android.os.*;
import java.io.*;
import java.lang.reflect.*;
import java.security.*;
import java.util.*;

/** Synthetic paired Wi-Fi test, in a separate package/profile and on test ports. */
public final class PairedTransferInstrumentation extends Instrumentation {
 Bundle args;Object engine;PrintWriter log;boolean tracing;
 @Override public void onCreate(Bundle args){super.onCreate(args);this.args=args;start();}
 Object call(String name,Class<?>[] types,Object... values)throws Exception{return engine.getClass().getMethod(name,types).invoke(engine,values);}
 Object call(String name)throws Exception{return call(name,new Class<?>[0]);}
 static Object field(Object obj,String name)throws Exception{Field f=obj.getClass().getDeclaredField(name);f.setAccessible(true);return f.get(obj);}
 static String hash(byte[] bytes)throws Exception{StringBuilder result=new StringBuilder();for(byte b:MessageDigest.getInstance("SHA-256").digest(bytes))result.append(String.format(Locale.ROOT,"%02x",b&255));return result.toString();}
 @Override public void onStart(){Bundle result=new Bundle();
  try{
   File external=getTargetContext().getExternalFilesDir(null);log=new PrintWriter(new File(external,"paired.txt"));ClassLoader loader=getTargetContext().getClassLoader();Class<?> type=loader.loadClass("net.lanmsg.chat.PeerEngine"),protectorType=loader.loadClass("net.lanmsg.chat.SecureIdentity$Protector");Object protector=loader.loadClass("net.lanmsg.chat.AndroidProtector").getConstructor().newInstance();
   File root=new File(getTargetContext().getFilesDir(),"paired-"+UUID.randomUUID());engine=type.getConstructor(File.class,String.class,protectorType).newInstance(root,"Performance phone",protector);
   call("start",new Class<?>[]{String.class,int.class,int.class},"0.0.0.0",44972,44971);
   String windows=args.getString("windowsId"),address=args.getString("windowsAddress");call("addAddress",new Class<?>[]{String.class},address);
   String code=(String)call("pairingCode",new Class<?>[]{String.class},windows);call("verify",new Class<?>[]{String.class,String.class},windows,code);
   Bundle ready=new Bundle();ready.putString("stream","PAIRDATA|"+field(engine,"id")+"|"+code+"\n");sendStatus(0,ready);
   if("true".equals(args.getString("profileStages"))){Debug.startMethodTracingSampling(new File(external,"transfer.trace").getAbsolutePath(),32*1024*1024,1000);tracing=true;}
   byte[] bytes=new byte[8*1024*1024];for(int i=0;i<bytes.length;i++)bytes[i]=(byte)i;String expected=hash(bytes);File source=new File(root,"phone-fast.bin");try(OutputStream out=new FileOutputStream(source)){out.write(bytes);}
   for(boolean fast:new boolean[]{false,true}){long start=System.nanoTime();if(fast)call("queueFastFile",new Class<?>[]{String.class,String.class,String.class,long.class,String.class},windows,"",source.getAbsolutePath(),(long)bytes.length,"phone-fast.bin");else call("queueFile",new Class<?>[]{String.class,String.class,byte[].class},windows,"phone-file.bin",bytes);log.printf(Locale.ROOT,"PREP|Android|%s|bytes=%d|ms=%.3f%n",fast?"Fast":"File",bytes.length,(System.nanoTime()-start)/1e6);log.flush();}
   HashSet<String> downloaded=new HashSet<>();long until=System.nanoTime()+240_000_000_000L;boolean done=false;
   while(System.nanoTime()<until){
    @SuppressWarnings("unchecked") List<Object> messages=(List<Object>)call("messages",new Class<?>[]{String.class},windows);
    for(Object m:messages){String from=(String)field(m,"from"),name=(String)field(m,"fileName"),id=(String)field(m,"id");if(!from.equals(windows))continue;
     if("PAIR-DONE".equals(field(m,"text")))done=true;
     if(!name.startsWith("pc-")||!downloaded.add(id))continue;
     File destination=new File(root,"received-"+name);long started=System.nanoTime();call("downloadTo",new Class<?>[]{m.getClass(),String.class},m,destination.getAbsolutePath());double ms=(System.nanoTime()-started)/1e6;
     ByteArrayOutputStream data=new ByteArrayOutputStream();try(InputStream input=new FileInputStream(destination)){byte[] buffer=new byte[65536];for(int n;(n=input.read(buffer))>0;)data.write(buffer,0,n);}
     if(!hash(data.toByteArray()).equals(expected))throw new AssertionError("Paired hash mismatch: "+name);
     log.printf(Locale.ROOT,"PASS|Windows-to-Android|%s|bytes=%d|ms=%.3f|MiBps=%.3f|sha256=%s%n",name,bytes.length,ms,8*1000/ms,expected);log.flush();
    }
    if(done&&downloaded.size()==2)break;Thread.sleep(200);
   }
   if(!done||downloaded.size()!=2)throw new AssertionError("Paired transfer deadline, downloads="+downloaded.size()+" done="+done);
   if(tracing){Debug.stopMethodTracing();tracing=false;}result.putString("stream","PASS: paired File/Fast Wi-Fi transfers in both directions\n");log.close();call("close");finish(Activity.RESULT_OK,result);
  }catch(Throwable failure){if(tracing)Debug.stopMethodTracing();if(log!=null){failure.printStackTrace(log);log.close();}try{if(engine!=null)call("close");}catch(Exception ignored){}result.putString("stream","FAIL: "+failure+"\n");finish(Activity.RESULT_CANCELED,result);}
 }
}
