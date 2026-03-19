# System Restoration Guide

## Problem Analysis
The conversation context shows all implementations were created, but the actual codebase contains only placeholder stubs. This means the changes were never properly deployed or were rolled back.

## Files Needing Restoration

### 1. Views (Desktop/Views/*.xaml.cs)
- **CustomersView.xaml.cs** - Load from `api/erp/customers`, show grid with Phone/Email/Location/Balance, Add/Edit dialogs
- **VendorsView.xaml.cs** - Load from `api/vendors`, full CRUD operations  
- **InventoryWmsView.xaml.cs** - Load from `api/products`, Add/Edit products, stock filtering
- **EmployeesView.xaml.cs** - Load from `api/employees`, Add/Edit with department/salary
- **BankingView.xaml.cs** - Load transactions from `api/erp/payments`, Write Check/Deposit dialogs
- **AdminView.xaml.cs** - Load users from `auth/users`, Test API, Add User dialog
- **ReportsView.xaml.cs** - Generate actual reports from data

### 2. Dialogs (Desktop/Views/*Dialog.xaml.cs)
- **CustomerDialog.xaml.cs** - Field validation, POST/PUT to `api/erp/customers`
- **VendorDialog.xaml.cs** - POST/PUT to `api/vendors`
- **ProductDialog.xaml.cs** - POST/PUT to `api/products`
- **EmployeeDialog.xaml.cs** - POST/PUT to `api/employees` with DatePicker for HireDate
- **DepositDialog.xaml.cs** - Capture deposit info, return values
- **WriteCheckDialog.xaml.cs** - Capture check info, return values
- **AddUserDialog.xaml.cs** - POST to `auth/register` with password validation

### 3. API Endpoints  (Server.Api/Controllers/*.cs)
- **AuthController.cs** - Add `POST auth/register` and `GET auth/users` endpoints (context shows these were added but may not be deployed)

### 4. Client Library (Client.Common/ApiClient.cs)
- **ApiClient.cs** - Add `PutAsync(string, HttpContent)` and `DeleteAsync(string)` methods (context shows these were added)

## Current State vs Expected State

| Component | Current | Expected (Per Context) |
|-----------|---------|----------------------|
| Customer entity | ✅ Has Phone/Email/Location/Balance | ✅ Correct |
| Vendor entity | ✅ Exists with all fields | ✅ Correct |
| Employee entity | ✅ Exists with all fields | ✅ Correct |
| CustomerView | ❌ Placeholder | ✅ Full implementation with data grid |
| VendorController API | ✅ Exists | ✅ Correct |
| CustomerDialog | ❌ Empty stub | ✅ Full form with validation |
| ApiClient.PutAsync | ❓ Unknown | ✅ Should exist |
| auth/register endpoint | ❓ Unknown | ✅ Should exist |

## Restoration Steps

1. **Verify API Endpoints Exist:**
   - Check if `api/vendors`, `api/employees`, `auth/register` routes work
   - Test with Postman or test-api-endpoints.ps1

2 **Restore View Implementations:**
   - Replace each View code-behind with proper data loading
   - Wire up dialog show/hide logic
   - Add search/filter functionality

3. **Restore Dialog Implementations:**
   - Add field validation
   - Add API POST/PUT calls
   - Add error handling

4. **Build and Deploy:**
   ```powershell
   cd "E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ"
   dotnet build
   publish-and-deploy.bat
   ```

5. **Apply Database Migration:**
   - Migration `AddVendorEmployeeAndCustomerFields` should auto-apply on server startup
   - Verify `Vendors` and `Employees` tables exist in database

## Quick Test Checklist

After restoration:
- [ ] Login works with admin/admin123
- [ ] Customers view loads data from API
- [ ] Add Customer dialog saves to database
- [ ] Vendors view loads data
- [ ] Employees view loads data
- [ ] Banking view shows transactions
- [ ] Admin view loads users
- [ ] No "coming soon" or "placeholder" messages

## Root Cause
The conversation hit the token limit before running `deploy-update.bat`, so all the created implementations never got deployed to `C:\Program Files\ITEQ\`. The published binaries in `publish/` folder are old.
