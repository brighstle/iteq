@echo off
setlocal enabledelayedexpansion

echo.
echo ================================================
echo ITEQ Desktop + Server Deployment (Fixed)
echo ================================================
echo.

set SCRIPT_DIR=%~dp0
set SLN_PATH=%SCRIPT_DIR%ITEQ.sln
set LOG_FILE=%SCRIPT_DIR%deploy-server-desktop.log

echo Deployment Log - %date% %time% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

REM Build Server API
echo [1/4] Building Server API...
dotnet build "%SLN_PATH%" -c Release -p:UseAppHost=true --project "%SCRIPT_DIR%src\ITEQ.Server.Api\ITEQ.Server.Api.csproj" >> "%LOG_FILE%" 2>&1
if !errorlevel! neq 0 (
    echo ERROR: Server build failed
    goto :error
)
echo [1/4] Server API built successfully

REM Build Desktop App
echo [2/4] Building Desktop WPF App...
dotnet build "%SLN_PATH%" -c Release -p:UseAppHost=true --project "%SCRIPT_DIR%src\ITEQ.Desktop.Wpf\ITEQ.Desktop.Wpf.csproj" >> "%LOG_FILE%" 2>&1
if !errorlevel! neq 0 (
    echo ERROR: Desktop build failed
    goto :error
)
echo [2/4] Desktop WPF built successfully

REM Publish Server
echo [3/4] Publishing Server API (self-contained)...
dotnet publish "%SLN_PATH%" -c Release -p:PublishSingleFile=true --self-contained -r win-x64 --project "%SCRIPT_DIR%src\ITEQ.Server.Api\ITEQ.Server.Api.csproj" -o "C:\Program Files\ITEQ\Server\" >> "%LOG_FILE%" 2>&1
if !errorlevel! neq 0 (
    echo ERROR: Server publish failed
    goto :error
)
echo [3/4] Server published to C:\Program Files\ITEQ\Server\

REM Publish Desktop
echo [4/4] Publishing Desktop App (self-contained)...
dotnet publish "%SLN_PATH%" -c Release -p:PublishSingleFile=true --self-contained -r win-x64 --project "%SCRIPT_DIR%src\ITEQ.Desktop.Wpf\ITEQ.Desktop.Wpf.csproj" -o "C:\Program Files\ITEQ\Desktop\" >> "%LOG_FILE%" 2>&1
if !errorlevel! neq 0 (
    echo ERROR: Desktop publish failed
    goto :error
)
echo [4/4] Desktop published to C:\Program Files\ITEQ\Desktop\

REM Create client config
echo Creating client.json configuration...
if not exist "C:\ProgramData\ITEQ" mkdir "C:\ProgramData\ITEQ"
(
    echo {
    echo   "baseUrl": "http://localhost:5401"
    echo }
) > "C:\ProgramData\ITEQ\client.json"
echo Client config created at C:\ProgramData\ITEQ\client.json

echo.
echo ================================================
echo DEPLOYMENT SUCCESSFUL
echo ================================================
echo Server: C:\Program Files\ITEQ\Server\ITEQ.Server.Api.exe
echo Desktop: C:\Program Files\ITEQ\Desktop\ITEQ.Desktop.Wpf.exe
echo Config: C:\ProgramData\ITEQ\client.json
echo Log: %LOG_FILE%
echo.
pause
exit /b 0

:error
echo.
echo ================================================
echo DEPLOYMENT FAILED
echo ================================================
echo See log: %LOG_FILE%
echo.
pause
exit /b 1
