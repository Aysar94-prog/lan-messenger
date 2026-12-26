package net.lanmsg.chat;

import android.graphics.Bitmap;
import android.graphics.Typeface;
import android.view.*;
import android.widget.*;
import java.util.List;

/** Draws the open conversation: day separators, bubbles, call-history pills, and the button that
 *  returns to the newest message. */
final class ChatFeed {
  private ChatFeed(){}
  private static final long GROUP_GAP_MS=5*60_000;
  static final int FIRST_PAGE=10,NEWER_STEP=40;

  /** The scrolling feed with the jump button floating over its corner. */
  static View build(MainActivity activity){
    activity.scroll=new ScrollView(activity);activity.scroll.setFillViewport(true);activity.scroll.setBackgroundColor(activity.theme.chat);
    activity.feed=activity.column();activity.feed.setPadding(activity.dp(6),activity.dp(6),activity.dp(6),activity.dp(6));activity.scroll.addView(activity.feed);
    FrameLayout area=new FrameLayout(activity);area.addView(activity.scroll,new FrameLayout.LayoutParams(-1,-1));
    Button jump=new Button(activity);jump.setAllCaps(false);jump.setTextSize(15);jump.setTypeface(null,Typeface.BOLD);jump.setTextColor(activity.theme.accent);jump.setPadding(activity.dp(14),0,activity.dp(14),0);jump.setMinWidth(activity.dp(44));jump.setMinimumWidth(activity.dp(44));
    jump.setBackground(activity.ripple(activity.pillBg(activity.theme.dark?activity.theme.pill:activity.theme.surface)));jump.setVisibility(View.GONE);jump.setOnClickListener(v->jumpToLatest(activity));
    FrameLayout.LayoutParams params=new FrameLayout.LayoutParams(-2,activity.dp(44),Gravity.BOTTOM|Gravity.RIGHT);params.setMargins(0,0,activity.dp(12),activity.dp(12));area.addView(jump,params);
    activity.jumpLatest=jump;if(!activity.selected.equals(activity.feedConversation))activity.unseenBelow=0;activity.feedConversation=activity.selected;activity.lastTotal=-1;activity.stickToEnd=false;
    activity.scroll.setOnScrollChangeListener((View.OnScrollChangeListener)(view,x,y,oldX,oldY)->{
      updateJump(activity);
      if(!activity.loadingEarlier&&y<=activity.dp(24)&&oldY>y)loadEarlier(activity);
    });
    return area;
  }
  /** At once, not with fullScroll: that one glides, and a picture that finishes loading on the way
   *  would find the chat away from its end and leave it there. */
  static void toEnd(MainActivity activity){activity.scroll.scrollTo(0,activity.feed.getHeight());}
  static boolean atBottom(MainActivity activity){return activity.skipNewest==0&&activity.feed.getHeight()-activity.scroll.getScrollY()-activity.scroll.getHeight()<activity.dp(120);}
  static void updateJump(MainActivity activity){
    if(activity.jumpLatest==null||activity.feed==null)return;boolean bottom=atBottom(activity);if(bottom&&activity.unseenBelow>0){activity.unseenBelow=0;activity.markRead();}
    activity.jumpLatest.setVisibility(bottom?View.GONE:View.VISIBLE);int count=activity.unseenBelow;
    activity.jumpLatest.setText(count>0?"↓  "+(count>99?"99+":count):"↓");activity.jumpLatest.setContentDescription(count>0?"Go to the newest message, "+count+" new":"Go to the newest message");
  }
  static void jumpToLatest(MainActivity activity){
    if(activity.selected==null)return;
    activity.unseenBelow=0;activity.leaveHistory();activity.stickToEnd=true;activity.lastSignature="";activity.render();
  }
  static void loadEarlier(MainActivity activity){
    if(activity.selected==null)return;int current=activity.visibleMessageCounts.getOrDefault(activity.selected,FIRST_PAGE);if(activity.lastTotal<=current)return;
    activity.loadingEarlier=true;int previousHeight=activity.feed.getHeight(),at=activity.scroll.getScrollY();boolean fits=previousHeight<=activity.scroll.getHeight();
    activity.visibleMessageCounts.put(activity.selected,current+20);activity.lastSignature="";activity.render();
    activity.scroll.post(()->{if(fits)toEnd(activity);else activity.scroll.scrollTo(0,Math.max(0,at+activity.feed.getHeight()-previousHeight));activity.loadingEarlier=false;updateJump(activity);
      // Short messages can still leave the page smaller than the screen, where nothing could be scrolled.
      if(fits&&activity.feed.getHeight()<=activity.scroll.getHeight())loadEarlier(activity);});
  }

  static void render(MainActivity activity,PeerEngine e,PeerEngine.Peer peer,PeerEngine.Group group){
    String conversation=activity.selected;int visible=activity.visibleMessageCounts.getOrDefault(conversation,FIRST_PAGE);boolean bottom=atBottom(activity)&&activity.unseenBelow==0||activity.stickToEnd;if(activity.stickToEnd)activity.unseenBelow=0;
    PeerEngine.MessagePage page=e.recentMessages(conversation,visible,activity.skipNewest);
    int added=activity.lastTotal<0?0:page.totalCount-activity.lastTotal;activity.lastTotal=page.totalCount;
    if(added>0&&!bottom){
      // Keep the same messages on screen while newer ones arrive below them.
      activity.unseenBelow+=added;visible+=added;activity.visibleMessageCounts.put(conversation,visible);if(activity.skipNewest>0)activity.skipNewest+=added;
      page=e.recentMessages(conversation,visible,activity.skipNewest);
    }
    // Read means the reader got to it: not while an old result, or an earlier part of the chat, is
    // on screen and it arrived below. updateJump does the rest once the end is reached.
    if(activity.skipNewest==0&&activity.unseenBelow==0&&e.unread(conversation)>0){activity.markRead();page=e.recentMessages(conversation,visible,activity.skipNewest);}
    List<PeerEngine.Message> messages=page.items;long now=System.currentTimeMillis();
    StringBuilder signature=new StringBuilder(conversation).append(page.totalCount-messages.size()).append('/').append(activity.skipNewest).append('/').append(MessageText.day(now)).append(peer==null||peer.trusted());
    for(PeerEngine.Message m:messages)signature.append(m.id).append(m.status).append(e.hasAttachment(m)).append(e.downloading(m));
    if(signature.toString().equals(activity.lastSignature)){updateJump(activity);return;}
    activity.lastSignature=signature.toString();activity.releaseImages(activity.feed);activity.feed.removeAllViews();activity.progressLabels.clear();activity.visibleThumbnailKeys.clear();
    if(messages.isEmpty())activity.feed.addView(activity.label(group==null&&!peer.trusted()?"Verify this device before chatting.\n\nQueued messages send after both verified devices reconnect. Delivered means saved on the other device.":"No messages yet.\n\nMessages wait here and send when the other device is online. Delivered means saved on the other device.",16));
    int maxBubble=Math.min(activity.dp(320),(int)(activity.getResources().getDisplayMetrics().widthPixels*0.78));
    byte[] ownRaw=e.avatar();Bitmap ownAvatar=ownRaw==null?null:activity.inlineBitmap(ownRaw);
    PeerEngine.Message previous=null;View focus=null;
    for(PeerEngine.Message m:messages){
      boolean newDay=previous==null||MessageText.day(previous.time)!=MessageText.day(m.time);if(newDay)MessageBody.addDay(activity,m.time,now);
      CallLogMarker.Info call=CallLogMarker.tryParse(m.fileName);View row;
      if(call!=null)row=callRow(activity,m,call,peer!=null?peer.name:group.name);
      else{
        // Consecutive messages from one person share a single name header.
        boolean continued=!newDay&&CallLogMarker.tryParse(previous.fileName)==null&&previous.from.equals(m.from)&&m.time>=previous.time&&m.time-previous.time<GROUP_GAP_MS;
        row=bubble(activity,e,m,continued,maxBubble,ownAvatar);
      }
      previous=m;
      LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-1,-2);params.setMargins(0,activity.dp(call==null&&row.getTag()!=null?1:5),0,activity.dp(2));activity.feed.addView(row,params);
      if((m.from+"/"+m.id).equals(activity.focusMessage))focus=row;
    }
    if(activity.skipNewest>0)addAction(activity,"Show newer messages",()->{activity.skipNewest=Math.max(0,activity.skipNewest-NEWER_STEP);activity.lastSignature="";activity.render();});
    else if(peer!=null&&!peer.trusted())addAction(activity,peer.keyChanged()?"Key changed: check this device":"Verify device",activity::verifyDevice);
    activity.liveThumbnails.keySet().retainAll(activity.visibleThumbnailKeys);
    activity.updateProgressLabels(e);
    if(activity.focusMessage!=null){
      final View found=focus;if(found==null)activity.focusMessage=null;
      // Cleared only once the scroll happened: a picture finishing meanwhile rebuilds the rows.
      else activity.scroll.post(()->{if(found.getParent()==null)return;activity.focusMessage=null;activity.scroll.scrollTo(0,Math.max(0,found.getTop()-Math.max(0,(activity.scroll.getHeight()-found.getHeight())/2)));updateJump(activity);MessageBody.highlight(activity,found);});
    }else if(bottom&&!activity.loadingEarlier){activity.stickToEnd=true;activity.scroll.post(()->{
      activity.stickToEnd=false;toEnd(activity);updateJump(activity);
      if(conversation.equals(activity.selected)&&!activity.loadingEarlier&&activity.feed.getHeight()>0&&activity.feed.getHeight()<=activity.scroll.getHeight())loadEarlier(activity);
    });}
    else activity.scroll.post(()->updateJump(activity));
  }

  private static void addAction(MainActivity activity,String text,Runnable action){
    Button button=activity.button(text);button.setOnClickListener(v->action.run());LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-2,-2);
    params.gravity=Gravity.CENTER_HORIZONTAL;params.setMargins(0,activity.dp(10),0,activity.dp(10));activity.feed.addView(button,params);
  }

  // A call-history entry (PeerEngine.appendCallLog) is a centered system-style pill rather than a
  // bubble: no sender header and no delivery ticks.
  private static View callRow(MainActivity activity,PeerEngine.Message m,CallLogMarker.Info call,String peerName){
    TextView pill=activity.label("📞  "+MessageText.callText(call,peerName)+"  ·  "+MessageText.time(m.time),13);
    pill.setTextColor(!call.isCaller&&!call.connected?activity.theme.danger:activity.theme.muted);pill.setBackground(activity.pillBg(activity.theme.field));pill.setPadding(activity.dp(14),activity.dp(6),activity.dp(14),activity.dp(6));
    MessageActions.attach(activity,pill,m);LinearLayout row=new LinearLayout(activity);row.setGravity(Gravity.CENTER);row.addView(pill);return row;
  }

  private static View bubble(MainActivity activity,PeerEngine e,PeerEngine.Message m,boolean continued,int maxBubble,Bitmap ownAvatar){
    boolean mine=m.from.equals(e.id);LinearLayout card=activity.column();card.setPadding(activity.dp(12),activity.dp(continued?2:6),activity.dp(12),activity.dp(2));card.setBackground(activity.bg(mine?activity.theme.mine:activity.theme.surface));
    MessageActions.attach(activity,card,m);
    if(!continued)card.addView(header(activity,e,m,mine,ownAvatar));
    if(!m.fileName.isEmpty()){
      if(VoiceMarker.classify(m.fileName,"Normal",m.id).equals(VoiceMarker.CANDIDATE))VoiceCard.addVoiceCard(activity,card,m);
      else attachment(activity,e,card,m,maxBubble);
    }
    MessageBody.add(activity,card,m,maxBubble);MessageBody.addStatus(activity,card,m,mine);
    LinearLayout row=new LinearLayout(activity);View spacer=new View(activity);if(continued)row.setTag("continued");
    if(mine)row.addView(spacer,new LinearLayout.LayoutParams(0,0,1));
    row.addView(card,new LinearLayout.LayoutParams(-2,-2));
    if(!mine)row.addView(spacer,new LinearLayout.LayoutParams(0,0,1));
    return row;
  }
  private static View header(MainActivity activity,PeerEngine e,PeerEngine.Message m,boolean mine,Bitmap ownAvatar){
    LinearLayout row=new LinearLayout(activity);row.setGravity(Gravity.CENTER_VERTICAL);
    String name=mine?"You":e.displayName(m.from);byte[] raw=mine?null:e.peerAvatar(m.from);Bitmap avatar=mine?ownAvatar:raw==null?null:activity.inlineBitmap(raw);
    int color=mine?activity.theme.fill:activity.nameColor(m.from);View picture;
    if(avatar==null)picture=activity.circle(activity.initial(name),color,18,9);
    else{ImageView image=new ImageView(activity);image.setImageBitmap(avatar);image.setScaleType(ImageView.ScaleType.CENTER_CROP);image.setClipToOutline(true);picture=image;}
    LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(activity.dp(18),activity.dp(18));params.setMargins(0,0,activity.dp(6),0);row.addView(picture,params);
    TextView who=activity.label(name,14);who.setPadding(0,0,activity.dp(6),0);who.setTypeface(null,Typeface.BOLD);who.setTextColor(mine?activity.theme.accent:activity.theme.nameText(color));row.addView(who);return row;
  }
  // A usable preview is the whole card: no file name, size or button row. Only an attachment without
  // one (not yet downloaded, over the size cap, or another type) uses the generic file card.
  private static void attachment(MainActivity activity,PeerEngine e,LinearLayout card,PeerEngine.Message m,int maxBubble){
    Bitmap thumbnail=activity.inlineBitmap(e,m);boolean available=e.hasAttachment(m);
    if(thumbnail!=null)MediaCard.addImageCard(activity,card,m,thumbnail,maxBubble);
    else if(PeerEngine.isVideoAttachment(m)&&available)MediaCard.addVideoCard(activity,card,m,maxBubble);
    else{
      TextView name=activity.label(m.fileName+"  ·  "+MainActivity.formatSize(m.fileSize),15);name.setMaxWidth(maxBubble);name.setTextIsSelectable(true);name.setCustomSelectionActionModeCallback(MessageActions.selection(activity,card,m));
      name.setOnClickListener(v->{if(e.hasAttachment(m))AttachmentFlow.fileAction(activity,m);});card.addView(name);
      Button action=activity.button(available?"Open":e.downloading(m)?"Pause":e.pendingDestination(m).isEmpty()?"Download":"Resume");action.setOnClickListener(v->AttachmentFlow.fileAction(activity,m));// In a row of its own: a bubble is as wide as its widest line only while every child fills it.
      LinearLayout actions=new LinearLayout(activity);actions.addView(action);card.addView(actions);
    }
    // Filled in by updateProgressLabels; collapsed while it has nothing to say.
    TextView progress=activity.label("",13);progress.setTextColor(activity.theme.muted);progress.setVisibility(View.GONE);card.addView(progress);activity.progressLabels.put(m.id,progress);
  }
}
