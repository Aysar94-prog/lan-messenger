# LAN Messenger 3.3 — Windows and Android

Local release, 2026-12-26. Windows assembly 3.3.0.0. Android versionName 3.3, versionCode 110,
package net.lanmsg.chat. Talks to 3.1 and 3.2, opens their data, and they open data written by 3.3.

## Queued messages

- One list of every message that somebody has not received yet, in one-to-one chats and groups.
  Windows: click "N queued" at the bottom left, or the menu. Android: tap "N queued" at the top of
  the conversation list, or the side menu.
- Each message says who it waits for and why: offline, not verified, has not verified this device
  yet, security key changed, no longer in the group, did not confirm it.
- **Take back to edit** stops a text and puts it back in the message box, with its quote and after
  anything already started there. **Delete** stops one message, **Delete all** stops every one.
- The list counts messages. One group message to five absent people is one entry.

## Fixed

- One message that the other device refused, such as a group message to somebody who had left the
  group, held back every later message to that person, one-to-one messages included.
- The delete confirmation promised that a group message would reach nobody else. Once one member has
  a message, that member's device can pass it on to the others, and the app now says so.

- Android: a chat that ends in a picture could open a little above its end.
- A voice message that finished sending cleared the words typed in whichever chat was open.

## Good to know

- Send or remove an unsent file or reply in the message box before taking a message back.
- One-to-one messages wait until they are delivered or removed. Group messages are dropped after 7 days.
- A message taken back before anybody received it never arrives. If its last attempt was cut off half
  way, the app says that it may have arrived.
- The app waits a moment for a message that is on its way out, and says so if it could not take it back.
- LM4 frames, stored formats, safety codes and verification rules are unchanged.

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** install the APK over the old one. The signer is the same; do not uninstall first.

## Not tested

No physical phone, no second Windows computer, no real call or camera. The Linux app was only compiled
with the shared engine; no Linux release was made.
