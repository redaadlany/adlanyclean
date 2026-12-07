@echo off
title Adlany's Clean - uninstall
taskkill /im AdlanysClean.exe /f >nul 2>&1
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Adlany's Clean.lnk" >nul 2>&1
rmdir /s /q "%LOCALAPPDATA%\Programs\AdlanysClean" >nul 2>&1
reg delete "HKCU\Software\AdlanysClean" /f >nul 2>&1
echo.
echo   Adlany's Clean is removed. (Your Undo history stays in %LOCALAPPDATA%\AdlanysClean)
echo.
pause
