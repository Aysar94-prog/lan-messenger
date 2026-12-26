package net.lanmsg.chat;

import android.content.*;
import android.net.Uri;
import android.widget.Toast;

/** Text or one file shared from another app. Everything in the incoming intent is untrusted: the
 *  user picks the conversation, the content only ever lands in the composer, and sending stays a
 *  separate tap. */
final class ShareReceiver {
  private ShareReceiver(){}
  static final class Incoming {final String text;final Uri file;Incoming(String text,Uri file){this.text=text;this.file=file;}}
  // Held in memory between ShareActivity and MainActivity, so no other app can inject one through
  // MainActivity's own intent. Kept until a conversation is chosen or the choice is cancelled, so an
  // Activity that the system recreates meanwhile offers it again.
  static volatile Incoming waiting;

  /** Only another app's content provider. A file:// path or one of this app's own addresses could
   *  make it read its private data on the sender's behalf. */
  static boolean acceptable(Context context,Uri uri){
    if(uri==null||!"content".equals(uri.getScheme())||uri.getAuthority()==null)return false;
    String authority=uri.getAuthority();authority=authority.substring(authority.lastIndexOf('@')+1);String own=context.getPackageName();
    if(authority.isEmpty()||authority.equalsIgnoreCase(own)||authority.toLowerCase(java.util.Locale.ROOT).startsWith(own.toLowerCase(java.util.Locale.ROOT)+"."))return false;
    android.content.pm.ProviderInfo provider=context.getPackageManager().resolveContentProvider(authority,0);return provider==null||!own.equals(provider.packageName);
  }
  static String receive(android.app.Activity from,Intent intent){
    if(intent==null||!Intent.ACTION_SEND.equals(intent.getAction()))return "This cannot be shared to LAN Messenger.";
    CharSequence shared=null;Uri file=null;
    try{shared=intent.getCharSequenceExtra(Intent.EXTRA_TEXT);Object stream=intent.getParcelableExtra(Intent.EXTRA_STREAM);if(stream instanceof Uri)file=(Uri)stream;else if(stream!=null)return "This file cannot be shared to LAN Messenger.";}
    catch(RuntimeException malformed){return "This cannot be shared to LAN Messenger.";}
    if(file!=null&&!acceptable(from,file))return "This file cannot be shared to LAN Messenger.";
    String text=shared==null?"":shared.toString().trim();if(text.isEmpty()&&file==null)return "There is nothing to share.";
    // Checked here rather than cut: a silently shortened message would look complete.
    if(text.length()>MessageText.MAX_LENGTH)return "This text is too long. Messages hold up to "+MessageText.MAX_LENGTH+" characters.";
    Intent open=new Intent(from,MainActivity.class).setAction("SHARE").addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP);
    // Passes on the sender's temporary read access, which would otherwise end with ShareActivity.
    if(file!=null){open.setClipData(ClipData.newRawUri("Shared file",file));open.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);}
    waiting=new Incoming(text,file);
    try{from.startActivity(open);return null;}
    catch(SecurityException denied){waiting=null;return "The other app did not allow access to this file.";}
  }

  /** Called from render() once the messages are loaded and the Activity is in front. */
  static void offer(MainActivity activity){
    // A send still being prepared empties the message box when it ends, so the share waits for it.
    Incoming incoming=waiting;if(incoming==null||!activity.active||activity.engine()==null||activity.sendBusy)return;
    if(activity.sharePicker!=null&&activity.sharePicker.isShowing()){if(activity.sharePickerFor==incoming)return;activity.sharePicker.dismiss();}
    Runnable done=()->{if(waiting==incoming)waiting=null;};activity.sharePickerFor=incoming;
    activity.sharePicker=MessageActions.chooseConversation(activity,incoming.file==null?"Send text to":"Send file to",target->{
      if(activity.sendBusy)return;done.run();
      if(!target.equals(activity.selected))activity.showChat(target);
      // The file first: it takes the place of an unsent one before the words that belong to it arrive.
      if(incoming.file!=null)AttachmentFlow.choose(activity,target,incoming.file,false);
      if(!incoming.text.isEmpty())addText(activity,incoming.text);
    },done);
    if(activity.sharePicker==null)done.run();
  }
  private static void addText(MainActivity activity,String text){
    String draft=activity.composer.getText().toString();String combined=draft.trim().isEmpty()?text:draft+"\n"+text;
    if(combined.length()>MessageText.MAX_LENGTH){Toast.makeText(activity,"This text does not fit with the draft already here. Send or clear the draft first.",Toast.LENGTH_LONG).show();return;}
    activity.composer.setText(combined);activity.composer.setSelection(activity.composer.length());activity.composer.requestFocus();
  }
}
