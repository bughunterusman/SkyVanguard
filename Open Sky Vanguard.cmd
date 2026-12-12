@echo off
setlocal
set "JET_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe"
if not exist "%JET_EDITOR%" (
  echo Open this folder in Unity Hub with Editor 6000.6.4f1.
  pause
  exit /b 1
)
if not exist "%~dp0Temp" mkdir "%~dp0Temp"
echo open>"%~dp0Temp\SkyVanguard.open"
if exist "%~dp0Temp\UnityLockfile" (
  timeout /t 2 /nobreak >nul
  if not exist "%~dp0Temp\SkyVanguard.open" exit /b 0
)
start "" "%JET_EDITOR%" -projectPath "%~dp0."
