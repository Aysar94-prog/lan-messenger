# Builds and runs UiToolsInstrumentation on an emulator and pulls its screenshots.
# Only for an emulator without real LAN Messenger data: the check seeds conversations into the
# installed app and refuses to start when any already exist, so it reinstalls nothing by itself.
param(
 [string]$Serial='emulator-5580',
 [Parameter(Mandatory=$true)][string]$Apk,
 [Parameter(Mandatory=$true)][string]$OutputRoot,
 # "network" runs only the exchange with a second engine, without the screens.
 [string]$Only='',
 [string]$SdkRoot='D:\BuildCache\android-sdk',
 [string]$JdkRoot='C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'
)
$ErrorActionPreference='Stop'
if($Serial -notlike 'emulator-*'){throw 'This check writes test conversations and runs on emulators only.'}
$OutputRoot=[IO.Path]::GetFullPath($OutputRoot);$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$bt="$SdkRoot\build-tools\35.0.0";$adb="$SdkRoot\platform-tools\adb.exe";$jar="$SdkRoot\platforms\android-34\android.jar"
$webrtc=[IO.Path]::GetFullPath("$root\..\outputs\.build\aar-cache\webrtc-150.7871.01\classes.jar")
function Check {if($LASTEXITCODE -ne 0){throw "Command failed: $LASTEXITCODE"}}
if(Test-Path "$OutputRoot\test"){Remove-Item -Recurse -Force "$OutputRoot\test"}
New-Item -ItemType Directory -Force "$OutputRoot\test\app","$OutputRoot\test\classes","$OutputRoot\test\dex" | Out-Null
$t="$OutputRoot\test"
& "$JdkRoot\bin\javac.exe" -nowarn -encoding UTF-8 -Xlint:-options -source 8 -target 8 -cp "$jar;$webrtc" -d "$t\app" (Get-ChildItem "$root\android\src" -Recurse -Filter *.java).FullName; Check
# The test shares the app's package and class loader, so it reaches package-private members without
# any test hook in the app. Only its own classes go into the test APK.
& "$JdkRoot\bin\javac.exe" -nowarn -encoding UTF-8 -Xlint:-options -source 8 -target 8 -cp "$jar;$t\app" -d "$t\classes" "$PSScriptRoot\UiToolsInstrumentation.java" "$root\tests\TestProtector.java"; Check
& "$JdkRoot\bin\jar.exe" cf "$t\tests.jar" -C "$t\classes" .; Check
& "$bt\d8.bat" --min-api 26 --lib $jar --classpath "$t\app" --output "$t\dex" "$t\tests.jar"; Check
[IO.File]::WriteAllText("$t\AndroidManifest.xml",'<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="net.lanmsg.uitools"><uses-sdk android:minSdkVersion="26" android:targetSdkVersion="34" /><application android:label="LAN Messenger UI check" /><instrumentation android:name="net.lanmsg.chat.UiToolsInstrumentation" android:targetPackage="net.lanmsg.chat" android:functionalTest="true" /></manifest>')
& "$bt\aapt.exe" package -f -M "$t\AndroidManifest.xml" -I $jar -F "$t\unsigned.apk"; Check
Push-Location "$t\dex"
try {& "$bt\aapt.exe" add "$t\unsigned.apk" classes.dex | Out-Null; Check}finally{Pop-Location}
& "$bt\zipalign.exe" -f 4 "$t\unsigned.apk" "$t\aligned.apk"; Check
$key=[IO.Path]::GetFullPath("$root\..\tools\private\development.keystore")
& "$JdkRoot\bin\java.exe" -jar "$bt\lib\apksigner.jar" sign --ks $key --ks-pass pass:android --key-pass pass:android --out "$t\test.apk" "$t\aligned.apk"; Check
& $adb -s $Serial install -r $Apk; Check
& $adb -s $Serial install -r "$t\test.apk"; Check
& $adb -s $Serial shell pm grant net.lanmsg.chat android.permission.POST_NOTIFICATIONS; Check
# A slow emulator's own launcher can raise "isn't responding" over the app; restored afterwards.
$dialogs=& $adb -s $Serial shell settings get global hide_error_dialogs; & $adb -s $Serial shell settings put global hide_error_dialogs 1
& $adb -s $Serial shell am broadcast -a android.intent.action.CLOSE_SYSTEM_DIALOGS | Out-Null
& $adb -s $Serial shell input keyevent KEYCODE_WAKEUP; & $adb -s $Serial shell wm dismiss-keyguard
& $adb -s $Serial shell am instrument -w $(if($Only){"-e only $Only"}) net.lanmsg.uitools/net.lanmsg.chat.UiToolsInstrumentation | Tee-Object -FilePath "$OutputRoot\instrumentation.txt"
if($dialogs -eq 'null'){& $adb -s $Serial shell settings delete global hide_error_dialogs | Out-Null}else{& $adb -s $Serial shell settings put global hide_error_dialogs $dialogs}
& $adb -s $Serial pull /sdcard/Android/data/net.lanmsg.chat/files/ui $OutputRoot | Select-Object -Last 1
if(!(Select-String -LiteralPath "$OutputRoot\instrumentation.txt" -SimpleMatch 'PASS: UI tools')){throw 'UI check did not report PASS'}
