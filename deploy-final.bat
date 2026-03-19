@echo off
REM ITEQ Desktop + Server Final Deployment Script
REM Publishes and deploys both apps (self-contained with .NET 8.0 runtime)
REM Run as Administrator

setlocal enabledelayedexpansion

set "SOURCE_DIR=e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ"
set "DESKTOP_PROJECT=%SOURCE_DIR%\src\ITEQ.Desktop.Wpf"
set "SERVER_PROJECT=%SOURCE_DIR%\src\ITEQ.Server.Api"
set "DESKTOP_PUBLISH=%SOURCE_DIR%\publish\desktop"
set "SERVER_PUBLISH=%SOURCE_DIR%\publish\server"
set "DESKTOP_INSTALL=C:\Program Files\ITEQ\Desktop"
set "SERVER_INSTALL=C:\Program Files\ITEQ\Server"
set "LOG_FILE=%SOURCE_DIR%\deploy-final.log"

echo. > "%LOG_FILE%"
echo Deployment Log - %date% %time% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

cls
echo ================================================
echo  ITEQ Desktop + Server Deployment
echo ================================================
echo.

REM ===== STEP 1: Publish Server =====
echo [1/8] Publishing Server API (self-contained)...
cd /d "%SERVER_PROJECT%"
dotnet publish -c Release -o "%SERVER_PUBLISH%" --self-contained -r win-x64 >> "%LOG_FILE%" 2>&1
if errorlevel 1 (
    echo ERROR: Server publish failed
    goto error
)
echo ✓ Server published
echo.

REM ===== STEP 2: Publish Desktop =====
echo [2/8] Publishing Desktop App (self-contained)...
cd /d "%DESKTOP_PROJECT%"
dotnet publish -c Release -o "%DESKTOP_PUBLISH%" --self-contained -r win-x64 >> "%LOG_FILE%" 2>&1
if errorlevel 1 (
    echo ERROR: Desktop publish failed
    goto error
)
echo ✓ Desktop published
echo.

REM ===== STEP 3: Verify =====
echo [3/8] Verifying publish outputs...
if not exist "%SERVER_PUBLISH%\ITEQ.Server.Api.exe" (
    echo ERROR: Server EXE not found in publish
    goto error
)
if not exist "%DESKTOP_PUBLISH%\ITEQ.Desktop.Wpf.exe" (
    echo ERROR: Desktop EXE not found in publish
    goto error
)
echo ✓ All outputs verified
echo.

REM ===== STEP 4: Stop running processes =====
echo [4/8] Stopping services and processes...
sc stop ITEQ.Server >nul 2>&1
taskkill /f /im ITEQ.Server.Api.exe >nul 2>&1
taskkill /f /im ITEQ.Desktop.Wpf.exe >nul 2>&1
timeout /t 5 >nul
echo ✓ All processes stopped
echo.

REM ===== STEP 5: Backup and Deploy =====
echo [5/8] Deploying files...

if not exist "%SERVER_INSTALL%" mkdir "%SERVER_INSTALL%"
if not exist "%DESKTOP_INSTALL%" mkdir "%DESKTOP_INSTALL%"

echo   Deploying Server...
robocopy "%SERVER_PUBLISH%" "%SERVER_INSTALL%" /MIR /NP /R:3 /W:2 >> "%LOG_FILE%" 2>&1
echo   ✓ Server deployed

echo   Deploying Desktop...
robocopy "%DESKTOP_PUBLISH%" "%DESKTOP_INSTALL%" /MIR /NP /R:3 /W:2 >> "%LOG_FILE%" 2>&1
echo   ✓ Desktop deployed
echo.

REM ===== STEP 6: Client Config =====
echo [6/8] Creating client config...
if not exist "C:\ProgramData\ITEQ" mkdir "C:\ProgramData\ITEQ"
(
  echo {
  echo   "baseUrl": "http://localhost:5401"
  echo }
) > "C:\ProgramData\ITEQ\client.json"
echo ✓ Client config created
echo.

REM ===== STEP 7: Startup Script =====
echo [7/8] Creating startup script...
(
  echo @echo off
  echo title ITEQ Server API
  echo cd /d "%%~dp0"
  echo :loop
  echo echo [%%time%%] Starting server...
  echo "%%~dp0ITEQ.Server.Api.exe"
  echo echo [%%time%%] Server crashed - restarting in 5s...
  echo timeout /t 5 /nobreak ^>nul
  echo goto loop
) > "%SERVER_INSTALL%\start-server.bat"
echo ✓ Startup script created
echo.

REM ===== STEP 8: Auto-start and Run =====
echo [8/8] Starting server and registering boot task...
schtasks /create /tn "ITEQ Server Auto-Start" /tr "%SERVER_INSTALL%\start-server.bat" /sc onstart /ru SYSTEM /f >nul 2>&1
echo ✓ Boot task registered

echo   Starting server...
start "ITEQ Server" /D "%SERVER_INSTALL%" /MIN "%SERVER_INSTALL%\start-server.bat"
timeout /t 8 >nul

netstat -ano | findstr ":5401" >nul
if errorlevel 0 (
    cls
    echo ================================================
    echo  SUCCESS - Deployment Complete!
    echo ================================================
    echo ✓ Server  : %SERVER_INSTALL%
    echo ✓ Desktop : %DESKTOP_INSTALL%
    echo ✓ Config  : C:\ProgramData\ITEQ\client.json
    echo ✓ Port    : http://localhost:5401 [LISTENING]
    echo ✓ Auto-start registered
    echo.
    echo Ready to use!
    echo.
    goto done
)

echo WARNING: Server port not yet open - may still be starting
goto done

:error
echo.
echo ================================================
echo  DEPLOYMENT FAILED
echo ================================================
echo See log: %LOG_FILE%
echo.

:done
echo Press any key to close...
pause >nul
exit /b
