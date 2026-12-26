# Open findings from the joint review of release 3.2

Reviewed 2026-12-26 by Codex (Astra) and Claude, statically, over `92460ff..a04f8b3`. Every entry was
checked in the code by both. Severity is the agreed one. The user chose to fix the High and Medium ones, done in
3.3.1, and later the Low ones. No way around device verification or the encrypted connection was found.

## Open

None.

## Fixed after 3.3.1, not in a release yet

The five Low ones, asked for by the user on 2026-12-26. Every Windows change has a check that fails on 3.3.1.

| Id | Where | Problem | What changed |
|---|---|---|---|
| A05 | Windows `DeleteTransfer` | Deleting a message whose file is in use left the encrypted file on disk | The app's own reads no longer block deletion; a download that is cut off cleans up after itself; what another program holds is tried again every two seconds while online, and at the next start |
| A09 | Windows `SetAvatar` | Removing the profile picture reached others a few seconds late | A removal is sent at once, like a new picture |
| UI-11 | Windows paste | Two pictures pasted within one second shared a file name, and sending the second failed | Each keeps its own file |
| A10 | `tests/run_parallel.py` | The default list left out `version_interop` | It is in the list, and is reported as skipped when no build of the previous release is given |
| A11, UI-12 | Search on both, `RELEASE-NOTES-3.2.md` | Search ignored hamza on alef only, and the call window stays dark in the light theme; the notes said more | Search and filters also ignore hamza on waw, on ya and alone. The call window is still always dark; the notes now say so |

Found on the way: on Windows, deleting a file message before any file had been stored showed an error although the message was gone.
## Fixed in 3.3.1

Each has a check in tests/, except where noted.

| Id | Where | Problem | Severity |
|---|---|---|---|
| A07/UI-01 | Android `ShareReceiver`, `AttachmentFlow` | Sharing a file into a chat that already has an unsent file: Send pressed before the new file is ready sends the old file with the new words | High |
| A08/UI-02 | Android `MessageActions.chooseConversation`, Windows `ForwardMessage` | Forward and share lists show two contacts with one name identically, so a message can go to the wrong one | High |
| A02 | Android `AttachmentFlow`, `AttachmentStore` | A picked or shared file is read again on Send, so a file that changed after the preview is sent in its new form | Medium |
| A06/UI-05 | Android `MessageActions`, `MediaCard` | A readable copy made for sharing to another app stays after the message, or all data, is deleted | Medium |
| UI-06 | Android `MainActivity`, `ChatFeed` | While an old search result is open, new messages are marked read and a receipt is sent although they are not on screen | Medium |
| UI-04 | Windows `ChatWindowList` | Deleting the only visible conversation leaves its name and preview in the list until something else changes | Medium |
| UI-07 | Windows `ChatWindowVoice` | A voice message sent while replying loses the quote, which then goes with the next message | Medium |
| UI-08 | both, search | A result opened after many new messages arrived can land on the wrong place, or say "Deleted" on Windows | Medium |
| UI-09 | Android `ShareReceiver` | A share is lost if the system recreates the screen before a chat is chosen | Medium |
| UI-10 | Android `MessageBody`, Windows `Links` | Links ending in `_` (Android) or in a matching `)` (Windows) are shortened | Medium |
| A03 | Windows `StartDelivery` | Sending without a pause to one member can delay fetching missed group messages from that member | Medium |
| A04 | Windows `Remember`, `Save` | A presence announcement that arrives during a save is forgotten, so a contact can look offline for a moment | Medium |

A06: deleting all data, and a video that finishes decrypting just after its message is deleted, have no check.
Found on the way: a file or voice message sent as a reply without words lost its quote (Windows) or left it
for the next message (Android).

## Fixed in 3.3

- A01/UI-03: the delete confirmation promised that a group message would reach nobody else.
- One refused message held back every later message to that contact. Neither review had found it.
- Voice sends cleared the words of whichever chat was open when they finished.
