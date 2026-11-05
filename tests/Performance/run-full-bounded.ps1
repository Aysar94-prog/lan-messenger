param(
 [Parameter(Mandatory=$true)][string]$OutputRoot,
 [Parameter(Mandatory=$true)][string]$LogRoot,
 [int]$UiStallSeconds=120,
 [int]$TimeoutSeconds=1800
)
$ErrorActionPreference='Stop'
$OutputRoot=[IO.Path]::GetFullPath($OutputRoot);$LogRoot=[IO.Path]::GetFullPath($LogRoot)
New-Item -ItemType Directory -Force $OutputRoot,$LogRoot | Out-Null
$env:GRADLE_USER_HOME='D:\BuildCache\gradle-user-home';$env:ANDROID_HOME='D:\BuildCache\android-sdk';$env:ANDROID_SDK_ROOT=$env:ANDROID_HOME
$script=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\run.ps1'))
$jdk='C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'
$arguments=@('-NoProfile','-File',('"'+$script+'"'),'-JdkRoot',('"'+$jdk+'"'),'-AndroidJar','D:\BuildCache\android-sdk\platforms\android-34\android.jar','-TestRoot',('"'+$OutputRoot+'"'))
$owned=Start-Process -FilePath (Get-Command pwsh).Source -ArgumentList $arguments -WindowStyle Hidden -RedirectStandardOutput "$LogRoot\stdout.log" -RedirectStandardError "$LogRoot\stderr.log" -PassThru
$started=Get-Date;$record=@{pid=$owned.Id;status='running';started=$started.ToString('o');output=$OutputRoot;stoppedChildren=@()}
$record | ConvertTo-Json | Set-Content "$LogRoot\process.json"
while(!$owned.HasExited){
 Start-Sleep -Seconds 5;$owned.Refresh();if($owned.HasExited){break}
 $log=Get-Item "$LogRoot\stdout.log" -ErrorAction SilentlyContinue
 $tail=if($log){Get-Content $log.FullName -Tail 1}else{''}
 if($tail -eq 'PASS: closing the window to the tray force-stops an active recording' -and ((Get-Date)-$log.LastWriteTime).TotalSeconds -ge $UiStallSeconds){
  $uiPath=Join-Path $OutputRoot 'ui\WindowsUi.dll'
  $children=Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object {$_.ParentProcessId -eq $owned.Id -and $_.CommandLine -and $_.CommandLine.IndexOf($uiPath,[StringComparison]::OrdinalIgnoreCase) -ge 0}
  foreach($child in $children){Stop-Process -Id $child.ProcessId;$record.stoppedChildren+=@($child.ProcessId)}
  if($children){$record.status='incomplete-known-ui-stall';break}
 }
 if(((Get-Date)-$started).TotalSeconds -gt $TimeoutSeconds){
  # The unique output root proves ownership; shared compilers/adb are excluded.
  $children=Get-CimInstance Win32_Process | Where-Object {$_.ProcessId -ne $owned.Id -and $_.CommandLine -and $_.Name -in @('dotnet.exe','java.exe','python.exe') -and $_.CommandLine.IndexOf($OutputRoot,[StringComparison]::OrdinalIgnoreCase) -ge 0}
  foreach($child in $children){Stop-Process -Id $child.ProcessId;$record.stoppedChildren+=@($child.ProcessId)}
  Stop-Process -Id $owned.Id;$record.status='interrupted-total-timeout';break
 }
}
if(!$owned.HasExited){[void]$owned.WaitForExit(30000)}
$owned.Refresh();$record.exitCode=if($owned.HasExited){$owned.ExitCode}else{$null}
if($record.status -eq 'running'){$record.status=if($owned.ExitCode -eq 0){'passed'}else{'failed'}}
$record.ended=Get-Date -Format o;$record | ConvertTo-Json | Set-Content "$LogRoot\process.json"
Get-Content "$LogRoot\stdout.log" -Tail 5
Write-Output "Full suite: $($record.status), exit=$($record.exitCode), metadata $LogRoot\process.json"
if($record.status -ne 'passed'){exit 1}
