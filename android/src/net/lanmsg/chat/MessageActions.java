package net.lanmsg.chat;

import android.app.AlertDialog;
import android.content.*;
import android.net.Uri;
import android.os.Build;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.util.*;
import java.util.function.Consumer;

/** What can be done with one message: reply, copy, forward, share, save, delete for me. Reached by
 *  long-pressing a bubble, from its "⋯" button, and from the text-selection toolbar, so the message
 *  text itself keeps the platform's own selection. */
final class MessageActions {
  private MessageActions(){}
  private static final int SELECTION_ITEM=0x4C4D;

  static void attach(MainActivity activity,View view,PeerEngine.Message m){view.setOnLongClickListener(v->{menu(activity,v,m);return true;});}
  static ActionMode.Callback selection(MainActivity activity,View anchor,PeerEngine.Message m){
    return new ActionMode.Callback(){
      @Override public boolean onCreateActionMode(ActionMode mode,Menu menu){menu.add(Menu.NONE,SELECTION_ITEM,Menu.NONE,"Message…");return true;}
      @Override public boolean onPrepareActionMode(ActionMode mode,Menu menu){return false;}
      @Override public boolean onActionItemClicked(ActionMode mode,MenuItem item){if(item.getItemId()!=SELECTION_ITEM)return false;mode.finish();menu(activity,anchor,m);return true;}
      @Override public void onDestroyActionMode(ActionMode mode){}
    };
  }
  static void menu(MainActivity activity,View anchor,PeerEngine.Message m){
    PeerEngine e=activity.engine();if(e==null||activity.selected==null)return;
    boolean call=!MessageForward.allowed(m),file=!m.fileName.isEmpty(),local=file&&!call&&e.hasAttachment(m);String words=MessageText.splitQuote(m)[1];
    PopupMenu popup=new PopupMenu(activity,anchor,Gravity.START);Menu items=popup.getMenu();
    if(!call){
      items.add("Reply");
      if(!words.isEmpty())items.add("Copy");else items.add("Copy file name");
      if(!file||local)items.add("Forward");
      if(!file||local)items.add("Share");
      if(local)items.add("Save");
    }
    if(!file&&m.from.equals(e.id)&&m.status.startsWith("Queued"))items.add("Take back to edit");
    items.add("Delete for me");
    popup.setOnMenuItemClickListener(item->{
      String title=item.getTitle().toString();
      if(title.equals("Reply"))reply(activity,e,m);
      else if(title.equals("Copy"))copy(activity,words);
      else if(title.equals("Copy file name"))copy(activity,m.fileName);
      else if(title.equals("Forward"))forward(activity,e,m);
      else if(title.equals("Share"))share(activity,e,m);
      else if(title.equals("Save"))AttachmentFlow.exportFile(activity,m);
      else if(title.equals("Take back to edit"))takeBack(activity,e,m);
      else if(title.equals("Delete for me"))confirmDelete(activity,e,m,call);
      return true;
    });
    popup.show();
  }

  private static void reply(MainActivity activity,PeerEngine e,PeerEngine.Message m){
    if(activity.selected==null||activity.composer==null)return;
    activity.replies.put(activity.selected,MessageText.quoteLine(m.from.equals(e.id)?e.name:e.displayName(m.from),m));renderReply(activity);
    activity.composer.requestFocus();
    android.view.inputmethod.InputMethodManager keyboard=activity.getSystemService(android.view.inputmethod.InputMethodManager.class);if(keyboard!=null)keyboard.showSoftInput(activity.composer,0);
  }
  static void renderReply(MainActivity activity){
    if(activity.replyBar==null)return;activity.replyBar.removeAllViews();
    String quote=activity.selected==null?null:activity.replies.get(activity.selected);activity.replyBar.setVisibility(quote==null?View.GONE:View.VISIBLE);if(quote==null)return;
    TextView text=MessageBody.quote(activity,quote.substring(2),0);text.setMaxLines(2);text.setContentDescription("Replying to "+quote.substring(2));
    activity.replyBar.addView(text,new LinearLayout.LayoutParams(0,-2,1));
    Button cancel=activity.composeIcon("✕","Cancel reply");cancel.setTextSize(15);String target=activity.selected;cancel.setOnClickListener(v->{activity.replies.remove(target);renderReply(activity);});
    LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(activity.dp(40),activity.dp(40));params.setMargins(activity.dp(8),0,0,0);activity.replyBar.addView(cancel,params);
  }

  private static void copy(MainActivity activity,String text){
    try{activity.getSystemService(ClipboardManager.class).setPrimaryClip(ClipData.newPlainText("Message",text));
      // Android 13 and later show their own confirmation.
      if(Build.VERSION.SDK_INT<33)Toast.makeText(activity,"Copied",Toast.LENGTH_SHORT).show();
    }catch(Exception error){activity.problem(error);}
  }

  /** Verified contacts and groups that can still receive, pinned and most recent first. Returns the
   *  dialog, or null when there is nobody to choose. */
  static AlertDialog chooseConversation(MainActivity activity,String title,Consumer<String> chosen,Runnable cancelled){
    PeerEngine e=activity.engine();if(e==null)return null;
    Map<String,PeerEngine.ConversationSummary> summaries=e.conversationSummaries();Set<String> pinned=ConversationPrefs.read(activity,ConversationPrefs.PINNED);
    List<String[]> targets=new ArrayList<>();
    for(PeerEngine.Peer p:e.peers())if(p.trusted())targets.add(new String[]{p.id,WaitingMessages.distinctName(e,p.id)});
    for(PeerEngine.Group g:e.groups())if(g.members.length>1&&!e.pendingOwnershipHandoff(g.id))targets.add(new String[]{g.id,WaitingMessages.distinctName(e,g.id)+"  ·  Group"});
    if(targets.isEmpty()){Toast.makeText(activity,"Verify a contact first.",Toast.LENGTH_LONG).show();return null;}
    targets.sort((a,b)->{int byPin=Boolean.compare(pinned.contains(b[0]),pinned.contains(a[0]));if(byPin!=0)return byPin;
      PeerEngine.ConversationSummary x=summaries.get(a[0]),y=summaries.get(b[0]);int byTime=Long.compare(y==null?0:y.lastActivity,x==null?0:x.lastActivity);return byTime!=0?byTime:a[1].compareToIgnoreCase(b[1]);});
    String[] names=new String[targets.size()];for(int i=0;i<names.length;i++)names[i]=targets.get(i)[1];
    return new AlertDialog.Builder(activity).setTitle(title).setItems(names,(dialog,which)->chosen.accept(targets.get(which)[0])).setNegativeButton("Cancel",(dialog,which)->cancelled.run()).setOnCancelListener(dialog->cancelled.run()).show();
  }
  private static void forward(MainActivity activity,PeerEngine e,PeerEngine.Message m){
    chooseConversation(activity,"Forward to",target->new Thread(()->{
      try{MessageForward.send(e,m,target);activity.ui.post(()->{if(activity.isDestroyed())return;Toast.makeText(activity,"Forwarded to "+WaitingMessages.distinctName(e,target),Toast.LENGTH_SHORT).show();activity.lastSignature="";activity.render();});e.flush();}
      catch(Exception error){activity.ui.post(()->{if(!activity.isDestroyed())activity.problem(error);});}
    },"lan-forward").start(),()->{});
  }

  private static File shareRoot(Context context){return new File(context.getCacheDir(),"shared");}
  /** Always the same folder for one message, so deleting the message can find its copy again. */
  static File sharedFolder(Context context,PeerEngine.Message m){return new File(shareRoot(context),UUID.nameUUIDFromBytes((m.from+"/"+m.id).getBytes(java.nio.charset.StandardCharsets.UTF_8)).toString());}
  /** Copies handed to other apps are readable outside this app's encrypted store, so they are
   *  short-lived: removed with their message, and on the next start and before each new share once
   *  an hour old. */
  static void cleanShared(Context context,long olderThanMs){
    File[] old=shareRoot(context).listFiles();long now=System.currentTimeMillis();if(old!=null)for(File folder:old)if(now-folder.lastModified()>=olderThanMs)PeerEngine.deleteRecursively(folder);
  }
  private static void share(MainActivity activity,PeerEngine e,PeerEngine.Message m){
    if(m.fileName.isEmpty()){send(activity,new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT,MessageText.splitQuote(m)[1]));return;}
    if(m.fileSize>PeerEngine.MAX_FILE_SIZE){Toast.makeText(activity,"This file is too large to share. Use Save instead.",Toast.LENGTH_LONG).show();return;}
    new Thread(()->{
      File folder=sharedFolder(activity,m),part=null;
      try{
        cleanShared(activity,3600_000);if(!folder.isDirectory()&&!folder.mkdirs())throw new IOException("Cannot prepare this file");
        // An app that received this file before may still be reading it, so it is replaced in one step.
        File copy=new File(folder,PeerEngine.safeFileName(m.fileName));part=File.createTempFile("copy-",".part",folder);
        try(OutputStream out=new FileOutputStream(part)){e.readAttachmentStream(m,out,null);}
        if(!part.renameTo(copy))throw new IOException("Cannot prepare this file");folder.setLastModified(System.currentTimeMillis());
        // Deleted meanwhile: the cleanup may have run before this copy was there.
        if(!e.retained(m)){PeerEngine.deleteRecursively(folder);throw new IOException("This message was deleted.");}
        Uri uri=new Uri.Builder().scheme("content").authority(activity.getPackageName()+".camera").appendPath("shared").appendPath(folder.getName()).appendPath(copy.getName()).build();
        Intent intent=new Intent(Intent.ACTION_SEND).setType(CameraAttachmentProvider.typeOf(copy.getName())).putExtra(Intent.EXTRA_STREAM,uri).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        intent.setClipData(ClipData.newRawUri(copy.getName(),uri));activity.ui.post(()->{if(!activity.isDestroyed())send(activity,intent);});
      }catch(Exception error){if(part!=null)part.delete();folder.delete();activity.ui.post(()->{if(!activity.isDestroyed())activity.problem(error);});}
    },"lan-share").start();
  }
  private static void send(MainActivity activity,Intent intent){try{activity.startActivity(Intent.createChooser(intent,"Share"));}catch(Exception error){activity.problem(error);}}

  private static void takeBack(MainActivity activity,PeerEngine e,PeerEngine.Message m){
    WaitingMessages.Item item=WaitingMessages.find(e,m.id);if(item==null){activity.lastSignature="";activity.render();return;}
    if(item.reached==0&&!item.unconfirmed&&!item.earlier){WaitingUi.takeBack(activity,e,item,null);return;}
    new AlertDialog.Builder(activity).setTitle("Take back this message?").setMessage(item.consequence()).setNegativeButton("Cancel",null).setPositiveButton("Take back",(dialog,which)->WaitingUi.takeBack(activity,e,item,null)).show();
  }
  private static void confirmDelete(MainActivity activity,PeerEngine e,PeerEngine.Message m,boolean call){
    WaitingMessages.Item waiting=m.from.equals(e.id)?WaitingMessages.find(e,m.id):null;
    String detail=waiting!=null?waiting.consequence()+(e.savedDestination(m).isEmpty()?"":" The file you saved stays where it is."):call?"This removes the entry from this device only."
      :"This removes the message from this device only. Other devices keep their copies."+(e.savedDestination(m).isEmpty()?"":" The file you saved stays where it is.");
    new AlertDialog.Builder(activity).setTitle("Delete for me?").setMessage(detail).setNegativeButton("Cancel",null).setPositiveButton("Delete",(dialog,which)->{
      // Taking back a message that is still waiting refuses while it is on its way out.
      if(waiting!=null&&WaitingMessages.find(e,m.id)!=null){WaitingUi.cancel(activity,e,Collections.singletonList(waiting),null);return;}
      if(("msg:"+m.from+"/"+m.id).equals(activity.activePlayerKey))VoicePlayback.stopActivePlayer(activity);
      new Thread(()->{
        Exception failure=null;try{e.deleteMessage(m.from,m.id);}catch(Exception error){failure=error;}
        // The engine reports a failure either before anything changed or after the message is gone.
        boolean gone=!e.retained(m);if(gone)MediaCard.forgetFiles(activity,m);final Exception problem=failure;
        activity.ui.post(()->{if(activity.isDestroyed())return;if(gone)MediaCard.forgetThumbnails(activity,m);if(problem!=null)activity.problem(problem);activity.lastSignature="";activity.render();});
      },"lan-delete-message").start();
    }).show();
  }
}
