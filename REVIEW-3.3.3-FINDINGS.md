# Open findings from the review of the whole app, 3.3.3

Reviewed 2026-12-26 by Codex (Astra, `gpt-6.3-astra`) in three parts: Windows and Android interface (U), Linux, calls
and tests (L), message storage, delivery and transfers (E). Claude then checked the findings in the code. Severity is
Claude's; Astra's is given where it differs. There was no second round with Astra. Most are old, not new in 3.3.x.

**No security review was completed.** Astra's security part was stopped by OpenAI's safety filter and was not repeated.
E covers reliability only. S1 comes from Claude's reading of the connection code, which was not a full review either.

"Reproduced" means shown by a throwaway probe with disposable profiles on this PC. "Code" means followed in the
source only. "Not confirmed" means Astra's claim, not checked far enough by Claude.

Nothing here is fixed. The user has been told and chooses.

## High

| Id | Platform | Problem | Basis |
|---|---|---|---|
| U1 | Windows | Closing the call window leaves the call and the microphone on. | Code |
| U2 | Windows, Android | Clearing a chat while a file is still being prepared does not stop it: the file is stored and sent afterwards. | Reproduced (C#) |
| E2 | Windows | A paused download whose chosen file was replaced by the user's own shorter file: Resume erases that file. | Reproduced |
| E4 | Windows, Android | In a group everybody else has left, Send reports success and empties the box, but the text is saved nowhere. | Reproduced (C#) |
| E6 / L3 | All | With about 442 group messages in 7 days the catch-up request passes the 16,384-byte limit, so a member who was away no longer gets missed messages from the others. | Reproduced: works with 1 message, fails with 452 |
| L4 | Linux | A recorded voice message cannot be sent: "Call from invalid thread". | Reproduced |
| L10 | Linux | The message box is shared by all chats, so text meant for one person can go to another. | Code |

## Medium

| Id | Platform | Problem | Basis |
|---|---|---|---|
| U3 | Windows | Send pressed right after choosing a second file sends the first one, if reading the second one's size is slow (network drive). (Astra: high) | Code |
| U4 | Windows | The file is sent as it is at Send, not as it was in the preview. (Astra: high) | Code |
| U5 | All | A file name with a text-direction character can hide that it is a program; it opens without a warning. (Astra: high) | Reproduced: name accepted unchanged |
| U6 | Windows, Android | The new-admin list cannot tell two people with the same name apart. (Astra: high) | Code |
| U7 | Windows | Messages are marked Seen while the window is behind others or the reader is further up. | Code |
| U8 | Android | The same under the call screen. | Code |
| U10 | Android | Opening a chat with a downloaded video decrypts it on the screen's thread; a large one freezes the app. | Code |
| U12 | Android | Text taken back from the queue is lost if Android ends the app before it is used. | Code |
| L1 | All | A Fast file replaced by another of the same length is sent before the change is noticed. The receiver gets an error, and the new contents. (Astra: high) | Reproduced |
| L2 | Windows, Linux | Revoking a contact's verification does not end a call with them. (Astra: high) | Code |
| L5 / E3 | Windows, Linux | Saving `name` overwrites and removes the user's own `name.lmtmp`. (Astra: high) | Reproduced |
| L6 | Windows, Linux | Another verified contact's dropped call connection ends the current call. Android already checks this. | Code |
| L11 | Linux | A message that arrives while the window is inactive stays unread. | Code |
| L12 | Windows, Linux | A sound device that fails at once is not reported to the call. | Code |
| E1 | Windows, Android | If the history file is damaged, the first save replaces the good backup with the damaged file; a crash at that moment leaves neither. (Astra: high) | Code |
| E5 | All | If removing a voice draft cannot be saved after it was queued, sending again sends it twice. (Astra: high) | Code |
| E7 | Windows, Android | Stopping the app between the last member's answer and the end of a group handover leaves the old admin in "Leaving" for good. (Astra: high) | Code |
| E8 | Windows, Android | A late delivery answer can turn Seen back into Delivered, for good. | Code |
| E9 | Windows, Android | A group message refused at first is delivered after newer ones, out of order. | Code |
| E10 | Windows, Android | A download whose destination became unusable cannot be given another one. | Code |
| E11 | Windows, Android | Two pictures or voice messages whose sender is gone hold both automatic places, so no other is fetched automatically. | Code |
| E12 / L8 | All | Interrupted recordings count towards the limit of ten and are not shown; ten of them stop recording. | Code |
| E13 | Android | Delete all data keeps the voice drafts. | Code |
| E14 / U15 | Windows, Android | A file caption that starts with `> ` is dropped when forwarding. New. | Code |
| S1 | Windows, Linux | An announcement on the network is not authenticated, yet it changes the shown name and the address of a verified contact. Messages still go only to the verified certificate. Android not checked. | Code (Claude) |

## Low

| Id | Platform | Problem | Basis |
|---|---|---|---|
| U9 | Android | Another app on the phone can make this one open a given chat. | Code |
| U11 | Android | A video that could not be prepared leaves a readable part in the cache until it is cleaned. | Code |
| U13 | All | A file named like a call record is shown as a missed call. | Reproduced |
| U14 | Windows | The reading place is lost if that message leaves the loaded page while the window is resized. | Not confirmed |
| L7 | Linux | The ZIP made to send a folder can stay in `folder-cache`. | Not confirmed |
| L9 | Linux | Two voice drafts with the same minute and length: the first is always taken. | Code |
| L13 / E15 | Windows, Linux | A deleted file still in use at startup is tried again only at the next start. | Code |
| L14 | Linux | `--engine`, for tests, does not take the profile lock. | Code |
| L16 | Tests | The automatic voice download is not really proven by its test. | Not confirmed |
| L17 | Tests | The chat-switch step of FolderSend may use a file and not a folder. | Not confirmed |

L15 (the Linux package check accepted a launcher without start permission) was fixed at once: it was in the new,
uncommitted check.

Evidence, local: `../outputs/.build/review-astra-all-20261226` (prompts, replies, `probe*`).
