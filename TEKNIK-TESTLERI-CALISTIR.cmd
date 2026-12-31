@echo off
setlocal
set "PYTHONUTF8=1"
cd /d "%~dp0"
title Windows ISO Downloader - Teknik Testler 3.6.17
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0TEKNIK-TESTLERI-CALISTIR.ps1" %*
set "result=%errorlevel%"
echo.
pause
exit /b %result%
