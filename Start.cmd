@echo off
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
set "WPF=%FW%\WPF"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0BuildIcon.ps1"
if errorlevel 1 (pause & exit /b 1)
"%FW%\csc.exe" /nologo /target:winexe /platform:x86 /codepage:65001 /win32icon:ABCInput.ico /out:ABCInput.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:"%WPF%\UIAutomationClient.dll" /r:"%WPF%\UIAutomationTypes.dll" /r:"%WPF%\WindowsBase.dll" "Program.cs" "UpdateAgent.cs"
if errorlevel 1 (pause & exit /b 1)
"%FW%\csc.exe" /nologo /target:winexe /platform:x86 /codepage:65001 /out:ABCUpdater.exe "ABCUpdater.cs"
if errorlevel 1 (pause & exit /b 1)
start "" "%~dp0ABCInput.exe"
