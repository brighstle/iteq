# Inventory Module - Complete Testing Plan

**Date:** 2026-03-16
**Status:** Ready for Testing
**Build:** 0 Errors

---

## 📋 Test Execution Guide

### How to Access the Inventory Module

1. **From Desktop App:** Navigate → **Inventory** menu
2. **Dashboard Entry Point:** `InventoryDashboardView` (6 operation tiles)
3. **Direct Navigation Keys:**
   - `inventory` → Dashboard
   - `inventorydash` → Dashboard
   - `items` → Items Master
   - `receiveitems` → Receive Items
   - `stockadjust` → Stock Adjustments
   - `stockledger` → Stock Ledger
   - `invledger` → Stock Ledger (alias)
   - `transfers` → Stock Transfers
   - `reorderlevels` → Reorder Levels

---

## ✅ Test Case 1: RECEIVE ITEMS (Stock In)

**Endpoint:** `POST /api/inventory/stockin`

### Pre-requisite Check
```
GET /api/inventory/products
Expected: List of products with Sku, Name, CostPrice, QtyOnHand
```

### Test Steps
1. Open **Inventory** → **Receive Items** tile
2. Select a product from dropdown (e.g., "SKU001")
3. Verify product name auto-fills
4. Enter:
   - **Quantity:** 50
   - **Unit Cost (Ksh):** 1500
   - **Reference:** GRN-2026-001
5. Click **➕ Receive** button
6. Verify:
   - ✅ Success message appears
   - ✅ Record appears in grid below
   - ✅ Fields clear for next entry

### Expected Response
```json
POST /api/inventory/stockin
{
  "productId": "guid-here",
  "quantity": 50,
  "cost": 1500,
  "reference": "GRN-2026-001"
}
Response: Guid (transaction ID)
```

### Grid Verification
Columns should display:
- Reference, SKU, Product Name, Qty Received, Unit Cost, Total Value, DateTime

---

## ✅ Test Case 2: STOCK ADJUSTMENTS

**Endpoints:**
- `GET /api/inventory/adjustments` (load history)
- `POST /api/inventory/adjust` (create adjustment)

### Pre-requisite Check
```
GET /api/inventory/products
GET /api/inventory/adjustments
Expected: List of adjustment records
```

### Test Steps
1. Open **Inventory** → **Stock Adjustments** tile
2. Select a product (e.g., "SKU002")
3. View "Current Qty" (auto-filled)
4. Enter:
   - **Adjust By:** +25 (positive for add, negative for remove)
   - **Reason:** "Stock Take" (dropdown)
   - **Notes:** Optional notes
5. Click **✓ Adjust** button
6. Verify:
   - ✅ Success message
   - ✅ Grid refreshes with new adjustment
   - ✅ Adjustment appears with correct Adj #, Date, Reason

### Expected Response
```json
POST /api/inventory/adjust
{
  "productId": "guid-here",
  "qtyDelta": 25,
  "reason": "Stock Take",
  "warehouseId": null,
  "adjustedBy": "Admin"
}
Response: Guid (adjustment ID)
```

### Dropdown Reasons to Test
- Damage
- Theft
- Expiry
- Count Variance
- Stock Take
- Other

### Grid Verification
Columns should display:
- Adj #, Date, SKU, Item Name, Warehouse, Reason, Qty Adjusted, Adjusted By, Status

---

## ✅ Test Case 3: STOCK TRANSFERS (Inter-Warehouse)

**Endpoints:**
- `GET /api/inventory/transfers` (load history)
- `POST /api/inventory/transfers` (create transfer)

### Pre-requisite Check
```
GET /api/inventory/products
GET /api/inventory/transfers
Expected: List of transfer records
```

### Test Steps
1. Open **Inventory** → **Stock Transfers** tile
2. Select product (e.g., "SKU003")
3. Enter:
   - **From Warehouse:** Main Store
   - **To Warehouse:** Branch Store
   - **Quantity:** 30
   - **Reference:** TRF-2026-001
4. Verify "Available" shows current stock
5. Click **→ Transfer** button
6. Verify:
   - ✅ Success message
   - ✅ Transfer appears in history grid
   - ✅ Correct from/to warehouses displayed

### Expected Response
```json
POST /api/inventory/transfers
{
  "productId": "guid-here",
  "fromWarehouseId": "guid-here",
  "toWarehouseId": "guid-here",
  "quantity": 30,
  "reference": "TRF-2026-001",
  "requestedBy": "Admin"
}
Response: Guid (transfer ID)
```

### Grid Verification
Columns should display:
- Transfer #, Date, SKU, Item Name, From Warehouse, To Warehouse, Qty, Status, Requested By

---

## ✅ Test Case 4: INVENTORY LEDGER (Transaction Log)

**Endpoint:** `GET /api/inventory/ledger`

### Test Steps
1. Open **Inventory** → **Stock Ledger** tile
2. Verify data grid loads with existing transactions
3. Test **Filters:**
   - Select product from "Product SKU" dropdown
   - Set "From Date" to 2026-01-01
   - Set "To Date" to today's date
   - Click **🔍 Filter**
4. Verify filtered results display correctly
5. Test **Export CSV:**
   - Click **📥 Export CSV**
   - Choose save location
   - Verify file downloads with all ledger entries

### Expected Response
```json
GET /api/inventory/ledger
Response: [
  {
    "id": "guid",
    "productId": "guid",
    "warehouseId": "guid",
    "date": "2026-03-16T10:30:00",
    "qtyIn": 50,
    "qtyOut": 0,
    "balance": 150
  }
]
```

### Grid Verification
Columns should display:
- Date, Product ID, Warehouse ID, Qty In, Qty Out, Balance

### CSV Verification
File should contain headers:
```
Date,Product ID,Warehouse ID,Qty In,Qty Out,Balance
```

---

## ✅ Test Case 5: ITEMS MASTER

**Endpoint:** `GET /api/inventory/products`

### Test Steps
1. Open **Inventory** → **Items Master** tile
2. Verify grid displays all products
3. Test **Scan/Search:**
   - Enter SKU in search box (e.g., "SKU001")
   - Press Enter or wait for auto-filter
   - Verify filtered results
4. Test **Add Item:**
   - Click **+ Add Item** button
   - Fill in form (SKU, Name, Category, etc.)
   - Click **Add** → should return to list
5. Test **Edit Item:**
   - Select item from grid
   - Click **✎ Edit**
   - Modify fields
   - Click **Save**
6. Test **Delete Item:**
   - Select item
   - Click **🗑 Delete**
   - Confirm deletion

---

## 🧪 Test Scenarios

### Scenario A: Complete Workflow
```
1. Receive stock (TEST 1)
   → Qty increases in Items Master
   → Entry appears in Stock Ledger

2. Adjust stock down (TEST 2)
   → Qty decreases
   → Adjustment logged

3. Transfer stock (TEST 3)
   → Source warehouse qty decreases
   → Destination warehouse qty increases
   → Transfer logged in ledger

4. Export ledger (TEST 4)
   → CSV contains all transactions
   → Can open in Excel
```

### Scenario B: Error Handling
```
Test Cases:
1. Receive items with invalid quantity
   → Should show "Enter valid quantity"

2. Adjust with zero quantity
   → Should show "Adjustment quantity cannot be zero"

3. Transfer with same source/destination
   → Should show "Source and destination must be different"

4. Transfer with insufficient stock
   → Backend should return 400 "Insufficient stock"
```

### Scenario C: Data Validation
```
1. Negative quantities → Should be rejected
2. Empty product selection → Should show warning
3. Missing required fields → Should disable Save button
4. Date format validation → Should accept yyyy-MM-dd
```

---

## 📊 Expected Results Summary

| Test | Endpoint | Expected Status | Notes |
|------|----------|-----------------|-------|
| Receive Items | POST /api/inventory/stockin | 200 OK | Returns transaction ID |
| Stock Adjust | POST /api/inventory/adjust | 200 OK | Returns adjustment ID |
| Stock Transfer | POST /api/inventory/transfers | 200 OK | Returns transfer ID |
| Ledger Query | GET /api/inventory/ledger | 200 OK | Returns array of entries |
| Adjustments List | GET /api/inventory/adjustments | 200 OK | Returns array of adjustments |
| Transfers List | GET /api/inventory/transfers | 200 OK | Returns array of transfers |
| Products List | GET /api/inventory/products | 200 OK | Returns array with stock levels |

---

## 🔍 Verification Checklist

- [ ] All 6 inventory tiles appear in dashboard
- [ ] Dashboard opens sub-modules in separate windows
- [ ] Receive Items form accepts valid input
- [ ] Stock Adjustments loads and displays history
- [ ] Stock Transfers shows warehouse dropdowns
- [ ] Stock Ledger displays all transactions
- [ ] CSV export creates valid file
- [ ] All grids display data without errors
- [ ] Status messages show on operations
- [ ] Refresh buttons reload data
- [ ] Date/time formats display correctly
- [ ] Currency shows as "Ksh" with 2 decimals
- [ ] Quantities display as integers (N0)

---

## 🚀 Deployment Checklist

- [ ] Build: 0 Errors, 0 Critical Warnings
- [ ] All endpoints tested and working
- [ ] Forms submit correctly
- [ ] Error messages user-friendly
- [ ] Navigation wired in ShellView
- [ ] Database mutations logged in ledger
- [ ] CSV export functions properly
- [ ] App restarts without crashes

---

## 📝 Known Issues / Notes

None currently - Ready for UAT

---

**Test Date:** _____________
**Tester Name:** _____________
**Results:** PASS / FAIL
