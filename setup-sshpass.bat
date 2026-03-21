@echo off
REM Install sshpass on Windows using Chocolatey
REM This enables password-based SSH without prompts

echo.
echo ========================================
echo  Installing sshpass via Chocolatey
echo ========================================
echo.

REM Check if choco is installed
where choco >nul 2>&1
if errorlevel 1 (
    echo ERROR: Chocolatey is not installed
    echo.
    echo Install Chocolatey first:
    echo   https://chocolatey.org/install
    echo.
    echo Or download sshpass manually:
    echo   https://sourceforge.net/projects/sshpass/files/
    echo.
    pause
    exit /b 1
)

REM Install sshpass
echo Installing sshpass...
choco install sshpass -y

if errorlevel 0 (
    echo.
    echo SUCCESS: sshpass installed!
    echo.
    echo You can now run deployments without password prompts:
    echo   deploy-to-ubuntu.bat
    echo.
) else (
    echo.
    echo FAILED: Could not install sshpass
    echo.
)

pause
