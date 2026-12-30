param([string]$Package)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'bin'
$src=Join-Path $PSScriptRoot 'src'
$cs=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$win=Join-Path $env:windir 'System32\WinMetadata\Windows.Gaming.winmd'
if(![Environment]::Is64BitProcess){throw 'Run in x64 Windows PowerShell.'}
New-Item -ItemType Directory -Force -Path $bin|Out-Null
$name='nefarius.vigem.client.1.21.256.nupkg'
if(!$Package){
 $Package=Join-Path $bin $name
 if(!(Test-Path -LiteralPath $Package)){
  Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/nefarius.vigem.client/1.21.256/$name" -OutFile $Package
 }
}
if((Get-FileHash -LiteralPath $Package).Hash -ne 'FF460031B33E0882CD1166FE2D072D0FE97578480C61ED85DCCFA6C930FDB55E'){throw 'Unexpected NuGet package hash'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
try{[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('lib/netstandard2.0/Nefarius.ViGEm.Client.dll'),"$bin\Nefarius.ViGEm.Client.dll",$true)}finally{$zip.Dispose()}
foreach($app in 'DetectEdge','EdgeReconnect','EdgeXbox'){
 $opts=@('/nologo','/platform:x64','/optimize+','/codepage:65001',"/out:$bin\$app.exe")
 if($app -eq 'DetectEdge'){$opts+='/define:DISCOVERY'}else{$opts+=@('/target:winexe',"$src\$app.cs")}
 if($app -eq 'EdgeXbox'){$opts+=@("/r:$cs\netstandard.dll","/r:$cs\System.Runtime.WindowsRuntime.dll","/r:$win","/r:$bin\Nefarius.ViGEm.Client.dll",'/r:System.Windows.Forms.dll','/r:System.Drawing.dll')}
 & "$cs\csc.exe" @opts "$src\EdgePair.cs"
 if($LASTEXITCODE){throw "Compile failed for $app"}
 if($app -ne 'DetectEdge'){
   $t=Start-Process -FilePath "$bin\$app.exe" -ArgumentList 'test' -WindowStyle Hidden -Wait -PassThru
   if($t.ExitCode){throw "Test failed for $app"}
 }
}
Write-Host 'Build and mapping tests passed.'
