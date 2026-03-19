# ITEQ Installer Build Script
# Run this from the repo root to produce a distributable ITEQ-Setup folder.
# Usage: .\build-installer.ps1

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "=== ITEQ Installer Build ===" -ForegroundColor Cyan
Write-Host "Root: $root"

# Output locations
$outDir     = Join-Path $root "installer\output\ITEQ-Setup"
$payloadDir = Join-Path $outDir "payload"

# Clean previous output
if (Test-Path $outDir) {
    Write-Host "Cleaning previous output..." -ForegroundColor Yellow
    Remove-Item $outDir -Recurse -Force
}

New-Item -ItemType Directory -Path "$payloadDir\server"  | Out-Null
New-Item -ItemType Directory -Path "$payloadDir\desktop" | Out-Null

# 1. Publish the backend API (self-contained, single file)
Write-Host "`n[1/3] Publishing ITEQ Server API..." -ForegroundColor Yellow
dotnet publish "$root\src\ITEQ.Server.Api\ITEQ.Server.Api.csproj" `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -o "$payloadDir\server" `
    --nologo

if ($LASTEXITCODE -ne 0) { throw "Server API publish failed" }

# 2. Publish the WPF desktop app (self-contained, single file)
Write-Host "`n[2/3] Publishing ITEQ Desktop App..." -ForegroundColor Yellow
dotnet publish "$root\src\ITEQ.Desktop.Wpf\ITEQ.Desktop.Wpf.csproj" `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -o "$payloadDir\desktop" `
    --nologo

if ($LASTEXITCODE -ne 0) { throw "Desktop App publish failed" }

# 3. Publish the installer wizard (self-contained, single file)
Write-Host "`n[3/3] Publishing Installer Wizard..." -ForegroundColor Yellow
dotnet publish "$root\installer\ITEQ.Installer.Wizard\ITEQ.Installer.Wizard.csproj" `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -o "$outDir" `
    --nologo

if ($LASTEXITCODE -ne 0) { throw "Installer Wizard publish failed" }

# Rename the wizard exe to a friendlier name
$wizardExe = Join-Path $outDir "ITEQ.Installer.Wizard.exe"
$setupExe  = Join-Path $outDir "ITEQ-Setup.exe"
if (Test-Path $wizardExe) { Rename-Item $wizardExe $setupExe }

Write-Host "`n=== Build Complete ===" -ForegroundColor Green
Write-Host "Output folder : $outDir"
Write-Host "Send to client: Zip the ITEQ-Setup folder and share it."
Write-Host "Client runs   : ITEQ-Setup\ITEQ-Setup.exe"
