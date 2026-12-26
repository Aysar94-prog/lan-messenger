2026-12-27 +02:00 Claude — RELEASE 3.3.4 WINDOWS, ANDROID AND LINUX: THE SEVEN HIGH REVIEW FINDINGS FIXED.
Built and packaged on Windows, checked there (window 30, self-test 29 up to the sound step, packages 22). NOT run on Linux
at all, and not installed on the mini PC. Output: ../outputs/new/LAN-Messenger-Linux-3.3.4; 3.3.3 is in ../outputs/old.
What was fixed: the entry below. Verification, limits, outputs and commands: first entry of PROJECT_STATUS.md. Not pushed.

2026-12-26 +02:00 Claude — THE SEVEN HIGH REVIEW FINDINGS ARE FIXED IN THE SOURCE. RELEASED IN 3.3.4, ABOVE.
Here: voice drafts are sent; each chat keeps its own unsent words; and the shared engine's fixes: nothing is sent after
its chat was cleared, Resume leaves a replaced file alone, a group without other members refuses messages, group
catch-up works with a long history. Checked with the real window on Windows, not on Linux. The 3.3.3 packages
do not have this.
Checks, evidence and what was not run: first entry of PROJECT_STATUS.md. Findings: REVIEW-3.3.3-FINDINGS.md.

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
2026-12-26: the shared C# engine changed for 3.3.2 (files of deleted messages that are in use, picture removal sent
at once, search ignores every hamza). The Linux app compiles with it (0 warnings, 0 errors) but was not run or packaged.
2026-12-26: the shared C# engine changed for 3.3.1 (regular checks during continuous sending, presence kept
during a save, quotes on files). The Linux app compiles with it (0 warnings, 0 errors) but was not run or packaged.
2026-12-26: the shared C# engine changed again for 3.3 (queued messages, refused messages no longer hold
back later ones). The Linux app compiles with it (0 warnings, 0 errors) but was not run or packaged and
has no list of queued messages.
2026-12-26: the shared C# engine changed for Windows 3.2 (pacing, cached summaries, OS RSA in the TLS
handshake). The Linux app compiles with it (0 warnings, 0 errors) but was not run, packaged or given the
new interface. The installed Linux 3.1.0 is unaffected. See PLAN-RELEASE-3.2.md.

# Linux status — 2026-11-06

Linux 3.1.0 build 1 is implemented, packaged and installed on the user's mini PC.
Target actually tested: Linux Mint 22.3 XFCE/X11, x86_64, aysar@192.168.50.104.
The installed application is open on the physical desktop with a fresh normal profile.
SubnetDesk remains running. No Windows/Android application code or on-wire format changed.

## Implementation

- Native Avalonia 11.3.8 desktop UI; shared current C# peer/storage/transfer/call engine
  sources linked directly from windows/, rather than a second protocol implementation.
- Linux Secret Service-backed AES-GCM local protection, profile mode 0700, newly
  created identity/history files 0600. No plaintext/test-protector fallback.
- Discovery/add-by-IP, full safety-code verification/revocation, Unicode messages,
  receipts, groups/members/ownership, local clear/delete, profile name/photo,
  incoming-call preference, offline persistence and queueing, bounded recent-page API.
- Ordinary/photo/Fast files and folder ZIP creation, chosen download destinations,
  pause/resume through the existing engine, inline supported images, voice drafts,
  capture/playback through PulseAudio/PipeWire, notifications and tray/menu launcher.
- Existing audio call controller with Linux Pulse audio and SIPSorcery/G722 media;
  separate consent-gated Linux VP8 video connection implemented with FFmpeg.
- Self-contained runtime 9.0.22; no .NET installation required on the user's machine.
  Runtime version was checked against Microsoft's official 9.0 release metadata.
- .deb installer and portable archive, SHA256SUMS, dependency/license metadata and
  upstream notice files for 148 restored NuGet packages. No keys/profiles in packages.

## Automated and physical evidence

| Check | Result | Evidence |
|---|---|---|
| Release build | PASS, 0 errors/warnings | mini outputs/release-build1.log |
| Exact self-contained engine/media suite | 38 PASS | mini outputs/release-build1-check.log |
| Encryption/tamper/restart/trust persistence | PASS | Same 38-check suite; production LinuxProtector |
| TLS Unicode, receipts, files/Fast/folder, voice, three-peer group, offline queue, paging | PASS | Isolated Linux loopback peers; exact hashes/content checked |
| Physical Pulse capture and audio DTLS/SRTP/mute | PASS | Same suite on mini; not an acoustic quality assessment |
| VP8 encode/RTP/decode both directions, consent gate | PASS | Synthetic camera sources, real FFmpeg/DTLS/SRTP on mini |
| Windows/Mint physical interoperability | 16 PASS | local outputs/.build/linux/physical-interop-final/result.json |
| Real Linux UI | PASS | Full code visually compared, GUI sends/receives Unicode with Windows peer; Enter-send regression fixed |
| UI profile/restart/Offline/single instance | PASS | Screenshot evidence; second instance exits 2 |
| Physical UI voice recording | PASS | 3-second captured draft shown in Voice drafts; screenshot retained |
| Existing voice fixtures | 38 PASS / 0 FAIL / 30 SKIP | mini outputs/shared-regressions.log; skips retained, not counted as passes |
| Existing voice scheduler/reconciliation | 4+2 PASS | Same shared-regressions.log |
| Existing call/video contracts | 359 PASS / 0 FAIL | Same shared-regressions.log |
| .deb install/menu launch/uninstall/reinstall | PASS | mini outputs/install-build1.log, uninstall-build1.log, reinstall-build1.log |
| User identity retained across uninstall/reinstall | PASS | mini outputs/installed-identity.sha256 check; same default profile reopens |
| Installed executable/runtime/native libs/permissions | 10 PASS | mini outputs/installed-check.json, copied beside local release artifacts |

The Windows/Mint test used actual unmodified Windows DPAPI, TLS and winmm/SIPSorcery
adapters in an isolated test peer, built from this checkout. Direct Windows-to-Mint
TLS, Mint-to-Windows Fast 8 MiB SHA256 and the Windows/Mint voice call connected over
LAN. For bidirectional text and ordinary files, temporary SSH TCP forwards were used
because Windows inbound firewall policy blocked the isolated test listener. Reverse
Windows-to-Mint Fast acceptance remains pending under that firewall policy. All task
test tunnels were closed. No firewall policy was changed.

## Acceptance limits and supported differences

- No physical camera is connected to the mini (/dev/video* absent). Physical camera
  capture and a cross-platform camera/video call have NOT been accepted. Synthetic
  VP8 success is explicitly not camera acceptance.
- Audible speech/speaker quality, echo cancellation and long calls were not assessed
  by a human. A connected encrypted audio transport is not that assessment.
- No new physical Android/Linux acceptance was performed; sharing the engine does
  not substitute for it. Windows GUI was not automated; the counterpart was a real
  Windows engine/media test peer. The Linux GUI itself was exercised physically.
- Linux uses the first /dev/video* device. Front/rear selection and remote speaker
  route switching are not implemented. Their permissions are not offered in Linux UI.
- Windows DPAPI / Android Keystore profiles are not imported. Keep Linux profile and
  its desktop keyring together; encrypted-file-only copies do not recover the key.
- The first UI covers the listed flows; it is not a claim of pixel/feature parity
  with every Windows/Android dialog. Large-history/UI stress, every file picker/provider,
  every group-management UI branch and non-XFCE/Wayland desktops remain unaccepted.
- One 3-second idle sample of the fresh installed app: 2.0% of one CPU core, RSS
  199.46 MiB. This is a smoke measurement, not a battery/performance guarantee.

## Artifacts and reproduction

Local release then: ../outputs/new/LAN-Messenger-Linux-3.1.0-build1/ (no longer on this disk, 2026-12-26).
Remote build: /home/aysar/lan-messenger/outputs/.build/linux-release-3.1.0-build1/.
Installed: /opt/lan-messenger; launcher /usr/bin/lan-messenger.
Default mini profile: /home/aysar/.local/share/lan-messenger.

- lan-messenger_3.1.0_amd64.deb SHA256:
  70532ac5f0f24d009fa1c8b246a4706a77e7c27be23d4cc23eb6a7e560a6b03f
- LanMessenger-3.1.0-Linux-x64.tar.gz SHA256:
  faa11a7478092ffacf9fecbfe9e0c5c34f84801bf5c4b80494d1a25cde99819d
- Installed/main managed DLL SHA256:
  6cfcd6d3bca3e315e5618e09882f1532b66ae671ad15cd8f92e9d918040ce525

Build with `bash linux/build.sh`, package with `bash linux/package.sh`; use the SDK
from global.json. Run tests only with disposable profiles as described in README.md.
Keep SSH credentials out of source. A dedicated local SSH key enabled this authorized
build/test session; no credential was embedded in app/source/release artifacts.

Release verification preceded source publication; Git history records the current
commit/publication state. Generated builds, test profiles and logs are outside source.
