@echo off
cd /d "%~dp0.."
if not exist ".env" (
  powershell -NoProfile -File "scripts\setup-local.ps1"
  if errorlevel 1 exit /b 1
)
docker compose up -d --build
if errorlevel 1 exit /b 1
start "" "http://localhost:4100"
