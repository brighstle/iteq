@echo off
setlocal enabledelayedexpansion

echo.
echo ========================================
echo   ITEQ Desktop Deployment
echo ========================================
echo.

REM Define paths
set "SOURCE_DIR=e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\src\ITEQ.Desktop.Wpf"
set "BUILD_OUTPUT=%SOURCE_DIR%\bin\Release\net8.0-windows"
set "INSTALL_DIR=C:\Program Files\ITEQ\Desktop"
set "LOG_FILE=%SOURCE_DIR%\deploy.log"

REM Clear previous log
del "%LOG_FILE%" 2>nul

echo [%date% %time%] Starting deployment... > "%LOG_FILE%"

REM ===== STEP 1: BUILD =====
echo.
echo STEP 1: Building project...
echo Checking source directory: %SOURCE_DIR%
echo.

if not exist "%SOURCE_DIR%" (
    echo ERROR: Source directory not found!
    echo %SOURCE_DIR% >> "%LOG_FILE%"
    pause
    exit /b 1
)

cd /d "%SOURCE_DIR%"
echo Building in Release mode...
dotnet build -c Release 2>&1 | tee -a "%LOG_FILE%"

if errorlevel 1 (
    echo.
    echo ERROR: Build failed! Check the log file.
    echo. >> "%LOG_FILE%"
    echo BUILD FAILED >> "%LOG_FILE%"
    pause
    exit /b 1
)

echo.
echo ✓ Build successful!
echo ✓ Build successful >> "%LOG_FILE%"
echo.
pause

REM ===== STEP 2: VERIFY BUILD OUTPUT =====
echo.
echo STEP 2: Verifying build output...
echo Looking for: %BUILD_OUTPUT%
echo.

if not exist "%BUILD_OUTPUT%" (
    echo ERROR: Build output not found!
    echo Expected location: %BUILD_OUTPUT%
    echo BUILD OUTPUT NOT FOUND >> "%LOG_FILE%"
    pause
    exit /b 1
)

if not exist "%BUILD_OUTPUT%\ITEQ.Desktop.Wpf.exe" (
    echo ERROR: EXE not found in build output!
    echo EXE NOT FOUND >> "%LOG_FILE%"
    pause
    exit /b 1
)

echo ✓ Build output verified!
echo ✓ Found: ITEQ.Desktop.Wpf.exe
echo ✓ Build output verified >> "%LOG_FILE%"
echo.
pause

REM ===== STEP 3: VERIFY INSTALL DIRECTORY =====
echo.
echo STEP 3: Checking installation directory...
echo Target: %INSTALL_DIR%
echo.

if not exist "%INSTALL_DIR%" (
    echo ERROR: Installation directory not found!
    echo Please ensure the app is installed first at: %INSTALL_DIR%
    echo INSTALL DIRECTORY NOT FOUND >> "%LOG_FILE%"
    pause
    exit /b 1
)

echo ✓ Installation directory exists!
echo ✓ Installation directory verified >> "%LOG_FILE%"
echo.
pause

REM ===== STEP 4: BACKUP =====
echo.
echo STEP 4: Creating backup...

set "BACKUP_DIR=%INSTALL_DIR%_backup_%date:~10,4%%date:~4,2%%date:~7,2%_%time:~0,2%%time:~3,2%"
set "BACKUP_DIR=%BACKUP_DIR: =0%"

if exist "%INSTALL_DIR%\ITEQ.Desktop.Wpf.exe" (
    echo Backup location: %BACKUP_DIR%
    robocopy "%INSTALL_DIR%" "%BACKUP_DIR%" /E /NP >nul 2>&1
    echo ✓ Backup created!
    echo ✓ Backup: %BACKUP_DIR% >> "%LOG_FILE%"
) else (
    echo No existing installation found, skipping backup
)
echo.
pause

REM ===== STEP 5: DEPLOY =====
echo.
echo STEP 5: Deploying files...
echo Source: %BUILD_OUTPUT%
echo Destination: %INSTALL_DIR%
echo This may take a moment...
echo.

robocopy "%BUILD_OUTPUT%" "%INSTALL_DIR%" /E /NP >>"%LOG_FILE%" 2>&1

if errorlevel 8 (
    echo ERROR: Copy operation failed!
    echo COPY FAILED >> "%LOG_FILE%"
    pause
    exit /b 1
)

echo ✓ Files deployed successfully!
echo ✓ Deployment complete >> "%LOG_FILE%"
echo.

REM ===== COMPLETE =====
echo.
echo ========================================
echo   ✓ DEPLOYMENT SUCCESSFUL!
echo ========================================
echo.
echo Next steps:
echo 1. Close ITEQ Desktop if it's running
echo 2. Launch the application
echo.
if exist "%BACKUP_DIR%" (
    echo Backup saved at: %BACKUP_DIR%
    echo.
)
echo Log file: %LOG_FILE%
echo.
pause
