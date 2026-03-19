@echo off
setlocal

echo ================================================
echo  ITEQ Build + Deploy Script
echo  Run this as Administrator
echo ================================================
echo.

:: Project root (adjust if you move the folder)
set ROOT=E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ
set SERVER_SRC=%ROOT%\src\ITEQ.Server.Api
set DESKTOP_SRC=%ROOT%\src\ITEQ.Desktop.Wpf
set SERVER_OUT=%ROOT%\publish\server
set DESKTOP_OUT=%ROOT%\publish\desktop
set SERVER_DEST=C:\Program Files\ITEQ\Server
set DESKTOP_DEST=C:\Program Files\ITEQ\Desktop

:: ---- 1. Build Server ----
echo [1/6] Publishing API server...
dotnet publish "%SERVER_SRC%" -c Release -r win-x64 --self-contained false -o "%SERVER_OUT%" /p:PublishSingleFile=false
if %errorlevel% neq 0 (
    echo ERROR: Server publish failed.
    pause
    exit /b 1
)

:: ---- 2. Build Desktop ----
echo [2/6] Publishing desktop app...
dotnet publish "%DESKTOP_SRC%" -c Release -r win-x64 --self-contained true -o "%DESKTOP_OUT%"
if %errorlevel% neq 0 (
    echo ERROR: Desktop publish failed.
    pause
    exit /b 1
)

:: ---- 3. Stop service and kill desktop ----
echo [3/6] Stopping ITEQ Server service...
sc stop ITEQ.Server >nul 2>&1
timeout /t 4 /nobreak >nul

echo [4/6] Closing ITEQ Desktop app if open...
taskkill /f /im ITEQ.Desktop.Wpf.exe >nul 2>&1
timeout /t 1 /nobreak >nul

:: ---- 4. Deploy server ----
echo [5/6] Deploying updated server to "%SERVER_DEST%"...
if not exist "%SERVER_DEST%" mkdir "%SERVER_DEST%"
xcopy /y /e /i "%SERVER_OUT%\*" "%SERVER_DEST%\" >nul
if %errorlevel% neq 0 (
    echo ERROR: Failed to copy server files. Make sure you ran as Administrator.
    pause
    exit /b 1
)

:: ---- 5. Deploy desktop ----
if not exist "%DESKTOP_DEST%" mkdir "%DESKTOP_DEST%"
xcopy /y /e /i "%DESKTOP_OUT%\*" "%DESKTOP_DEST%\" >nul
if %errorlevel% neq 0 (
    echo WARNING: Failed to copy desktop files.
)

:: ---- 6. Start service ----
echo [6/6] Starting ITEQ Server service...
sc start ITEQ.Server >nul 2>&1
timeout /t 4 /nobreak >nul

sc query ITEQ.Server | find "RUNNING" >nul
if %errorlevel% equ 0 (
    echo.
    echo ================================================
    echo  SUCCESS - server is running
    echo  Launch: "%DESKTOP_DEST%\ITEQ.Desktop.Wpf.exe"
    echo ================================================
) else (
    echo.
    echo WARNING: Service may not have started. Check services.msc
)

pause
endlocal
