# LAN Messenger 3.1 — Windows and Android

Local release, 2026-10-21. Windows release label 3.1, assembly 3.1.0.0.
Android versionName 3.1, versionCode 108, package net.lanmsg.chat.

## Changes

- Both: conversation summaries and bounded recent-message paging reduce repeated full-history work.
- Windows: serialized snapshot writes allow readers to see committed state during disk I/O, preserving rollback and durable acknowledgement ordering. Cold page scans run outside the reader gate.
- Android: coalesced screen updates, lifecycle-owned callbacks, one-second media clocks, and bounded background attachment preview decoding.
- Existing folder sending, File/Fast choice, security, quotas, storage and wire formats are retained. The conditional journal migration was deferred by the approved performance plan's rollback gate.

## Packages and upgrades

- LanMessenger-3.1-Windows.zip: self-contained Windows x64 portable, including .NET Desktop Runtime 9.0.9, native WebRTC DLL and distribution notices. Extract all files; exit the old app via its tray menu before starting LanMessenger.exe. Existing identity/history remain in %LOCALAPPDATA%\LanMessenger.
- LanMessenger-3.1.apk: universal Android APK for arm64-v8a, armeabi-v7a, x86 and x86_64; Android 8/API26 minimum. Original 3.0.9 signer verified identical, higher versionCode108. Install as an update to retain app data. No uninstall is required.
- LanMessenger-3.1-Source.zip: current working-tree source snapshot, including uncommitted work; excludes signing keys, private tools, caches and generated build data. This snapshot is not a Git commit.
- SHA256SUMS-3.1.txt: final artifact hashes.

## Validation and limits

Both release builds passed. Windows has one existing CS1998 warning in ChatWindowVoice.cs. Android APK signature verification, version/package metadata and all four native ABI checks passed. Windows bundles the same runtime/native/notices as 3.0.11. ZIP entry bytes and source archive exclusions are verified during packaging.

Release regression checks: folder/picker/File/Fast/resume 44/44; exact published Windows summaries/pages and storage failure/recovery/interruption/ACK checks; Android full-source Java compilation, summaries/pages/rollback and 80000 concurrent render notifications; complete Windows UI checks. Final result files and assembly hashes are in outputs/.build/release-3.1 and D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021.

The full project suite passed earlier today (performance-20261021/final-complete-tests/process.json, exit0), including interop, groups, transfers, resume, Offline and Windows call UI11/11. Application logic is unchanged since that run; release changes are version metadata and documentation. Performance validation included the physical SM-S908E and API36 emulator, real recording/playback, background preview traces and physical File/Fast transfers in both directions. See PLAN-PERFORMANCE.md for measurements and limitations.

No new production installation, paired real-call audio/video acceptance or clean Windows VM test was performed for 3.1. The earlier paused-phone lifecycle attempt remains invalid evidence; real destroy/lifecycle acceptance passed on the emulator. Sampled Android image native/PSS peaks increased modestly, some layout jank remains, and short battery samples do not establish battery-life improvement.

Prior release artifacts are retained. No Git commit, push or remote publication was performed.
