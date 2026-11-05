# Frozen performance-plan execution checks

Run from `D:/Projects AI/LAN-Messenger/source`, PowerShell7. The approved plan/execution report is `PLAN-PERFORMANCE.md`; the frozen parent plan-v005 hash remains `16ccb531819c98d724507d896b363d744f370c43863a9628c373973079cfa2cd`.

Environment: .NET SDK9.0.305, JDK `C:/Program Files (x86)/Android/openjdk/jdk-17.0.14`, SDK `D:/BuildCache/android-sdk`, Gradle home `D:/BuildCache/gradle-user-home` (not a Gradle project). Existing NuGet cache: sibling `outputs/.build/nuget`.

```powershell
$env:GRADLE_USER_HOME='D:/BuildCache/gradle-user-home'
$env:ANDROID_HOME='D:/BuildCache/android-sdk'
$env:ANDROID_SDK_ROOT=$env:ANDROID_HOME
```

Outputs: sibling `outputs/.build/performance-20261021`. Logs: `D:/BuildCache/logs/LAN-Messenger/performance-20261021`. Use a fresh output folder for a repeat. Final source/artifact hashes are in the output root's `source-state-final.json`.

## Windows and Java checks

```powershell
dotnet build tests/MeasureWindows/MeasureWindows.csproj -c Release --configfile NuGet.Config -o ../outputs/.build/performance-20261021/review-measure
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --summary-check
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --storage-check
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --storage-traffic
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --synthetic --single-chat
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --memory-only
dotnet ../outputs/.build/performance-20261021/review-measure/MeasureWindows.dll ../outputs/.build/performance-20261021 --pages
./tests/Performance/run-android-engine.ps1 -OutputRoot ../outputs/.build/performance-20261021/review-android
```

The synthetic fixture has100 contacts and10k/100k messages, distributed unless `--single-chat` is specified. It remains offline and never opens a user profile. Original `RESULT`/`PAGE` output is retained. Cold Windows switch/open timings include leaving another chat and invalidating its query cache; history/process/OS caches remain resident. `--memory-only` uses a fresh100k process, forces GC after one render, records live managed memory and checks that no completed writer snapshot remains retained.

Summary/page checks compare legacy semantics across ten mutation/restart states, group recipient aggregation, page boundaries, alias isolation, three-cache/600-message limits and rollback. Storage checks cover committed-reader visibility during blocked protection, writer ordering, protection/temp/backup failures, primary/backup recovery, owned child-process interruption at temporary/replacement events, and withholding ACK until incoming durability. Original mutation collection aliases are restored before caller rollback. Real traffic checks use12 authenticated arrivals/seen receipts and a16ms reader probe; no artificial gate delay.

The page cache is bounded; cold queries and storage transactions use temporary whole-history snapshots. Do not mistake process peak/GC variation for a retained second index, or claim that every peak-memory metric decreased.

## Full suite and folder checks

```powershell
./tests/Performance/run-full-bounded.ps1 -OutputRoot ../outputs/.build/performance-20261021/review-full -LogRoot D:/BuildCache/logs/LAN-Messenger/performance-20261021/review-full
./tests/FolderSend/run.ps1 -OutputRoot ../outputs/.build/performance-20261021/review-folders -LogRoot D:/BuildCache/logs/LAN-Messenger/performance-20261021/review-folders
```

Final full run: `final-complete-tests/process.json`, status `passed`, exit0,15:51–16:05. WindowsCallUi11 passed/0 failed; final FolderSend44 passed/0 failed. Earlier UI stalls were an obsolete harness assumption: Go offline opens a chooser, so the harness now selects Offline (everything), and waits for asynchronous recording cleanup before starting another capture. One earlier full group capability check failed under concurrent workloads; isolated group and final full runs passed. Historical failed/interrupted logs remain so.

The bounded wrappers stop only owned test processes and record incomplete runs as incomplete, never a pass. Do not rerun a heavy suite unchanged after success without a new failure/change to investigate.

## Isolated Android UI/device instrumentation

`run-emulator.ps1` compiles/signs a separate runner and takes an explicit serial. It accepts a phone too. Use isolated package `net.lanmsg.chat.performance`, never install the test APK over production `net.lanmsg.chat`. `prepare-isolated-apk.ps1` relocates a supplied test APK without changing its compiled application bytecode. The clone is not camera/provider acceptance evidence because production code has an original-provider authority reference.

```powershell
./tests/Performance/run-emulator.ps1 -Serial 192.168.1.14:5555 -PackageName net.lanmsg.chat.performance -Apk ../outputs/.build/performance-20261021/phone-pages-apk/isolated.apk -OutputRoot ../outputs/.build/performance-20261021/review-phone -SingleChatOnly
```

Choose one mode: default (idle/list/images/lifecycle), `-SingleChatOnly`, `-ImagesOnly`, `-LifecycleOnly`, `-MediaOnly`, `-PowerOnly`, or `-BuildOnly`. A foreground mode requires an unlocked/resumed Activity; a paused phone invalidates UI timing. The test keeps its own window awake but does not bypass a secure lock. Use an unlocked emulator when appropriate, and preserve separate device results.

- Single chat: repeated query/page/cold chat-frame opens/warm renders on10k/100k texts.
- Images:50 mixed-size PNG/JPEG inputs including corrupt bytes;49 valid previews, queue<=16, switching and memory pressure. A short3-image trace pauses full repaints only to establish worker placement, then restores rendering. Graphics stats reset after tracing. `image-gfx.txt` covers the actual image UI window before lifecycle tests; `live-gfx.txt` covers the later whole run. Allocation counters and100ms sampled heap/native/PSS peaks exclude tracing from the measured UI window. Baseline and async implementations emit different numbers of frames; report counts with percentiles.
- Lifecycle:10000 engine-monitor callbacks, markRead settling, generation/ownership cleanup, missed-event fallback, event-to-visible/read and simulated service disconnect/rebind. Lifecycle-only also checks real Activity finish/destroy, observer removal, worker shutdown and a late callback. API36 emulator result: `emulator-destroy-final`.
- Media: actual AudioRecord/AudioTrack plus advancing recording/playback clocks, then synthetic call-view-model ringing/connecting/connected-duration/terminal states. It does not establish paired real-call audio/video acceptance. Phone and emulator results: `phone-media-unlocked`, `emulator-media-clock`.
- Power:30s requested per people/chat screen, actual elapsed about32.5s, ART allocation counters, process CPU, sampled memory and whole-device charge counter; scheduler trace capture is included. Probe overhead is shared by both cohorts. These short battery samples do not establish lifetime improvement.

```powershell
python tests/Performance/trace-summary.py ../outputs/.build/performance-20261021/phone-image-after-final/images.trace --assert-worker
python tests/Performance/summarize-scheduler.py ../outputs/.build/performance-20261021/phone-idle-before
python tests/Performance/summarize-scheduler.py ../outputs/.build/performance-20261021/phone-idle-after
```

Require `TRACE_OVERFLOW|false` and an explicit worker PASS. Scheduler parsing asserts that every CPU ring covers each complete measurement window, then counts wake events for main and known live process threads; waking/wakeup are separate views of the same wake and must not be added. Deprecated Android allocation counters returning zero were discarded in favor of ART runtime counters.

Phone: SM-S908E/API36. Emulator: read-only `daftar_api36`, explicit serial `emulator-5580`, no snapshots,2 cores/2048MiB/software GPU. Emulator and physical timings are separate, and a phone does not replace required emulator coverage.

## Physical transfer and stage profiling

Install isolated target/runner with `run-emulator.ps1 -BuildOnly`, then:

```powershell
python tests/Performance/paired-transfer.py D:/BuildCache/android-sdk/platform-tools/adb.exe 192.168.1.14:5555 192.168.1.2 ../outputs/.build/performance-20261021/final-complete-tests/csharp/CsharpHarness.dll ../outputs/.build/performance-20261021/review-paired
```

Uses fresh synthetic profiles, test TCP44972/UDP44971, explicit identity verification,8MiB File/Fast in each direction and SHA256. Default is unprofiled; add `--trace` for a separate1ms Android sampling trace. Do not change firewall policy to force success. Final normal-harness physical result is `paired-unprofiled-final`,4/4 hashes, samplingTrace=False.

```powershell
python tests/Performance/profile-transfer.py ../outputs/.build/performance-20261021/review-stages
$env:LANMSG_STAGE_LOG='D:/BuildCache/logs/LAN-Messenger/performance-20261021/review-stages.log'
python tests/Performance/profile-folder.py ../outputs/.build/performance-20261021/review-folder-stages
python tests/Performance/folder-first-payload.py ../outputs/.build/performance-20261021/review-stages/bin/CsharpHarness.dll ../outputs/.build/performance-20261021/review-folder-stages ../outputs/.build/performance-20261021/review-folder-wire
```

These generate diagnostic source copies under outputs, with source hashes; canonical application transfer/folder sources are not instrumented. Transfer probes cover file I/O, hash, at-rest crypto, TLS/RAW sockets, destination writes and first payload-read availability. Times are inclusive/overlapping, not additive pipeline latency. Nested FileStream overload dispatch is suppressed in counters. The first application payload read excludes control headers and differs from progress callbacks and packet-level first-byte timing.

Folder profiling uses a separate process per10,000/65,540 files plus32MiB incompressible media. Peak preparation working set is captured before streaming verification, avoiding whole-media validation buffers. For existing fixtures: `profile-folder.py NEW_OUTPUT --reuse EXISTING_FIXTURE_PARENT`. The preserved exact ZIPs are then sent in File/Fast modes; entry counts and content hashes must match. Final evidence: `folder-stages-isolated.log`, `folder-wire-final.log`, `folder-payload-final-stages.log`.

## Cleanup and scope

After evidence capture, stop only task-owned emulators/processes and remove both isolated phone packages (`net.lanmsg.performance`, `net.lanmsg.chat.performance`). Final cleanup succeeded; original `net.lanmsg.chat` remains. Shared adb/compiler services, source, signing key and user profiles remain intact. No release/production install/commit/push is part of these checks.

LMSTORE4 remains unchanged. The approved P03b rollback gate defers a journal-format project; no reverse export or actual3.0.11 migration acceptance is claimed. P08 had no triggering call-path finding. Those are explicit conditional decisions, not missing implementation work.
