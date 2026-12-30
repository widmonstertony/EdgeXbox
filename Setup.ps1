param([switch]$CheckOnly,[switch]$Remove,[switch]$PayloadTest)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[System.Text.UTF8Encoding]::new($false)
if(![Environment]::Is64BitProcess){throw 'Use 64-bit Windows PowerShell.'}
$bin=Join-Path $PSScriptRoot 'bin'
$target=Join-Path $env:LOCALAPPDATA 'EdgeXboxPortable'
$exe=Join-Path $target 'EdgeXbox.exe'
$reconnect=Join-Path $target 'EdgeReconnect.exe'
$h=Join-Path $env:ProgramFiles 'Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe'
$bridge=Join-Path $env:ProgramFiles 'PadSense\padsense.exe'
$links=Join-Path ([Environment]::GetFolderPath('Startup')) 'EdgeXbox Portable.lnk'
$linkr=Join-Path ([Environment]::GetFolderPath('Startup')) 'EdgeXbox Reconnect.lnk'
$files=@('EdgeXbox.exe','EdgeReconnect.exe','Nefarius.ViGEm.Client.dll')
if($PayloadTest){
 foreach($n in ($files+@('DetectEdge.exe'))){if(!(Test-Path -LiteralPath "$bin\$n" -PathType Leaf)){throw "Missing payload $n"}}
 Write-Host 'Payload OK'
 return
}
$sh=New-Object -ComObject WScript.Shell
function Invoke-Visibility([string[]]$Commands){
 $result=& $h @Commands
 if($LASTEXITCODE -ne 0){throw "HidHide failed: $($Commands[0])"}
 return $result
}
function Test-Listed($List,$Entry){
 return @($List) -contains $Entry
}
function Write-StartupLink($Path,$Application){
 $lnk=$sh.CreateShortcut($Path);$lnk.TargetPath=$Application;$lnk.WorkingDirectory=$target;$lnk.Save()
}
function Test-Worker {
 return @(Get-Process -Name EdgeXbox,EdgeReconnect -ErrorAction SilentlyContinue |Where-Object {$_.Path -in @($exe,$reconnect)}).Count -gt 0
}
function Remove-LocalSetup {
 if(!(Test-Path -LiteralPath "$target\EdgeXbox.install")){throw 'No portable installation marker.'}
 if((Get-Item -LiteralPath $target).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected install directory.'}
 if(Get-Process EdgeXbox -ErrorAction SilentlyContinue|Where-Object Path -eq $exe){
  Start-Process -FilePath $exe -ArgumentList 'quit' -WorkingDirectory $target -WindowStyle Hidden -Wait
 }
 [IO.File]::WriteAllText("$target\stop-reconnect",'stop')
 for($i=0;$i -lt 60 -and (Test-Worker);$i++){Start-Sleep -Milliseconds 250}
 if((Test-Worker) -or (Test-Path "$target\edge-hidden")){throw 'Wait for the Sony interface to be released. Retry removal.'}
 foreach($p in $links,$linkr){
  if((Test-Path -LiteralPath $p) -and $sh.CreateShortcut($p).TargetPath -in @($exe,$reconnect)){Remove-Item -LiteralPath $p}
 }
 $prior=Get-Content -LiteralPath "$target\EdgeXbox.install" -Encoding UTF8
 foreach($x in $exe,$reconnect){
  if(!(Test-Listed $prior ('--app-reg "'+$x+'"')) -and (Test-Listed (Invoke-Visibility @('--app-list')) ('--app-reg "'+$x+'"'))){Invoke-Visibility @('--app-unreg',$x)|Out-Null}
 }
 foreach($n in ($files+@('devices.txt','request.txt','stop-reconnect','sony-mode','EdgeXbox.install'))){
  $path=Join-Path $target $n
  if(Test-Path -LiteralPath $path -PathType Leaf){Remove-Item -LiteralPath $path}
 }
 Write-Host 'EdgeXbox Portable removed. Local logs and PadSense remain.'
}
if($Remove -and $CheckOnly){throw 'Choose only one mode.'}
if(!(Test-Path -LiteralPath $h)){throw 'Install HidHide in its default directory first.'}
if($Remove){Remove-LocalSetup;return}
foreach($n in ($files+@('DetectEdge.exe'))){if(!(Test-Path -LiteralPath "$bin\$n")){throw 'Use the Windows release zip or run Build.ps1 first.'}}
if(!(Test-Path -LiteralPath $bridge) -or !(Get-Process padsense -ErrorAction SilentlyContinue|Where-Object Path -eq $bridge)){throw 'Start PadSense in the default location and connect one Bluetooth Edge.'}
foreach($driver in 'ViGEmBus','HidHide','usbip2_ude'){
 if((Get-Service $driver -ErrorAction SilentlyContinue).Status -ne 'Running'){throw "Driver is missing or stopped: $driver"}
}
$pair=@(& "$bin\DetectEdge.exe")
if($LASTEXITCODE -or $pair.Count -ne 2){throw 'Device detection failed. Check the Bluetooth connection and PadSense.'}
$pair=@($pair[0].ToUpperInvariant(),$pair[1].ToUpperInvariant())
$vis=Invoke-Visibility @('--cloak-state','--inv-state','--dev-list','--app-list')
if($vis -notcontains '--cloak-on' -or $vis -notcontains '--inv-off' -or $vis -notcontains ('--dev-hide "'+$pair[0]+'"') -or $vis -notcontains ('--app-reg "'+$bridge+'"')){throw 'Check HidHide and PadSense. The physical Edge must already be hidden by PadSense.'}
$busy=($vis -contains ('--dev-hide "'+$pair[1]+'"')) -or (Get-Process EdgeXbox,EdgeReconnect -ErrorAction SilentlyContinue)
Write-Host 'Detected one Bluetooth Edge, its USBIP device and all required drivers.'
if($CheckOnly){
 if($busy){Write-Host 'Existing mapper active or virtual pad hidden. A second installation would be blocked.'}
 Write-Host 'Read-only check completed.';return
}
if($busy){throw 'Stop the previous mapper and restore the virtual Sony pad first.'}
if((Test-Path $links) -or (Test-Path $linkr)){throw 'Existing startup entries. Remove the previous portable installation first.'}
if(Test-Path -LiteralPath $target){
 if(((Get-Item -LiteralPath $target).Attributes -band [IO.FileAttributes]::ReparsePoint) -or @(Get-ChildItem -LiteralPath $target -Force|Where-Object Name -notin @('EdgeXbox.log','EdgeReconnect.log')).Count){throw 'Install directory already in use. Remove the old installation first.'}
}
New-Item -ItemType Directory -Path $target -Force|Out-Null
$known=@('EdgeXboxPortable v1')
foreach($x in $exe,$reconnect){$entry='--app-reg "'+$x+'"';if($vis -contains $entry){$known+=$entry}}
$known|Set-Content -LiteralPath "$target\EdgeXbox.install" -Encoding UTF8
try{
 foreach($n in $files){Copy-Item -LiteralPath "$bin\$n" -Destination $target}
 $pair|Set-Content -LiteralPath "$target\devices.txt" -Encoding ASCII
 foreach($x in $exe,$reconnect){
  $entry='--app-reg "'+$x+'"'
  if($known -notcontains $entry){Invoke-Visibility @('--app-reg',$x)|Out-Null}
  if(!(Test-Listed (Invoke-Visibility @('--app-list')) $entry)){throw 'HidHide did not confirm the application entry.'}
 }
 foreach($x in $reconnect,$exe){
  $arg=if($x -eq $exe){'sample'}else{'--check'}
  $probe=Start-Process -FilePath $x -ArgumentList $arg -WorkingDirectory $target -Wait -PassThru -WindowStyle Hidden
  if($probe.ExitCode){throw "Controller input check failed for $x. Keep the Edge connected."}
 }
 Write-StartupLink $linkr $reconnect
 Write-StartupLink $links $exe
 foreach($x in $reconnect,$exe){Start-Process -FilePath $x -WorkingDirectory $target -WindowStyle Hidden}
 Start-Sleep -Seconds 2
 foreach($x in $reconnect,$exe){if(!(Get-Process EdgeXbox,EdgeReconnect -ErrorAction SilentlyContinue|Where-Object Path -eq $x)){throw "Startup failed for $x"}}
 Write-Host 'Installed. Keep PadSense running. Right-click Edge Xbox in the tray to change modes.'
}catch{Write-Warning $_.Exception.Message;Remove-LocalSetup;throw}
