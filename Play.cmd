@echo off
setlocal
set "GAME=%~dp0Builds\Windows\Sky Vanguard.exe"
if not exist "%GAME%" (
  echo Build the Windows player from the Sky Vanguard menu in Unity first.
  pause
  exit /b 1
)
start "" /D "%~dp0Builds\Windows" "%GAME%"
