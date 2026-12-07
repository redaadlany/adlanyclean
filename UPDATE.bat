@echo off
setlocal
title Adlany's Clean - Mise a jour depuis GitHub
echo.
echo  Telechargement de la derniere version d'Adlany's Clean depuis GitHub...
set "TMPD=%TEMP%\adlanysclean-update"
if exist "%TMPD%" rmdir /s /q "%TMPD%"
mkdir "%TMPD%"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing 'https://github.com/redaadlany/adlanyclean/archive/refs/heads/main.zip' -OutFile '%TMPD%\a.zip'; Expand-Archive -Force '%TMPD%\a.zip' '%TMPD%'"
if not exist "%TMPD%\adlanyclean-main\INSTALL.bat" (
  echo  Le telechargement n'a pas marche. Verifie internet et reessaie.
  pause
  exit /b 1
)
call "%TMPD%\adlanyclean-main\INSTALL.bat"
