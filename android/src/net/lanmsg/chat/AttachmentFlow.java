package net.lanmsg.chat;

import android.app.AlertDialog;
import android.content.ClipData;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.net.Uri;
import android.provider.MediaStore;
import android.view.View;
import android.widget.Button;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.Toast;
import java.io.*;
import java.util.Locale;
import java.util.UUID;

/** Picking, preparing, previewing, downloading and exporting a chat attachment. */
final class AttachmentFlow {
  private AttachmentFlow(){}
  static void pickFastFile(MainActivity activity){if(activity.selected==null||activity.send==null||!activity.send.isEnabled())return;activity.attachmentTarget=activity.selected;Intent intent=new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*").addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION);try{activity.startActivityForResult(intent,46);}catch(Exception error){activity.problem(error);}}
  // `photo` here means "media" (the gallery icon): a picture or a video, same single picker
  // Messenger itself offers, rather than two separate photo/video pickers. `false` (the File
  // entry, folded under the "+" menu) stays unrestricted, as it always was.
  static void pickFile(MainActivity activity,boolean photo){PeerEngine e=activity.engine();if(e==null||activity.selected==null)return;if(activity.send!=null&&!activity.send.isEnabled()){Toast.makeText(activity,"Verify this contact first.",Toast.LENGTH_LONG).show();return;}activity.attachmentTarget=activity.selected;Intent intent=new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*");if(photo)intent.putExtra(Intent.EXTRA_MIME_TYPES,new String[]{"image/*","video/*"});try{activity.startActivityForResult(intent,photo?41:42);}catch(Exception error){activity.problem(error);}}
  static void capturePhoto(MainActivity activity){if(!activity.ensureAttachmentCamera(false))return;if(activity.selected==null||activity.send==null||!activity.send.isEnabled()){Toast.makeText(activity,"Verify this contact first.",Toast.LENGTH_LONG).show();return;}try{activity.attachmentTarget=activity.selected;activity.cameraFile=new File(activity.getCacheDir(),"camera-"+UUID.randomUUID()+".jpg");activity.cameraUri=Uri.parse("content://"+activity.getPackageName()+".camera/capture/"+activity.cameraFile.getName());Intent intent=new Intent(MediaStore.ACTION_IMAGE_CAPTURE).putExtra(MediaStore.EXTRA_OUTPUT,activity.cameraUri).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION);intent.setClipData(android.content.ClipData.newRawUri("Camera photo",activity.cameraUri));activity.startActivityForResult(intent,44);}catch(Exception error){if(activity.cameraFile!=null)activity.cameraFile.delete();activity.problem(error);}}
  // Mirrors capturePhoto exactly, one new request code (48) and a .mp4 target instead of .jpg --
  // CameraAttachmentProvider accepts either extension for the same reason (one provider, two
  // capture targets). No custom in-app camera screen: this still hands off to the system camera
  // app, same as the photo path already did, just asking it to record instead of shoot.
  static void captureVideo(MainActivity activity){if(!activity.ensureAttachmentCamera(true))return;if(activity.selected==null||activity.send==null||!activity.send.isEnabled()){Toast.makeText(activity,"Verify this contact first.",Toast.LENGTH_LONG).show();return;}try{activity.attachmentTarget=activity.selected;activity.cameraFile=new File(activity.getCacheDir(),"camera-"+UUID.randomUUID()+".mp4");activity.cameraUri=Uri.parse("content://"+activity.getPackageName()+".camera/capture/"+activity.cameraFile.getName());Intent intent=new Intent(MediaStore.ACTION_VIDEO_CAPTURE).putExtra(MediaStore.EXTRA_OUTPUT,activity.cameraUri).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION);intent.setClipData(android.content.ClipData.newRawUri("Camera video",activity.cameraUri));activity.startActivityForResult(intent,48);}catch(Exception error){if(activity.cameraFile!=null)activity.cameraFile.delete();activity.problem(error);}}
  // The camera icon offers Photo or Video first, Messenger-style, rather than being a single
  // fixed action -- each choice launches the matching system-camera intent above.
  static void chooseCameraMode(MainActivity activity){
    new AlertDialog.Builder(activity).setTitle("Camera").setItems(new CharSequence[]{"Take photo","Record video"},(d,which)->{if(which==0)capturePhoto(activity);else captureVideo(activity);}).show();
  }
  static void exportFile(MainActivity activity,PeerEngine.Message message){activity.exportMessage=message;try{activity.startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("application/octet-stream").putExtra(Intent.EXTRA_TITLE,message.fileName),43);}catch(Exception error){activity.problem(error);}}
  static void fileAction(MainActivity activity,PeerEngine.Message message){
    PeerEngine e=activity.engine();if(e==null)return;
    if(e.downloading(message)){e.cancelDownload(message);return;}
    String saved=e.savedDestination(message);
    if(!saved.isEmpty()){
      try{Uri uri=Uri.parse(saved);String type=activity.getContentResolver().getType(uri);
        int dot=message.fileName.lastIndexOf('.');if((type==null||type.equals("application/octet-stream"))&&dot>=0)type=android.webkit.MimeTypeMap.getSingleton().getMimeTypeFromExtension(message.fileName.substring(dot+1).toLowerCase(Locale.ROOT));
        Intent open=new Intent(Intent.ACTION_VIEW).setDataAndType(uri,type==null?"application/octet-stream":type).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        open.setClipData(ClipData.newRawUri(message.fileName,uri));activity.startActivity(Intent.createChooser(open,"Open file"));
      }catch(Exception failure){activity.problem(failure);}return;
    }
    if(e.hasAttachment(message)&&PeerEngine.isImageAttachment(message)){previewImage(activity,message);return;}
    if(activity.host==null||!"Online".equals(activity.host.state)){Toast.makeText(activity,"Go online to download this file.",Toast.LENGTH_SHORT).show();return;}
    String pending=e.pendingDestination(message);
    if(!pending.isEmpty()){startDirectDownload(activity,message,pending);return;}
    activity.exportMessage=message;
    try{activity.startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("application/octet-stream").putExtra(Intent.EXTRA_TITLE,message.fileName).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION),47);}catch(Exception failure){activity.problem(failure);}
  }
  static void startDirectDownload(MainActivity activity,PeerEngine.Message message,String reference){
    PeerEngine e=activity.engine();if(e==null)return;
    new Thread(()->{activity.ui.postDelayed(()->activity.render(),100);try{e.downloadTo(message,reference);}catch(Exception failure){activity.ui.post(()->activity.problem(failure));}finally{activity.ui.post(()->{activity.lastSignature="";activity.render();});}},"lan-direct-download").start();
  }
  static byte[] readLimited(InputStream in)throws IOException{try(ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] buffer=new byte[65536];int n;while((n=in.read(buffer))!=-1){if(out.size()+n>PeerEngine.MAX_FILE_SIZE)throw new IOException("Files must be "+(PeerEngine.MAX_FILE_SIZE/1024/1024)+" MB or smaller.");out.write(buffer,0,n);}return out.toByteArray();}}
  /** A picked or shared document takes the place of the unsent one at once. Until it is ready nothing
   *  can be sent, so words meant for it never leave with the file before it. Call on the UI thread. */
  static void choose(MainActivity activity,String target,Uri uri,boolean fastMode){
    clearPendingAttachment(activity);int turn=activity.attachmentTurn;activity.preparingAttachment=true;activity.pendingAttachmentTarget=target;renderPendingAttachment(activity);
    new Thread(()->{try{preparePicked(activity,target,uri,fastMode,turn);}catch(Exception error){activity.ui.post(()->{if(activity.isDestroyed()||turn!=activity.attachmentTurn)return;clearPendingAttachment(activity);activity.problem(error);});}},"lan-attachment").start();
  }
  /** Reads the name and size, applies the size limit and copies the content, so what is sent is what
   *  was chosen even when the original changes. A fast file stays a reference to the original, as its
   *  label says. Blocking provider calls. */
  private static void preparePicked(MainActivity activity,String target,Uri uri,boolean fastMode,int turn)throws Exception {
    String name="attachment";long size=-1;
    try(android.database.Cursor cursor=activity.getContentResolver().query(uri,new String[]{android.provider.OpenableColumns.DISPLAY_NAME,android.provider.OpenableColumns.SIZE},null,null,null)){
      if(cursor!=null&&cursor.moveToFirst()){name=cursor.getString(0);int sizeIndex=cursor.getColumnIndex(android.provider.OpenableColumns.SIZE);if(sizeIndex>=0&&!cursor.isNull(sizeIndex))size=cursor.getLong(sizeIndex);}
    }
    if(name==null)name="attachment";
    long limit=fastMode?PeerEngine.MAX_FAST_FILE_SIZE:PeerEngine.MAX_FILE_SIZE;
    if(size>limit)throw new IOException(fastMode?"Fast transfer limit is 1 TiB.":"Files must be 1 GiB or smaller.");
    if(fastMode){activity.getContentResolver().takePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);if(size<0){size=0;try(InputStream in=activity.getContentResolver().openInputStream(uri)){if(in==null)throw new IOException("Cannot open attachment");byte[] buffer=new byte[262144];int n;while((n=in.read(buffer))!=-1){size+=n;if(size>limit)throw new IOException("File too large");}}}ready(activity,target,name,uri,size,null,true,turn);return;}
    if(size>activity.getCacheDir().getUsableSpace())throw new IOException("Not enough free space to prepare this file.");
    File tmp=File.createTempFile("attachment-",".tmp",activity.getCacheDir());long count=0;
    try(InputStream in=activity.getContentResolver().openInputStream(uri);OutputStream out=new FileOutputStream(tmp)){
      if(in==null)throw new IOException("Cannot open attachment");byte[] buffer=new byte[262144];int n;
      while((n=in.read(buffer))!=-1){if(turn!=activity.attachmentTurn){tmp.delete();return;}count+=n;if(count>limit)throw new IOException("Files must be 1 GiB or smaller.");out.write(buffer,0,n);}
    }catch(Exception error){tmp.delete();throw error;}
    ready(activity,target,name,Uri.fromFile(tmp),count,tmp,false,turn);
  }
  /** Unsent files of an Activity that ended without cleaning up, such as when the system stopped it. */
  static void cleanDrafts(MainActivity activity,long olderThanMs){
    long now=System.currentTimeMillis();File[] old=activity.getCacheDir().listFiles((dir,name)->name.startsWith("attachment-")||name.startsWith("attach-")||name.startsWith("camera-"));
    if(old!=null)for(File file:old)if(now-file.lastModified()>=olderThanMs)file.delete();
  }
  static void prepareAttachment(MainActivity activity,String target,String name,Uri uri,long size,File cameraFileForCleanup){ready(activity,target,name,uri,size,cameraFileForCleanup,false,-1);}
  /** turn: the choice this file belongs to; a later choice, or leaving the chat, makes it stale. */
  private static void ready(MainActivity activity,String target,String name,Uri uri,long size,File cameraFileForCleanup,boolean fast,int turn){activity.ui.post(()->{if(activity.isDestroyed()||!target.equals(activity.selected)||turn>=0&&turn!=activity.attachmentTurn){if(cameraFileForCleanup!=null)cameraFileForCleanup.delete();return;}clearPendingAttachment(activity);activity.pendingFast=fast;activity.pendingAttachmentUri=uri;activity.pendingAttachmentSize=size;activity.pendingCameraFile=cameraFileForCleanup;activity.pendingAttachmentName=ordinaryName(name);activity.pendingAttachmentTarget=target;renderPendingAttachment(activity);if(activity.composer!=null)activity.composer.requestFocus();Toast.makeText(activity,"Ready to send",Toast.LENGTH_SHORT).show();});}
  // A file that happens to carry the call-history name would show as a call instead of a file.
  static String ordinaryName(String name){String safe=PeerEngine.safeFileName(name);return CallLogMarker.tryParse(safe)==null?safe:safe+".txt";}
  // Fallback path only, for the rare picker that doesn't report a usable size (see above) —
  // small enough already (bounded by MAX_FILE_SIZE) that keeping it as bytes is fine; written to
  // a private cache file so the rest of the send pipeline can treat it like any other Uri source.
  static void prepareAttachmentBytes(MainActivity activity,String target,String name,byte[] bytes)throws IOException{
    File tmp=new File(activity.getCacheDir(),"attach-"+UUID.randomUUID());
    try(FileOutputStream out=new FileOutputStream(tmp)){out.write(bytes);}
    prepareAttachment(activity,target,name,Uri.fromFile(tmp),bytes.length,tmp);
  }
  static void renderPendingAttachment(MainActivity activity){
    activity.refreshSendIcon();
    if(activity.attachmentDraft==null)return;activity.releaseImages(activity.attachmentDraft);activity.attachmentDraft.removeAllViews();
    if(activity.pendingAttachmentUri==null&&!activity.preparingAttachment)return;
    activity.attachmentDraft.setPadding(activity.dp(10),activity.dp(6),activity.dp(10),activity.dp(6));activity.attachmentDraft.setBackground(activity.bg(activity.theme.draft));
    if(activity.preparingAttachment){android.widget.TextView wait=activity.label("Preparing file…",14);wait.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);activity.attachmentDraft.addView(wait);Button stop=activity.button("Cancel");stop.setOnClickListener(v->clearPendingAttachment(activity));activity.attachmentDraft.addView(stop);return;}
    activity.attachmentDraft.addView(activity.label(activity.pendingAttachmentName+"  ·  "+MainActivity.formatSize(activity.pendingAttachmentSize)+(activity.pendingFast?"\nFast transfer · unencrypted · keep original until downloaded":"\nReady to send"),14));
    Button remove=activity.button("Remove");remove.setOnClickListener(v->clearPendingAttachment(activity));activity.attachmentDraft.addView(remove);
    // Decoding even a small thumbnail is still blocking I/O — off the UI thread, then posted back
    // only if this is still the pending attachment (the user may have picked something else, or
    // sent/cleared it, by the time the decode finishes).
    if(PeerEngine.isVideoFile(activity.pendingAttachmentName)){
      // A video draft is still a plain picked/captured file at this point — never encrypted or
      // stored yet — so the frame comes straight from the content Uri via MediaMetadataRetriever,
      // not from MediaCard's decrypt-then-extract path (that's for an already-sent attachment).
      // No size cap, matching the user's earlier "no cap" decision for video thumbnails generally:
      // extracting one frame seeks rather than reading the whole file into memory.
      final Uri uri=activity.pendingAttachmentUri;final String forName=activity.pendingAttachmentName;
      new Thread(()->{
        Bitmap frame=null;
        android.media.MediaMetadataRetriever retriever=new android.media.MediaMetadataRetriever();
        try{retriever.setDataSource(activity,uri);frame=retriever.getFrameAtTime(0);}catch(Exception ignored){}
        finally{try{retriever.release();}catch(Exception ignored){}}
        if(frame==null)return;
        final Bitmap finalFrame=frame;
        activity.ui.post(()->{
          if(uri!=activity.pendingAttachmentUri||activity.attachmentDraft==null){finalFrame.recycle();return;}
          android.widget.FrameLayout holder=new android.widget.FrameLayout(activity);
          ImageView image=new ImageView(activity);image.setImageBitmap(finalFrame);image.setScaleType(ImageView.ScaleType.CENTER_CROP);image.setAdjustViewBounds(false);image.setBackground(activity.bg(activity.theme.media));image.setClipToOutline(true);image.setContentDescription("Preview "+forName);
          holder.addView(image,new LinearLayout.LayoutParams(-1,activity.dp(170)));
          View playDisc=activity.circle("▶",Color.argb(170,0,0,0),48,18);
          android.widget.FrameLayout.LayoutParams discParams=new android.widget.FrameLayout.LayoutParams(activity.dp(48),activity.dp(48),android.view.Gravity.CENTER);
          holder.addView(playDisc,discParams);
          holder.setOnClickListener(v->previewFrame(activity,finalFrame,forName));
          activity.attachmentDraft.addView(holder,0);
        });
      },"lan-draft-video-thumbnail").start();
    }else if(activity.pendingAttachmentSize>0&&activity.pendingAttachmentSize<=MainActivity.THUMBNAIL_PREVIEW_CAP){
      final Uri uri=activity.pendingAttachmentUri;final String forName=activity.pendingAttachmentName;
      new Thread(()->{
        byte[] bytes=null;try(InputStream in=activity.getContentResolver().openInputStream(uri)){if(in!=null)bytes=readLimited(in);}catch(Exception ignored){}
        Bitmap bitmap=bytes!=null?activity.inlineBitmap(bytes):null;
        if(bitmap==null)return;
        final byte[] previewBytes=bytes;
        activity.ui.post(()->{
          if(uri!=activity.pendingAttachmentUri||activity.attachmentDraft==null){bitmap.recycle();return;}
          ImageView image=new ImageView(activity);image.setImageBitmap(bitmap);image.setScaleType(ImageView.ScaleType.CENTER_CROP);image.setLayoutParams(new LinearLayout.LayoutParams(-1,activity.dp(170)));image.setBackground(activity.bg(activity.theme.media));image.setClipToOutline(true);image.setContentDescription("Preview "+forName);image.setOnClickListener(v->previewBytes(activity,previewBytes,forName));activity.attachmentDraft.addView(image,0);
        });
      },"lan-draft-thumbnail").start();
    }
  }
  // The pre-send video draft preview is a single already-decoded frame shared with the draft's
  // own ImageView (unlike previewBytes, which owns and recycles its own decode) -- so this never
  // recycles it, since the draft row is still showing the same Bitmap underneath the dialog.
  static void previewFrame(MainActivity activity,Bitmap frame,String name){
    ImageView image=new ImageView(activity);image.setImageBitmap(frame);image.setAdjustViewBounds(true);image.setMaxHeight(activity.dp(500));
    new AlertDialog.Builder(activity).setTitle(name).setView(image).setPositiveButton("Close",null).show();
  }
  static void clearPendingAttachment(MainActivity activity){activity.attachmentTurn++;activity.preparingAttachment=false;if(activity.pendingCameraFile!=null){/* A send in progress still reads its file and removes it afterwards. */if(!activity.pendingCameraFile.equals(activity.sendingFile))activity.pendingCameraFile.delete();activity.pendingCameraFile=null;}activity.pendingAttachmentUri=null;activity.pendingAttachmentSize=0;activity.pendingAttachmentName="";activity.pendingAttachmentTarget=null;if(activity.attachmentDraft!=null){activity.releaseImages(activity.attachmentDraft);activity.attachmentDraft.removeAllViews();}activity.refreshSendIcon();}
  // The fullscreen preview for an already-available photo or video-frame attachment. Messenger-
  // style: the picture plus one explicit download control (a down-arrow), not a button row full
  // of text — "Save"/"Export" already exists as exportFile, this just gives it a visible home
  // on the view the user actually opened the attachment from.
  static void previewImage(MainActivity activity,PeerEngine.Message message){PeerEngine e=activity.engine();if(e==null)return;new Thread(()->{try{byte[] bytes=e.readAttachment(message);BitmapFactory.Options options=new BitmapFactory.Options();options.inJustDecodeBounds=true;BitmapFactory.decodeByteArray(bytes,0,bytes.length,options);if(options.outWidth<=0||options.outHeight<=0)throw new IOException("Not a supported image. Use Save file.");options.inSampleSize=1;while(options.outWidth/options.inSampleSize>1600||options.outHeight/options.inSampleSize>1600)options.inSampleSize*=2;options.inJustDecodeBounds=false;final Bitmap bitmap=BitmapFactory.decodeByteArray(bytes,0,bytes.length,options);if(bitmap==null)throw new IOException("Cannot preview image");activity.ui.post(()->{if(activity.isFinishing()||activity.isDestroyed()){bitmap.recycle();return;}ImageView image=new ImageView(activity);image.setImageBitmap(bitmap);image.setAdjustViewBounds(true);image.setMaxHeight(activity.dp(500));AlertDialog dialog=new AlertDialog.Builder(activity).setTitle(message.fileName).setView(image).setPositiveButton("Close",null).setNeutralButton("⬇ Download",null).create();dialog.setOnShowListener(d->dialog.getButton(AlertDialog.BUTTON_NEUTRAL).setOnClickListener(v->{exportFile(activity,message);dialog.dismiss();}));dialog.setOnDismissListener(d->{image.setImageDrawable(null);bitmap.recycle();});dialog.show();});}catch(Exception error){activity.ui.post(()->activity.problem(error));}},"lan-image-preview").start();}
  // Fullscreen view for a video attachment: double-tapping its inline thumbnail opens this. A
  // real playable VideoView with the standard Android transport controls (play/pause/seek,
  // tap-to-show), not a static frame -- a static picture is what a photo's previewImage shows
  // because a photo has no "play" to offer; a video does, so a fullscreen view that only showed
  // a frame was indistinguishable from a photo, which is exactly what the user flagged. Playback
  // stops when the dialog is dismissed by any path (Close, Download, back, outside tap).
  static void previewVideo(MainActivity activity,PeerEngine.Message message){
    PeerEngine e=activity.engine();if(e==null)return;
    new Thread(()->{
      File decoded;
      try{decoded=MediaCard.decryptedVideoFile(activity,e,message);}
      catch(Exception error){activity.ui.post(()->activity.problem(error));return;}
      activity.ui.post(()->{
        if(activity.isFinishing()||activity.isDestroyed())return;
        android.widget.VideoView video=new android.widget.VideoView(activity);
        video.setLayoutParams(new android.widget.FrameLayout.LayoutParams(android.widget.FrameLayout.LayoutParams.MATCH_PARENT,activity.dp(400)));
        android.widget.MediaController controller=new android.widget.MediaController(activity);
        controller.setAnchorView(video);video.setMediaController(controller);
        video.setVideoPath(decoded.getAbsolutePath());
        AlertDialog dialog=new AlertDialog.Builder(activity).setTitle(message.fileName).setView(video).setPositiveButton("Close",null).setNeutralButton("⬇ Download",null).create();
        dialog.setOnShowListener(d->{
          dialog.getButton(AlertDialog.BUTTON_NEUTRAL).setOnClickListener(v->{exportFile(activity,message);dialog.dismiss();});
          video.start();
        });
        dialog.setOnDismissListener(d->{try{video.stopPlayback();}catch(Exception ignored){}});
        dialog.show();
      });
    },"lan-video-preview").start();
  }
  static void previewBytes(MainActivity activity,byte[] bytes,String name){new Thread(()->{try{BitmapFactory.Options options=new BitmapFactory.Options();options.inJustDecodeBounds=true;BitmapFactory.decodeByteArray(bytes,0,bytes.length,options);if(options.outWidth<=0||options.outHeight<=0)throw new IOException("This file is not a supported image.");options.inSampleSize=1;while(options.outWidth/options.inSampleSize>1600||options.outHeight/options.inSampleSize>1600)options.inSampleSize*=2;options.inJustDecodeBounds=false;final Bitmap bitmap=BitmapFactory.decodeByteArray(bytes,0,bytes.length,options);if(bitmap==null)throw new IOException("Cannot preview image");activity.ui.post(()->{ImageView image=new ImageView(activity);image.setImageBitmap(bitmap);image.setAdjustViewBounds(true);image.setMaxHeight(activity.dp(500));AlertDialog dialog=new AlertDialog.Builder(activity).setTitle(name).setView(image).setPositiveButton("Close",null).create();dialog.setOnDismissListener(d->{image.setImageDrawable(null);bitmap.recycle();});dialog.show();});}catch(Exception error){activity.ui.post(()->activity.problem(error));}},"lan-draft-preview").start();}
}
