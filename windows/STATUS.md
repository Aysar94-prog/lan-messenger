2026-12-27 +02:00 Claude — RELEASE 3.3.4 WINDOWS, ANDROID AND LINUX: THE SEVEN HIGH REVIEW FINDINGS FIXED.
Verified on the shipped assembly; no real call was made. Output: ../outputs/new/LAN-Messenger-3.3.4. The user still runs 3.3.3.
What was fixed: the entry below. Verification, limits, outputs and commands: first entry of PROJECT_STATUS.md. Not pushed.

2026-12-26 +02:00 Claude — THE SEVEN HIGH REVIEW FINDINGS ARE FIXED IN THE SOURCE. RELEASED IN 3.3.4, ABOVE.
Here: closing the call window ends the call; nothing is sent after its chat was cleared; Resume leaves a replaced
file alone; a group without other members refuses messages; group catch-up works with a long history (SYNCREQ3).
Verified by automatic checks only; no real call was made. 3.3.3 does not have this.
Checks, evidence and what was not run: first entry of PROJECT_STATUS.md. Findings: REVIEW-3.3.3-FINDINGS.md.

2026-12-26 +02:00 Claude — WHOLE APP REVIEWED WITH ASTRA. No change to this platform's code. 42 open findings over all
platforms, 7 High, in REVIEW-3.3.3-FINDINGS.md; nothing fixed, the user chooses. No security review was completed.

2026-12-26 +02:00 Claude — RELEASE 3.3.3 WINDOWS: THE CHAT KEEPS ITS PLACE WHEN THE WINDOW WIDTH CHANGES.
Implemented: the fix of the entry below, released. Windows only; Android stays at 3.3.2 (code 112), unchanged.
LM4, LMSTORE4, verification rules and the shared engine unchanged.
Verified: 20 two-engine suites, 3.3.2 against 3.3.3 included; message tools 123 (C#); handshake security 11;
summaries; storage; folder sending 39; on the shipped assembly the Windows UI full test and gallery 127; every file
of the Windows ZIP against its checksum.
Skipped: one Windows UI step, because the user's own app held port 43872. The packaged LanMessenger.exe itself was
not started, because it would have raised the user's running app instead.
Not run: second Windows computer, physical phone, real call/camera, Android and Linux builds (nothing changed there).
Pushed to main on 2026-12-26 up to 818df75, at the user's request. Not installed; the user's running app and its data
were not touched.
Outputs: ../outputs/new/LAN-Messenger-3.3.3, with the unchanged LanMessenger-3.3.2.apk beside the Windows package.
3.3.1 and 3.3.2 are in ../outputs/old. The user runs 3.3.3 from ../outputs/new since 2026-12-26 20:06.
Evidence: ../outputs/.build/suites-3.3.3 (Java engine classes in suites-3.3.2/java).
Next: the user tries 3.3.3.
Commands: as for 3.3 below, with LANMSG_OLD_CSHARP=../outputs/.build/suites-3.3.2/csharp/CsharpHarness.dll and
LANMSG_OLD_JAVA=../outputs/.build/suites-3.3.2/java.
2026-12-26 +02:00 Claude — WINDOWS CHAT KEEPS ITS PLACE WHEN THE WINDOW WIDTH CHANGES. RELEASED IN 3.3.3, ABOVE.
Implemented in windows/ChatWindowRender.cs: a chat at its end stays at the end, and a reader further up keeps the
same message on top. Before, the place was read after the change of size, the first message in view was computed
wrongly, and the scroll was set before the rebuilt rows had their positions; SettleFeed now restores it afterwards.
Release 3.3.2 does not have it.
Verified: gallery 127, with new checks for the end, for reading further up, for dragging the edge and for a message
arriving meanwhile; Windows UI full test; folder window checks 20. On the 3.3.2 assembly the gallery stops at the
first new check, as it should. Skipped: one Windows UI step, because the user's own app held port 43872.
Not run: the engine suites, Android and Linux, which this change does not touch; not tried by hand.
Not pushed. Evidence: ../outputs/.build/width-jump. Next: a release with this fix, and the push, when requested.
2026-12-26 +02:00 Claude — RELEASE 3.3.2 WINDOWS AND ANDROID: WINDOWS FILE DIALOGS, PREVIEW CARD.
Implemented, chosen by the user: File and Fast file ask "File…" or "Folder…" and open the Windows dialog for it
(ChatWindowAttachments.cs: BuildAttachMenu, ChooseAttachment); the app's own picker, AttachmentPicker.cs, is
deleted. One DraftCard shows the unsent file or folder; the message box is its caption. The release also carries
the five Low review findings of the entry below. LM4, LMSTORE4, verification rules and key unchanged. Android
changed only in the search folding and the version.
Verified on the final code: 20 two-engine suites, 3.3.1 against 3.3.2 included; message tools 123 (C#) and 119
(Java); handshake security 11; summaries; storage; folder sending 39; Windows UI full test; gallery 115, on the
shipped assembly, choosing a file and a folder through the real Windows dialogs; Android UI tools 91 on the API 36
emulator, and 3.3.2 installed over 3.3.1 there and opened (empty profile);
Linux compile 0/0; every file of the Windows ZIP against its checksum; APK signer same as 3.3.1.
Skipped: one Windows UI step, because the user's own app held port 43872. The packaged LanMessenger.exe itself was
not started, because it would have raised the user's running app instead.
Not run: physical phone, real call/camera, second Windows computer, Linux runtime (compiled only).
Found, fixed after this release (also in 3.3.1): changing the width of the Windows app's window sends the open chat to the top of
its loaded messages. Reproduced in the gallery: ScrollToEnd, form.Size=MinimumSize, AtEnd is false, scroll 0.
Not installed anywhere and not pushed. The user's running app and its data were not touched.
Outputs: ../outputs/old/LAN-Messenger-3.3.2 since 3.3.3. 3.2 is in ../outputs/old. 3.3.1 is still in ../outputs/new because the
user is running the app from that folder: move it to ../outputs/old once closed.
Evidence: ../outputs/.build/suites-3.3.2 and ui-tools-3.3.2.
Next: the user tries 3.3.2 and says when to push.
Commands: as for 3.3 below, with LANMSG_OLD_CSHARP=../outputs/.build/suites-3.3.1/csharp/CsharpHarness.dll and
LANMSG_OLD_JAVA=../outputs/.build/suites-3.3.1/java. The APK is written to ../outputs/.build/android-release.
2026-12-26 18:15 +02:00 Claude — THE FIVE LOW REVIEW FINDINGS FIXED IN SOURCE, NOT RELEASED.
Implemented: A05, A09, UI-11, A10, A11/UI-12; what changed is in REVIEW-3.2-FINDINGS.md, where nothing is open.
Version numbers are still 3.3.1 and no package was built, so ../outputs/new/LAN-Messenger-3.3.1 does not have
them. LM4, LMSTORE4, verification rules and key unchanged. The Android part is the search folding only.
Verified: 20 two-engine suites, 3.3.1 against this code included; message tools 123 (C#) and 119 (Java);
handshake security 11; summaries and storage; Windows UI full test and gallery 89; folder sending; Linux compile
0/0. The new checks were seen to fail on 3.3.1 code, except the Java folding one and the list itself (A10).
Folder sending: the first run stopped in the harness (it expected a drafts folder that a very early cancel never
creates). The check was corrected and the window part rerun, 25 passed; the archive part had passed.
Skipped: one Windows UI step, because the user's own app held port 43872.
Not run: Android APK build, emulator and phone; Linux runtime.
Not installed and not pushed. The user now runs 3.3.1 from ../outputs/new; it and its data were not touched. 3.2
is no longer in use and can move to ../outputs/old.
The Windows file picker proposed then was approved and is in 3.3.2, above.
Evidence: ../outputs/.build/low-five. Folder window checks alone: FolderSend.dll <folder of a full run> --ui, after
removing its sender and receiver subfolders. Other commands as for 3.3 below, with LANMSG_OLD_CSHARP and
LANMSG_OLD_JAVA pointing at ../outputs/.build/suites-3.3.1/csharp/CsharpHarness.dll and .../suites-3.3.1/java.
2026-12-26 +02:00 Claude — RELEASE 3.3.1 WINDOWS AND ANDROID: TWELVE REVIEW FINDINGS FIXED.
Implemented: every High and Medium finding in REVIEW-3.2-FINDINGS.md, chosen by the user. The five Low
ones (A05, A09, UI-11, A10, A11/UI-12) were left open then and are fixed since, above.
Decisions: an Android file is copied to the private cache when chosen, so what is sent is what was
chosen; while it is prepared nothing can be sent (MainActivity.attachmentTurn drops stale ones). A copy
shared to another app sits in a folder named from its message, so deleting finds it. A file or voice
message may carry a quote line alone; the wire format is unchanged and 3.3 shows it as text. LM4,
LMSTORE4, verification rules and key unchanged.
Verified on the final code: 20 two-engine suites, 3.3 against 3.3.1 included; message tools 110 (C#) and
118 (Java); handshake security 11; delivery pacing 28; summaries; synthetic pages; Windows UI full test,
and gallery 87, the gallery also on the shipped files; Android UI tools 91 on the API 36 emulator; 3.3.1
APK installed over 3.3 there and opened (empty profile); Linux compile 0/0. The checks for A03 and A04
were seen to fail on the old code; the others were not run against it.
Skipped: one Windows UI step, because the user's own app held port 43872. The first emulator run stopped
at its first step while the emulator was still starting up; the next one passed.
Not run: physical phone, real call/camera, second Windows computer, Linux runtime (compiled only), and
the two A06 cases named in REVIEW-3.2-FINDINGS.md.
Not installed anywhere and not pushed. The user's running app and its data were not touched.
Outputs: ../outputs/new/LAN-Messenger-3.3.1; 3.3 is in ../outputs/old. Release 3.2 is still in
../outputs/new because the user is running the app from that folder: move it to ../outputs/old once closed.
Evidence: ../outputs/.build/suites-3.3.1 and ui-tools-3.3.1-b.
Next: the user tries 3.3.1 and says when to push.
Commands: as for 3.3 below, with LANMSG_OLD_CSHARP=../outputs/.build/suites-3.3/csharp/CsharpHarness.dll and
LANMSG_OLD_JAVA=../outputs/.build/suites-3.3/final/java (engines of 3.3).
2026-12-26 +02:00 Claude — RELEASE 3.3 WINDOWS AND ANDROID: QUEUED MESSAGES LIST, DELIVERY FIX.
Implemented: a list of every message somebody has not received (who, why; take back to edit, delete,
delete all) in windows/WaitingMessages.cs, ChatWindowWaiting.cs and android WaitingMessages.java,
WaitingUi.java. One message the other side refuses no longer holds back later messages to that contact,
one-to-one ones included; refused ones go last and take turns, one refusal per group in each pass.
Honest delete wording for groups. Voice sends clear only their own words. Android goes to the end of
a chat at once instead of gliding, so one ending in a picture opens at its end. LM4, LMSTORE4,
verification rules and key unchanged.
Reviewed three times with Codex (Astra); its open findings about 3.2 are in REVIEW-3.2-FINDINGS.md and
wait for the user's choice. Do not fix them before that.
Verified on the final code: 20 two-engine suites, 3.2 against 3.3 included; message tools 97 (C#) and
112 (Java); handshake security 11; delivery pacing 28; summaries; 3.3 APK installed over 3.2 on the emulator
and opened (empty profile, so kept history was not compared); Windows UI full test, and gallery 70,
the gallery also on the shipped files; Android UI tools 64 on the API 36 emulator; Linux compile 0/0.
Skipped: one Windows UI step, because the user's own app held port 43872. Two checks that depended on
timing were corrected (voice_drafts.py, ownership_transfer.py).
Not run: physical phone, real call/camera, second Windows computer, Linux runtime (compiled only).
Not installed anywhere and not pushed. The user's running app and its data were not touched.
Outputs: ../outputs/new/LAN-Messenger-3.3 (Windows ZIP and folder, APK, source ZIP, notes, SHA256SUMS-3.3.txt).
Release 3.2 is still in ../outputs/new because the user is running the app from that folder: move it to
../outputs/old once it is closed. Evidence: ../outputs/.build/suites-3.3 and ui-tools-3.3-final.
Next: the user tries 3.3, picks from REVIEW-3.2-FINDINGS.md, and says when to push.
Commands (from source): as for 3.2 below. The full exchange run also needs version_interop, with
LANMSG_OLD_CSHARP and LANMSG_OLD_JAVA pointing at engines built from the previous release. The emulator
check needs a clean install each time: uninstall net.lanmsg.chat and net.lanmsg.uitools there first.

2026-12-26 +02:00 Claude — RELEASE 3.2 WINDOWS AND ANDROID BUILT AND TESTED LOCALLY.
Implemented (PLAN-RELEASE-3.2.md): new Windows window and themes; Android themes; on both, reply,
forward, search, delete for me, pin, mute, previews; Windows drop/paste; Android incoming share.
Shared C# engine: idle pacing, no store copy without a change, cached summaries, operating-system RSA
in the TLS handshake, network loops off the UI thread. LM4, LMSTORE4, verification rules and key unchanged.
Verified: 20 two-engine suites (tests/run_parallel.py) including the new 3.1 against 3.2 suite; 16
single-engine checks; handshake security 11; message tools 62 (C#) and 82 (Java); storage and summary
checks; Windows UI full test and gallery 58, the gallery also on the shipped files; call window 11;
folder sending 44; Android UI tools 56 and lifecycle on the API 36 emulator; upgrade 3.1 to 3.2 there.
Skipped: one Windows UI step, "Retry online after the port is released", because the user's own app
held port 43872.
Not run: physical phone, real call/camera, second Windows computer, Linux runtime (compiled only).
Not installed anywhere. Commit a04f8b3 was pushed to main on 2026-12-26; the user's running 3.1 and its data were not touched.
Outputs (sorted into new and old on 2026-12-26; earlier releases are in ../outputs/old/LAN-Messenger-<version>,
list of moves in ../outputs/old/MOVED-2026-12-26.csv): ../outputs/new/LAN-Messenger-3.2/LanMessenger-3.2-Windows.zip, LanMessenger-3.2.apk, LanMessenger-3.2-Source.zip,
RELEASE-NOTES-3.2.md, SHA256SUMS-3.2.txt. Evidence: ../outputs/.build/improve-20261226.
Next: the user tries 3.2 on their devices; push and a Linux 3.2 only when requested.
Commands (from source): dotnet build tests/CsharpHarness/CsharpHarness.csproj -c Release --configfile
NuGet.Config -o <root>/csharp; javac as in tests/run.ps1; python tests/run_parallel.py <java> <classes>
<root>/csharp/CsharpHarness.dll <root>; WindowsUi.dll <results> --gallery; publish: dotnet publish
windows/LanMessenger.csproj -c Release -r win-x64 --self-contained true --configfile
windows/NuGet.Release.Config -p:RuntimeFrameworkVersion=9.0.9 -o ../outputs/new/LAN-Messenger-3.2/LanMessenger-3.2-Windows,
then add LanMessenger.WebRtc.Native.dll and its two notices from the 3.1 folder. Android: android/build.ps1.
2026-10-21 18:04 +03:00 Codex — RELEASE3.1 BOTH COMPLETE, local packages ready.
Windows3.1 self-contained x64 ZIP64,900,706 bytes; Android3.1/code108 universal APK23,192,648 bytes, original signer confirmed. Source snapshot186,333,057 bytes. Outputs: ../outputs/LanMessenger-3.1-Windows.zip, LanMessenger-3.1.apk, LanMessenger-3.1-Source.zip, RELEASE-NOTES-3.1.md and SHA256SUMS-3.1.txt.
Builds and release gates PASS: Windows exact final assembly UI exit0, summary/storage and published folder2/2; folder suite44/44; Android source/API/80000 scheduling; metadata/signatures/all4ABIs; bundled runtime/native inventory; every ZIP entry hash/CRC and source private/build exclusions. Package verification windows288/source454 entries, status passed. One existing Windows CS1998 warning.
Final DLL86d00c0ccdf839ef1abb5f19f1131e01de07c19a81693055fc84b5955987a6a1. Earlier full project suite and physical/emulator performance evidence remain applicable; 3.1 changes only version metadata/docs. No new production install, paired real call or clean-VM acceptance; original apps/data/key and previous release files preserved. No owned process, commit or push.
Release manifest ../outputs/.build/release-3.1/release-manifest.json; logs D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021. No work pending. Reproduction/environment commands in following checkpoint and PLAN-RELEASE-3.1.md; archive snapshot precedes this final postlude only. Exact source application inputs are captured in release-manifest.json.

2026-10-21 18:03 +03:00 Codex — RELEASE3.1 Both verified; archive integrity gate IN PROGRESS.
Current local releases: Windows3.1 self-contained x64/.NET9.0.9; Android3.1/code108 universal original signer. Application version/About metadata updated; no new feature or protocol/store change beyond completed performance work.
Builds PASS (Windows existing CS1998 warning). Source Folder44/44, exact final published folder2/2 (65540 ZIP64 entries), summaries/pages/storage failure/recovery/interruption/ACK and complete UI PASS. Android full-source Java/API/pages/80000 coalescing checks PASS. Final UI exit0/DLL86d00c0c in ../outputs/.build/release-3.1/ui-final/process.json. Prior full-suite/phone+emulator acceptance remains applicable to unchanged app logic; no new3.1 production install/paired call/clean-VM acceptance.
Archive/checksum command: python -X utf8 '../outputs/.build/release-3.1/package-release.py' from source. Outputs ../outputs/LanMessenger-3.1-Windows.zip, LanMessenger-3.1.apk, LanMessenger-3.1-Source.zip, SHA256SUMS-3.1.txt, RELEASE-NOTES-3.1.md. Result ../outputs/.build/release-3.1/release-manifest.json and logs D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021/package-verification.json.
Environment PS7/SDK9.0.305/JDK17.0.14, Android SDK D:/BuildCache/android-sdk, Gradle home D:/BuildCache/gradle-user-home; build logs contain exact publish/Android validation results. Reproduce Android: ./android/build.ps1 -SdkRoot D:/BuildCache/android-sdk -VersionName 3.1 -VersionCode 108 -BuildRoot ../outputs/.build/release-3.1/android (existing APK refuses overwrite). Windows: dotnet publish windows/LanMessenger.csproj -c Release -r win-x64 --self-contained true --configfile windows/NuGet.Release.Config -p:RuntimeFrameworkVersion=9.0.9 -o ../outputs/LanMessenger-3.1-Windows.
No owned process remains. Old packages/installed apps/data/key/branch/remotes retained; no commit/push. Source ZIP captures this checkpoint just before archive result postlude. Plan PLAN-RELEASE-3.1.md; details RELEASE-NOTES-3.1.md. Older entries are historical.

2026-10-21 18:00 +03:00 Codex — RELEASE3.1 Both builds VERIFIED; packaging IN PROGRESS.
Windows self-contained9.0.9 publish PASS (one existing CS1998 warning); Android universal3.1/code108 signed APK PASS, original3.0.9 certificate matches. Folder44/44, exact published Windows summary/storage, Android full-source/API/80000 scheduling checks PASS. Exact published Windows UI running; process/owned PID in ../outputs/.build/release-3.1/ui/process.json.
Application logic hashes unchanged from final successful full suite; release changes metadata/docs only.
Next: inspect UI exit, verify ZIP/source/checksums and finish release notes. Logs D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021. Plan PLAN-RELEASE-3.1.md.

2026-10-21 17:57 +03:00 Codex — RELEASE3.1 Both IN PROGRESS.
Authorized local release; metadata3.1/Android108 set, original signer retained.
Plan PLAN-RELEASE-3.1.md. Builds/tests/packaging pending; no production installation/push.
Logs D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021; staging ../outputs/.build/release-3.1.

2026-10-21 16:52 Asia/Jerusalem Codex — PERFORMANCE EXECUTION CLOSED, VERIFIED.
P02 summaries/P05 bounded pages and P03a serialized snapshot persistence implemented.
Readers see committed state during disk I/O; original mutation aliases restored for
rollback; ACK order retained. Cold page scans run outside the reader gate.
Final full suite exit0 (final-complete-tests/process.json); Windows UI complete,
CallUi11/11. Storage ordering/fault/interruption/recovery/ACK tests PASS. Direct Release
build PASS; FolderSend44/44 and four exact10k/65,540-file ZIP File/Fast hashes PASS.
100k warm render443->28ms p50; gate wait p95 86.879->0.001ms; live managed30.109->29.049MB.
Transient process peaks are reported, not hidden. Physical final File/Fast4/4 hashes PASS.
Folder/transfer stages profiled; guards, buffers and RAW/security retained. No format,
wire/native codec/version/release/production install/commit/push change. P03b deferred
by approved rollback gate. No owned process remains. Final evidence/commands/hashes in
PROJECT_STATUS.md, PLAN-PERFORMANCE.md and tests/Performance/README.md. Older entries below
are historical and do not override this completed checkpoint.

2026-10-21 16:28 Asia/Jerusalem Codex — approved performance changes VERIFIED; closure measurements finishing.
P02 summaries, P05 bounded pages (cold scans outside gate), P03a serialized immutable
snapshot persistence with committed read view and original rollback aliases implemented.
Full project suite PASS16:05, Windows UI complete, CallUi11/11. Expanded storage ordering,
visibility, temp/backup failure, interruption/recovery and no-premature-ACK tests PASS.
100k traffic gate wait p95 86.879->0.001ms; warm render443.401->28.141ms p50;
after-GC managed live memory30.109->29.049MB. Original5/46/112 fixtures/RESULT/PAGE PASS.
Final unprofiled physical File/Fast4 hashes PASS. Folder guards/format/RAW retained;
final44-case folder rerun/first-payload timings in progress, session20672. No native
call-path, wire, store-format, app-version, release, commit or push change. Prior status
entries below are historical; current shared checkpoint is PROJECT_STATUS.md.

2026-10-21 14:03 Asia/Jerusalem Codex — performance source changes VERIFIED WITH BASELINE UI BLOCKER.
P02 derived list summaries + P05 bounded recent pages implemented; no persisted index.
New APIs match legacy queries across10 states/page limits and failed-save rollback.
Synthetic100k single-chat render118->39ms p50 (before/after P05); original5/46/112
fixtures/RESULT/PAGE rerun exit0, cards5/10/10 and images0/6/10 preserved.
Build PASS; FolderSend44 PASS, WindowsCallUi11 PASS, physical File/Fast8MiB send/receive
SHA2564/4 PASS. Final full suite incomplete at recording-to-tray test after all prior
shared/core/interop/Offline suites; baseline saved assembly reproduces same stall.
Owned test processes stopped, no owned process remains. No storage format/ACK/wire/
folder protocol/native bridge/release/production install/commit/push change.
P03a natural contention/transaction gate and other profiling remain open; see
PLAN-PERFORMANCE.md final outcomes and PROJECT_STATUS.md exact resume/environment.
Logs D:\BuildCache\logs\LAN-Messenger\performance-20261021; outputs sibling
outputs\.build\performance-20261021. Current packaged Windows3.0.11 retained.

2026-10-21 Asia/Jerusalem Codex — approved performance plan Windows execution.
P02 implemented: one derived conversation activity/unread snapshot replaces repeated
per-contact Messages/Unread scans. No persisted cache or second message index.
Windows10-state focused legacy-query equivalence PASS; .NET9.0.305 build PASS.
Initial100k/100-contact synthetic list p50=374ms ->34ms, render382ms ->40ms;
later allocation-reduction revision builds/checks PASS, final timing recheck pending.
These are synthetic desktop results, not physical LAN or application-release claims.
Folder harness44 PASS including10k/65540-entry ZIP64, cancellation/junction/source/
cleanup and File/Fast restart/resume/hash. No redundant safety checks removed or
competing direct-folder design introduced. Initial full suite failed group departure
stress; final-source rerun85286 running (passed that point), no full-suite pass yet.
Persistence/ACK/wire/File-Fast policy unchanged; P03a audit and profiling remain open.
Current shipped3.0.11 retained; no release/install/commit/push. Plan/status details:
PLAN-PERFORMANCE.md and PROJECT_STATUS.md; commands tests/Performance/README.md.
Logs D:\BuildCache\logs\LAN-Messenger\performance-20261021; outputs sibling
outputs\.build\performance-20261021. Existing unrelated working changes preserved.

2026-10-17 22:36 Asia/Jerusalem Codex — direct folder streaming PLANNED ONLY
User wants SubnetDesk-style transfer in LAN. DF-01..10 plan in PLAN-SEND-FOLDER.md:
Windows sender/receiver first, individual files/relative paths/empty dirs, adaptive zstd
chunks, selected File TLS/Fast RAW preserved, durable per-file/block resume. Android
compatibility reviewed, implementation deferred by latest Windows-only scope. Dedicated
folder capability needed; old receivers explicit update requirement, no silent fallback.
No application/dependency/build/test/release/firewall change; no benchmark or owned process.
Current3.0.11 remains ZIP-based. Await explicit start per AGENTS.md planning-first workflow.
Resume DF-01 after authorization; cache/output/toolchain commands preserved in plan.

2026-10-17 22:29 Asia/Jerusalem Codex — firewall investigation COMPLETE (read-only)
Windows event2097 added3.0.11 inbound TCP/UDP Public BLOCK rules at22:19:43;
likely related to remembered prompt, not proof of a current packet/feature block.
3.0.11 PID17740 now listens TCP43872/UDP43871. Wi-Fi Private, Private firewall off.
Three observed peer TCP43872 probes timed out after3s; two same-subnet neighbors
Unreachable, one target routes outside current subnet. Offline/stale/unreachable peers
are plausible; remote device state not verified. No packet-drop log, Security drop events
or recent diagnostics available, so exact affected feature cannot be recovered.
No app/firewall/security/build changes, no user messages sent, no owned processes.
Evidence D:\BuildCache\logs\LAN-Messenger\firewall-20261017\diagnosis.json.
Resume PLAN-SEND-FOLDER.md. Next practical check: receiving device Online on same Wi-Fi
and current peer address; do not alter Public rules as an assumed Private-WiFi fix.

2026-10-17 22:27 Asia/Jerusalem Codex — firewall diagnosis update
Actual running PID12736 is output/LanMessenger-3.0.10-Windows/LanMessenger.exe,
not3.0.11. No TCP43872 listener; no UDP43871 endpoint observed. No app/rule/profile
changes made. Wi-Fi Private and Private firewall disabled; Public-only exact3.0.11
TCP/UDP block rules exist but cannot establish cause on Private Wi-Fi. Specific failure
still pending user clarification. Broad read-only exec46937 finished; no owned processes.
Next: user exits old app from tray, runs3.0.11 and checks Online; correlate affected feature.

2026-10-17 22:26 Asia/Jerusalem Codex — firewall report, read-only diagnosis
User reports firewall blocks something; specific symptom/prompt pending clarification.
Active Wi-Fi is Private; WindowsFirewall Private profile disabled, Public/Domain enabled.
ActiveStore has enabled inbound TCP/UDP Public BLOCK rules for exact3.0.11 executable
(and3.0.10); these do not establish a block on current Private Wi-Fi. No listener on
production TCP43872 or UDP43871 observed. Source normal TCP43872/UDP43871; Fast adds
an authenticated ephemeral TCP listener. No firewall rule/profile/OS/app code changes.
No build/release/install. User asked asynchronously which feature/prompt is blocked.
Continue PLAN-SEND-FOLDER.md firewall checkpoint; inspect actual app online state and
specific blocked action before proposing any narrowly scoped rule. Do not disable firewall
or assume Public-only blocks caused Private-network failure.

2026-10-17 22:17 Asia/Jerusalem Codex — Windows3.0.11 large-folder fix FINAL
Removed10,000-entry archive and20,000-item picker caps; virtual picker, selected
File/Fast transport, byte/depth/link/change/lifetime rules preserved. Source44/44
checks and exact published helper2/2 PASS:65,540 ZIP64 entries, sample extraction,
cancellation and65,537-child picker. User's actual folder not accessed/tested.
Portable ZIP64,894,056 bytes/288 entries SHA256
5E5292B795DBE6D46F7F0455FDC08036BEB657659414ABA54D5F504E808E735B;
source186,258,184 bytes/427 entries SHA256
91F93021BEB214DCD9EC37DC6C459C122494E35AFD8DEA2D896CDE89E98D1E78.
Both archives/notes/SHA256SUMS-Windows-3.0.11.txt in canonical outputs folder.
Bundled .NET9.0.9/native/notices retained; native unchanged/prior138 PASS not rerun.
No owned process remains. User app PID11820 untouched; no install/switch/Android/
commit/push. Logs D:\BuildCache\logs\LAN-Messenger\large-folders-20261017;
resume PLAN-SEND-FOLDER.md (LF-01..04 complete). Physical acceptance still pending.
Source snapshot frozen before final status postlude; app source byte identity verified.

2026-10-17 22:17 Asia/Jerusalem Codex — Windows large-folder count cap REMOVED
User authorized “remove it”.3.0.11 source removes10,000 archive/20,000 picker limits;
virtual picker65,537 children and65,540-entry ZIP64 verified. Source44/44 + exact
published helper2/2 checks PASS; File/Fast mode/byte/depth/link/lifetime guards retained.
Corrected portable3.0.11 ZIP/source/checksums finalizing;3.0.10 preserved.
Evidence D:\BuildCache\logs\LAN-Messenger\large-folders-20261017. Native/runtime
unchanged from3.0.10; no Android/install/user-app switch/push. User-owned app PID11820
untouched; startup not probed due single-instance risk. No owned test/publish process.
Resume PLAN-SEND-FOLDER.md; finish LF-04 artifact/hash checkpoint.

2026-10-17 22:13 Asia/Jerusalem Codex: user authorized removing entry cap.
LF-01/02 implemented, Windows3.0.11 source: no10,000 archive limit or20,000 picker
rejection; virtual picker rows and cancellable full enumeration. Existing File/Fast
transport/lifetime/size/depth guards retained. LF-03 synthetic >65,535-entry tests
running (exec30743), logs D:\BuildCache\logs\LAN-Messenger\large-folders-20261017\source.
No Android changes/install/push; current shipped package3.0.10 retained pending3.0.11.
Resume PLAN-SEND-FOLDER.md. Output fixtures under outputs/.build/large-folders.

2026-10-17 22:09 Asia/Jerusalem Codex — Windows folder entry-limit report
User screenshot shows3.0.10 “Folders can contain at most10,000 files and directories.”
Confirmed source-imposed FolderArchive.MaxEntries=10000, counting directory entries too.
Follow-up LF-01..04 planned in PLAN-SEND-FOLDER.md; remove fixed entry-count rejection,
review large-picker listings and metadata memory, preserve chosen File/Fast pipelines.
Planning only under AGENTS.md; awaiting explicit start for this follow-up. No code/build/
release/install change, no new tests, no owned processes. Current package remains3.0.10;
prior39 focused checks intentionally enforced this cap and do not verify larger folders.
Resume: Get-Content PLAN-SEND-FOLDER.md -TotalCount 45, then LF-01 after user start.

2026-10-17 22:03 Asia/Jerusalem Codex — Windows3.0.10 release FINAL
Portable ZIP, source snapshot, notes and SHA256SUMS-Windows-3.0.10.txt ready in
D:\Projects AI\LAN-Messenger\outputs. ZIP64,894,151 bytes/288 entries SHA256
4E50AE6812FB3627EB9122B104ECDB6EBE229FF9727201CA45D6751748C23609;
source186,250,563 bytes/427 entries SHA256
58A7E13BAE0DAB206FA061E9CA6FAF255634223F83606D5E8E861AE77A2EB254.
All package hashes/ZIP integrity/private-exclusion checks PASS. Proper self-contained
.NETDesktop9.0.9, native video DLL/notices included. Exact published assembly39/39
focused checks, native138/138 and isolated offline local-runtime startup PASS.
Clean VM/physical-device acceptance and broad UI recording-stall diagnosis remain open.
Android retained3.0.9/code107; no APK/install/OS settings/runtime switch/commit/push.
No owned processes remain. Source snapshot freezes code before this final status
postlude; released application source bytes verified exact. Full evidence/logs:
D:\BuildCache\logs\LAN-Messenger\release-3.0.10-20261017\package-verification.json.
Resume: Get-Content PLAN-SEND-FOLDER.md; release work complete, SF-07 physical
acceptance optional next. Run extracted output\LanMessenger-3.0.10-Windows\LanMessenger.exe
after exiting old app; existing user data preserved. One canonical source retained.

2026-10-17 22:03 Asia/Jerusalem Codex — Windows3.0.10 portable RELEASE CREATED
User requested new release; Windows-only scope retained. Existing File/Attach and
Fast file accept files/folders in one picker; chosen TLS/RAW mode preserved.
Self-contained x64/.NETDesktop9.0.9, approved native video DLL+notices included;
About/PE version3.0.10. ZIP64,894,151 bytes/288 files, all staged hashes verified.
ZIP SHA2564E50AE6812FB3627EB9122B104ECDB6EBE229FF9727201CA45D6751748C23609.
Exact published assembly39/39 focused checks PASS; native138/138 PASS. Isolated
startup uses package-local runtime with absent DOTNET_ROOT; not a clean Windows VM.
Physical transfer/call acceptance remains open; earlier broader WindowsUi recording
stall is not a full-suite pass. Android remains3.0.9/code107; no rebuild/install.
Outputs D:\Projects AI\LAN-Messenger\outputs: LanMessenger-3.0.10-Windows.zip,
RELEASE-NOTES-Windows-3.0.10.md; source snapshot/checksum finalization underway.
Logs D:\BuildCache\logs\LAN-Messenger\release-3.0.10-20261017. No owned process
remains, app installation/runtime switch/OS settings/push not performed. Resume:
Get-Content PLAN-SEND-FOLDER.md, R310-04 finalize source/checksum artifacts.

2026-10-17 21:54 Asia/Jerusalem Codex — WINDOWS unified file/folder attachments
implemented per PLAN-SEND-FOLDER.md; user authorized start then Windows-only/single-flow.
Existing Attach/File and Fast file share a file/folder picker; no separate Folder action.
Folders ZIP through chosen mode only: normal encrypted copy vs Fast retained RAW source;
ordinary sources and wire unchanged. Android implementation deferred/unchanged.
Final focused suite39/39 PASS, native exit0; build passed (one existing CS1998).
Logs D:\BuildCache\logs\LAN-Messenger\send-folder-20261017\final-2; output/evidence
D:\Projects AI\LAN-Messenger\outputs\.build\send-folder. Actual loopback TLS/RAW,
sender restart, cancelled Fast block/receiver restart/resume/hash/cleanup verified.
Broader WindowsUi40 PASS markers then stalled at unrelated microphone section; owned
PID23028 stopped, suite INCOMPLETE (not pass). Physical peers/Android/large-folder/disk-full
acceptance not run. No release packaging/install/commit/push; no owned processes remain.
Resume from source root: Get-Content PLAN-SEND-FOLDER.md; focused recheck command
& .\tests\FolderSend\run.ps1. SF-07 physical acceptance pending; latest package stays3.0.9.

2026-10-17 21:44 Asia/Jerusalem Codex: user authorized execution, then narrowed
scope to WINDOWS ONLY. PLAN-SEND-FOLDER.md SF-01 complete, SF-02/04/05 underway.
Normal ZIP attachment preserves unchanged encrypted wire; Android implementation
deferred. Existing Windows encrypted queue owns an independent copy after success;
temporary ZIP must survive failed sends and active imports. No build/test yet.
No owned processes. Resume: Get-Content PLAN-SEND-FOLDER.md.

2026-10-17 21:39 Asia/Jerusalem Codex: Send folder requested; PLAN-SEND-FOLDER.md
prepared with SF-01..SF-08 (Both proposed), dependencies, acceptance and testing.
Proposed folder-as-ZIP via ordinary encrypted file attachment; retains root/nested
paths/empty directories; receiver saves ZIP and extracts manually. Platform scope
and archive behavior are proposal assumptions. Await explicit start per AGENTS.md.
Plan/status documents only; no app code/build/test/install/release/commit/push.
No owned processes. Resume from source root: Get-Content PLAN-SEND-FOLDER.md,
then SF-01 after authorization. Cache D:\BuildCache; outputs
D:\Projects AI\LAN-Messenger\outputs. Prior verification remains historical.
# Windows status

2026-10-12 user reports 3.0.9 portable prompts for .NET 9.0. Artifact inspection
confirms framework-dependent Windows Desktop runtimeconfig and no coreclr/hostfxr.
PLAN-WINDOWS-SELF-CONTAINED.md prepared; Windows-only bundled-runtime release awaits
explicit start. No application changes, builds or runtime installation performed.

2026-10-12 CURRENT SCOPE: LAN Messenger only; SubnetDesk has been separated by the
user and its records below are historical. Latest LAN Messenger Windows portable is
3.0.9: D:\Projects AI\LAN-Messenger\outputs\LanMessenger-3.0.9-Windows.zip. Requested output cleanup
was blocked by command execution policy; artifacts have not been deleted.

2026-10-09 FINAL separate Helper1.3.8/build87 built/packaged, not installed/paired accepted.
Plan PLAN-SUBNETDESK-SESSION-FILE-TRANSFER.md, productioneef9c45/snapshot4bd89d8/common29462e6.
In-session Transfer file and required-password retry show all three English methods,
no username. Pending existing tab applies chosen payload; active tabs/jobs retained;
cancel file-only. New optional-file ABI rejects non-file/active channels at submission
and IO delivery; no control grant/credential reuse, no wire change. Android85 exact
APK retained, no rebuild/re-sign; no LAN Messenger production/integration changes.
Native13 new +50 prior/pure6+15/CTest3 PASS. Flutter136/full138 with fresh DLL/isolated2
native smokes PASS, actual native1.3.8/new ABI missing-session fail-closed verified.
Initial smoke fixture created two FRB instances; singleton test fix/rerun PASS, not app
failure. Widget/test/smoke analyzers clean; routing60 old info/no errors/warnings.
Native release6m26s/UI121.1s; EXE8FB8C1BC...7D9466C2/DLLB80444AD...A6DD8C72.
User confirmed Administrator during MSI install and Desktop shortcut. New private
machine MSI6A473880...473F70 readonly ALLUSERS1/elevated/x64/English/ProgramFiles/common
Desktop+Start/actual EXE shortcut keypaths/old-user HKCU launch gate/isolation and125
extracted file hashes PASS; explicit ICE0 errors/0 warnings, seven neutral font binder
notices retained. No app elevation manifest/services/firewall/driver registration/kill/
auto-uninstall/auto-launch/updater changes. Old per-user86 cannot automatic major-upgrade
to machine87: human must close/uninstall only private old Helper then approve MSI UAC;
app settings preserved, other profiles' old installations not swept. No install or
runtime switch performed; previously user/external installed86 verified read-only.
Portable5960F3E5...282AD018/source3D2A19E2...DA9A86F7/private1250 entries PASS, checksums/
release/acceptance in output/SubnetDesk-helper-cm. Unsigned/VC++ x64 runtime prerequisite;
real installation/shortcut/repair/uninstall and peer file password/code/manual Accept/
Deny/timeout/cancel/active-job acceptance pending. Local commits only/no push. Earlier
audible voice/buzz/device checks and Android warning are not declared resolved here.

2026-10-09 SubnetDesk sender86 fix built/packaged, not installed/paired accepted.
Productionab843af/source e3d0a63/common29462e6. Add + ordinary discovered/recent/favorite
Connect show English password/saved password, temporary six-digit code, manual approval.
Optional existing LAN payloads have no account/password/remember; invalid code/endpoint
blocked and method/endpoint fields cleared. Explicit legacy-account and terminal/RDP/
tunnel paths unchanged. Receiver native85/persistent defaultON/manual local Accept gates
retained, no ABI/wire/native rebuild. Exact native DLL4FA47528...808AF958 gate PASS.
13 new rendered-widget/routing guards/full Flutter123 PASS, new analyzer clean; routing
analyzer26 pre-existing info/no errors. Frontend163.4s, EXE1.3.7+86 hash46C1595D...8DD90335.
Unsigned per-user MSI AFE310FF...0AE33E55: readonly isolation/English/x64/same-version
Upgrade flag/all125 extracted hashes PASS. ICE zero errors, intentional ICE91 and exact
equal-public-version ICE61 allowed after narrow validator fix; initial warning-gate
failure documented. Seven neutral font notices retained. MSI85->86 upgrade detection
enabled; logical rollback within public1.3.7 cannot be blocked, do not reinstall85 over86.
Portable1965EED0...6782A6E5/sourceC65C94E4...92597786/private gate1240 entries PASS.
Release/acceptance/checksums in output/SubnetDesk-helper-cm; local commits only. Original
apps/config/service untouched, no MSI installation/runtime switch. Actual two-PC/manual/
code/password saved reconnect and MSI upgrade/repair/uninstall remain pending.


2026-10-09 FINAL Helper85 MSI/portable/source built and verified, not installed/runtime
switched. Private1.3.7+85; EXE6D6F7FB0...2259C794, DLL4FA47528...808AF958 exact rebuilt
native. Native50/Flutter110 pre+post/pure policy15/CTest3 PASS; native5m26s/UI104.6s.
Unsigned MSI8AE809C2...0E03CB0: independent per-user English/x64 identity, limited privilege,
readonly mutations whitelist and all125 extracted payload hashes PASS; explicit ICE zero
errors, per-user-only ICE91 warnings expected. Initial prototype ICE64 fixed by empty-
folder-only cleanup, neutral unregistered font binder warnings documented. No service,
firewall, process kill, driver/font/protocol registration, autorun/updater/app launch;
original product/config/service unchanged. WindowInjection requires existing VC++ x64
runtime; target has all three14.51.36247.0 DLLs, clean-machine install not accepted.
Source snapshot3af9c05/common29462e6/Windows private gate1237 entries PASS; binary/source
ZIP and checksums/release notes staged. Manual defaultON/saved explicitOFF/ON implemented;
actual cold/restart/lock/manual request/code/chat/saved/ring/buzz/voice and MSI install/
uninstall tests remain human-device acceptance, not inferred from build checks.

2026-10-09 SubnetDesk85 execution approved, sourcec88c34f/common29462e6. Manual request
eligibility defaults ON when unsaved; checked remembered ON/OFF, invalid preference OFF,
failedOFF save cancels pending for this run and displays unsaved error. Still no grants
before local Accept, locked/stopped/service gates and60s nonce binding retained. English
settings/error tests/full Flutter110, pure policy15 and fresh CTest3 PASS. Full release
native tests/1.3.7+85 build running. Separate per-user Helper MSI (independent UpgradeCode,
LocalAppData/Start menu, no service/firewall/process kill/drivers/autostart/updater actions)
prototype84 compile/readonly125 extractedhash/isolation PASS. WiX license Print is sole
UI-only custom action, absent install execution. No Windows signing certificate available,
MSI unsigned. No MSI installed/original app/security/runtime changed; final85 artifacts
and human install/paired/audible acceptance pending.

2026-10-09 manual default ON + saved ON/OFF requested, PLAN-SUBNETDESK-MANUAL-DEFAULT.md
prepared; planning-only awaiting start. Current84 defaults manual OFF and stores it only
in memory. Future ON allows requests, never auto-accept; locked/stopped/service gates,
60s timeout/no replay remain. Proposed Windows1.3.7/build85; no application code/build/
configuration changes this turn.

2026-10-09 reconciled84: native access14 + other filters/common total43 PASS; CTest3,
full native5m15s/UI107.6s/post-build Flutter106 PASS. Isolated MSVC builder processes fix
PATH-length orchestration failure; no global settings changed. Staged file1.3.6+84;
EXE05D4A9F4...9C9E9E4, DLL9A758176...75F74F matches rebuilt native. User Esc stopped
computer use before automated switch; new read-only process check now sees user/external
84 mainPID4420 at exact candidate path. No live UI/audibility/paired acceptance claimed.
Binary ZIP/corresponding-source archives and final output records still open.

2026-10-09 SubnetDesk CB execution approved/source9a9337b: reusable7200s code until
expiry/main restart, no success refresh, independent120s guess limits; lock/stop still
deny/hide optional access and clear manual pending. Dedicated native0.6s buzzer PCM,
voice priority/no stale queue, owned mute/remove/dispose stop and playback-error UI.
Forced pending Arabic removed; existing language preference retained. Early Flutter106/
standalone policy11/runner CTest3 PASS; full native tests and release1.3.6+84 in progress.
Observed actual83 home shows old120s/single-use, listener21118/no session. Switch and
physical audibility remain pending; no security/auth/permissions/mixer changes.

2026-10-09 SubnetDesk CB-01 resolved: two-hour/restart REUSABLE code chosen explicitly,
no successful-connection rotation. Planned availability suspend hides/denies and clears
manual pending while retaining unexpired main-process code, no grant while locked/stopped.
Rate window/cooldown remains120s, five-guess revocation/New code override retained. Plan
only/start pending; no implementation/build/audio playback/settings change this turn.

2026-10-09 SubnetDesk runtime externally switched: exact Windows83 mainPID23120 owns
21118, file1.3.5+83 and native hash1CE28159...CFB7F592 match candidate; no established
session at read-only check. User reports buzzer visual operation but apparently no sound.
Old82-switch blocker resolved, not independent code/manual/sound acceptance. New two-hour/
restart code and dedicated buzzer tone are PLANNED ONLY pending reuse choice/start. Current
code120s also drives rate window/cooldown: separate them before duration change. Buzzer
SystemSound.alert->MessageBeep(MB_OK) unconditionally returns Success; assigned file exists/
audio services Running, exact cause unknown. No OS mute/output/permissions changed.

2026-10-09 FINAL SubnetDesk83 Windows built/staged/packaged, not switched/accepted:
native4m58s/Flutter74.2s/post-build101 PASS; initial VS18 child Git-PATH build failure
repaired process-locally, reused exact rebuilt native(Cargo1.59s).36 selected native/
wire/hash + fresh runner CTest2 PASS. Portable file1.3.5+83 EXEEC2FCCC0...8A9E792,
DLL1CE28159...CFB7F592 exact final-native match. ZIP9DE936FA...739AE7E; corresponding
source2787bf3/ZIP2A1E23E2...8EAC6DB4/private gate1223 entries PASS. Full hashes/release
notes/acceptance checklist in output/SubnetDesk-helper-cm. Old82PID25660/listener21118
still running/no established session, settings/auth dialog needs human close; computer-use
denies auth/security/permission automation. Actual83 main code/password settings/manual/
paired chat/ring acceptance open. Original service Stopped/Auto/installed app untouched.

2026-10-09 SubnetDesk83 common real hash/wrong/blank/disabled/legacy compatibility1
PASS; with encrypted additive wire4 and selected root native31, total36 automated
native/wire/hash regressions PASS. Windows full1.3.5+83 native+Flutter release now running,
not packaged/running yet. Actual Windows home/code/security/paired acceptance remains open.

2026-10-09 SubnetDesk83 final native test build15m12s PASS (root compiler began
00:23:27 after stop-service source22:57, so includes807f718). Access/CM gates12,
encrypted password-only negotiation/no-fallback3, Android payload4, private updater3,
camera3 and protocol6 PASS. Additive common encrypted wire4 PASS; actual paired old/new
interop still pending. Common password-hash regression and full Windows release pending.
No Windows binary/runtime changed yet; original service/security settings unchanged.

2026-10-09 separate SubnetDesk HOME-ACCESS execution approved: source85b9941/807f718
commonb56ada4 implements automatic code in normal/incoming-only home, password-only
Settings > Unattended access, independent password disable gate and encrypted wire3
capability check/no insecure fallback. Code lifecycle owned by native listener, preserves
guess limits across rotation; stopped/locked/noninteractive receivers fail closed. Flutter
101/101 PASS; analyzer no errors/60 legacy warning-info findings. Native tests and full
1.3.5+83 build pending; currently running82 unchanged. Actual home visibility/password
settings/code/manual/ring acceptance pending; no OS service/security settings changed.

2026-10-09 SubnetDesk planned Unattended access now PASSWORD ONLY per latest user:
no username field/requirement; HA-04/04b cover existing password storage and authentication
compatibility, not a hidden account workaround. Code-main-screen and language corrections
unchanged. Planned only, no production change/build.

2026-10-09 separate SubnetDesk correction planned, not executed: build82 normal home uses
_buildNavigationSidebar, while LanOptionalAccess was only mounted in incoming-only
buildLeftPane. User wants code always on actual main home and username/password under
Settings > Unattended access. Plan requires whole-home branch tests and backend lifecycle/
auth policy review; no inferred service/prelogin expansion. See HOME-ACCESS plan; start pending.

2026-10-08 FINAL separate SubnetDesk82: full native8m50s, Flutter130.1s, final96/96 PASS;
staged1.3.4+82 runnerA7D30578...58EA2EA/DLL8EB80CAC...803CABD exact verified hashes.
Binary ZIP87668879...33C8822 and corresponding source private gate1218 entries PASS.
Old idle79 closed normally; new82 mainPID25660 owns21118/UIv1.3.4. Windows Firewall
prompt prevents further UI test until human handles it; no security settings changed.
Current host Wi-Fi192.168.1.12; old192.168.1.61 is a separate discovered peer, not updated.
Source archivea163ce7 includes featurebd628d9/common3bc0a6d + test-only Java driver/docs.
Original service Stopped/Automatic intact; code/manual opt-ins off. Actual code/manual/
chat/ringtone/mixed-peer acceptance pending; Android Keystore device synthetic test PASS
does not imply paired saved-password acceptance. LAN Messenger3.0.9 untouched/no push.

2026-10-08 separate SubnetDesk private1.3.4/build82: full Rust release PASS8m50s; Flutter
release assembling. Compiled access policy/CM preauth10/10, updater3/3,camera3/3,
encrypted LAN6/6, wire3/3 and final Flutter96/96 PASS. Source feature bd628d9/common3bc0a6d.
Android helper82 installed separately, original preserved; running Windows79 not yet switched.
Stage/hash/version/actual optional controls + paired chat/ring/access acceptance remain;
host tests are not actual receiver acceptance. Original installation/service/settings intact.
No LAN Messenger code/protocol/parity change or integration, no push.

2026-10-08 LAN Messenger 3.0.9 final release: "Messages only" presence mode (see entries below
for the implementation and the real-device trusted-call bug found and fixed on Android) confirmed
working end to end by the user's own retest (trusted contact rings through under the mode;
non-trusted caller sees "This user is in messages-only mode"; full Offline unaffected). `<Version>`
bumped 3.0.6 → 3.0.9, matching Android's 3.0.9/versionCode 107 by explicit user request (same
"numbered to match," independent version schemes convention as the 2.2.42 pair). Release build: 0
errors, one pre-existing benign warning. Full `tests/run.ps1`: passed through every suite up to
`tests/group_membership.py`, which failed on this run at a different assertion ("FullMember14
hasn't updated to a version that supports it") than it has on prior runs of this same unmodified
test file — consistent with the already-documented pre-existing, flaky, unrelated failure in this
one test (no suite here touches calls, `CallSettings`, or connection-mode UI), not a regression
from this change. Published `output/LanMessenger-3.0.9-Windows.zip` (manifest
`output/SHA256SUMS-Windows-3.0.9.txt`); not installed/device-accepted by this session beyond the
Android side's own confirmed retest. No push.

2026-10-08 latest separate SubnetDesk: chat-only80 build/package PASS, not switched;
physical cleanup acceptance pending. Code/manual access now wired in helper SOURCE,
not accepted/released: post-trust encrypted capabilities, libsodium single-use120s/5-fail
code, nonce/connId/manual60s/queue8/source2, volatile receiver toggles, native WTS query
known-active-unlocked + actual same-process listener fail-closed, early CM accept/deny-only
panel and backend preauth network/IPC/video/general/authed-channel gates. Common permission/
scope/audit/logon grant path. Policy7/7 and bridge generation PASS; native/Flutter checks
in progress. Running79 unchanged, no original install/service/permission modifications.
Android saved credentials initial APK81 verified separately; final hardening/device tests
pending. Not all requests done, no LAN Messenger feature/parity changes. See access plans.

2026-10-08 "Messages only" presence mode implemented (source only, not yet device-accepted):
the "Go offline" toolbar button and tray item now open a chooser (`ConnectionModePrompt.cs`)
instead of disconnecting immediately — "Offline (everything)" is the unchanged existing
behavior, and the new "Messages only" option stays Online (network up, presence shown, messages
sent/received normally) while setting the existing `CallSettings.AllowIncomingCalls=false`, which
already rejected incoming calls end-to-end but previously had no UI anywhere to reach it. A
contact with an explicit trusted-call grant (auto-answer voice or video) is an exception and
still rings through under this mode — `CallController.OnInvite` now computes the trusted-call
mask before the `AllowIncomingCalls` gate (previously the gate ran first and blocked trusted
contacts too) and only declines when both the mode is on and the caller has no such grant. A
non-trusted caller declined this way receives a new `DECLINE` body field (`reason: messagesOnly`)
and a new `CallProtocol.EndReason.MessagesOnly`, shown in `CallView.cs` as "This user is in
messages-only mode" instead of the generic "Declined" — a deliberate choice (the user explicitly
asked the caller to be told why). Clicking "Go online" directly from full Offline always resets
to fully available (clears any leftover Messages-only restriction); the mode itself persists
across restart via `CallSettings`' existing file, unchanged by this work. Full Offline is
unaffected: no trusted exception, same as before. `dotnet build -c Release` passes clean (0
errors, the one pre-existing benign warning). Full `tests/run.ps1` was run: it stops on
`tests/group_membership.py`'s `pair_retry` step with a transport timeout/connection-failed
assertion — the same pre-existing, unrelated failure already recorded against a clean HEAD
worktree elsewhere in this project's status history (not caused by this change; no test here
exercises calls, `CallSettings` or admission). Every test that ran before that point passed,
including all verification/group/offline suites. No package/release/commit/push. Android has the
matching change in the same session; see `android/STATUS.md` and `../PROJECT_STATUS.md`'s
feature comparison. See `../PLAN-CALL-DO-NOT-DISTURB.md` for the full task breakdown and open
device-acceptance checklist (trusted-contact ring-through, caller-visible reason text, and
presence-while-restricted all still need real-device confirmation).

2026-10-08 SubnetDesk chat memory continuation: helper05a206d shared Flutter cleanup implemented.
CM message identity includes connId, ends/disconnected cards/snapshots clear that session's
messages and selected draft/unread state; sender error/reconnect/close/dispose clear outgoing.
Late async receive guarded; fold/tab does not erase active chat. Logical state cleanup only.
Final Flutter89/89 PASS (memory8 + lifecycle8), Windows frontend1.3.3+80 PASS149.0s. Distinct
Windows-x64-v1.3.3-build80-private staged; EXE SHA256
4DE1DB3470DC63182AE6CEE42E271CE93E9E8EDB828E85BDD2F8A2FEE58A6576/FileVersion1.3.3+80,
existing no-updater DLL9054FD39...F2D570 verified unchanged. No runtime switch/install/service
or permission changes; currently used build79 has NOT gained the chat fix. Paired disconnect/
reconnect/network-loss acceptance pending. Android APK80 building separately. Password store,
temporary code and manual approval remain approved NOT implemented; not all requests done.
See ../PLAN-SUBNETDESK-CHAT-MEMORY.md. LAN Messenger code/protocol/parity unchanged.

2026-10-08 follow-up to79 handoff: main5476/build79 now has established phone .51 connection
on21118 and actual child CM23876 from the79 folder. User reports Failed to start voice call;
filtered phone helper PID16032 log explicitly shows missing RECORD_AUDIO, then recorder/call
startup failure. Android helper permission remains granted=false/AppOps ignore while original
package is granted=true. This recorded failure is helper microphone denial, not evidence of
failed Windows ring playback. Firewall prompt disposition not observed; no permission actions
automated. User must handle helper mic then retry. No audible79 acceptance yet, no Windows/
Android code/build/settings/signing or service changes. See shared voice diagnosis.


2026-10-08 SubnetDesk build79 runtime switch authorized ("switch version and test"). User
closed78; no active TCP21118 session. Initial raw-path Computer Use launcher opened installed
1.3.0, detected by actual path/UI; closed normally before testing. Using explicit process:path
launch now starts main5476 from Windows-x64-v1.3.3-build79-private; listener21118 owned by5476,
Wi-Fi192.168.1.12. EXE hash B193AFA86ED565D2ED53C9BA400EBC6BCBD48CA0CA13D33B80AFDE658F6EE3AD,
FileVersion1.3.3+79 and preserved private DLL hash verified. UI backend label remains1.3.3.
Windows Firewall access permission prompt appeared over scrcpy phone window; skill requires
human handling and automation stopped without permission input. No phone call/ring acceptance
yet on79. Original service Stopped/Auto/path and installed files unchanged; no audio output/
volume changes, no Android rebuild/install or LAN code/wire/parity changes. Frozen archives
and helper source4e4ba6a unchanged. Await user handling then phone-originated audible test.


2026-10-08 SubnetDesk ringtone physical acceptance on running1.3.3+78 FAILED: user heard
no sound; actual incoming CM7416/main25332 shows Accept/Dismiss with app ring mute off.
SystemSound.alert uses Flutter MessageBeep with unchecked return; snapshot/add paths could
miss starting ring. Verified source gaps, not a proved single runtime cause. Approved Windows-
only repair now uses app-owned PCM/checked native WinMM start/stop on normal app audio session;
failure displayed. Snapshot/event/add synchronize authorized connected pending sessions;
local answer tombstone prevents stale sync restarting; mute/cancel/disconnect/timeout/dispose
stop actual audio. Helper4e4ba6a local commit; no push. Frozen-source Windows frontend build79
PASS132.1s, Flutter73/73 and CTest2/2 PASS. New folder/binary ZIP/source ZIP complete;1199-entry
source/private gate pass. FileVersion1.3.3+79, backend remains1.3.3 with verified unchanged
DLL hash. See output/SubnetDesk-helper-cm/RELEASE-1.3.3-BUILD79.md and hash manifest.
NOT switched: main25332 still on78; user's repeated no-sound call during build also tested78,
not79. Await session-safe user direction and real audible acceptance. Android APK/signing,
frozen78 artifacts, installed service/files and LAN Messenger code/wire/parity unchanged.


2026-10-08 latest separate SubnetDesk helper checkpoint: View camera removal explicitly
approved and implemented in UI and native outgoing/incoming guards. Screen/control and voice
remain in scope; LAN Messenger video/code unchanged. Version1.3.3+78 native/Flutter releases
and Flutter65/65 pass; native camera3/3, updater4/4, chat attention5/5, encrypted protocol6/6,
CM launch1/1 pass. Candidate/binary and matching source ZIP complete (helper12a8dac;
private gate1193 entries). User-approved runtime switch: old1.3.1 closed normally with no session;
new visible PID25332 owns21118/UIv1.3.3. Windows Firewall prompt requires manual user handling;
automation paused, paired physical screen/voice/camera/ring/buzzer acceptance pending. Original
installed service Stopped/Auto/path unchanged; no installed-release replacement.
Updater shutdown/buzzer/ring implemented; access modes and reconnect chat-memory cleanup pending.
Android-only build support now helper8a66332/native ARM64 release PASS; Windows artifacts
remain matched to12a8dac and untouched. Android1.3.3/code2078 APK verification, side-by-side
install/startup smoke and corresponding-source packaging now pass; paired acceptance still pending,
including manual Windows Firewall/fresh-helper microphone permissions.

2026-10-08 SubnetDesk private helper execution checkpoint: user approved permanent updater
shutdown and all listed buzzer/ringtone/access-mode work. Native updater policy and UI removal,
buzzer protocol/UI and Windows ring are implemented in helper source; focused Flutter17/17 and
first Windows Rust release pass. Final frontend/Android builds and physical acceptance pending;
running1.3.1 and original phone package remain unchanged. Three access modes/Android credential
store remain approved pending implementation. LAN Messenger source/parity/signing unchanged.

2026-10-08 SubnetDesk buzzer execution approved; source work started, no new build or device
acceptance yet. Phone microphone permission granted and original Android connected to
candidate1.3.1 with automatic CM24552; voice/listening retest pending. New saved-password/
temporary-code/manual-approval request remains plan-only in ../PLAN-SUBNETDESK-ACCESS-MODES.md.
No authentication redesign or LAN Messenger code/parity change during buzzer implementation.

2026-10-08 separate SubnetDesk buzzer receiver plan prepared (not implemented): short sound,
matching-chat/dock indication, mute and receiver-enforced rate limits, paired with Android
sender. Await explicit start; see ../PLAN-SUBNETDESK-CHAT-BUZZER.md. No persistent chat/buzz
history requested or added. Android voice failure is now confirmed by phone log as missing
RECORD_AUDIO permission, not an established Windows audio fault. Permission unchanged and
audible paired retest pending; Windows1.3.1 binary/service/acceptance gates unchanged.

2026-10-08 user accepted initial visible incoming SubnetDesk1.3.1+76 dock ("ok now this is good").
Live Android .51 -> Windows .12:21118 session belongs to main candidate PID4052. CM PID12188 is
a child of that receiver, running candidate --cm with native window handle656146, not the
manual startup probe. Original service still Stopped/Auto. This accepts initial incoming dock
visibility only. Do not infer physical fold/draft/unread, bidirectional chat, audible Voice,
multi-session/DPI, installed-service/prelogin/reboot acceptance or LAN Messenger integration.
Documentation only; binary/source artifact hashes unchanged. Android password-save not started.

2026-10-08 authorized separate SubnetDesk runner repair: trim helper preserves final character
and safely handles empty/all-whitespace. Actual production-header regression old0/17 -> fixed17/17,
CMake/CTest1/1, launch-policy2/2; Flutter53/53. Full Rust release passes (46 existing warnings),
Flutter Windows Release passes. Local candidate1.3.1+76, CLI1.3.1/exit0; DLL hash matches rebuilt
Rust output. Runtime switched at09:47:38 to candidate PID4052 owning .12:21118. Manual --cm
survives5s/reaches Flutter FFI cm; idle no-client probe later closes consistent with6s idle policy.
Incoming-session native panel/fold/chat/audio NOT accepted; user phone reconnect requested.
Old installed files/service startup unchanged; service Stopped/Auto. No Android/LAN Messenger
code or wire changes. New binary/corresponding-source archives complete under
output/SubnetDesk-helper-cm; source commit2aa0dc7 plus pinned sources;1180-entry private gate pass.

2026-10-08 SubnetDesk actual incoming dock acceptance FAILED with the new receiver active.
Android .51 session Established on candidate PID1896/.12:21118; no --cm process persists.
Main log at09:33:20/09:33:33 reports Failed to connect to connection manager; direct --cm
diagnostic exits1 without disconnecting main. Native runner's trailing-space trim deletes
last actual character (--cm -> --c), so the single-instance allowlist rejects it. Confirmed
upstream bug missed by prior widget/launch-policy tests. Planning-first repair and distinct
version/native acceptance tasks in ../PLAN-SUBNETDESK-WINDOWS-RUNNER.md; code/build unchanged.

2026-10-08 user-approved SubnetDesk backend handoff completed on 192.168.1.12. Normal service
stop lacked rights; elevated path-validated helper succeeded. Original service Stopped/Auto,
original installed path/files untouched. Old server, --cm-no-ui and tray removed from runtime.
Candidate restarted as PID1896; TCP21118 ownership verified at the candidate path and native
main-window handle exists. Incoming-session dock, fold/unfold, paired chat and audible Voice
NOT accepted yet; phone reconnect requested. Automatic startup remains, so a Windows reboot
may restore the original backend. No version bump or installed release replacement.
Evidence: output/SubnetDesk-helper-cm/checks/stop-old-backend.log and continuation plan.

2026-10-08 separate SubnetDesk helper candidate built: all 16 native packages, full-feature Rust
DLL (flutter,software-update,hwcodec,vram), Flutter Windows Release and auxiliary DLLs succeed.
Rust policy 2/2; full Flutter suite 53/53; isolated-data CLI startup exit0/version1.3.0.
Candidate in `D:/Projects AI/LAN-Messenger/outputs/SubnetDesk-helper-cm/Windows-x64-v1.3.0-cm-dock`.
Graphical CM, paired chat/audio, DPI and service behavior NOT accepted yet. Existing original
service remains Running/Auto at C:/Program Files/SubnetDesk/SubnetDesk.exe --service; not stopped
or replaced. A session-safe, user-approved backend handoff is required before paired testing.
LAN Messenger application/protocol unchanged; Android remember-password request still planning only.

2026-10-07 separate SubnetDesk helper work (not a LAN Messenger feature/release): the user
authorized repair and requested a TeamViewer-style bottom-right foldable session/chat dock.
Helper source now restores visible Windows Flutter CM launch, removes automatic minimize,
adds the dock/session selector and folded unread indicator, and reuses existing Chat/Voice/
Disconnect handlers. Rust launch-policy 2/2 and full Flutter suite 53/53 checks pass (including
5 dock tests); modified Dart analysis has no errors. Full analysis retains upstream style warnings.
Full helper build and Windows/Android physical acceptance remain pending. LAN Messenger app,
protocol, Android code and installed SubnetDesk executable unchanged. See
`../PLAN-SUBNETDESK-CONTINUATION.md`; helper source/status in
`D:/LAN-Messenger/reference/SubnetDesk-v1.3.0/source/zibo-chen-SubnetDesk-1d3ac5a`.

2026-10-06 user-requested test-candidate package 3.0.6, packaging the call-window restyle
follow-up below: `<Version>` bumped to 3.0.6, published framework-dependent via `dotnet publish -c
Release`. 0 errors. Zipped as `output/LanMessenger-3.0.6-Windows.zip` (7,584,082 bytes; manifest
`output/SHA256SUMS-Windows-3.0.6.txt`). Not device-tested.

2026-10-06 call-window restyle follow-up (source only, not packaged yet): the earlier navy/blue
pill-button restyle only reached `Program.cs`'s main toolbar; `CallView.cs`'s own buttons (Hang
up, Mute, Add video, Accept/Decline, recipient speaker/camera/front/rear) still had the stock 3D
WinForms look, as the user's screenshot showed. `StyleButton` in `Program.cs` was split: a new
`MakePill` applies the flat/rounded shape without touching color (for Accept=green/Decline=red/
Hang up=red, whose color is semantic and must survive), `StyleButton` builds on top of it for the
rest. Both are now `internal` so `CallView.cs` can call them. `dotnet build -c Release`: 0
errors. Not yet packaged.

2026-10-06 user-requested test-candidate package 3.0.5, packaging the frame-validator fix below:
`<Version>` bumped to 3.0.5, published framework-dependent via `dotnet publish -c Release`. 0
errors. Zipped as `output/LanMessenger-3.0.5-Windows.zip` (7,583,866 bytes; manifest
`output/SHA256SUMS-Windows-3.0.5.txt`). Not device-tested.

2026-10-06 trusted/regular call frame-validator fix: mirrors the same-day Android fix.
`CallVideoProtocol.cs`'s v2 INVITE validator required an exact key set (`caller`,`callee`,`media`),
rejecting the new optional `trust` key on both send (user-visible "Refusing to send an invalid
call frame") and receive. Now accepts the body with or without `trust`, requiring exactly
`"ignore"` when present. Verified via the shared `tests/video-contract/run.ps1` corpus (116 frame
records, 0 Android/Windows diffs, three new rows for this exact case). Not yet packaged.

2026-10-06 user-requested test-candidate package 3.0.4, packaging the trusted/regular prompt
bugfix below: `<Version>` bumped to 3.0.4, published framework-dependent via `dotnet publish -c
Release`. 0 errors. Zipped as `output/LanMessenger-3.0.4-Windows.zip` (7,583,799 bytes; manifest
`output/SHA256SUMS-Windows-3.0.4.txt`). Not device-tested.

2026-10-06 trusted/regular prompt bugfix (source only, not packaged yet): mirrors the same-day
Android fix. `StartCallToSelected()` checked `engine.TrustedCallMask(peerId)` (grants this device
gave to others, the wrong direction) instead of the grant the OTHER device reports holding over
this one. Fixed via a new `CheckTrustedGrantThenCall(peerId)` that runs
`engine.RefreshRemoteCallGrant(peerId)` + `RemoteCallGrantStatus(peerId)` on a background task
before deciding whether to show the prompt (`ConfirmTrustedCall`, extracted into its own method).
`dotnet build -c Release`: 0 errors. Not packaged or device-tested.

2026-10-06 user-requested test-candidate package 3.0.3, packaging the per-call trusted/regular
choice below: `<Version>` bumped to 3.0.3, published framework-dependent via `dotnet publish -c
Release`. 0 errors, one pre-existing unrelated warning. Zipped as
`output/LanMessenger-3.0.3-Windows.zip` (7,583,569 bytes; manifest
`output/SHA256SUMS-Windows-3.0.3.txt`). Not device-tested; needs a real paired call against the
matching Android 3.0.3 build before acceptance.

2026-10-06 per-call trusted/regular choice (source only, not packaged yet): mirrors the same-day
Android change. `StartCallToSelected()` now checks `engine.TrustedCallMask(peerId)` and, only
when non-zero, shows a small custom dialog ("Call as trusted", pre-selected default button vs
"Call normally") before placing the call. `CallSession.cs` gained `RegularCall`;
`CallController.cs`'s `StartCall` overload sends `invite.B["trust"]="ignore"` on the wire only for
"Call normally" (the common case is byte-identical to before); `OnInvite` reads the same key and
zeroes the trusted mask for that call; `SetRemoteCamera`/`SetRemoteSpeaker`'s existing re-check
guards now also refuse when `session.RegularCall`, alongside `ChatWindowCalls.cs`'s
`RecipientControlMask`/`RefreshRecipientGrant`. `dotnet build -c Release`: 0 errors, one
pre-existing unrelated warning. Not published/packaged/device-tested; needs a real paired call
against the matching Android change (see android/STATUS.md) before acceptance.

2026-10-06 user-requested test-candidate package 3.0.1, packaging the UI pass below
(selection-gated buttons, navy/blue restyle): `<Version>` bumped to 3.0.1, published
framework-dependent via `dotnet publish -c Release` (requires .NET Desktop Runtime 9, same shape
as every prior Windows release — not the one-off self-contained portable bundling 3.0.0 used).
0 errors, one pre-existing unrelated warning. Zipped as
`output/LanMessenger-3.0.1-Windows.zip` (7,582,902 bytes; manifest
`output/SHA256SUMS-Windows-3.0.1.txt`). Not run on this machine beyond the build itself; no
device acceptance claim.

2026-10-06 UI pass (source only, not a release, not re-packaged): (1) conversation action
buttons (`verify`, `members`, `leaveGroup`, `clear`, `callButton`, `fastTransfer`, `attach`,
`recordVoice`) are now hidden (`.Visible`), not just disabled, until a conversation is selected
— gated in `ChatWindowRender.cs`'s single `RenderCore()` alongside the existing `.Enabled`
assignments. (2) Classic/elegant restyle to match the same-pass Android restyle: `Program.cs`'s
`Accent`/`HeaderDark`/`Ink`/`BubbleMine`/`SeenBlue`/`PanelBg` constants and the matching teal
`Color.FromArgb(...)` literals in `CallView.cs` moved from the WhatsApp-green palette to a
navy-header/blue-accent palette; a new `StyleButton(Button,bool primary=false)` helper (reusing
the existing `RoundCorners` region-clip trick) gives the toolbar/action-row/Send/Attach buttons a
flat, pill-shaped look — light accent tint for ordinary actions, solid accent fill for the one
primary action per row. Accept/Decline/Hang-up on the call window keep their existing
green/red semantic colors; two minor file-attachment buttons (`saveFile`, `preview`) were not
restyled. `dotnet build -c Release`: 0 errors, one pre-existing unrelated warning
(`ChatWindowVoice.cs` CS1998). Not published, packaged, or device-verified — a source-only
checkpoint; packaging was not requested.

2026-10-06 user-authorized3.0.0 Portable x64 package: self-contained .NET9.0.9, native
video DLL and WebRTC notices bundled. Published0 errors, packaged native138/138,
WindowsCallUi11/11, startup pass with isolated data. No installer/.NET install required;
user identity/history still use LocalAppData/LanMessenger (no data migration). User confirms
closed camera cover, now open; image retest/listening/stress pending. No full acceptance claim.

2026-10-06 authorized paired video test: Connected/Video and changing phone-camera image
rendered on Windows; Windows local preview and phone remote view black, cause undetermined.
Clean hangup after about 92 seconds. Physical test exposed reversed Camera off/on command;
fixed and WindowsCallUi 11/11. Paired toggle retest, Windows-originated usable image,
listening quality and full stress gate remain pending; no final video release claim.

2026-10-06 paired continuation: user-authorized phone selection now includes Lap and ultra;
both devices Online. Android-originated voice-only call answered through Windows UI reached
Connected/Voice, then clean Windows hangup after about 39 seconds (cause=none). No camera
started; listening quality and paired moving-image acceptance remain pending. Older selection
blocker below is superseded. See execution evidence for the initial UI-recovery ringing timeout.

## 2026-10-06 Windows video completion execution checkpoint (development only)

Execution authorized by the user. Existing uncommitted Windows video/permissions work was retained
and completed with consent-gated real default-camera capture, local preview, bounded UI frame delivery,
native error propagation, serialized output-buffer/lifetime access, generation retry and unconditional
owner cleanup. Native video now produces a single VP8 m-line and ICE index 0, matching the existing
Android contract; its earlier audio+video SDP could not pass the shared production validator.
Camera toggles reuse the negotiated sender. Local camera failure preserves receive video and audio.
Initial unavailable-video answers fall back to voice; mid-call Accept/Decline video now appears and
starts/cancels coordinator work without duplicate signaling. Terminal call snapshots own their cause.

Automated: Windows Release 0 errors (existing CS1998); call/video 359/359; native ABI 39/39;
native managed/real-transport 138/138 (20 lifetimes, three generated ICE/DTLS/VP8 sessions);
call UI 9/9; dummy NativeAudioReadiness 24/24; shared frame/capability corpora 113+38 agree.
Local physical Windows default-camera preview and stop/reopen pass 2/2, with no remote peer.
Full tests/run.ps1 again stops on the recorded pre-existing FullMember capability failure in
group_membership; the later migration/ownership/Offline/UI checks are run separately.

Android SM-A075F was upgraded in place to original-signer 2.2.71/code98 dev candidate; first-install
time unchanged. Actual Windows↔Android calls remain pending: that phone's Direct connections list
currently exposes ultra while Windows Lap shows it Offline. The selected-device policy was preserved.
Default camera only; alternate selection, busy/unplug physical checks, all-DPI/10-minute stress and live
recipient-control acceptance remain open. Windows version remains 2.2.42; no final release or push.
See [execution evidence](video-calling/EVIDENCE-WVR-COMPLETION-20261006.md) and
[current completion plan](video-calling/PLAN-WINDOWS-VIDEO-READY-COMPLETION.md).

## 2026-10-06 call v2 regression repair (not a release)

Two real-device call regressions are fixed. Both were latent v2 bugs, unreachable while the CALLCAPS
probe failed and every call ran on protocolVersion 1; the v2 enabler at `ChatWindowCalls.cs:41`
(`VideoEnabled = true`) plus the HELLO-ordering fix at `PeerEngine.cs:236-238` made the probe succeed
and exposed them. Task contract, with the full diagnosis and evidence:
[video-calling/TASK-CONTRACT-CALL-V2-FIX.md](video-calling/TASK-CONTRACT-CALL-V2-FIX.md).

**Root cause 1 — Windows→Android died with `EndReason.MediaError`.** `CallVideoProtocol.ValidSdp`
required the m-line transport to be exactly `UDP/TLS/RTP/SAVPF`. SIPSorcery 10.0.17 — the Windows
adapter — emits `UDP/TLS/RTP/SAVP`. The validator refused it, `SendFrameTo` threw `IOException`, and
a bare `catch` turned that into `EndCallLocked(MediaError)` while discarding the exception. Both ports
now accept exactly the two legal profiles, `SAVP` and `SAVPF`; `TCP/TLS/RTP/SAVP`, `UDP/TLS/RTP/SAVPX`
and every other token stay refused, because DTLS over TCP is a different transport, not a different
profile.

**Root cause 2 — Android→Windows could be neither answered nor ended.** `CallSignaling.Make` never
allocated the frame body, so `CallSignaling.Accept` returned `B == null` and the controller's
`accept.B!["media"] = …` threw a `NullReferenceException` *after* the session had moved to `Connecting`
and *before* any snapshot, with the ring watchdog already cancelled. The accept therefore neither
reached the wire nor left any way out of the call. `CallSignaling.Accept` now allocates the body, the
same body Android's `Frame` constructor has always provided. A v1 ACCEPT still serializes to exactly
the same bytes — `Serialize` only emits `b` for a non-empty body — and that is now asserted.

Accept ordering is fixed in both answer paths (`AcceptAsync`, `SendAnswerLocked`): the ACCEPT goes on
the wire **before** the state moves to `Connecting` and before the ring watchdog is cancelled, and a
send that fails ends the call instead of stranding it. The three media-negotiation `catch` blocks now
record the cause instead of discarding it, through a single `FailMediaLocked` helper, exposed as
`LastFailureReason` and a `MediaFaulted` event. `call-diagnostics.log` gained a `cause=` field and an
`event=accept-failed` record for failures that produce no snapshot of their own, both written through
one tab-collapsing helper so a multi-line exception message cannot corrupt the file. The fire-and-forget
`_ = callController.AcceptAsync()` now has an observed continuation that reports a failed answer
instead of dropping it.

Verification, all on this tree:

| Check | Result |
|---|---|
| `dotnet build windows\LanMessenger.csproj -c Release` | 0 errors (1 pre-existing CS1998) |
| `dotnet build tests\CsharpHarness\CsharpHarness.csproj -c Release` | 0 errors |
| `CsharpHarness --call-video-check` | 338 passed, 0 failed (was 324; +14 new) |
| `CsharpHarness --call-frame-fixture-check` | 113 records, 0 failures (was 107; +6) |
| `tests/video-contract/run.ps1 -CsharpHarness …` | 113 frame + 38 capability records agree three-way |
| `tests/WindowsUi` | PASS |
| `tests/run.ps1` | PASS except `tests/group_membership.py` |

The new checks were proven to fail against the pre-fix code, not merely to pass against the new one:
reverting only the two source clauses makes **18 pre-existing** checks fail, because
`FakeCallVideoMedia` and Android's `FakeCallMedia` now emit `SAVP` instead of the `SAVPF` that agreed
with the validator by construction. That is the specific reason the suite stayed green while every real
call failed.

`tests/group_membership.py` fails on `Can't change this group's membership: FullMember… hasn't updated
to a version that supports it`. This is **pre-existing and unrelated**: it reproduces identically in a
clean `git worktree` at HEAD `902e92d` with no working-tree changes. It is not caused by this work and
is not fixed by it. Everything after it in `tests/run.ps1` passes when run individually.

Not done, deliberately: the reordering of the accept path has **no** automated test. `OnInvite` refuses
a peer absent from `PeerEngine.Peers` with a matching fingerprint, so reaching `AcceptAsync` needs two
live `PeerEngine`s paired over a real loopback connection — machinery `--call-video-check` deliberately
does not have. Its absence must not be read as that path being correct.

Physical acceptance is still outstanding and no claim of working calls is made: the disappearance of
`MediaError` is not evidence of a working call. MT1–MT6 in the task contract need two devices —
Windows→Android voice connects with two-way audio; Android→Windows incoming call can be accepted;
hang-up ends the call on both devices from either side; "Accept with video" no longer silently no-ops.
Once `SAVP` is accepted, a real SIPSorcery session begins on a path that blocks the UI thread
(`new RTCPeerConnection(null)` measured 192–1389 ms inside `CallController.gate`), so new symptoms are
possible. No release, no version bump, no commit, no push. Android changed only in the mirrored
validator clause and the fake's transport string.

## 2026-10-05 receive-only Windows video checkpoint

Windows source now enables the native video adapter when the verified ABI 1.1 bridge is present.
The bridge advertises a VP8 receive-only transceiver before the first offer; the managed adapter
now applies local offer/answer descriptions, polls and forwards real ICE candidates, reports media
readiness only after ICE reaches connected/completed, and labels remote offer versus answer
explicitly. ABI 1.1 adds a bounded native frame callback: decoded remote I420 is converted to BGRA,
copied at the managed boundary and rendered into the call window. This makes the intended first
usable direction Android-camera -> Windows display; Windows camera capture deliberately remains
disabled (`CameraEligible=false`) rather than substituting synthetic capture or claiming webcam
support. Probe/ringing still do not enumerate or open a camera.

The recipient-control bar from the preceding checkpoint can now become visible on a real v2 call:
Windows must be the original caller, the Android Slave grant must be freshly confirmed, Speaker is
available while connected, and Camera/Front/Rear require the live video leg. New native artifact:
`outputs/.build/video-media/bridge-c3bc54a8b16445298599dc029a100a99`; NativeBridge 39/39,
call/video 324/324, Windows Release build 0 errors with one pre-existing CS1998 warning. The updated
app was launched for user testing. No ADB device was connected, so Windows<->Android image/control
acceptance is pending and no release/parity claim is made. Android/wire unchanged; no commit/push.

The call window no longer falls back to the old compact layout when capability probing returns v1:
voice and video now share the larger arranged shell, centered contact initial and grouped action
bar. A v1 fallback is labelled `Voice call - video unavailable for this connection`, making a
failed/legacy capability result visible instead of looking like an old binary. Rebuilt and relaunched
for the next physical retry; visual acceptance remains pending.

## 2026-10-05 recipient controls and call-window layout

The existing `Permissions...` entry is retained. The call window now has a separate, visually
grouped `Control recipient` bar with Speaker on/off and, during live video, recipient Camera
on/off plus Front/Rear controls. Visibility matches Android's direction: Windows must be the
original caller (Master), the call must be Connected/v2, and the Android Slave must have returned
a fresh certificate-bound grant. Windows refreshes that grant on connection and every five seconds;
unknown, failed, expired, revoked, changed-certificate, callee-role and ended-call states hide all
controls. Every click rechecks the same confirmed direction, and `CallController.SetRemoteCamera`
and `SetRemoteSpeaker` were corrected to authorize from `RemoteControlDisplayMask` rather than the
opposite-direction local Masters store. Camera controls additionally require a live video leg.

Important current-product limit: Windows production video remains disabled and therefore negotiates
v1 voice calls. `REMOTE_*` is a v2 contract, so these controls intentionally do not appear in the
current voice-only runtime; showing them would be a nonfunctional compatibility bug. The UI and
authorization path are ready for the production video switch, but real Windows-to-Android control
acceptance remains blocked on Windows video completion. Automated: Release build succeeds (0 errors,
one pre-existing CS1998 warning); call/video harness 324/324 including focused role/state/scope/v1
visibility cases. Android and wire protocol unchanged. No release, commit or push.

## 2026-10-05 Masters / Slave call-permission lists

Windows source now exposes a `Permissions...` entry with the same directional meaning used by
Android: **Masters** lists verified devices that this Windows installation granted call access to,
and **Slave** lists verified devices that reported granting access to this Windows installation.
Masters is backed by the existing certificate-bound local grant store and opens the existing
trusted-call editor, so individual voice auto-answer, video auto-answer, remote-camera and
remote-speaker grants can be changed or revoked. Slave is deliberately read-only: it queries the
existing authenticated `CALLGRANTS/1` responder, refreshes online verified peers every five
seconds or on demand, distinguishes current, last-known/offline and unknown results, and never
treats the displayed remote mask as local authorization. Certificate changes/revocation discard
the cached presentation. No Android or wire-format change was needed.

Automated verification: Windows Release build succeeds with 0 errors and 0 warnings; the focused
Windows call/video harness passes 317/317. The native-window surface
was unavailable to the computer-control session, so final visual/device acceptance of the two
dialogs remains pending and is recorded separately from implementation and automated verification.
No package, release, commit or push was produced.

## 2026-10-05 Android-to-Windows distorted audio regression repair

The reported Android-to-Windows call audio was traced to uncommitted Windows audio changes
that switched the production preference from G722 to PCMU while leaving the winmm device at
16 kHz, and reduced the fixed PCM frame from 640 bytes/20 ms to 320 bytes. PCMU is an 8 kHz
codec, so decoding it into a 16 kHz playback path produced the observed timing distortion and
choppiness. Restored the established Android-compatible G722-first negotiation and the
640-byte 16 kHz/20 ms capture/playback contract. The first listening retry then isolated a
second, outbound-only defect: the Windows microphone passed 320 decoded PCM samples to
`SendAudio` as 320 RTP timestamp units. G722 has 16 kHz PCM but an RFC-defined 8 kHz RTP
clock, so each 20 ms packet must advance by 160, not 320; the wrong value advertised 40 ms
between packets and produced regular gaps on Android. `RtpDurationFor` now applies that G722
conversion (while leaving other codecs unchanged). A reflection-level focused check confirms
G722 320 samples => 160 RTP units and PCMU 320 => 320. Also repaired the adjacent malformed
`RequestVideoClicked`/`HangupClicked` binding that otherwise prevented the current tree from
building. Windows Release build succeeds with 0 errors and the one pre-existing CS1998 warning.
Android source and wire protocol are unchanged. A single Android-to-Windows call was initiated
after the first repair; user listening reported the Lap/Windows microphone still choppy, which
is the evidence that exposed the RTP-clock defect. Post-clock-fix audible acceptance remains
pending. No package, release, commit or push was produced.

User acceptance after the RTP-clock correction: audio became "much better" and the severe
cutting was removed, but the laptop microphone remained low and not fully clear. The production
winmm path supplies raw PCM and has no WebRTC AGC/noise suppression/AEC. A bounded microphone-
only conditioning pass initially used fixed gain; user listening still found it slightly low. The
current source therefore uses bounded adaptive microphone gain: meaningful speech targets RMS
5000, gain is limited to 1x..12x, rises gradually, falls faster for loud input and retains signed-
16-bit saturation. Silence below RMS 100 does not increase gain, which avoids lifting room noise
between speech. Optional diagnostics remain gated by `LANMESSENGER_AUDIO_DIAGNOSTICS` and record
timing/levels only, never audio. The captured diagnostic evidence showed stable 20 ms delivery but
very low raw laptop input (RMS 58.8, peak 2267), supporting level conditioning rather than another
packet-timing change. Focused RTP/gain/limiter checks and Release build pass; physical listening of
the adaptive version remains pending. This does not claim noise suppression or echo cancellation.

## 2026-10-05 native bridge crash/empty-offer repair

Captured original AV without WER registry changes. Missing codec factory dependencies
corrected; hardware-free dummy ADM and bounded async SDP completion now pass NativeBridge
39/39, readiness 24/24 and 20 audio offer/answer/teardown cycles. Release build: 0 errors.
Full tests/run.ps1 exit 0 (including Windows UI); call-video 317/0. Historical group-membership
flake remains unresolved, although this run passed. Code committed locally as 3943a59.
[Evidence and limitations](video-calling/BRIDGE-CRASH-REPAIR.md).
WVC-06/T02 remain Partial: no physical CoreAudio/authenticated replacement-audio acceptance.
WVC-08 blocked, production video disabled. No release/push.

## 2026-10-04 WVC-03 advisory review: corrected, gate PASS, input selected for Section B

Reviewed current Chromium advisories against the exact pinned M155 input. An earlier pass of
this review **stopped without selecting the input**; that pass was wrong, and the correction
is recorded here in full rather than quietly overwritten. Full evidence:
[WVC-03 advisory review](video-calling/WVC-03-ADVISORY-REVIEW.md). **No security clearance is
claimed and none was given** — what changed is that the blocking finding was a false one.

**The correction.** The stop was justified by CVE-2026-103631 (*High*, buffer overflow in
WebRTC) being absent from the pin. That conclusion came from an *inferred* M155 branch-point
date versus the M154 stable release date, and it is wrong. Fetching the pinned commit
`f89edcb7be1f4be029ee7186e36b2b35ec03373e` from official upstream
(`webrtc.googlesource.com/src/+/f89edcb7…`) shows it is titled
`[M155] Harden payload capacity and reduction checks in RTP packetizers`, carries
`Bug: chromium:567088927` — the advisory's own bug id — sits at
`refs/branch-heads/8059@{34859}` (our branch), and was cherry-picked from
`fc6666263eafa63878d02102189e3dabe9c90455`. **The pin *is* the fix**, so the build contains it
and no re-pin is needed. The R01 disposition table had in fact recorded this correctly at the
time; the later pass re-derived the same advisory as unresolved and did not check it.

**Second correction: 25 components, not 24.** The `NOTICE` inventory is 25, not 24. The
earlier count dropped `libc++` because its extraction regex character class excluded `+`.
`libc++` is MIT/NCSA with LLVM exceptions, inside the set already approved.

**Licence delta versus prior approval: zero.** The shipped inventory is the same 25 names R01
already read and approved (BSD variants, Apache-2.0, MIT/NCSA legacy LLVM terms with LLVM
exceptions, IJG/zlib, FFT/ooura permissive, G711/G722/sqrt public-domain; no geographic-use
restriction). There are no newly introduced and no previously unapproved components, so the
allowlist question the earlier pass left open is answered by comparison rather than by a new
approval. Copyleft screening still returns no AGPL/GPL/LGPL obligation, no CC-BY-NC and no
Commons Clause: the 6 `GPL` hits are the Apache-2.0 appendix plus a public-domain dedication,
and all 88 `MPL` hits are substrings of `SIMPLY`/`IMPLIED` inside BSD warranty text.

**The gate was rewritten and now derives its verdict.**
`tests/video-feasibility/windows/audit-upstream.ps1` — not `audit-input.ps1` — is the gate for
this input. The earlier pass identified `audit-input.ps1`'s defects but missed that it audits
the **m150 DLL archive** (defaults to `libwebrtc-win-x64-release.zip`, requires exactly one
`lib/libwebrtc.dll`, hardcodes m150-era `reasons` and constant
`gate`/`selected`/`securityDispositionComplete`). The M155 candidate ships zero DLLs — only
`sdk/webrtc/lib/webrtc.lib` — so that script throws on the real input. It is now marked
superseded and its verdict deliberately left untouched; editing `gate = 'HOLD'` to `PASS`
would have been self-approval.

`audit-upstream.ps1` now audits **both** the official upstream archive
(`webrtc.windows_x86_64.zip`, 751,214,637 bytes, SHA-256 `3460e4fe…`, 40,995 entries) and the
vendored package a build would reference, computes `gate` from accumulated `$fail`/`$unresolved`
lists instead of asserting it, builds `reasons` from those lists, and proves store-and-forward
integrity by hashing both copies of the library: 369,225,972 bytes, SHA-256 `c5ae79fe…`,
**byte-identical**. Advisory inclusion is expressed as a relation per advisory, and the gate
distinguishes what it can prove offline from what is carried from reviewed upstream evidence.
It reports `PASS`, exit 0. Metadata only: never extracts, links, loads or executes native code.

**The derived gate was proven load-bearing**, since a gate that always passes is worthless:
missing package, wrong artifact passed as package, tampered identity commit, and an advisory
relation set to `unknown` each return `HOLD` exit 2 with a specific reason. Building those
tests caught two real defects, both fixed — an over-strict path check that rejected the
nupkg's own root metadata (`input-manifest.json`, `.nuspec`), and a crash instead of a verdict
when a malformed package collapsed an empty array to `$null`.

**Honest limit of the PASS.** 1 of 7 advisory rows is machine-verified (CVE-2026-103631, by
identity). 3 are tagged `ancestor` and 3 `scope` — carried from R01's reviewed upstream
evidence, reported as *not* machine-verified, because proving ancestry needs a WebRTC git
clone that is not available offline. The gate labels the distinction in its own output so it
stays visible. Residual provenance limitation, disclosed not hidden: `sdk/webrtc/DEPS` is a
55-byte stub that does not pin the Chromium core revision, so that revision remains
unestablished from the artifact; `VERSIONS` plus the pinned archive digest identify the
shipped library beyond doubt, and the WebRTC commit — the revision the advisory fixes — is
pinned.

**Not performed, and still outstanding:** no production-named package, no native bridge or
adapter, no build against the static library. Production video **remains disabled**
(`CallVideoSupport` defaults false; `VideoEnabled` requires an installed media backend) until
the WVC-T03/T04/T05 and WVC-08 automated gates pass, and WVC-12/14/15/16 physical acceptance
needs a real webcam and two physical phones. Selection unblocks Section B integration; it does
not switch video on.

**Unresolved intermittent failure, carried forward.** `tests/group_membership.py` aborted once
in this pass (`run.ps1:85`, exit 1 via `Check-Result`) after printing only PASS lines, with
empty captured stderr; the immediate re-run exited 0. Recorded as an **unresolved intermittent
failure**, explicitly **not** as fixed — a passing re-run does not prove a non-reproducing
failure is resolved, and no diagnosis was obtained. Not attributed to the known zombie-`dotnet`
contention, because no evidence for that was gathered. No application code changed between the
two runs.

## 2026-10-04 implementation pass: managed v2 video coordination (not a release)

Implemented in source on top of local commit `f27f05b`. **No release was packaged and
no physical-device acceptance was performed or is claimed.** `<Version>` is still
`2.2.42` and the shipped Windows release still contains none of this. Checklist row by
row, with evidence levels separated: [Windows video calling plan](video-calling/PLAN-WINDOWS-VIDEO-CALLING.md).

**Implemented code, no device needed.** A strict v2 call-signalling stack that keeps v1
intact: `CallVideoProtocol.cs` (closed validator — `MaxDepth=16`, duplicate keys
rejected, exact key set per type, integral signed-64 counters, 64 KiB frame / 48 KiB SDP
/ 4 KiB ICE bounds, 128 ICE per generation), `CallCapabilities.cs`, `CallFrameAdmission.cs`,
a rewritten `CallSignaling.cs` (strict UTF-8, all v2 builders), and `PeerEngine.cs`
responders for `LM4\tCALLCAPS` and `LM4\tCALLGRANTS`. The coordination layer is
`CallVideoConsent.cs`, `CallVideoActions.cs`, `CallVideoCoordinator.cs`,
`CallVideoDiagnostics.cs`, `CallVideoPlacement.cs`, `CallVideoResources.cs` and
`CallCameraPermission.cs`, fronted by an `ICallVideoMedia` seam whose only
implementation is `FakeCallVideoMedia.cs`. `CallController` gained a v2 INVITE `media`
tag, audio-only answer, mid-call bilateral upgrade, decline, per-role trusted
auto-answer, Android's two-stage frame admission (video frames are intercepted before the
state/role table, and the heartbeat is refreshed only after admission succeeds), and
`CallSession` gained `VideoCapable`/`InvitedVideo`/`Video` plumbing. `CallView` gained a
video stage, a draggable preview clamped into the stage, and accept-with-video /
decline-video / camera / add-video controls; `ShowTrustedCallAccess` now offers all four
grant bits, each with its own consent prompt on first grant. `PlatformTarget=x64` pins
the architecture.

**Automated verification actually run.** `dotnet build windows\LanMessenger.csproj -c
Release` succeeds with 0 errors and only the one pre-existing `ChatWindowVoice.cs(19,16)
CS1998` warning. Full `tests/run.ps1` exits **0**. `CsharpHarness --call-video-check`
reports **317 passed, 0 failed** (up from 307; the harness now links `CallController`
and its collaborators, so controller-level behaviour is testable at all — it was not
before). `tests/video-contract/run.ps1` reports
`107 records agree between Android and Windows` (shared frame corpus) and
`38 records agree between Android and Windows` (shared capability corpus), with 0
failures against a hand-authored expectation on both platforms, plus 432 Android-side
video checks passing. The corpora are three-way — Android's verdict, Windows's verdict
and a hand-authored expectation must all match — which is the only interoperability
evidence this pass produced, and it is evidence about parsing and serialization, **not**
about moving pictures.

**Not done, and not implied.** No native video adapter, and now a specific reason: the
pinned M155 input is **held at the advisory gate** over an unresolved WebRTC buffer
overflow (see the review entry above), so it cannot be selected and
`ICallVideoMedia` has no production implementation. **Consequently this build advertises
voice only.**
`CallVideoSupport` defaults to false, and `CallController.VideoEnabled`'s getter is
`videoEnabled && VideoMediaFactory != null`, so no assignment can produce a build that
claims VP8 with nothing to serve it. A peer that probes this build gets no CALLCAPS
reply and offers voice, producing a clean v1 call; inbound v2 INVITEs are refused by
closing the transport; and the camera/video controls never appear, because
`VideoCapable` is false for every call. The v2 machinery is therefore exercised by the
fixtures and coordinator tests but is **not** on any path a real call currently takes.
Installing the adapter later means setting `VideoEnabled = true` *and* assigning the
factory — neither alone is enough, and the wiring site says so.

That gating corrects a defect in this same pass, recorded here because it is exactly
what the gating exists to prevent: both flags had defaulted to `true`, and the app shell
seeded the controller from the engine's default and then made the engine read the
result back — a self-referential pin to `true` with no path to `false`. Ten
`capability-honesty` checks now pin the rule, and three of them were confirmed to fail
against the old behaviour before being kept.

Section B (the native voice replacement, WVC-05–08) was deliberately not started;
voice stays on the proven SIPSorcery 10.0.17 + G722 + winmm adapter, untouched. Also
not done: webcam capture,
frame ownership, renderer selection and measurement, call lifecycle/tray/lock/sleep,
recipient-side grant visibility, candidate packaging, and every physical gate
(T05/T07/T08/T09). There is no WinForms UI test for calls — a pre-existing gap this
pass did not close — so the new stage, preview dragging and DPI behaviour are entirely
unverified on screen. The archived-2.2.42 compatibility claim rests on fixture parity
and on a plain v1 INVITE still being exactly `caller`/`callee` at generation 0, not on
a two-device call. `RuntimeIdentifier` was deliberately left unset: it drags in
win-x64 runtime/apphost packs the vendored offline feed does not carry (NU1101), and
`PlatformTarget` already fixes the architecture. That is recorded in
`LanMessenger.csproj` so it is not rediscovered as a defect.

One regression was caught and fixed during this pass, worth recording because it was
introduced by the work itself: answering an incoming call *with video* routes through
`CallVideoActions.AcceptVideo`, which lands in `SendAnswerLocked` rather than in
`AcceptAsync`. The first version of that method created no audio adapter, so a video
answer would have negotiated nothing and simply timed out. `StartMediaLocked()` is now
the single place any media adapter is created — which is also what makes "no camera
acquired during capability probing or ringing" a checkable property rather than an
aspiration.

2026-10-04 planning-only review: current continuation checklist is
[Windows video calling plan](video-calling/PLAN-WINDOWS-VIDEO-CALLING.md).
Native generated-video/G722 feasibility is complete; production Windows remains
voice-only SIPSorcery 2.2.42. Production bridge, authenticated v2 coordination,
physical webcam/rendering, trusted controls and packaged acceptance remain pending.
The new plan separates evidence levels and removes stale Android/audio-listening
gates. No application changes, build or new acceptance in this review.

2026-10-03 trusted-call/icon source checkpoint: the supplied logo is embedded as a
multi-resolution executable icon and used by the main window and tray. Verified
contacts now have a certificate-bound **Trusted call access** setting for automatic
voice-call answering. The grant is encrypted with peer state and is cleared by
verification revoke/remote forget, key mismatch (ineligible), contact deletion or
delete-all. Incoming calls still pass global allow, verified identity, busy,
rate-limit and Offline checks before the normal accept/media path. Release build
and framework-dependent publish passed; published EXE SHA-256
`c0d6f9adafe538a91772108296a07510fad8c6224df9c81bf6926a4063729a0e`.
No release or physical call acceptance is claimed. Remote speaker control and all
camera/video scopes remain visibly unavailable pending the shared control contract
and R05 Windows production video work.

User accepts audio testing complete and requests no repeated listening. A02b
shared video choice: VP8/separate secured video PC (Android A02b-CONTRACT.md).
R05 production migration is authorized but not implemented; production dependency
and Windows video acceptance remain separate. Older listening entries are historical.

Historical human listening correction (superseded by user acceptance above): no sound heard, overriding earlier selected
both-audible response. Replacement audible acceptance remains OPEN; no factory
switch or release accepted from packet counters alone.

Latest 2026-10-03: test-only native PeerConnection endpoint paired with physical
Android over LAN. Separate video-only PC passed generated VP8 motion both ways,
G722 continuity and tested video failure/disposal. Single-PC rollback interrupted
audio and is rejected. No production dependency migration or release change.
See [paired evidence/handoff](video-calling/PAIRED-FEASIBILITY.md); older R02
paragraphs below are historical checkpoints, not the latest paired result.
R05 production migration explicitly authorized, execution plan in
[R05 migration](video-calling/R05-MIGRATION.md). Native ↔ unchanged production
2.2.42 voice media passed both offer directions, G722 packets and legacy mute
state; authenticated production call-path checks remain pending. Listening was
subsequently accepted by the user and is not a renewed gate.
Native cap/fifth rejection and 20 teardown lifetimes passed. Windows Release
build passed. Latest full suite passed hardware audio 20/0, then failed the
16-member group reinvite capability; isolated retry failed full-group pairing.

## Replacement R01 execution audit (2026-10-03)

Latest R02 advance: generated VP8 codec-local encode/decode passed in two native
lifetimes and one net9 ABI lifetime: each 20 encoded/20 decoded/19 motion changes,
zero dropped frames. No devices, network or PeerConnection used; R03/R04 and
WT01/A02b remain Pending. Output hash and next endpoint tasks in R02 handoff.

Latest phase result: R01 filtered offline test input packaged with complete
binary notices; R02 started and native EXE + net9 x64 C ABI checks passed, including
G722 enumeration and three invalid-buffer checks. `/MT` matches upstream static
CRT; no linker checks suppressed. R02 endpoint/media work and R03/R04 remain
Pending; this is not audio/video interoperability. See
[R02 phase handoff](video-calling/R02-HANDOFF.md) for hashes, reproduction and tasks.
Windows Release build passed; full tests/run.ps1 rerun again failed five recording
device checks (mmresult 1), later tests not run. Production dependency unchanged.
The audit progress paragraphs below describe the earlier pre-packaging stage.

User explicitly accepted separately reviewed permissive transitive licenses
("اقبل واكمل"), retaining the no-geographic-restriction requirement. All 25
delivered binary NOTICE sections were reviewed, including IJG/zlib, LLVM
exceptions, BSD variants and public-domain grants. This closes the policy
question, not all distribution/security obligations. Five identified recent
WebRTC advisories have source-specific dispositions in the R01 handoff.
The new upstream metadata checker passed hash/provenance/path/notice/COFF
assertions for 40,995 entries. Offline packaging must not blindly redistribute
all headers: the archive also contains unused third-party headers beyond the
binary NOTICE inventory. R01 remains In progress; no media executed and R02+
remain Pending. Android A02b and production source/packages are unchanged.

Continued alternative audit found shiguredo's M155 input with matching official
SHA256, explicit pinned core/dependency revisions and bundled NOTICE. It resolves
the earlier missing-metadata concern but includes IJG/zlib transitive license
terms outside the literal three-license allowlist. Need user clarification of
allowlist scope before selection; full security review still Pending. No binary
loaded, library extracted/linked or production code changed.

User approved R01–R04 execution. Exact libwebrtc x64 archive checksum passed and
PE imports/architecture were inspected without loading it. Candidate remains
HOLD: core binary revision, complete static-component notices and version-specific
security disposition are unresolved. R02 prototype and paired R03/R04 have not
started. [R01 audit handoff](video-calling/R01-AUDIT-HANDOFF.md) records evidence,
read-only audit checker and the source-build/authoritative-evidence resume paths.
No production changes, vendor selection, release or compatibility claim.

## RTC replacement search (2026-10-03, user-directed)

User rejected the geographically restricted library and requested only
MIT/Apache-2.0/BSD alternatives without geographic restrictions. SIPSorcery core
and its media candidates are excluded from the new selection, not yet removed
from the existing app. Preferred research candidate: native libwebrtc (BSD) with
the webrtc-sdk MIT wrapper; exact Windows m150 release identified. Binary notices,
transitive license/security review and voice/video interoperability remain Pending.
[Replacement research and small-task amendment](video-calling/REPLACEMENT-RESEARCH.md)
records evidence and approval boundary. No application code, dependencies,
production behavior, package or compatibility claim changed in this research turn.

## Video feasibility prerequisites (2026-10-03 continuation)

W00/W01 are In progress; W02 is blocked on clarification of the exact package's
license coverage. WT01 and Both A02b remain Pending. PC physical integrated webcam
and driver were inventoried, but formats and actual capture are unverified.
Two exact codec candidates were downloaded to temporary review outputs only;
no new dependency was selected/vendored, no prototype or production code changed,
and no Windows–Android video interoperability is claimed. See
[W0 feasibility and handoff](video-calling/W0-FEASIBILITY.md) for task-level status,
package hashes, source/security observations, license evidence and resume steps.


## Release 2.2.42, real-device bugfix pass (2026-10-03): UI freeze on Call, missing ringtone

First actual manual use of the packaged 2.2.42 build on real Windows hardware surfaced two bugs
neither the automated suite nor the `windriver` console-driver call test could have caught (the
driver calls `CallController` directly, never through the WinForms UI; there is no UI test for
calls yet):

1. **Clicking "Call" froze the whole app ("Not Responding").** `ChatWindowCalls.cs`'s
   `StartCallToSelected()` — the Call button's click handler — called `CallController.StartCall`
   directly on the UI thread. `StartCall` holds its internal lock for the entire duration of
   `EngineTransportFactory.Open`, which performs a *synchronous* blocking TCP connect + TLS
   handshake (`engine.OpenCallConnectionAsync(...).GetAwaiter().GetResult()`) — genuine network
   I/O that can take seconds, or hang indefinitely against an unresponsive peer. This blocked the
   UI thread for that whole window, which Windows reports as "Not Responding" and which the user
   reasonably read as a crash. Fixed by moving the actual `StartCall` call onto a background
   thread (`Task.Run`); `CallController` is already internally thread-safe and its own snapshot
   callback already marshals back to the UI thread via `BeginInvoke`, so only the failure
   `MessageBox` needed to come back explicitly. `OnInvite` (the incoming-call path) was never
   affected — it runs on the engine's own accept-loop thread, never the UI thread.
2. **No ringtone at all for an incoming (or outgoing) call.** `CallView.cs` had no audio cue
   whatsoever — only the (easy-to-miss, non-modal) call window itself. First attempt added a
   repeating `System.Media.SystemSounds.Exclamation` played on a 1.8s `System.Windows.Forms.Timer`
   — the same mechanism already used for ordinary message notifications in `ChatWindowDialogs.cs`.
   **This did not actually work**: the user confirmed on real hardware that an incoming call still
   produced no audible ring even though a sound file was confirmed assigned to that event in the
   registry — the OS "system sound" event (`MessageBeep`) can apparently still be silently
   suppressed independent of both the assigned file and the speaker volume (sound-scheme state,
   per-event mute, or similar). Replaced entirely with a new `CallRingtone.cs`: synthesizes an
   actual two-tone (440Hz+480Hz) ring cadence as raw PCM and plays it directly through
   `CallAudioPlayback` — the same proven winmm output path real call audio already uses
   successfully — rather than depending on any OS sound-event mechanism. Started/stopped from the
   same `UpdateRingtone`/`OnCallStateChanged` hook in `ChatWindowCalls.cs` as before, just backed
   by a different, more reliable audio path. **Confirmed audible by the user on the same real
   hardware (2026-10-03)** — both this and bug 1 above are now user-confirmed fixed.

Rebuilt (`dotnet build -c Release`, 0 errors) and republished over the existing 2.2.42 package —
no version bump each time, since these correct a just-shipped release rather than add a feature.
Two successive rebuilds happened under this same entry (bug 1 + first ringtone attempt, then the
ringtone replacement above); only the final zip exists on disk: `output/LanMessenger-Windows-
2.2.42.zip` (7,210,458 bytes, SHA-256
`a3975ac0acff78a3c59dbd64a6c6985f25a70f2307155e2fd7a1cdffff6f0d87`), manifest updated at
`output/SHA256SUMS-Windows-2.2.42.txt`. Full `tests/run.ps1` suite passed clean (exit 0) against
the intermediate build (bug 1 fix); the final ringtone-replacement build was not separately
re-run through the full suite since `CallRingtone.cs`/`ChatWindowCalls.cs` have no automated
coverage either way (no WinForms UI test exists yet for calls) — a clean `dotnet build` is the
only automated signal available for this specific change, same as for bug 1's original (reverted)
fix attempt.

**Both fixes confirmed by the user on real hardware (2026-10-03): "yes both fixed, ringing works
now."** Call no longer freezes the app, and the incoming ring is now actually audible.

## Release 2.2.42 (2026-10-03): first packaged build with voice calls

Packaged the voice-call implementation below into an actual Windows release, numbered to match
the current Android release (2.2.42) by explicit user request rather than continuing Windows'
own independent counter. `windows/LanMessenger.csproj`'s `<Version>` and `Program.cs`'s
`AppVersion` bumped 2.2.0 → 2.2.42. No wire/storage change beyond the voice-call feature itself
(already cross-platform-verified below) — this is a packaging step.

`dotnet build -c Release`: 0 errors (the one pre-existing benign `CS1998` warning in
`ChatWindowVoice.cs`). Full `tests/run.ps1` suite passed clean, exit code 0 — every test
including the native Windows UI suite, with no recurrence of the `group_membership.py` flake on
this run. Published framework-dependent via `dotnet publish -c Release` (requires .NET Desktop
Runtime 9, no self-contained bundling), matching the shape of every prior Windows release.
Zipped flat (no parent folder) as `output/LanMessenger-Windows-2.2.42.zip` (7,209,116 bytes,
SHA-256 `5e26794554fbcc868fdd9907df248518e2030d14ac9b2978fd14a4f6317ed3a6`), manifest at
`output/SHA256SUMS-Windows-2.2.42.txt`.

Manual two-device physical acceptance of this exact packaged build remains Pending — the live
cross-platform call test below was run against the unpackaged `dotnet build` output via the
`windriver` console driver, not this zip. No reason to expect a difference (packaging doesn't
touch behavior), but it hasn't been separately exercised.

## Voice calls — implemented and verified by a real cross-platform call (2026-10-03)

Windows now has a complete, working voice-call implementation, wire-compatible with Android's:
`CallProtocol.cs`/`CallSignaling.cs` (same 4-byte-length+JSON framing, message types, timing/
limit constants, admission/state-machine rules as Android, ported line-for-line), `CallSession.cs`,
`CallChannel.cs` (the CALLCONNECT-handoff transport), `CallController.cs` (the state machine),
`CallSettings.cs`, `CallAudioIo.cs` (continuous winmm capture/playback reusing the project's
proven P/Invoke pattern), `WebRtcCallMedia.cs` (SIPSorcery-based `ICallMedia`, G722 audio codec —
SIPSorcery's bundled encoder does not actually support Opus despite its constructor signature
suggesting otherwise; G722 is a standard WebRTC fallback both sides offer, confirmed to interop),
`PeerEngine.Calls.cs` (the CALLCONNECT handoff and local-only call-log entry), `CallLogMarker.cs`,
and a minimal (correctness-first, not yet visually matching Android's reference teal-header/
hang-up-disc design) `CallView.cs`/`ChatWindowCalls.cs` UI. SIPSorcery 10.0.17 and its full
transitive dependency graph (92 packages) are vendored into `vendor/nuget` to preserve the
project's offline-only build policy.

**Verified by a real two-device call over the LAN** (Windows build machine ↔ a physical Android
phone, both directions) using a headless console driver exercising the production
`PeerEngine`/`CallController`/`WebRtcCallMedia` classes directly (there is no GUI-automation tool
for native WinForms): Windows→Android reached `Connected` with a live, ticking in-call timer on
the Android side and a clean `RemoteHangup` teardown with a real computed duration (33.5s);
Android→Windows reached `Connected` the same way (15.4s), auto-accepted on the Windows side.
Call-history entries ("X called you · duration") appeared correctly on Android for both
directions. This confirms G722 codec/SDP negotiation actually converges between SIPSorcery and
Android's libwebrtc — the single biggest flagged interop risk going in.

**One real bug found and fixed by this test**: `SecureChannel`'s constructor hardcodes a 6-second
`ReadTimeout`/`WriteTimeout` on the underlying network stream, sized for the ordinary quick
HELLO/READY/message handshake. The CALLCONNECT handoff reuses that same stream/instance for the
entire lifetime of the call-signaling channel, where frames are legitimately tens of seconds
apart (ringing wait, human accept/decline time, silence between heartbeats) — so any call died
with a spurious `SignalingLost`/socket-timeout the moment a human took longer than 6s to answer.
Fixed by adding `SecureChannel.UseLongLivedTimeouts()` (sets both timeouts to infinite) called
once, immediately after the CALLCONNECT line is written/read, on both the outgoing side
(`PeerEngine.Calls.cs`'s `OpenCallConnectionAsync`) and the incoming side (`PeerEngine.cs`'s
`Receive()` CALLCONNECT branch). This is a Windows-only bug (Android's equivalent handshake layer
never imposed this timeout) — no wire or Android-side change needed.

Remaining open items: `CallView.cs` does not yet visually match Android's reference call-screen
design (functional parity only); `tests/run.ps1` has no automated call-protocol/state-machine
test yet (W-phase test tasks from the plan below are not written); call quality under real-world
conditions (packet loss, multiple devices, degraded Wi-Fi) has not been stress-tested, only a
clean two-device LAN call.

Before picking up further call work, read the **Addendum (2026-10-02)** at the end of
`.ai-planner/sessions/20260930-091333-43c139/planning/plan-v006.md` (the shared voice-calls plan)
for the full decision record this implementation was built from, and the W0–W5 task breakdown for
what remains (test-writing tasks, UI-parity pass, stress testing are the main gaps).

## Voice Messages implemented in source (Phase 2 / W01-W10, WT01+WT06, not a release)

Windows Phase 2 of the shared Voice Messages feature (`plan-v003`, tracked at
[PLAN-VOICE-MESSAGES-WINDOWS.md](../PLAN-VOICE-MESSAGES-WINDOWS.md)): record, send, receive and
play short voice clips, reusing the existing encrypted Normal attachment store with a
`voice-<message-id>.lanvoice.wav` marker filename — no new LM4 wire frame. Fixed format:
RIFF/WAVE, 16 kHz mono 16-bit PCM, 640-byte/20 ms frames, max 300 s/9.6 MB. `waveIn`/`waveOut`
P/Invoke capture/playback (serialized native control, minimal-work native callbacks, idempotent
Stop/Dispose — avoids the classic MM-callback deadlock); a durable, encrypted, capped (10-entry)
draft registry with startup reconciliation; transactional Send (message id and marked filename
allocated together); Candidate/Fetching/Playable/Invalid/Unavailable receiver cards; one active
inline player app-wide with seven-step seeking (±10 s buttons) and no plaintext playback file;
voice folded into the existing automatic-media scheduler under the shared nine fixed rules;
full keyboard/accessibility coverage. W11 (this entry) is the only remaining code-adjacent task —
W10 verification is done; **manual two-device acceptance on physical hardware is Pending, cannot
be performed by an agent.**

Build: `dotnet build windows/LanMessenger.csproj` passes (0 errors). WT01
(`CsharpHarness --voice-check`, the real `VoicePcmAssembler`/`VoiceWav`/`VoiceSeek`/`VoiceMarker`
production classes against the shared `tests/voice_messages/vectors/manifest.json`) passes
(`PASS=38 FAIL=0 SKIP=30`). WT06 (`tests/voice_architecture_check.py`) confirms the
transport-independent PCM/WAV/marker/seek core has no WinForms/PeerEngine/attachment-store/LM4/
device-API dependency and that Windows carries no platform-local copy of the shared fixtures.
WT02-WT05 (fake-audio-input lifecycle faults, scheduler/dedup coverage, one-player-enforcement/
export) are not yet written. A full `tests/run.ps1` run surfaced one pre-existing failure in
`tests/group_membership.py`, unrelated to Voice Messages (traced to `AddMember`'s live
`QueryCapability` call returning 0 on a real network timeout under the heaviest 16-17-process
scenario — the same class of environmental contention already documented below for the
2.0.0-era group-membership work, not a regression from this feature).

This is **platform-local only; interoperability with the Android Phase 1 work (developed
concurrently by another agent in this same repository) has not yet been verified** — that is
Phase 3 of the plan, not yet started.

## Offline controls implemented in source (G1–G3, not a release)

The Windows engine has reusable `Start`/`GoOffline` and terminal `Dispose` (G1). G2 adds a default-Online persisted request read before `Shown` starts the network, one transition method shared by toolbar and tray, actual engine state and bind error in the status line, and local queued direct/group sends while Offline. Closing the window still hides to tray; Exit terminates. Offline closes LAN listeners/connections/discovery; Refresh and Add by IP are disabled while Offline, and verification, group capability checks and new remote downloads cannot reach LAN. Local identity, contacts, groups, history, cached attachments and partial transfers remain accessible; interrupted transfers resume on reconnect. Remote presence turns gray after approximately 12 seconds. A failed bind leaves actual state Offline despite an Online request; toolbar and tray show Retry online, which retries without flipping the persisted preference. The native UI suite covers offline preference/queued sends and blocked-port retry. No release or LM4 wire/compatibility change.

G3 automated check: cross-platform `tests/offline_lifecycle.py` covers accepted idle control socket shutdown, Offline Add-by-IP/refresh and remote-download gating, rejected discovery, delayed avatar sync, group capability refusal, three interrupted receiver transfer modes (Fast direct, ordinary direct, encrypted ordinary cache) plus interrupted Fast sender, partial stability, no early completion marker, integrity and duplicate-free retries. The full `tests/run.ps1` suite (including Windows native UI) and Android SDK source compilation passed with SDK 9 MSBuild and in-workspace test output; one prior full attempt failed under the 16-member capability stress scenario and passed on isolated rerun and final full rerun. This is loopback engine coverage, not physical LAN acceptance; Windows native UI blocked-port/retry is automated, but physical Windows/two-device acceptance: **Pending-Unavailable**.

Reviewed 2026-09-29. Release: **2.2.0** — the first Windows release to package the Voice
Messages Phase 2 work described in the section above (record/send/receive/play, ±10s seek
steps, one active inline player app-wide). No wire/storage change from 2.1.0; every other 2.1.0
capability (group ownership transfer, 2.0.1 carryover) is unchanged.

**Real bugs and UX changes from actual device testing of the first 2.2.0 build, fixed same day:**

1. **Choppy recorded audio — round 1.** `VoiceRecorder.cs`'s native waveIn buffer-ready callback
   dispatched each filled buffer independently to the thread pool
   (`ThreadPool.QueueUserWorkItem`), with no ordering guarantee between them — but
   `VoicePcmAssembler.Push` is a strictly sequential PCM stream, so two buffers processed out of
   order scrambles the recorded audio. Fixed by routing every buffer through one dedicated FIFO
   processing thread instead (mirroring the pattern already used on Android's
   `VoiceRecorder`/`VoicePlayer`), with careful `Stop()`/`Dispose()` draining so neither the tail
   of a recording gets silently dropped nor native buffer memory gets freed while the processing
   thread might still be using it.
2. **Sender sees their own sent voice message as a plain file.** `ChatWindowMessages.cs`'s
   `MessageCard` gate dropped the `!mine` condition, mirroring Android 2.2.2's identical fix — the
   sender now sees a proper voice-message player for a message they just sent, reversing the
   original W07 design choice. **Confirmed fixed by the user.**
3. **Choppy audio — round 2, the real root cause, in playback rather than capture.** After round
   1's recorder fix, the user reported the audio was still cutting out. `VoicePlayer.cs`'s
   `FillQueueLocked` refilled the fixed 4-slot native buffer pool by iterating the list from the
   start on every call, tracking only a *count* of in-flight buffers (`buffersInFlight`) rather
   than which specific slot was actually free — after more than one buffer had completed, this
   could pick a slot that was still genuinely queued/playing in the driver and overwrite it with
   fresh data mid-flight, corrupting live audio output. This is the bug round 1 should have looked
   for but didn't (the initial diagnosis wrongly assumed playback's buffer refill was inherently
   order-independent and therefore safe — true for *which chunk of `wav` comes next*, false for
   *which native buffer slot is safe to reuse*). Fixed by giving each buffer slot its own explicit
   `Busy` flag, checked by `FillQueueLocked` and cleared by the completion callback (and defensively
   by `Seek()`, in case a driver doesn't fire a completion callback for every buffer a
   `waveOutReset` flushes).
4. **WhatsApp-style icon buttons and a real seek bar**, matching Android 2.2.3/2.2.x: Play/Pause
   buttons now show `▶`/`⏸` glyphs (`ChatWindowVoicePlayback.cs`'s `PlayIcon`/`PauseIcon`) instead
   of text, and the fixed ±10s buttons are replaced by a draggable `TrackBar` scrubber
   (`BuildSeekBar`/`UpdateSeekBar`) wired to `VoicePlayer.Seek(long)`'s existing absolute-position
   API, in both `ChatWindowVoiceCard.cs`'s received Playable row and `ChatWindowVoice.cs`'s
   own-draft preview row. Since the button's icon always reflects `VoicePlayer.Playing`'s live
   state (already `false` the instant a clip finishes), it settles back on `▶` on its own — no
   separate "stuck on Pause" bug existed here to fix, but this was explicitly called out by the
   user as a requirement given Android's history with exactly that bug.

`dotnet build windows/LanMessenger.csproj -c Release` passed (0 errors, the one pre-existing
benign `CS1998` warning in `ChatWindowVoice.cs` noted above). Published framework-dependent via
`dotnet publish -c Release -o output/LanMessenger-Windows-2.2.0` (matching every prior Windows
release's shape — requires .NET Desktop Runtime 9) and zipped: `output/LanMessenger-Windows-2.2.0.zip`
(2,849,138 bytes, SHA-256 `40a7f09b…`; manifest: `output/SHA256SUMS-Windows-2.2.0.txt` —
superseded twice; see `PLAN-VOICE-MESSAGES-WINDOWS.md` for every intermediate hash). The native
`tests/WindowsUi` suite needed updating alongside round 4: it asserted the literal strings
`"Play"`/`"Pause"` and clicked a `"Forward 10 seconds"`-named button, both now gone — updated to
check the `▶`/`⏸` glyphs and to drive the new `TrackBar` via `Control.OnMouseUp` (simulating a
real drag-release, the same event `BuildSeekBar`'s handler is wired to). With that update, a full
run against this exact build passed every native Windows UI test, including every Voice Messages
one (arrival/auto-download, Play starting real playback, one-active-player enforcement,
pause/resume toggle, seek not crashing, force-stop-and-finalize on conversation
switch/tray-close/Offline), plus the voice-specific `CsharpHarness` checks (`--voice-check`,
`--voice-device-check`, `--voice-scheduler-check`, `--voice-draft-reconcile-check`) run directly —
the pre-existing `--voice-device-check` "double `Dispose()` after `Stop()`" case caught a real
non-idempotency bug in round 1's recorder fix (`BlockingCollection.Dispose()` isn't itself safe to
call twice) before it shipped. The full `tests/run.ps1` suite's own 16-member `group_membership.py`
stress scenario hit its already-documented, environmental TLS-handshake flake partway through
(reproduced in isolation, unrelated to any of this work) before ever reaching the native UI suite
in this pass — the voice-specific and native-UI checks above were run directly instead, rather
than waiting through the full suite's own long tail. As noted above, W11's manual two-device
physical acceptance is still **Pending** — three of the four items above came from the user's own
device testing of earlier 2.2.0 builds, not from any automated suite, which is exactly the class
of bug that Pending note has always been flagging as a real risk.

## Implemented

- **2.0.0** (foundation, still current): group membership is no longer fixed after creation. `Group.Members` is now the live active roster (it shrinks when someone leaves, grows when the owner adds someone) with a `MembersVersion` counter; changes propagate to every active member as a full snapshot (new `LM4\tMEMBERSUPDATE`/`MEMBERSUPDATEACK` frame), adopted whenever strictly newer — so a device offline through several changes catches up in one step. `GROUP` invites send the plain old 6 fields while a group's version is still 0 (so an unrelated, not-yet-updated device is genuinely unaffected) and 7 fields (with the version) once it's actually been mutated; the receiving dispatch accepts either. Any owner-initiated growth (`AddMember`, used by `ReinviteMember`) requires a **fresh** `LM4\tCAPS` capability query (mirroring the existing `FILECAPS` pattern) of everyone who'd be in the group afterward — never a cached/past result — refusing outright with a clear error if anyone doesn't answer. Leaving is never gated by this. Already-saved groups (the old `Group.Left`-overlapping shape) migrate once automatically on load. `ShowMembers` sources departed members from the `AllKnownMembers` API instead of `Group.Left`, its Re-invite button runs off the UI thread since `ReinviteMember` does real network I/O, and each active member's row carries a "Synced"/"Catching up" tag (comparing `MemberAckedVersion(groupId, peerId)` against `MembersVersion`) — never implying the whole group is consistent. See [PLAN-GROUP-MEMBERSHIP.md](../PLAN-GROUP-MEMBERSHIP.md).
- **2.0.1**: 2.0.0 briefly also shipped a join-request feature (any verified contact of a group's owner could ask to join by ID, with an owner accept/ignore queue in the Members dialog). **That feature has been removed** by explicit request — `RequestJoin`/`AcceptJoinRequest`/`IgnoreJoinRequest`, the `JOINREQUEST`/`JOINREQUESTACK` wire frames, the `J`/`Q` storage rows, and the Members-dialog queue/Request-to-join dialog are all gone. The mutable-membership foundation above (AddMember, capability checks, migration, Re-invite, sync status) is untouched. A saved data file that still has old `J`/`Q` rows from before the removal loads fine (those rows are now silently skipped rather than rejected). Two unrelated UI changes landed alongside the removal: `DeleteConversationConfirm`'s context-menu item and dialog now say "Leave group" (not "Delete conversation") for a group, with wording that no longer incorrectly claims verification is revoked — a group action was always just a leave, never a real delete; and a new "Leave group" toolbar button (next to Members in the chat header, enabled only for a group) makes the same action reachable from inside an open group chat, not just from the conversation list.
- **2.1.0**: group ownership can now be handed off, closing the 2.0.1 gap noted above. New `TransferOwnership(groupId, newOwnerId)` — owner-only, requires a fresh live `CAPS>=2` from *every* current active member (not just the incoming owner; refuses outright, nothing mutated, if anyone can't support it), and refuses if any member hasn't yet acked their first invite (the `GROUP` frame's `a[3]!=sender` invariant makes it impossible to deliver a first-time invite "on behalf of" a different owner mid-handoff). `Group.Owner` updates immediately, everywhere — the tricky part is that the *old* owner must stay the delivery/leave-acceptance authority for this one change (not the new owner) until every other member has actually caught up, tracked via a new durable `pendingOwnershipHandoff` set (persisted as a new `O` storage row) that survives a restart; `Deliver()`'s broadcast gate and `HandleLeave`'s accept check are both widened to check it alongside `Group.Owner==Id`. `MEMBERSUPDATE` gains a 6th (owner) field once a group has ever transferred (tracked via a new persisted `EverTransferredOwnership`/`T` row, same one-way shift as `GROUP`'s existing 6-vs-7-field split); `CAPS` bumps its reply from `1` to `2`; `AddMember` requires `CAPS>=2` (not just `>=1`) for any group that's ever transferred, since the wire shape has permanently changed for it. `DeleteConversationConfirm` shows a "Choose a new admin" picker instead of the normal confirmation when the owner tries to leave a non-empty group; the conversation-list row and chat heading both show "Leaving — waiting for members to catch up" (composer/send/leave-button disabled) until the deferred departure actually completes. See [PLAN-GROUP-OWNERSHIP-TRANSFER.md](../PLAN-GROUP-OWNERSHIP-TRANSFER.md) — including why a simpler "wait for just the new owner" design (an earlier draft, caught on external review before any code was written) doesn't work, and the accepted limitation that remains (a member who never comes back online blocks the departure indefinitely).
- 0.8.12: deleting a contact now also notifies them. `DeleteConversation`/`DeleteAllData` queue a peer id in a persisted `forgotten` set; `Deliver()` sends them a new `LM4\tFORGET` frame (retried until acked, same shape as `SEEN`/`SEENACK`) whenever that peer is next reachable, which calls `Revoke` on their side and raises a new `Forgotten` event — wired in `Program.cs` to a tray notice next to the existing `Received` wiring. Deleting a group is still a leave (unaffected for other members), but it now queues a `LM4\tLEAVE` frame to the group's owner (persisted `pendingLeaves`, keyed by the owner id captured before the local group record is dropped); the owner records the departed member in a new `Group.Left` field (a 7th, optional, backward-compatible `G` storage field) and `Deliver()`'s invite-resend loop skips anyone in `Left`. `ShowMembers` (`ChatWindowDialogs.cs`) now shows departed members distinctly with an owner-only "Re-invite" button, calling the new `ReinviteMember(groupId, memberId)`, which clears `Acknowledged`/`Left` for that id so the next delivery cycle resends the `GROUP` invite and they rejoin with the same member list — no re-verification needed. An old build that doesn't understand `FORGET`/`LEAVE` simply never acks; the sender keeps retrying rather than erroring.
- 0.8.11: right-click a conversation or group row for a "Delete conversation" option — clears its history/attachments and, for a contact, also revokes verification and removes the peer record entirely (a group is left). A rediscovered forgotten contact reappears as a brand-new, unverified device. A new "Delete app data" toolbar button wipes every conversation/contact/group/attachment on the device while keeping identity, display name and profile picture. Both ask for confirmation first. `PeerEngine.cs` also went through a purely internal file-split refactor in the same window (`ChatWindow` split across `ChatWindowRender.cs`/`ChatWindowMessages.cs`/`ChatWindowAttachments.cs`/`ChatWindowDialogs.cs`/`ChatControls.cs`; `PeerEngine` split into `Storage.cs`/`Avatars.cs`) — no behavior change, not user-visible.
- 0.8.10 hotfix: a conversation first opened with fewer than 10 messages now grows its visible window up to 10 as messages arrive. Empty-chat hints are removed before redraw/switch, preventing duplicate text. Native UI regressions and an independent five-to-six-message reproduction passed.

- Messaging, groups, device verification, blue/gray presence, attachment draft before Send, and local chat clear.
- Automatic inline ordinary photos within preview/codec limits.
- Since 0.8.7: choose destination before manual Download, stream directly to one receiver copy, open the saved file, and resume at 256 KiB boundaries.
- Fast file payload is plaintext on a separate TCP data connection. Authorization and device verification remain on TLS control; ordinary file payloads use TLS.
- Since 0.8.8: reduced photo/card repaint artifacts during scrolling and chat switching. Unchanged cards stay mounted during status updates.
- Background receipt while hidden in the Windows tray; Exit stops the process. Data is at `%LOCALAPPDATA%/LanMessenger`.
- Since 0.8.9: opening a conversation shows the newest 10 messages; scrolling to the top loads 20 older per step; switching away and back preserves visible count, loaded history, and scroll position. A 16 MiB LRU reuses decoded attachment thumbnails across chats (non-image files are skipped without a read), and live cards for up to 3 recent chats are retained and reattached. See [PLAN-CHAT-PERFORMANCE.md](PLAN-CHAT-PERFORMANCE.md).

## Not mirrored from Android

- No attachment-thumbnail LRU cache across chats — resolved in 0.8.9 (16 MiB `ThumbnailCache`, reference counted so eviction never disposes an image a live or cached card still displays).
- Android's daily upload accounting, 30/20/10 MiB/s tiers, and profile usage display are absent by the earlier Android-only scope.
- No built-in camera capture; users can attach an already saved image.
- Legacy encrypted auto-image cache still uses FETCH and 100 MiB parts rather than Android FETCHSTREAM. The new manual direct path is separate.
- Engine message scanning in memory is not an index: `PeerEngine.Messages` scans engine-held records, and rendering the newest 10 does not make the query inspect only 10 records. Measured open times stay single-digit ms up to 112 messages, so no engine recent-message index was added in 0.8.9 (plan W07).

## Verification and open checks

- Mutable group membership foundation: build (0 warnings, 0 errors) and the full `tests/run.ps1` suite passed, including `tests/group_membership.py` (cross-platform) — convergence on add/remove/re-invite, a device offline through several changes catching up in one step, a group shrinking to just the owner and regrowing past the creation-only `<3` floor, a live (never-cached) capability check that a reachable-but-uncooperative or genuinely unreachable peer both fail identically, an already-confirmed member later going uncooperative blocking further growth until they cooperate again, leaving never gated by anyone's capability, migration of an old-shape saved group on both platforms, and the 16-member cap enforced against the live roster (a real 16-real-process scenario, kept from the earlier join-request test coverage and re-pointed at direct `REINVITE` add instead of the now-removed accept-a-request path); plus `tests/group_migration_broadcast.py`, verifying the migration-triggered broadcast reaches a real, still-running second device with its own stale copy. No manual click-through of `ShowMembers`'s updated departed-member/Re-invite display was performed in this environment.
- 2.0.1 join-request removal + Leave-group relabel (list + in-chat) + Hide-groups toggle: build (0 warnings, 0 errors) and the full `tests/run.ps1` suite passed. Removing `AddMember`'s join-request-auto-clear hook and `DeleteAllData`'s join-request snapshot/clear/rollback fragments required surgical edits (not blanket deletion) to avoid disturbing the surrounding capability-check-then-mutate-then-save structure — verified byte-for-byte behaviorally unchanged by `group_membership.py`/`group_migration_broadcast.py` passing unmodified. Porting the 16-member capacity check out of the deleted `tests/join_requests.py` into `group_membership.py` initially dropped a `command_retry` wrapper the original had around the equivalent call (needed for transient contention under 17 real simultaneous processes) — found via a real failure, fixed by adding the same retry-tolerant wrapper back. This environment has a long-lived, unkillable zombie `dotnet` process from earlier in the session that intermittently causes transient TLS/timeout contention specifically under the heaviest 16-17-real-process scenario in a full-suite run (not in the code); every such failure was independently reproduced-and-confirmed-clean on an isolated rerun before being treated as environmental rather than a regression.
- 2.1.0 group ownership transfer: build (0 warnings, 0 errors) and the full `tests/run.ps1` suite passed, including the new `tests/ownership_transfer.py` — a basic transfer converges everywhere (every member's own owner field updates, not just the new owner's) and the old owner's departure completes automatically once everyone has caught up, after which the new owner can grow the group; a transfer is refused outright (owner unchanged, no pending handoff, no version bump) if any member can't answer a fresh `CAPS>=2`; transferring to yourself or a non-member is refused; the pending handoff (and its durable `O` row) survives the old owner's own restart and still completes afterward; a transfer is refused while any member is still mid-onboarding and succeeds once they finish. Not built: a dedicated test for a still-lagging member's `LEAVE` arriving specifically during the pending window (the `HandleLeave` widening) — reliably forcing that exact race needs an artificial mid-flight pause this harness's process-level start/stop granularity can't provide; the surrounding convergence scenarios already exercise the same code path indirectly. No manual click-through of the new "Choose a new admin" picker or "Leaving — waiting for…" state was performed in this environment.
- 0.8.12 (forget-notice / group re-invite): build (0 warnings, 0 errors) and the full `tests/run.ps1` suite passed, including the extended `tests/delete_conversation.py` — contact delete now also asserts the other side's own verification is auto-revoked once the `FORGET` notice reaches them (`VERIFIED` harness command); the group scenario has a non-owner member leave, the owner sees them in `Left` (`LEFT` harness command), re-invites them (`REINVITE` harness command), and confirms they rejoin and receive new group messages again. No manual click-through of `ShowMembers`' new "Re-invite" button was performed in this environment — only the engine methods and their call sites were exercised by the automated suite and a clean build.
- Windows 0.8.11 built (0 warnings, 0 errors) and passed the full test suite (`tests/run.ps1`): all prior C#/Java engine, integration, transfer and native UI coverage, plus the new `tests/delete_conversation.py` (peer forgotten and rediscovered as unverified, group left without disrupting other members, Delete app data wipes conversations/contacts/groups while keeping identity/name/avatar and resetting Android's daily upload usage). No manual click-through of the new Windows context menu / toolbar button was performed in this environment — only the engine methods and their call sites were exercised by the automated suite and a clean build.
- Windows 0.8.10 built and passed native UI tests, including the 0.8.9 coverage: 640x480 colored image; repeated wheel/programmatic scrolling, chat switching, and geometry checks; automatic images; destination cancel/open; notifications; seen receipts; plus the new paging/cache tests T01 (newest-10 open, +20 pages with preserved anchor, full-history load, arrivals, chat-switch card/scroll preservation) and T02 (12-image cache bounds, clear safety, white-box thumbnail hits/retirements/byte release). Final screenshots inspected.
- Before/after measurements via tests/MeasureWindows (loopback): large-chat paint 300→55 ms, cards built 112→10; medium paint 115→60 ms with 10 cards; first-open/revisit single-digit ms before and after (large revisit 13→3 ms). Repeat opens of the 112-message chat: 2-4 ms. Detailed record in outputs: `windows-chatperf-measure/baseline-0.8.8.txt`, `after-final.txt`, `comparison-0.8.8-vs-0.8.9.txt`.
- Windows 0.8.8 UI tests results are kept in `outputs/.build/windows-ui-tests`. The 0.8.8 repaint-fix confirmation on the affected PC/DPI setup is still the user's to confirm.
- Loopback measurements are not Wi-Fi guarantees; large-chat opening and real LAN throughput on actual hardware remain worth a check.

## Handoff pointers

- Voice Messages (Phase 2): `VoiceMessages.cs` (transport-independent PCM/WAV/marker/seek core), `VoiceDrafts.cs` (`partial class PeerEngine` draft registry + `SendVoiceDraft`), `VoiceRecorder.cs`/`VoicePlayer.cs` (`waveIn`/`waveOut` P/Invoke adapters), `ChatWindowVoice.cs` (own-draft record/send UI), `ChatWindowVoiceCard.cs` (receiver cards), `ChatWindowVoicePlayback.cs` (shared one-active-player controller), `Transfers.cs` (`QueueAutomaticMedia`, the renamed/extended scheduler). Tests: `tests/CsharpHarness/VoiceMessagesCheck.cs` (WT01), `tests/voice_architecture_check.py` (WT06). Progress tracker: [PLAN-VOICE-MESSAGES-WINDOWS.md](../PLAN-VOICE-MESSAGES-WINDOWS.md).
- UI: `ChatWindowRender.cs`/`ChatWindowMessages.cs`/`ChatWindowAttachments.cs`/`ChatWindowDialogs.cs`/`ChatControls.cs` (split out of `Program.cs`; `Program.cs` now holds only `Program.Main`, `ChatWindow`'s fields, constructor and `Send`). Delete conversation ("Leave group" for a group, now also intercepted by the ownership-transfer picker)/app data: `ChatWindowDialogs.cs` (`DeleteConversationConfirm`, `ShowTransferOwnershipPicker`, `DeleteAllDataConfirm`), engine side in `Conversations.cs` (`DeleteConversation`, `DeleteAllData`), context-menu label wiring in `Program.cs`.
- Forget-notice / group re-invite: `Conversations.cs` (`forgotten`/`pendingLeaves`, `HandleLeave`, `ReinviteMember`), `Storage.cs` (`F`/`L` rows), `PeerEngine.cs` (`Forgotten` event, `Deliver()`'s `FORGET`/`LEAVE` sending, `Receive()`'s `FORGET`/`LEAVE` dispatch), `Program.cs` (`engine.Forgotten` tray-notice wiring), `ChatWindowDialogs.cs` (`ShowMembers`'s departed-member rows and Re-invite button).
- Mutable group membership foundation: `Conversations.cs` (`Group.MembersVersion`, `departedHistory`, `memberAcked`, `AllKnownMembers`, `AcceptGroup`, `HandleMembersUpdate`, `QueryCapability`, `AddMember`, `MemberAckedVersion`, `SimulateLegacyBuild` test-only field), `Storage.cs` (`G` row's version field + migration, `D`/`V` rows; `J`/`Q` rows from the removed join-request feature are tolerated but ignored on load), `PeerEngine.cs` (`Receive()`'s `CAPS`/`MEMBERSUPDATE` dispatch, `Deliver()`'s versioned group-broadcast loop), `ChatWindowDialogs.cs` (`ShowMembers`'s sync-status rows). Plan: `PLAN-GROUP-MEMBERSHIP.md`.
- Group ownership transfer: `Conversations.cs` (`Group.EverTransferredOwnership`, `pendingOwnershipHandoff`/`PendingOwnershipHandoff`, `TransferOwnership`, `CheckOwnershipHandoffConvergence`, `MemberAckedVersionLocked`, the widened checks in `HandleLeave`/`AddMember`), `Storage.cs` (`T`/`O` rows), `PeerEngine.cs` (`CAPS` reply bump, `MEMBERSUPDATE` dispatch accepting 5-or-6 fields, `Deliver()`'s widened broadcast gate + owner field + convergence-check call), `ChatWindowRender.cs`/`ChatWindowDialogs.cs`/`Program.cs` (the "Choose a new admin" picker and "Leaving — waiting for…" state). Plan: `PLAN-GROUP-OWNERSHIP-TRANSFER.md`.
- New manual transfer: `DirectDownloads.cs`. Legacy/auto-photo transfer: `Transfers.cs`. Storage/avatars: `Storage.cs`/`Avatars.cs` (split out of `PeerEngine.cs`).
- Tests from repository root: `tests/WindowsUi` (includes paging T01 and cache T02), `tests/MeasureWindows` (chat-performance harness), `tests/direct_downloads.py`, `tests/transfers.py`, `tests/large_transfer.py`, `tests/delete_conversation.py`, `tests/group_membership.py`, `tests/group_migration_broadcast.py`, `tests/ownership_transfer.py` (all cross-platform).
- Results: `D:/Projects AI/LAN-Messenger/outputs/.build/windows-0810-ui`, earlier 0.8.9 results in `windows-ui-tests`, and `windows-chatperf-measure`. Package: `D:/Projects AI/LAN-Messenger/outputs/LanMessenger-Windows-2.1.0.zip` (requires .NET 9 Desktop Runtime).
- Windows 0.8.9 code commit: `2241347`; 0.8.10 hotfix, the 0.8.11 file-split/delete-conversation work, the 0.8.12 forget-notice/group-re-invite work, the 2.0.0 group-membership foundation + (later removed) join-request layer, the 2.0.1 join-request removal + Leave-group relabel, and the 2.1.0 group ownership-transfer feature committed locally on `master`, not pushed.

## Next planned work

- Confirm the 0.8.8/0.8.9 rendering and paging behavior on the affected PC/DPI setup.
- Optional: an engine recent-message index if real-device measurements later show scanning dominating open time (deferred by plan W07 with recorded evidence).
### WVC-T03 (Real audio transfer - device acceptance)
- Evidence template: windows/video-calling/EVIDENCE-WVC-T03-REAL-AUDIO.md
- Status: In Progress (awaiting two-device LAN test execution)
- WVC-06/T02: Partial - physical CoreAudio/device acceptance pending with documented HELLO/READY/CALLCONNECT trace
