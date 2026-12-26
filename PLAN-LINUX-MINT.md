# LAN Messenger for Linux Mint

Date: 2026-11-06 (Asia/Hebron)
State: EXECUTED — Linux 3.1.0 build 1 installed/tested; explicit acceptance limits in linux/STATUS.md.
Platform: Linux. Shared-engine changes, if required, are Both/shared and need regression checks.

## Goal and execution gate

Deliver a native desktop LAN Messenger for Linux Mint, packaged for installation and tested on the user's mini PC. Maintain wire compatibility with current Windows/Android 3.1. A reduced feature set must be explicitly documented and agreed, not presented as complete parity.

Repository AGENTS.md requires a plan before implementation and explicit instruction to start execution. The user approved execution with "do it" on 2026-11-06. Implementation, provisioning, packaging and mini-PC acceptance have now been performed. See linux/STATUS.md for exact results; unsupported hardware-specific operations and unperformed acceptance are documented explicitly.

## Verified environment

- Source: D:/Projects AI/LAN-Messenger/LAN-Messenger/source, master at 63c9f46. The actual checkout is nested one level deeper than historical absolute paths in repository documents; do not reorganize it as part of this port.
- Mini PC: aysar@192.168.50.104, SSH login verified; Linux Mint 22.3 (Zena), Ubuntu noble base, x86_64.
- Desktop: XFCE, X11, display :0, active user session. SubnetDesk service/server/tray processes are running; keep them available throughout work.
- Approximately 194 GiB free. Python3, GCC, pkg-config, curl, tar, xdotool, pactl and dpkg-deb are available. GTK3, libsecret, X11/fontconfig/ICE/SM runtime libraries are installed.
- dotnet was not found on the mini's PATH. Windows host has .NET runtime but no SDK; JDK21/Android SDK are available, JDK17 is not yet verified.
- Do not record SSH passwords in tracked files, logs or scripts.

## Architecture and unresolved gates

- Windows targets net9.0-windows/WinForms. Its UI cannot be published directly for Linux.
- Prefer a Linux Avalonia desktop frontend and reuse platform-neutral C# engine files via project references/linked sources. Confirm a compatible pinned Avalonia version against an actual Linux build; do not introduce a second protocol implementation.
- Preserve LM4, mutual TLS, certificate pinning, verification, transfer formats and LMSTORE4. PeerEngine already accepts IStorageProtector; supply a Linux implementation rather than invoking Windows DPAPI.
- Use the Linux Secret Service to protect local encryption material. Verify the real desktop keyring is available/unlocked. If unavailable, report an actionable startup error or agree an explicit secure alternative; no plaintext/test-protector fallback.
- Port image/file launch/dialog/notification/tray integration. Replace winmm recording/playback and the Windows-only WebRTC binary with Linux media adapters. Calls and voice messages require their own device/interoperability gates.
- Keep generated artifacts in sibling ../outputs and local utilities in ../tools. Follow the release-output-rotation skill before final packaging. No push unless requested.
- Prefer self-contained linux-x64 portable archive and a .deb for Mint. Validate native dependencies, licensing and uninstall behavior.

## Small-task plan

| ID | Platform | Status | Dependencies | Work and acceptance criteria | Tests/evidence |
|---|---|---|---|---|---|
| L01 | Linux | DONE | None | Read source/status, verify SSH, OS, architecture, desktop and tool inventory. | Read-only SSH evidence summarized above. |
| L02 | Linux | DONE | L01 | SDK/dependencies provisioned; keyring/audio verified; no physical camera. | linux/STATUS.md environment evidence. |
| L03 | Linux/shared | DONE | L02 | Linux frontend directly reuses neutral engine and call contracts. | Clean build; existing shared regressions passed. |
| L04 | Linux | IMPLEMENTED / PARTIAL ACCEPTANCE | L03 | Secret Service AES-GCM and private paths; encrypted identity/history restart passed. | Tamper and same-key restart passed; locked-keyring recovery/fault injection not physically accepted. |
| L05 | Linux | DONE / STRESS PENDING | L03,L04 | Main UI, verification, Unicode send/receive, receipts and bounded page API. | Physical GUI passed; large-history/UI stress not performed. |
| L06 | Linux/shared | IMPLEMENTED / PARTIAL ACCEPTANCE | L05 | Group/ownership/clear/profile controls reuse the existing engine; group sync/delivery and offline queue tested. | All group dialog branches and Android interoperability remain unaccepted. |
| L07 | Linux | IMPLEMENTED / PARTIAL ACCEPTANCE | L05 | File/Fast/folder/destination/pause APIs integrated. | Linux loopback ordinary/Fast/folder hashes, Windows ordinary both directions and direct Linux Fast sender passed; reverse Fast firewall limit documented. |
| L08 | Linux | IMPLEMENTED / PARTIAL ACCEPTANCE | L05,L07 | Pulse capture/playback and encrypted voice drafts. | Physical input frames, 3-second UI draft and voice payload passed; audible quality remains pending. |
| L09 | Linux/shared | IMPLEMENTED / CAMERA PENDING | L02,L05,L08 | Audio media and consent-gated VP8 adapters implemented. | Windows audio connected; synthetic bidirectional VP8/consent and shared359 call/video cases passed; no physical camera available. |
| L10 | Linux | IMPLEMENTED / PARTIAL ACCEPTANCE | L05-L09 | Tray/notification integration, single instance, launcher and shutdown. | Menu launch, normal exit/restart and duplicate rejection passed; every tray/notification desktop variation not accepted. |
| L11 | Linux | DONE | L03-L10 | Self-contained .deb/portable plus licenses/checksums. | Exact .deb installed, removed and reinstalled; identity retained; dependencies/runtime checked. |
| L12 | Linux/shared | DONE WITH RECORDED LIMITS | L11 | Physical mini testing, source/status/artifact evidence completed; installed app left open. | linux/STATUS.md distinguishes implementation, automatic tests and physical acceptance. |

## Acceptance and reporting

Shipping requires native launch on the physical Mint desktop, persistent identity/encrypted state, and actual communication with a current Windows or Android peer. A successful build or simulated peer alone is insufficient evidence of physical-device interoperability.

Report each feature as implemented, automatically verified, and physically accepted separately. Missing camera/microphone or unavailable second peer leaves the associated physical gate pending; do not claim it passed. Keep all tests isolated from production conversations/identity and preserve preexisting applications/data.

## Documentation consulted

- Avalonia supported platforms: https://docs.avaloniaui.net/docs/supported-platforms
- Avalonia Linux desktop: https://docs.avaloniaui.net/docs/platform-specific-guides/linux
- Microsoft Windows-only System.Drawing: https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/7.0/system-drawing

## Resume

Execution approved and completed for the initial native Linux release. L01-L05 and L07-L08/L10-L12 are implemented and have the evidence recorded in linux/STATUS.md. L06 engine group synchronization/delivery passed; all group-management UI branches are not physically accepted. L09 audio connected to a Windows peer and synthetic VP8 passed, but physical camera acceptance is pending because there is no connected camera. Hardware-specific front/rear selection and remote speaker routing are unsupported. Read the current status before further work; do not interpret the original planned acceptance column as a claim that an unperformed check passed.
