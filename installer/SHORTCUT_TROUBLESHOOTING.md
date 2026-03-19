# Desktop Shortcut Issues - Troubleshooting Guide

## Problem Description

When running the ITEQ Installer, Windows displays a "Missing Shortcut" error dialog:
```
Windows is searching for ITEQ.Desktop.Wpf.exe. To locate the file yourself, click Browse.
```

This occurs when clicking on the ITEQ POS shortcut created during installation.

---

## Root Causes

### 1. **Payload Directory Not Included** (Most Common)
The installer package doesn't include the `payload` directory required to copy files to the installation location.

**Check:**
- Verify the installer executable was built with embedded payload files
- Look for `payload/desktop/ITEQ.Desktop.Wpf.exe` in the installer output directory

**Fix:**
```
Run the build-installer.ps1 script:
1. Navigate to: ITEQ/
2. Execute: .\build-installer.ps1
3. Verify output includes ITEQ-Setup/payload/desktop/ITEQ.Desktop.Wpf.exe
```

### 2. **File Copy Failed During Installation**
The installer ran but the desktop executable wasn't copied to the install directory.

**Check:**
1. Look at: `C:\Program Files\ITEQ\Desktop\`
2. Verify `ITEQ.Desktop.Wpf.exe` exists in that directory

**Symptoms:**
- Directory exists but is empty or incomplete
- Service was installed but desktop app files are missing

**Fix:**
- Reinstall using the updated installer with improved error handling
- If installation fails, an error message will now clearly indicate what failed

### 3. **Shortcut Points to Wrong Location**
The shortcut was created but references an incorrect file path.

**Check:**
1. Right-click ITEQ POS shortcut → Properties
2. Check "Target" field - it should be:
   ```
   C:\Program Files\ITEQ\Desktop\ITEQ.Desktop.Wpf.exe --module=pos
   ```

**Fix:**
- Delete the shortcut
- Reinstall ITEQ using updated installer

### 4. **File Permissions Issue**
The file was copied but the current user lacks execute permissions.

**Check:**
1. Navigate to `C:\Program Files\ITEQ\Desktop\`
2. Right-click `ITEQ.Desktop.Wpf.exe` → Properties
3. If you cannot read properties, contact system administrator

**Fix:**
Run installer as Administrator

### 5. **File Locked During Installation**
Windows service or another process locked the file, preventing the shortcut creation from waiting for it to be ready.

**Symptoms:**
- Installation completed successfully
- Shortcut exists but is broken
- The file exists in the directories but can't be accessed

**Fix:**
- Implemented in latest installer version
- Includes automatic retry logic with delays for file system locks

---

## Diagnostic Steps

### Step 1: Verify Installation Directory
```powershell
$installPath = "C:\Program Files\ITEQ"
$desktopExe = Join-Path $installPath "Desktop\ITEQ.Desktop.Wpf.exe"

if (Test-Path $desktopExe) {
    Write-Host "✓ Desktop executable found at: $desktopExe"
} else {
    Write-Host "✗ Desktop executable NOT found at: $desktopExe"
    Write-Host "Contents of Desktop folder:"
    Get-ChildItem (Join-Path $installPath "Desktop") -ErrorAction SilentlyContinue
}
```

### Step 2: Check Shortcut Target
```powershell
$shortcutPath = [Environment]::GetFolderPath('Desktop') + "\ITEQ POS.lnk"
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
Write-Host "Shortcut Target: $($shortcut.TargetPath)"
Write-Host "Working Directory: $($shortcut.WorkingDirectory)"
```

### Step 3: Check File Permissions
```powershell
$desktopExe = "C:\Program Files\ITEQ\Desktop\ITEQ.Desktop.Wpf.exe"
$acl = Get-Acl $desktopExe
$acl.Access | Format-Table -AutoSize
```

### Step 4: Verify Payload in Installer
```powershell
# From ITEQ directory, after building
$installerPath = "installer\output\ITEQ-Setup\ITEQ-Setup.exe"
$payloadPath = "installer\output\ITEQ-Setup\payload\desktop"

if (Test-Path $payloadPath) {
    Get-ChildItem $payloadPath | Format-Table Name
} else {
    Write-Host "Payload directory not found - THIS IS THE PROBLEM"
}
```

---

## Solutions

### Solution 1: Rebuild Installer (Recommended)
```powershell
cd ITEQ
.\build-installer.ps1
```

This will:
- Rebuild all projects
- Create the payload directories with all required files
- Generate a fresh installer package

### Solution 2: Manual Shortcut Creation
If you need to use the system immediately:

1. Navigate to `C:\Program Files\ITEQ\Desktop\`
2. Right-click `ITEQ.Desktop.Wpf.exe` → Send to → Desktop (create shortcut)
3. Rename shortcut if needed to "ITEQ POS"

### Solution 3: Reinstall with Admin Rights
```powershell
# Run as Administrator
cd ITEQ\installer\output\ITEQ-Setup
.\ITEQ-Setup.exe
```

---

## What the Updated Installer Now Does

The latest installer includes improvements to prevent this issue:

✅ **Validates payload directories exist** before attempting to copy
✅ **Verifies files were actually copied** after copying completes
✅ **Waits for files to be released** before creating shortcuts
✅ **Provides clear error messages** if anything fails
✅ **Includes retry logic** for file system locks
✅ **Validates file read permissions** before creating shortcuts

---

## Files Modified

- `InstallerEngine.cs` - Added payload validation and file verification
- `PostInstallActions.cs` - Added file readiness checks and retry logic
- `CopyDirectory()` method - Enhanced with error handling and verification

---

## Prevention

To prevent this issue in the future:

1. **Always build the complete installer** using the build script
2. **Test the installer** before deploying to users
3. **Run installer as Administrator** to ensure file system access
4. **Update ITEQ when new versions are released** to get latest fixes

---

## Still Having Issues?

If the problem persists after applying these fixes:

1. **Check Windows Event Viewer** for relevant errors
2. **Check Installation Logs** at `C:\ProgramData\ITEQ\Logs\`
3. **Run diagnostic script** (see Diagnostic Steps above)
4. **Uninstall completely** and reinstall with fresh installer

### Uninstall ITEQ Completely
```powershell
# Run as Administrator
# Option 1: Via Control Panel
Control.exe appwiz.cpl

# Option 2: Via Powershell (if registered in Add/Remove Programs)
# Find and click Uninstall

# Option 3: Manual cleanup (use with caution)
Remove-Item "C:\Program Files\ITEQ" -Recurse -Force
Remove-Item "C:\ProgramData\ITEQ" -Recurse -Force
# Then right-click uninstall from Control Panel
```

---

**Updated:** March 5, 2026
**Status:** Issue diagnosed and fixed with improved error handling
