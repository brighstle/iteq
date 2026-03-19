@echo off
REM Deploy server files with admin privileges

setlocal enabledelayedexpansion

set "SOURCE=e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\publish\server"
set "DEST=C:\Program Files\ITEQ\Server"

echo.
echo Deploying Server Files
echo Source: %SOURCE%
echo Dest:   %DEST%
echo.

REM Stop the server
echo [1/3] Stopping server...
taskkill /f /im ITEQ.Server.Api.exe >nul 2>&1
timeout /t 3 >nul
echo Done.
echo.

REM Deploy files
echo [2/3] Copying files...
robocopy "%SOURCE%" "%DEST%" /MIR /R:2 /W:1 /NP
if errorlevel 8 (
    echo ERROR: Deployment failed
    pause
    exit /b 1
)
echo Done.
echo.

REM Start server
echo [3/3] Starting server...
start "ITEQ Server" /D "%DEST%" /MIN "%DEST%\ITEQ.Server.Api.exe"
timeout /t 5 >nul
echo Server started.
echo.

echo ================================================
echo  Deployment Complete!
echo ================================================
echo.
pause
