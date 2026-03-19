Write-Host "Checking if ITEQ Server is listening on port 5401..."
Write-Host ""

$listening = netstat -ano | Select-String "LISTENING" | Select-String ":5401"

if ($listening) {
    Write-Host "Port 5401 is LISTENING" -ForegroundColor Green
    Write-Host $listening
} else {
    Write-Host "Port 5401 is NOT LISTENING" -ForegroundColor Red
    Write-Host ""
    Write-Host "The ITEQ Server service may not have started properly."
    Write-Host "You need to redeploy the server code."
    Write-Host ""
    Write-Host "Run deploy-final.bat to rebuild and redeploy:"
    Write-Host "  .\deploy-final.bat"
}
