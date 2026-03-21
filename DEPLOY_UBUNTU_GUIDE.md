# Ubuntu Server Deployment Guide

## Overview
This guide explains how to deploy code changes from Windows to the Ubuntu server using the automated deployment script.

## Prerequisites

### Windows Requirements
- **PowerShell 5.0+** (built-in on Windows 10+)
- **SSH Client** (built-in on Windows 10+ Pro/Enterprise, or install OpenSSH)
  - Check: `ssh -V`
- **.NET 8 SDK** (for building)
- **sshpass** (optional, for automatic password handling)
  - Install: `setup-sshpass.bat` (requires Chocolatey)
  - Or download: https://sourceforge.net/projects/sshpass/files/

### Ubuntu Server Requirements
- **SSH Server running** (enabled by default)
- **.NET 8 Runtime** (for running the API)
- **Root or sudo access** for deployments

### Network Requirements
- Port 22 (SSH) accessible from Windows to Ubuntu
- Port 5401 (API) accessible from Windows desktop app to Ubuntu

## Quick Start

### Option 1: Using Batch Wrapper (Easiest)
```bash
deploy-to-ubuntu.bat
```
**Note:** Will prompt for SSH password (or use sshpass if installed)

### Option 2: Using PowerShell Directly
```powershell
.\deploy-to-ubuntu.ps1 -ServerIP 46.101.159.116 -ServerUser root
```

### Option 3: With Password (No Prompts)
```powershell
.\deploy-to-ubuntu.ps1 -ServerIP 46.101.159.116 -ServerUser root -Password "@Paulmaina1"
```

## What the Deployer Does

1. ✅ Verifies SSH connectivity to Ubuntu server
2. ✅ Verifies local source code exists
3. ✅ Builds API locally (Windows) to catch build errors early
4. ✅ Syncs entire source code to Ubuntu via SCP
5. ✅ Rebuilds API on Ubuntu (linux-x64)
6. ✅ Restarts the API server on Ubuntu
7. ✅ Verifies server is responding (health check)

## Configuration

Edit the script parameters if your setup differs:

```powershell
.\deploy-to-ubuntu.ps1 `
  -ServerIP 46.101.159.116 `          # Ubuntu server IP
  -ServerUser root `                   # SSH username
  -ServerPath /var/www/iteq `          # API source path on Ubuntu
  -Port 5401                           # API port
```

Or modify the defaults in `deploy-to-ubuntu.ps1` lines 8-11.

## Password Handling

### Automatic Password (Recommended for First Use)
The deployer will automatically prompt for your password:
```powershell
.\deploy-to-ubuntu.ps1
```
You'll see a Windows password dialog - enter: `@Paulmaina1`

### Pass Password as Parameter (No Prompts)
```powershell
.\deploy-to-ubuntu.ps1 -Password "@Paulmaina1"
```

### Using sshpass (Faster)
Install sshpass to avoid password prompts entirely:
```bash
setup-sshpass.bat
```

Then deployments will use sshpass automatically for password-less deployments.

## SSH Setup (Optional - For Passwordless Deployment)

If you want to avoid password prompts entirely, set up SSH key authentication:

### Generate SSH Key
```powershell
ssh-keygen -t rsa -b 4096 -f "$env:USERPROFILE\.ssh\id_rsa" -N ""
```

### Copy Public Key to Ubuntu
```bash
type $env:USERPROFILE\.ssh\id_rsa.pub | ssh root@46.101.159.116 "cat >> ~/.ssh/authorized_keys"
```
(You'll be prompted for password once)

### Test Connection
```bash
ssh root@46.101.159.116 "echo SSH working"
```
Should work without prompting for password.

## Typical Workflow

1. **Make code changes** on Windows
   ```
   Edit: e:\ITEQ SOLUTIONS LTD\...\CustomerController.cs
   ```

2. **Test locally** (optional)
   ```powershell
   cd "e:\ITEQ SOLUTIONS LTD\...\ITEQ.Server.Api"
   dotnet run
   ```

3. **Deploy to Ubuntu**
   ```bash
   deploy-to-ubuntu.bat
   ```

4. **Restart desktop app** on Windows
   - Close and reopen the ITEQ Desktop application
   - Verify data loads (customers, vendors, products)

5. **Check Ubuntu logs** (if issues)
   ```bash
   ssh root@46.101.159.116 tail -50 /tmp/iteq-server.log
   ```

## Deployment Scenarios

### Scenario A: Fix a Specific Bug
```
1. Edit CustomerController.cs (remove [Authorize], etc.)
2. Run: deploy-to-ubuntu.bat
3. Restart desktop app
```

### Scenario B: Add New API Endpoint
```
1. Create new controller or add method
2. Build locally: dotnet build -c Release
3. Run: deploy-to-ubuntu.bat
4. Test endpoint: curl http://46.101.159.116:5401/api/new-endpoint
```

### Scenario C: Update Database Schema
```
1. Create EF Core migration: dotnet ef migrations add MigrationName
2. Build locally: dotnet build -c Release
3. Run: deploy-to-ubuntu.bat
4. On Ubuntu, run migration manually (if needed)
```

## Troubleshooting

### "SSH connection failed"
- Check SSH is installed: `ssh -V`
- Check Ubuntu server is reachable: `ping 46.101.159.116`
- Check firewall allows port 22
- Try with password: `ssh root@46.101.159.116`

### "Build failed"
- Check for compilation errors locally first:
  ```powershell
  cd "src\ITEQ.Server.Api"
  dotnet build -c Release
  ```
- Fix errors before deploying

### "Server not responding after deploy"
- Check Ubuntu logs:
  ```bash
  ssh root@46.101.159.116 tail -100 /tmp/iteq-server.log
  ```
- Check if port is listening:
  ```bash
  ssh root@46.101.159.116 ss -tlnp | grep 5401
  ```

### "Desktop app still shows old data"
- Restart desktop app completely (close all ITEQ windows)
- Check client.json:
  ```
  C:\ProgramData\ITEQ\client.json
  ```
  Should contain: `"baseUrl": "http://46.101.159.116:5401"`

### "Permission denied (SCP)"
- Ensure SSH key has proper permissions on Ubuntu:
  ```bash
  ssh root@46.101.159.116 chmod 600 ~/.ssh/authorized_keys
  ```

## Manual Deployment (if script fails)

If the deployment script doesn't work, deploy manually:

```powershell
# Copy source code
scp -r "e:\ITEQ SOLUTIONS LTD\...\src\*" root@46.101.159.116:/var/www/iteq/src/

# SSH into Ubuntu
ssh root@46.101.159.116

# On Ubuntu:
cd /var/www/iteq/src/ITEQ.Server.Api
rm -rf bin/Release/net8.0
dotnet publish -c Release --self-contained
pkill -f ITEQ.Server.Api
./bin/Release/net8.0/linux-x64/ITEQ.Server.Api &

# Verify:
curl http://localhost:5401/health
```

## Production Notes

- This deploys to a **live server** - ensure you test changes locally first
- Server will briefly restart during deployment (a few seconds downtime)
- Keep backups of /var/www/iteq before major deployments
- Monitor `/tmp/iteq-server.log` for any errors after deployment

## Support

Check server logs:
```bash
ssh root@46.101.159.116 tail -100 /tmp/iteq-server.log | grep -i error
```

Check API health:
```bash
curl http://46.101.159.116:5401/health
```

Test specific endpoints:
```bash
curl http://46.101.159.116:5401/api/customers
curl http://46.101.159.116:5401/api/vendors
curl http://46.101.159.116:5401/api/products
```
