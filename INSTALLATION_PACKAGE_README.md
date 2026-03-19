# ITEQ Enterprise System - Installation Package

**📦 Complete Installation Bundle**
**Version:** 2026.03 (March 16, 2026)
**Status:** ✅ Ready for Deployment

---

## 📋 Package Contents

This installation package contains everything needed to deploy ITEQ Enterprise System on another Windows 10/11 computer.

### 📂 Required Files for Installation

```
ITEQ_Installation_Package/
│
├── 📄 QUICK_START_INSTALLATION_GUIDE.md
│   └─ START HERE! Simple step-by-step guide (20-30 min)
│
├── 📄 INSTALLATION_PREREQUISITES.md
│   └─ Detailed guide for installing .NET 8.0 & PostgreSQL
│
├── 📄 SYSTEM_REQUIREMENTS.txt
│   └─ Complete system requirements checklist
│
├── 📄 INSTALLATION_GUIDE.html
│   └─ Detailed HTML installation guide (open in browser)
│
├── 📄 LICENSE_AGREEMENT.txt
│   └─ End User License Agreement (read before installing)
│
├── 📁 installer/
│   ├── ITEQ.Installer.Wizard/
│   │   └─ bin/Release/net8.0-windows/win-x64/
│   │      └─ ITEQ.Installer.Wizard.exe ⭐ MAIN INSTALLER
│   │          (Self-contained, includes .NET 8.0 runtime)
│   │          (Size: 9.2 MB)
│   │
│   ├── LICENSE_AGREEMENT.txt
│   └─ SHORTCUT_TROUBLESHOOTING.md
│
├── 📄 WMS_FINAL_TEST_SUMMARY.md
│   └─ Proof that all 10 WMS modules are working
│
├── 📄 WMS_TEST_REPORT.md
│   └─ Detailed testing report with endpoints and results
│
└── 📄 DEPLOYMENT_CHECKLIST.md
    └─ Post-installation verification checklist
```

---

## 🚀 Getting Started

### For First-Time Users: Start Here

1. **Read:** `QUICK_START_INSTALLATION_GUIDE.md` (5 minutes)
   - Overview of installation process
   - 5 simple steps to get running
   - Troubleshooting quick fixes

2. **Prepare:** `INSTALLATION_PREREQUISITES.md` (15 minutes)
   - Install .NET 8.0 Runtime
   - Install PostgreSQL 13+
   - Verify both are working

3. **Install:** Run the main installer
   - File: `installer/ITEQ.Installer.Wizard/bin/Release/net8.0-windows/win-x64/ITEQ.Installer.Wizard.exe`
   - Right-click → Run as Administrator
   - Follow on-screen prompts

### For Advanced Users: Detailed Approach

1. Review: `SYSTEM_REQUIREMENTS.txt`
2. Review: `INSTALLATION_GUIDE.html`
3. Verify prerequisites are met
4. Run installer with appropriate settings
5. Verify using: `DEPLOYMENT_CHECKLIST.md`

---

## ✅ Pre-Installation Checklist

Before starting, ensure you have:

### Hardware
- [ ] Windows 10 (Build 22000+) or Windows 11 64-bit
- [ ] Minimum 8 GB RAM (16 GB recommended)
- [ ] At least 2 GB free disk space
- [ ] Network connectivity

### Software (To Be Installed)
- [ ] .NET 8.0 Desktop Runtime (to be installed)
- [ ] PostgreSQL 13+ (to be installed)
- [ ] Administrator access on Windows computer

### Access
- [ ] Administrator credentials for Windows installation
- [ ] Will need to set PostgreSQL superuser password during installation

### Optional Verification
- [ ] Optional: Download these files first to another computer to test offline

---

## 📥 How to Prepare the Installation Package

### Option 1: USB Flash Drive (Recommended for Distribution)

**Files to copy to USB:**

1. Create folder on USB:
   ```
   USB:/ITEQ_Installation/
   ```

2. Copy these files and folders:
   ```
   ITEQ_Installation/
   ├── QUICK_START_INSTALLATION_GUIDE.md (COPY)
   ├── INSTALLATION_PREREQUISITES.md (COPY)
   ├── SYSTEM_REQUIREMENTS.txt (COPY)
   ├── INSTALLATION_GUIDE.html (COPY)
   ├── LICENSE_AGREEMENT.txt (COPY)
   ├── WMS_FINAL_TEST_SUMMARY.md (COPY)
   ├── WMS_TEST_REPORT.md (COPY)
   ├── DEPLOYMENT_CHECKLIST.md (COPY)
   └── installer/ (ENTIRE FOLDER - COPY)
       └── ITEQ.Installer.Wizard/
           └── bin/Release/net8.0-windows/win-x64/
               └── ITEQ.Installer.Wizard.exe
   ```

**Total size:** ~200 MB (due to installer's .NET runtime bundle)

**On target computer:**
1. Plug in USB drive
2. Open File Explorer
3. Navigate to `USB:/ITEQ_Installation/`
4. Open `QUICK_START_INSTALLATION_GUIDE.md` in Notepad or Markdown viewer
5. Follow the step-by-step guide

### Option 2: Network Share

**If sharing via network drive:**

1. Copy entire installer folder to network location
2. Share with appropriate permissions
3. On target computer:
   - Map network drive or access UNC path
   - Follow QUICK_START_INSTALLATION_GUIDE.md
   - Run installer from network location

### Option 3: Compressed Archive (.ZIP)

**Create a single .ZIP file:**

1. Select all files/folders listed above
2. Right-click → Send to → Compressed (zipped) folder
3. Name: `ITEQ_Installation_2026-03.zip`
4. Size: ~200 MB (compressed)

**On target computer:**
1. Extract ZIP file to convenient location
2. Open `QUICK_START_INSTALLATION_GUIDE.md`
3. Follow the step-by-step guide

---

## 📖 Document Guide

### QUICK_START_INSTALLATION_GUIDE.md (⭐ START HERE)
- **For:** First-time users, quick deployment
- **Time:** 20-30 minutes
- **Content:** Step-by-step installation with verification checks
- **Best for:** Most users

### INSTALLATION_PREREQUISITES.md
- **For:** Understanding prerequisite components
- **Time:** 15 minutes to read, 20 minutes to install prerequisites
- **Content:** Detailed .NET 8.0 and PostgreSQL installation
- **Best for:** Users installing on fresh Windows systems

### SYSTEM_REQUIREMENTS.txt
- **For:** Detailed system requirements
- **Time:** 5 minutes to read
- **Content:** Hardware, OS, software, permissions, antivirus compatibility
- **Best for:** IT administrators, pre-deployment verification

### INSTALLATION_GUIDE.html
- **For:** Comprehensive installation reference
- **How to open:** Right-click → Open with → Browser
- **Time:** 10 minutes to read
- **Content:** Detailed wizard walkthrough, troubleshooting
- **Best for:** Complex or non-standard deployments

### WMS_FINAL_TEST_SUMMARY.md
- **For:** Verification that all 10 WMS modules work
- **Time:** 2 minutes to read
- **Content:** Test results for all modules, API endpoints
- **Best for:** Quality assurance, post-installation verification

### WMS_TEST_REPORT.md
- **For:** Technical testing details
- **Time:** 5 minutes to scan
- **Content:** Detailed endpoint tests, response data, error analysis
- **Best for:** Developers, technical debugging

### DEPLOYMENT_CHECKLIST.md
- **For:** Post-installation verification
- **Time:** 5 minutes
- **Content:** Verification steps to confirm proper installation
- **Best for:** Final installation quality assurance

### LICENSE_AGREEMENT.txt
- **For:** Legal terms and conditions
- **Time:** Read before installation
- **Content:** EULA, license terms, limitations, liability
- **Best for:** Legal/compliance requirements

---

## 🎯 Installation Workflow

### Typical Installation Timeline

| Step | Task | Time | File |
|------|------|------|------|
| 1 | Read quick start guide | 5 min | QUICK_START_INSTALLATION_GUIDE.md |
| 2 | Install .NET 8.0 Runtime | 10 min | (Internet download) |
| 3 | Install PostgreSQL | 15 min | (Internet download) |
| 4 | Verify prerequisites | 5 min | INSTALLATION_PREREQUISITES.md |
| 5 | Run ITEQ Installer | 10 min | ITEQ.Installer.Wizard.exe |
| 6 | Verify installation | 5 min | DEPLOYMENT_CHECKLIST.md |
| **TOTAL** | **Complete setup** | **~50 minutes** | - |

**Note:** Requires internet access for downloading .NET 8.0 and PostgreSQL

---

## 💾 Installation Files Explained

### ITEQ.Installer.Wizard.exe (Main Installer)

**File:** `installer/ITEQ.Installer.Wizard/bin/Release/net8.0-windows/win-x64/ITEQ.Installer.Wizard.exe`

**Size:** 9.2 MB

**What it does:**
- Guides you through installation steps via wizard dialog
- Asks for configuration details (database, ports, paths)
- Deploys Server API to `C:\Program Files\ITEQ\Server\`
- Deploys Desktop App to `C:\Program Files\ITEQ\Desktop\`
- Creates configuration files
- Starts services automatically
- Launches desktop app on completion

**Features:**
- ✅ Self-contained (includes all dependencies)
- ✅ Includes bundled .NET 8.0 runtime
- ✅ Automatic server startup
- ✅ Database initialization
- ✅ Shortcut creation in Start Menu

**Installation Requirements:**
- Run as Administrator
- Windows 10/11 64-bit
- Administrator account
- ~500 MB free disk space
- PostgreSQL 13+ installed and running
- Network connectivity (optional, for updates)

---

## 🔧 Configuration After Installation

After successful installation, you may need to configure:

### Server Configuration
**File:** `C:\ProgramData\ITEQ\client.json`

```json
{
  "baseUrl": "http://localhost:5401"
}
```

**Modify if:**
- Server API is on different computer (change `localhost` to server IP)
- Server uses non-standard port (change `5401` to custom port)
- Using HTTPS (change `http://` to `https://`)

### Database Connection
**File:** `C:\ProgramData\ITEQ\appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=5432;Database=iteqdb;User Id=postgres;Password=***;"
  }
}
```

**Verify:**
- Database host: `localhost` (or server IP)
- Port: `5432` (default PostgreSQL port)
- Database name: `iteqdb`
- Username: `postgres`
- Password: Your PostgreSQL superuser password

---

## 🔐 Default Credentials (Change After First Login!)

| Component | Username | Password | Use |
|-----------|----------|----------|-----|
| **ITEQ Desktop** | `admin` | `admin123` | Application login |
| **PostgreSQL** | `postgres` | (Your password) | Database access |

**⚠️ Security Notice:**
- Change default ITEQ admin password immediately after first login
- Never share database credentials
- Restrict PostgreSQL access to authorized users only
- Enable backups before adding production data

---

## 🛠️ Troubleshooting Quick Links

### Common Issues During Installation

1. **"Installer won't run"**
   - Check: Run as Administrator
   - Check: System is Windows 10/11 64-bit
   - Review: INSTALLATION_PREREQUISITES.md

2. **"Cannot connect to database"**
   - Check: PostgreSQL is installed and running
   - Review: INSTALLATION_PREREQUISITES.md → Troubleshooting
   - Verify: Database credentials in installation dialog

3. **"Port 5401 already in use"**
   - Check: No other app on port 5401
   - Solution: Use different port (5402, 5403, etc.)
   - Update: `C:\ProgramData\ITEQ\client.json`

4. **"Desktop app won't start"**
   - Check: .NET 8.0 Runtime is installed
   - Check: Server API is running (netstat -ano | findstr :5401)
   - Review: QUICK_START_INSTALLATION_GUIDE.md → Troubleshooting

See detailed solutions in: `QUICK_START_INSTALLATION_GUIDE.md`

---

## 📞 Support Resources

### Documentation Files
- `QUICK_START_INSTALLATION_GUIDE.md` - Quick reference
- `INSTALLATION_GUIDE.html` - Detailed guide
- `SYSTEM_REQUIREMENTS.txt` - System specs

### Testing & Verification
- `WMS_FINAL_TEST_SUMMARY.md` - Proof system works
- `WMS_TEST_REPORT.md` - Technical test details
- `DEPLOYMENT_CHECKLIST.md` - Post-install verification

### Legal & License
- `LICENSE_AGREEMENT.txt` - Terms and conditions

### Contact Support
- For technical issues: [Support contact to be provided]
- For licensing questions: [Sales contact to be provided]

---

## ✨ What You'll Have After Installation

### Applications
- **Server API** running on http://localhost:5401
- **Desktop Application** with full WMS interface
- **Database** with schema and sample data

### 10 Functional WMS Modules
1. Warehouse Setup
2. Receiving (Stock In)
3. Putaway
4. Wave Picking
5. Stock Count
6. Replenishment
7. Stock Ledger
8. Stock Transfers
9. Stock Adjustments
10. Reorder Levels

### Ready-to-Use Features
- User authentication & JWT tokens
- Dashboard with KPIs
- Real-time data updates
- CSV export functionality
- Complete audit logging
- RESTful API backend
- Professional WPF UI

---

## 📋 Installation Verification

After installation completes, verify by checking:

✅ **Server Running**
```
netstat -ano | findstr :5401
```
Should show a process using port 5401

✅ **Desktop App Starts**
- Application launches without errors
- Login screen appears

✅ **Can Login**
- Username: `admin`
- Password: `admin123`
- Dashboard loads successfully

✅ **All 10 WMS Modules Visible**
- Navigate to Warehouse module
- Sidebar shows all 10 options
- No error messages

✅ **Database Connected**
- Data loads without errors
- No database connection messages

✅ **Logs Created**
- Folder: `C:\ProgramData\ITEQ\Logs\`
- Files: `server.log`, `desktop.log`
- Status: No error entries

---

## 🎯 Next Steps After Installation

### Immediate (First Hour)
1. [ ] Change admin password (Settings)
2. [ ] Create additional user accounts
3. [ ] Configure company information
4. [ ] Test each WMS module briefly

### Short-term (First Day)
1. [ ] Load master data (products, warehouses)
2. [ ] Configure user roles and permissions
3. [ ] Test end-to-end workflows
4. [ ] Set up regular backups

### Medium-term (First Week)
1. [ ] Train users on WMS operations
2. [ ] Import historical inventory data
3. [ ] Verify all custom configurations
4. [ ] Plan for scale-up if needed

---

## 📦 Distribution Checklist

Before distributing this package:

- [ ] All files included (see Package Contents above)
- [ ] QUICK_START_INSTALLATION_GUIDE.md is readable
- [ ] ITEQ.Installer.Wizard.exe is 9.2 MB
- [ ] LICENSE_AGREEMENT.txt is present
- [ ] Tested on fresh Windows 10/11 system
- [ ] All 10 WMS modules verified working
- [ ] Default credentials confirmed
- [ ] Support contact information provided

---

## 🚀 Ready to Deploy!

This package contains everything needed for a complete ITEQ Enterprise System installation.

**For single computer installation:** 50 minutes
**For multiple computers:** 30 minutes each (after first setup)

**Status:** ✅ Tested and approved for deployment
**Date:** March 16, 2026
**Version:** 2026.03

---

**Questions?** Refer to the appropriate documentation file above, or contact ITEQ Solutions Ltd support.

**Good luck with your installation!** 🎉
