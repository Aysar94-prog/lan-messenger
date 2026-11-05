param(
 [string]$Serial='emulator-5580',
 [Parameter(Mandatory=$true)][string]$Apk,
 [Parameter(Mandatory=$true)][string]$OutputRoot,
 [string]$PackageName='net.lanmsg.chat',
 [switch]$BuildOnly,
 [switch]$SingleChatOnly,
 [switch]$ImagesOnly,
 [switch]$LifecycleOnly,
 [switch]$MediaOnly,
 [switch]$PowerOnly,
 [string]$SdkRoot='D:\BuildCache\android-sdk',
 [string]$JdkRoot='C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'
)
$ErrorActionPreference='Stop'
$OutputRoot=[IO.Path]::GetFullPath($OutputRoot)
New-Item -ItemType Directory -Force "$OutputRoot\classes","$OutputRoot\dex" | Out-Null
$bt="$SdkRoot\build-tools\35.0.0"
$adb="$SdkRoot\platform-tools\adb.exe"
function Check {if($LASTEXITCODE -ne 0){throw "Command failed: $LASTEXITCODE"}}
& "$JdkRoot\bin\javac.exe" -encoding UTF-8 -cp "$SdkRoot\platforms\android-34\android.jar" -d "$OutputRoot\classes" "$PSScriptRoot\PerformanceInstrumentation.java" "$PSScriptRoot\PairedTransferInstrumentation.java"; Check
& "$JdkRoot\bin\jar.exe" cf "$OutputRoot\tests.jar" -C "$OutputRoot\classes" .; Check
& "$bt\d8.bat" --min-api 26 --lib "$SdkRoot\platforms\android-34\android.jar" --output "$OutputRoot\dex" "$OutputRoot\tests.jar"; Check
$manifest=[IO.File]::ReadAllText("$PSScriptRoot\AndroidManifest.xml").Replace('android:targetPackage="net.lanmsg.chat"',"android:targetPackage=`"$PackageName`"")
[IO.File]::WriteAllText("$OutputRoot\AndroidManifest.xml",$manifest)
& "$bt\aapt.exe" package -f -M "$OutputRoot\AndroidManifest.xml" -I "$SdkRoot\platforms\android-34\android.jar" -F "$OutputRoot\unsigned.apk"; Check
Push-Location "$OutputRoot\dex"
try {& "$bt\aapt.exe" add "$OutputRoot\unsigned.apk" classes.dex; Check}finally{Pop-Location}
& "$bt\zipalign.exe" -f 4 "$OutputRoot\unsigned.apk" "$OutputRoot\aligned.apk"; Check
$key=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..\tools\private\development.keystore'))
& "$JdkRoot\bin\java.exe" -jar "$bt\lib\apksigner.jar" sign --ks $key --ks-pass pass:android --key-pass pass:android --out "$OutputRoot\test.apk" "$OutputRoot\aligned.apk"; Check
& $adb -s $Serial install -r $Apk; Check
& $adb -s $Serial install -r "$OutputRoot\test.apk"; Check
& $adb -s $Serial shell pm grant $PackageName android.permission.POST_NOTIFICATIONS; Check
if($BuildOnly){return}
& $adb -s $Serial shell input keyevent KEYCODE_WAKEUP; Check
& $adb -s $Serial shell wm dismiss-keyguard; Check
& $adb -s $Serial shell dumpsys thermalservice | Out-File "$OutputRoot\thermal.txt"
& $adb -s $Serial shell dumpsys gfxinfo $PackageName reset | Out-File "$OutputRoot\gfx-reset.txt"
$instrumentArgs=@('-s',$Serial,'shell','am','instrument','-w')
if($SingleChatOnly){$instrumentArgs+=@('-e','singleChatOnly','true')}
if($ImagesOnly){$instrumentArgs+=@('-e','imagesOnly','true')}
if($LifecycleOnly){$instrumentArgs+=@('-e','lifecycleOnly','true')}
if($MediaOnly){& $adb -s $Serial shell pm grant $PackageName android.permission.RECORD_AUDIO; Check; $instrumentArgs+=@('-e','mediaOnly','true')}
if($PowerOnly){$instrumentArgs+=@('-e','powerOnly','true')}
$instrumentArgs+='net.lanmsg.performance/net.lanmsg.performance.PerformanceInstrumentation'
if($PowerOnly){& $adb -s $Serial shell atrace --async_start -b 16384 sched | Out-File "$OutputRoot\sched-start.txt"; Check}
try{& $adb @instrumentArgs | Tee-Object -FilePath "$OutputRoot\instrumentation.txt"; Check}
finally{if($PowerOnly){& $adb -s $Serial shell atrace --async_stop > "$OutputRoot\sched.txt"}}
& $adb -s $Serial pull "/sdcard/Android/data/$PackageName/files/performance.txt" "$OutputRoot\performance.txt"; Check
if($SingleChatOnly -or $LifecycleOnly -or $MediaOnly -or $PowerOnly){if(!(Select-String -LiteralPath "$OutputRoot\instrumentation.txt" -SimpleMatch 'PASS: Android performance instrumentation')){throw 'Focused instrumentation did not report PASS'};return}
if(!$ImagesOnly){& $adb -s $Serial pull "/sdcard/Android/data/$PackageName/files/idle.trace" "$OutputRoot\idle.trace"; Check}
& $adb -s $Serial pull "/sdcard/Android/data/$PackageName/files/images.trace" "$OutputRoot\images.trace"; Check
& $adb -s $Serial pull "/sdcard/Android/data/$PackageName/files/live-gfx.txt" "$OutputRoot\live-gfx.txt"; Check
& $adb -s $Serial pull "/sdcard/Android/data/$PackageName/files/image-gfx.txt" "$OutputRoot\image-gfx.txt"; Check
& $adb -s $Serial shell dumpsys gfxinfo $PackageName | Out-File "$OutputRoot\gfx.txt"
if(!(Select-String -LiteralPath "$OutputRoot\instrumentation.txt" -SimpleMatch 'PASS: Android performance instrumentation')){throw 'Instrumentation did not report PASS'}
