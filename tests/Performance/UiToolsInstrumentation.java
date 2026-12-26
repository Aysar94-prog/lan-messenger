package net.lanmsg.chat;

import android.app.*;
import android.content.*;
import android.graphics.*;
import android.net.Uri;
import android.os.*;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.util.*;
import java.util.concurrent.Callable;

/** Emulator check of the 3.2 screens: seeds offline conversations, drives the real Activity through
 *  themes, list, search, message menu, reply, delete and incoming shares, then exchanges messages
 *  with a second engine on the emulator's own loopback. Never run it on a device with real data:
 *  it writes conversations into the installed app. Use run-ui-tools.ps1. */
public final class UiToolsInstrumentation extends Instrumentation {
  PrintWriter log;MainActivity activity;PeerEngine engine;File out;String mode="";int passed;boolean networkOnly;
  interface Step{void run()throws Exception;}
  @Override public void onCreate(Bundle args){super.onCreate(args);networkOnly=args!=null&&"network".equals(args.getString("only"));start();}
  void ui(Step step){final Throwable[] error={null};runOnMainSync(()->{try{step.run();}catch(Throwable e){error[0]=e;}});if(error[0]!=null)throw new RuntimeException(error[0]);}
  <T> T get(Callable<T> value){final Object[] result={null};ui(()->result[0]=value.call());@SuppressWarnings("unchecked")T typed=(T)result[0];return typed;}
  void check(boolean value,String label){if(!value)throw new AssertionError(mode+label);passed++;log.println("PASS|"+mode+label);log.flush();}
  void until(Callable<Boolean> condition,String label,int seconds)throws Exception{for(int i=0;i<seconds*10;i++){if(get(condition)){check(true,label);return;}Thread.sleep(100);}throw new AssertionError("TIMEOUT "+mode+label);}
  void settle()throws Exception{waitForIdleSync();Thread.sleep(700);waitForIdleSync();}
  void shot(String name)throws Exception{settle();Bitmap image=getUiAutomation().takeScreenshot();try(FileOutputStream file=new FileOutputStream(new File(out,mode.replace(":","-")+name+".png"))){image.compress(Bitmap.CompressFormat.PNG,100,file);}image.recycle();}
  void back()throws Exception{sendKeyDownUpSync(KeyEvent.KEYCODE_BACK);settle();}
  void tap(View view,boolean hold)throws Exception{
    settle();int[] at=new int[2];ui(()->view.getLocationOnScreen(at));touch(at[0]+view.getWidth()/2,at[1]+view.getHeight()/2,hold);
  }
  // The system's own input tool, so timing and event details are those of a real finger.
  void touch(int x,int y,boolean hold)throws Exception{shell("input swipe "+x+" "+y+" "+x+" "+y+" "+(hold?1500:60));settle();}  static View find(View root,java.util.function.Predicate<View> wanted){if(wanted.test(root))return root;if(root instanceof ViewGroup)for(int i=0;i<((ViewGroup)root).getChildCount();i++){View found=find(((ViewGroup)root).getChildAt(i),wanted);if(found!=null)return found;}return null;}
  static View text(View root,String wanted){return find(root,v->v instanceof TextView&&((TextView)v).getText().toString().contains(wanted));}
  /** Dialogs and popups are separate windows, so they are read through accessibility instead. */
  android.view.accessibility.AccessibilityNodeInfo node(String wanted)throws Exception{
    for(int i=0;i<30;i++){android.view.accessibility.AccessibilityNodeInfo root=getUiAutomation().getRootInActiveWindow();
      // The lookup matches parts of words in any case; an exact label wins, so "Delete" is the button.
      if(root!=null){android.view.accessibility.AccessibilityNodeInfo partial=null;for(android.view.accessibility.AccessibilityNodeInfo found:root.findAccessibilityNodeInfosByText(wanted))if(found.isVisibleToUser()){if(found.getText()!=null&&found.getText().toString().equalsIgnoreCase(wanted))return found;if(partial==null)partial=found;}if(partial!=null)return partial;}
      Thread.sleep(100);}
    throw new AssertionError("Not on screen: "+wanted);
  }
  void choose(String wanted)throws Exception{Rect r=new Rect();node(wanted).getBoundsInScreen(r);touch(r.centerX(),r.centerY(),false);}

  String sara,omar,lina,sam,group;PeerEngine.Message image,deep,mine,voice,video;
  PeerEngine.Peer peer(String name,boolean trusted,boolean online){PeerEngine.Peer p=new PeerEngine.Peer(UUID.randomUUID().toString(),name,"127.0.0.9",9);p.fingerprint="f";if(trusted)p.verified="f";if(online)p.seen=System.currentTimeMillis()+3600_000;engine.peers.put(p.id,p);return p;}
  PeerEngine.Message add(String from,String to,String text,long minutesAgo,String status){PeerEngine.Message m=new PeerEngine.Message(UUID.randomUUID().toString(),from,to,text,System.currentTimeMillis()-minutesAgo*60_000,status);engine.messages.add(m);return m;}
  PeerEngine.Message file(String from,String to,String name,byte[] bytes,long minutesAgo,boolean stored)throws Exception{
    PeerEngine.Message m=add(from,to,"",minutesAgo,"Seen");m.fileName=name;m.fileSize=bytes.length;StringBuilder hash=new StringBuilder();for(byte b:java.security.MessageDigest.getInstance("SHA-256").digest(bytes))hash.append(String.format(Locale.ROOT,"%02x",b&255));m.fileHash=hash.toString();if(stored)AttachmentStore.storeAttachment(engine,m,bytes);return m;
  }
  static byte[] picture(int width,int height){Bitmap b=Bitmap.createBitmap(width,height,Bitmap.Config.ARGB_8888);Canvas c=new Canvas(b);Paint p=new Paint();p.setShader(new LinearGradient(0,0,width,height,0xFF1E9E54,0xFF2F6FED,Shader.TileMode.CLAMP));c.drawRect(0,0,width,height,p);p.setShader(null);p.setColor(Color.WHITE);p.setTextSize(height/6f);c.drawText("Photo",width/5f,height/2f,p);ByteArrayOutputStream s=new ByteArrayOutputStream();b.compress(Bitmap.CompressFormat.PNG,100,s);return s.toByteArray();}
  static byte[] tone(){int samples=16000;java.nio.ByteBuffer w=java.nio.ByteBuffer.allocate(44+samples*2).order(java.nio.ByteOrder.LITTLE_ENDIAN);w.put("RIFF".getBytes()).putInt(36+samples*2).put("WAVEfmt ".getBytes()).putInt(16).putShort((short)1).putShort((short)1).putInt(16000).putInt(32000).putShort((short)2).putShort((short)16).put("data".getBytes()).putInt(samples*2);for(int i=0;i<samples;i++)w.putShort((short)(8000*Math.sin(i/8.0)));return w.array();}
  void seed()throws Exception{
    String me=engine.id;sara=peer("Sara",true,true).id;omar=peer("عمر الخطيب",true,true).id;lina=peer("Lina Haddad",true,false).id;sam=peer("Sam",false,true).id;PeerEngine.Peer changed=peer("Old tablet",true,true);changed.fingerprint="other";
    long day=24*60;
    for(int i=0;i<400;i++)add(i%3==0?me:lina,i%3==0?lina:me,i==60?"The أحمد invoice number is 7731":"Older message number "+i,40*day-i,"Seen");
    deep=null;for(PeerEngine.Message m:engine.messages)if(m.text.contains("7731"))deep=m;
    add(sara,me,"Good morning! Did the new printer arrive?",day+300,"Seen");add(me,sara,"Yes, it is in the meeting room.",day+290,"Seen");
    add(sara,me,"",day+200,"Seen").fileName=CallLogMarker.encode(true,true,65000);PeerEngine.Message call=engine.messages.get(engine.messages.size()-1);call.fileHash=String.join("",Collections.nCopies(64,"0"));
    add(sara,me,"صباح الخير، هل وصلت الطابعة الجديدة؟ أرجو إرسال الملف قبل الساعة 3.",95,"Seen");
    add(me,sara,"> Sara: صباح الخير، هل وصلت الطابعة الجديدة؟\nنعم وصلت، سأرسل الملف الآن.",90,"Seen");
    add(sara,me,"Thanks 👍",89,"Seen");add(sara,me,"The guide is at https://example.com/guide(v2), section 3.",88,"Seen");
    file(sara,me,"Budget 2026.xlsx",new byte[45000],70,false);
    image=file(sara,me,"printer.png",picture(900,600),60,true);
    mine=add(me,sara,"Perfect, thank you!",20,"Delivered");
    voice=file(omar,me,"x",tone(),16,false);voice.fileName=VoiceMarker.fileName(voice.id);AttachmentStore.storeAttachment(engine,voice,tone());
    video=file(omar,me,"clip.mp4",new byte[]{1,2,3},14,true);
    add(omar,me,"وصلت الرسالة، شكرا جزيلا لك",12,"Received");add(omar,me,"نلتقي غدا في المكتب الساعة العاشرة إن شاء الله",11,"Received");
    PeerEngine.Group g=new PeerEngine.Group(UUID.randomUUID().toString(),me,"Office team",new String[]{me,sara,omar,lina},1);group=g.id;engine.groups.put(g.id,g);
    for(String to:new String[]{me})add(sara,to,"Lunch at 1 today?",40,"Received").groupId=group;
    // Waiting: one for a device not verified yet, and a group message one member already has.
    add(me,sam,"> Sam: Are you there?\nPlease call me when you are back",30,"Queued");
    PeerEngine.Message team=add(me,sara,"الاجتماع تأجل إلى الغد",25,"Delivered");team.groupId=group;for(String to:new String[]{omar,lina}){PeerEngine.Message copy=team.copy();copy.to=to;copy.status="Queued";engine.messages.add(copy);}
    engine.name="Alex";engine.save();
  }

  @Override public void onStart(){
    Bundle result=new Bundle();
    try{
      out=new File(getTargetContext().getExternalFilesDir(null),"ui");out.mkdirs();for(File old:out.listFiles())old.delete();log=new PrintWriter(new File(out,"ui-tools.txt"),"UTF-8");
      Context context=getTargetContext();context.getSharedPreferences("lan_messenger_connection",0).edit().putBoolean("default_online",false).commit();context.getSharedPreferences(PeopleListView.PREFS_UI,0).edit().clear().putBoolean(PeopleListView.KEY_SHOW_OFFLINE,true).commit();ConversationPrefs.clear(context);
      activity=(MainActivity)startActivitySync(new Intent(context,MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
      until(()->activity.engine()!=null&&activity.root!=null,"engine loads",60);engine=get(()->activity.engine());
      if(!engine.messages.isEmpty())throw new IllegalStateException("This installation already holds messages; refusing to seed it");
      ui(()->{seed();activity.lastSignature="";activity.render();});
      if(!networkOnly){screens(Theme.LIGHT_MODE);screens(Theme.DARK_MODE);mode="";behaviour();attachments();shares();}
      network();
      log.println("RESULT|"+passed+" checks");result.putString("stream","PASS: UI tools, "+passed+" checks\n");log.close();finish(Activity.RESULT_OK,result);
    }catch(Throwable failure){try{shot("failure");}catch(Throwable ignored){}if(log!=null){failure.printStackTrace(log);log.close();}StringWriter trace=new StringWriter();failure.printStackTrace(new PrintWriter(trace));result.putString("stream","FAIL: "+trace+"\n");finish(Activity.RESULT_CANCELED,result);}
  }

  void theme(int value){ui(()->{if(Theme.apply(activity,value))activity.rebuildScreen();});}
  void screens(int value)throws Exception{
    ui(()->{if(activity.selected!=null)activity.showPeople();});theme(value);mode=value==Theme.DARK_MODE?"dark:":"light:";
    shot("1-people");
    ui(()->PeopleListView.openMenu(activity));shot("2-side-menu");choose("Theme:");shot("3-theme-dialog");back();
    ui(()->activity.showChat(sara));settle();ui(()->activity.composer.setText("مسودة رسالة"));shot("4-chat");
    ui(()->activity.scroll.scrollTo(0,0));shot("5-chat-top");
    ui(()->activity.scroll.fullScroll(View.FOCUS_DOWN));settle();
    tap(get(()->find(activity.feed,v->v instanceof ImageView&&"Open printer.png".contentEquals(v.getContentDescription()==null?"":v.getContentDescription()))),true);
    for(String item:new String[]{"Reply","Copy file name","Forward","Share","Save","Delete for me"})node(item);check(true,"image menu lists every action");shot("6-message-menu");choose("Reply");
    check(get(()->("> Sara: printer.png").equals(activity.replies.get(sara))),"reply quotes the image");shot("7-reply");
    ui(()->activity.replies.clear());ui(()->MessageActions.renderReply(activity));hideKeyboard();
    ui(()->ChatSearch.show(activity));settle();type("طابعه");Thread.sleep(700);node("هل وصلت");check(true,"Arabic search folds letter variants");shot("8-search");back();
    while(get(()->!activity.hasWindowFocus()))back();
    ui(()->activity.showChat(group));shot("9-group");
    ui(()->activity.showChat(sam));shot("10-unverified");
    ui(()->{ShareReceiver.waiting=new ShareReceiver.Incoming("Shared text",null);activity.render();});node("Send text to");shot("11-share-picker");back();check(ShareReceiver.waiting==null,"a cancelled share is not offered again");
    ui(()->WaitingUi.show(activity));node("To Office team");shot("11a-queued");choose("To Office team");node("can still pass it on");shot("11b-queued-item");while(get(()->!activity.hasWindowFocus()))back();
    ui(()->activity.verifyDevice());ui(()->activity.showPeople());ui(()->activity.createGroup());shot("12-new-group");while(get(()->!activity.hasWindowFocus()))back();
  }
  void type(String value)throws Exception{Bundle text=new Bundle();text.putCharSequence(android.view.accessibility.AccessibilityNodeInfo.ACTION_ARGUMENT_SET_TEXT_CHARSEQUENCE,value);
    android.view.accessibility.AccessibilityNodeInfo field=getUiAutomation().getRootInActiveWindow().findFocus(android.view.accessibility.AccessibilityNodeInfo.FOCUS_INPUT);if(field==null)throw new AssertionError("No focused text field");field.performAction(android.view.accessibility.AccessibilityNodeInfo.ACTION_SET_TEXT,text);}
  void hideKeyboard()throws Exception{ui(()->activity.getSystemService(android.view.inputmethod.InputMethodManager.class).hideSoftInputFromWindow(activity.root.getWindowToken(),0));settle();}

  void behaviour()throws Exception{
    // Theme switch keeps the draft, the reply and the pending attachment.
    File picked=new File(activity.getCacheDir(),"picked.png");try(FileOutputStream file=new FileOutputStream(picked)){file.write(picture(300,200));}
    ui(()->activity.showChat(sara));ui(()->{activity.composer.setText("half written");activity.composer.setSelection(4);activity.replies.put(sara,"> Sara: hello");MessageActions.renderReply(activity);});
    AttachmentFlow.prepareAttachment(activity,sara,"picked.png",Uri.fromFile(picked),picked.length(),null);settle();theme(Theme.LIGHT_MODE);settle();
    check(get(()->activity.composer.getText().toString().equals("half written")&&activity.composer.getSelectionEnd()==4&&activity.pendingAttachmentUri!=null&&activity.attachmentDraft.getChildCount()>1&&activity.replyBar.getVisibility()==View.VISIBLE&&!activity.theme.dark),"theme change keeps draft, cursor, attachment and reply");shot("13-draft-attachment");
    ui(()->{AttachmentFlow.clearPendingAttachment(activity);activity.replies.clear();activity.composer.setText("");MessageActions.renderReply(activity);});
    // The system's own night mode, without recreating the Activity.
    ui(()->Theme.apply(activity,Theme.SYSTEM));MainActivity before=activity;shell("cmd uimode night yes");until(()->activity.theme.dark&&!activity.isDestroyed(),"follows the system into dark",10);check(before==activity&&get(()->sara.equals(activity.selected)),"and stays in the same chat");shell("cmd uimode night no");until(()->!activity.theme.dark,"follows the system back to light",10);
    // Search result far back, reading window, and return to the end.
    ui(()->activity.showChat(lina));settle();List<PeerEngine.SearchHit> hits=engine.search(lina,"احمد",10);check(hits.size()==1&&hits.get(0).fromEnd==340,"old message found at its position");
    // What arrives between the search and the tap moves the result further back.
    ui(()->{for(int i=0;i<30;i++)add(engine.id,lina,"Since the search "+i,0,"Seen");engine.save();activity.render();});settle();ui(()->ChatSearch.open(activity,hits.get(0)));settle();
    View found=get(()->text(activity.feed,"7731"));Rect visible=new Rect();check(found!=null&&get(()->found.getGlobalVisibleRect(visible))&&get(()->activity.feed.getChildCount())<60,"an old result opens on screen without drawing everything since");shot("14-old-result");
    int top=get(()->activity.scroll.getScrollY());ui(()->{add(lina,engine.id,"Arrived while reading",0,"Received");engine.save();activity.render();});settle();
    check(get(()->activity.scroll.getScrollY())==top&&get(()->text(activity.feed,"7731"))!=null&&get(()->activity.unseenBelow)==1,"a new message does not move the page being read");
    check(engine.unread(lina)==1,"and stays unread while it is out of sight");theme(Theme.LIGHT_MODE);theme(Theme.DARK_MODE);settle();check(get(()->activity.unseenBelow)==1&&engine.unread(lina)==1,"also after the theme changes");
    ui(()->ChatFeed.jumpToLatest(activity));settle();check(get(()->ChatFeed.atBottom(activity)&&text(activity.feed,"Arrived while reading")!=null&&activity.jumpLatest.getVisibility()==View.GONE),"jump returns to the newest message");check(engine.unread(lina)==0,"which is read now");
    PeerEngine.SearchHit removed=engine.search(lina,"Older message number 100",1).get(0);engine.deleteMessage(removed.message.from,removed.message.id);ui(()->{activity.render();ChatSearch.open(activity,removed);});settle();check(get(()->activity.skipNewest==0&&ChatFeed.atBottom(activity)),"a result deleted meanwhile leaves the page where it was");
    check(MessageBody.linkEnd("https://x.y/a_b_",0,16)==16&&MessageBody.linkEnd("https://x.y/a_(b)).",0,19)==17,"a link keeps its last underscore and its own bracket");
    ui(()->activity.scroll.scrollTo(0,0));settle();ui(()->ChatFeed.loadEarlier(activity));settle();check(get(()->activity.scroll.getScrollY())>0,"earlier messages load above the current position");
    // List: filter, pin, mute.
    ui(()->activity.showPeople());settle();check(get(()->!(activity.getCurrentFocus() instanceof EditText)),"the filter does not take focus");
    ui(()->{activity.filterText="عمر";activity.showPeople();});settle();check(get(()->activity.body.getChildCount())==1,"filter keeps one row");ui(()->{activity.filterText="zzz";activity.showPeople();});shot("15-filter-empty");ui(()->{activity.filterText="";activity.showPeople();});
    tap(get(()->(View)text(activity.body,"Old tablet").getParent().getParent()),true);choose("Pin to top");check(get(()->text(activity.body.getChildAt(0),"Old tablet")!=null),"pinned conversation moves to the top");
    // Delete.
    ui(()->activity.showChat(sara));settle();View bubble=get(()->text(activity.feed,"Perfect, thank you!"));View options=get(()->find((View)bubble.getParent(),v->"Message options".contentEquals(v.getContentDescription()==null?"":v.getContentDescription())));
    tap(options,false);choose("Delete for me");shot("16-delete-confirm");choose("DELETE");until(()->text(activity.feed,"Perfect, thank you!")==null&&!engine.retained(mine),"delete for me removes the message",10);
    queued();ui(()->activity.showChat(sara));settle();
    // Selecting text still works and offers the message menu.
    View words=get(()->text(activity.feed,"Thanks"));tap(words,true);Thread.sleep(600);check(get(()->((TextView)words).hasSelection()),"long-pressing text still selects it");shot("17-text-selection");back();
  }

  static void write(File file,byte[] data)throws IOException{try(FileOutputStream stream=new FileOutputStream(file)){stream.write(data);}}
  File[] prepared(){return activity.getCacheDir().listFiles((dir,name)->name.startsWith("attachment-"));}
  // A file that takes long to read: nothing leaves without it, and only the last choice counts.
  void attachments()throws Exception{
    File slow=new File(activity.getCacheDir(),"slow.bin"),original=new File(activity.getCacheDir(),"original.bin"),old=new File(activity.getCacheDir(),"picked.png");slow.delete();android.system.Os.mkfifo(slow.getPath(),0600);
    ui(()->activity.showChat(sara));settle();AttachmentFlow.prepareAttachment(activity,sara,"old.png",Uri.fromFile(old),old.length(),null);settle();int before=engine.messages.size();
    ui(()->{AttachmentFlow.choose(activity,sara,Uri.fromFile(slow),false);activity.composer.setText("words for the new file");activity.send.performClick();});settle();
    check(get(()->activity.pendingAttachmentUri==null&&text(activity.attachmentDraft,"Preparing file")!=null&&activity.composer.getText().toString().equals("words for the new file"))&&engine.messages.size()==before,"words for a new file do not leave with the file before it");
    theme(Theme.LIGHT_MODE);settle();check(get(()->activity.preparingAttachment&&text(activity.attachmentDraft,"Preparing file")!=null),"a theme change keeps the file being prepared");shot("13a-preparing");
    byte[] content=picture(320,200);write(slow,content);until(()->activity.pendingAttachmentUri!=null&&activity.pendingAttachmentSize==content.length&&!activity.preparingAttachment,"the new file is ready once it is read",15);
    write(original,new byte[]{1,2,3});ui(()->AttachmentFlow.choose(activity,sara,Uri.fromFile(original),false));until(()->activity.pendingAttachmentUri!=null&&activity.pendingAttachmentSize==3,"another choice replaces it",15);write(original,new byte[]{9,9,9,9});
    try(InputStream in=activity.getContentResolver().openInputStream(get(()->activity.pendingAttachmentUri))){check(Arrays.equals(AttachmentFlow.readLimited(in),new byte[]{1,2,3}),"what is sent is what was chosen, not what the original became");}
    ui(()->{AttachmentFlow.choose(activity,sara,Uri.fromFile(slow),false);AttachmentFlow.choose(activity,sara,Uri.fromFile(original),false);});until(()->activity.pendingAttachmentUri!=null,"the later choice is ready first",15);try{write(slow,content);}catch(IOException closed){}Thread.sleep(700);check(get(()->activity.pendingAttachmentSize)==4,"an earlier choice that ends later is dropped");
    ui(()->{AttachmentFlow.choose(activity,sara,Uri.fromFile(slow),false);((Button)text(activity.attachmentDraft,"Cancel")).performClick();});try{write(slow,content);}catch(IOException closed){}Thread.sleep(700);
    check(get(()->activity.pendingAttachmentUri==null&&!activity.preparingAttachment&&activity.attachmentDraft.getChildCount()==0)&&prepared().length==0,"a cancelled file does not come back and leaves no copy");
    ui(()->{AttachmentFlow.choose(activity,sara,Uri.fromFile(slow),false);activity.showChat(lina);});try{write(slow,content);}catch(IOException closed){}Thread.sleep(700);check(get(()->activity.pendingAttachmentUri==null&&!activity.preparingAttachment)&&prepared().length==0,"leaving the chat cancels it too");
    ui(()->{activity.showChat(sara);activity.composer.setText("");});slow.delete();original.delete();
  }

  // The count on the people screen opens the list; one message goes back to its chat, the rest go.
  void queued()throws Exception{
    ui(()->activity.showPeople());settle();check(get(()->activity.status.getText().toString().contains("2 queued")),"the status line counts messages, not recipients");
    check(get(()->{
      WaitingMessages.Item one=null;for(WaitingMessages.Item w:WaitingMessages.list(engine))if(w.conversation.equals(sam))one=w;
      activity.sendBusy=true;String busy=WaitingUi.problem(activity,one);activity.sendBusy=false;activity.replies.put(sam,"> x: y");String reply=WaitingUi.problem(activity,one);activity.replies.remove(sam);
      activity.pendingAttachmentUri=android.net.Uri.EMPTY;String file=WaitingUi.problem(activity,one);activity.pendingAttachmentUri=null;activity.preparingAttachment=true;String preparing=WaitingUi.problem(activity,one);activity.preparingAttachment=false;
      return preparing.contains("unsent file")&&busy.contains("still being prepared")&&reply.contains("unsent reply")&&file.contains("unsent file")&&WaitingUi.problem(activity,one)==null;
    }),"nothing is taken back into a message box that is in use");
    tap(get(()->activity.status),false);node("Sam: not verified");node("1 of 3 have it");check(true,"the list says who each message waits for");
    choose("To Sam");node("Sam has not received it");choose("Take back to edit");
    until(()->sam.equals(activity.selected)&&activity.composer.getText().toString().equals("Please call me when you are back")&&"> Sam: Are you there?".equals(activity.replies.get(sam))&&WaitingMessages.count(engine)==1,"taking back returns the words and the quote to that chat",10);check(engine.messages(sam).isEmpty(),"and removes the message");shot("16a-taken-back");
    ui(()->{activity.replies.clear();activity.composer.setText("");activity.showPeople();PeopleListView.openMenu(activity);});choose("Queued messages (1)");choose("Delete all");choose("Delete");until(()->WaitingMessages.count(engine)==0,"deleting all empties the queue",10);node("Nothing is waiting");shot("16b-queue-empty");choose("Close");settle();
    check(get(()->activity.status.getText().toString().contains("0 queued")&&!activity.status.isClickable()),"an empty queue is not a button");
    ui(()->{WaitingUi.recovered.put(lina,new String[]{"","kept words"});activity.showChat(lina);});
    check(get(()->activity.composer.getText().toString().equals("kept words")&&activity.composer.isEnabled()&&WaitingUi.recovered.isEmpty()),"words taken back wait for their chat when the screen was replaced");ui(()->activity.composer.setText(""));
  }

  View described(String start){return get(()->find(activity.feed,v->v.getContentDescription()!=null&&v.getContentDescription().toString().startsWith(start)));}
  void shares()throws Exception{
    Context context=getTargetContext();
    // Voice and video cards take touches themselves; both must still offer the menu.
    ui(()->activity.showChat(omar));shot("17a-voice-video");tap(described("Play clip.mp4"),true);node("Forward");check(true,"a video card opens the menu");back();
    TextView length=(TextView)get(()->text(activity.feed,"0:01"));tap(length,true);node("Reply");check(true,"a voice card opens the menu");choose("Reply");check(get(()->"> عمر الخطيب: Voice message".equals(activity.replies.get(omar))),"replying to a voice message names it");ui(()->{activity.replies.clear();MessageActions.renderReply(activity);});hideKeyboard();
    // Opening a chat that ends in a picture lands at its end even though the picture decodes later.
    ui(()->{engine.deleteMessage(video.from,video.id);activity.thumbnailCache.evictAll();engine.messages.remove(image);engine.messages.add(image);engine.save();activity.showChat(sara);});until(()->!activity.liveThumbnails.isEmpty(),"picture decodes",15);settle();check(get(()->ChatFeed.atBottom(activity)&&activity.jumpLatest.getVisibility()==View.GONE),"a chat ending in a picture opens at its end");
    // Forward and share an image from its menu.
    ui(()->activity.showChat(sara));settle();ui(()->activity.scroll.fullScroll(View.FOCUS_DOWN));tap(described("Open printer.png"),true);choose("Forward");choose("Lina Haddad");
    until(()->{List<PeerEngine.Message> sent=engine.messages(lina);PeerEngine.Message last=sent.get(sent.size()-1);return last.fileName.equals("printer.png")&&last.status.equals("Queued")&&!last.id.equals(image.id)&&engine.hasAttachment(last);},"forward queues a copy for the chosen contact",15);
    MessageActions.cleanShared(context,0);tap(described("Open printer.png"),true);choose("Share");until(()->{File[] copies=new File(context.getCacheDir(),"shared").listFiles();return copies!=null&&copies.length==1&&new File(copies[0],"printer.png").length()==image.fileSize;},"share prepares one readable copy",15);until(()->!activity.hasWindowFocus(),"the system share sheet opens",30);Thread.sleep(5000);shot("17b-share-sheet");
    for(int i=0;i<5&&!get(()->activity.active&&activity.hasWindowFocus());i++){shell("input keyevent 4");settle();}
    File copy=MessageActions.sharedFolder(context,image);check(copy.isDirectory(),"the shared copy belongs to its message");tap(described("Open printer.png"),true);choose("Delete for me");choose("DELETE");until(()->!copy.exists()&&!engine.retained(image),"deleting the message removes the shared copy",15);
    // Two contacts with one name, wherever a recipient is chosen.
    PeerEngine.Peer twin=peer("Sara",true,true);boolean[] cancelled={false};ui(()->MessageActions.chooseConversation(activity,"Who",chosen->{},()->cancelled[0]=true));node("Sara · "+sara.substring(0,8));node("Sara · "+twin.id.substring(0,8));check(true,"contacts with one name can be told apart");shot("17c-same-name");back();check(cancelled[0],"leaving the list is reported");engine.peers.remove(twin.id);
    for(String bad:new String[]{"file:///data/data/"+context.getPackageName()+"/files/state.txt","content://"+context.getPackageName()+".camera/capture/camera-1.jpg","content://0@"+context.getPackageName()+".camera/shared/a/b","http://example.com/a"})check(!ShareReceiver.acceptable(context,Uri.parse(bad)),"refuses "+Uri.parse(bad).getScheme()+" "+Uri.parse(bad).getAuthority());
    check(ShareReceiver.acceptable(context,Uri.parse("content://media/external/images/media/1")),"accepts another app's provider");
    ui(()->activity.showPeople());int before=engine.messages.size();
    shell("am start -a android.intent.action.SEND -t text/plain --es android.intent.extra.TEXT SharedWords -n "+context.getPackageName()+"/net.lanmsg.chat.ShareActivity");settle();node("Send text to");check(true,"a shared text asks for a conversation");choose("Lina Haddad");
    check(get(()->lina.equals(activity.selected)&&activity.composer.getText().toString().equals("SharedWords")),"shared text lands in the composer");check(engine.messages.size()==before,"and nothing is sent");shot("18-shared-text");ui(()->activity.composer.setText(""));
    // A real document from the media provider.
    ContentValues values=new ContentValues();values.put("_display_name","shared-picture.png");values.put("mime_type","image/png");Uri uri=context.getContentResolver().insert(android.provider.MediaStore.Images.Media.EXTERNAL_CONTENT_URI,values);try(OutputStream file=context.getContentResolver().openOutputStream(uri)){file.write(picture(640,360));}
    ui(()->activity.startActivity(new Intent(Intent.ACTION_SEND).setClass(activity,ShareActivity.class).setType("image/png").putExtra(Intent.EXTRA_STREAM,uri).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)));settle();node("Send file to");choose("Sara");
    until(()->sara.equals(activity.selected)&&activity.pendingAttachmentName.equals("shared-picture.png"),"a shared picture becomes the draft attachment",10);check(engine.messages.size()==before,"and is not sent");shot("19-shared-file");ui(()->AttachmentFlow.clearPendingAttachment(activity));context.getContentResolver().delete(uri,null,null);
    // Outgoing copies: readable through the provider, read only, and confined to their folder.
    String id=UUID.randomUUID().toString();File folder=new File(context.getCacheDir(),"shared/"+id);folder.mkdirs();try(FileOutputStream file=new FileOutputStream(new File(folder,"a b.png"))){file.write(5);}
    Uri shared=new Uri.Builder().scheme("content").authority(context.getPackageName()+".camera").appendPath("shared").appendPath(id).appendPath("a b.png").build();
    try(InputStream in=context.getContentResolver().openInputStream(shared)){check(in.read()==5&&"image/png".equals(context.getContentResolver().getType(shared)),"shared copy opens with its type");}
    for(String[] bad:new String[][]{{"w",shared.toString()},{"r","content://"+context.getPackageName()+".camera/shared/"+id+"/..%2F..%2Fpicked.png"},{"r","content://"+context.getPackageName()+".camera/shared/..%2F..%2Ffiles/state.txt"}})try{context.getContentResolver().openFileDescriptor(Uri.parse(bad[1]),bad[0]).close();throw new AssertionError("provider opened "+bad[1]);}catch(FileNotFoundException expected){passed++;}
    MessageActions.cleanShared(context,0);check(!folder.exists(),"shared copies are cleaned");
    // A share waits for a send in progress, gives way to a newer one, and survives a new Activity.
    ui(()->{activity.showPeople();activity.sendBusy=true;ShareReceiver.waiting=new ShareReceiver.Incoming("first words",null);activity.render();});settle();check(get(()->ShareReceiver.waiting!=null&&(activity.sharePicker==null||!activity.sharePicker.isShowing())),"a share waits while a message is being prepared");
    ui(()->{activity.sendBusy=false;activity.render();});node("Send text to");ui(()->{ShareReceiver.waiting=new ShareReceiver.Incoming("second words",null);activity.render();});settle();node("Send text to");
    ActivityMonitor monitor=addMonitor(MainActivity.class.getName(),null,false);ui(()->activity.recreate());activity=(MainActivity)monitor.waitForActivityWithTimeout(20000);removeMonitor(monitor);check(activity!=null,"the screen is created again");
    until(()->activity.engine()!=null&&activity.root!=null,"and loads",60);engine=get(()->activity.engine());node("Send text to");choose("Lina Haddad");
    until(()->lina.equals(activity.selected)&&activity.composer.getText().toString().equals("second words")&&ShareReceiver.waiting==null,"the newest share is offered again and arrives once",10);settle();check(get(()->activity.hasWindowFocus()),"with no other question left open");ui(()->activity.composer.setText(""));
  }

  void network()throws Exception{
    Context context=getTargetContext();File root=new File(context.getCacheDir(),"peer-"+UUID.randomUUID());
    try(PeerEngine peer=new PeerEngine(root,"Loopback",new TestProtector(root))){
      peer.start("127.0.0.2",47092,47091);ui(()->activity.setConnection(true));until(()->"Online".equals(activity.host.state),"goes online",30);
      peer.addAddress("127.0.0.1:43872");engine.addAddress("127.0.0.2:47092");
      until(()->engine.peers.containsKey(peer.id)&&peer.peers.containsKey(engine.id),"devices find each other",20);engine.verify(peer.id,engine.pairingCode(peer.id));peer.verify(engine.id,peer.pairingCode(engine.id));
      ui(()->activity.showChat(peer.id));peer.queue(engine.id,"Question from the other device");until(()->text(activity.feed,"Question from the other device")!=null,"a message arrives in the open chat",20);
      PeerEngine.Message question=engine.messages(peer.id).get(0);ui(()->{activity.replies.put(peer.id,MessageText.quoteLine(engine.displayName(peer.id),question));MessageActions.renderReply(activity);activity.composer.setText("Answer");activity.send.performClick();});
      until(()->peer.messages(engine.id).size()==2,"the reply is delivered",20);check(peer.messages(engine.id).get(1).text.equals("> Loopback: Question from the other device\nAnswer"),"the reply travels as ordinary quoted text");check(get(()->activity.replies.isEmpty()&&activity.composer.length()==0),"the reply is cleared once stored");shot("20-live-reply");
      until(()->engine.messages(peer.id).get(1).status.equals("Seen")||engine.messages(peer.id).get(1).status.equals("Delivered"),"delivery state returns",20);
      File note=new File(context.getCacheDir(),"note.bin");write(note,new byte[]{4,5,6});AttachmentFlow.prepareAttachment(activity,peer.id,"note.bin",Uri.fromFile(note),3,null);settle();ui(()->{activity.replies.put(peer.id,"> Loopback: Question");MessageActions.renderReply(activity);activity.send.performClick();});
      until(()->peer.messages(engine.id).size()==3,"a file without words is delivered",20);check(peer.messages(engine.id).get(2).text.equals("> Loopback: Question")&&get(()->activity.replies.isEmpty()&&text(activity.feed,"> Loopback")==null&&text(activity.feed,"note.bin")!=null),"and takes the quote it answers with it");shot("21-file-reply");note.delete();
      // Muted conversations arrive without a notification.
      NotificationManager notices=context.getSystemService(NotificationManager.class);shell("input keyevent KEYCODE_HOME");settle();int start=messageNotices(notices);
      peer.queue(engine.id,"not muted");until(()->engine.messages(peer.id).size()==4,"arrives in the background",20);Thread.sleep(500);check(messageNotices(notices)==start+1,"a normal conversation notifies");
      ConversationPrefs.set(context,ConversationPrefs.MUTED,peer.id,true);peer.queue(engine.id,"muted");until(()->engine.messages(peer.id).size()==5,"a muted message arrives",20);Thread.sleep(500);int shown=messageNotices(notices),unread=engine.conversationSummaries().get(peer.id).unread;check(shown==start+1,"muted: no notification ("+start+" then "+shown+")");check(unread==2,"muted: still unread ("+unread+")");
    }finally{ui(()->activity.setConnection(false));PeerEngine.deleteRecursively(root);}
  }
  static int messageNotices(NotificationManager manager){int count=0;for(android.service.notification.StatusBarNotification n:manager.getActiveNotifications())if((n.getNotification().flags&Notification.FLAG_GROUP_SUMMARY)==0&&"messages".equals(n.getNotification().getChannelId()))count++;return count;}
  void shell(String command)throws Exception{try(InputStream in=new ParcelFileDescriptor.AutoCloseInputStream(getUiAutomation().executeShellCommand(command))){while(in.read()!=-1){}}}
}
