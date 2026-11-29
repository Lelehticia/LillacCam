@echo off
setlocal
cd /d "%~dp0"
if not exist "LillacCam.exe" (
    call "%~dp0Compilar.cmd"
    if errorlevel 1 exit /b 1
)
start "" "%~dp0LillacCam.exe"
exit /b 0
