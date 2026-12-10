@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo ERROR: .NET Framework C# compiler was not found.
  echo Use a Windows 10/11 PC with .NET Framework 4.5 or newer.
  exit /b 2
)
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /langversion:5 /out:LunaDeskPet.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:assets\pet.ico /resource:assets\idle.png,pet.idle /resource:assets\happy.png,pet.happy /resource:assets\sleep.png,pet.sleep /resource:assets\run.png,pet.run /resource:assets\scout.png,pet.scout /resource:assets\bow.png,pet.bow /resource:assets\track.png,pet.track /resource:assets\high.png,pet.high /resource:assets\low.png,pet.low LunaDeskPet.cs
if errorlevel 1 exit /b 1
echo Built LunaDeskPet.exe
exit /b 0
