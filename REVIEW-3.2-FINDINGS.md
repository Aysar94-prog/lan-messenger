# Open findings from the joint review of release 3.2

Reviewed 2026-12-26 by Codex (Astra) and Claude, statically, over `92460ff..a04f8b3`. Every entry was
checked in the code by both. Severity is the agreed one. The user chose to fix the High and Medium ones, done in
3.3.1; the Low ones in the Open list wait. No way around device verification or the encrypted connection was found.

## Open

| Id | Where | Problem | Severity |
|---|---|---|---|
| A05 | Windows `DeleteTransfer` | Deleting a message whose file is in use leaves the encrypted file on disk | Low |
| A09 | Windows `SetAvatar` | Removing the profile picture reaches others a few seconds late | Low |
| UI-11 | Windows paste | Two pictures pasted within one second share a file name, and sending the second fails | Low |
| A10 | `tests/run_parallel.py` | The default list leaves out `version_interop`, which needs a build of the previous release | Low |
| A11, UI-12 | `RELEASE-NOTES-3.2.md` | Search ignores hamza on alef only, and the call window stays dark in the light theme; the notes say more | Low |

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
