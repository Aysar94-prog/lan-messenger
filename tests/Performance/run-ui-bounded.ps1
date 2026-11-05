param(
 [Parameter(Mandatory=$true)][string]$OutputRoot,
 [string]$BaselineAssembly='',
 [int]$TimeoutSeconds=180
)
$ErrorActionPreference='Stop'
$OutputRoot=[IO.Path]::GetFullPath($OutputRoot)
New-Item -ItemType Directory -Force $OutputRoot | Out-Null
dotnet build tests/WindowsUi/WindowsUi.csproj -c Release --configfile NuGet.Config -o "$OutputRoot\bin" *> "$OutputRoot\build.log"
if($LASTEXITCODE -ne 0){throw "Windows UI build failed: $LASTEXITCODE"}
if($BaselineAssembly){
 Copy-Item -LiteralPath $BaselineAssembly -Destination "$OutputRoot\bin\LanMessenger.dll" -Force
 $symbols=[IO.Path]::ChangeExtension($BaselineAssembly,'.pdb')
 if(Test-Path -LiteralPath $symbols){Copy-Item -LiteralPath $symbols -Destination "$OutputRoot\bin\LanMessenger.pdb" -Force}
}
$arguments=@(('"'+"$OutputRoot\bin\WindowsUi.dll"+'"'),('"'+"$OutputRoot\evidence"+'"'))
$owned=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList $arguments -WindowStyle Hidden -RedirectStandardOutput "$OutputRoot\stdout.log" -RedirectStandardError "$OutputRoot\stderr.log" -PassThru
$record=@{pid=$owned.Id;assembly=(Get-FileHash "$OutputRoot\bin\LanMessenger.dll" -Algorithm SHA256).Hash;status='running';timeoutSeconds=$TimeoutSeconds;started=(Get-Date -Format o)}
$record | ConvertTo-Json | Set-Content "$OutputRoot\process.json"
if(!$owned.WaitForExit($TimeoutSeconds*1000)){
 Stop-Process -Id $owned.Id
 $owned.WaitForExit();$record.status='interrupted-timeout';$record.exitCode=$owned.ExitCode
 $record | ConvertTo-Json | Set-Content "$OutputRoot\process.json"
 Get-Content "$OutputRoot\stdout.log" -Tail 5
 Write-Output "INCOMPLETE: owned Windows UI process $($owned.Id) stopped at bounded timeout. $OutputRoot"
 exit 2
}
$record.status='completed';$record.exitCode=$owned.ExitCode
$record | ConvertTo-Json | Set-Content "$OutputRoot\process.json"
Get-Content "$OutputRoot\stdout.log" -Tail 5
if($owned.ExitCode -ne 0){throw "Windows UI failed: $($owned.ExitCode)"}
Write-Output 'PASS: complete Windows UI harness'
