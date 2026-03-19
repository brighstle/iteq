# ITEQ Enterprise System - Installation Prerequisites Guide

**Date:** March 16, 2026
**Version:** 2026.03
**Target:** Windows 10/11, Windows Server 2019+

---

## Overview

Before installing the ITEQ Enterprise System, you must install **two critical components**:

1. **.NET 8.0 Runtime** (or SDK)
2. **PostgreSQL Database Server** (version 13 or later)

This guide walks you through installing both in the correct order.

---

## Part 1: Install .NET 8.0 Runtime

The ITEQ Server API and Desktop application require the .NET 8.0 runtime environment.

### Step 1a: Download .NET 8.0 Runtime

**Option A: Bundled (Recommended for most users)**
- If you're using the self-contained installer bundle, .NET 8.0 is already included
- **Skip to Part 2** (PostgreSQL installation)

**Option B: Separate Installation (Developers or advanced users)**
1. Visit: https://dotnet.microsoft.com/download/dotnet/8.0
2. Download **Windows Desktop Runtime** (NOT SDK)
   - Look for: "Run apps - .NET 8.0 Runtime"
   - Select: **Windows x64** (for 64-bit Windows)
   - File will be named: `windowsdesktop-runtime-8.0.x-win-x64.exe`

### Step 1b: Install .NET 8.0 Runtime

1. Double-click the downloaded `.exe` file
2. Click **Install** when prompted
3. You may need to restart Windows after installation
4. **Verify installation:**
   - Open Command Prompt (Win + R, type `cmd`, press Enter)
   - Run: `dotnet --version`
   - Should display: `8.0.x` or higher

**If verification fails:**
- Restart Windows and try again
- Check Windows Firewall settings
- Disable antivirus temporarily to check for conflicts
- Reinstall if download was corrupted

---

## Part 2: Install PostgreSQL Database Server

The ITEQ system uses PostgreSQL for all data storage. This must be installed before running the ITEQ installer.

### Step 2a: Download PostgreSQL

1. Visit: https://www.postgresql.org/download/windows/
2. Click on **Interactive installer by EDB**
3. Download **PostgreSQL version 13, 14, 15, or 16**
   - Recommended: Version 15.x (latest stable)
   - File will be named: `postgresql-15.x-1-windows-x64.exe`

### Step 2b: Run PostgreSQL Installer

1. Double-click the PostgreSQL installer
2. Click **Next** to proceed through setup wizard

### Step 2c: PostgreSQL Installation Steps

**Installation Directory:**
- Default: `C:\Program Files\PostgreSQL\15\`
- ✓ Accept default (or choose your own location)
- Click **Next**

**Select Components:**
```
☑ PostgreSQL Server
☑ pgAdmin 4 (Database management GUI)
☑ Stack Builder (optional, for additional tools)
☑ Command Line Tools
```
- Keep defaults selected
- Click **Next**

**Data Directory:**
- Default: `C:\Program Files\PostgreSQL\15\data\`
- ✓ Accept default
- Click **Next**

**Superuser Password:**
```
Password: __________ (IMPORTANT: Remember this!)
Confirm: __________ (Enter again)
```
- **CREATE A STRONG PASSWORD** (e.g., `P@ssw0rd123!`)
- **Write it down and store securely** - you'll need it later
- Click **Next**

**Port Number:**
- Default: `5432`
- ✓ Accept default (unless port 5432 is already in use)
- Click **Next**

**Locale:**
- Default: `[Default locale]` or `English, United States`
- ✓ Accept default
- Click **Next**

### Step 2d: Complete PostgreSQL Installation

1. Review summary and click **Install**
2. Installation may take 5-10 minutes
3. At end of installation, **uncheck** "Launch Stack Builder" (we don't need it)
4. Click **Finish**

### Step 2e: Verify PostgreSQL Installation

1. Open **pgAdmin 4** from Start Menu:
   - Windows Start Menu → PostgreSQL folder → pgAdmin 4
   - This opens in your web browser (http://localhost:5050)

2. When prompted for password, enter the superuser password you created

3. In pgAdmin, verify:
   - **Servers** → **PostgreSQL 15** (or your version) is connected
   - Status should show **green checkmark** or **Connected**

**Alternatively, use Command Line:**
```bash
psql --username=postgres --password
```
- When prompted, enter your superuser password
- At the `postgres=#` prompt, type: `\q` to exit

---

## Part 3: Prepare Database for ITEQ

Before running the ITEQ installer, the application will automatically create the `iteqdb` database. However, you may want to pre-create it manually.

### Option A: Using pgAdmin (GUI - Easier)

1. Open pgAdmin 4 (Start Menu → PostgreSQL → pgAdmin 4)
2. Expand **Servers** → **PostgreSQL 15**
3. Right-click on **Databases** folder
4. Select **Create** → **Database**
5. Database name: `iteqdb`
6. Owner: `postgres` (default)
7. Click **Save**

### Option B: Using Command Line (Advanced)

1. Open **Command Prompt** (Win + R, type `cmd`, Enter)
2. Run:
   ```bash
   psql --username=postgres --password --host=localhost
   ```
3. When prompted, enter your PostgreSQL superuser password
4. At the `postgres=#` prompt, run:
   ```sql
   CREATE DATABASE iteqdb WITH OWNER postgres ENCODING 'UTF8' LC_COLLATE='C' LC_CTYPE='C';
   ```
5. Exit by typing: `\q`

---

## Part 4: Pre-Installation Verification Checklist

Before proceeding to ITEQ installation, verify:

### .NET 8.0 Runtime
```bash
Open Command Prompt and run: dotnet --version
```
- ✓ Shows version 8.0.x or higher

### PostgreSQL Server
```bash
Open Command Prompt and run:
psql --version
```
- ✓ Shows version 13.x, 14.x, 15.x, or 16.x

### PostgreSQL Connection
```bash
Open pgAdmin 4 (http://localhost:5050)
```
- ✓ pgAdmin loads successfully
- ✓ Can see PostgreSQL server listed and connected

### Database (Optional)
```bash
In pgAdmin, expand Servers → PostgreSQL → Databases
```
- ✓ Should see `iteqdb` (if you created it manually, or will be created by installer)

### Network Connectivity
```bash
Open Command Prompt and run:
ping localhost
```
- ✓ Should reply with response (not "Destination unreachable")

### Ports Available
```bash
Open Command Prompt and run:
netstat -ano | findstr :5432
```
- ✓ Should show PostgreSQL process (pid) using port 5432
- ✗ If port is used by another application, change PostgreSQL port during setup

---

## Troubleshooting Common Issues

### Issue: "dotnet is not recognized"

**Cause:** .NET 8.0 Runtime not installed or not in PATH
**Solution:**
1. Restart Windows
2. Verify installation: https://dotnet.microsoft.com/download/dotnet/8.0
3. Reinstall if necessary
4. Add to PATH manually:
   - Windows Start → "Environment Variables"
   - Add: `C:\Program Files\dotnet\` to System PATH

---

### Issue: PostgreSQL installer fails or hangs

**Cause:** Port 5432 already in use, or disk space insufficient
**Solution:**
1. Uninstall PostgreSQL completely:
   - Control Panel → Programs and Features
   - Select PostgreSQL and click Uninstall
   - Follow uninstaller prompts
2. Restart Windows
3. Ensure you have at least 2 GB free disk space
4. Reinstall PostgreSQL from scratch
5. If port 5432 is in use by another service:
   - Use different port: `5433` instead of `5432`
   - Note this port for later ITEQ configuration

---

### Issue: "Cannot connect to database"

**Cause:** PostgreSQL service not running
**Solution:**
1. Open Services (Win + R, type `services.msc`, Enter)
2. Look for **postgresql-x64-15** (or your version)
3. If status is **Stopped**, right-click and select **Start**
4. Set Startup Type to **Automatic** so it starts with Windows

---

### Issue: "Access denied" when connecting to PostgreSQL

**Cause:** Wrong password or authentication method
**Solution:**
1. Reset PostgreSQL superuser password:
   - Uninstall PostgreSQL
   - Delete folder: `C:\Program Files\PostgreSQL\`
   - Reinstall with new password
2. OR try connecting with different password:
   - pgAdmin → Right-click server → Properties
   - Try saved password or "Ask for password"

---

### Issue: pgAdmin won't load (localhost:5050 times out)

**Cause:** pgAdmin service not running
**Solution:**
1. Restart your computer
2. Open Services again and verify **postgresql** service is running
3. Try accessing http://localhost:5050 again
4. If still issues, reinstall PostgreSQL with all components selected

---

## Next Steps

Once all prerequisites are verified:

1. ✓ .NET 8.0 Runtime installed
2. ✓ PostgreSQL 13+ installed and running
3. ✓ Database `iteqdb` created (or will be auto-created)
4. ✓ All verification checks passed

**You are ready to:**
- Run the ITEQ Enterprise System installer
- See: `INSTALLATION_GUIDE.html` for next steps
- Or: `QUICK_START_GUIDE.md` for simplified installation

---

## Getting Help

If you encounter issues:

1. **Check this guide** - Review troubleshooting section
2. **Check SYSTEM_REQUIREMENTS.txt** - Verify your system meets requirements
3. **Review application logs** - After ITEQ installation, check:
   - `C:\ProgramData\ITEQ\Logs\`
4. **Contact ITEQ Support** - Email support team with:
   - Error message (exact text)
   - Screenshot of error
   - Output from `dotnet --version` and `psql --version`

---

## Additional Resources

- **.NET 8.0 Documentation:** https://learn.microsoft.com/en-us/dotnet/core/
- **PostgreSQL Documentation:** https://www.postgresql.org/docs/current/
- **pgAdmin Documentation:** https://www.pgadmin.org/docs/pgadmin4/latest/
- **Windows Firewall Guide:** https://support.microsoft.com/en-us/help/27103

---

**Version:** 2026.03 (March 16, 2026)
**Status:** ✓ Complete and tested
**Last Updated:** 2026-03-16
