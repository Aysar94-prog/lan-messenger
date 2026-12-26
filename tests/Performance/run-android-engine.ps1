param(
 [string]$JdkRoot='C:\Program Files (x86)\Android\openjdk\jdk-17.0.14',
 [string]$SdkRoot='D:\BuildCache\android-sdk',
 [string]$OutputRoot='D:\Projects AI\LAN-Messenger\outputs\.build\performance-20261021'
)
$ErrorActionPreference='Stop'
$env:GRADLE_USER_HOME='D:\BuildCache\gradle-user-home'
$env:ANDROID_HOME=$SdkRoot
$env:ANDROID_SDK_ROOT=$SdkRoot
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$classes=Join-Path $OutputRoot 'android-classes'
New-Item -ItemType Directory -Force $classes | Out-Null
$classpath="$SdkRoot\platforms\android-34\android.jar;$root\..\outputs\.build\aar-cache\webrtc-150.7871.01\classes.jar"
$sources=Get-ChildItem -LiteralPath "$root\android\src\net\lanmsg\chat" -Filter '*.java' | ForEach-Object FullName
& "$JdkRoot\bin\javac.exe" -J-Xmx1g -encoding UTF-8 -classpath $classpath -d $classes @sources "$root\tests\TestProtector.java" "$PSScriptRoot\MeasureAndroid.java" "$root\tests\PeerDeliveryPacingCheck.java" "$PSScriptRoot\SummaryCheck.java" "$PSScriptRoot\MessageToolsCheck.java" "$PSScriptRoot\SafetyCheck.java" "$PSScriptRoot\CoalescedRenderCheck.java"
if($LASTEXITCODE -ne 0){throw "Android source compilation failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g -cp $classes net.lanmsg.chat.CoalescedRenderCheck
if($LASTEXITCODE -ne 0){throw "Android render scheduling checks failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g -cp $classes net.lanmsg.chat.SummaryCheck $OutputRoot
if($LASTEXITCODE -ne 0){throw "Android summary checks failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g -cp $classes net.lanmsg.chat.PeerDeliveryPacingCheck "$OutputRoot\pacing-$([Guid]::NewGuid().ToString('N'))"
if($LASTEXITCODE -ne 0){throw "Android delivery pacing checks failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g "-Dfile.encoding=UTF-8" -cp $classes net.lanmsg.chat.MessageToolsCheck $OutputRoot
if($LASTEXITCODE -ne 0){throw "Android message tools checks failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g "-Dfile.encoding=UTF-8" -cp $classes net.lanmsg.chat.SafetyCheck $OutputRoot
if($LASTEXITCODE -ne 0){throw "Android safety checks failed: $LASTEXITCODE"}
& "$JdkRoot\bin\java.exe" -Xmx1g -cp $classes net.lanmsg.chat.MeasureAndroid $OutputRoot
if($LASTEXITCODE -ne 0){throw "Android JVM profiling failed: $LASTEXITCODE"}
