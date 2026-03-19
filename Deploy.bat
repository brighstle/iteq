@echo off
REM ============================================
REM ITEQ Desktop WPF Application Deployment Script
REM ============================================
REM This script builds the application and deploys it to Program Files

setlocal enabledelayedexpansion

REM Create log file
set "LOG_FILE=%~dp0Deploy_Log.txt"
echo. > "%LOG_FILE%"
echo Deployment Log - %date% %time% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

echo.
echo %BLUE%========================================%RESET%
echo %BLUE%  ITEQ Desktop Deployment Script%RESET%
echo %BLUE%========================================%RESET%
echo.

REM Define paths
set "SOURCE_DIR=e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\src\ITEQ.Desktop.Wpf"
set "BUILD_OUTPUT=%SOURCE_DIR%\bin\Release\net8.0-windows"
set "INSTALL_DIR=C:\Program Files\ITEQ\Desktop"

REM Check if source directory exists
if not exist "%SOURCE_DIR%" (
    echo %RED%ERROR: Source directory not found: %SOURCE_DIR%%RESET%
    pause
    exit /b 1
)

echo %YELLOW%Step 1: Building the project in Release mode...%RESET%
echo Source: %SOURCE_DIR%
echo.

cd /d "%SOURCE_DIR%"
dotnet build -c Release

if errorlevel 1 (
    echo.
    echo %RED%ERROR: Build failed!%RESET%
    pause
    exit /b 1
)

echo.
echo %GREEN%✓ Build completed successfully%RESET%
echo.

REM Check if build output exists
if not exist "%BUILD_OUTPUT%" (
    echo %RED%ERROR: Build output not found: %BUILD_OUTPUT%%RESET%
    pause
    exit /b 1
)

echo %YELLOW%Step 2: Preparing to copy files to installation directory...%RESET%
echo Installation directory: %INSTALL_DIR%
echo.

REM Check if install directory exists
if not exist "%INSTALL_DIR%" (
    echo %RED%ERROR: Installation directory not found: %INSTALL_DIR%%RESET%
    echo Please ensure the application is installed first.
    pause
    exit /b 1
)

REM Check admin rights
net session >nul 2>&1
if errorlevel 1 (
    echo %YELLOW%Note: Admin rights are recommended for copying to Program Files%RESET%
    echo Please run this script as Administrator for best results.
    echo.
    set /p "CONTINUE=Continue anyway? (Y/N): "
    if /i not "!CONTINUE!"=="Y" (
        echo Deployment cancelled.
        pause
        exit /b 0
    )
)

echo.
echo %YELLOW%Step 3: Backing up current installation...%RESET%
set "BACKUP_DIR=%INSTALL_DIR%_backup_%date:~10,4%%date:~4,2%%date:~7,2%_%time:~0,2%%time:~3,2%%time:~6,2%"
set "BACKUP_DIR=%BACKUP_DIR: =0%"

if exist "%INSTALL_DIR%\ITEQ.Desktop.Wpf.exe" (
    echo Creating backup at: %BACKUP_DIR%
    robocopy "%INSTALL_DIR%" "%BACKUP_DIR%" /E /NP >nul 2>&1
    if errorlevel 1 (
        echo %YELLOW%WARNING: Backup creation had issues, but continuing...%RESET%
    ) else (
        echo %GREEN%✓ Backup created successfully%RESET%
    )
) else (
    echo %YELLOW%No existing installation found, skipping backup%RESET%
)

echo.
echo %YELLOW%Step 4: Copying new files to installation directory...%RESET%
echo Source: %BUILD_OUTPUT%
echo Destination: %INSTALL_DIR%
echo.

robocopy "%BUILD_OUTPUT%" "%INSTALL_DIR%" /E /NP

if errorlevel 0 (
    echo.
    echo %GREEN%✓ Files copied successfully%RESET%
) else (
    echo.
    echo %YELLOW%WARNING: Copy operation completed with warnings%RESET%
)

echo.
echo %BLUE%========================================%RESET%
echo %GREEN%✓ Deployment completed!%RESET%
echo %BLUE%========================================%RESET%
echo.
echo Next steps:
echo 1. Close the ITEQ Desktop application if it's running
echo 2. Launch the application from: %INSTALL_DIR%\ITEQ.Desktop.Wpf.exe
echo.
if exist "%BACKUP_DIR%" (
    echo Backup location (if needed): %BACKUP_DIR%
    echo.
)
echo.
pause
