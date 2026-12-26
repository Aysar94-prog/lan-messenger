package net.lanmsg.chat;

import android.app.AlertDialog;
import android.text.*;
import android.view.*;
import android.widget.*;
import java.util.*;

/** Finds text and file names in the open conversation and opens the chat at the chosen message.
 *  Local only: nothing typed here is stored or sent. */
final class ChatSearch {
  private ChatSearch(){}
  static final int LIMIT=200;
  // A result close to the end opens in the ordinary view; an older one opens a slice around it, so
  // a match thousands of messages back does not draw everything since.
  private static final int CONTEXT=20,NEAR=60;

  static void show(MainActivity activity){
    PeerEngine e=activity.engine();String conversation=activity.selected;if(e==null||conversation==null)return;
    LinearLayout panel=activity.column();panel.setPadding(activity.dp(20),activity.dp(8),activity.dp(20),0);
    EditText query=activity.input("Text or file name",100);query.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);query.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_SEARCH);panel.addView(query);
    TextView note=activity.label("Search this conversation on this device.",13);note.setTextColor(activity.theme.muted);note.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);panel.addView(note);
    ListView list=new ListView(activity);list.setDivider(null);panel.addView(list,new LinearLayout.LayoutParams(-1,activity.dp(340)));
    AlertDialog dialog=new AlertDialog.Builder(activity).setTitle("Search").setView(panel).setNegativeButton("Close",null).create();
    List<PeerEngine.SearchHit> shown=new ArrayList<>();String[] wanted={""};int[] turn={0};
    BaseAdapter adapter=new BaseAdapter(){
      public int getCount(){return shown.size();}public Object getItem(int at){return shown.get(at);}public long getItemId(int at){return at;}
      public View getView(int at,View reuse,ViewGroup parent){return row(activity,e,shown.get(at).message,wanted[0]);}
    };
    list.setAdapter(adapter);
    Runnable[] search={null};search[0]=()->{
      String text=query.getText().toString().trim();int mine=++turn[0];
      if(text.isEmpty()){shown.clear();adapter.notifyDataSetChanged();note.setText("Search this conversation on this device.");return;}
      new Thread(()->{List<PeerEngine.SearchHit> hits=e.search(conversation,text,LIMIT);activity.ui.post(()->{
        if(mine!=turn[0]||!dialog.isShowing())return;
        shown.clear();shown.addAll(hits);wanted[0]=PeerEngine.foldSearch(text);adapter.notifyDataSetChanged();list.setSelection(0);
        note.setText(hits.isEmpty()?"No messages found.":hits.size()==LIMIT?"The "+LIMIT+" most recent matches":hits.size()==1?"1 message":hits.size()+" messages");
      });},"lan-search").start();
    };
    query.addTextChangedListener(new TextWatcher(){
      @Override public void beforeTextChanged(CharSequence s,int start,int count,int after){}
      @Override public void onTextChanged(CharSequence s,int start,int before,int count){}
      @Override public void afterTextChanged(Editable s){activity.ui.removeCallbacks(search[0]);activity.ui.postDelayed(search[0],180);}
    });
    list.setOnItemClickListener((parent,view,at,id)->{PeerEngine.SearchHit hit=shown.get(at);dialog.dismiss();if(conversation.equals(activity.selected))open(activity,hit);});
    dialog.setOnDismissListener(d->activity.ui.removeCallbacks(search[0]));
    if(dialog.getWindow()!=null)dialog.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_STATE_VISIBLE|WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
    dialog.show();query.requestFocus();
  }
  static void open(MainActivity activity,PeerEngine.SearchHit hit){
    PeerEngine e=activity.engine();if(e==null||activity.selected==null)return;
    // Messages may have come or gone since the search ran, so the place is looked up again, together
    // with the total it belongs to: the next render must not count the same arrivals once more.
    int fromEnd,total;synchronized(e){fromEnd=e.fromEnd(activity.selected,hit.message.from,hit.message.id);total=e.recentMessages(activity.selected,0).totalCount;}
    if(fromEnd==0){Toast.makeText(activity,"This message is no longer on this device.",Toast.LENGTH_LONG).show();return;}
    if(activity.lastTotal>=0&&total>activity.lastTotal)activity.unseenBelow+=total-activity.lastTotal;activity.lastTotal=total;
    int visible=activity.visibleMessageCounts.getOrDefault(activity.selected,10);
    if(fromEnd<=NEAR){activity.skipNewest=0;activity.visibleMessageCounts.put(activity.selected,Math.max(Math.min(visible,NEAR+CONTEXT),fromEnd+CONTEXT/2));}
    else{activity.skipNewest=fromEnd-CONTEXT;activity.visibleMessageCounts.put(activity.selected,fromEnd+CONTEXT/2);}
    activity.focusMessage=hit.message.from+"/"+hit.message.id;activity.lastSignature="";activity.render();
  }
  private static View row(MainActivity activity,PeerEngine e,PeerEngine.Message m,String wanted){
    LinearLayout row=activity.column();row.setPadding(0,activity.dp(8),0,activity.dp(8));
    TextView who=activity.label((m.from.equals(e.id)?"You":e.displayName(m.from))+"  ·  "+MessageText.listTime(m.time,System.currentTimeMillis())+(MessageText.day(m.time)==MessageText.day(System.currentTimeMillis())?"":" "+MessageText.time(m.time)),12);who.setTextColor(activity.theme.muted);who.setPadding(0,0,0,activity.dp(2));row.addView(who);
    TextView text=activity.label(snippet(m,wanted),15);text.setPadding(0,0,0,0);text.setMaxLines(2);text.setEllipsize(TextUtils.TruncateAt.END);text.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);row.addView(text);
    return row;
  }
  /** Starts near the match, so a hit deep inside a long message is visible in the list. */
  static String snippet(PeerEngine.Message m,String wanted){
    // A reply shows its own words when they match, otherwise the quoted line that did.
    String[] parts=MessageText.splitQuote(m);String text=MessageText.oneLine(parts[1]);int at=PeerEngine.foldSearch(text).indexOf(wanted);
    if(at<0&&!parts[0].isEmpty()){String quoted=MessageText.oneLine(parts[0]);int inside=PeerEngine.foldSearch(quoted).indexOf(wanted);if(inside>=0){text="↩ "+quoted;at=inside+2;}}
    if(at<0&&!m.fileName.isEmpty())return MessageText.excerpt(m)+(text.isEmpty()?"":"  ·  "+MessageText.cut(text,80));
    if(at<=40)return MessageText.cut(text,200);
    int from=text.lastIndexOf(' ',at-20);if(from<at-40)from=at-20;if(Character.isLowSurrogate(text.charAt(from)))from--;
    return "…"+MessageText.cut(text.substring(from).trim(),200);
  }
}
