2026-12-27 +02:00 Claude — RELEASE 3.3.4 WINDOWS, ANDROID AND LINUX: THE SEVEN HIGH REVIEW FINDINGS FIXED.
Implemented: the fixes of the entry below, released on all three platforms. Android versionCode 113; there is no Android
3.3.3. Nothing else changed in the apps.
Verified on 3.3.4: 21 two-engine suites, with the engines of 3.3.3 (Windows) and 3.3.2 (Android) as the older side;
SafetyCheck 30 (C#) and 30 (Java); message tools 123 and 119; handshake security 11; summaries; storage; call video 359;
voice and small checks; on the shipped Windows assembly the UI full test, gallery 127, call window 11 and 12, folder
sending 39; every file of the Windows ZIP against its checksum; Android UI tools 91 on the API 36 emulator, and 3.3.4 installed over 3.3.2 there and opened (empty profile);
APK signer the same as 3.3.2; Linux window 30 and self-test 29 on Windows, up to the sound step; Linux packages 22.
Skipped: one Windows UI step, because the user's own app held port 43872. The packaged LanMessenger.exe itself was
not started, because it would have raised the user's running app instead.
Not run: a real call or camera, a physical phone, a second Windows computer, Linux itself (no start, keyring, sound,
notifications or installation there).
Not installed anywhere and not pushed. The user's running app and its data were not touched.
Outputs: ../outputs/new/LAN-Messenger-3.3.4 (Windows and Android) and ../outputs/new/LAN-Messenger-Linux-3.3.4. Linux 3.3.3 is in
../outputs/old. Windows 3.3.3 is still in ../outputs/new because the user is running the app from that folder: move it
to ../outputs/old once closed.
Evidence: ../outputs/.build/suites-3.3.4, ui-tools-3.3.4 and linux-release-3.3.4.
Open: 25 Medium and 10 Low findings in REVIEW-3.3.3-FINDINGS.md.
Commands: as for the entry below and 3.3; next time LANMSG_OLD_CSHARP and LANMSG_OLD_JAVA are
../outputs/.build/suites-3.3.4/csharp/CsharpHarness.dll and ../outputs/.build/suites-3.3.4/java.
Next, on the user's word: installing or trying 3.3.4, the push, or the Medium findings.
2026-12-26 +02:00 Claude — THE SEVEN HIGH REVIEW FINDINGS ARE FIXED IN THE SOURCE. RELEASED IN 3.3.4, ABOVE.
Implemented (REVIEW-3.3.3-FINDINGS.md, first table): closing the Windows call window ends the call (U1); nothing is
sent after its chat was cleared (U2); a paused download never writes over a replaced file, Android too (E2); sending
to a group without other members is refused (E4); group catch-up with a long history (E6/L3); Linux sends voice
drafts (L4) and keeps unsent words per chat (L10). LM4 grew SYNCREQ3 and CAPS 3; older versions still work with it.
LMSTORE4, verification rules and keys unchanged. A paused download's private record has a new form (LMDST2); going
back to 3.3.3 with one paused means choosing its place again.
Verified: each new check failed on the code of 3.3.3 and passes now: SafetyCheck 30 (C#) and 30 (Java), call window 12,
group_catch_up with 3.3.3 (Windows) and 3.3.2 (Android) engines as relays, Linux window 30 (five runs).
On the final code: 21 two-engine suites; message tools 123 and 119; handshake 11; summaries; storage; call video 359;
folder sending 39; Windows UI full test, gallery 127; Linux build 0/0 and its self-test, 29 checks, up to the sound step.
Skipped: one Windows UI step, because the user's own app held port 43872.
Not run: a real call, a physical phone or emulator, an APK build (the Android sources were only compiled), Linux itself.
Nothing was built for release: Windows 3.3.3, Android 3.3.2 and Linux 3.3.3 in ../outputs/new have the old faults.
Open: 25 Medium and 10 Low findings, left by the user's choice.
Evidence: ../outputs/.build/high-seven (old = checks on the old code, final = final code).
Commands: as for 3.3.3 below, with the C# engine of suites-3.3.3 as LANMSG_OLD_CSHARP, and in addition
MeasureWindows.dll <folder> --safety; java net.lanmsg.chat.SafetyCheck <folder>; WindowsCallUi.dll; LinuxWindow.dll <new folder>.
Next, on the user's word: a release of all three platforms, the push, or the Medium findings.
2026-12-26 +02:00 Claude — LINUX 3.3.3 BUILT WITH THE CURRENT ENGINE; WHOLE APP REVIEWED WITH ASTRA.
Implemented: Linux version 3.3.3 with the shared engine of Windows 3.3.3; About shows the project file's version.
The packages are now written by linux/package.py, on Windows or Linux; package.sh calls it. New: tests/LinuxWindow.
Verified on Windows: publish 0 errors; the real Linux window with disposable profiles, 19 checks; engine self-test,
29 checks, up to the sound step, which needs Linux; packages 22 checks, .deb and archive against the build byte for byte.
NOT run on Linux at all: start, keyring, sound, calls, camera, notifications, install, upgrade from 3.1.0.
Known fault: a recorded voice message cannot be sent from Linux (also in 3.1.0's code). Not installed on the mini PC.
Review: 42 open findings, 7 High, in REVIEW-3.3.3-FINDINGS.md. Nothing fixed; the user chooses. Astra's security part was
stopped by OpenAI's filter, so there was no security review.
Outputs: ../outputs/new/LAN-Messenger-Linux-3.3.3. The 3.1.0 release folder is no longer on this disk.
Evidence: ../outputs/.build/linux-release-3.3.3, ../outputs/.build/review-astra-all-20261226. Not pushed.
Commands: in linux/README.md; then python tests/LinuxWindow/check_package.py <build folder>.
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
2026-11-06 Asia/Hebron — LINUX 3.1.0 BUILD1 IMPLEMENTED, INSTALLED AND TESTED.
Native Avalonia Linux desktop, direct reuse of current C# engine, Linux Secret Service
AES-GCM protection, Pulse audio, consent-gated FFmpeg VP8, self-contained runtime9.0.22.
Physical target: Linux Mint22.3 XFCE/X11 x64 mini at192.168.50.104. .deb installed,
menu launch/uninstall/reinstall/profile retention verified; installed app left open.
Exact release self-test38 PASS; Windows/Mint peer16 PASS (bidirectional text/ordinary
files through temporary SSH forwards because Windows inbound test firewall blocks;
direct Mint Fast->Windows8MiB hash and audio media connected). Real Linux UI safety-code
verification/Unicode receive+send, Enter-send fix, recording3s, Offline/restart/lock PASS.
Existing voice38 PASS/30 SKIP, scheduler4, reconciliation2, call/video359 PASS. Installed
package10 checks PASS. SubnetDesk still available; no firewall policy changed.
No physical camera; real camera/video, acoustic quality and Android/Linux acceptance
remain pending. Front/rear camera selection and remote speaker routing are unsupported.
See linux/STATUS.md for full feature comparison/acceptance limits and artifact hashes.
Release ../outputs/new/LAN-Messenger-Linux-3.1.0-build1/. Windows/Android application
source, wire/store formats, branch/remotes unchanged. Source publication is recorded in Git history. Older entries below
describe their own platforms and do not imply Linux parity or new Linux device acceptance.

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

2026-10-21 16:52 Asia/Jerusalem Codex — FROZEN PERFORMANCE PLAN EXECUTION CLOSED.
Both platforms: P02 summaries/P05 bounded recent pages. Windows: P03a serialized
snapshot writer, committed-reader view, rollback alias preservation and cold page
scans outside the reader gate. Android: P02a coalesced lifecycle-owned rendering,
1-second media clocks/5-second fallback; P04 bounded background attachment previews.
FULL PROJECT SUITE PASS: final-complete-tests/process.json, exit0,15:51–16:05;
Windows UI complete, CallUi11/11, interop/group/ownership/transfer/resume/policy/Offline.
Final Windows Release build PASS (windows-complete-build.log); universal Android
javac/DEX/APK/signature build PASS (android-complete-build.log). Both focused API/
page/rollback checks,80000 notifications and expanded Windows storage ordering,
fault/recovery/process-interruption/no-premature-ACK checks PASS.
Physical SM-S908E/API36 + read-only API36 emulator: images/corrupt input/switch/
bounds/memory pressure and complete worker traces PASS. Native record/playback clocks
and synthetic call UI PASS. Real Activity finish/destroy/observer/worker/late callback
check PASS on emulator; phone lifecycle attempt while paused is invalid, not a pass.
Final normal-harness physical Wi-Fi File/Fast8MiB both directions4/4 hashes PASS.
Final FolderSend44/44 PASS; exact10k/65,540-file ZIPs plus32MiB media passed File/Fast
four transfers with first-payload timings and byte hashes. Stage/RAM/disk evidence:
folder-stages-isolated.log, folder-wire-final.log, folder-payload-final-stages.log.
Windows100k warm render443->28ms p50; phone cold355->41ms/warm236->7ms.100k traffic
reader wait p95 86.879->0.001ms; after-GC managed live memory30.109->29.049MB.
Phone main idle wakeups120->54 people/129->53 chat with complete scheduler coverage.
Memory peaks/short battery samples/frame-count limitations are explicit in the report;
no universal memory-neutral or battery-life improvement claim. Image95th3400ms(one
frame)->105ms(31 frames); UI read/decode removed, some layout jank remains.
P03b migration deliberately deferred by approved rollback gate; P08 not triggered.
LMSTORE4/wire/security/quota/native codec/app versions/branch/remotes unchanged.
No production install/release/commit/push. Existing signing key retained. Source tree
is still the only Git sync boundary; generated diagnostic copies/artifacts are outside it.
No task-owned test/emulator process remains. Isolated phone packages removed; original
net.lanmsg.chat/app data and user adb connection retained; shared compiler/adb retained.
Final source/artifact hashes: ../outputs/.build/performance-20261021/source-state-final.json.
Approved parent plan hash16ccb531819c98d724507d896b363d744f370c43863a9628c373973079cfa2cd
reverified. Branch codex/lan-messenger-clean, HEAD4820d90; unrelated dirty work preserved.
Environment: PowerShell7/.NET9.0.305; JDK17.0.14 at C:/Program Files (x86)/Android/openjdk/
jdk-17.0.14; SDK D:/BuildCache/android-sdk; Gradle home D:/BuildCache/gradle-user-home;
existing NuGet ../outputs/.build/nuget. Logs D:/BuildCache/logs/LAN-Messenger/performance-20261021.
Artifact ../outputs/LanMessenger-3.0.9-perf-complete.apk is a test build, not installed.
No remaining in-scope action. Reproduction commands/limits: tests/Performance/README.md;
execution decisions/evidence: PLAN-PERFORMANCE.md. Future journal/downgrade work requires
its separate approved project and actual3.0.11 rollback tests. Entries below are history.

2026-10-21 16:28 Asia/Jerusalem Codex — final performance closure IN PROGRESS.
Approved frozen plan executed on Both platforms. FULL PROJECT SUITE PASS, exit0,
final-complete-tests/process.json (15:51–16:05); includes interop, groups/ownership,
transfer/resume/policy, Offline, Windows UI and WindowsCallUi11/11. The obsolete
Offline chooser assumption in WindowsUi is fixed; no recording application fix.
P02/P02a/P03a/P04/P05 implemented; no LMSTORE4/wire/transport/quota/version change.
Windows serializes durable writers, serves committed read state during snapshot I/O,
restores original aliases for rollback, and computes cold pages outside the reader gate.
Expanded storage failure/ordering/recovery/process-interruption/ACK tests PASS.
Comparable100k traffic reader wait p95 86.879->0.001ms; MarkRead161.782->113.714ms.
Windows100k warm render443.401->28.141ms p50 (original baseline to final); managed
live memory after GC30.109->29.049MB. Timing-cohort process peaks183->195MB, transient
snapshots/GC; no idle full-store snapshot retained, page cache max3/600 verified.
Phone100k cold open355.503->41.088ms, warm235.698->7.026ms. Idle32.5s main wakeups
120->54 people/129->53 chat, complete per-CPU trace coverage; short battery samples
show no demonstrated lifetime gain. Physical50-image95th frame3400ms(one frame)->
105ms(31 frames); allocations363->253MB, native/PSS sampled peaks slightly higher.
Native recording/playback clocks + synthetic call UI states PASS on phone+emulator;
real Activity destruction/observer/worker/late-callback cleanup PASS on API36 emulator.
Final universal signed Android build + full-source JVM/scheduler/API checks PASS.
Unprofiled final-source physical File/Fast8MiB both directions4/4 SHA256 PASS.
Remaining: folder stage remeasurement/first-payload4 transfers +44-case folder rerun,
final Windows direct build, docs/source manifest and cleanup. Owned chain session20672,
logs folder-stages-final.log/folder-wire.log/folders-final; no emulator remains.
Isolated phone packages still installed temporarily; uninstall net.lanmsg.performance
and net.lanmsg.chat.performance only after evidence capture. Original app/data untouched.
P03b new-format project deferred by approved rollback gate; P08 condition not triggered.
Do not start additional application work. See PLAN-PERFORMANCE.md and tests/Performance/
README.md; shared SDK/JDK/cache/output paths and prior evidence are preserved below.

2026-10-21 15:07 Asia/Jerusalem Codex — completion verification IN PROGRESS.
P03a Windows implemented: serialized writer scopes at38 durable mutation blocks,
committed read view during immutable LMSTORE4 snapshot I/O outside gate; original
aliases restored for caller rollback. Non-durable voice progress/open-writer scopes
serialize without copying history. Cold recent-page scans now use temporary snapshots
outside gate and only cache if generation remains current. No format/wire/ACK change.
Comparable authenticated100k traffic (same harness/baseline DLL): gate-wait p95
86.879->0.001ms, MarkRead p95 161.782->113.714ms;12 incoming messages/seen receipts pass.
Focused storage ordering/visibility/temp+backup failure/restart/process interruption
checks passed before latest non-durable voice allocation optimization. Expanded ACK
failure checks building/running in owned session13733; do not claim them passed yet.
Full regression storage-full-tests IN PROGRESS (session88135; owned root PID recorded
in its process.json); currently16-member group stress. Last flag-only voice optimization
postdates its initial C# build, so rerun relevant voice/storage focused checks on final source.
Windows UI harness fixed obsolete Offline chooser; ui-dialog-fixed completes exit0.
Phone user unlocked: native AudioRecord54080 frames, AudioTrack position and clocks,
synthetic call UI outgoing/incoming/connecting/connected/terminal PASS (phone-media-unlocked).
Emulator same native/UI workload PASS (emulator-media-clock). Owned emulator stopped
via adb emu kill; original phone app/profile retained. Isolated test packages remain
installed temporarily for idle/scheduler/trace measurements, then remove both.
Folder diagnostic copy (no production changes):10k/65540 entries plus32MiB random media,
ZIP bytes/integrity/stages/temp disk/peak working set PASS; folder-stages.log.
Physical File/Fast8MiB both directions again4/4 SHA256 PASS; diagnostic Windows stages
and complete Android transfer sampling trace saved (paired-stages); final wrapper-counter
refinement pending rerun. CPU/socket timings inclusive, instrumentation affects throughput.
Phone idle baseline completed, final idle run session29958/after session pending; logs
phone-idle-before/after. Must parse scheduler window coverage, not assume whole ring survived.
Next: finish final focused/full checks, profile Android image allocations/peak memory,
record explicit conditional P03b/P08 deferral decisions, update plan/platform statuses.
Prior checkpoints below provide frozen plan hash, SDK/JDK/cache paths and resume commands.

2026-10-21 14:42 Asia/Jerusalem Codex — completion continuation IN PROGRESS.
User requested completion. Windows UI stall diagnosed as obsolete harness waiting on
Go offline choice dialog; harness now selects Offline (everything), waits recording
cleanup, and completes exit0 (ui-dialog-fixed/process.json). No recording app fix.
P01 real authenticated loopback traffic now confirms100k-history reader gate wait
p95=156.823ms/max785.621ms; evidence storage-traffic.log,12 arrivals and seen receipts.
P03a transaction rewrite IN PROGRESS: writerGate serializes durable mutations;
immutable snapshot serialization/protection/flush/replace outside reader gate;
readers use prior committed state during I/O, original collection aliases restored
for caller rollback; no ACK deferred. StorageCheck preliminary11 checks PASS;
interruption and final performance/full regression checks are pending. Do not release.
Existing full run completion-tests began before storage rewrite; its early binaries
are pre-storage and it cannot validate the entire final storage source state.
Source backup before P03a in outputs/.build/performance-20261021/before-storage.
Active commands/evidence: full wrapper session52606, owned PID in completion-tests/
process.json; no owned emulator. Phone test packages still removed. Read prior
checkpoint below for approved plan hash, shared SDK/JDK/cache and all completed work.
Next: build MeasureWindows to storage-final-bin and run --storage-check plus
--storage-traffic; review gate wait/save latency on isolated host; then rerun full
suite on final source and finish Android media/profiling gates.

2026-10-21 14:03 Asia/Jerusalem Codex — PERFORMANCE EXECUTION CHECKPOINT.
Implemented approved plan P02/P02a/P04/P05 on canonical branch codex/lan-messenger-clean;
source-state.json HEAD4820d90 records exact application hashes. Frozen parent plan-v005
SHA25616ccb531819c98d724507d896b363d744f370c43863a9628c373973079cfa2cd reverified.
Both: derived list summaries and recent-page API, max3 cached pages/600 messages each,
invalidated inside save attempts. Android: coalesced nonblocking render subscription,
5-second fallback/one-second clocks, lifecycle ownership cleanup, one thumbnail worker/
16 queued jobs/stale-generation checks. LMSTORE4/ACK ordering/wire/transport policy unchanged.
Windows and complete Android source/DEX/APK/signature builds PASS. Both10-state API/page
and injected-save-failure rollback tests PASS; Android80000-notification scheduler PASS.
Phone SM-S908E/API36 + read-only API36 emulator:49 valid previews/corrupt input, switch,
queue/memory-pressure/lifecycle10000 notifications PASS; complete worker probes PASS.
Phone missed-event fallback5113ms, arrival visible/read77.873ms, simulated rebind PASS.
Synthetic100k single-chat warm render Windows118->39ms, phone258->7.5ms;
phone100-contact/100k list311->14ms. Original Windows5/46/112 fixtures exit0, cards/
images preserved; PAGE repeats1/1/2/2ms. No actual-user-history or battery acceptance.
Physical Wi-Fi File/Fast8MiB both directions4/4 SHA256 PASS; FolderSend44 PASS;
standalone WindowsCallUi11 PASS. Full suite INCOMPLETE, NOT PASS: final accepted-tests
wrapper exit1 after recording-to-tray stall; stopped owned UI32356. Original saved
baseline reproduces identical stall, owned12024 stopped at180s; prior33244 stopped too.
All preceding shared/interop/group/ownership/Offline suites completed on final source.
First full-tests group-departure failure passed on later full runs. No recording fix.
No owned test process/emulator remains. Isolated phone packages removed, original app/
data retained; shared adb/compiler services retained. No release/commit/push or branch change.
Entire plan NOT complete: remaining profiling/storage/native-media acceptance gates are
explicit in PLAN-PERFORMANCE.md. P03a/03b unchanged; no speculative durability migration.
Environment: PowerShell7/.NET SDK9.0.305; JDK17 C:\Program Files (x86)\Android\openjdk\jdk-17.0.14;
Android SDK D:\BuildCache\android-sdk; Gradle home D:\BuildCache\gradle-user-home (not used).
NuGet actual existing cache D:\Projects AI\LAN-Messenger\outputs\.build\nuget.
Artifacts D:\Projects AI\LAN-Messenger\outputs\.build\performance-20261021;
logs D:\BuildCache\logs\LAN-Messenger\performance-20261021.
Next agent, cwd D:\Projects AI\LAN-Messenger\source: read PLAN-PERFORMANCE.md final outcomes
and tests/Performance/README.md. Inspect accepted-tests/process.json + stdout/stderr logs
and ui-baseline-check/process.json before another full run; do not repeat the identical stall.
Next implementation gate: measure natural large-history receive/receipt/save contention,
then audit/refactor reentrant transactions for P03a only if justified; never move Save I/O
naively outside gate or defer a durable ACK. Native Android call/media acceptance remains open.
Focused reproduction: dotnet build tests/MeasureWindows/MeasureWindows.csproj -c Release --configfile NuGet.Config -o ../outputs/.build/performance-20261021/paged-windows
Then: dotnet ../outputs/.build/performance-20261021/paged-windows/MeasureWindows.dll ../outputs/.build/performance-20261021 --summary-check
Android source/focused: ./tests/Performance/run-android-engine.ps1
Full reproduction (known baseline UI blocker): ./tests/Performance/run-full-bounded.ps1 -OutputRoot ../outputs/.build/performance-20261021/accepted-tests-repeat -LogRoot D:/BuildCache/logs/LAN-Messenger/performance-20261021/accepted-tests-repeat
Do not install test APK over production. Phone testing uses isolated package and fresh output
folders; commands and trace overflow assertion documented in tests/Performance/README.md.

2026-10-21 Asia/Jerusalem Codex — approved performance plan, final verification IN PROGRESS.
Implemented Both P02 derived conversation summaries; Android P02a coalesced rendering
and P04 bounded asynchronous attachment previews. Final-source builds PASS: Windows
.NET9.0.305 and full Android javac/d8/aapt/sign/verify, test APK only (not a release).
Windows/Android summary equivalence each10 states PASS; Android80000-notification
scheduler PASS. Phone SM-S908E/API36 isolated net.lanmsg.chat.performance package:
100k list render p50=13.961ms/p95=35.403ms vs baseline310.643/327.139ms;
49 valid mixed previews + corrupt input + rapid switch + bounded queue + memory-pressure
callback +10000 engine-monitor notifications/pause/resume/ownership checks PASS.
Complete final image trace (phone-final/images.trace) captured; parser assertion
currently running session55485. Earlier v2 image trace OVERFLOWED, not complete proof.
Folder harness44/44 PASS, including65540-entry ZIP64 and restart/resume File/Fast.
First full suite FAILED in group_membership.py at 'Owner sees the departure free a slot'.
Final-source rerun session85286 is running without concurrent folder/emulator work;
it passed that failure point, final result still pending. Do not claim full-suite PASS.
Phone paired Wi-Fi test runner added; preparation session60913, transfer not yet run.
Task-owned API36 emulator launcher26716/serial5580 was stopped with adb emu kill.
Shared adb daemon/user phone connection retained. No production install/commit/push.
Outputs D:\Projects AI\LAN-Messenger\outputs\.build\performance-20261021;
logs D:\BuildCache\logs\LAN-Messenger\performance-20261021. Reproduction commands
and measurement limits: tests/Performance/README.md. Task statuses PLAN-PERFORMANCE.md.
P01 profiling gaps, P03a transaction/rollback work, dependent migration, natural
contention/transfer-stage profiling and call/media/battery acceptance remain open.
No persistence, ACK, protocol, buffer/concurrency policy or direct-folder replacement
was changed speculatively. Next: poll final-suite85286, finish trace assertion,
run paired-transfer.py after loopback suite exits, finish emulator after-check.

2026-10-21 Asia/Jerusalem Codex — performance P02/P02a implemented, focused verification in progress.
P01 baseline logs saved (original 5/46/112-message Windows fixtures and 10k/100k
synthetic fixtures; Android JVM and API36 emulator baseline). P02 one-pass derived
conversation summaries replace per-contact full-history Messages/Unread calls on Both.
Windows10-state summary/legacy equivalence PASS; Android10-state equivalence PASS.
P02a adds coalesced nonblocking UI render requests, identity/generation cleanup and
five-second fallback; one-second clocks/call binding retained. Android pure scheduler
80000-concurrent-notification tests PASS; source compiled, later lifecycle callback
cleanup edits require rebuild/retest. No claim of full T02a/device acceptance yet.
Windows100k list p50 374ms baseline vs34ms first after; query~2ms, so P05 Windows
index currently unjustified. Synthetic timings, not physical LAN results.
Phone192.168.1.14:5555 SM-S908E now connected by user. Separate package
net.lanmsg.chat.performance baseline installed, original user package/data untouched.
Instrumentation package net.lanmsg.performance is test-only. Phone baseline PASS,
results outputs/.build/performance-20261021/phone-baseline-2. First isolated APK
failed install due compressed resources.arsc; packaging fixed and second install PASS.
Owned emulator launcher26716/serial emulator-5580 running read-only API36; stop with
D:\BuildCache\android-sdk\platform-tools\adb.exe -s emulator-5580 emu kill.
No release/commit/push. Current app bytecode changes limited to four summary/UI files
and new CoalescedRender.java; test harnesses/PLAN-PERFORMANCE.md added. Existing
unrelated dirty changes preserved. Logs D:\BuildCache\logs\LAN-Messenger\performance-20261021.
Next: baseline/after Android device render/lifecycle tests; P03a caller audit shows47
Save call sites across reentrant transactions; no persistence-format/ACK changes made.
Full build/tests P09 pending. See PLAN-PERFORMANCE.md for approved task dependencies.
2026-10-21 Asia/Jerusalem Codex — approved performance plan execution, P01 IN PROGRESS.
Plan copied verbatim to PLAN-PERFORMANCE.md from parent .ai-planner session
20261021-075113-caa3ce, plan-v005; SHA256 verified
16ccb531819c98d724507d896b363d744f370c43863a9628c373973079cfa2cd.
User explicitly authorized execution. Existing unrelated dirty files preserved.
Application code unchanged so far. MeasureWindows synthetic extension in progress.
Original MeasureWindows build PASS (.NET SDK9.0.305, net9.0-windows); original
loopback baseline running exec session65167, log below; not yet a timing result.
Logs D:\BuildCache\logs\LAN-Messenger\performance-20261021.
Artifacts D:\Projects AI\LAN-Messenger\outputs\.build\performance-20261021.
Shell PowerShell7; JDK17 C:\Program Files (x86)\Android\openjdk\jdk-17.0.14.
Caches: GRADLE_USER_HOME D:\BuildCache\gradle-user-home; Android SDK
D:\BuildCache\android-sdk. No connected adb devices; API26/API36 AVDs available,
not started. adb daemon started by device inventory; shared daemon left available.
Next: build/run tests/MeasureWindows --synthetic, then Android P01 profiling.
P02 onward require P01 evidence; do not implement conditional optimization blindly.
Exact Windows baseline command, cwd source:
dotnet build tests/MeasureWindows/MeasureWindows.csproj -c Release --configfile NuGet.Config -o ../outputs/.build/performance-20261021/measure
dotnet ../outputs/.build/performance-20261021/measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --pages
Synthetic uses same executable and output argument with --synthetic.
No release, install, commit or push. Full project build/tests pending P09.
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

| Current packaged versions | Windows | Android | Evidence |
|---|---|---|---|
| LAN Messenger | 3.0.11 self-contained x64; no fixed folder-entry cap | Retained3.0.9/code107 | Source44 + exact published large2 PASS; physical acceptance pending |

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

| Current packaged versions | Windows | Android | Evidence |
|---|---|---|---|
| LAN Messenger | 3.0.10 self-contained x64 portable | Retained3.0.9/code107 | Windows exact assembly39, native138, runtime startup and ZIP checks PASS; physical interoperability pending |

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

| Current folder-send support | Windows source | Android source | Verification |
|---|---|---|---|
| Select folder as attachment | Existing File/Attach and Fast file, one picker; chosen mode preserved | Sender folder UI deferred; receiver unchanged | Windows39 focused checks; physical interoperability not run |
| Transfer compatibility | ZIP is ordinary attachment; TLS/RAW/hash/resume unchanged | Existing file protocol | Actual Windows loopback normal/Fast and restart/resume; no Android rebuild |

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
2026-10-17 Codex file-transfer comparison (source inspection only): compared LAN Messenger
windows/Transfers.cs, windows/DirectDownloads.cs, Android DirectFileTransfer.java and
ResumableTransfer.java with SubnetDesk libs/hbb_common/src/fs.rs, tcp.rs,
flutter/lib/models/file_model.dart and src/file_transfer_access.rs. LAN: chat-scoped
attachments, normal TLS vs explicit RAW Fast payload, SHA-256, direct 256KiB resume.
SubnetDesk: remote file manager, recursive jobs, compression, metadata-based resume/
overwrite checks and encrypted transport. No speed benchmark, build, live transfer or
new test run; installed/released parity not verified. No application code changed or
owned processes left running. Existing build/cache/output paths and acceptance backlog
remain authoritative. Resume read-only comparison from each project root with PowerShell:
LAN: Get-Content windows/DirectDownloads.cs
SubnetDesk: Get-Content libs/hbb_common/src/fs.rs
# LAN Messenger project status and platform comparison

2026-10-16 PATH/DISK UPDATE (no code/build change): project now lives at
`D:\Projects AI\LAN-Messenger` (source `...\source`, outputs `...\outputs`); AGENTS.md/HANDOFF
paths `D:\LAN-Messenger\...` are stale. Shared build cache moved to `D:\BuildCache` and shared
toolchains to `D:\Tools` (see D:\Projects AI\REORG-NOTES.md). Nothing in this project was
deleted. Pending user decision (not deleted): source\tests\.build (2.3 GB, regenerable test
data), output\history (4.1 GB), output\SubnetDesk-helper-cm (2.6 GB, SubnetDesk artifacts
per 2026-10-12 scope note), old LanMessenger release zips/folders. ~117 uncommitted changes
untouched.

2026-10-12 CURRENT SCOPE: user confirms SubnetDesk is a separate project and is no
longer needed in this project or folder. Continue LAN Messenger only; latest released
Windows portable and Android remain 3.0.9 (2026-10-08). SubnetDesk entries below are
historical context only. Requested removal of SubnetDesk output artifacts was blocked
by command execution policy; no deletion completed. No application code/build changes.

2026-10-09 FINAL separate SubnetDesk Windows1.3.8/build87: in-session Transfer file
and password-required retry offer all three English methods without username; pending
duplicate file tab consumes explicit selection, active jobs/tab retained and cancel
file-only. Additive optional-file ABI with pending/IO active guards, no control grant
reuse, encrypted wire unchanged. User approved Administrator MSI + Desktop shortcut.
Productioneef9c45/source snapshot4bd89d8/common29462e6; local commits/no push.
Native13 new +50 prior regressions/pure6+15/CTest3 PASS; Flutter136, full138 against
rebuilt DLL plus isolated2 smoke PASS. First smoke fixture double-FRB-instance error
corrected without app change; actual VERSION1.3.8/new missing-session ABI verified.
Analyzers clean on widgets/tests/smoke; routing60 old info/no errors/warnings.
Native6m26s/UI121.1s. MSI6A473880...473F70 readonly English/x64/ALLUSERS1/elevated/
ProgramFiles/common advertised Desktop+Start/actual EXE keypaths/old-user launch gate/
isolation/all125 extracted hashes PASS, explicit ICE ExitCode0/DiagnosticCount0;
seven inherited neutral font binder notices. EXE8FB8C1BC...7D9466C2/DLLB80444AD...A6DD8C72.
Portable5960F3E5...282AD018/source3D2A19E2...DA9A86F7/private gate1250 entries PASS.
Outputs/SubnetDesk-helper-cm contains MSI/ZIP/source/SHA256SUMS-build87.txt/release/
acceptance checklist. Old86 runtime was verified externally installed read-only;
no87 MSI run, runtime switch/uninstall/security/service/original-app change here.
Machine MSI cannot major-upgrade per-user86: human closes/uninstalls only old private
Helper (settings preserved), then installs87 and approves UAC; current installation
user's HKCU marker gates old install, not an all-profile sweep. Actual UAC/shortcut/
repair/uninstall and password/code/manual file acceptance pending. Unsigned MSI;
VC++ x64 runtime prerequisite retained. Android exact85 APK/hash46C43D1B...CDC7737 and
signer retained; reported security warning unresolved. No LAN Messenger integration.

| Current private helper compatibility | Windows87 | Android85 | Evidence / acceptance |
|---|---|---|---|
| File sender entry | Add/peer/in-session Transfer file + required-password retry: all three methods; file-only pending-channel retry | Existing password/code/manual paths retained, no APK rebuild | Existing wire contract4 PASS, native guards; real cross-device files pending |
| Receiver/manual/code | DefaultON preference/local Accept/file scope; reusable7200s code unchanged | Existing sender wire unchanged | No auto-accept, grant inheritance or lifetime change; device acceptance pending |
| Release/install | EXE1.3.8+87, machine Administrator MSI, Desktop/Start shortcuts | Retained1.3.7/versionCode2085 | Intentionally Windows-only release; no matching87 APK or new signer |

## Historical build86 checkpoint

2026-10-09 SubnetDesk Windows sender correction86 COMPLETE in code/artifacts, actual
paired/install acceptance pending. User explicitly authorized execution; plan
PLAN-SUBNETDESK-WINDOWS-SENDER.md. Productionab843af/source snapshot e3d0a63/common29462e6.
Windows Add and ordinary discovered/recent/favorite Connect now select password/saved,
six-digit temporary code or manual request. Optional payloads exclude account/password/
remember, invalid input blocks dispatch, method/endpoint switches clear fields. No native/
ABI/wire changes: exact85 DLL4FA47528...808AF958 retained; Android85 byte-identical.
13 new UI/routing guards/full post-build Flutter123 PASS; new widget/test analyzer clean,
routing26 pre-existing info/no errors. Windows frontend163.4s. MSI1.3.7/build86 hash
AFE310FF...0AE33E55, readonly English/x64/per-user/private isolation/same-version Upgrade
flag/all125 extracted payload hashes PASS. Explicit ICE zero errors; intentional ICE91
and narrowly accepted exact equal-version ICE61; initial85-only warning guard rejected
ICE61, reviewed rerun PASS. Source1240 entries/private exclusion PASS, ZIP/source/MSI/
SHA256SUMS-build86.txt/release/acceptance notes in output/SubnetDesk-helper-cm. Same-
public-version MSI85->86 upgrade enabled, cannot gate logical-build rollback within1.3.7.
No install/runtime/original-app/service/security changes. Windows MSI unsigned; Android85
still uses existing Debug certificate, reported Android warning unresolved/separate issue.
No LAN Messenger production/integration change; physical acceptance not inferred from tests.

| Historical build86 compatibility | Windows sender / receiver | Android sender | Evidence |
|---|---|---|---|
| Three sender methods | build86 Add + ordinary peer Connect selector; receiver85 gates retained | Existing85 password/code/manual sender unchanged | Flutter123 + routing-source guards PASS; native85 review/hash retained; actual paired pending |
| Manual approval | Missing preference ON, explicit saved ON/OFF; local Accept required | Existing request/pending wire | No auto-accept/protocol changes; real Accept/Deny/timeout pending |
| Temporary code | Existing reusable7200s/main-restart code | Existing six-digit sender | No lifetime change this fix; real reuse/restart pending |
| Release identity | New MSI HELPER_BUILD86 / EXE1.3.7+86 | Retained versionName1.3.7 / versionCode2085 | Same public release1.3.7; Android not rebuilt/re-signed, byte hash verified |

2026-10-09 FINAL SubnetDesk85 requested artifacts ready: Both release1.3.7/logical85,
APK internal2085. Source snapshot3af9c05/productionc88c34f/common29462e6, MSI f4d27e4.
50 selected native/config/encrypted-wire/hash, Flutter110 before/after Windows build,
pure policy15 and CTest3 PASS. Windows native5m26s/UI104.6s, Android native7m06s/APK565.6s.
Final unsigned per-user MSI8AE809C2...0E03CB0 passes readonly identity/isolation/all125
extracted payload hashes and explicit ICE (zero errors; intentional per-user ICE91 only).
Original-app/service/security/data not modified; no installer/APK installed this turn.
APK46C43D1B...CDC7737/signer/no-camera/16KB/exact-native/English AOT key+oldArabicabsence
PASS. Both corresponding source archives/private gates1237/1363 PASS, checksums and
release/acceptance notes in output/SubnetDesk-helper-cm. WindowInjection VC++ x64 runtime
prerequisite exists on target laptop; other machines/clean install not accepted. Manual
defaultON/savedOFF/ON implemented; physical paired/restart/code/saved/chat/buzz/voice and
MSI install/uninstall acceptance still open. No LAN Messenger integration/completion claim.

2026-10-09 SubnetDesk manual-default execution explicitly started; user additionally
requests matching final MSI/APK. Both release1.3.7/logicalbuild85, Android internal2085
preserves upgrade order. Sourcec88c34f/common29462e6 defaults missing Windows preference
ON, remembers checked ON/OFF, invalid/save errors fail closed with English UI. No code/
nonce/request/acceptance persistence; receiver lock/stop/service/60s gates retained.
Flutter110/pure policy15/runner CTest3 PASS; full native/Windows/Android builds executing.
Private per-user independent MSI prototype passes compile/readonly isolation/extracted125
hashes; original product/service/config not changed, no MSI install performed. Final85
artifacts/source/signature/version gates and actual paired acceptance pending. Earlier
planning-only/defaultOFF records are historical; no LAN Messenger production changes.

| Private helper85 compatibility | Windows receiver | Android sender | Evidence |
|---|---|---|---|
| Manual approval | Default ON; saved ON/OFF; local Accept required | Existing explicit request/pending wire retained | Code/Flutter/policy/config/native/wire checks PASS; actual paired/restart acceptance pending |
| Temporary code | Same reusable7200s volatile code; restart regenerates | Existing six-digit sender | Wire unchanged; real paired/restart test pending |
| Release identity | Final MSI/private EXE1.3.7/build85 | Final APK versionName1.3.7/versionCode2085 | Artifacts built/verified; no85 device install or paired acceptance yet |

2026-10-09 SubnetDesk manual approval default change PLANNED ONLY: user selected default
ON and remembered explicit ON/OFF across restarts. PLAN-SUBNETDESK-MANUAL-DEFAULT.md has
Windows persistence/startup/toggle/UI tasks, Both unchanged-wire review and acceptance.
Await explicit start; current84 still manual volatile/OFF by default. No application code,
build/install/security-setting changes this turn. Proposed Windows1.3.7/build85; Android
2084 retained unless actual Android/wire change needs revised scope.

2026-10-09 reconciled84 completion (supersedes in-progress records below): production
9a9337b/commonb56ada4; Windows tests19m14s and selected native/wire/hash43 PASS, runner3
PASS, full release native5m15s/UI107.6s/post-build Flutter106 PASS. Repeated in-process
MSVC setup inflated PATH; isolated builder-process fix/fresh retry worked, no global env
change. Windows84 staged exact backend/hash/version, user Esc stopped computer use before
automated replacement. New read-only check sees user/external Windows84 PID4420/exact path.
Android2084 full native6m27s/APK506.2s/stage/install-r PASS, signer/original2075/mic preserved.
Release Keystore synthetic and actual English home/method/manual explanation PASS; AOT
83 old Arabic wait present vs84 absent/new English key present. Real pending request,
code reuse/restart/lock, audible buzz/voice and other paired acceptance remain open.84 ZIP/
source archive/final output record follow-up incomplete; no all-requests/integration claim.

2026-10-09 SubnetDesk CB execution STARTED by explicit user "start", plus confirmed
hardcoded Arabic manual-approval prompt. Helper production9a9337b/commonb56ada4 implements
7200s reusable volatile code (success does not reset deadline/guesses), separate120s
guess window/cooldown and five-guess revocation, suspended availability still denies/hides
while preserving unexpired code. Native bounded0.6s buzzer with voice-priority/owned stop
and visible errors replaces Default Beep. Two forced Arabic UI statuses replaced by English
translation keys; no selected-language/security/credentials/user-chat mutations.
Early Flutter106, standalone policy11, fresh runner CTest3 PASS. Full Both private1.3.6/
build84 builds running, not delivered/installed/accepted. Android rebuilt for shared prompt
correction, not receiver parity or wire changes. Old83 observed home/listener remains active;
original apps/signing/service preserved. Earlier planning-only records superseded for code.

2026-10-09 SubnetDesk code choice resolved: user explicitly wants SAME reusable code for
multiple connections until two-hour expiry or receiver-app restart, not single-use. Plan
CB-01 updated; successful connects must not rotate/reset deadline/attempts. Proposed
locked/stopped behavior hides/denies but retains unexpired volatile main-process code;
New code and five-guess revocation remain security overrides, rate cooldown stays120s.
This is still PLANNING ONLY, awaiting explicit start; current83 unchanged120s/single-use.

2026-10-09 new SubnetDesk code/buzzer request PLANNED ONLY: two-hour/restart code,
user reports visual buzzer but interpreted no laptop sound. PLAN-SUBNETDESK-CODE-BUZZER.md
records small tasks/dependencies/status/acceptance/tests, single-use vs reuse clarification
pending and explicit start required. Current Windows runtime now verified83/PID23120/
listener21118/exact staged DLL, externally/user switched; previous82-close blocker resolved.
Current code still120s/single-use. Sound routes to Windows Default Beep and engine ignores
its result; file/services present, exact silent-output cause not proved. Plan dedicated
bounded tone/error visibility/voice arbitration, no OS sound settings change. No app edits,
new build/version/install. Android2083 unchanged; receiver-only changes need not rebuild it.

2026-10-09 FINAL SubnetDesk83 build/package checkpoint (supersedes in-progress records
below, NOT all-request acceptance): production85b9941/807f718/commonb56ada4; corresponding
source2787bf3. Windows native4m58s/Flutter74.2s/post-build101 PASS; initial VS18 Git-PATH
failure repaired process-locally, native retry1.59s. Selected native/wire/hash36 and fresh
runner CTest2 PASS. Android2083 installed/live English password-only/code/manual UI and
release-helper minimum-payload Keystore synthetic PASS; original2075/mic/data preserved.
Both binary/source artifacts staged; source-private gates1223+1354 PASS. Windows
ZIP9DE936FA...739AE7E, source2A1E23E2...8EAC6DB4; Android APK1536BB6E...92811B9C,
sourceB5426A75...019E07C8. Full hashes in output/SubnetDesk-helper-cm/SHA256SUMS.txt.
Windows still82/PID25660/listener21118/no session; old settings/auth dialog requires
human close. No security/auth/Firewall automation, no83 Windows main-code UI acceptance.
Human paired password/code/manual/restart/forget/trust/chat/voice/ring acceptance open.
No LAN Messenger production changes/integration, original service Stopped/Auto unchanged.

| Separate helper compatibility | Windows receiver83 | Android sender83 | Verification vs acceptance |
|---|---|---|---|
| Temporary code / manual | Interactive unlocked code auto; manual local opt-in, off after restart | Explicit code/manual selection | Native/wire/UI checks PASS; real paired request pending |
| Password only / saved | Wire3 after positive encrypted capability; password setting/no username | Empty-name encrypted fingerprint-bound password | Hash/wire/Keystore synthetic PASS; paired save/reconnect pending |
| Old account peers | Legacy wire0 retained for configured explicit account; password-disable gate applies | No automatic hidden account/fallback to old receivers | Additive defaults/no secret on old capability tested; actual old/new paired pending |
| Android receiver parity | Not applicable | Existing receiver behavior retained, no automatic code/unattended parity | No LAN Messenger wire change |

2026-10-09 SubnetDesk83 verification checkpoint: Windows native access12/password-only
encrypted loopback3/Android payload4/updater3/camera3/protocol6 PASS; common additive
wire4 PASS. Flutter101/101 PASS. Full Android1.3.5/code2083 build/stage/install-r PASS,
preserved helper signer/no-camera/16KB/exact-native gates PASS. Actual release-helper
minimum3-byte password-only Keystore synthetic test PASS; live Android home/password-only/
English three-method dropdown observed, no authentication submitted. Original2075/data/
mic grant intact. Windows full release/common hash tests and source archives pending;
Windows runtime still82, no paired session acceptance claim. Prior in-progress notes below
superseded only for these completed checks, not human security/auth/paired ring/chat tests.

2026-10-09 SubnetDesk HOME-ACCESS execution explicitly approved ("نفذ"). Separate
helper production commits85b9941/807f718 and commonb56ada4 implement normal-home
automatic code, password-only Unattended access, encrypted capability-negotiated wire3,
verified-device remembered-password compatibility and selected-language labels. No LAN
Messenger production edits. Final Flutter101/101 PASS; focused analyzer no errors,
60 legacy warning/info findings. Native tests and full private1.3.5/build83 Windows/Android
builds are in progress, not delivered/installed/accepted yet. Automatic code does not
enable OS service/prelogin/firewall/unlock; unavailable receiver fails closed. Historical
planning-only notes below are superseded, not evidence of build83 device acceptance.

2026-10-09 latest SubnetDesk plan correction: user requires PASSWORD ONLY, no username,
for Unattended access. HOME-ACCESS HA-04 revised and HA-04b added: Both auth/wire/Android
sender/saved-credential compatibility review, not hiding a required username in the UI.
Still planning-only, awaiting start; no app edits/build/install. Older username/password
requirements below are superseded for this upcoming private change, not build82 behavior.

2026-10-09 SubnetDesk UI correction PLANNED, not executed: user requires temporary code
always on main home and Settings > Unattended access username/password, with selected
language respected. Build82 code widget is only in incoming-only buildLeftPane, not normal
_buildNavigationSidebar; hardcoded new Arabic labels are a confirmed implementation defect.
Previous build/test PASS does not establish normal-home code availability. New small-task
plan PLAN-SUBNETDESK-HOME-ACCESS.md records dependencies, changed code lifecycle/default
policy, password configuration, regression and actual acceptance gates. Await explicit start
per planning-first workflow; no app edits/build/install/security settings in this turn.

2026-10-08 FINAL SubnetDesk private82 packaging/runtime checkpoint (supersedes older
build/testing-in-progress notes below): Windows1.3.4+82 full native8m50s/Flutter130.1s/
96 tests PASS, Android1.3.4/code2082 native4m18s/APK390.2s PASS. APK signer/identity/
no-camera/16KB/exact-native and both corresponding-source private-material gates PASS.
Windows ZIP87668879...33C8822, Android APK41F6876C...5F2F414F; output release82 notes
and SHA256SUMS contain full values. Featurebd628d9/common3bc0a6d; source archivea163ce7
includes test-only Java instrumentation fixf678dbd + records. Android helper installed-r,
original2075/data/mic grant preserved; actual release-helper synthetic Keystore test PASS
(not real paired native-JNI/reconnect acceptance). Old idle Windows79 closed normally,
new82 mainPID25660/listener21118/UIv1.3.4 verified; original service Stopped/Automatic intact.
Windows Firewall prompt needs human choice: no permission/security setting automation.
Local updated host Wi-Fi192.168.1.12, not historical separate discoveredpeer192.168.1.61.
Still pending human local opt-ins/acceptance and paired saved password/restart/forget/trust/
new-IP/code/manual/chat/ring/mixed-old-new checks. Not all requested work accepted; no
LAN Messenger integration/code/parity/key/branch/remote change or push. Plans/status local only.

2026-10-08 separate SubnetDesk private82 checkpoint: helper feature bd628d9, common3bc0a6d,
native access10/10 + updater3/camera3/credentials4/encrypted-LAN6, wire3/3 and Flutter96/96 PASS.
Android full native4m18s/APK390.2s and version/signature/no-camera/16KB/exact-native gates PASS;
approved side-by-side helper update installed1.3.4/code2082, original1.3.0/code2075 unchanged,
existing user mic grant preserved. Actual Keystore instrumentation driver crashed BEFORE tests
on missing release-shrunk test-only Kotlin Function1; Java framework-only test driver f678dbd
now rebuilding (no production change/rebuild needed for that). Windows full native PASS8m50s,
Flutter release still building; running Windows79 not switched yet. Real paired password/code/
manual/chat/ringtone acceptance remains, no all-requests-complete claim. LAN Messenger3.0.9
records and application/protocol/parity unchanged; no integration, push, security-setting change.

2026-10-08 LAN Messenger 3.0.9 final release (both platforms, matching version number by explicit
user request): "Messages only" presence mode (see the entry below for the original implementation)
is complete and user-confirmed on a real two-device LAN retest — a trusted contact's call rings
through under the mode; a non-trusted caller is declined with a distinct "Messages only" reason
instead of generic "Declined"; full Offline is unaffected. A real device bug was found and fixed
during this session's own retest: Android's `CallController.acceptInternal` had an older, separate
`!settings.allowIncoming()` gate (predating this feature) that ignored the trusted-call exception
and silently declined every trusted auto-answered call under the new mode; fixed to check the same
trusted mask `onInvite` already does. Windows had no equivalent duplicate gate and needed no
corresponding fix. Windows: `<Version>` 3.0.6 → 3.0.9, Release build 0 errors (one pre-existing
warning); full `tests/run.ps1` passes through every suite up to the already-known, pre-existing,
flaky `tests/group_membership.py` failure (unrelated — no suite touches calls or connection-mode
UI). Android: final signed build `-VersionName 3.0.9 -VersionCode 107`, all four ABIs, original
development signer unchanged (upgrade-safe). Outputs: `output/LanMessenger-3.0.9-Windows.zip` and
`output/LanMessenger-3.0.9.apk` with their SHA256SUMS manifests; this session's intermediate
`-messages-only-test` candidates are removed as superseded. See `windows/STATUS.md`,
`android/STATUS.md` and `PLAN-CALL-DO-NOT-DISTURB.md`. No push.

2026-10-08 latest SubnetDesk checkpoint (supersedes older pending-build statements):
chat-only Windows/Android80 builds and packages verified, not installed; physical memory
cleanup acceptance pending. Android Keystore credentials source d422290 plus hardening
a9eea0f: payload4/4, Flutter89/89, ARM64 native and internal APK81/signature/identity/
no-camera/alignment checks PASS; preflight81 not installed, hardening needs final rebuild
and Keystore/paired device tests. Optional code/manual access now wired in SOURCE:
encrypted post-trust capability probe, default password0 compatible, code1/manual2 gated;
libsodium code/nonce, volatile opt-in controls, Windows known-active-unlocked same-process
listener check, unauthorized CM decision-only card and backend network/IPC/output gates.
Policy7/7 and bridge generation PASS; compiler/Flutter verification in progress. No new
release/actual access acceptance claim. All requested work is not complete. Original apps,
service settings, permissions and signing preserved; LAN Messenger code/parity unaffected.
Own generated Windows Rust cache was verified/copied to C and old generated D cache removed,
with a D junction to the retained copy; source/output/private/app data untouched (~6.5GB freed).
See SubnetDesk chat/credential/access/contract plans; safe approved execution continues.

2026-10-08 "Messages only" presence mode implemented on both platforms (source only, not yet
device-accepted; Windows additionally build/test-verified, see below): chosen from the existing
Offline control (a chooser on click, not a new separate button) on both platforms, it keeps the
device Online (presence, messages) while auto-declining non-trusted incoming voice/video calls
with no ring; a contact holding an explicit trusted-call grant is an exception and still rings
through. The caller now sees a distinct "Messages only" reason instead of generic "Declined" (new
wire `DECLINE` body field + new `EndReason`/`MESSAGES_ONLY`, implemented identically on both
platforms). Windows: `dotnet build -c Release` 0 errors (one pre-existing warning); full
`tests/run.ps1` passes up through its last suite, which stops on the already-known, unrelated
`group_membership.py` transport-timeout failure recorded elsewhere in this file against a clean
HEAD worktree. Android: `android/build.ps1`'s real compile/D8/package pipeline completes with no
errors, stopping only at its final zipalign step because that step refuses to overwrite an
existing release APK from a prior session (a safety guard, not a failure) — not signed/installed
this session. No release, packaging, or device acceptance; see `windows/STATUS.md`,
`android/STATUS.md` and `PLAN-CALL-DO-NOT-DISTURB.md` for full detail and the remaining
device-acceptance checklist.

2026-10-08 approved SubnetDesk continuation: session-only chat memory implemented in helper
05a206db8f4cc5e729602bd464b206ba581b7ad2. Exact peer+connId identity, disconnect/snapshot/
outgoing error/reconnect/close/dispose cleanup of messages and selected draft, held-list cleanup
and late async receive guards. Fold/tab/voice-call end alone preserve active-session chat.
Logical application state removal, not forensic immutable-string/OS-memory overwriting.
Full Flutter89/89 PASS including16 memory/lifecycle tests; Windows frontend1.3.3+80 PASS149.0s,
staged distinct folder with verified unchanged no-updater DLL. Android APK80 build in progress.
Neither app runtime updated for chat; physical reconnect/network-loss acceptance pending.
Android saved-password Keystore store and temporary-code/manual-approval access modes remain
approved NOT implemented. User's reminder is correct: do not claim all requests completed.
See PLAN-SUBNETDESK-CHAT-MEMORY.md and the two credentials/access plans. LAN Messenger
code/protocol/platform comparison unaffected; no credentials/permissions/signing changes.

2026-10-08 SubnetDesk voice-start follow-up: Windows build79 main5476 has established phone
connection/actual CM23876. User's Failed to start voice call is directly matched by helper
PID16032 Android log: no RECORD_AUDIO permission -> recorder fail -> onVoiceCallStarted fail.
Helper1.3.3/code2078 granted=false/AppOps ignore; original1.3.0/code2075 is separately granted.
Read-only diagnosis, no permission/source/build/signing changes. Human helper microphone grant
and paired audible retest required. Windows ringtone79 and voice acceptance still pending;
transport alone is not audio acceptance. See DIAGNOSIS-SUBNETDESK-VOICE-20261008.md.
No LAN Messenger code/protocol/parity changes.


2026-10-08 SubnetDesk build79 runtime switch explicitly authorized by user. User closed78;
no established21118 session remained. Raw-path UI launcher initially resolved installed1.3.0;
detected by process path/UI, closed normally, no call tested on it. Explicit process:path
launch now runs build79 main5476 from Windows-x64-v1.3.3-build79-private, owning21118.
EXE hash/FileVersion1.3.3+79 and unchanged no-updater DLL verified. Visible UI native version
remains1.3.3. Windows Firewall access permission overlay appeared during phone inspection;
Computer Use stopped without acting on it. User must handle security prompt before paired
ring test. Audible79 acceptance NOT performed; no call auto-answer or audio-setting change.
Original service Stopped/Auto/path unchanged; installed files, Android APK/signing, frozen
archives and LAN Messenger code/protocol/parity unchanged. See platform status and plan.


2026-10-08 latest separate SubnetDesk Windows ringtone checkpoint supersedes pending-ring
acceptance below: actual running1.3.3+78 request UI/mute-off observed, but user hears no sound
(physical ring FAILED). Approved Windows-only repair replaces SystemSound with app-owned PCM
and checked native playback/stop; authoritative snapshot/add/event sync and lifecycle stop
completed. Helper4e4ba6a, frozen-source Windows frontend1.3.3+79 PASS132.1s, Flutter73/73,
CTest2/2; staged distinct candidate and binary/corresponding1199-entry private-gated source
archives complete. Backend1.3.3/no-updater DLL hash preserved; Android APK/native/signing and
frozen78 artifacts unchanged. Runtime NOT switched: main25332 still78, repeated user call
during preparation again tested78. Await session-safe direction and audible79 acceptance.
See PLAN-SUBNETDESK-VOICE-RING.md and output/SubnetDesk-helper-cm/RELEASE-1.3.3-BUILD79.md.
No LAN Messenger implementation/protocol/parity changes, no installed-file/service changes,
no push. Access modes/Keystore/reconnect chat-memory work remain separately pending.


2026-10-08 latest SubnetDesk checkpoint: user explicitly approved removal of View camera
on Both platforms, retaining screen/control and voice; LAN Messenger video is out of scope.
Camera controls removed and native session/login routes deny camera access; advertised
capability false. Windows1.3.3+78 native/Flutter release and Flutter65/65 pass; native camera3/3,
updater4/4 (feature enabled), chat attention5/5, encrypted protocol6/6, CM launch1/1 pass.
Versioned candidate/binary ZIP and1193-entry private-gated corresponding source ZIP complete
(helper12a8dac/hbb_common d797b73); hashes in output/SubnetDesk-helper-cm/SHA256SUMS.txt.
User approved switch: old1.3.1 closed normally without active session; visible new PID25332
owns21118 and UIv1.3.3. Windows Firewall permission dialog requires user handling; GUI automation
paused there. Original installed service Stopped/Auto/path unchanged; physical paired acceptance
pending. Android main dependencies plus libsodium/OpenSSL pass; actual ARM64 Rust release now
PASS2m02s (115 warnings recorded). JNI copy hash matches,16KB LOAD alignment/JNI exports checked.
Android build-only support committed in helper8a66332; Windows source12a8dac artifacts preserved.
Android APK release PASS1164.2s;1.3.3/code2078 helper identity, no CAMERA, signature/alignment and
rebuilt-to-stripped-to-APK native hash chain verified. Side-by-side install/startup smoke PASS;
original1.3.0/code2075/update timestamp unchanged. Helper7a45b44 corresponding Android source ZIP
1330-entry/private gate PASS; APK/source hashes in outputs manifest. Test signer preserved privately;
fresh helper mic/notifications denied, require user handling. Paired physical acceptance pending.
Original package/data/signing preserved. Three access modes, Keystore storage and reconnect chat-memory
cleanup remain pending implementation; prior execution approval stands. No LAN code/parity changes.

2026-10-08 checkpoint supersedes older awaiting-start entries: user approved all SubnetDesk
features, including permanent updater shutdown explicitly. Buzzer and Windows incoming ring
are implemented in helper source; focused Flutter17/17 and first native Windows Rust release
pass. Immutable update policy blocks FFI/scheduler and legacy Windows CLI/installers; updater
controls removed. Final builds/packages/runtime acceptance pending; running1.3.1 is unchanged.
Three access modes and Android Keystore credential save are approved, not implemented yet.
Android side-by-side candidate approved; scoped SDK/NDK dependencies prepared without altering
original Android app/data or LAN signing key. LAN Messenger code/protocol/parity unchanged.

2026-10-08 user approved SubnetDesk buzzer execution and a side-by-side Android candidate.
Implementation started; not built/device accepted yet. Microphone permission explicitly
approved and granted for installed SubnetDesk (granted=true/AppOps foreground); original
phone connected successfully to Windows candidate during retest setup. Audible retest pending.
New three-access-mode request (saved password/temporary code/manual approval) is plan-only,
awaiting start in PLAN-SUBNETDESK-ACCESS-MODES.md. LAN Messenger code/parity unchanged.

2026-10-08 SubnetDesk chat buzzer requested; Android sender -> Windows receiver first-stage
plan in PLAN-SUBNETDESK-CHAT-BUZZER.md. No implementation/build; explicit start still required.
User prefers no persistent chat history; no message/buzz storage added. Phone ADB diagnosis
now confirms Android RECORD_AUDIO granted=false/AppOps ignore and matching capture-failure
log at10:01:23. Permission unchanged; audible voice retest pending. See
DIAGNOSIS-SUBNETDESK-VOICE-20261008.md. No supplied login credentials retained in project files.
LAN Messenger code/parity, helper binaries and Android signer/install remain unchanged.

2026-10-08 SubnetDesk1.3.1+76 incoming dock visibility accepted by user: "ok now this is good".
Live evidence: Android .51 Established to candidate PID4052/.12:21118; automatically launched
child PID12188 uses candidate --cm and has a native window handle. Old service Stopped/Auto.
Initial incoming panel visibility accepted; manual fold/drafts/unread, paired chat, audible
Voice, DPI/multiple sessions and installed-service/prelogin/reboot behavior remain unaccepted.
Android password-saving remains plan-only; LAN Messenger integration/code/parity unchanged.

2026-10-08 SubnetDesk Windows native runner repair executed with user approval. Production
argument helper old0/17 -> fixed17/17; CTest1/1; launch policy2/2; Flutter53/53; full Rust and
Flutter Windows release builds pass. Local candidate1.3.1+76 (CLI1.3.1/exit0) staged and started
as PID4052, owning .12:21118; old installed service remains Stopped/Auto/unmodified. --cm now
reaches Flutter CM initialization instead of immediate exit1; idle/no-client probe then closes.
Actual incoming dock/chat/fold acceptance pending phone reconnect. No LAN Messenger/Android
implementation, wire, signing or installed-release replacement. Binary and corresponding-source
archives complete (source2aa0dc7 plus pinned hbb_common/WindowInjection, private-material gate pass).

2026-10-08 SubnetDesk dock acceptance FAILED after verified backend handoff: Android .51 has
an Established session to candidate PID1896 on .12:21118, but no CM process/window survives.
Candidate logs Failed to connect to connection manager; manual --cm probe exits1.
Native runner trims the last non-whitespace character (--cm -> --c), breaking its instance
allowlist. Repair/version/native regression plan prepared; no application changes or rebuild
during diagnosis. See PLAN-SUBNETDESK-WINDOWS-RUNNER.md. Old service remains Stopped/Auto.

2026-10-08 SubnetDesk temporary backend handoff explicitly authorized and completed on
192.168.1.12: original service is Stopped with Automatic startup/path unchanged; old server,
headless CM and tray gone. Candidate PID1896 owns TCP21118; native main window exists.
User reconnect requested; visible incoming dock/chat/voice acceptance still pending.
Earlier attempts had no dock while old backend was active. No installed binary/version,
LAN Messenger code/protocol, Android implementation, signing or release change.

2026-10-08 separate SubnetDesk Windows helper candidate: full Rust/Flutter/auxiliary builds pass,
policy2/2 and Flutter53/53 pass; isolated-data native startup returns1.3.0/exit0. Graphical/paired
acceptance pending; old installed SubnetDesk service is still Running/Auto and was not replaced.
Backend handoff requires user direction before session testing. Android credential-saving addition
is plan-only. No LAN Messenger code/protocol/parity/signing/release changes.

2026-10-07 SubnetDesk remains a separate helper, not integrated into LAN Messenger. Authorized
Windows work adds a visible, bottom-right foldable session/chat dock in its v1.3.0 source;
helper Flutter suite 53/53 and launch-policy 2/2 pass, full native build/device acceptance pending.
Android remember-password request is planning only (encrypted, opt-in, fingerprint-bound, forget
action), awaiting explicit start. LAN Messenger implementations, protocol, parity and releases
are unchanged by this work. See the two PLAN-SUBNETDESK documents and platform status records.

2026-10-06 UI/polish pass across both platforms (source only, not released/packaged — see
`android/STATUS.md` and `windows/STATUS.md` for full per-platform detail): Android gained
call-screen fullscreen video and a Direct connections IP refresh (manual button + optional
3-minute auto-refresh, re-probing the stored address and, on failure, sweeping the local subnet
for the same verified certificate — no wire/frame change). Windows gained selection-gated
conversation action buttons (hidden, not just disabled, until a conversation is selected). Both
platforms moved from the WhatsApp-green palette to a shared navy-header/blue-accent palette with
flat, pill-shaped buttons. Each change compiled/built clean on its own platform; none of this was
packaged, released, or device-accepted.

2026-10-06 user-requested LAN Messenger3.0.0 packages produced: Windows self-contained
x64 Portable (.NET9.0.9 included, app-local native video DLL), Android multi-ABI code99 with
original signer. Remaining audio work saved in local8506520. Packaged native138/138,
WindowsCallUi11/11, isolated-data portable startup pass. User reports camera shutter was
closed and now open; bidirectional image retest/listening/stress remain pending. Packaging
does not waive these acceptance gates. No push. Outputs in D:/Projects AI/LAN-Messenger/outputs.

2026-10-06 paired video evidence: phone image visibly reaches Windows in Connected/Video;
Windows camera preview/phone remote image black, cause unresolved. Camera off button inversion
found and fixed, WindowsCallUi 11/11. Bidirectional usable video, audio listening and stress
acceptance still pending; all earlier full-readiness claims remain excluded.

2026-10-06 paired continuation supersedes the selection blocker below: phone Direct connections
now selects Lap and ultra with explicit user approval. Both devices Online; Android-originated
voice-only call accepted on Windows reached Connected and cleanly ended after about 39 seconds.
This is signaling/connection evidence, not audible-quality or paired-video acceptance.

2026-10-06 Windows video completion execution: real consent-gated default-camera capture and local
preview now exist alongside remote rendering. Native video SDP was corrected to the shared single-VP8
m-line/index0 contract; sender reuse, errors, frame bounds and lifetime/generation cleanup were
verified. Initial voice fallback and mid-call upgrade UI/coordinator wiring were completed.
Windows Release 0 errors; call/video359/359; ABI39/39; real native generated transport138/138;
Windows call UI9/9; local physical camera preview/reopen2/2. Shared corpora113+38 agree. Full regression
still encounters the recorded pre-existing group_membership capability failure; later suites are run
separately. Android SM-A075F upgraded safely to original-signer2.2.71/code98 dev candidate with unchanged
first-install time. Physical Windows↔Android image/audio/control acceptance remains pending because
the phone's Direct connections selection currently exposes ultra, not Windows Lap. No final Windows
release or video parity claim. See windows/video-calling/EVIDENCE-WVR-COMPLETION-20261006.md.

2026-10-06 Windows call v2 regression repair (source/test only, not a release): two real-device call
failures are fixed, both latent v2 bugs that only became reachable once the CALLCAPS probe started
succeeding and the v2 enabler put every call on protocolVersion 2. (1) The SDP validator required the
m-line transport to be exactly `UDP/TLS/RTP/SAVPF`, while SIPSorcery 10.0.17 — the Windows adapter —
emits `UDP/TLS/RTP/SAVP`; the refusal surfaced as `EndReason.MediaError` through a `catch` that
discarded the exception. Both ports now accept exactly `SAVP` and `SAVPF` and still refuse TCP and
near-miss tokens. (2) `CallSignaling.Accept` returned a null body, so the controller's
`accept.B!["media"]` threw after the session moved to `Connecting` and before any snapshot — an
incoming call could be neither answered nor ended; the builder now allocates the body, as Android's
`Frame` constructor always has, and a v1 ACCEPT is still byte-identical. Accept ordering now sends the
ACCEPT before the state change and before the ring watchdog is cancelled, and a failed send ends the
call instead of stranding it; media failures record their cause instead of discarding it, visible as
a new `cause=` field and an `event=accept-failed` record in `call-diagnostics.log`. Wire change:
deliberate and paired — both SDP validators now accept two transport profiles instead of one, which is
a relaxation rather than a new frame type, and the shared corpus proves Android and Windows reach
identical verdicts on 113 records. Verification: Windows Release 0 errors; call/video 338/338 (was
324); shared frame corpus 113 records and capability corpus 38 records agree three-way; WindowsUi PASS;
`tests/run.ps1` PASS except `tests/group_membership.py`, which fails identically in a clean worktree at
HEAD `902e92d` and is therefore pre-existing and unrelated. The accept-path reordering has no automated
test — reaching it needs two paired live engines — so physical acceptance is still required on two
devices and no claim of working calls is made. Android changed only in the mirrored validator clause
and its fake's transport string. No release, version bump, commit or push. Detail and the full device
checklist: `windows/video-calling/TASK-CONTRACT-CALL-V2-FIX.md`.

2026-10-05 Windows receive-only video checkpoint (source/test build only): enabled the native
adapter behind ABI 1.1, added a VP8 receive-only m-line before offer, completed local SDP and ICE
handling, and added decoded remote-frame callback/rendering. Intended usable direction is Android
camera -> Windows; Windows webcam capture remains honestly disabled and probe/ringing remain
hardware-free. This also unblocks the fresh-grant caller-only recipient-control bar during a real
v2 call. Native bridge 39/39, call/video 324/324, Release build 0 errors (one pre-existing warning).
Updated Windows app launched, but no Android ADB endpoint was connected; physical image/control
acceptance remains pending. No release, Android/wire change, commit or push.
The Windows call shell was also unified so v1 fallback uses the new larger arranged layout and
explicitly labels video unavailable, rather than silently displaying the historical compact form.

2026-10-05 Windows recipient-control UI (source only): retained `Permissions...` and added a
separate ordered call-window bar for recipient Speaker, Camera on/off and Front/Rear. It is caller-
only, Connected-only, requires a fresh certificate-bound Slave grant refreshed every five seconds,
rechecks at click time and hides immediately after a failed refresh. Controller authorization was
corrected from the local Masters mask to the remote Slave-direction mask. Camera additionally
requires live video. Honest limitation: Windows still negotiates v1 voice because production video
is disabled, while `REMOTE_*` is v2-only; therefore the new controls intentionally remain hidden in
the current runtime until Windows video is enabled. Release build succeeds with 0 errors and one
pre-existing warning; focused call/video harness 324/324. Android/wire unchanged; no release/commit/push.

2026-10-05 Android final release 2.2.70/code97: the user accepted the installed 2.2.69 candidate
as stable and authorized final all-ABI packaging without a functional camera change. Final APK:
`D:/Projects AI/LAN-Messenger/outputs/LanMessenger-2.2.70.apk`, 23,184,456 bytes, SHA-256
`c405937d61d6a398492210b33d4774788777cfd43ce7d767841e3d7a32783a88`; original signer
continuity verified against 2.2.69, v2/v3, one signer. Focused release checks pass: call 440/0,
permission 40/0, recipient visibility 28/0, direct 34/0 and all video-contract suites. Known
limitation: a trusted Slave cannot start a new camera capture when its phone is already locked;
camera started during an unlocked call continues after locking. Exact 2.2.70 was packaged but not
reinstalled; physical stability acceptance carries from the identical 2.2.69 candidate. Windows
and wire unchanged; no push.

2026-10-05 Windows Masters/Slave permission UI (source only, not a release): Windows now has a
`Permissions...` entry. Masters shows certificate-bound local grants and lets the user edit/revoke
them through the existing trusted-call editor. Slave is read-only and shows verified session-only
`CALLGRANTS/1` answers with current, stale/offline and unknown states, refreshing online verified
peers automatically or on demand. Displayed remote status is informational and never authorization;
certificate mismatch/revocation removes it. This brings the directional list semantics into the
Windows source without changing Android or the wire protocol. Windows Release build: 0 errors,
0 warnings; focused call/video harness: 317/317. Native-window visual/device
acceptance remains pending because the UI-control session could not enumerate Windows app windows.
No package/release/commit/push.

2026-10-05 Windows-only Android-to-PC audio regression repair (source only, not a release):
uncommitted Windows changes had selected 8 kHz PCMU while the winmm path remained 16 kHz and
had reduced PCM frames from 640 bytes/20 ms to 320 bytes, matching the reported distorted,
choppy Android-to-Windows audio. Restored G722-first negotiation and the 640-byte 16 kHz/20 ms
contract. User listening then isolated continuing Lap/Windows-microphone gaps: Windows supplied
320 PCM samples as 320 RTP timestamp units although G722's RTP clock is 8 kHz, making each 20 ms
packet advertise 40 ms. The corrected mapping is 320 PCM samples => 160 RTP units; a focused
reflection check passes for G722 and the unchanged PCMU mapping. Also repaired an adjacent
malformed call-view event binding. Windows Release build passes with 0 errors (one pre-existing
warning). Android and wire are unchanged. Post-clock-fix audible physical acceptance remains
pending. No package, release, commit or push.

2026-10-05 follow-up listening: the corrected G722 RTP clock made Windows-microphone audio
"much better" and removed the severe cutting, but laptop capture remained low/not fully clear.
After fixed-gain trials remained slightly low, Windows source now uses bounded adaptive microphone
gain: RMS target 5000 for meaningful speech, 1x..12x limit, slow rise/fast fall, silence gate at
RMS 100 and 16-bit saturation. Optional diagnostics record timing/levels only; the captured run
showed stable 20 ms pacing and very low raw laptop input (RMS 58.8, peak 2267). Focused RTP/gain/
limiter checks and Release build pass. This does not claim noise suppression/AEC, and adaptive-gain
device listening remains pending. Android/wire unchanged; no package/release/commit/push.

2026-10-05 Windows-only native bridge repair: missing codec dependencies causing startup
AV and asynchronous empty audio SDP corrected. Native ABI 39/39, hardware-free readiness
24/24, audio offer/answer/teardown cycles 20/20; Release build 0 errors. No Android/protocol
change or parity claim. WVC-06/T02 Partial, WVC-08 blocked, production video disabled.
Full tests/run.ps1 exit 0; call-video 317/0. No push/release.
[Evidence and remaining gates](windows/video-calling/BRIDGE-CRASH-REPAIR.md).

2026-10-04 Windows video-call implementation pass (source only, **not a release**): the
managed v2 coordination layer is now implemented in Windows source and is
wire-compatible with Android's existing production video implementation — strict v2
parser and builders, `CALLCAPS`/`CALLGRANTS` engine responders, capability probe,
consent/actions/coordinator state machine, two-stage frame admission, v1-preserving
`CallController` integration, a `CallView` video stage with a clamped draggable preview,
all four trusted-call grant bits, and `PlatformTarget=x64`. Automated: Release build
0 errors, full `tests/run.ps1` exit 0, `--call-video-check` 317/0, and the shared corpora
agree across both platforms (107 frame records, 38 capability records, each also
matching a hand-authored expectation). **Parity is still not claimed.** There is no
production native video adapter, so **this build advertises voice only** and negotiates
v1: `PeerEngine.CallVideoSupport` defaults to false and `CallController.VideoEnabled`'s
getter is `videoEnabled && VideoMediaFactory != null`, so no assignment can make this
build claim VP8 without a backend — a peer probes, gets no CAPS reply, and offers voice
from the start instead of committing to a video call that could never produce a
picture. Ten
capability-honesty checks pin this, and were confirmed to fail against the earlier
`true`-by-default wiring. Section B (the native voice replacement) was deliberately not
started and voice stays on the proven SIPSorcery + G722 path; and there was no packaging,
no webcam, no DPI or renderer measurement and no two-device call. Windows `<Version>` is
still 2.2.42 and the shipped Windows release still contains none of this. Android code
and wire are unchanged by this pass. See
[Windows video calling plan](windows/video-calling/PLAN-WINDOWS-VIDEO-CALLING.md).

2026-10-04 Android locked/background calls: 2.2.69/code96 original-key ARM64 test
candidate installed on both phones. Trusted video acceptance no longer depends on
camera startup; notification action identity/threading/FGS presentation and stale
ring cleanup corrected; already-prepared camera continues across Activity pause.
Call440/0, permission40/0, recipient28/0, direct34/0, video-contract and lifecycle
guards pass. Actual USB automatic acceptance/background call observed. Full locked
notification acceptance and NEW locked-camera startup remain unverified/pending;
2.2.68 failed candidate superseded. Windows and wire unchanged; Wi-Fi fault unresolved.
See [Android locked calls](PLAN-ANDROID-LOCKED-CALLS.md).

2026-10-04 Windows planning review: rebuilt the
[Windows video-call continuation plan](windows/video-calling/PLAN-WINDOWS-VIDEO-CALLING.md)
against current source and retained evidence. Native separate-PC VP8/G722
feasibility passed; Windows production is still voice-only 2.2.42. Production
integration, real webcam/UI/lifecycle, grant-gated recipient controls and packaged
interoperability are pending. Android production video exists in current candidates;
no parity, Wi-Fi repair or new physical acceptance is claimed. Documentation only.

2026-10-04 Android recipient-control visibility checkpoint: recipient camera and
speaker controls appear only with the respective fresh grant from that device
to the caller (Slave direction). Unknown, failed, revoked and expired confirmation
hides controls; recipient-side enforcement unchanged. Signed ARM64 Android
2.2.67/code94 test candidate upgraded on both phones, including USB SM-A075F.
Permission40/0, visibility28/0, call422/0 and direct34/0 checks pass. Physical
call-screen acceptance pending; Wi-Fi fault unresolved. Windows/wire unchanged.
See [recipient-control plan](PLAN-ANDROID-RECIPIENT-CONTROL-VISIBILITY.md).

2026-10-04 Android feature checkpoint: optional Direct connections now restricts
application networking to selected verified identities and explicit IPv4 addresses,
with discovery disabled, encrypted saved selection, socket/call-candidate guards
and other contacts offline/queued. Android2.2.66/code93 ARM64 original-key test
candidate installed over existing data on both phones (SM-A075F over USB).
Direct34/0, call422/0, pacing28/0, permission36/0 and video-contract/lifecycle
checks pass. Device UI/native media and Wi-Fi stability acceptance remain pending;
the known SM-A075F disconnect fault is not claimed repaired. Windows has no new
direct-mode UI; LM4 unchanged and physical Windows pairing in this mode pending.
See [Android direct-connections plan](PLAN-ANDROID-DIRECT-CONNECTIONS.md).

Release decision 2026-10-03: user stopped investigation and requested Android
2.2.65/code92 final packaging, commit and push. Existing signer; all supported
ABIs. Known issue: SM-A075F Wi-Fi disconnections remain unresolved and physical
stability acceptance failed. This is a user-authorized release, not a verified
Wi-Fi repair. Windows remains unchanged; no new wire or parity change.


Wi-Fi investigation checkpoint 2026-10-03: Android2.2.64/code91 full-function
diagnostic candidate installed on both phones with original signer/data retained.
SM-A075F still loses Wi-Fi association; SM-S908E does not show this issue.
Multicast/delivery isolation and pacing have NOT confirmed a repair. CallCheck
422/0 and pacing28/0 pass, but physical stability acceptance failed. Release held;
Windows unchanged and no wire/parity change. See Android status and Wi-Fi plan.

Current checkpoint 2026-10-03: Android 2.2.57/code84 ARM64 signed test candidate
is installed on SM-A075F and SM-S908E with original signer and unchanged first-install
times. Android has Masters (devices I granted access to) and Slave (devices granting
me access) menu lists, backed by optional verified TLS CALLGRANTS/1 queries.
Two-phone list direction, partial reverse grant and automatic revoke removal passed;
test grant was removed afterward. Permission TLS checks 36/0, CallCheck 422/0 and
all video-contract suites pass. Remote status is informational, session-only and
timestamped; offline/legacy status is last-known/unknown, never authorization.
Android source also includes caller-only recipient camera on/off/front/rear and
speaker controls, trusted initial video acceptance and video detach cleanup fixes.
Earlier physical video streaming succeeded, but latest complete call-control
acceptance remains pending following recipient Wi-Fi/signaling loss. Windows
unchanged: voice-only, no menu/query implementation or production video parity.
Actual new-query Windows interoperability not physically repeated; parser review
and simulated-legacy TLS fallback passed. This is not a final release.
Older checkpoints below are historical and superseded where they conflict.

Trusted-call/icon source checkpoint 2026-10-03: the user-supplied artwork is now
the Android adaptive/legacy launcher icon and Windows executable/window/tray icon.
Both platforms persist certificate-bound per-contact trusted-call scopes and expose
an explicit **Trusted call access** control; the implemented scope is voice
auto-answer only. Revocation, remote forget, contact deletion and delete-all clear
the grant. Android 2.2.45/code72 ARM64 signed test candidate built with the original
certificate (`LanMessenger-2.2.45-trusted-dev.apk`, SHA-256
`e801f62792e3916900cf27c61da880b8842596541a0bb82a5595d12cdd8bb07a`).
CallCheck 422/0 and Windows Release build/publish passed. Android 2.2.46/code73
adds certificate-bound trusted video auto-accept and remote speaker routing; its
APK build/signature checks pass and a physical camera source initialized on an
SM-S908E, but the complete two-phone call has not yet been repeated and remote
front/rear camera switching remains pending. This is not a release or
physical-device acceptance. Remote speaker and camera control, video auto-answer,
and Windows production video remain pending; there is no new wire command yet.
See [trusted-call/icon plan](PLAN-TRUSTED-CALL-ACCESS-AND-APP-ICON.md).

Latest Android cleanup-fix test candidate is 2.2.44/code71 (ARM64), installed over
2.2.43 with original signer and unchanged first-install time. Reproduced/fixed
receiver video-track double disposal; three native adapter lifetimes and next
voice-only setup/cleanup pass. Packaged two-phone video remains pending; Windows
2.2.42 remains voice-only. This changes no wire contract or achieved parity.
See android/video-calling/CLEANUP-FIX-HANDOFF.md. Older snapshots below are historical.

Latest installed Android TEST CANDIDATE is2.2.43/code70, arm64, original signer;
the earlier stable pair in the release table below remains2.2.42. Candidate
startup/data-visible retention and separate physical camera adapter checks pass.
Connected packaged UI/video and Windows pairing remain unaccepted; no final
cross-platform video parity claim. See Android A3-A4 candidate handoff.

In-progress Android candidate 2.2.43/code70: video coordination, controls,
renderers and lifecycle are in source, not yet packaged-device accepted.
Windows production video/R05 remain pending; Android-to-old-Windows calls remain
voice-only. No new release/parity claim. See Android A3-A4 candidate handoff.

Android A07 source checkpoint: authenticated capability probe and call/channel/
replay boundaries added; video advertising remains disabled pending full v2
orchestration. Real TLS/fake-media checks passed; no physical production video or
release compatibility/parity change. Latest full regression reached Windows UI
and failed occupied-port reservation; current-source peer/group interoperability
checks passed separately. [A07 handoff](android/video-calling/A07-SIGNALING-HANDOFF.md).

Latest Android A06 source adds the separate secured VP8 adapter and explicitly
gated camera operations. It is not yet wired to production signaling/UI and has
no physical-camera acceptance or signed release. JVM adapter boundaries 41/0;
compatibility/parity claims remain unchanged. See
[A06 media handoff](android/video-calling/A06-MEDIA-HANDOFF.md).

Android video source checkpoint 2026-10-03: consent policy/commands and service
EGL/media interface foundations implemented. Java/DEX build, call checks 408/0
and explicit video foundations 289/0 passed; full regression stopped on disk
exhaustion. Actual production video media/controller/UI and signed candidate are
not complete. No release compatibility/parity change. See
[Android phase handoff](android/video-calling/A2-RESOURCE-HANDOFF.md).

Video feasibility update 2026-10-03: test-only Windows native/physical Android
generated VP8 pairing passed both directions with G722 and isolated video failure
continuity. Neither production release has video; compatibility/parity and
current 2.2.42 release claims are unchanged. Details:
[paired feasibility](windows/video-calling/PAIRED-FEASIBILITY.md).

Reviewed 2026-10-03. Current releases are **Windows 2.2.42** and **Android 2.2.42** (versionCode 69) — numbered to match by explicit user request, not because the platforms share a version scheme; releases remain independent and this is the first time the two numbers have ever lined up. See the feature comparison below for the actual per-feature state.

## Working arrangement

G1–G3 offline product controls are implemented in source and included in the 2.1.1 Android APK, but not in the Windows 2.1.0 or prior Android 2.1.0 release packages. Windows toolbar/tray and Android people-menu/notification controls share their respective engine transitions. A separate persisted default-Online request is distinct from actual state (bind failures remain Offline and can be retried). Go Offline enforces a strict no-LAN boundary while retaining local history, contacts, groups, cached attachments, partial transfers and queued direct/group sends; in-flight transfers interrupt and resume on reconnection. Remote presence ages out after approximately 12 seconds. Android uses one service-owned engine: actual Offline is bound-only/non-foreground while the Activity is bound, and engine-load/network-bind failures clear the started-service lifetime so it may stop after unbind; foreground and multicast lock are held only while networking. Its connection preference does not change people-list filters. LM4 protocol and compatibility are unchanged. Historical source-based Android physical-device/two-device LAN checks passed for both transfer directions and ADB service cleanup; these were not performed on the packaged 2.1.1 APK. Device acceptance of that APK remains pending.

- One repository at `D:/LAN-Messenger/source` and one shared development branch, currently `master`.
- [Windows status](windows/STATUS.md), [Android status](android/STATUS.md), and this comparison are the current platform records. `HANDOFF.md` is historical context.
- Releases and build/test output live in `D:/Projects AI/LAN-Messenger/outputs`. Do not duplicate the source tree.
- Label new work Windows, Android, or Both. Update the affected status and this comparison when behavior or compatibility changes.
- A platform UI change does not force a release on the other platform. A shared protocol change needs review and interoperability tests on both.
- Separate implemented behavior, automated verification, and acceptance on a real device.
- For new requests, plan first. Do not implement or build a release until the user explicitly asks to start.

## Current releases

| Platform | Release | Latest change | Verification |
|---|---|---|---|
| Windows | 2.2.42 (current; numbered to match Android by explicit request) | Real-device bugfix pass, same day, from the user's first actual manual use of the packaged build: (1) clicking "Call" froze the whole app ("Not Responding") because the Call button's click handler ran `CallController.StartCall` directly on the UI thread, which blocks on a synchronous TCP+TLS connect inside its transport factory — fixed by moving the call onto a background thread; (2) no ringtone at all for an incoming or outgoing call — first fix attempt (a repeating `SystemSounds.Exclamation` cue, the same mechanism used for message notifications) **did not work in practice**: the user confirmed it was still silent on real hardware despite a sound file being assigned to that event in the registry. Replaced with a new `CallRingtone.cs` that synthesizes a real two-tone ring and plays it directly through `CallAudioPlayback`, the same winmm output path real call audio already uses, instead of depending on any OS sound-event mechanism. Neither automated tests nor the `windriver` console-driver call test could have caught either original bug (the driver calls `CallController` directly, bypassing the WinForms UI entirely), and the ringtone fix itself has no automated coverage either (no WinForms UI test exists for calls) — a clean build is the only automated signal for it. See `windows/STATUS.md`'s 2026-10-03 bugfix entry for the full account. Plus everything below: first Windows release to package real voice calls (`CallController`/`CallProtocol`/`CallSignaling`/`WebRtcCallMedia`, SIPSorcery+G722), **verified by a real two-device LAN call against a physical Android phone, both directions** (Windows→Android 33.5s, Android→Windows 15.4s) confirming G722/SDP negotiation converges with Android's libwebrtc; one real bug found and fixed by that test (`SecureChannel`'s 6-second handshake timeout bleeding into the long-lived call-signaling stream, fixed with `UseLongLivedTimeouts()`); plus everything from 2.2.0 (Voice Messages Phase 2) | `dotnet build -c Release` (0 errors, one pre-existing benign warning) and `dotnet publish` succeeded; full `tests/run.ps1` suite passed clean (exit 0) against the intermediate (bug-1-fixed) build; the final ringtone-replacement build was only build-verified, not re-run through the full suite (no test covers this code). Republished (same version, no bump — this corrects a just-shipped release) as `output/LanMessenger-Windows-2.2.42.zip` (7,210,458 bytes, SHA-256 `a3975ac0acff78a3c59dbd64a6c6985f25a70f2307155e2fd7a1cdffff6f0d87`; manifest: `output/SHA256SUMS-Windows-2.2.42.txt`). **All fixes confirmed by the user on real hardware** ("yes both fixed, ringing works now"); `CallView.cs`'s UI still does not visually match Android's reference call-screen design |
| Android | 2.2.42, versionCode 69 (current; see `android/STATUS.md` for the full 2.2.7-2.2.42 history: voice calls, call-screen redesign, media-preview thumbnails, compose-row icons with camera/gallery video support, a 2026-10-02 crash fix for `RECORD_AUDIO` not being granted when the foreground service starts, and Messenger-style call-history entries in chat) | Same-day fifth pass on voice-message replay, after three straight attempts at reusing the same drained `AudioTrack` all failed on the user's device: `VoicePlayer` now exposes `isFinished()`, and `togglePlayback` routes a finished player through the same "build a brand-new player" path used for a different message, instead of trying to resume the old `AudioTrack` in place — this is exactly what leaving and re-entering the conversation already did reliably. Otherwise identical to 2.2.5/2.2.4/2.2.3: WhatsApp-style icon buttons (▶/⏸/⏹/🎤), draggable seek bar, sender's own sent voice message renders as a proper player. Plus everything from 2.2.2/2.2.1/2.2.0/2.1.1: Voice Messages Phase 1 (A01-A11, in source — see the Feature comparison below; platform-local only, interoperability not yet verified), Offline controls G1-G3, 2.1.0 ownership transfer, 2.0.1 carryover | Locally built and signed APK (`output/LanMessenger-2.2.6.apk`, 131,415 bytes, SHA-256 `72c29da9…`; manifest: `output/SHA256SUMS-Android-2.2.6.txt`). Original-key signer continuity confirmed directly via `keytool -printcert` (byte-identical certificate SHA-256 to 2.2.5/2.2.4/2.2.3/2.2.2/2.2.1/2.2.0/2.1.1) and `apksigner verify` (v2/v3, one signer). Built by running `android/build.ps1`'s exact pipeline manually (its own pre-existing, unrelated stderr-abort issue is noted in `android/STATUS.md`); every tool, path and signing input was still the project's own. Real-toolchain `javac`/`d8` compile clean; still awaiting device re-testing on the same phone that surfaced this. |

Windows 2.2.42 interoperates with Android 2.2.42, and both remain wire-compatible with the 2.0.x pair for any group that has never had its membership changed and never had its ownership transferred — see below. New direct-to-destination manual downloads require at least 0.8.7 on both peers; platform releases are independent and do not imply feature parity. Voice calls now have a packaged release on both platforms, **and interoperability between them is verified** by a real two-device LAN call in both directions (see the release table above) — unlike Voice Messages below, which still has no actual cross-platform send/receive test run. The sender-sees-own-voice-as-player, drag-seek-bar, and icon-button UX changes in Android 2.2.2 through 2.2.6 are Android-only; the Windows 2.2.0+ source still deliberately does the opposite on the first two points (see `android/STATUS.md`'s 2.2.2 entry) and has not been asked for parity yet. Voice Messages (the separate, older text/audio-clip feature, not voice calls) has a packaged release on both platforms (Windows 2.2.0+, Android 2.2.0+), but **interoperability between them is not yet verified** — that's Phase 3 of the shared Voice Messages plan, not yet started; both sides use the same marker filename and WAV format by design, but no actual cross-platform voice-message send/receive test has been run.

2.0.0 shipped group membership no longer fixed after creation: `Members` is now a live roster that shrinks when someone leaves and grows when the owner adds someone, propagated to every active member as a versioned snapshot (new `MEMBERSUPDATE` frame) so a device that's been offline through several changes catches up in one step rather than replaying each one. Any growth (a direct add or Re-invite) requires a **fresh, live capability check** of everyone who'd be in the group afterward — a past success is never trusted as durable, since the same device could have been downgraded or restored from a backup since. A group that's never been mutated stays on the exact old wire shape, so an unrelated, not-yet-updated device is genuinely unaffected; only a group that has actually changed requires every device in it to be current. Already-saved groups migrate once, automatically, from the old shape where a departed member sat in the member list and a separate flag at the same time. See [PLAN-GROUP-MEMBERSHIP.md](PLAN-GROUP-MEMBERSHIP.md) for the full design.

2.0.0 also briefly shipped a join-request feature (any verified contact of a group's owner could ask to join, with an owner accept/ignore queue). **That feature was removed** by explicit request in 2.0.1 — the wire frames, storage rows, engine methods and UI it added are all gone from both platforms; the mutable-membership foundation above is unaffected and remains fully in place. A device still running the exact 2.0.0 build that shipped join-requests will simply never get a response to a `JOINREQUEST` frame it sends (same tolerance as any other frame an older/newer build doesn't understand) — group messaging, add, and re-invite are unaffected. Two further, unrelated UI changes landed alongside the removal: "Delete conversation" is labeled "Leave group" when the target is a group (it was always actually a leave, never a real delete, and the old wording incorrectly implied verification was revoked), now reachable both from the conversation list and from inside an open group chat; and Android gained a "Hide groups" side-menu toggle, mirroring the existing "Show offline users" toggle.

**2.1.0**: group ownership can now be handed off. Previously the owner was fixed forever and the UI didn't actually stop them from leaving their own group — doing so silently orphaned it for everyone else (nobody was ever told, and since only the owner could change membership, the roster was permanently frozen). Now, "Leave group" for the owner of a non-empty group shows a "Choose a new admin" picker instead of the normal confirmation; picking someone calls the new `TransferOwnership`, which requires a fresh, live capability check (`CAPS>=2`) of *every* current active member — refusing outright, nothing changed, if anyone can't support it or hasn't finished onboarding yet. The owner's own departure is deferred (shown as "Leaving — waiting for members to catch up", composer disabled) until every other member has actually caught up to the handoff, not just the incoming owner — the old owner stays the sole delivery/leave-acceptance authority for that one change in the meantime, via a durable `pendingOwnershipHandoff` record that survives an app restart. This mirrors the existing versioned-snapshot convergence guarantee rather than inventing new trust machinery; see [PLAN-GROUP-OWNERSHIP-TRANSFER.md](PLAN-GROUP-OWNERSHIP-TRANSFER.md) for why a simpler "wait for just the new owner" design (an earlier draft) doesn't work, and for the accepted limitation that remains (a member who never comes back online blocks the departure indefinitely — a signed, relayable handoff proof would remove this, but is a separate future enhancement, not built speculatively). A group that's never had an ownership transfer is completely unaffected for old builds; only a group that's actually used this feature requires every device in it to be current, same shape as the existing membership-mutation compatibility split. An owner-only group still leaves with a plain, immediate local delete — nothing to hand off.

## Feature comparison

| Feature | Windows | Android |
|---|---|---|
| Discovery, verification, queued messages, delivery/read state | Implemented | Implemented |
| Groups, avatars, unread count | Implemented | Implemented |
| Clear chat locally while retaining contact/group and user-saved file | Implemented | Implemented |
| Delete conversation: forgets a contact (revokes verification, removes peer record); labeled "Leave group" for a group (always just a leave, never a real delete) | Implemented; right-click a conversation row | Implemented; long-press a conversation row |
| Delete app data: wipes every conversation/contact/group/attachment, keeps identity/name/avatar | Implemented; toolbar button | Implemented; side-menu item, also resets daily upload usage |
| Forgetting a contact also notifies them: their verification of you is auto-revoked, with an on-device notice | Implemented | Implemented |
| Leaving a group lets the owner see who departed and re-invite them back into the same group | Implemented; "Re-invite" in Members dialog | Implemented; "Re-invite" in Members dialog |
| Group membership can change after creation (not just re-invite): live roster, versioned propagation, migration of old-shape saved groups, a live capability check before any growth | Implemented | Implemented |
| Group ownership can be handed off; the owner must do so before leaving a non-empty group (owner-only groups still leave with a plain local delete) | Implemented | Implemented (not yet device-verified) |
| Blue online / gray offline presence | Implemented | Implemented |
| Go Online/Go Offline control (strict no-LAN Offline; local history, queued direct/group sends and resumable transfer partials retained; persisted default-Online request separate from actual state/bind failure) | Implemented in source, not in Windows 2.1.0 package; toolbar and tray share transition and show Retry online after bind failure; Refresh/Add by IP disabled Offline; Close hides to tray, Exit terminates | Included in Android 2.1.1 APK, device acceptance pending; people menu and notification share one service-owned engine; Refresh/Add by IP disabled Offline, verification explains Online requirement; Offline bound-only/non-foreground while Activity bound; foreground/multicast only during networking; `START_NOT_STICKY` avoids OS-driven restart |
| "Messages only" presence mode: stay Online (messages/presence as normal) while auto-declining non-trusted incoming voice/video calls with no ring; a trusted-call-grant contact is an exception and still rings through; the caller sees a distinct "Messages only" reason instead of generic "Declined" | Implemented, released as 3.0.9, device-confirmed (2026-10-08); chosen from the existing Offline control's click chooser (`ConnectionModePrompt.cs`); backend (`CallSettings.AllowIncomingCalls`) pre-existed, this adds the UI, the trusted exception, and the caller-visible wire reason; user's own two-device retest confirms the trusted exception rings through | Implemented, released as 3.0.9/code107, device-confirmed (2026-10-08); same chooser from the people-menu connection button (`PeopleListView.showConnectionModePrompt`), superseding the old standalone "Allow incoming calls" switch; real-device retest found and fixed a second, independent admission gate inside `acceptInternal` that ignored the trusted exception (see `android/STATUS.md`); user's own retest after the fix confirms a trusted contact now rings through |
| People-screen side menu | Not implemented | Implemented on Android; Profile and About live in it |
| Hide offline direct peers in the people list | Not implemented | Implemented on Android as an Android-local persisted `Show offline users` flag, default off; a people-list display filter for direct-peer rows only; it does not change engine state, routing or the wire, and deep links and open chats bypass the list rather than being filtered |
| Hide all group rows in the people list | Not implemented | Implemented on Android as a separate Android-local persisted `Hide groups` flag, default off, mirroring the offline-peer filter exactly (display-only, engine/wire unaffected, deep links and open chats bypass it) |
| Attachment draft followed by explicit Send | Implemented | Implemented |
| Automatic inline ordinary photos | Implemented within preview/codec limits | Implemented within preview/codec limits |
| Ordinary attachments up to 1 GiB; Fast offers up to 1 TiB | Implemented | Implemented |
| Manual Download asks destination, writes one receiver copy, Open launches it | Implemented | Implemented; destination provider must support seeking |
| Fast payload plaintext with authenticated TLS control | Implemented | Implemented |
| Manual download resume at 256 KiB boundaries | Implemented | Implemented |
| Background operation | Tray process until Exit | Foreground service subject to OS/battery limits |
| Built-in camera capture | Not implemented | Implemented |
| Initial show newest 10 messages, load 20 older on upward scroll | Implemented (paged, per-conversation view state) | Implemented at UI level |
| Attachment-thumbnail cache across chat changes | Implemented; 16 MiB reference-counted LRU, skips non-image files | 16 MiB Activity LRU cache |
| Retain unchanged cards on status updates | Implemented | Visible cards are rebuilt when the view signature changes |
| Keep complete UI trees for multiple active chats | Not implemented | Not implemented |
| Daily aggregate upload tiers: unlimited below 2 GiB, then 30/20/10 MiB/s at 2/5/10 GiB | Not implemented by earlier Android-only scope | Implemented |
| Comprehensive anti-flood policy | Not implemented beyond basic connection/transfer limits | Not implemented beyond basic limits and daily upload policy |
| Voice messages: record, send, receive and play short voice clips (reuses the existing encrypted Normal attachment store; no new wire frame) | Implemented in source (Phase 2, W01-W11, WT01-WT06 all written; WT04's exact admission-ordering edge case untested) | Implemented in source (Phase 1, A01-A11, AT01/AT02/AT06; AT04 partial, same untested edge case as Windows; AT03/AT05 not attempted, no confirmed audio device in this environment) |
| Photo/video attachments: Messenger-style single-thumbnail rendering (no filename/size line or buttons once a preview exists), fullscreen view with a single download control, video gets a first-frame thumbnail + play-disc with single-tap inline playback and double-tap fullscreen | Not implemented (Windows still shows the ordinary generic file card plus thumbnail, no video preview) | Implemented and device-verified two-device, both directions (see `android/STATUS.md`'s 2026-10-02 entry); Android-only, UI-only, no wire/storage change |
| Compose row: Messenger-style icons (+/camera/gallery/mic/send), camera icon offers Photo or Video capture, gallery icon picker accepts photo or video | Not implemented (Windows compose row is unchanged text-labeled controls, photo capture/picker only) | Implemented and device-verified (see `android/STATUS.md`'s 2026-10-02 "Compose row" entry); Android-only, no wire/storage change |
| Voice calls (real-time audio, WebRTC-based) | Implemented in source (`CallController`/`CallProtocol`/`CallSignaling`/`WebRtcCallMedia` etc., SIPSorcery+G722); **verified working cross-platform by a real two-device LAN call, both directions** (see `windows/STATUS.md`'s 2026-10-03 entry); not yet in a packaged release; `CallView.cs` UI does not yet match Android's reference design | Implemented and shipped (release 2.2.42); same cross-platform call test confirms wire/codec interop with Windows |
| Call history entries inline in chat, Messenger-style ("You called X", "X called you · duration", "Missed call") | Implemented (`CallLogMarker.cs`/`PeerEngine.AppendCallLog`), device-verified in the same cross-platform call test | Implemented and device-verified, both sides, real multi-call test (see `android/STATUS.md`'s 2026-10-02 "Call history entries" entry); purely local per-device annotation, no wire/protocol change |

Automatic ordinary images are the exception to destination selection and use an app-private cache. Fast image offers remain manual.

Offline automation (not device acceptance): Android SDK source compilation and full `tests/run.ps1` (including Windows native UI and cross-platform `tests/offline_lifecycle.py`) passed with SDK 9 MSBuild and in-workspace test output. The loopback runner checks accepted idle socket closure, Offline gating, delayed avatar/group work, interrupted Fast/ordinary/cache transfers, partial stability, integrity and duplicate-free retry. One earlier full-suite 16-member capability stress failure passed on isolated rerun and final full rerun. A 2.1.1 APK has since been built, signed and independently verified (see Current releases above). Windows source-only Offline controls have no Windows 2.1.0 package acceptance; Android 2.1.1 APK device/emulator acceptance is **Pending-Unavailable**. Historical Android source-based two-device Offline checks passed but do not constitute 2.1.1 APK acceptance; remote peers age out after approximately 12 seconds, not instantaneously.

Voice messages (in source on both platforms, not released): record/send/receive/play short voice
clips per `plan-v003` — see [windows/STATUS.md](windows/STATUS.md) and
[android/STATUS.md](android/STATUS.md) for the full write-ups. Both platforms' implementation
tasks (W01-W11 / A01-A11) are code-complete and pass their full local regression suites with
zero regressions; both used real compile/build verification throughout, not blind ports. A real
duplicate-Send bug in the draft registry's crash-boundary reconciliation was found during the
Android verification pass and fixed on **both** platforms in the same session (see either
status file's A05/W02 entry). Remaining on both: the scheduler's exact 3-consecutive-voice-then-
1-image admission-ordering (WT04/AT04's untested edge case, deliberately not forced black-box
against real async timing), device-lifecycle interaction tests needing real/simulated audio
hardware (Windows got WT03/WT05 coverage because its sandboxed environment happened to expose a
real `waveIn`/`waveOut` device; no Android equivalent has been confirmed here), and manual
two-device acceptance on physical hardware. **Platform-local only; interoperability between the
Windows and Android implementations has not yet been verified** (Phase 3 of the plan, not yet
started) — this row will be revised once both platform exit gates and the integration phase
complete.

## Performance and compatibility limits

Message records are resident in each engine's memory. Windows 0.8.9 renders only the newest 10 messages and pages backward, but `PeerEngine.Messages` still scans engine-held records; it is not a disk query for only 10 records. Measured before/after (tests/MeasureWindows, loopback): the 112-message chat opened in 8 ms on 0.8.8 and 2 ms on 0.8.9, so scanning was never the dominant cost and no engine recent-message index was added (plan W07). There is no fully implemented "ask only for new records" path across all UI/storage flows.

The automatic-photo legacy paths differ: Android has encrypted FETCHSTREAM with 256 KiB resume, while Windows uses FETCH with 100 MiB cached segments. The new manual FETCHDIRECT path works on both.

## Proposed work, not implemented

1. Confirm the Windows 0.8.10 rendering, paging, and repaint behavior on the affected PC/DPI setup; check large-chat opening and throughput on real LAN hardware.
2. Add a Windows engine recent-message index only if real-device measurements later show message scanning dominating open time (deferred by the finished pagination plan with recorded evidence).
3. Measure and consider retention/update of active chat UI on both platforms (Windows now caches up to 3 recent chats' cards; Android still rebuilds visible cards on signature changes).
4. Add Windows upload tiers only if the user expands the previously Android-only scope.
5. Validate Android destination choice, pause/resume, Open, background operation, and throughput on physical phones.

The repository has a GitHub origin. Recent release commits are local; no push was made for those releases. Remote refs were not refreshed for this status audit.

2026-10-19 Codex — local folder layout finalized
User requested clear sync boundaries: source -> sync, outputs/tools -> local only.
Parent folders are source (Git root, only sync target), outputs (build/release/test
artifacts), and tools (local utilities/config/planner/reference/private signing key).
Moved the previous outputs folder intact to outputs; local logs moved there. Android
build scripts now read the original key from ..\tools\private\development.keystore.
Added parent README-FOLDERS.md, tools/README.md and tools/Show-Project-Layout.ps1.
.gitignore excludes local folders and logs. Root README and path references updated.
Verified key path exists, outputs exists, old output absent, Git root is source with
427 tracked baseline files. No app build/tests run; only documentation/path consistency
checks. Local changes remain uncommitted and unpushed on codex/lan-messenger-clean.
Next: inspect git diff for path-only replacement noise, then commit locally if desired;
push remains user-requested only.
