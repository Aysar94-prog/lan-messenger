# LAN Messenger 3.2 — Windows and Android

Local release, 2026-12-26. Windows assembly 3.2.0.0. Android versionName 3.2, versionCode 109,
package net.lanmsg.chat. Talks to 3.1 and opens its data; 3.1 also opens data written by 3.2.

## Windows: a new window

- Two panes: conversations on the left with pictures, last message, time, unread count, pin and
  mute; the chat on the right with icon buttons, message bubbles, day separators and a composer
  that grows with the text.
- Light, dark and system themes, changed from the menu without a restart, in every window
  except the call window, which is always dark.
- Arabic messages read right to left. Web links can be opened after a confirmation.

## Both platforms

- Reply with a quote, copy, forward, save and delete for me, from the message menu.
- Search inside a conversation, and a filter over the conversation list. Both ignore
  hamza on alef.
- Pinned conversations, muted notifications, last-message previews, jump to the latest message.
- Windows also takes dropped files and pasted pictures. Android also receives shares from other apps.

## Performance

Windows, three verified devices in one test process, 20,000 messages, 20 seconds idle:

| | 3.1 | 3.2 |
|---|---|---|
| Processor time | 40.5 and 77.6 s | 3.5 and 2.1 s |
| Memory allocated | 385 and 744 MB | 40 and 41 MB |
| Send to received, median | 7.1 and 3.7 s | 0.03 and 0.02 s |

Two runs of each on one computer, not a promise for every network. Most of it comes from three
changes: the operating system's RSA signs and checks the handshake (about 18 ms of processor time
for both ends together); an idle contact is contacted every 7.5 s instead of every 2 s, while
waiting messages still go at once; and network work no longer runs on the window's thread.

## Security

LM4 frames, stored formats, TLS version and cipher suites, safety codes and verification rules are
unchanged. SHA-1 handshake signatures are no longer accepted by the Windows engine; 3.1 does not
use them. A device showing a copied certificate without its key is refused at both ends (tested).

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** install the APK over the old one. The signer is the same; do not uninstall first.

## Not tested

No physical phone, no real call or camera, no second Windows computer, and no real theme change
during a call. The Linux app was only compiled with the shared engine; no Linux release was made.