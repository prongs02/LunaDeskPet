@echo off
setlocal
cd /d "%~dp0"
call build.cmd
if errorlevel 1 (
  pause
  exit /b 1
)
start "" /wait "%~dp0LunaDeskPet.exe" --self-test
set "RESULT=%ERRORLEVEL%"
if exist self-test-result.txt type self-test-result.txt
echo.
pause
exit /b %RESULT%
