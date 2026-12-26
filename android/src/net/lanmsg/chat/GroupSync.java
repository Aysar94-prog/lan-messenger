package net.lanmsg.chat;

import java.io.IOException;
import java.net.Socket;
import java.util.*;
import javax.net.ssl.SSLSocket;

/** Group membership, invitations and the SYNCREQ2/META relay that lets members catch up on history. */
final class GroupSync {
  private GroupSync(){}
  static List<PeerEngine.Group> groups(PeerEngine e){synchronized(e){ArrayList<PeerEngine.Group> result=new ArrayList<>();for(PeerEngine.Group g:e.groups.values())result.add(new PeerEngine.Group(g.id,g.owner,g.name,g.members,g.membersVersion,g.everTransferredOwnership));return result;}}
  static String displayName(PeerEngine e,String target){synchronized(e){return target.equals(e.id)?e.name:e.groups.containsKey(target)?e.groups.get(target).name:e.peers.containsKey(target)?e.peers.get(target).name:"Device "+target.substring(0,Math.min(8,target.length()));}}
  // Union of the live roster and the departed-history record, for the Members dialog — a departed
  // id no longer appears in a Group's members, so callers that want to show (and Re-invite) them
  // need this instead.
  static List<PeerEngine.KnownMember> allKnownMembers(PeerEngine e,String groupId){
    synchronized(e){
      PeerEngine.Group g=e.groups.get(groupId);ArrayList<PeerEngine.KnownMember> result=new ArrayList<>();
      if(g==null)return result;
      for(String m:g.members)result.add(new PeerEngine.KnownMember(m,true));
      HashSet<String> departed=e.departedHistory.get(groupId);
      if(departed!=null)for(String m:departed)result.add(new PeerEngine.KnownMember(m,false));
      return result;
    }
  }
  static String createGroup(PeerEngine e,String name,List<String> members)throws IOException {
    synchronized(e){
      name=name.trim();TreeSet<String> ids=new TreeSet<>(members);ids.add(e.id);
      if(name.isEmpty()||name.length()>50||ids.size()<3||ids.size()>16)throw new IOException("Name the group and select 2–15 verified contacts.");
      for(String target:ids)if(!target.equals(e.id)&&(!e.peers.containsKey(target)||!e.peers.get(target).trusted()))throw new IOException("Select verified contacts.");
      PeerEngine.Group g=new PeerEngine.Group(UUID.randomUUID().toString(),e.id,name,ids.toArray(new String[0]),0);e.groups.put(g.id,g);try{e.save();}catch(IOException ex){e.groups.remove(g.id);throw ex;}e.notifyChanged();return g.id;
    }
  }
  // Owner-side: a member has told us they left. Never gated by anyone's capability — a fact that
  // already happened, not a request the owner can refuse. Removes them from the live roster
  // (shrinking it), records them in the separate departed history, and bumps the version so
  // deliver's broadcast loop picks up every remaining active member automatically.
  static void handleLeave(PeerEngine e,String groupId,String memberId)throws IOException{
    synchronized(e){
      // Normally only the current owner accepts a LEAVE; while a handoff I started is still pending,
      // I also still accept one from anyone who hasn't caught up to it yet -- otherwise their
      // departure would be silently dropped (see PLAN-GROUP-OWNERSHIP-TRANSFER.md).
      PeerEngine.Group g=e.groups.get(groupId);if(g==null||(!g.owner.equals(e.id)&&!e.pendingOwnershipHandoff.contains(groupId)))return;
      boolean isMember=false;for(String m:g.members)if(m.equals(memberId)){isMember=true;break;}
      if(!isMember)return;
      String[] oldMembers=g.members;int oldVersion=g.membersVersion;
      ArrayList<String> kept=new ArrayList<>();for(String m:g.members)if(!m.equals(memberId))kept.add(m);
      g.members=kept.toArray(new String[0]);g.membersVersion=oldVersion+1;
      HashSet<String> set=e.departedHistory.get(groupId);if(set==null){set=new HashSet<>();e.departedHistory.put(groupId,set);}
      boolean hadHistory=set.contains(memberId);set.add(memberId);
      try{e.save();}catch(IOException ex){g.members=oldMembers;g.membersVersion=oldVersion;if(!hadHistory)set.remove(memberId);throw ex;}
    }
  }
  static boolean allowedGroup(PeerEngine e,String group,String sender){synchronized(e){PeerEngine.Group g=e.groups.get(group);return group.isEmpty()||(g!=null&&Arrays.asList(g.members).contains(e.id)&&Arrays.asList(g.members).contains(sender));}}
  static void acceptGroup(PeerEngine e,String[] a,String sender,String fingerprint)throws IOException {
    synchronized(e){
      String[] members=a[5].split(",",-1);String name=PeerEngine.dec(a[4]);List<String> ids=Arrays.asList(members);
      int version=a.length==7?Integer.parseInt(a[6]):0;
      if(!e.trusted(sender,fingerprint)||!PeerEngine.uuid(a[2])||!a[3].equals(sender)||name.trim().isEmpty()||name.length()>50||ids.size()>16||new HashSet<>(ids).size()!=ids.size()||!ids.contains(e.id)||!ids.contains(sender)||e.peers.containsKey(a[2])||a[2].equals(e.id))throw new IOException("Invalid group invitation");
      for(String member:members)if(!PeerEngine.uuid(member))throw new IOException("Invalid member");
      PeerEngine.Group old=e.groups.get(a[2]);
      if(old!=null){
        if(!old.owner.equals(sender)||!old.name.equals(name))throw new IOException("Group membership cannot be replaced");
        if(version<=old.membersVersion)return; // stale/duplicate retry; already at least this current
        String[] oldMembers=old.members;int oldVersion=old.membersVersion;
        old.members=members.clone();old.membersVersion=version;
        try{e.save();}catch(IOException ex){old.members=oldMembers;old.membersVersion=oldVersion;throw ex;}
        return;
      }
      e.groups.put(a[2],new PeerEngine.Group(a[2],sender,name,members,version));try{e.save();}catch(IOException ex){e.groups.remove(a[2]);throw ex;}
    }
  }
  // Update-only: applies only to a group the recipient already has a local record for. A stray or
  // late MEMBERSUPDATE for a group with no local record (departed, or never a member) is ignored,
  // same as an unknown group id is rejected elsewhere — only a GROUP frame ever creates a record.
  static void handleMembersUpdate(PeerEngine e,String[] a,String sender,String fingerprint)throws IOException {
    if(!PeerEngine.uuid(a[2]))throw new IOException("Invalid membership update");
    int version;try{version=Integer.parseInt(a[3]);}catch(NumberFormatException ex){throw new IOException("Invalid membership update");}
    String[] members=a[4].split(",",-1);
    // 6th field (owner) is new (ownership transfer); a 5-field frame from a pre-transfer build means
    // the owner hasn't changed. The sender is still authorized by matching the OLD (pre-adoption)
    // owner below, exactly once, for this specific update -- adopting it moves this receiver's own
    // record of who the owner is to whatever the frame says.
    String newOwner=a.length==6&&PeerEngine.uuid(a[5])?a[5]:null;
    synchronized(e){
      PeerEngine.Group old=e.groups.get(a[2]);if(old==null)return;
      if(!old.owner.equals(sender)||!e.trusted(sender,fingerprint))return;
      if(version<=old.membersVersion)return;
      List<String> ids=Arrays.asList(members);
      if(ids.size()>16||new HashSet<>(ids).size()!=ids.size()||!ids.contains(e.id)||!ids.contains(sender))return;
      for(String m:members)if(!PeerEngine.uuid(m))return;
      if(newOwner!=null&&!ids.contains(newOwner))return;
      String[] oldMembers=old.members;int oldVersion=old.membersVersion;String oldOwner=old.owner;boolean oldTransferred=old.everTransferredOwnership;
      old.members=members.clone();old.membersVersion=version;
      if(newOwner!=null){old.owner=newOwner;old.everTransferredOwnership=true;}
      try{e.save();}catch(IOException ex){old.members=oldMembers;old.membersVersion=oldVersion;old.owner=oldOwner;old.everTransferredOwnership=oldTransferred;throw ex;}
    }
  }
  // Queries a peer live, every time — a past success is never trusted as durable proof, since the
  // same device could have been downgraded, reinstalled, or restored from a backup since. Returns
  // 0 (unsupported) for any failure: unreachable, connection error, or an invalid/missing reply —
  // which is exactly how a build that's never heard of CAPS also looks from here.
  static int queryCapability(PeerEngine e,PeerEngine.Peer peer){
    try(Socket s=e.connect(peer.host,peer.port)){
      String fp=SecureIdentity.remote((SSLSocket)s);if(!e.trusted(peer.id,fp))return 0;
      PeerEngine.write(s,e.hello());String[] hello=PeerEngine.read(s).split("\t",-1);if(!e.validHello(hello)||!hello[2].equals(peer.id))return 0;
      if(!PeerEngine.read(s).equals("LM4\tREADY"))return 0;
      PeerEngine.write(s,"LM4\tCAPS");String[] reply=PeerEngine.read(s).split("\t",-1);
      if(reply.length!=3||!reply[0].equals("LM4")||!reply[1].equals("CAPS"))return 0;
      try{return Integer.parseInt(reply[2]);}catch(NumberFormatException ex){return 0;}
    }catch(Exception ex){return 0;}
  }
  // The one real membership mutation — reinviteMember and (later) accept-on-a-join-request both
  // call this and nothing else. Refuses outright (nothing mutated) unless every id that would end
  // up in members — every current active member, plus whoever's being added — answers a fresh CAPS
  // query, at this exact moment, confirming support. Never gates an incoming LEAVE.
  static void addMember(PeerEngine e,String groupId,String memberId)throws IOException {
    ArrayList<String> toCheck=new ArrayList<>();boolean needV2;
    synchronized(e){
      PeerEngine.Group g=e.groups.get(groupId);if(g==null||!g.owner.equals(e.id))throw new IOException("Only the group owner can add a member.");
      for(String m:g.members)if(m.equals(memberId))return;
      if(g.members.length>=16)throw new IOException("This group already has 16 members.");
      for(String m:g.members)toCheck.add(m);toCheck.add(memberId);
      // Once a group has ever changed owners, its MEMBERSUPDATE wire shape has permanently shifted
      // to carry the owner field -- anyone touched by a later growth must support that too, not just
      // the original (lower) bar ordinary growth alone requires.
      needV2=g.everTransferredOwnership;
    }
    for(String candidate:toCheck){
      if(candidate.equals(e.id))continue;
      PeerEngine.Peer p;synchronized(e){p=e.peers.get(candidate);}
      if(p==null)throw new IOException("Every member must already be a verified contact.");
      int v=queryCapability(e,p);
      if(v<1||(needV2&&v<2))throw new IOException("Can't change this group's membership: "+p.name+" hasn't updated to a version that supports it.");
    }
    synchronized(e){
      PeerEngine.Group g=e.groups.get(groupId);if(g==null||!g.owner.equals(e.id))throw new IOException("Only the group owner can add a member.");
      for(String m:g.members)if(m.equals(memberId))return;
      if(g.members.length>=16)throw new IOException("This group already has 16 members.");
      String[] oldMembers=g.members;int oldVersion=g.membersVersion;
      String[] newMembers=Arrays.copyOf(g.members,g.members.length+1);newMembers[g.members.length]=memberId;
      // Whether brand-new or returning, whoever's added needs a fresh first-time GROUP invite, not
      // a MEMBERSUPDATE — a returning member deleted their own local record when they left, so any
      // stale acked-version from before they left must not make deliver() think they already have a
      // live copy to merely update.
      HashMap<String,Integer> m=e.memberAcked.get(groupId);Integer oldAck=m!=null?m.remove(memberId):null;
      g.members=newMembers;g.membersVersion=oldVersion+1;
      try{e.save();}catch(IOException ex){g.members=oldMembers;g.membersVersion=oldVersion;if(oldAck!=null){if(m==null){m=new HashMap<>();e.memberAcked.put(groupId,m);}m.put(memberId,oldAck);}throw ex;}
    }
    e.notifyChanged();e.queueEpoch.incrementAndGet();e.flush();
  }
  // Owner-only: hands off ownership to another current active member. Requires everyone (not just
  // the incoming owner) to answer a fresh, live CAPS>=2 query -- once transferred, every member needs
  // to understand the owner-carrying MEMBERSUPDATE form to keep converging, not just the incoming
  // owner. Also requires nobody still awaiting their very first invite: the GROUP frame requires its
  // claimed owner to equal whoever is actually connecting, so there is no way to deliver a first-time
  // invite "on behalf of" a different owner during a pending handoff.
  // This device's own local record of who owns the group flips immediately (everyone else adopts
  // this the normal way), but it stays the delivery/leave-acceptance authority for this one group --
  // via pendingOwnershipHandoff -- until every other active member has caught up; only then does its
  // own departure (queuing LEAVE to the new owner, same as any other leave) actually happen. See
  // PLAN-GROUP-OWNERSHIP-TRANSFER.md.
  static void transferOwnership(PeerEngine e,String groupId,String newOwnerId)throws IOException {
    ArrayList<String> toCheck=new ArrayList<>();
    synchronized(e){
      PeerEngine.Group g=e.groups.get(groupId);if(g==null||!g.owner.equals(e.id))throw new IOException("Only the group owner can transfer ownership.");
      if(newOwnerId.equals(e.id)||Arrays.stream(g.members).noneMatch(newOwnerId::equals))throw new IOException("Choose another current member of the group.");
      for(String m:g.members)if(!m.equals(e.id)&&e.memberAckedVersion(groupId,m)<0)throw new IOException("Wait for every member to finish joining before transferring ownership.");
      for(String m:g.members)toCheck.add(m);
    }
    for(String candidate:toCheck){
      if(candidate.equals(e.id))continue;
      PeerEngine.Peer p;synchronized(e){p=e.peers.get(candidate);}
      if(p==null)throw new IOException("Every member must already be a verified contact.");
      if(queryCapability(e,p)<2)throw new IOException("Can't transfer ownership: "+p.name+" hasn't updated to a version that supports it.");
    }
    synchronized(e){
      PeerEngine.Group g=e.groups.get(groupId);if(g==null||!g.owner.equals(e.id))throw new IOException("Only the group owner can transfer ownership.");
      if(Arrays.stream(g.members).noneMatch(newOwnerId::equals))throw new IOException("Choose another current member of the group.");
      String oldOwner=g.owner;int oldVersion=g.membersVersion;boolean oldTransferred=g.everTransferredOwnership;
      boolean hadPending=e.pendingOwnershipHandoff.add(groupId);
      g.owner=newOwnerId;g.membersVersion=oldVersion+1;g.everTransferredOwnership=true;
      try{e.save();}catch(IOException ex){g.owner=oldOwner;g.membersVersion=oldVersion;g.everTransferredOwnership=oldTransferred;if(hadPending)e.pendingOwnershipHandoff.remove(groupId);throw ex;}
    }
    e.notifyChanged();e.queueEpoch.incrementAndGet();e.flush();
  }
  // Called after recording a member's ack for a group that might be mid ownership-handoff --
  // completes this device's own deferred departure once every other current active member has
  // caught up.
  static void checkOwnershipHandoffConvergence(PeerEngine e,String groupId)throws IOException {
    boolean converged;
    synchronized(e){
      if(!e.pendingOwnershipHandoff.contains(groupId))return;
      PeerEngine.Group g=e.groups.get(groupId);if(g==null)return;
      converged=true;for(String m:g.members)if(!m.equals(e.id)&&e.memberAckedVersion(groupId,m)<g.membersVersion){converged=false;break;}
      if(converged){boolean had=e.pendingOwnershipHandoff.remove(groupId);try{e.save();}catch(IOException ex){if(had)e.pendingOwnershipHandoff.add(groupId);throw ex;}}
    }
    if(converged)e.deleteConversation(groupId);
  }
  // A member tells which messages of the last days it has. One frame holds about 440 ids, so more than a page
  // goes as SYNCREQ3 with several KNOWN frames. A device without it (CAPS below 3) gets the newest page only and
  // offers the older messages again each time; they are ignored here, but asked for at most once a minute.
  static final int SYNC_PAGE=400,SYNC_PAGES=100,NOT_NOW=0,ONE_PAGE=1,PAGED=2;
  static final long ONE_PAGE_SYNC_MS=60_000;
  static List<String> knownIds(PeerEngine e,String group){
    LinkedHashSet<String> known=new LinkedHashSet<>();
    synchronized(e){for(PeerEngine.Message m:e.messages)if(m.groupId.equals(group)&&!m.signature.isEmpty()&&System.currentTimeMillis()<=m.time+PeerEngine.GROUP_TTL_MS)known.add(m.id);}
    return new ArrayList<>(known);
  }
  static int syncForm(PeerEngine e,PeerEngine.Peer peer,String group,int known){
    if(known<=SYNC_PAGE)return ONE_PAGE;
    if(e.pagedSync.contains(peer.id))return PAGED;
    String key=peer.id+"/"+group;Long next=e.nextOnePageSync.get(key);if(next!=null&&next>System.nanoTime()/1_000_000)return NOT_NOW;
    if(queryCapability(e,peer)>=3){e.pagedSync.add(peer.id);return PAGED;}
    e.nextOnePageSync.put(key,System.nanoTime()/1_000_000+ONE_PAGE_SYNC_MS);return ONE_PAGE;
  }
  static void writeKnown(Socket s,String group,List<String> known,int form)throws IOException {
    known=known.subList(Math.max(0,known.size()-(form==PAGED?SYNC_PAGE*SYNC_PAGES:SYNC_PAGE)),known.size());
    if(form!=PAGED){PeerEngine.write(s,"LM4\tSYNCREQ2\t"+group+"\t"+String.join(",",known));return;}
    PeerEngine.write(s,"LM4\tSYNCREQ3\t"+group+"\t"+(known.size()+SYNC_PAGE-1)/SYNC_PAGE);
    for(int at=0;at<known.size();at+=SYNC_PAGE)PeerEngine.write(s,"LM4\tKNOWN\t"+String.join(",",known.subList(at,Math.min(known.size(),at+SYNC_PAGE))));
  }
  static List<String> readKnown(Socket s,String count)throws IOException {
    int pages;try{pages=Integer.parseInt(count);}catch(NumberFormatException invalid){return null;}
    if(pages<1||pages>SYNC_PAGES)return null;
    ArrayList<String> known=new ArrayList<>();
    for(int i=0;i<pages;i++){String[] page=PeerEngine.read(s).split("\t",-1);if(page.length!=3||!page[0].equals("LM4")||!page[1].equals("KNOWN"))return null;known.addAll(Arrays.asList(page[2].split(",",-1)));}
    return known;
  }
  static void handleSync(PeerEngine e,SSLSocket s,String group,List<String> knownIds,String peerId){
    HashSet<String> known=new HashSet<>(knownIds);
    ArrayList<PeerEngine.Message> offer=new ArrayList<>();
    synchronized(e){
      if(allowedGroup(e,group,peerId)){LinkedHashSet<String> seen=new LinkedHashSet<>();for(PeerEngine.Message m:e.messages)if(m.groupId.equals(group)&&!m.signature.isEmpty()&&System.currentTimeMillis()<=m.time+PeerEngine.GROUP_TTL_MS&&!known.contains(m.id)&&seen.add(m.id))offer.add(m);}
    }
    try{
      for(PeerEngine.Message m:offer){
        boolean mine=m.from.equals(e.id);if(mine&&!WaitingMessages.beginSend(e,m.id,peerId,true))continue;
        try{
        PeerEngine.write(s,"LM4\tMETA\t"+m.id+"\t"+group+"\t"+m.from+"\t"+PeerEngine.enc(displayName(e,m.from))+"\t"+m.time+"\t"+PeerEngine.enc(m.text)+"\t"+PeerEngine.enc(m.fileName)+"\t"+m.fileSize+"\t"+m.fileHash+"\t"+m.signature);
        // Data moves only after the receiver requests FETCH.
        if(!PeerEngine.read(s).equals("LM4\tRELAYACK\t"+m.id))return;
        }finally{if(mine)WaitingMessages.endSend(e,m.id,peerId,false);}
      }
      PeerEngine.write(s,"LM4\tSYNCDONE");
    }catch(Exception ignored){}
  }
}
