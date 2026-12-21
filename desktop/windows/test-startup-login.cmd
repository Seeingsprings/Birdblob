@echo off
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0test-startup-login.ps1"
pause
