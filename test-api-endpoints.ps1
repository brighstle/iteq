# API Endpoint Testing Script for ITEQ Server API
# Tests all API endpoints and reports status

param(
    [string]$BaseUrl = "http://localhost:5401",
    [int]$TimeoutSeconds = 60
)

$endpoints = @(
    # Health and Version Endpoints
    @{ Method = "GET"; Path = "/health"; Description = "Health Check" }
    @{ Method = "GET"; Path = "/version"; Description = "API Version" }
    @{ Method = "GET"; Path = "/db/ping"; Description = "Database Ping" }
    
    # Auth Endpoints
    @{ Method = "POST"; Path = "/auth/login"; Description = "User Login"; Body = @{ Username = "admin"; Password = "admin123" } }

    # POS Endpoints
    @{ Method = "GET"; Path = "/api/pos/sales/unsynced"; Description = "Get Unsynced POS Sales" }

    # Products Endpoints
    @{ Method = "GET"; Path = "/api/products"; Description = "Get All Products" }

    # Inventory Endpoints
    @{ Method = "GET"; Path = "/api/inventory/products"; Description = "Get Inventory Products" }

    # WMS Endpoints
    @{ Method = "GET"; Path = "/api/wms/warehouses"; Description = "Get WMS Warehouses" }

    # ERP Endpoints
    @{ Method = "GET"; Path = "/api/erp/customers"; Description = "Get ERP Customers" }
    
    # Company Info Endpoints
    @{ Method = "GET"; Path = "/api/companyinfo"; Description = "Get Company Info" }
)

$results = @()
$start = Get-Date

Write-Host "🚀 Starting API Endpoint Tests at $start" -ForegroundColor Cyan
Write-Host "Base URL: $BaseUrl" -ForegroundColor Cyan
Write-Host "=====================================================`n" -ForegroundColor Cyan

foreach ($endpoint in $endpoints) {
    $url = "$BaseUrl$($endpoint.Path)"
    
    try {
        $params = @{
            Uri = $url
            Method = $endpoint.Method
            ErrorAction = "Stop"
            TimeoutSec = 10
        }
        
        if ($endpoint.Body) {
            $params['Body'] = ($endpoint.Body | ConvertTo-Json)
            $params['ContentType'] = 'application/json'
        }
        
        $response = Invoke-WebRequest @params
        $status = $response.StatusCode
        $success = $true
        $message = "✅ Status: $status"
    }
    catch {
        $success = $false
        $message = "❌ Error: $($_.Exception.Message)"
        $status = $_.Exception.Response.StatusCode.value__ ?? "N/A"
    }
    
    $results += @{
        Endpoint = $endpoint.Path
        Method = $endpoint.Method
        Description = $endpoint.Description
        Status = $status
        Success = $success
        Message = $message
    }
    
    Write-Host "[$($endpoint.Method)] $($endpoint.Path)" -ForegroundColor Yellow
    Write-Host "   Description: $($endpoint.Description)" -ForegroundColor Gray
    Write-Host "   $message" -ForegroundColor $(if ($success) { 'Green' } else { 'Red' })
    Write-Host ""
}

$end = Get-Date
$duration = ($end - $start).TotalSeconds

Write-Host "=====================================================`n" -ForegroundColor Cyan
Write-Host "Test Results Summary:" -ForegroundColor Cyan
$passCount = ($results | Where-Object { $_.Success }).Count
$failCount = ($results | Where-Object { !$_.Success }).Count
Write-Host "✅ Passed: $passCount" -ForegroundColor Green
Write-Host "❌ Failed: $failCount" -ForegroundColor Red
Write-Host "⏱️  Duration: $duration seconds" -ForegroundColor Cyan

# Export results to JSON
$results | ConvertTo-Json | Out-File -FilePath "./api-test-results-$(Get-Date -f 'yyyy-MM-dd-HHmmss').json"

exit $(if ($failCount -gt 0) { 1 } else { 0 })
