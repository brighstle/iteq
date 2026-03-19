# ITEQ System - Deployment & Testing Checklist

## ✅ PHASE 1: IMPLEMENTATION COMPLETE

### Code Changes
- [x] Audit performed on entire ITEQ system
- [x] ReportsController.cs fixed (6 methods using real data instead of mock)
- [x] PosSalesController.cs enhanced (added 2 new report endpoints)
- [x] PosSalesController.cs verified (sales posting logic already complete)
- [x] Server.Api compiled successfully (0 errors)
- [x] Server published to: `publish/server-fixed/`
- [x] Desktop app verified (no changes needed for this phase)

### Documentation Created
- [x] AUDIT_AND_IMPLEMENTATION_PLAN.md (full system audit results)
- [x] IMPLEMENTATION_SUMMARY.md (detailed changes and test plan)
- [x] EXECUTIVE_SUMMARY.md (high-level overview)
- [x] DEPLOYMENT_CHECKLIST.md (this file)

---

## 🚀 PHASE 2: DEPLOYMENT (USER ACTION REQUIRED)

### Pre-Deployment
- [ ] Backup current server installation (C:\Program Files\ITEQ\Server\)
- [ ] Backup database (if applicable)
- [ ] Ensure you have access to elevated command prompt or Task Manager

### Deployment Steps
- [ ] **STOP** the running ITEQ.Server.Api.exe process
  - Option A: Task Manager → Find "ITEQ.Server.Api.exe" → End Task
  - Option B: `powershell -Command "Get-Process -Name 'ITEQ.Server.Api' -ErrorAction Ignore | Stop-Process -Force"`

- [ ] **COPY** updated files to deployment location
  - Source: `e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\publish\server-fixed\*`
  - Destination: `C:\Program Files\ITEQ\Server\` (overwrite all)
  - OR copy to new folder and update config paths

- [ ] **VERIFY** folder structure
  - C:\Program Files\ITEQ\Server\ITEQ.Server.Api.exe (exists)
  - C:\Program Files\ITEQ\Server\ITEQ.Server.Api.runtimeconfig.json (exists)
  - C:\Program Files\ITEQ\Server\dotnet\ folder (exists, contains .NET 8.0 runtime)

- [ ] **START** the server
  - Run: `C:\Program Files\ITEQ\Server\ITEQ.Server.Api.exe`
  - Or run batch file that starts it

- [ ] **VERIFY** server is running
  - Test URL: `http://localhost:5401/health`
  - Expected response: `{"status":"ok"}`
  - Status bar shows "Server: Connected" in Desktop app

---

## 📋 PHASE 3: FUNCTIONAL TESTING (USER ACTION REQUIRED)

### Test 1: Verify Reports Show Real Data ✅
**Goal**: Confirm reports use actual business data, not mock/hardcoded values

1. [ ] Start Desktop Application (C:\Program Files\ITEQ\Desktop\ITEQ.Desktop.Wpf.exe)
2. [ ] Navigate to **Reports** module
3. [ ] Open **Daily Sales** report
   - [ ] Should show dates and actual sales amounts (not empty)
   - [ ] Should show real transaction counts
   - [ ] If no sales exist, create a test sale first (see Test 2)

4. [ ] Open **Profit & Loss** report
   - [ ] Should show actual revenue from POSSales
   - [ ] COGS should be calculated from real product costs (not fixed 60%)
   - [ ] Gross profit should be different if COGS/revenue changes

5. [ ] Open **AR Aging** report
   - [ ] Should show real customer names (not "Customer A", "Customer B", "Customer C")
   - [ ] Should show actual customer balances
   - [ ] If no customers, this is OK

6. [ ] Open **AP Aging** report
   - [ ] Should show real vendor names (not "Vendor A", "Vendor B")
   - [ ] Should show actual vendor balances
   - [ ] If no vendors, this is OK

7. [ ] Open **Stock Valuation** report
   - [ ] Should show actual inventory quantities (not random/hash-based)
   - [ ] Should show real product names and SKUs
   - [ ] Should calculate total value = Qty × UnitCost

**PASS/FAIL**: [ ] All reports show real data | [ ] Some reports still show mock data (ISSUE)

---

### Test 2: Verify POS Sales → Inventory Deduction ✅
**Goal**: Confirm when you make a sale, inventory is automatically deducted

**Prerequisite**: Have at least one product in stock

1. [ ] In Desktop app, navigate to **POS** (Point of Sale)
2. [ ] Enter a test product (or scan barcode)
3. [ ] Set quantity (e.g., 2 units)
4. [ ] Select payment method and enter amount
5. [ ] Click "Save & Print" or "Take Payment"
6. [ ] Note the Sale Number (e.g., "SA20260316121530")

7. [ ] **Verify in Database** (use SQL tool or database client):
   - [ ] Query POSSales table → Find the sale by SaleNo
     - Expected: Status = "COMPLETED", Total > 0
   - [ ] Query POSSaleItems table → Find items for this sale
     - Expected: Qty, UnitPrice, LineTotal populated
   - [ ] Query POSPayment table → Find payment for this sale
     - Expected: Method, Amount populated
   - [ ] Query POSInventories table → Check product stock
     - Expected: QtyOnHand decreased by (2) units
   - [ ] Query POSStockMoves table → Find entry with ReferenceId = SaleNo
     - Expected: MoveType="SALE_OUT", Qty=(2), ReferenceType="DIRECT_SALE"

8. [ ] **Verify in Reports**:
   - [ ] Go to Reports → Daily Sales
   - [ ] Should show today's sale in the list
   - [ ] Total should include this sale amount

**PASS/FAIL**: [ ] Inventory decreased | [ ] Inventory NOT decreased (ISSUE) | [ ] Stock movement NOT created (ISSUE)

---

### Test 3: Verify New Report Endpoints ✅
**Goal**: Confirm new per-product and per-customer reports work

1. [ ] Using Postman or browser, test endpoints:
   - [ ] GET `http://localhost:5401/api/pos-sales/by-product`
     - Expected: JSON array with ProductId, ProductName, QuantitySold, TotalRevenue
   - [ ] GET `http://localhost:5401/api/pos-sales/by-customer`
     - Expected: JSON array with CustomerId, TransactionCount, TotalAmount, AverageTransaction

2. [ ] Create 2-3 more POS sales with different products/customers
3. [ ] Run the endpoints again
   - [ ] Results should change (updated data)
   - [ ] Totals should be accurate

**PASS/FAIL**: [ ] Both endpoints return valid data | [ ] Endpoints return errors (ISSUE)

---

## 🏁 FINAL VERIFICATION

### System Health Check
- [ ] Server running (Health endpoint returns OK)
- [ ] Desktop app connects to server (no connection errors)
- [ ] Database accessible (reports load without errors)
- [ ] All 4 test suites above passing

### What Should Be Different From Before
**BEFORE FIX**:
- Reports showed hardcoded customer names ("Customer A", "Customer B")
- Reports showed dummy vendor names ("Vendor A", "Vendor B")
- Stock valuation showed random quantities
- Reports had fixed 60% COGS (not real costs)

**AFTER FIX** (what you should see now):
- Reports show real customer names from database
- Reports show real vendor names from database
- Stock valuation shows actual inventory quantities
- P&L calculates real COGS from actual sold items
- POS sales automatically deduct inventory

---

## 📊 TEST RESULTS TEMPLATE

**Date Tested**: _______________
**Tester**: _______________
**Server Version**: Fixed (from publish/server-fixed/)

| Test | Pass | Fail | Notes |
|------|------|------|-------|
| Reports - Daily Sales | [ ] | [ ] | |
| Reports - Profit & Loss | [ ] | [ ] | |
| Reports - AR Aging (real customers) | [ ] | [ ] | |
| Reports - AP Aging (real vendors) | [ ] | [ ] | |
| Reports - Stock Valuation | [ ] | [ ] | |
| POS Sale → Inventory Deduction | [ ] | [ ] | |
| Stock Movement Entry Created | [ ] | [ ] | |
| New Endpoint: by-product | [ ] | [ ] | |
| New Endpoint: by-customer | [ ] | [ ] | |
| Overall System Health | [ ] | [ ] | |

**Summary**: _______________________________________________

---

## 🆘 TROUBLESHOOTING

### Server Won't Start
- Ensure old process is completely killed (check Task Manager)
- Check C:\ProgramData\ITEQ\Logs\ for error messages
- Verify database connection string in C:\ProgramData\ITEQ\server.json
- Try running `ITEQ.Server.Api.exe` from command line to see error output

### Reports Still Show Mock Data
- Verify you deployed from `publish/server-fixed/` (not old `publish/server/`)
- Check DLL timestamp: ITEQ.Server.Api.dll should be today's date
- Restart server and clear browser cache
- Check browser console for JavaScript errors

### POS Sale Doesn't Deduct Inventory
- Verify POSInventories table has entry for (StoreId, ProductId)
- Check QtyOnHand > 0 before sale
- Query POSStockMoves table to confirm entry exists
- Check database for error logs

### Desktop App Won't Connect to Server
- Verify Health endpoint works: `curl http://localhost:5401/health`
- Check client.json location: C:\ProgramData\ITEQ\client.json
- Verify baseUrl in client.json points to: `http://localhost:5401`
- Restart Desktop application

---

## ✅ SIGN-OFF

Once all tests pass, the system is ready for production use.

**Test Started**: _______________
**Test Completed**: _______________
**Approved By**: _______________

---

**Documents Available**:
1. AUDIT_AND_IMPLEMENTATION_PLAN.md - Detailed audit findings
2. IMPLEMENTATION_SUMMARY.md - Technical changes and endpoints
3. EXECUTIVE_SUMMARY.md - Management overview
4. DEPLOYMENT_CHECKLIST.md - This file (step-by-step guide)

**Support**: Review log files in C:\ProgramData\ITEQ\Logs\ for any issues.

