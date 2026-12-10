@echo off
setlocal
cd /d "%~dp0"
call build.cmd
if errorlevel 1 (
  echo Build failed. See the messages above.
  pause
  exit /b 1
)
start "LunaDeskPet" "%~dp0LunaDeskPet.exe"
exit /b 0
