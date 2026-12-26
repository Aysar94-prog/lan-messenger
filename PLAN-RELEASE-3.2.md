# Release 3.2 — everyday messaging, dark theme, idle cost

Authorized 2026-12-26: the user asked for a full review and gave open scope to improve
performance and appearance and to add features. Platforms: Windows and Android; the shared
C# engine work also reaches Linux, which is only compile-checked here.

Status values: pending / in progress / implemented / verified / dropped.

## Fixed limits

- No change to LM4 wire frames, LMSTORE4 storage, TLS/verification rules, quotas or signing key.
  3.2 must talk to 3.1 and open 3.1 data, and 3.1 must still open data written by 3.2.
- New per-device preferences live outside state.txt and hold no message text.
- The user's running app, %LOCALAPPDATA%\LanMessenger and any phone are never touched by tests.
- Local commits only. No push, no production installation.

## Findings from the review

| Id | Platform | Finding |
|---|---|---|
| F1 | Windows/Linux | Deliver runs a full TLS handshake to every known peer every 2 s, plus one per shared group, even when nothing is pending. Android already paces this. |
| F2 | Windows/Linux | MarkRead, Remember, RecordCertificate and MarkSeen copy the whole store before checking whether anything changed. MarkRead runs on every render (each second). |
| F3 | Both | ConversationSummaries rescans all history on every render even when nothing changed. |
| F4 | Windows | Message text cannot be selected or copied. No way to delete one message, reply, forward or search. |
| F5 | Windows | Arabic text is laid out left to right. |
| F6 | Windows | Trusted-call dialog says the video adapter is not built, although 3.1 ships it. |
| F7 | Both | No dark theme; the list shows device ids/security text instead of the last message. |

## Shared behavior (both platforms must match)

- **Quote reply.** Plain text, no new frame: `> <name>: <excerpt>\n<reply>`. The excerpt is one
  line (whitespace collapsed), at most 100 characters, ending in `…` when cut. For a file the
  excerpt is its file name; for a voice message `Voice message`. Rendering: when the text starts
  with `> ` and contains a newline, the first line is drawn as a quote block above the rest.
  Older versions simply show the line. The combined text must still fit 2000 characters.
- **Delete for me.** Removes one message locally, keyed by sender id + message id, records it as
  hidden so a retransmission cannot bring it back, saves twice so the backup drops it too, and
  deletes private attachment data. A queued send is cancelled. Files at user-chosen
  destinations stay. Other devices keep their copies.
- **Forward.** Text forwards as text (without the quote line). A locally available file forwards
  as a new ordinary file send. Call-log rows cannot be forwarded or quoted.
- **Search.** Local only, case-insensitive, over text and file names of one conversation; newest
  first, at most 200 results; choosing one opens the conversation at that message.
- **List.** Filter box; last-message preview (`You: ` prefix for own messages; `Voice message`,
  `Photo`, file name, or call text for non-text), short time; pinned conversations first;
  muted conversations show no notification but still count unread.
- **Chat.** Date separators (Today / Yesterday / date), time-only status line, direction chosen
  from the first strong character, tappable http/https links, jump-to-latest button.
- **Theme.** System / Light / Dark, applied without restart.

## Tasks

| Id | Task | Platform | Depends on | Acceptance | Status |
|---|---|---|---|---|---|
| E1 | Delivery pacing | Shared C# | – | Idle handshakes drop; queued work still immediate; presence stays online | verified |
| E2 | No store copy when nothing changes | Shared C# | – | Storage checks pass; idle MarkRead allocates no history copy | verified |
| E3 | Cached summaries with last message | Shared C#, Android | – | Summary checks pass in all states | verified |
| E4 | DeleteMessage and Search engine calls | Shared C#, Android | – | Restart, retransmission, failed save, attachment and group cases | verified |
| W1 | Theme and refreshed layout | Windows | – | UI suite, light and dark screenshots | verified |
| W2 | Message menu: copy, reply, forward, save, delete | Windows | E4 | UI checks | verified |
| W3 | List filter, preview, pin, mute | Windows | E3 | UI checks | verified |
| W4 | Search, separators, direction, links, jump to latest | Windows | E4 | UI checks | verified |
| W5 | Drag and drop, paste image/files | Windows | – | UI checks | verified |
| A1 | Theme | Android | – | Emulator screenshots | verified |
| A2 | Message menu | Android | E4 | Emulator checks | verified |
| A3 | List filter, preview, pin, mute | Android | E3 | Emulator checks | verified |
| A4 | Search, separators, links, jump to latest | Android | E4 | Emulator checks | verified |
| A5 | Receive shares from other apps | Android | – | Emulator checks | verified |
| T1 | Regression suites, 3.1 to 3.2 interop, performance comparison | Both | all | Suites pass, numbers recorded | verified |
| T2 | Versions, packages, status records, local commit | Both | T1 | Hashes recorded, signer unchanged | verified |

## Evidence

Build and test output: `../outputs/.build/improve-20261226`.
Added during the work:

| Id | Finding or change | Platform | Status |
|---|---|---|---|
| F8 | Every TLS handshake re-imported both RSA keys in managed code: about 0.4 s of processor time per end. Signing and checking now use the operating system. | Shared C# | verified |
| F9 | Network loops started from the window resumed on its UI thread. | Shared C# | verified |
| F10 | Clearing a long chat laid out the remaining rows after every removal; a theme switch took 9.5 s, now about 1.7 s for 121 rows. | Windows | verified |
| T3 | `tests/run_parallel.py`, `tests/version_interop.py`, gallery, handshake cost and handshake security checks. | Shared | verified |

`tests/integration.py`: the changed-key step raced with the genuine device restoring its own key. It now
waits until the changed key is shown and requires that one to be refused.

Results, skipped steps and what was not run are in the top entry of `PROJECT_STATUS.md`.
