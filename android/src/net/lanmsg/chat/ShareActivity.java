package net.lanmsg.chat;

import android.app.Activity;
import android.os.Bundle;
import android.widget.Toast;

/** Invisible entry point for the system share sheet. It hands over to the one MainActivity in this
 *  app's own task; receiving shares there directly would open a second copy of it inside the
 *  sending app's task, and two copies would compete for the same engine callbacks. */
public final class ShareActivity extends Activity {
  @Override protected void onCreate(Bundle state){
    super.onCreate(state);
    String problem=state!=null?null:ShareReceiver.receive(this,getIntent());
    if(problem!=null)Toast.makeText(this,problem,Toast.LENGTH_LONG).show();
    finish();
  }
}
