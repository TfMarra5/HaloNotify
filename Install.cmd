@echo off
setlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -File "%~dp0install.ps1"
if errorlevel 1 (
  echo Installation did not complete. Check the message above.
  pause
  exit /b 1
)
