package net.lanmsg.chat;

import android.content.Context;
import android.content.SharedPreferences;
import java.util.*;

/** Pinned and muted conversations. Kept on this device only and outside the message store: the file
 *  holds conversation ids, never names or message text, and an older version simply ignores it. */
final class ConversationPrefs {
  private ConversationPrefs(){}
  static final String PINNED="pinned",MUTED="muted";
  private static SharedPreferences prefs(Context context){return context.getSharedPreferences("lan_messenger_conversations",Context.MODE_PRIVATE);}
  static Set<String> read(Context context,String key){try{return new HashSet<>(prefs(context).getStringSet(key,Collections.<String>emptySet()));}catch(Exception ignored){return new HashSet<>();}}
  static boolean has(Context context,String key,String conversation){return read(context,key).contains(conversation);}
  static synchronized void set(Context context,String key,String conversation,boolean on){
    Set<String> ids=read(context,key);if(on?ids.add(conversation):ids.remove(conversation))prefs(context).edit().putStringSet(key,ids).apply();
  }
  static void forget(Context context,String conversation){set(context,PINNED,conversation,false);set(context,MUTED,conversation,false);}
  static synchronized void clear(Context context){prefs(context).edit().clear().apply();}
}
