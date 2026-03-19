# Run this script as Administrator
# It stops the service, copies the fixed server, fixes the config, and restarts.

$publishDir = "$PSScriptRoot\src\ITEQ.Server.Api\bin\publish"
$installDir = "C:\Program Files\ITEQ\Server"
$configFile = "C:\ProgramData\ITEQ\server.json"

Write-Host "Stopping ITEQ.Server service..."
sc.exe stop ITEQ.Server
Start-Sleep -Seconds 2

Write-Host "Copying updated server files..."
Copy-Item -Path "$publishDir\*" -Destination $installDir -Recurse -Force

Write-Host "Fixing server.json config..."
$config = @{
    DbConnectionString = (Get-Content $configFile | ConvertFrom-Json).ConnectionStrings.Default
    HttpPort           = 5401
    LogPath            = "C:\ProgramData\ITEQ\Logs"
} | ConvertTo-Json -Depth 3
Set-Content -Path $configFile -Value $config -Encoding UTF8

Write-Host "Starting ITEQ.Server service..."
sc.exe start ITEQ.Server
Start-Sleep -Seconds 3

$status = sc.exe query ITEQ.Server
Write-Host $status
Write-Host "Done. Try logging in again."
