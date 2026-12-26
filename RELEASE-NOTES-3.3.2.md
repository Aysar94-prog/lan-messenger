# LAN Messenger 3.3.2 — Windows and Android

Local release, 2026-12-26. Windows assembly 3.3.2.0. Android versionName 3.3.2, versionCode 112,
package net.lanmsg.chat. It works with 3.3.1 and earlier releases as 3.3.1 did and opens their data.

## New: sending files on Windows

- The two send buttons, File and Fast file, now ask "File…" or "Folder…" and open the Windows dialog
  for it, with drives, Quick access, search and thumbnails. The app's own plain list is gone.
- Before Send, one card shows what is about to go: the picture or an icon, the name, the kind and size,
  and whether it is encrypted. The X removes it. What you type in the message box is its caption.
- The Windows dialogs keep the colours Windows gives them, also when the app is dark.

## Fixed: Windows

- Deleting a message whose file is in use also removes the stored file. If another program holds it, the
  app tries again until it is let go.
- Deleting a file message before any file had been stored no longer shows an error.
- Removing your profile picture reaches the others at once, like a new picture.
- Two pictures pasted within one second are both sent.

## Fixed: both

- Search and filters ignore every form of hamza, not only the one on alef.

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** install the APK over the old one. The signer is the same; do not uninstall first.

## Not tested

No physical phone, no second Windows computer, no real call or camera. The Linux app was only compiled
with the shared engine; no Linux release was made.
