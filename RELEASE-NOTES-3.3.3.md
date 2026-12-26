# LAN Messenger 3.3.3 — Windows

Local release, 2026-12-26. Windows assembly 3.3.3.0. Android stays at 3.3.2 (versionCode 112): nothing
changed there, and its APK is included as it was. It works with 3.3.2 and earlier releases as 3.3.2 did and
opens their data.

## Fixed: Windows

- Changing the width of the window no longer sends the open chat back to its oldest loaded messages. At the
  end of a chat you stay at the end. Further up, the message you were reading stays on top, also while you
  drag the edge of the window or when a new message arrives.

New in 3.3.2, if you come from 3.3.1: the Windows dialogs for choosing files and folders, and a card that
shows what you are about to send. See RELEASE-NOTES-3.3.2.md in the source archive.

## Install

- **Windows:** exit the old app from its tray menu, extract the whole ZIP, run LanMessenger.exe.
  Identity and history stay in %LOCALAPPDATA%\LanMessenger.
- **Android 8 or newer:** if you do not have 3.3.2 yet, install its APK over the old one. Do not uninstall first.

## Not tested

No second Windows computer, no physical phone, no real call or camera.
