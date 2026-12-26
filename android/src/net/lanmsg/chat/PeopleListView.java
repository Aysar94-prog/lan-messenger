package net.lanmsg.chat;

import android.app.AlertDialog;
import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.Switch;
import android.widget.TextView;
import java.util.*;

/** People-screen side menu (Profile/Theme/About/list filters) and the conversation list itself. */
final class PeopleListView {
  private PeopleListView(){}
  static final String PREFS_UI="lan_messenger_ui",KEY_SHOW_OFFLINE="show_offline_users",KEY_HIDE_GROUPS="hide_groups";
  // Side menu for the people screen: a scrim plus a start-aligned panel rebuilt on every open, so
  // the toggle always shows the current value. Removed from the stage when closed or on frame().
  static void openMenu(MainActivity activity){if(activity.selected!=null||activity.stage==null||activity.menuOpen)return;
    FrameLayout overlay=new FrameLayout(activity);overlay.setBackgroundColor(Color.argb(110,0,0,0));overlay.setOnClickListener(v->closeMenu(activity));
    LinearLayout panel=activity.column();panel.setPadding(activity.dp(20),activity.dp(14),activity.dp(20),activity.dp(16));panel.setBackgroundColor(activity.theme.surface);
    android.widget.ScrollView menuScroll=new android.widget.ScrollView(activity);menuScroll.setBackgroundColor(activity.theme.surface);menuScroll.addView(panel);
    overlay.addView(menuScroll,new FrameLayout.LayoutParams(Math.min(activity.dp(300),(int)(activity.getResources().getDisplayMetrics().widthPixels*0.82f)),-1,android.view.Gravity.START));
    LinearLayout headRow=new LinearLayout(activity);headRow.setGravity(android.view.Gravity.CENTER_VERTICAL);TextView head=activity.label("Menu",19);head.setTypeface(null,Typeface.BOLD);head.setPadding(0,0,0,0);headRow.addView(head,new LinearLayout.LayoutParams(0,-2,1));Button closeMenuItem=activity.button("Close");closeMenuItem.setOnClickListener(v->closeMenu(activity));headRow.addView(closeMenuItem);panel.addView(headRow);
    Button profileItem=menuItem(activity,"Profile");profileItem.setOnClickListener(v->{closeMenu(activity);activity.profile();});panel.addView(profileItem);
    Button themeItem=menuItem(activity,"Theme: "+Theme.NAMES[activity.themeMode]);themeItem.setOnClickListener(v->{closeMenu(activity);Theme.choose(activity);});panel.addView(themeItem);
    Button aboutItem=menuItem(activity,"About");aboutItem.setOnClickListener(v->{closeMenu(activity);activity.showAbout();});panel.addView(aboutItem);
    PeerEngine queueEngine=activity.engine();int queued=queueEngine==null?0:WaitingMessages.count(queueEngine);
    Button queuedItem=menuItem(activity,queued>0?"Queued messages ("+queued+")":"Queued messages");queuedItem.setOnClickListener(v->{closeMenu(activity);WaitingUi.show(activity);});panel.addView(queuedItem);
    Button masters=menuItem(activity,"Masters");masters.setOnClickListener(v->{closeMenu(activity);activity.showPermissionDevices(true);});panel.addView(masters);
    Button slave=menuItem(activity,"Slave");slave.setOnClickListener(v->{closeMenu(activity);activity.showPermissionDevices(false);});panel.addView(slave);
    Button direct=menuItem(activity,"Direct connections");direct.setOnClickListener(v->{closeMenu(activity);DirectConnectionUi.show(activity);});panel.addView(direct);
    boolean retry=activity.host!=null&&activity.host.requestedOnline&&"Offline".equals(activity.host.state);
    boolean isOnline=activity.host!=null&&activity.host.requestedOnline&&!retry;
    boolean messagesOnly=isOnline&&!activity.host.allowIncomingCalls();
    Button connection=menuItem(activity,retry?"Retry online":!isOnline?"Go online":messagesOnly?"Messages only":"Go offline");
    connection.setOnClickListener(v->{
      closeMenu(activity);
      if(!isOnline){activity.setAllowIncomingCalls(true);activity.setConnection(true);return;}
      showConnectionModePrompt(activity,messagesOnly);
    });
    panel.addView(connection);
    // setChecked runs before the listener is attached, so building the menu never reports a change.
    Switch offlineToggle=new Switch(activity);offlineToggle.setText("Show offline users");offlineToggle.setTextSize(16);offlineToggle.setPadding(0,activity.dp(12),0,0);offlineToggle.setChecked(activity.showOffline);offlineToggle.setOnCheckedChangeListener((view,checked)->setShowOffline(activity,checked));panel.addView(offlineToggle,new LinearLayout.LayoutParams(-1,-2));
    Switch groupsToggle=new Switch(activity);groupsToggle.setText("Hide groups");groupsToggle.setTextSize(16);groupsToggle.setPadding(0,activity.dp(12),0,0);groupsToggle.setChecked(activity.hideGroups);groupsToggle.setOnCheckedChangeListener((view,checked)->setHideGroups(activity,checked));panel.addView(groupsToggle,new LinearLayout.LayoutParams(-1,-2));
    // The incoming-call preference used to be a standalone switch here (A08); it is now chosen
    // from the connection button above, next to Online/Offline, as "Messages only". The preference
    // itself still lives in the service (persisted in the app's files directory, not this menu's
    // SharedPreferences), because the service must be able to read it with no Activity running.
    MessengerService service=activity.host;
    if(service!=null){
      // If this device may not post notifications, an incoming call cannot be announced at all:
      // the platform silently discards the ringing notification, so the caller's phone rings out
      // and reports "No answer" with no clue why. This is the one place the user can act on it.
      if(!activity.canPostNotifications()){
        TextView noNotifications=activity.label("This device is not allowed to show notifications, so incoming calls cannot be announced here. Enable notifications for LAN Messenger in Android settings, otherwise an incoming call rings out on the other phone with no explanation.",13);
        noNotifications.setTextColor(activity.theme.danger);panel.addView(noNotifications);
      }
      // A corrupt or unreadable settings file disables admission and says so. The message names
      // the recoverable action, because the user cannot tell a refused call from "Messages only".
      String settingsError=service.callSettingsError();
      if(settingsError!=null&&!settingsError.isEmpty()){
        TextView errorLine=activity.label(settingsError+"\nIncoming calls stay off until you go fully online again.",13);
        errorLine.setTextColor(activity.theme.danger);panel.addView(errorLine);
      }
    }
    Button deleteDataItem=menuItem(activity,"Delete app data");deleteDataItem.setTextColor(activity.theme.danger);deleteDataItem.setOnClickListener(v->{closeMenu(activity);activity.confirmDeleteAllData();});panel.addView(deleteDataItem);
    panel.addView(activity.label("Hiding a row only removes it from this list. The contact or group, its chats, its unread count and any queued message stay on this device.",13));
    activity.stage.addView(overlay,new FrameLayout.LayoutParams(-1,-1));activity.menuOverlay=overlay;activity.menuOpen=true;}
  static void closeMenu(MainActivity activity){if(activity.menuOverlay!=null){if(activity.stage!=null)activity.stage.removeView(activity.menuOverlay);activity.menuOverlay=null;}activity.menuOpen=false;}
  // Shown when the connection button is clicked while online: "Offline (everything)" keeps today's
  // exact behavior; the second item either switches to "Messages only" or, if already there,
  // switches back to fully online. Mirrors windows/ConnectionModePrompt.cs.
  static void showConnectionModePrompt(MainActivity activity,boolean messagesOnly){
    CharSequence[] items={"Offline (everything)",messagesOnly?"Allow calls again (fully online)":"Messages only (no calls)"};
    new AlertDialog.Builder(activity).setTitle("Go offline").setItems(items,(d,which)->{
      if(which==0){activity.setConnection(false);return;}
      // The target value is exactly "whether we were restricted before": true flips a restricted
      // device back to fully online; false puts a fully-online device into Messages only.
      activity.setAllowIncomingCalls(messagesOnly);
    }).setNegativeButton("Cancel",null).show();
  }
  static Button barButton(MainActivity activity,String glyph,int size){Button b=new Button(activity);b.setText(glyph);b.setAllCaps(false);b.setTextSize(size);b.setTextColor(Color.WHITE);b.setBackgroundColor(Color.TRANSPARENT);b.setMinWidth(activity.dp(46));return b;}
  static Button menuItem(MainActivity activity,String text){Button b=activity.button(text);b.setTextSize(17);b.setTextColor(activity.theme.ink);b.setGravity(android.view.Gravity.LEFT|android.view.Gravity.CENTER_VERTICAL);b.setPadding(activity.dp(4),activity.dp(12),activity.dp(4),activity.dp(12));b.setBackgroundColor(Color.TRANSPARENT);return b;}
  // Android-local, defaults to false. A failed read must not crash startup, and a failed write only
  // costs persistence across restarts, so both ends swallow the error and keep the in-memory value.
  static boolean readShowOffline(MainActivity activity){try{return activity.getSharedPreferences(PREFS_UI,Context.MODE_PRIVATE).getBoolean(KEY_SHOW_OFFLINE,false);}catch(Exception ignored){return false;}}
  static void setShowOffline(MainActivity activity,boolean value){if(activity.showOffline==value)return;activity.showOffline=value;try{activity.getSharedPreferences(PREFS_UI,Context.MODE_PRIVATE).edit().putBoolean(KEY_SHOW_OFFLINE,value).apply();}catch(Exception ignored){}
    // Force a rebuild rather than relying on the row signature: the filter also decides the
    // empty-state hint, and the signature only describes rows that are currently visible.
    closeMenu(activity);activity.lastSignature="";activity.render();}
  static boolean readHideGroups(MainActivity activity){try{return activity.getSharedPreferences(PREFS_UI,Context.MODE_PRIVATE).getBoolean(KEY_HIDE_GROUPS,false);}catch(Exception ignored){return false;}}
  static void setHideGroups(MainActivity activity,boolean value){if(activity.hideGroups==value)return;activity.hideGroups=value;try{activity.getSharedPreferences(PREFS_UI,Context.MODE_PRIVATE).edit().putBoolean(KEY_HIDE_GROUPS,value).apply();}catch(Exception ignored){}
    closeMenu(activity);activity.lastSignature="";activity.render();}
  static TextView badge(MainActivity activity,int count){TextView t=new TextView(activity);t.setText(count>99?"99+":String.valueOf(count));t.setTextColor(Color.WHITE);t.setTextSize(11);t.setTypeface(null,Typeface.BOLD);t.setGravity(android.view.Gravity.CENTER);t.setBackground(activity.circleBg(activity.theme.fill,24));t.setMinWidth(activity.dp(24));t.setPadding(activity.dp(6),0,activity.dp(6),0);return t;}
  // A contact's real photo, once received — otherwise the colored-initial circle.
  static View avatarView(MainActivity activity,PeerEngine e,PeerEngine.Peer p,int sizeDp){
    byte[] raw=e.peerAvatar(p.id);Bitmap bmp=raw!=null?activity.inlineBitmap(raw):null;
    if(bmp==null)return activity.circle(activity.initial(p.name),activity.nameColor(p.id),sizeDp,sizeDp*3/8);
    ImageView iv=new ImageView(activity);iv.setImageBitmap(bmp);iv.setScaleType(ImageView.ScaleType.CENTER_CROP);iv.setBackground(activity.circleBg(activity.nameColor(p.id),sizeDp));iv.setClipToOutline(true);return iv;
  }
  static View peerAvatarView(MainActivity activity,PeerEngine e,PeerEngine.Peer p,boolean online){
    FrameLayout wrap=new FrameLayout(activity);wrap.addView(avatarView(activity,e,p,AVATAR_DP),new FrameLayout.LayoutParams(-1,-1));
    View dot=new View(activity);GradientDrawable d=activity.circleBg(online?activity.theme.online:activity.theme.offline,14);d.setStroke(activity.dp(2),activity.theme.panel);dot.setBackground(d);
    wrap.addView(dot,new FrameLayout.LayoutParams(activity.dp(14),activity.dp(14),android.view.Gravity.BOTTOM|android.view.Gravity.RIGHT));return wrap;
  }
  static final int AVATAR_DP=46;
  static EditText filterBox(MainActivity activity){
    EditText filter=activity.input("Search conversations",50);filter.setTextSize(15);filter.setText(activity.filterText);filter.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);
    filter.setBackground(activity.pillBg(activity.theme.field));filter.setPadding(activity.dp(16),activity.dp(9),activity.dp(16),activity.dp(9));
    filter.addTextChangedListener(new android.text.TextWatcher(){
      @Override public void beforeTextChanged(CharSequence s,int start,int count,int after){}
      @Override public void onTextChanged(CharSequence s,int start,int before,int count){}
      @Override public void afterTextChanged(android.text.Editable s){activity.filterText=s.toString();activity.render();}
    });
    return filter;
  }

  private static final class Row {
    String id,name,preview,time="";boolean group,online,pinned,muted;int unread,previewColor;long activity;PeerEngine.Peer peer;
  }
  private static Row row(MainActivity activity,PeerEngine e,PeerEngine.ConversationSummary summary,String id,String name,long now,Set<String> pinned,Set<String> muted){
    Row row=new Row();row.id=id;row.name=name;row.pinned=pinned.contains(id);row.muted=muted.contains(id);row.preview="";row.previewColor=activity.theme.muted;
    if(summary!=null){row.activity=summary.lastActivity;row.unread=summary.unread;row.time=MessageText.listTime(summary.lastActivity,now);}
    if(summary!=null&&summary.last!=null){PeerEngine.Message m=summary.last;row.preview=MessageText.preview(m,e.id,name,m.groupId.isEmpty()?"":e.displayName(m.from));}
    return row;
  }
  /** The conversation list: pinned first, then most recently active. Filters only decide what is
   *  drawn — the engine keeps every hidden contact, its messages, unread count and queued sends,
   *  and an incoming deep link or an already-open chat still reaches it. */
  static void render(MainActivity activity,PeerEngine e,List<PeerEngine.Peer> people,int online){
    boolean connected="Online".equals(activity.host.state);long now=System.currentTimeMillis();
    Map<String,PeerEngine.ConversationSummary> summaries=e.conversationSummaries();List<PeerEngine.Group> groups=e.groups();
    Set<String> pinned=ConversationPrefs.read(activity,ConversationPrefs.PINNED),muted=ConversationPrefs.read(activity,ConversationPrefs.MUTED);
    Map<String,Integer> sameName=new HashMap<>();for(PeerEngine.Peer p:people)sameName.merge(p.name,1,Integer::sum);
    List<Row> rows=new ArrayList<>();
    if(!activity.hideGroups)for(PeerEngine.Group g:groups){
      Row row=row(activity,e,summaries.get(g.id),g.id,g.name,now,pinned,muted);row.group=true;
      if(e.pendingOwnershipHandoff(g.id))row.preview="Leaving…";else if(row.preview.isEmpty())row.preview="Group · "+g.members.length+" members";rows.add(row);
    }
    // A group whose members are all offline stays reachable; only direct contacts are hidden here.
    for(PeerEngine.Peer p:people){
      if(!activity.showOffline&&connected&&!p.online())continue;
      Row row=row(activity,e,summaries.get(p.id),p.id,p.name,now,pinned,muted);row.peer=p;row.online=connected&&p.online();
      // Two devices can carry the same name; the short id is what tells them apart.
      String device=sameName.get(p.name)>1?" · "+p.id.substring(0,8):"";
      if(!p.trusted()){row.preview=(p.keyChanged()?"KEY CHANGED · check this device":"Not verified · tap to verify")+device;row.previewColor=p.keyChanged()?activity.theme.danger:activity.theme.accent;}
      else if(row.preview.isEmpty())row.preview=(row.online?"Online":"Offline")+" · Verified"+device;
      else if(!device.isEmpty())row.preview=p.id.substring(0,8)+" · "+row.preview;
      rows.add(row);
    }
    int all=rows.size();String wanted=PeerEngine.foldSearch(activity.filterText.trim());if(!wanted.isEmpty())rows.removeIf(row->!PeerEngine.foldSearch(row.name).contains(wanted));
    rows.sort((x,y)->x.pinned!=y.pinned?(x.pinned?-1:1):Long.compare(y.activity,x.activity));
    // The filters are part of the signature because they also decide the empty-state hint, which is
    // a rendered row of its own and would otherwise survive a toggle with the wrong wording.
    StringBuilder signature=new StringBuilder(activity.showOffline?"offline-shown:":"offline-hidden:").append(activity.host.state).append(activity.hideGroups?"groups-hidden:":"groups-shown:").append(wanted).append(MessageText.day(now));
    for(Row row:rows){signature.append('\n').append(row.id).append(row.activity).append('\t').append(row.unread).append(row.pinned).append(row.muted).append(row.online).append(row.name).append('\t').append(row.preview);if(row.peer!=null)signature.append(row.peer.receivedAvatarHash);}
    if(signature.toString().equals(activity.lastSignature)&&activity.body.getChildCount()>0)return;
    activity.lastSignature=signature.toString();activity.releaseImages(activity.body);activity.body.removeAllViews();
    if(rows.isEmpty())activity.body.addView(activity.label(
      all>0?"No conversation matches “"+activity.filterText.trim()+"”."
      :people.isEmpty()&&groups.isEmpty()?"No contacts yet.\n\nOpen LAN Messenger on another phone or computer connected to the same Wi-Fi. No host computer is needed.\n\nIf your router blocks discovery, use Add by IP."
      :activity.hideGroups&&!groups.isEmpty()&&(activity.showOffline||online>0)?"No conversations to show.\n\nGroups are hidden from this list. Open the menu and turn off Hide groups to see them again."
      :activity.showOffline?"No conversations yet.\n\nOpen LAN Messenger on another phone or computer connected to the same Wi-Fi, or use Add by IP."
      :"No conversations to show.\n\nEvery contact is offline right now and hidden from this list, and groups may be hidden too.\n\nOpen the menu to turn on Show offline users or turn off Hide groups.",16));
    for(Row row:rows)addRow(activity,e,row);
  }
  private static void addRow(MainActivity activity,PeerEngine e,Row row){
    LinearLayout line=new LinearLayout(activity);line.setGravity(android.view.Gravity.CENTER_VERTICAL);line.setPadding(activity.dp(6),activity.dp(9),activity.dp(6),activity.dp(9));
    line.setBackground(activity.ripple(row.pinned?activity.bg(activity.theme.quote):null));
    View avatar=row.group?activity.circle("G",activity.theme.groupFill,AVATAR_DP,17):peerAvatarView(activity,e,row.peer,row.online);
    LinearLayout.LayoutParams avatarParams=new LinearLayout.LayoutParams(activity.dp(AVATAR_DP),activity.dp(AVATAR_DP));avatarParams.setMargins(0,0,activity.dp(12),0);line.addView(avatar,avatarParams);
    LinearLayout words=activity.column(),top=new LinearLayout(activity),bottom=new LinearLayout(activity);top.setGravity(android.view.Gravity.CENTER_VERTICAL);bottom.setGravity(android.view.Gravity.CENTER_VERTICAL);
    TextView name=oneLine(activity,row.name,16,activity.theme.ink);name.setTypeface(null,Typeface.BOLD);top.addView(name,new LinearLayout.LayoutParams(0,-2,1));
    TextView time=oneLine(activity,row.time,12,row.unread>0?activity.theme.accent:activity.theme.muted);time.setPadding(activity.dp(8),0,0,0);top.addView(time);
    TextView preview=oneLine(activity,row.preview,14,row.previewColor);preview.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);if(row.unread>0&&row.previewColor==activity.theme.muted){preview.setTextColor(activity.theme.ink);}
    preview.setPadding(0,activity.dp(2),0,0);bottom.addView(preview,new LinearLayout.LayoutParams(0,-2,1));
    String marks=(row.pinned?"📌":"")+(row.muted?"🔕":"");if(!marks.isEmpty()){TextView mark=oneLine(activity,marks,12,activity.theme.muted);mark.setPadding(activity.dp(8),0,0,0);bottom.addView(mark);}
    if(row.unread>0){TextView badge=badge(activity,row.unread);if(row.muted)badge.setBackground(activity.circleBg(activity.theme.offline,24));LinearLayout.LayoutParams badgeParams=new LinearLayout.LayoutParams(-2,activity.dp(24));badgeParams.setMargins(activity.dp(8),0,0,0);bottom.addView(badge,badgeParams);}
    words.addView(top);words.addView(bottom);line.addView(words,new LinearLayout.LayoutParams(0,-2,1));
    line.setContentDescription(row.name+(row.group?", group":row.online?", online":", offline")+". "+row.preview+(row.time.isEmpty()?"":", "+row.time)+(row.unread>0?", "+row.unread+" unread":"")+(row.pinned?", pinned":"")+(row.muted?", muted":""));
    line.setOnClickListener(v->activity.showChat(row.id));line.setOnLongClickListener(v->{rowMenu(activity,line,row);return true;});
    activity.body.addView(line,new LinearLayout.LayoutParams(-1,-2));
  }
  private static TextView oneLine(MainActivity activity,String text,int size,int color){TextView t=activity.label(text,size);t.setTextColor(color);t.setPadding(0,0,0,0);
    // Left for every language: in this left-to-right row an Arabic name would otherwise drift away
    // from its picture. The words themselves still read right to left.
    t.setGravity(android.view.Gravity.LEFT|android.view.Gravity.CENTER_VERTICAL);t.setSingleLine(true);t.setEllipsize(android.text.TextUtils.TruncateAt.END);return t;}
  private static void rowMenu(MainActivity activity,View anchor,Row row){
    android.widget.PopupMenu popup=new android.widget.PopupMenu(activity,anchor,android.view.Gravity.START);android.view.Menu items=popup.getMenu();
    items.add(0,1,0,row.pinned?"Unpin":"Pin to top");items.add(0,2,1,row.muted?"Turn on notifications":"Mute notifications");items.add(0,3,2,row.group?"Leave group":"Delete conversation");
    popup.setOnMenuItemClickListener(item->{
      if(item.getItemId()==3){activity.confirmDeleteConversation(row.id,row.name,row.group);return true;}
      if(item.getItemId()==1)ConversationPrefs.set(activity,ConversationPrefs.PINNED,row.id,!row.pinned);else ConversationPrefs.set(activity,ConversationPrefs.MUTED,row.id,!row.muted);
      activity.lastSignature="";activity.render();return true;
    });popup.show();
  }
}
