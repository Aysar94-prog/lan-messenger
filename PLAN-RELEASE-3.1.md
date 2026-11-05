# Release 3.1 — Both platforms

User authorized execution: make a new release for both 3.1.

| Task | Platform | Status | Dependency | Acceptance / testing |
|---|---|---|---|---|
| R1 Set release metadata | Both | Complete | User authorization | Windows 3.1; Android 3.1/code108; original signer |
| R2 Build release packages | Both | Complete | R1 | Self-contained win-x64, universal signed APK; complete successful logs |
| R3 Verify release | Both | Complete | R2 | Version/runtime/native/APK signer/ABI checks; focused regression checks; prior full performance suite remains applicable to unchanged app logic |
| R4 Package and checkpoint | Both | Complete | R3 | ZIP/APK/source snapshot/checksums/release notes; update platform statuses |

Scope: package completed performance changes; no additional features, production installation, push, or existing artifact replacement. Source archives exclude private signing material, generated builds and local app data. Existing dirty work is preserved. Windows numeric assembly identity is 3.1.0.0; release label is 3.1.

Environment: PowerShell7/.NET SDK9.0.305; JDK17.0.14; SDK D:/BuildCache/android-sdk; Gradle D:/BuildCache/gradle-user-home; NuGet ../outputs/.build/nuget. Release outputs ../outputs; staging ../outputs/.build/release-3.1; logs D:/BuildCache/logs/LAN-Messenger/release-3.1-20261021.

Release gates: publish-final.log PASS (existing CS1998 warning); Android build/signature/metadata/signer PASS; FolderSend44/44; published folder2/2; exact final published summary/storage and UI exit0 PASS; Android full-source/API/scheduler80000 PASS. Final Windows DLL SHA25686d00c0ccdf839ef1abb5f19f1131e01de07c19a81693055fc84b5955987a6a1. Final UI evidence outputs/.build/release-3.1/ui-final/process.json. No test-owned process remains.

All release gates passed. Archive/source per-entry SHA256 and CRC, private-data exclusion, runtime/native equality and4ABI checks PASS. Completed local packages and hashes are in sibling outputs. Source archive precedes this final status postlude only. No work pending or owned process; no installation/commit/push.
