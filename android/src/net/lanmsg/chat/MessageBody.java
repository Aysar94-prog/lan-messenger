package net.lanmsg.chat;

import android.content.Intent;
import android.graphics.Color;
import android.graphics.drawable.Drawable;
import android.net.Uri;
import android.text.*;
import android.text.style.ClickableSpan;
import android.view.*;
import android.widget.*;
import java.util.regex.*;

/** What sits inside a chat bubble besides media: quote block, selectable text with links, status
 *  line, and the day separators between bubbles. */
final class MessageBody {
  private MessageBody(){}
  // Only these two schemes, so a message can never offer to open an app-specific or file link.
  private static final Pattern LINK=Pattern.compile("(?i)\\bhttps?://[^\\s<>\"\\u060C\\u061B\\u061F]+");

  static int linkEnd(String text,int start,int end){
    while(end>start){char c=text.charAt(end-1);
      if(".,;:!?'»”’…*".indexOf(c)>=0){end--;continue;}
      // A closing bracket belongs to the sentence unless the address itself opened one.
      if(c==')'||c==']'||c=='}'){char open=c==')'?'(':c==']'?'[':'{';int depth=0;for(int i=start;i<end;i++){if(text.charAt(i)==open)depth++;else if(text.charAt(i)==c)depth--;}if(depth<0){end--;continue;}}
      break;
    }
    return end;
  }
  private static CharSequence linked(MainActivity activity,String text){
    SpannableString result=null;Matcher found=LINK.matcher(text);
    while(found.find()){
      int end=linkEnd(text,found.start(),found.end());String url=text.substring(found.start(),end);
      if(url.length()<=url.indexOf("//")+2)continue;
      if(result==null)result=new SpannableString(text);
      result.setSpan(new ClickableSpan(){
        @Override public void onClick(View view){open(activity,url);}
        @Override public void updateDrawState(TextPaint paint){paint.setColor(activity.theme.accent);paint.setUnderlineText(true);}
      },found.start(),end,Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
    }
    return result==null?text:result;
  }
  private static void open(MainActivity activity,String url){
    try{activity.startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(url).normalizeScheme()).addCategory(Intent.CATEGORY_BROWSABLE));}
    catch(Exception missing){Toast.makeText(activity,"No app can open this link.",Toast.LENGTH_LONG).show();}
  }

  static void add(MainActivity activity,LinearLayout card,PeerEngine.Message m,int maxBubble){
    if(m.text.isEmpty())return;
    String[] parts=MessageText.splitQuote(m);if(!parts[0].isEmpty())card.addView(quote(activity,parts[0],maxBubble));if(parts[1].isEmpty())return;
    TextView text=activity.label("",17);text.setMaxWidth(maxBubble);text.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);
    // Order matters: a selectable TextView handles a tap on a span only when its link mask is set,
    // and setting the mask before the text would make the platform add links of its own.
    text.setTextIsSelectable(true);CharSequence content=linked(activity,parts[1]);text.setText(content);
    if(content instanceof Spanned)text.setAutoLinkMask(android.text.util.Linkify.WEB_URLS);
    text.setCustomSelectionActionModeCallback(MessageActions.selection(activity,card,m));card.addView(text);
  }
  static TextView quote(MainActivity activity,String text,int maxWidth){
    TextView quote=activity.label(text,14);quote.setTextColor(activity.theme.muted);quote.setMaxLines(3);quote.setEllipsize(TextUtils.TruncateAt.END);
    if(maxWidth>0)quote.setMaxWidth(maxWidth);quote.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);
    int bar=activity.dp(3);quote.setBackground(new Quoted(activity.theme.accent,activity.theme.quote,bar));quote.setPadding(bar+activity.dp(8),activity.dp(5),activity.dp(10),activity.dp(5));
    LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-1,-2);params.setMargins(0,activity.dp(5),0,0);quote.setLayoutParams(params);return quote;
  }
  private static final class Quoted extends Drawable {
    final android.graphics.Paint edge=new android.graphics.Paint(),fill=new android.graphics.Paint();final int bar;
    Quoted(int edgeColor,int fillColor,int bar){edge.setColor(edgeColor);fill.setColor(fillColor);this.bar=bar;}
    @Override public void draw(android.graphics.Canvas canvas){canvas.drawRect(getBounds(),fill);canvas.drawRect(getBounds().left,getBounds().top,getBounds().left+bar,getBounds().bottom,edge);}
    @Override public void setAlpha(int alpha){}
    @Override public void setColorFilter(android.graphics.ColorFilter filter){}
    @Override public int getOpacity(){return android.graphics.PixelFormat.TRANSLUCENT;}
  }

  /** Time and delivery state on the left, the message menu on the right. */
  static void addStatus(MainActivity activity,LinearLayout card,PeerEngine.Message m,boolean mine){
    String line=MessageText.time(m.time);boolean seen=mine&&m.status.startsWith("Seen");
    if(mine){
      String ticks=seen||m.status.startsWith("Delivered")?"✓✓":"✓",state=m.status;long[] progress=m.status.equals("Queued")&&!m.fileName.isEmpty()?activity.transferProgress.get(m.id):null;
      if(progress!=null&&progress[1]>0)state="Sending "+(progress[0]*100/progress[1])+"%";line+="  ·  "+ticks+" "+state;
    }
    LinearLayout row=new LinearLayout(activity);row.setGravity(Gravity.CENTER_VERTICAL);
    TextView status=activity.label(line,12);status.setTextColor(seen?activity.theme.seen:activity.theme.muted);row.addView(status);
    TextView more=activity.label("⋯",18);more.setTextColor(activity.theme.muted);more.setGravity(Gravity.CENTER);more.setMinWidth(activity.dp(44));more.setPadding(activity.dp(10),0,activity.dp(10),0);
    more.setBackground(activity.ripple(null));more.setContentDescription("Message options");more.setOnClickListener(v->MessageActions.menu(activity,more,m));
    row.addView(more,new LinearLayout.LayoutParams(-2,activity.dp(32)));card.addView(row);
  }
  static void addDay(MainActivity activity,long at,long now){
    TextView day=activity.label(MessageText.dayLabel(at,now),12);day.setTextColor(activity.theme.muted);day.setBackground(activity.pillBg(activity.theme.field));
    day.setPadding(activity.dp(12),activity.dp(4),activity.dp(12),activity.dp(4));LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-2,-2);
    params.gravity=Gravity.CENTER_HORIZONTAL;params.setMargins(0,activity.dp(10),0,activity.dp(6));activity.feed.addView(day,params);
  }
  /** A brief tint so the eye finds the message a search result opened. */
  static void highlight(MainActivity activity,View row){
    int from=activity.theme.accent&0x55FFFFFF;android.animation.ValueAnimator fade=android.animation.ValueAnimator.ofArgb(from,from&0x00FFFFFF);fade.setStartDelay(700);fade.setDuration(1300);
    row.setBackgroundColor(from);fade.addUpdateListener(a->row.setBackgroundColor((Integer)a.getAnimatedValue()));
    fade.addListener(new android.animation.AnimatorListenerAdapter(){@Override public void onAnimationEnd(android.animation.Animator a){row.setBackgroundColor(Color.TRANSPARENT);}});fade.start();
  }
}
