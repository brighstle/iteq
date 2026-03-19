# ============================================
# ITEQ QuickBooks Bulk Import Script
# ============================================
# Imports Customers, Inventory Items, and Vendors
# from QuickBooks export CSV files
# ============================================

param(
    [switch]$DryRun,
    [string]$Folder = "E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\src\ITEQ.ERP\documents",
    [string]$BaseUrl = "http://localhost:5401"
)

# ─────────────────────────────────────────────
# Configuration
# ─────────────────────────────────────────────

$ConfigPath = "C:\ProgramData\ITEQ\client.json"
$ImportEndpoint = "/api/imports/quickbooks/from-disk"

# Try to read base URL from config
if (Test-Path $ConfigPath) {
    try {
        $config = Get-Content $ConfigPath | ConvertFrom-Json
        if ($config.baseUrl) {
            $BaseUrl = $config.baseUrl
        }
    } catch {
        Write-Host "WARNING: Could not parse config, using default: $BaseUrl" -ForegroundColor Yellow
    }
}

$ApiUrl = "$BaseUrl$ImportEndpoint"

# ─────────────────────────────────────────────
# Validation
# ─────────────────────────────────────────────

Write-Host ""
Write-Host "===================================================" -ForegroundColor Cyan
Write-Host "ITEQ QuickBooks Bulk Import" -ForegroundColor Cyan
Write-Host "===================================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "Document Folder: $Folder"
Write-Host "API Endpoint: $ApiUrl"
if ($DryRun) {
    Write-Host "Mode: DRY-RUN (Preview Only)"
} else {
    Write-Host "Mode: ACTUAL IMPORT"
}
Write-Host ""

# Validate folder
if (-not (Test-Path $Folder)) {
    Write-Host "ERROR: Folder not found: $Folder" -ForegroundColor Red
    exit 1
}

# Check for CSV files
$vendorFile = Join-Path $Folder "Vendors Export.csv"
$productFile = Join-Path $Folder "Inventory Items Export.csv"
$customerFile = Join-Path $Folder "Customers Export.csv"

$foundFiles = @()
if (Test-Path $vendorFile) { $foundFiles += "Vendors Export.csv" }
if (Test-Path $productFile) { $foundFiles += "Inventory Items Export.csv" }
if (Test-Path $customerFile) { $foundFiles += "Customers Export.csv" }

Write-Host "Files Found:"
foreach ($file in $foundFiles) {
    Write-Host "   - $file"
}
Write-Host ""

if ($foundFiles.Count -eq 0) {
    Write-Host "ERROR: No CSV files found in $Folder" -ForegroundColor Red
    exit 1
}

# ─────────────────────────────────────────────
# Import Execution
# ─────────────────────────────────────────────

Write-Host "Calling API..." -ForegroundColor Yellow

try {
    $encodedFolder = [uri]::EscapeDataString($Folder)
    $uri = $ApiUrl + "?folder=" + $encodedFolder + "&dryRun=" + $DryRun.ToString().ToLower()

    $response = Invoke-WebRequest -Uri $uri -Method Post -UseBasicParsing -ErrorAction Stop

    if ($response.StatusCode -eq 200) {
        $result = $response.Content | ConvertFrom-Json

        Write-Host ""
        Write-Host "API Call Successful!" -ForegroundColor Green
        Write-Host ""

        # Display Results
        $entities = @('Vendors', 'Products', 'Customers')

        foreach ($entity in $entities) {
            $entityResult = $result.$entity

            if ($null -eq $entityResult) { continue }

            Write-Host "--- $entity ---" -ForegroundColor Cyan
            Write-Host "Total Rows:        $($entityResult.totalRows)"

            if ($DryRun) {
                Write-Host "Would Insert:      $($entityResult.inserted)" -ForegroundColor Green
                Write-Host "Would Update:      $($entityResult.updated)" -ForegroundColor Yellow
                Write-Host "Would Skip:        $($entityResult.skipped)" -ForegroundColor Gray
            } else {
                Write-Host "Inserted:          $($entityResult.inserted)" -ForegroundColor Green
                Write-Host "Updated:           $($entityResult.updated)" -ForegroundColor Yellow
                Write-Host "Skipped:           $($entityResult.skipped)" -ForegroundColor Gray
            }

            if ($entityResult.errors) {
                Write-Host "Errors:            $($entityResult.errors.Count)" -ForegroundColor Red
            } else {
                Write-Host "Errors:            0"
            }

            Write-Host ""
        }
    } else {
        Write-Host ""
        Write-Host "API returned error: $($response.StatusCode)" -ForegroundColor Red
        Write-Host $response.Content
    }
}
catch {
    Write-Host ""
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Troubleshooting tips:" -ForegroundColor Yellow
    Write-Host "   1. Is the ITEQ Server running on $BaseUrl ?"
    Write-Host "   2. Check that the documents folder exists"
    Write-Host "   3. Verify CSV file names match exactly"
    exit 1
}

# ─────────────────────────────────────────────
# Summary
# ─────────────────────────────────────────────

if ($DryRun) {
    Write-Host "Dry-run complete! Results shown above." -ForegroundColor Green
    Write-Host ""
    Write-Host "To execute the actual import, run:" -ForegroundColor Cyan
    Write-Host "   .\import-quickbooks.ps1" -ForegroundColor White
} else {
    Write-Host "Import complete! Check above for results." -ForegroundColor Green
    Write-Host ""
    Write-Host "To preview before importing next time, run:" -ForegroundColor Cyan
    Write-Host "   .\import-quickbooks.ps1 -DryRun" -ForegroundColor White
}

Write-Host ""
