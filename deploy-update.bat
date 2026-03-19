@echo off
setlocal enabledelayedexpansion

echo ================================================
echo  ITEQ Desktop + Server Update Script
echo  Run this as Administrator
echo ================================================
echo.

set "SOURCE_DIR=e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ"
set "DESKTOP_PROJECT=%SOURCE_DIR%\src\ITEQ.Desktop.Wpf"
set "DESKTOP_BUILD=%DESKTOP_PROJECT%\bin\Release\net8.0-windows"
set "DESKTOP_INSTALL=C:\Program Files\ITEQ\Desktop"
set "LOG_FILE=%SOURCE_DIR%\deploy-update.log"

echo. > "%LOG_FILE%"
echo Deployment Log - %date% %time% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

:: Step 1: Build Desktop App
echo [1/6] Building ITEQ Desktop WPF application...
cd /d "%DESKTOP_PROJECT%"
echo Building from: %DESKTOP_PROJECT%
echo.
dotnet build -c Release
if errorlevel 1 (
    echo.
    echo ERROR: Build failed!
    echo Deployment cancelled.
    pause
    exit /b 1
)
echo.
echo ✓ Build successful!
echo Press a key to continue...
pause >nul

:: Step 2: Verify build output
echo.
echo [2/6] Verifying build output...
if not exist "%DESKTOP_BUILD%" (
    echo ERROR: Build output not found at %DESKTOP_BUILD%
    pause
    exit /b 1
)
if not exist "%DESKTOP_BUILD%\ITEQ.Desktop.Wpf.exe" (
    echo ERROR: EXE not found in build output!
    pause
    exit /b 1
)
echo ✓ Build output verified!

:: Step 3: Stop running instances
echo [3/6] Stopping ITEQ Server service...
sc stop ITEQ.Server >nul 2>&1
timeout /t 2 /nobreak >nul

echo [3/6] Closing ITEQ Desktop app if open...
taskkill /f /im ITEQ.Desktop.Wpf.exe >nul 2>&1
timeout /t 1 /nobreak >nul

:: Step 4: Create backup
echo [4/6] Creating backup...
set "BACKUP_DIR=%DESKTOP_INSTALL%_backup_%date:~10,4%%date:~4,2%%date:~7,2%_%time:~0,2%%time:~3,2%"
set "BACKUP_DIR=%BACKUP_DIR: =0%"

if exist "%DESKTOP_INSTALL%\ITEQ.Desktop.Wpf.exe" (
    robocopy "%DESKTOP_INSTALL%" "%BACKUP_DIR%" /E /NP >nul 2>&1
    echo ✓ Backup created: %BACKUP_DIR%
) else (
    echo (No existing installation to backup)
)

:: Step 5: Deploy Desktop files
echo [5/6] Deploying updated desktop app...
robocopy "%DESKTOP_BUILD%" "%DESKTOP_INSTALL%" /E /NP >> "%LOG_FILE%" 2>&1
if errorlevel 8 (
    echo ERROR: Deployment failed!
    pause
    exit /b 1
)
echo ✓ Desktop app deployed!

:: Step 6: Start service
echo [6/6] Starting ITEQ Server service...
sc start ITEQ.Server >nul 2>&1
timeout /t 3 /nobreak >nul

:: Verify
sc query ITEQ.Server | find "RUNNING" >nul
if %errorlevel% equ 0 (
    echo.
    echo ================================================
    echo  SUCCESS - Update Complete!
    echo  ✓ Desktop app deployed to %DESKTOP_INSTALL%
    echo  ✓ ITEQ Server is running
    echo ================================================
    echo.
    echo You can now launch the desktop app.
) else (
    echo.
    echo WARNING: Server may not have started.
    echo Check Services (services.msc) manually.
)

echo.
echo Log file: %LOG_FILE%
echo.
pause
