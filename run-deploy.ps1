Write-Host "Starting ITEQ Server Deployment..."
Write-Host ""

# Check if running as admin
$isAdmin = [Security.Principal.WindowsIdentity]::GetCurrent().Groups -contains [Security.Principal.SecurityIdentifier]'S-1-5-32-544'

if (-not $isAdmin) {
    Write-Host "WARNING: This script needs admin privileges!" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Please run PowerShell as Administrator, then run:"
    Write-Host "  .\run-deploy.ps1"
    exit 1
}

$batFile = ".\deploy-final.bat"
if (-not (Test-Path $batFile)) {
    Write-Host "ERROR: deploy-final.bat not found!" -ForegroundColor Red
    exit 1
}

Write-Host "Running deployment script..." -ForegroundColor Cyan
Write-Host ""

& cmd /c $batFile

Write-Host ""
Write-Host "Deployment script completed." -ForegroundColor Green
