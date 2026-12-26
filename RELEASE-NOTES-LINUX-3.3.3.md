# LAN Messenger 3.3.3 — Linux

Local release, 2026-12-26, for Linux Mint 22.x x64. It brings the Linux app from 3.1.0 to the engine of
Windows 3.3.3. The window is the same as in 3.1.0. It talks to 3.1 and later releases, and opens its own data.

## Better

- Waiting messages go out at once, and an idle contact is contacted every 7.5 seconds instead of every 2,
  so the app does less work while nothing happens.
- Connections use the system's RSA, which takes less processor time. SHA-1 handshake signatures are refused.

## Fixed

- One message that the other device refused no longer holds back every later message to that person.
- Sending without a pause to one group member no longer delays fetching missed group messages.
- A contact who announces itself while the app is saving no longer looks offline for a moment.
- Clearing or deleting a chat also removes stored files that were in use, as soon as they are free.
- Removing your profile picture reaches the others at once.

## Not in the Linux window

The features that Windows and Android got since 3.1 are not here: the new look and dark theme, reply,
forward, search, pinning, and the list of queued messages. A reply from another device shows its quote as
a line starting with ">".

## Known faults, also in 3.1.0

- A recorded voice message cannot be sent: Send in Voice drafts ends with "Call from invalid thread". Play and
  Delete work, and received voice messages play.
- Text typed for one chat stays in the message box when you open another chat. Look at the name above the
  chat before you press Send.
- The other faults found in the review of 2026-12-26 are in REVIEW-3.3.3-FINDINGS.md.

## Install

Quit the running app, then in the folder of the package:

    sudo apt install ./lan-messenger_3.3.3_amd64.deb

Identity, history and the keyring entry stay. Do not delete the profile folder or the keyring.

## Not tested

It has not been started on Linux. It was built on Windows; the engine and the window were tested there with a
stand-in for the desktop keyring. The keyring, sound, calls, camera, notifications and the installation itself
still have to be tried on the Linux computer.
