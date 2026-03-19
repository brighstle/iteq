# ITEQ Enterprise System - Quick Start Installation Guide

**⏱️ Installation Time:** 20-30 minutes
**📋 Difficulty Level:** Beginner-friendly
**📅 Date:** March 16, 2026

---

## 🚀 Quick Start (5 Simple Steps)

### Step 1: Verify Your Windows

```
✓ Windows 10 (Build 22000+) or Windows 11 64-bit
✓ At least 8 GB RAM
✓ At least 2 GB free disk space
✓ Administrator account access
```

**Check your version:**
- Press `Win + Pause/Break` to open System Information
- Or right-click "This PC" → Properties

---

### Step 2: Install Prerequisites (15 minutes)

**Follow this EXACTLY in this order:**

#### 2A. Install .NET 8.0 Runtime (5 min)

1. Go to: https://dotnet.microsoft.com/download/dotnet/8.0
2. Click **Run Apps - .NET 8.0 Runtime**
3. Click **Windows x64** button
4. Click the downloaded `.exe` file
5. Click **Install**
6. Restart Windows when complete

**Verify:** Open Command Prompt, type: `dotnet --version`
Should show: `8.0.x` or higher ✓

---

#### 2B. Install PostgreSQL (10 min)

1. Go to: https://www.postgresql.org/download/windows/
2. Click **EDB Installer** link
3. Download **PostgreSQL 15.x** (or any 13+ version)
4. Run the installer, follow these settings:

| Step | Setting | Value |
|------|---------|-------|
| Installation | Default Location | ✓ Accept |
| Components | Select all options | ✓ Selected |
| Data Directory | Default | ✓ Accept |
| **Password** | **⚠️ VERY IMPORTANT** | **Create strong password** |
| Port | Default | `5432` ✓ |
| Locale | Default | English ✓ |

**🔐 Password Example:** `ITEQ@2026Admin`

**⚠️ Write down your password!** You'll need it later.

5. Click **Finish**
6. If asked to launch Stack Builder, **uncheck it** and finish

**Verify:** Open pgAdmin 4 from Start Menu → Should load in browser ✓

---

### Step 3: Download ITEQ Installer

Navigate to the installation files:

```
📁 e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\
   └─ installer\
      └─ ITEQ.Installer.Wizard\
         └─ bin\Release\net8.0-windows\win-x64\
            └─ ITEQ.Installer.Wizard.exe ← THIS FILE
```

**Or copy the entire installer folder to a USB drive** for another computer.

---

### Step 4: Run ITEQ Installer (10 minutes)

1. **Find the installer:**
   - File: `ITEQ.Installer.Wizard.exe` (9.2 MB)
   - Location: See Step 3 above

2. **Right-click installer** → **Run as Administrator**

   ⚠️ **IMPORTANT:** Always run as Administrator!

3. **Installation Wizard appears:**
   - Read license agreement
   - Click **I Agree**

4. **Installation Dialog:**

   | Field | Value | Example |
   |-------|-------|---------|
   | **Installation Path** | Where to install | `C:\Program Files\ITEQ` |
   | **Database Host** | PostgreSQL location | `localhost` |
   | **Database Port** | PostgreSQL port | `5432` |
   | **Database Name** | Database name | `iteqdb` |
   | **Database User** | PostgreSQL user | `postgres` |
   | **Database Password** | PostgreSQL password | `ITEQ@2026Admin` |
   | **Server Port** | ITEQ API port | `5401` |

   **Note:** These values auto-fill with defaults - just verify they're correct!

5. **Click Install** - Wait for completion (5-10 minutes)

6. **On Completion:**
   - ✓ Check: "Start ITEQ Server now"
   - ✓ Check: "Launch ITEQ Desktop"
   - Click **Finish**

---

### Step 5: Verify Installation

#### ✅ Check 1: Server is Running

Open Command Prompt and run:
```bash
netstat -ano | findstr :5401
```

**Expected result:** Shows a process ID (PID) number - Server is running! ✓

#### ✅ Check 2: Desktop App Launches

After installer finishes, ITEQ Desktop should automatically open.

**Welcome Screen** shows:
- Company name: "I-TEQ Solutions Ltd"
- Navigation buttons visible
- No error messages

#### ✅ Check 3: Login to System

When ITEQ Desktop opens, you'll see a login screen:

| Field | Value |
|-------|-------|
| Username | `admin` |
| Password | `admin123` |

- Enter credentials
- Click **Login**
- Should load main dashboard

#### ✅ Check 4: All WMS Modules Visible

In the application, click **Warehouse** module:

You should see a **sidebar with 10 options:**

**WMS Operations:**
- 📦 Warehouse Setup
- 📥 Receiving
- 📍 Putaway
- 🌊 Wave Picking
- ✓ Stock Count
- 🔄 Replenishment

**Inventory:**
- 📊 Stock Ledger
- 🔀 Stock Transfers
- ⚙️ Stock Adjustments
- ⚠️ Reorder Levels

If you see all 10 options: **Installation is successful!** ✅

---

## ❓ Troubleshooting Quick Fixes

### "Installation Failed" or Error During Install

**Solution:**
1. Run installer **as Administrator** (Right-click → Run as Administrator)
2. Close any antivirus temporarily
3. Verify .NET 8.0 is installed: `dotnet --version` in Command Prompt
4. Try again

### "Cannot connect to database"

**Solution:**
1. Verify PostgreSQL is running:
   - Press `Win + R`, type `services.msc`, Enter
   - Find **postgresql-x64-15** (or your version)
   - Should show: **Status = Started**
   - If stopped, right-click → **Start**

2. Verify password is correct:
   - Open pgAdmin 4
   - Try to login with same password used in installer

3. Restart PostgreSQL service:
   - In Services, right-click postgresql → **Restart**

### "Port 5401 already in use"

**Solution:**
1. Close other applications using that port
2. Or change port during installation to `5402`, `5403`, etc.
3. Update `C:\ProgramData\ITEQ\client.json`:
   - Change `"baseUrl": "http://localhost:5401"`
   - To: `"baseUrl": "http://localhost:5402"`
4. Restart ITEQ Server

### "Desktop app won't start"

**Solution:**
1. Restart Windows
2. Run Command Prompt as Administrator
3. Type: `dotnet --version` - Should show 8.0.x
4. If not installed, reinstall .NET 8.0 Runtime
5. Restart and try again

---

## 📂 Installation Locations

After successful installation, files are located at:

```
C:\Program Files\ITEQ\
├── Server\
│   ├── ITEQ.Server.Api.exe (Server application)
│   └── [dependencies]
└── Desktop\
    ├── ITEQ.Desktop.Wpf.exe (Desktop application)
    └── [dependencies]

C:\ProgramData\ITEQ\
├── client.json (Configuration file)
├── Logs\
│   ├── server.log
│   ├── desktop.log
│   └── errors.log
└── Database\ (if local PostgreSQL)
```

---

## 🔑 Default Login Credentials

| Field | Value |
|-------|-------|
| **Username** | `admin` |
| **Password** | `admin123` |
| **Role** | SuperAdmin (full access) |

**Important:**
- Change default password after first login
- Never share credentials with unauthorized users
- Store securely (password manager recommended)

---

## 📊 System Details After Installation

After successful installation, your system will have:

| Component | Location | Port | Status |
|-----------|----------|------|--------|
| **Server API** | `C:\Program Files\ITEQ\Server\` | 5401 | Running |
| **Desktop App** | `C:\Program Files\ITEQ\Desktop\` | - | Installed |
| **PostgreSQL** | `C:\Program Files\PostgreSQL\15\` | 5432 | Running |
| **Database** | `iteqdb` on localhost | 5432 | Created |

---

## ✨ What's Installed?

### **10 WMS Modules** (All Tested & Functional)

**Warehouse Operations (6):**
- Manage warehouses and bin locations
- Receive and process incoming stock
- Assign inventory to bins
- Create picking waves for orders
- Conduct physical inventory counts
- Create replenishment orders

**Inventory Management (4):**
- View complete stock movement history
- Transfer inventory between warehouses
- Adjust stock quantities
- Monitor reorder levels and recommendations

### **Integrated Features:**
- User authentication with JWT tokens
- Real-time dashboard with KPIs
- Comprehensive audit logging
- Export to CSV functionality
- Professional WPF desktop interface
- RESTful API backend

---

## 🆘 Getting Support

If you encounter issues:

1. **Check logs:**
   ```
   C:\ProgramData\ITEQ\Logs\
   ```
   - Review error messages
   - Note exact error text

2. **Check this guide:**
   - Troubleshooting section (above)
   - SYSTEM_REQUIREMENTS.txt
   - INSTALLATION_GUIDE.html

3. **Common issues checklist:**
   - ✓ Windows is 64-bit? (`Win+Pause/Break` → System type)
   - ✓ .NET 8.0 installed? (`dotnet --version`)
   - ✓ PostgreSQL running? (Services → postgresql-x64-15)
   - ✓ Ports free? (netstat -ano | findstr :5401)
   - ✓ Administrator privileges? (UAC allowed for installer)

4. **Contact Support:**
   - Email: support@iteqsolutions.com
   - Include: Error message, system info, logs from C:\ProgramData\ITEQ\Logs\

---

## 📋 Completion Checklist

After installation, verify:

- [ ] Windows 10/11 64-bit
- [ ] .NET 8.0 Runtime installed
- [ ] PostgreSQL 13+ installed and running
- [ ] ITEQ Installer ran successfully
- [ ] Server API running on port 5401
- [ ] Desktop app launches without errors
- [ ] Can login with admin / admin123
- [ ] See all 10 WMS modules in Warehouse section
- [ ] No error messages in logs
- [ ] Network connectivity confirmed

**If all items are checked:** ✅ **Installation Complete & Ready to Use!**

---

## 🚀 Next Steps

1. **First-time setup (5 minutes):**
   - Change admin password (Settings)
   - Create additional user accounts
   - Configure company information

2. **Test the system (10 minutes):**
   - Create test warehouse
   - Create test products
   - Test inventory transactions
   - Verify report generation

3. **Production preparation:**
   - Load master data (products, warehouses)
   - Configure user roles and permissions
   - Set up backup procedures
   - Document custom configurations

---

## 📚 Additional Documentation

- **INSTALLATION_GUIDE.html** - Detailed installation instructions
- **INSTALLATION_PREREQUISITES.md** - Component prerequisite guide
- **SYSTEM_REQUIREMENTS.txt** - Full system requirements
- **WMS_FINAL_TEST_SUMMARY.md** - Testing report for all 10 modules
- **LICENSE_AGREEMENT.txt** - End User License Agreement

---

**🎉 Congratulations! You have successfully installed ITEQ Enterprise System!**

**Version:** 2026.03 (March 16, 2026)
**Status:** ✅ Tested & Approved
**Support:** ITEQ Solutions Ltd
