# LAN Messenger 3.3.1 — Windows and Android

Local release, 2026-12-26. Windows assembly 3.3.1.0. Android versionName 3.3.1, versionCode 111,
package net.lanmsg.chat. Fixes only: it works with 3.3 and earlier releases as 3.3 did and opens their data.

## Fixed: messages that could go wrong

- Android: sharing or picking a file while another one was waiting unsent, and pressing Send before the
  new file was ready, sent the old file with the new words. The new file now takes its place at once.
  It shows "Preparing file…", can be cancelled, and nothing is sent until it is ready.
- Windows and Android: two contacts or groups with the same name looked identical when forwarding or
  sharing. Each now shows the start of its device ID as well.
- Android: a picked or shared file was read again on Send, so a file that had changed since was sent in
  its new form. What you chose is now what is sent. A fast transfer still reads the original, as it says.

## Fixed: Android

- A copy made for sharing to another app is deleted with its message, and with all data.
- New messages that arrive while you read an old search result, or further up in the chat, stay unread,
  and send no "Seen", until you go down to them.
- A share is offered again if the system closed the screen before you chose a chat.
- Links that end in "_" are opened whole.

## Fixed: Windows

- Deleting the only conversation on show leaves the list empty instead of keeping its name there.
- A voice message sent as a reply keeps its quote.
- Links that end in a bracket of their own, such as page_(name), are opened whole.
- Sending without a pause to one member no longer delays fetching missed group messages.
- A contact who announces itself while the app is saving no longer looks offline for a moment.

## Fixed: both

- A file, picture or voice message can answer a message without any words, and carries the quote with it.
  Older versions show that quote as a line starting with ">".
- A search result opens at the right place even when many messages arrived after the search, and says so
  if the message is gone.

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** install the APK over the old one. The signer is the same; do not uninstall first.

## Not tested

No physical phone, no second Windows computer, no real call or camera. The Linux app was only compiled
with the shared engine; no Linux release was made. Five minor findings stay open in REVIEW-3.2-FINDINGS.md.
