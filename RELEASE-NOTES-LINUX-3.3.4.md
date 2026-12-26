# LAN Messenger 3.3.4 — Linux

Local release, 2026-12-26, for Linux Mint 22.x x64, with the engine of Windows 3.3.4. It talks to 3.1 and later
releases, and opens its own data. If you come from 3.1.0, RELEASE-NOTES-LINUX-3.3.3.md in the source archive
lists what else is new.

## Fixed

- A recorded voice message can be sent, with the words in the message box. Before, Send ended with an error.
- Each chat keeps its own unsent words. Before, text typed for one person stayed in the box when you opened
  another chat. The words are kept only while the app is open.
- A file that is still being prepared when you clear or delete its chat, or delete all data, is not sent.
- Resuming a paused download no longer writes over a file of your own that you put in its place. For a download
  paused in an earlier version it can only check the size.
- Sending to a group that everybody else has left shows a message, and your text stays in the box.
- In a busy group, a member who was away gets the missed messages from the others again. This stopped at about 440
  messages in seven days.

## Not in the Linux window

The features that Windows and Android got since 3.1 are not here: the new look and dark theme, reply,
forward, search, pinning, and the list of queued messages. A reply from another device shows its quote as
a line starting with ">".

## Known faults

The findings that are still open are in REVIEW-3.3.3-FINDINGS.md in the source archive.

## Install

Quit the running app, then in the folder of the package:

    sudo apt install ./lan-messenger_3.3.4_amd64.deb

Identity, history and the keyring entry stay. Do not delete the profile folder or the keyring.

## Not tested

It has not been started on Linux. It was built on Windows; the engine and the window were tested there with a
stand-in for the desktop keyring. The keyring, sound, calls, camera, notifications and the installation itself
still have to be tried on the Linux computer.
