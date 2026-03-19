@echo off
REM =====================================================
REM  ITEQ Server Quick Re-Deploy
REM  RIGHT-CLICK and "Run as Administrator"
REM =====================================================

set "PUBLISH=E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\publish\server"
set "INSTALL=C:\Program Files\ITEQ\Server"

echo Stopping ITEQ Server...
sc stop "ITEQ.Server" >nul 2>&1
taskkill /f /im ITEQ.Server.Api.exe >nul 2>&1
timeout /t 4 /nobreak >nul

echo Copying new files...
robocopy "%PUBLISH%" "%INSTALL%" /MIR /NP /R:2 /W:2
if errorlevel 8 (
    echo ERROR: Copy failed!
    pause
    exit /b 1
)

echo Starting ITEQ Server...
start "" /D "%INSTALL%" /MIN "%INSTALL%\ITEQ.Server.Api.exe"
timeout /t 6 /nobreak >nul

echo Checking health...
powershell -NoProfile -Command "try { $r = Invoke-RestMethod 'http://localhost:5401/health'; Write-Host ('Health: ' + $r.status) } catch { Write-Host 'Server not responding yet - may still be starting' }"

echo.
echo Done! Server redeployed with new features:
echo   - Admin Panel: Roles and Permissions API (/api/admin/roles)
echo   - 26 business roles seeded (POS/WMS/ERP/Payroll)
echo.
pause
