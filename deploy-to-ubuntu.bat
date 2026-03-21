@echo off
REM ITEQ Deploy to Ubuntu Server (Batch Wrapper)
REM Calls the PowerShell deployment script

setlocal enabledelayedexpansion

REM Check if PowerShell is available
powershell -Command "exit" >nul 2>&1
if errorlevel 1 (
    echo ERROR: PowerShell is required but not available
    pause
    exit /b 1
)

REM Run the deployment script
echo Launching ITEQ Ubuntu Deployment...
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0deploy-to-ubuntu.ps1"

if errorlevel 1 (
    echo.
    echo Deployment failed. Check the errors above.
    pause
    exit /b 1
)

exit /b 0
