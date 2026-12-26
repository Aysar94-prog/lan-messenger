package net.lanmsg.chat;

import android.content.*;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.*;

/** Grants another app temporary access to one app-private file: a camera capture target, or a copy
 *  made for the share sheet. Both live in the cache under names this app generated. */
public final class CameraAttachmentProvider extends ContentProvider {
  @Override public boolean onCreate(){return true;}
  // Accepts both a photo capture (.jpg) and a video capture (.mp4) target -- the same provider
  // grants the system camera app temporary write access to either, keyed only by this app's own
  // generated cache filename, never by anything the caller supplies.
  File file(Uri uri)throws FileNotFoundException {if(shared(uri))return sharedFile(uri);String name=uri.getLastPathSegment();if(name==null||!name.matches("camera-[0-9a-fA-F-]{36}\\.(jpg|mp4)"))throw new FileNotFoundException("Invalid camera target");File file=new File(getContext().getCacheDir(),name);try{if(!file.getCanonicalFile().getParentFile().equals(getContext().getCacheDir().getCanonicalFile()))throw new FileNotFoundException("Invalid camera target");}catch(IOException e){throw new FileNotFoundException("Invalid camera target");}return file;}
  static boolean shared(Uri uri){return uri.getPathSegments().size()==3&&"shared".equals(uri.getPathSegments().get(0));}
  // /shared/<random id>/<file name>, read only. The name must already be in its safe form, so it
  // cannot name another folder, and the resolved path is checked again below.
  File sharedFile(Uri uri)throws FileNotFoundException {
    String id=uri.getPathSegments().get(1),name=uri.getPathSegments().get(2);
    if(!PeerEngine.uuid(id)||!name.equals(PeerEngine.safeFileName(name)))throw new FileNotFoundException("Invalid shared file");
    File folder=new File(new File(getContext().getCacheDir(),"shared"),id),file=new File(folder,name);
    try{if(!file.getCanonicalFile().getParentFile().equals(folder.getCanonicalFile())||!file.isFile())throw new FileNotFoundException("Invalid shared file");}catch(IOException e){throw new FileNotFoundException("Invalid shared file");}return file;
  }
  static String typeOf(String name){int dot=name.lastIndexOf('.');String type=dot<0?null:android.webkit.MimeTypeMap.getSingleton().getMimeTypeFromExtension(name.substring(dot+1).toLowerCase(java.util.Locale.ROOT));return type==null?"application/octet-stream":type;}
  @Override public ParcelFileDescriptor openFile(Uri uri,String mode)throws FileNotFoundException {if(shared(uri)&&!mode.equals("r"))throw new FileNotFoundException("Read only");File file=file(uri);int flags=mode.contains("w")?ParcelFileDescriptor.MODE_CREATE|ParcelFileDescriptor.MODE_READ_WRITE|ParcelFileDescriptor.MODE_TRUNCATE:ParcelFileDescriptor.MODE_READ_ONLY;return ParcelFileDescriptor.open(file,flags);}
  @Override public String getType(Uri uri){String name=uri.getLastPathSegment();if(shared(uri))return typeOf(name);return name!=null&&name.endsWith(".mp4")?"video/mp4":"image/jpeg";}
  @Override public Cursor query(Uri uri,String[] projection,String selection,String[] args,String sort){File file;try{file=file(uri);}catch(Exception e){return null;}String[] columns=projection==null?new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE}:projection;MatrixCursor result=new MatrixCursor(columns,1);MatrixCursor.RowBuilder row=result.newRow();for(String column:columns){if(OpenableColumns.DISPLAY_NAME.equals(column))row.add(file.getName());else if(OpenableColumns.SIZE.equals(column))row.add(file.length());else row.add(null);}return result;}
  @Override public int delete(Uri uri,String selection,String[] args){if(shared(uri))return 0;try{return file(uri).delete()?1:0;}catch(Exception e){return 0;}}
  @Override public Uri insert(Uri uri,ContentValues values){throw new UnsupportedOperationException();}
  @Override public int update(Uri uri,ContentValues values,String selection,String[] args){throw new UnsupportedOperationException();}
}
