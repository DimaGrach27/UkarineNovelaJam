@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0SteamPipe.ps1" %*
exit /b %errorlevel%
