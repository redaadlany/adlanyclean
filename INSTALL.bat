@echo off
setlocal
title Adlany's Clean - install
cd /d "%~dp0"
echo.
echo   Adlany's Clean - building and installing...
echo.
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FW%\csc.exe" (
  echo   .NET Framework 4 was not found on this PC.
  pause
  exit /b 1
)
set "OUT=%LOCALAPPDATA%\Programs\AdlanysClean"
if not exist "%OUT%" mkdir "%OUT%"
taskkill /im AdlanysClean.exe /f >nul 2>&1

echo   Step 1/2: building...
"%FW%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:src\icon.ico /out:"%OUT%\AdlanysClean.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.VisualBasic.dll src\*.cs > "%~dp0build-log.txt" 2>&1
if errorlevel 1 (
  echo.
  echo   Build failed. Send the file build-log.txt to Claude.
  start "" notepad "%~dp0build-log.txt"
  pause
  exit /b 1
)

echo   Step 2/2: Start menu shortcut...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Programs')+'\Adlany''s Clean.lnk'); $s.TargetPath='%OUT%\AdlanysClean.exe'; $s.Save()" >nul 2>&1
start "" "%OUT%\AdlanysClean.exe"
echo.
echo   Done! Find it later in the Start menu: "Adlany's Clean".
echo.
pause
