# 🚀 Quick Start: Inventory Module Testing

**Status:** ✅ READY FOR TESTING
**Build Date:** 2026-03-16
**Compiled:** e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\publish_test\

---

## 📋 What to Test

### 6 Inventory Features Are Now Available:

| # | Feature | Navigation | Test | Expected |
|---|---------|-----------|------|----------|
| 1 | **Receive Items** (Stock In) | Inventory → Receive Items | Add stock | `POST /api/inventory/stockin` ✅ |
| 2 | **Stock Adjustments** | Inventory → Stock Adjustments | Adjust qty | `POST /api/inventory/adjust` ✅ |
| 3 | **Stock Transfers** | Inventory → Stock Transfers | Transfer between warehouses | `POST /api/inventory/transfers` ✅ |
| 4 | **Stock Ledger** | Warehouse → Stock Ledger | View transaction log | `GET /api/inventory/ledger` ✅ |
| 5 | **Items Master** | Inventory → Items | Manage products | `GET /api/inventory/products` ✅ |
| 6 | **Reorder Levels** | Inventory → Reorder Levels | Check low stock | `GET /api/inventory/reorder-levels` ✅ |

---

## 🧪 Testing Instructions

### Step 1: Start the App
```bash
# Option A: Run from publish folder
"e:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\publish_test\ITEQ.Desktop.Wpf.exe"

# Option B: Run from Visual Studio
dotnet run --project src/ITEQ.Desktop.Wpf -c Release
```

### Step 2: Login
- Username: `admin`
- Password: `admin123` (or as configured)

### Step 3: Navigate to Inventory
Click menu: **Inventory** → You'll see the dashboard with 6 tiles

---

## 🧮 Test Sequence (15 minutes)

### Test 1: Receive Items (3 min)
```
1. Click 📥 "Receive Items" tile
2. Select product: "PROD-001" (from dropdown)
3. Qty: 100
4. Cost: 500 (Ksh)
5. Reference: GRN-20260316-001
6. Click "➕ Receive"
✅ Expect: Record in grid + success message
```

### Test 2: Stock Adjustments (3 min)
```
1. Click ⚙️ "Stock Adjustments" tile
2. Select product: "PROD-002"
3. Adjust By: +50 (add stock)
4. Reason: "Stock Take"
5. Click "✓ Adjust"
✅ Expect: Grid updates + adjustment ID shown
```

### Test 3: Stock Transfers (3 min)
```
1. Click 🔄 "Stock Transfers" tile
2. Product: "PROD-001"
3. From: "Main Store"
4. To: "Branch Store"
5. Qty: 30
6. Click "→ Transfer"
✅ Expect: Transfer ID + grid updates
```

### Test 4: Stock Ledger (3 min)
```
1. Click 📊 "Stock Ledger" tile
2. Click "🔍 Filter"
3. View results (all transactions logged)
4. Click "📥 Export CSV"
5. Save to desktop
✅ Expect: CSV file with all transactions
```

### Test 5: Items Master (3 min)
```
1. Click 📦 "Items" tile
2. Verify grid shows all products
3. Search for SKU (type in search box)
4. View product details
✅ Expect: Products list with stock levels
```

---

## ✅ Success Criteria

All tests PASS if:
- [ ] No errors/exceptions appear
- [ ] Forms accept input and submit
- [ ] Data appears in grids after operations
- [ ] Status messages show on success
- [ ] CSV export creates valid file
- [ ] Quantities update correctly
- [ ] Dates display in correct format

---

## 🔧 Troubleshooting

| Issue | Solution |
|-------|----------|
| "Server returned 404" | Check that backend is running on port 5401 |
| "Form won't submit" | Verify all required fields are filled |
| "Empty grid" | Click Refresh button to reload data |
| "Can't export CSV" | Check Windows permissions on Desktop folder |
| "App crashes" | Check if .NET 8 runtime is installed |

---

## 📞 Support

If tests fail:
1. Check server is running: `curl http://localhost:5401/health`
2. Check client.json exists: `C:\ProgramData\ITEQ\client.json`
3. Check user has read/write permissions to temp folders
4. Review log files if app crashes

---

## 📊 Test Results Template

```
Test Date: _______________
Tester: ___________________
Build: ITEQ.Desktop.Wpf v.2026.03.16

RESULTS:
☐ Receive Items: PASS / FAIL
☐ Stock Adjustments: PASS / FAIL
☐ Stock Transfers: PASS / FAIL
☐ Stock Ledger: PASS / FAIL
☐ Items Master: PASS / FAIL
☐ Reorder Levels: PASS / FAIL

Overall: ☐ PASS  ☐ FAIL

Notes:
_________________________________
_________________________________
```

---

**Ready to test? Just run the app and start with Test 1!** 🚀
