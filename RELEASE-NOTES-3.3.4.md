# LAN Messenger 3.3.4 — Windows and Android

Local release, 2026-12-26. Windows assembly 3.3.4.0. Android versionName 3.3.4, versionCode 113, package
net.lanmsg.chat. There is no Android 3.3.3. It works with earlier releases and opens their data. It fixes the
seven most serious findings of the review of 3.3.3; two of those are in the Linux app only.

## Fixed: Windows

- Closing the call window ends the call. Before, the call and the microphone stayed on without a window.

## Fixed: both

- A file that is still being prepared when you clear or delete its chat, or delete all data, is not sent. Before,
  it was sent afterwards.
- Resuming a paused download no longer writes over a file of your own that you put in its place. The app leaves
  that file alone and asks for another place. For a download paused in an earlier version it can only check the size.
- Sending to a group that everybody else has left shows a message, and your text stays in the box. Before, it
  seemed to be sent but was saved nowhere.
- In a busy group, a member who was away gets the missed messages from the others again. This stopped at about 440
  messages in seven days. Each device that was away needs this version for it; the others may be older.

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** install the APK over the old one. The signer is the same; do not uninstall first.

## Known faults

25 findings of medium and 10 of low severity are still open. They are in REVIEW-3.3.3-FINDINGS.md in the source archive.

## Not tested

No physical phone, no second Windows computer, no real call or camera.
