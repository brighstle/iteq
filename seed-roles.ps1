$ErrorActionPreference = "Stop"

# ── Login ─────────────────────────────────────────────────────────────────
$tok = (Invoke-RestMethod "http://localhost:5401/auth/login" `
    -Method POST `
    -Body '{"username":"admin","password":"admin123"}' `
    -ContentType "application/json").token

$h = @{ Authorization = "Bearer $tok"; "Content-Type" = "application/json" }
Write-Host "Login OK" -ForegroundColor Green

# ── Fetch existing roles to avoid duplicates ─────────────────────────────
$existing = Invoke-RestMethod "http://localhost:5401/api/admin/roles" -Headers $h
$existingNames = $existing | ForEach-Object { $_.name }
Write-Host "Existing roles: $($existing.Count)"

# ── Role definitions ──────────────────────────────────────────────────────
# Format: @{ Name = "Role"; Permissions = @("perm1","perm2") }
# Available permissions: Sales, Inventory, Banking, Reports, Admin, Users, Settings

$roleDefs = @(

    # ─── SYSTEM / GLOBAL ─────────────────────────────────────────────────
    @{ Name = "System Administrator";   Permissions = @("Sales","Inventory","Banking","Reports","Admin","Users","Settings") }
    @{ Name = "Auditor";                Permissions = @("Reports","Inventory","Sales") }
    @{ Name = "Read-Only Viewer";       Permissions = @("Reports") }

    # ─── POS (Point of Sale) ─────────────────────────────────────────────
    @{ Name = "Cashier";                Permissions = @("Sales") }
    @{ Name = "POS Supervisor";         Permissions = @("Sales","Reports") }
    @{ Name = "POS Manager";            Permissions = @("Sales","Inventory","Reports") }
    @{ Name = "Returns & Refunds Clerk"; Permissions = @("Sales") }
    @{ Name = "Shift Supervisor";       Permissions = @("Sales","Reports") }

    # ─── WMS (Warehouse Management System) ───────────────────────────────
    @{ Name = "Warehouse Clerk";        Permissions = @("Inventory") }
    @{ Name = "Receiving Clerk";        Permissions = @("Inventory") }
    @{ Name = "Dispatch Clerk";         Permissions = @("Inventory","Sales") }
    @{ Name = "Stock Controller";       Permissions = @("Inventory","Reports") }
    @{ Name = "Warehouse Supervisor";   Permissions = @("Inventory","Reports") }
    @{ Name = "Warehouse Manager";      Permissions = @("Inventory","Reports","Settings") }
    @{ Name = "Inventory Analyst";      Permissions = @("Inventory","Reports") }
    @{ Name = "Logistics Coordinator";  Permissions = @("Inventory","Reports") }

    # ─── ERP (Enterprise Resource Planning) ──────────────────────────────
    @{ Name = "ERP Administrator";      Permissions = @("Sales","Inventory","Banking","Reports","Admin","Users","Settings") }
    @{ Name = "Operations Manager";     Permissions = @("Sales","Inventory","Reports") }
    @{ Name = "Sales Manager";          Permissions = @("Sales","Inventory","Reports") }
    @{ Name = "Sales Executive";        Permissions = @("Sales","Reports") }
    @{ Name = "Purchasing Manager";     Permissions = @("Inventory","Banking","Reports") }
    @{ Name = "Purchasing Officer";     Permissions = @("Inventory","Reports") }
    @{ Name = "Finance Manager";        Permissions = @("Banking","Reports","Settings") }
    @{ Name = "Senior Accountant";      Permissions = @("Banking","Reports") }
    @{ Name = "Accounts Payable Clerk"; Permissions = @("Banking","Reports") }
    @{ Name = "Accounts Receivable Clerk"; Permissions = @("Banking","Reports","Sales") }
    @{ Name = "Credit Controller";      Permissions = @("Sales","Banking","Reports") }
    @{ Name = "Tax Officer";            Permissions = @("Banking","Reports") }
    @{ Name = "Customer Service Rep";   Permissions = @("Sales","Reports") }
    @{ Name = "Store Manager";          Permissions = @("Sales","Inventory","Reports") }
    @{ Name = "Branch Manager";         Permissions = @("Sales","Inventory","Banking","Reports") }
    @{ Name = "General Manager";        Permissions = @("Sales","Inventory","Banking","Reports","Settings") }

    # ─── PAYROLL / HR ─────────────────────────────────────────────────────
    @{ Name = "HR Manager";             Permissions = @("Reports","Settings","Users") }
    @{ Name = "HR Officer";             Permissions = @("Reports","Users") }
    @{ Name = "Payroll Administrator";  Permissions = @("Banking","Reports","Settings") }
    @{ Name = "Payroll Officer";        Permissions = @("Banking","Reports") }
    @{ Name = "Recruitment Officer";    Permissions = @("Reports","Users") }
    @{ Name = "Training Coordinator";   Permissions = @("Reports") }
    @{ Name = "Leave Administrator";    Permissions = @("Reports","Users") }
    @{ Name = "Employee Self-Service";  Permissions = @("Reports") }
)

# ── Create roles and assign permissions ──────────────────────────────────
$created = 0
$skipped = 0
$failed  = 0

foreach ($def in $roleDefs) {
    if ($existingNames -contains $def.Name) {
        Write-Host "  SKIP  $($def.Name)" -ForegroundColor DarkGray
        $skipped++
        continue
    }

    try {
        # 1. Create role
        $body = @{ Name = $def.Name } | ConvertTo-Json
        $resp = Invoke-WebRequest "http://localhost:5401/api/admin/roles" `
            -Method POST -Body $body -Headers $h -UseBasicParsing
        $newRole = $resp.Content | ConvertFrom-Json

        # 2. Assign permissions
        $permBody = @{ RoleId = $newRole.id; Permissions = $def.Permissions } | ConvertTo-Json -Depth 3
        Invoke-WebRequest "http://localhost:5401/api/admin/roles/$($newRole.id)/permissions" `
            -Method PUT -Body $permBody -Headers $h -UseBasicParsing | Out-Null

        Write-Host ("  OK    {0,-35} [{1}]" -f $def.Name, ($def.Permissions -join ", ")) -ForegroundColor Green
        $created++
    }
    catch {
        Write-Host "  FAIL  $($def.Name): $($_.Exception.Message)" -ForegroundColor Red
        $failed++
    }
}

Write-Host ""
Write-Host "═══════════════════════════════════════" -ForegroundColor Cyan
Write-Host ("  Created : {0}" -f $created) -ForegroundColor Green
Write-Host ("  Skipped : {0} (already existed)" -f $skipped) -ForegroundColor Yellow
Write-Host ("  Failed  : {0}" -f $failed) -ForegroundColor $(if ($failed -gt 0) { "Red" } else { "Green" })
Write-Host "═══════════════════════════════════════" -ForegroundColor Cyan

# ── Final role list ───────────────────────────────────────────────────────
Write-Host ""
Write-Host "Final roles in system:" -ForegroundColor Cyan
$final = Invoke-RestMethod "http://localhost:5401/api/admin/roles" -Headers $h
$final | ForEach-Object { Write-Host "  · $($_.name)" }
Write-Host "  Total: $($final.Count) roles"
