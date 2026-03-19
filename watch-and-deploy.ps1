# watch-and-deploy.ps1
# Watches the src\ folder for code changes and auto-builds + deploys.
# Run once as Administrator in a terminal and leave it open.
# Usage: Right-click PowerShell -> Run as Administrator, then:
#   cd "E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ"
#   .\watch-and-deploy.ps1

$ROOT        = "E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ"
$WATCH_PATH  = "$ROOT\src"
$SERVER_SRC  = "$ROOT\src\ITEQ.Server.Api"
$DESKTOP_SRC = "$ROOT\src\ITEQ.Desktop.Wpf"
$SERVER_OUT  = "$ROOT\publish\server"
$DESKTOP_OUT = "$ROOT\publish\desktop"
$SERVER_DEST = "C:\Program Files\ITEQ\Server"
$DESKTOP_DEST= "C:\Program Files\ITEQ\Desktop"

# Delay after last file change before triggering a build (seconds)
$DEBOUNCE_SECONDS = 6

$lastChanged = [datetime]::MinValue
$deployPending = $false
$deployRunning = $false

function Write-Status($msg, $color = "Cyan") {
    Write-Host "[$(Get-Date -f 'HH:mm:ss')] $msg" -ForegroundColor $color
}

function Deploy {
    param([string[]]$projects)   # "server", "desktop", or both

    Write-Status "---- BUILD + DEPLOY TRIGGERED ----" "Yellow"

    # --- build ---
    if ($projects -contains "server") {
        Write-Status "Publishing API server..." "Cyan"
        dotnet publish "$SERVER_SRC" -c Release -r win-x64 --self-contained false `
            -o "$SERVER_OUT" --nologo -v q 2>&1 | ForEach-Object { Write-Host "  $_" }
        if ($LASTEXITCODE -ne 0) { Write-Status "Server publish FAILED" "Red"; return }
    }
    if ($projects -contains "desktop") {
        Write-Status "Publishing desktop app..." "Cyan"
        dotnet publish "$DESKTOP_SRC" -c Release -r win-x64 --self-contained true `
            -o "$DESKTOP_OUT" --nologo -v q 2>&1 | ForEach-Object { Write-Host "  $_" }
        if ($LASTEXITCODE -ne 0) { Write-Status "Desktop publish FAILED" "Red"; return }
    }

    # --- stop service + kill desktop ---
    Write-Status "Stopping service..." "DarkYellow"
    sc.exe stop ITEQ.Server 2>$null | Out-Null
    Start-Sleep -Seconds 3
    taskkill /f /im ITEQ.Desktop.Wpf.exe 2>$null | Out-Null
    Start-Sleep -Seconds 1

    # --- copy files ---
    if ($projects -contains "server") {
        Write-Status "Deploying server -> $SERVER_DEST" "Cyan"
        if (!(Test-Path $SERVER_DEST)) { New-Item -ItemType Directory -Path $SERVER_DEST | Out-Null }
        Copy-Item "$SERVER_OUT\*" $SERVER_DEST -Recurse -Force
    }
    if ($projects -contains "desktop") {
        Write-Status "Deploying desktop -> $DESKTOP_DEST" "Cyan"
        if (!(Test-Path $DESKTOP_DEST)) { New-Item -ItemType Directory -Path $DESKTOP_DEST | Out-Null }
        Copy-Item "$DESKTOP_OUT\*" $DESKTOP_DEST -Recurse -Force
    }

    # --- restart service ---
    Write-Status "Starting service..." "DarkYellow"
    sc.exe start ITEQ.Server | Out-Null
    Start-Sleep -Seconds 3

    $state = (sc.exe query ITEQ.Server | Select-String "RUNNING")
    if ($state) {
        Write-Status "DEPLOYED SUCCESSFULLY - server is running" "Green"
    } else {
        Write-Status "WARNING: Service may not have started. Check services.msc" "Red"
    }
    Write-Status "Watching for changes..." "DarkGray"
}

# --- Figure out which project a file belongs to ---
function Get-Project($path) {
    if ($path -like "*ITEQ.Server*") { return "server" }
    if ($path -like "*ITEQ.Desktop*" -or $path -like "*ITEQ.Client*") { return "desktop" }
    return "both"
}

# --- Set up FileSystemWatcher ---
$watcher = New-Object System.IO.FileSystemWatcher
$watcher.Path            = $WATCH_PATH
$watcher.IncludeSubdirectories = $true
$watcher.NotifyFilter    = [System.IO.NotifyFilters]::LastWrite -bor [System.IO.NotifyFilters]::FileName
$watcher.Filter          = "*.*"
$watcher.EnableRaisingEvents = $true

$pendingProjects = [System.Collections.Generic.HashSet[string]]::new()

$onChange = {
    $path = $Event.SourceEventArgs.FullPath
    $ext  = [System.IO.Path]::GetExtension($path).ToLower()

    # Only care about source files
    $sourceExts = @(".cs", ".xaml", ".json", ".csproj")
    if ($sourceExts -notcontains $ext) { return }

    $proj = Get-Project $path
    $script:lastChanged = [datetime]::Now
    $script:deployPending = $true

    if ($proj -eq "both") {
        $script:pendingProjects.Add("server") | Out-Null
        $script:pendingProjects.Add("desktop") | Out-Null
    } else {
        $script:pendingProjects.Add($proj) | Out-Null
    }

    Write-Host "[$(Get-Date -f 'HH:mm:ss')] Changed: $([System.IO.Path]::GetFileName($path))  (debouncing...)" -ForegroundColor DarkGray
}

Register-ObjectEvent $watcher Changed -Action $onChange -SourceIdentifier "ITEQ_Changed" | Out-Null
Register-ObjectEvent $watcher Created -Action $onChange -SourceIdentifier "ITEQ_Created" | Out-Null
Register-ObjectEvent $watcher Renamed -Action $onChange -SourceIdentifier "ITEQ_Renamed" | Out-Null

Write-Status "Watching $WATCH_PATH for changes..." "Green"
Write-Status "Press Ctrl+C to stop." "DarkGray"
Write-Host ""

# --- Main loop ---
try {
    while ($true) {
        Start-Sleep -Milliseconds 500

        if ($deployPending -and -not $deployRunning) {
            $elapsed = ([datetime]::Now - $lastChanged).TotalSeconds
            if ($elapsed -ge $DEBOUNCE_SECONDS) {
                $deployPending = $false
                $deployRunning = $true
                $projectsList = @($pendingProjects)
                $pendingProjects.Clear()

                Deploy -projects $projectsList

                $deployRunning = $false
            }
        }
    }
} finally {
    Unregister-Event -SourceIdentifier "ITEQ_Changed" -ErrorAction SilentlyContinue
    Unregister-Event -SourceIdentifier "ITEQ_Created" -ErrorAction SilentlyContinue
    Unregister-Event -SourceIdentifier "ITEQ_Renamed" -ErrorAction SilentlyContinue
    $watcher.Dispose()
    Write-Status "Watcher stopped." "Yellow"
}
