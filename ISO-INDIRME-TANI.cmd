@echo off
setlocal
cd /d "%~dp0"
title Windows ISO Downloader - ISO diagnostic
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0ISO-INDIRME-TANI.ps1" %*
set "result=%errorlevel%"
echo.
pause
exit /b %result%
