@echo off
cd /d "%~dp0"
if not exist "bin\EdgeXbox-Setup.exe" (
  echo Download EdgeXbox-Setup.exe from Releases or build the source with Build.ps1 first.
  pause
  exit /b 1
)
"bin\EdgeXbox-Setup.exe"
