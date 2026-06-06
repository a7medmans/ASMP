@echo off
title ASMP Dev Launcher
cd /d "%~dp0"

echo Starting frontend on http://localhost:3000 ...
start "ASMP Web" cmd /k "cd /d %~dp0..\frontend\web && npm run dev"

echo Requesting admin to disable SAC and start API...
powershell -ExecutionPolicy Bypass -Command "Start-Process powershell -Verb RunAs -ArgumentList '-ExecutionPolicy Bypass -NoExit -File \"\"%~dp0disable-sac-and-start-api.ps1\"\"'"

echo.
echo If UAC appeared, click Yes. API window will open separately.
pause
