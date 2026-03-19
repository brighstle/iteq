Start-Sleep -Seconds 3
Write-Host "Testing API connection..."

try {
    $response = Invoke-WebRequest -Uri "http://localhost:5401/health" -Method Get -TimeoutSec 3 -UseBasicParsing -ErrorAction Stop
    Write-Host "API is responding on port 5401!" -ForegroundColor Green
    Write-Host "Status Code: $($response.StatusCode)"
} catch {
    Write-Host "API is NOT responding on port 5401" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)"
}
