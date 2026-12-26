package net.lanmsg.chat;

import java.text.SimpleDateFormat;
import java.util.*;

/** Text conventions shared by the message list, the conversation preview, replies and search.
 *  windows/MessageTools.cs has the same rules; both sides must agree on the quote format because it
 *  travels as ordinary message text. No Android dependencies, so desktop tests exercise it. */
final class MessageText {
  private MessageText(){}
  static final int MAX_LENGTH=2000,EXCERPT_LENGTH=100;

  static String oneLine(String text){
    StringBuilder line=new StringBuilder(Math.min(text.length(),EXCERPT_LENGTH*2));boolean space=false;
    for(int i=0;i<text.length();i++){char c=text.charAt(i);
      if(Character.isWhitespace(c)||Character.isSpaceChar(c)||Character.isISOControl(c)){space=line.length()>0;continue;}
      if(space){line.append(' ');space=false;}
      line.append(c);
    }
    return line.toString();
  }
  private static String trimEnd(String text){int end=text.length();while(end>0&&(Character.isWhitespace(text.charAt(end-1))||Character.isSpaceChar(text.charAt(end-1))))end--;return text.substring(0,end);}
  static String cut(String text,int length){
    if(text.length()<=length)return text;
    int end=length-1;if(Character.isHighSurrogate(text.charAt(end-1)))end--;
    return trimEnd(text.substring(0,end))+"…";
  }
  static String excerpt(PeerEngine.Message m){
    if(VoiceMarker.tryParse(m.fileName)!=null)return "Voice message";
    if(!m.fileName.isEmpty())return cut(oneLine(m.fileName),EXCERPT_LENGTH);
    return cut(oneLine(splitQuote(m.text)[1]),EXCERPT_LENGTH);
  }
  static String quoteLine(String name,PeerEngine.Message m){return "> "+oneLine(name)+": "+excerpt(m);}
  /** A quote with nothing written under it is not a reply, so it is not sent, unless a file or a
   *  voice message is the answer. */
  static String reply(String quoteLine,String body,boolean file){String own=body.trim();return quoteLine==null||quoteLine.isEmpty()?own:own.isEmpty()?(file?quoteLine:own):quoteLine+"\n"+own;}
  /** {quote, body}. A leading "> " line followed by at least one more line is a quoted reply. */
  static String[] splitQuote(String text){
    if(text.startsWith("> ")){
      int end=text.indexOf('\n');
      if(end>=3){String body=text.substring(end+1).trim();if(!body.isEmpty())return new String[]{text.substring(2,end).trim(),body};}
    }
    return new String[]{"",text};
  }
  /** With a file, a quote line alone is a reply too: the file is what answers it. */
  static String[] splitQuote(PeerEngine.Message m){
    String[] parts=splitQuote(m.text);String line=m.text.trim();
    return !m.fileName.isEmpty()&&parts[0].isEmpty()&&line.length()>2&&line.startsWith("> ")&&line.indexOf('\n')<0?new String[]{line.substring(2).trim(),""}:parts;
  }

  static String callText(CallLogMarker.Info call,String peerName){
    String duration=call.connected?" · "+duration(call.durationMs):"";
    return call.isCaller?"You called "+peerName+duration:call.connected?peerName+" called you"+duration:"Missed call";
  }
  static String duration(long ms){long s=Math.max(0,ms/1000);return s>=3600?String.format(Locale.ROOT,"%d:%02d:%02d",s/3600,(s%3600)/60,s%60):String.format(Locale.ROOT,"%d:%02d",s/60,s%60);}
  /** One line for the conversation list. `sender` is empty except for other people in a group. */
  static String preview(PeerEngine.Message m,String ownId,String peerName,String sender){
    CallLogMarker.Info call=CallLogMarker.tryParse(m.fileName);if(call!=null)return callText(call,peerName);
    String text=PeerEngine.isImageAttachment(m)?"Photo":excerpt(m);
    return m.from.equals(ownId)?"You: "+text:sender.isEmpty()?text:sender+": "+text;
  }

  private static String format(String pattern,long at){return new SimpleDateFormat(pattern,Locale.ENGLISH).format(new Date(at));}
  static String time(long at){return format("HH:mm",at);}
  /** Local calendar day, comparable across years. */
  static int day(long at){Calendar c=Calendar.getInstance();c.setTimeInMillis(at);return c.get(Calendar.YEAR)*1000+c.get(Calendar.DAY_OF_YEAR);}
  static int yesterday(long now){Calendar c=Calendar.getInstance();c.setTimeInMillis(now);c.add(Calendar.DAY_OF_YEAR,-1);return day(c.getTimeInMillis());}
  static String dayLabel(long at,long now){
    int day=day(at);if(day==day(now))return "Today";if(day==yesterday(now))return "Yesterday";
    return format(day/1000==day(now)/1000?"EEEE, MMM d":"MMM d, yyyy",at);
  }
  /** Time for today, otherwise the shortest unambiguous date. */
  static String listTime(long at,long now){
    int day=day(at);if(day==day(now))return time(at);if(day==yesterday(now))return "Yesterday";
    return format(day/1000==day(now)/1000?"MMM d":"MMM d, yyyy",at);
  }
}
