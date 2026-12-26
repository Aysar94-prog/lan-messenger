package net.lanmsg.chat;

import java.io.IOException;
import java.util.*;

/** Messages from this device that somebody has not received yet: who they wait for, why, and how to
 *  take them back. Windows has the same rules in its own WaitingMessages.cs. */
final class WaitingMessages {
  private WaitingMessages(){}
  enum Reason{
    SENDING("sending now"),NOT_A_CONTACT("no longer in your contacts"),KEY_CHANGED("security key changed"),NOT_VERIFIED("not verified"),
    NOT_IN_GROUP("no longer in this group"),THIS_DEVICE_OFFLINE("this device is offline"),OFFLINE("offline"),
    NOT_VERIFIED_BY_THEM("online, but has not verified this device yet"),REFUSED("online, but did not confirm it"),TRYING("connecting");
    final String words;Reason(String words){this.words=words;}
  }
  static final class Recipient {
    final String id,name;final Reason reason;
    Recipient(String id,String name,Reason reason){this.id=id;this.name=name;this.reason=reason;}
  }
  static final class Item {
    final PeerEngine.Message message;final String conversation,name;final List<Recipient> waiting=new ArrayList<>();
    /** Members who confirmed a group message. */
    int reached;
    /** A send was cut off after the message left, or a member picked it up from this device by group
     *  sync, so somebody may have it already. */
    boolean unconfirmed;
    /** It was already waiting when the app started, so a cut-off send may have been forgotten. */
    boolean earlier;
    Item(PeerEngine.Message message,String conversation,String name){this.message=message;this.conversation=conversation;this.name=name;}
    boolean group(){return !message.groupId.isEmpty();}
    boolean canEdit(){return message.fileName.isEmpty();}
    boolean attention(){for(Recipient r:waiting)if(r.reason==Reason.NOT_A_CONTACT||r.reason==Reason.KEY_CHANGED||r.reason==Reason.NOT_VERIFIED||r.reason==Reason.NOT_IN_GROUP||r.reason==Reason.NOT_VERIFIED_BY_THEM||r.reason==Reason.REFUSED)return true;return false;}
    String detail(){
      if(!group())return waiting.get(0).name+": "+waiting.get(0).reason.words;
      boolean same=true;for(Recipient r:waiting)same&=r.reason==waiting.get(0).reason;
      List<String> names=new ArrayList<>();for(Recipient r:waiting)names.add(same?r.name:r.name+" ("+r.reason.words+")");
      return (reached>0?reached+" of "+(reached+waiting.size())+" have it. ":"")+"Waiting for "+String.join(", ",names)+(same?" ("+waiting.get(0).reason.words+")":"");
    }
    /** What removing it really does. Members of a group pass messages on to each other, so once one
     *  of them has it this device can no longer stop it. */
    String consequence(){
      String file=!message.fileName.isEmpty()&&(reached>0||unconfirmed||earlier)?" Anyone who has not downloaded the file yet may no longer be able to.":"";
      if(!group())return unconfirmed?"The last attempt was cut off, so "+name+" may already have it. It will not be sent again."+file:earlier?name+" has not confirmed receiving it, but it may already have arrived. It will not be sent again."+file:name+" has not received it and will not get it.";
      if(reached>0)return reached+" of "+(reached+waiting.size())+" members already have it and keep it. This device stops sending it, but their devices can still pass it on to the rest."+file;
      if(unconfirmed)return "A member may already have it. This device stops sending it, but a device that has it can still pass it on to the rest."+file;
      if(earlier)return "Nobody in the group has confirmed receiving it, but a member may already have it. This device stops sending it, but a device that has it can still pass it on."+file;
      return "Nobody in the group has received it, so nobody will get it.";
    }
  }

  private static String key(String id,String to){return id+"/"+to;}
  /** Claims one send in the same step that checks the message still exists, so a message is either
   *  taken back before it leaves or reported as being sent. relay: a group member asked for what it
   *  is missing, so there may be no row of its own. */
  static boolean beginSend(PeerEngine e,String id,String to,boolean relay){
    synchronized(e){
      boolean exists=false;for(PeerEngine.Message m:e.messages)if(m.from.equals(e.id)&&m.id.equals(id)&&(relay||m.to.equals(to))){exists=true;break;}
      if(!exists||e.cancelling.contains(id))return false;
      e.sendingNow.add(key(id,to));e.unconfirmed.add(key(id,to));return true;
    }
  }
  static void endSend(PeerEngine e,String id,String to,boolean confirmed){synchronized(e){e.sendingNow.remove(key(id,to));if(confirmed){e.unconfirmed.remove(key(id,to));e.refused.remove(key(id,to));}}}
  /** Reads the answer that follows the greeting. */
  static boolean ready(PeerEngine e,String peerId,String answer){synchronized(e){if(answer.equals("LM4\tPAIR"))e.notVerifiedByThem.add(peerId);else if(answer.equals("LM4\tREADY"))e.notVerifiedByThem.remove(peerId);}return answer.equals("LM4\tREADY");}
  static void refused(PeerEngine e,String id,String to){synchronized(e){e.refused.put(key(id,to),++e.refusals);}}

  /** Messages rather than recipients: one group message to five absent people is one entry. */
  static int count(PeerEngine e){synchronized(e){Set<String> ids=null;for(PeerEngine.Message m:e.messages)if(m.status.equals("Queued")&&m.from.equals(e.id)){if(ids==null)ids=new HashSet<>();ids.add(m.id);}return ids==null?0:ids.size();}}

  /** Newest first. */
  static List<Item> list(PeerEngine e){
    synchronized(e){
      Set<String> ids=new HashSet<>();for(PeerEngine.Message m:e.messages)if(m.status.equals("Queued")&&m.from.equals(e.id))ids.add(m.id);
      e.unconfirmed.removeIf(key->!ids.contains(key.substring(0,key.indexOf('/')))&&!e.sendingNow.contains(key));
      e.refused.keySet().removeIf(key->!ids.contains(key.substring(0,key.indexOf('/'))));
      Map<String,Item> found=new LinkedHashMap<>();
      if(!ids.isEmpty())for(PeerEngine.Message m:e.messages)if(m.from.equals(e.id)&&ids.contains(m.id)){
        Item item=found.get(m.id);if(item==null){String conversation=m.groupId.isEmpty()?m.to:m.groupId;found.put(m.id,item=new Item(m.copy(),conversation,distinctName(e,conversation)));item.earlier=e.fromEarlierRun.contains(m.id);}
        if(m.status.equals("Queued"))item.waiting.add(new Recipient(m.to,distinctName(e,m.to),why(e,m)));else item.reached++;
      }
      for(String key:e.unconfirmed){Item item=found.get(key.substring(0,key.indexOf('/')));if(item!=null)item.unconfirmed=true;}
      List<Item> result=new ArrayList<>(found.values());result.sort((a,b)->Long.compare(b.message.time,a.message.time));return result;
    }
  }
  static Item find(PeerEngine e,String id){for(Item item:list(e))if(item.message.id.equals(id))return item;return null;}
  /** Two contacts or groups can carry the same name; the short id is what tells them apart. */
  static String distinctName(PeerEngine e,String id){
    synchronized(e){
      String name=e.displayName(id);boolean twin=false;for(PeerEngine.Peer p:e.peers.values())twin|=!p.id.equals(id)&&p.name.equals(name);for(PeerEngine.Group g:e.groups.values())twin|=!g.id.equals(id)&&g.name.equals(name);
      return twin?name+" · "+id.substring(0,Math.min(8,id.length())):name;
    }
  }
  private static Reason why(PeerEngine e,PeerEngine.Message m){
    if(e.sendingNow.contains(key(m.id,m.to)))return Reason.SENDING;
    PeerEngine.Peer peer=e.peers.get(m.to);if(peer==null)return Reason.NOT_A_CONTACT;
    if(!m.groupId.isEmpty()){PeerEngine.Group g=e.groups.get(m.groupId);if(g==null||!Arrays.asList(g.members).contains(m.to))return Reason.NOT_IN_GROUP;}
    if(peer.keyChanged())return Reason.KEY_CHANGED;if(!peer.trusted())return Reason.NOT_VERIFIED;
    if(!e.running)return Reason.THIS_DEVICE_OFFLINE;
    if(!peer.online()||!e.directPeerAllowed(peer.id,peer.host))return Reason.OFFLINE;
    return e.notVerifiedByThem.contains(m.to)?Reason.NOT_VERIFIED_BY_THEM:e.refused.containsKey(key(m.id,m.to))?Reason.REFUSED:Reason.TRYING;
  }

  /** Stops sending a message and removes it from this device. Throws only while the message is still
   *  waiting. Returns a warning when it is gone but the backup copy could not be replaced yet, or null. */
  static String cancel(PeerEngine e,String id)throws IOException{
    String busy="This message is being sent right now. Try again in a moment.";
    synchronized(e){mustWait(e,id);if(!e.cancelling.add(id))throw new IOException(busy);}
    try{
      // A send normally takes a few milliseconds, so one in progress is given a moment to end.
      for(int i=0;;i++){
        synchronized(e){boolean sending=false;for(String key:e.sendingNow)sending|=key.startsWith(id+"/");if(!sending)return remove(e,id);}
        if(i==30)throw new IOException(busy);
        try{Thread.sleep(50);}catch(InterruptedException stop){Thread.currentThread().interrupt();throw new IOException(busy);}
      }
    }finally{synchronized(e){e.cancelling.remove(id);}}
  }
  private static void mustWait(PeerEngine e,String id)throws IOException{
    for(PeerEngine.Message m:e.messages)if(m.from.equals(e.id)&&m.id.equals(id)&&m.status.equals("Queued"))return;
    throw new IOException("This message is no longer waiting. It has been delivered or removed.");
  }
  private static String remove(PeerEngine e,String id)throws IOException{
    synchronized(e){
      mustWait(e,id);
      try{e.deleteMessage(e.id,id);return null;}
      catch(IOException error){
        for(PeerEngine.Message m:e.messages)if(m.from.equals(e.id)&&m.id.equals(id))throw error;
        return "The message was removed, but the backup copy of your history could not be updated. That happens with the next change.";
      }
    }
  }
}
