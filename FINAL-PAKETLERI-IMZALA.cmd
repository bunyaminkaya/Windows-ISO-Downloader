@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0DORT-PAKETI-IMZALA.ps1"
if errorlevel 1 (echo Imzalama tamamlanamadi. & pause & exit /b 1)
echo Dort .zip.sig dosyasini ChatGPTye gonderin.
explorer.exe "%~dp0IMZALANACAK-PAKETLER"
pause
