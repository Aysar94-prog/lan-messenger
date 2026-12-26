package net.lanmsg.chat;

import java.io.*;
import java.security.MessageDigest;
import java.util.UUID;

/** Sends an existing message to another conversation as a new message from this device. */
final class MessageForward {
  private MessageForward(){}
  static boolean allowed(PeerEngine.Message m){return CallLogMarker.tryParse(m.fileName)==null;}
  /** Blocking file and crypto work; call off the UI thread. Delivery is left to the caller's flush. */
  static void send(PeerEngine e,PeerEngine.Message m,String conversation)throws IOException {
    if(!allowed(m))throw new IOException("Call history cannot be forwarded.");
    String text=MessageText.splitQuote(m.text)[1];
    if(m.fileName.isEmpty()){e.queueLocal(conversation,text);return;}
    if(!e.hasAttachment(m))throw new IOException("Download this file before forwarding it.");
    if(m.fileSize>PeerEngine.MAX_FILE_SIZE)throw new IOException("Files over 1 GB cannot be forwarded. Send the saved copy with Fast file.");
    String id=UUID.randomUUID().toString();
    // A voice message's name carries its own message id, so it gets a new one.
    String name=VoiceMarker.tryParse(m.fileName)!=null?VoiceMarker.fileName(id):m.fileName;
    try(InputStream source=new Verified(e.openContent(m),m.fileSize,m.fileHash)){
      e.queueContentStream(conversation,text,name,source,m.fileSize,null,false,id);
    }
  }
  /** Fails on the last byte when the stored copy no longer matches what was received, so a damaged
   *  file is never passed on as if it were the original. */
  private static final class Verified extends FilterInputStream {
    private final long size;private final String hash;private final MessageDigest digest;private long total;
    Verified(InputStream source,long size,String hash)throws IOException {
      super(source);this.size=size;this.hash=hash;
      try{digest=MessageDigest.getInstance("SHA-256");}catch(java.security.GeneralSecurityException missing){source.close();throw new IOException(missing);}
      if(size==0)check();
    }
    private void check()throws IOException {if(!PeerEngine.hex(digest.digest()).equals(hash)){in.close();throw new IOException("The saved file is damaged or has changed.");}}
    @Override public int read()throws IOException {byte[] one=new byte[1];return read(one,0,1)<0?-1:one[0]&255;}
    @Override public int read(byte[] buffer,int offset,int length)throws IOException {
      int n=super.read(buffer,offset,length);if(n>0){digest.update(buffer,offset,n);total+=n;if(total==size)check();}return n;
    }
  }
}
