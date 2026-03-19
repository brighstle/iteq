$ErrorActionPreference = "Stop"

try {
    $b='{"username":"admin","password":"admin123"}'
    $tok=(Invoke-RestMethod "http://localhost:5401/auth/login" -Method POST -Body $b -ContentType "application/json").token
    Write-Host "Login OK"

    $h=@{Authorization="Bearer $tok"}

    $prods=Invoke-RestMethod "http://localhost:5401/api/products?isActive=true&pageSize=1" -Headers $h
    if ($prods -is [array]) { $prod = $prods[0] } else { $prod = $prods }
    Write-Host "Product: id=$($prod.id) name='$($prod.name)' price=$($prod.sellPrice)"

    $custs=Invoke-RestMethod "http://localhost:5401/api/customers?isActive=true&pageSize=1" -Headers $h
    if ($custs -is [array]) { $cust = $custs[0] } else { $cust = $custs }
    Write-Host "Customer: id=$($cust.id) name='$($cust.name)'"

    $price = [decimal]$prod.sellPrice
    if ($price -eq 0) { $price = 100 }
    $payment = [math]::Ceiling($price * 1.2)
    Write-Host "Price=$price  Payment=$payment"

    $saleBody = @{
        StoreId = 1
        CustomerId = $cust.id
        SaleDate = (Get-Date).ToUniversalTime().ToString("o")
        Items = @(
            @{ProductId=$prod.id; Qty=1; UnitPrice=$price; Discount=0}
        )
        Payments = @(
            @{Method="Cash"; Amount=$payment; RefNo=""}
        )
    } | ConvertTo-Json -Depth 5

    Write-Host "Sending sale..."
    $res = Invoke-RestMethod "http://localhost:5401/api/pos/sales" -Method POST -Body $saleBody -ContentType "application/json" -Headers $h
    Write-Host "SALE SUCCESS! saleNo=$($res.saleNo) total=$($res.total) change=$($res.change)"
} catch {
    Write-Host "ERROR: $($_.Exception.Message)"
    if ($_.ErrorDetails) { Write-Host "DETAILS: $($_.ErrorDetails.Message)" }
}
