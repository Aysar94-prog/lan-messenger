package net.lanmsg.chat;

import android.app.AlertDialog;
import android.content.Context;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.drawable.ColorDrawable;
import android.os.Build;
import android.view.View;
import android.view.Window;

/** Every colour used outside the always-dark call screen, in a light and a dark set. The platform
 *  theme is switched together with it, so dialogs, menus, switches and text fields follow. */
final class Theme {
  static final String KEY="theme";
  static final int SYSTEM=0,LIGHT_MODE=1,DARK_MODE=2;
  static final String[] NAMES={"System","Light","Dark"};

  final boolean dark;
  /** Text, secondary text, text and icons in the accent colour, and links. */
  int ink,muted,accent;
  /** Solid accent behind white text. */
  int fill;
  int header,panel,chat,surface,mine,pill,field,draft,recording,media,quote,seen,danger,online,offline,groupFill,groupText,press;
  private Theme(boolean dark){this.dark=dark;}

  static final Theme LIGHT=light(),DARK=dark();
  private static Theme light(){Theme t=new Theme(false);
    t.ink=0xFF1A1B1F;t.muted=0xFF55616F;t.accent=0xFF1D56C9;t.fill=0xFF2F6FED;
    t.header=0xFF1A2B4A;t.panel=0xFFF0F2F6;t.chat=0xFFEEF1F6;t.surface=0xFFFFFFFF;t.mine=0xFFD6E7FF;t.pill=0xFFE0E9FA;t.field=0xFFE4E8EF;
    t.draft=0xFFE3EBFA;t.recording=0xFFFFE3E3;t.media=0xFFDFE4EC;t.quote=0x141A2B4A;t.seen=0xFF1D56C9;t.danger=0xFFC62828;
    t.online=0xFF1E9E54;t.offline=0xFF8A94A3;t.groupFill=0xFF7E57C2;t.groupText=0xFF6A3FB5;t.press=0x1A1A2B4A;return t;}
  private static Theme dark(){Theme t=new Theme(true);
    t.ink=0xFFE7E9EE;t.muted=0xFFA9B3C1;t.accent=0xFF9CC0FF;t.fill=0xFF2F6FED;
    t.header=0xFF18233A;t.panel=0xFF12161D;t.chat=0xFF0D1016;t.surface=0xFF1E242E;t.mine=0xFF1D3B69;t.pill=0xFF25334C;t.field=0xFF262D39;
    t.draft=0xFF1B2638;t.recording=0xFF47242A;t.media=0xFF262D39;t.quote=0x1FFFFFFF;t.seen=0xFF9CC0FF;t.danger=0xFFFF9A92;
    t.online=0xFF4CC47E;t.offline=0xFF7E8896;t.groupFill=0xFF7E57C2;t.groupText=0xFFC4A8FF;t.press=0x26FFFFFF;return t;}

  static int blend(int from,int to,float amount){return Color.rgb(Math.round(Color.red(from)+(Color.red(to)-Color.red(from))*amount),Math.round(Color.green(from)+(Color.green(to)-Color.green(from))*amount),Math.round(Color.blue(from)+(Color.blue(to)-Color.blue(from))*amount));}
  /** A person's own colour, moved far enough from the bubble behind it to stay readable as text. */
  int nameText(int color){return dark?blend(color,Color.WHITE,.55f):blend(color,Color.BLACK,.28f);}

  // Preferences are read once off the UI thread; a failed read keeps the system setting.
  static int read(Context context){try{int mode=context.getSharedPreferences(PeopleListView.PREFS_UI,Context.MODE_PRIVATE).getInt(KEY,SYSTEM);return mode<SYSTEM||mode>DARK_MODE?SYSTEM:mode;}catch(Exception ignored){return SYSTEM;}}
  static Theme resolve(int mode,Configuration configuration){
    return mode==DARK_MODE||mode==SYSTEM&&(configuration.uiMode&Configuration.UI_MODE_NIGHT_MASK)==Configuration.UI_MODE_NIGHT_YES?DARK:LIGHT;
  }

  /** Switches the platform theme and the window around the content. Views are rebuilt separately. */
  static boolean apply(MainActivity activity,int mode){
    activity.themeMode=mode;Theme next=resolve(mode,activity.getResources().getConfiguration());boolean changed=activity.theme!=next;activity.theme=next;
    // Named rather than numbered: the build compiles no R class. The name is that of the resource
    // table, which stays the same when a test installs the app under another package.
    int style=activity.getResources().getIdentifier(next.dark?"AppDark":"AppLight","style","net.lanmsg.chat");
    if(style==0)style=next.dark?android.R.style.Theme_Material_NoActionBar:android.R.style.Theme_Material_Light_NoActionBar;
    activity.setTheme(style);
    // setTheme only layers the new style over the old one, which leaves some of the old colours
    // behind (text-field underlines, for example). Replace the whole theme with a fresh one.
    android.content.res.Resources.Theme fresh=activity.getResources().newTheme();fresh.applyStyle(style,true);activity.getTheme().setTo(fresh);
    Window window=activity.getWindow();window.setBackgroundDrawable(new ColorDrawable(next.panel));window.setStatusBarColor(next.header);
    // Dark navigation icons need Android 8.1 to be paired with a light bar divider, but the flag
    // itself exists on every version this app supports.
    window.setNavigationBarColor(next.panel);if(Build.VERSION.SDK_INT>=29)window.setNavigationBarContrastEnforced(false);
    View decor=window.getDecorView();int flags=decor.getSystemUiVisibility()&~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
    decor.setSystemUiVisibility(next.dark?flags&~View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR:flags|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
    return changed;
  }
  static void choose(MainActivity activity){
    new AlertDialog.Builder(activity).setTitle("Theme").setSingleChoiceItems(NAMES,activity.themeMode,(dialog,which)->{
      dialog.dismiss();if(which==activity.themeMode)return;
      try{activity.getSharedPreferences(PeopleListView.PREFS_UI,Context.MODE_PRIVATE).edit().putInt(KEY,which).apply();}catch(Exception ignored){}
      if(apply(activity,which))activity.rebuildScreen();
    }).setNegativeButton("Cancel",null).show();
  }
}
