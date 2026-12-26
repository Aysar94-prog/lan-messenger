package net.lanmsg.chat;

import android.app.AlertDialog;
import android.graphics.Typeface;
import android.text.*;
import android.text.style.*;
import android.view.*;
import android.widget.*;
import java.util.*;

/** The list of messages that somebody has not received yet, across every conversation, with the
 *  person each one waits for and the ways to take it back. Opened from "N queued" on the people
 *  screen and from the side menu. */
final class WaitingUi {
  private WaitingUi(){}

  /** Marks the count in the status line as something to tap, only while there is something behind it. */
  static void status(MainActivity activity,TextView line,String before,int count,String after){
    String words=count+" queued";SpannableStringBuilder text=new SpannableStringBuilder(before).append(words).append(after);
    if(count>0){int from=before.length(),to=from+words.length();text.setSpan(new UnderlineSpan(),from,to,0);text.setSpan(new ForegroundColorSpan(activity.theme.accent),from,to,0);}
    line.setText(text);
    if(count>0)line.setOnClickListener(v->show(activity));else{line.setOnClickListener(null);line.setClickable(false);}
  }

  static void show(MainActivity activity){
    PeerEngine e=activity.engine();if(e==null)return;
    LinearLayout panel=activity.column();panel.setPadding(activity.dp(20),activity.dp(4),activity.dp(20),0);
    TextView note=activity.label("",13);note.setTextColor(activity.theme.muted);panel.addView(note);
    ListView list=new ListView(activity);list.setDivider(null);panel.addView(list,new LinearLayout.LayoutParams(-1,activity.dp(380)));
    AlertDialog dialog=new AlertDialog.Builder(activity).setTitle("Queued messages").setView(panel).setNegativeButton("Close",null).setNeutralButton("Delete all",null).create();
    List<WaitingMessages.Item> shown=new ArrayList<>();String[] signature={"\0"};
    BaseAdapter adapter=new BaseAdapter(){
      public int getCount(){return shown.size();}public Object getItem(int at){return shown.get(at);}public long getItemId(int at){return at;}
      public View getView(int at,View reuse,ViewGroup parent){return row(activity,shown.get(at));}
    };
    list.setAdapter(adapter);
    Runnable[] refresh={null};refresh[0]=()->{
      activity.ui.removeCallbacks(refresh[0]);if(!dialog.isShowing()||activity.isDestroyed())return;
      List<WaitingMessages.Item> items=WaitingMessages.list(e);StringBuilder now=new StringBuilder();for(WaitingMessages.Item item:items)now.append(item.message.id).append(item.name).append(item.detail()).append(item.consequence()).append('\n');
      if(!now.toString().equals(signature[0])){
        signature[0]=now.toString();shown.clear();shown.addAll(items);adapter.notifyDataSetChanged();
        note.setText(items.isEmpty()?"Nothing is waiting. Everything you sent has been received.":"Saved on this phone and sent when both devices are connected. They wait until you remove them; group messages are dropped after 7 days. Tap one to take it back or delete it.");
        Button all=dialog.getButton(AlertDialog.BUTTON_NEUTRAL);if(all!=null)all.setEnabled(!items.isEmpty());
      }
      activity.ui.postDelayed(refresh[0],1000);
    };
    list.setOnItemClickListener((parent,view,at,id)->{if(at<shown.size())choose(activity,e,shown.get(at),dialog,refresh[0]);});
    dialog.setOnDismissListener(d->activity.ui.removeCallbacks(refresh[0]));
    dialog.show();refresh[0].run();
    // Set after show(), so that it asks first instead of closing the list.
    dialog.getButton(AlertDialog.BUTTON_NEUTRAL).setOnClickListener(v->{
      List<WaitingMessages.Item> items=new ArrayList<>(shown);if(items.isEmpty())return;int partly=0;List<String> ids=new ArrayList<>();for(WaitingMessages.Item item:items){ids.add(item.message.id);if(item.reached>0||item.unconfirmed||item.earlier)partly++;}
      String text=(items.size()==1?"The message will not be sent any more.":"All "+items.size()+" messages in this list will not be sent any more.")+(partly>0?"\n\n"+partly+" of them may already have reached somebody. Those copies stay, and group members can still pass theirs on.":"");
      new AlertDialog.Builder(activity).setTitle("Delete all queued messages?").setMessage(text).setNegativeButton("Cancel",null).setPositiveButton("Delete",(d,which)->cancel(activity,e,items,refresh[0])).show();
    });
  }
  private static View row(MainActivity activity,WaitingMessages.Item item){
    LinearLayout row=activity.column();row.setPadding(0,activity.dp(9),0,activity.dp(9));
    LinearLayout top=new LinearLayout(activity);TextView name=line(activity,"To "+item.name,16,activity.theme.ink);name.setTypeface(null,Typeface.BOLD);top.addView(name,new LinearLayout.LayoutParams(0,-2,1));
    TextView time=line(activity,MessageText.listTime(item.message.time,System.currentTimeMillis()),12,activity.theme.muted);time.setPadding(activity.dp(8),0,0,0);top.addView(time);row.addView(top);
    TextView words=line(activity,excerpt(item),15,activity.theme.ink);words.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);words.setPadding(0,activity.dp(2),0,activity.dp(2));row.addView(words,new LinearLayout.LayoutParams(-1,-2));
    TextView detail=line(activity,item.detail(),13,item.attention()?activity.theme.danger:activity.theme.muted);detail.setSingleLine(false);detail.setMaxLines(2);row.addView(detail);
    return row;
  }
  private static TextView line(MainActivity activity,String text,int size,int color){TextView t=activity.label(text,size);t.setTextColor(color);t.setPadding(0,0,0,0);t.setSingleLine(true);t.setEllipsize(TextUtils.TruncateAt.END);return t;}
  private static String excerpt(WaitingMessages.Item item){String words=MessageText.excerpt(item.message);return item.message.fileName.isEmpty()||VoiceMarker.tryParse(item.message.fileName)!=null?words:"File · "+words;}

  private static boolean known(PeerEngine e,String conversation){synchronized(e){return e.peers.containsKey(conversation)||e.groups.containsKey(conversation);}}
  private static void choose(MainActivity activity,PeerEngine e,WaitingMessages.Item item,AlertDialog list,Runnable refresh){
    boolean known=known(e,item.conversation);
    AlertDialog.Builder options=new AlertDialog.Builder(activity).setTitle("To "+item.name).setMessage("“"+excerpt(item)+"”\n\n"+item.detail()+".\n\nIf you remove it: "+item.consequence())
      .setNegativeButton("Delete",(d,which)->cancel(activity,e,Collections.singletonList(item),refresh));
    if(known&&item.canEdit())options.setPositiveButton("Take back to edit",(d,which)->takeBack(activity,e,item,list));
    if(known)options.setNeutralButton("Open chat",(d,which)->{list.dismiss();if(!item.conversation.equals(activity.selected))activity.showChat(item.conversation);});
    options.show();
  }

  /** Words taken back from the queue, by conversation, as quote and text. The message they came from
   *  is already gone, so they stay here until a message box has them, even in a new Activity. */
  static final Map<String,String[]> recovered=new java.util.concurrent.ConcurrentHashMap<>();
  /** Puts recovered words into the open chat. */
  static void restore(MainActivity activity){
    String chat=activity.selected;String[] back=chat==null||activity.composer==null||activity.sendBusy?null:recovered.get(chat);if(back==null)return;
    String started=activity.composer.getText().toString();boolean empty=started.trim().isEmpty();
    // Checked again here: a file or a reply may have arrived since the message was taken back.
    if(activity.pendingAttachmentUri!=null||activity.preparingAttachment||activity.replies.containsKey(chat)||!empty&&started.length()+back[1].length()+back[0].length()+4>MessageText.MAX_LENGTH){Toast.makeText(activity,"The message you took back is kept. Send or clear what is in the message box, then open this chat again.",Toast.LENGTH_LONG).show();return;}
    recovered.remove(chat);activity.composer.setText(empty?back[1]:started+"\n"+back[1]);activity.composer.setSelection(activity.composer.length());
    if(!back[0].isEmpty()){activity.replies.put(chat,"> "+back[0]);MessageActions.renderReply(activity);}
    activity.composer.requestFocus();
  }
  private static void keep(String conversation,String[] back){recovered.merge(conversation,back,(old,more)->new String[]{old[0].isEmpty()?more[0]:old[0],old[1]+"\n"+more[1]});}
  /** Why the message box cannot take this message now, or null. A send that is still being prepared
   *  clears the box when it ends, and an unsent file or reply would end up attached to these words. */
  static String problem(MainActivity activity,WaitingMessages.Item item){
    if(activity.sendBusy)return "Another message is still being prepared. Try again when it is done.";
    if(recovered.containsKey(item.conversation))return "A message you took back is still waiting for this chat. Open the chat first.";
    if(activity.pendingAttachmentUri!=null||activity.preparingAttachment)return "There is an unsent file in the message box. Send or remove it first.";
    if(activity.replies.containsKey(item.conversation))return "There is an unsent reply in that chat. Send or cancel it first.";
    String[] parts=MessageText.splitQuote(item.message.text);
    String draft=activity.composer!=null&&item.conversation.equals(activity.selected)?activity.composer.getText().toString():activity.drafts.get(item.conversation);
    return draft!=null&&!draft.trim().isEmpty()&&draft.length()+parts[1].trim().length()+parts[0].length()+4>MessageText.MAX_LENGTH?"The text you already started in this chat and this message are too long together. Send or clear that text first.":null;
  }
  /** Stops the send first: only a message that is really taken back returns to the message box. */
  static void takeBack(MainActivity activity,PeerEngine e,WaitingMessages.Item item,AlertDialog list){
    String no=problem(activity,item);if(no!=null){Toast.makeText(activity,no,Toast.LENGTH_LONG).show();return;}
    // Nothing else may be sent or typed until the words are back.
    activity.sendBusy=true;if(activity.send!=null)activity.send.setEnabled(false);if(activity.composer!=null)activity.composer.setEnabled(false);
    remove(activity,e,Collections.singletonList(item),true,problem->{
      if(problem!=null)Toast.makeText(activity,problem,Toast.LENGTH_LONG).show();
      if(!recovered.containsKey(item.conversation))return;
      if(list!=null)list.dismiss();if(item.conversation.equals(activity.selected))restore(activity);else activity.showChat(item.conversation);
    });
  }
  static void cancel(MainActivity activity,PeerEngine e,List<WaitingMessages.Item> items,Runnable after){
    remove(activity,e,items,false,problem->{if(problem!=null)Toast.makeText(activity,problem,Toast.LENGTH_LONG).show();if(after!=null)after.run();});
  }
  /** Removes off the screen's thread, then reports on it: null, or what could not be removed. */
  private static void remove(MainActivity activity,PeerEngine e,List<WaitingMessages.Item> items,boolean takeBack,java.util.function.Consumer<String> done){
    for(WaitingMessages.Item item:items)if(("msg:"+e.id+"/"+item.message.id).equals(activity.activePlayerKey))VoicePlayback.stopActivePlayer(activity);
    new Thread(()->{
      int left=0;String problem=null,warning=null;List<PeerEngine.Message> gone=new ArrayList<>();
      for(WaitingMessages.Item item:items){
        try{
          String note=WaitingMessages.cancel(e,item.message.id);if(note!=null)warning=note;
          if(takeBack){String[] parts=MessageText.splitQuote(item.message.text);keep(item.conversation,new String[]{parts[0],parts[1].trim()});}
        }catch(Exception error){left++;problem=error.getMessage()==null?"Operation failed":error.getMessage();}
        if(!e.retained(item.message)){gone.add(item.message);MediaCard.forgetFiles(activity,item.message);}
      }
      String result=left==0?warning:items.size()==1?problem:left+" of "+items.size()+" messages were not removed. "+problem;
      activity.ui.post(()->{if(activity.isDestroyed())return;if(takeBack){activity.sendBusy=false;if(activity.send!=null)activity.send.setEnabled(true);if(activity.composer!=null)activity.composer.setEnabled(true);activity.refreshSendIcon();}for(PeerEngine.Message m:gone)MediaCard.forgetThumbnails(activity,m);activity.lastSignature="";activity.render();done.accept(result);});
    },"lan-cancel-queued").start();
  }
}
