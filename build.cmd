@echo off
setlocal
cd /d "%~dp0"
if not exist bin mkdir bin
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "options=/target:winexe /out:bin\Dystopian.exe"
if /i "%~1"=="test" set "options=/target:exe /out:bin\Verify.exe /define:TEST Verify.cs"
"%compiler%" /nologo /optimize+ /platform:anycpu /codepage:65001 /win32icon:art\dystopian.ico /resource:art\city.jpg,city.jpg /resource:art\actors.png,actors.png /r:System.Windows.Forms.dll /r:System.Drawing.dll %options% Game.cs Combat.cs Display.cs Audio.cs Scenes.cs Neon.cs
if errorlevel 1 exit /b 1
if /i "%~1"=="test" bin\Verify.exe
