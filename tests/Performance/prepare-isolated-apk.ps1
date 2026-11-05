param(
 [Parameter(Mandatory=$true)][string]$Apk,
 [Parameter(Mandatory=$true)][string]$OutputRoot,
 [string]$PackageName='net.lanmsg.chat.performance',
 [string]$SdkRoot='D:\BuildCache\android-sdk',
 [string]$JdkRoot='C:\Program Files (x86)\Android\openjdk\jdk-17.0.14'
)
$ErrorActionPreference='Stop'
$Apk=[IO.Path]::GetFullPath($Apk);$OutputRoot=[IO.Path]::GetFullPath($OutputRoot)
New-Item -ItemType Directory -Force $OutputRoot | Out-Null
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$manifest=[IO.File]::ReadAllText("$root\android\AndroidManifest.xml")
$manifest=$manifest.Replace('package="net.lanmsg.chat"',"package=`"$PackageName`"").Replace('android:name=".','android:name="net.lanmsg.chat.').Replace('android:authorities="net.lanmsg.chat.camera"',"android:authorities=`"$PackageName.camera`"").Replace('android:label="LAN Messenger"','android:label="LAN Messenger Performance"')
[IO.File]::WriteAllText("$OutputRoot\AndroidManifest.xml",$manifest)
$bt="$SdkRoot\build-tools\35.0.0"
& "$bt\aapt.exe" package -f -M "$OutputRoot\AndroidManifest.xml" -S "$root\android\res" -I "$SdkRoot\platforms\android-34\android.jar" -F "$OutputRoot\manifest.apk"
if($LASTEXITCODE -ne 0){throw 'Isolated manifest compilation failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$original=[IO.Compression.ZipFile]::OpenRead($Apk);$manifestZip=[IO.Compression.ZipFile]::OpenRead("$OutputRoot\manifest.apk")
$dest=[IO.Compression.ZipFile]::Open("$OutputRoot\unsigned.apk",[IO.Compression.ZipArchiveMode]::Create)
try{
 foreach($entry in $original.Entries){
  if($entry.FullName -eq 'AndroidManifest.xml' -or $entry.FullName.StartsWith('META-INF/')){continue}
  $compression=if($entry.FullName -eq 'resources.arsc'){[IO.Compression.CompressionLevel]::NoCompression}else{[IO.Compression.CompressionLevel]::Optimal}
  $copy=$dest.CreateEntry($entry.FullName,$compression);$inputStream=$entry.Open();$outputStream=$copy.Open()
  try{$inputStream.CopyTo($outputStream)}finally{$inputStream.Dispose();$outputStream.Dispose()}
 }
 $entry=$manifestZip.GetEntry('AndroidManifest.xml');$copy=$dest.CreateEntry('AndroidManifest.xml');$inputStream=$entry.Open();$outputStream=$copy.Open()
 try{$inputStream.CopyTo($outputStream)}finally{$inputStream.Dispose();$outputStream.Dispose()}
}finally{$dest.Dispose();$manifestZip.Dispose();$original.Dispose()}
& "$bt\zipalign.exe" -f -p 4 "$OutputRoot\unsigned.apk" "$OutputRoot\aligned.apk"
if($LASTEXITCODE -ne 0){throw 'Isolated APK alignment failed'}
$key=[IO.Path]::GetFullPath("$root\..\tools\private\development.keystore")
& "$JdkRoot\bin\java.exe" -jar "$bt\lib\apksigner.jar" sign --ks $key --ks-pass pass:android --key-pass pass:android --out "$OutputRoot\isolated.apk" "$OutputRoot\aligned.apk"
if($LASTEXITCODE -ne 0){throw 'Isolated APK signing failed'}
Write-Output "Isolated test APK: $OutputRoot\isolated.apk ($PackageName). Application bytecode retained from $Apk."
