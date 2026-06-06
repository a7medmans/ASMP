# عينات POS إضافية (اليوم) — بالإضافة إلى البذر التلقائي عبر الفترة (DevDemoTransactionalSeeder).
# البيانات الأساسية عبر 84 يوماً تُنشأ عند تشغيل الـ API — لا حاجة لهذا السكربت للرسوم البيانية.
# Usage: .\scripts\seed-demo-sales.ps1
# Requires API running at http://localhost:5050

$ErrorActionPreference = "Stop"
$base = "http://localhost:5050/api/v1"

function Invoke-Api {
    param([string]$Method, [string]$Path, [object]$Body = $null, [hashtable]$Headers = @{})
    $params = @{
        Uri             = "$base$Path"
        Method          = $Method
        Headers         = $Headers
        ContentType     = "application/json"
        UseBasicParsing = $true
    }
    if ($Body) { $params.Body = ($Body | ConvertTo-Json -Depth 6 -Compress) }
    return Invoke-RestMethod @params
}

Write-Host "Logging in as cashier..." -ForegroundColor Cyan
$login = Invoke-Api -Method POST -Path "/auth/login" -Body @{
    usernameOrEmail = "cashier"
    password        = "Cashier@123"
}
$token = $login.data.accessToken
$h = @{ Authorization = "Bearer $token" }

Write-Host "Loading products..." -ForegroundColor Cyan
$products = (Invoke-Api -Method GET -Path "/products?page=1&pageSize=20" -Headers $h).items
$bySku = @{}
foreach ($p in $products) { $bySku[$p.sku] = $p }

function Line($sku, $qty, $discount = 0) {
    $p = $bySku[$sku]
    @{
        productId      = $p.id
        description    = $p.nameAr
        quantity       = $qty
        unitPrice      = $p.sellPrice
        discountAmount = $discount
    }
}

function Calc-Total($lines) {
    $sub = [decimal]0
    $tax = [decimal]0
    foreach ($l in $lines) {
        $p = $bySku.Values | Where-Object { $_.id -eq $l.productId } | Select-Object -First 1
        $rate = if ($null -ne $p.taxRate) { [decimal]$p.taxRate } else { [decimal]15 }
        $lineSub = [decimal]$l.quantity * [decimal]$l.unitPrice - [decimal]$l.discountAmount
        $sub += $lineSub
        $tax += [math]::Round($lineSub * $rate / 100, 2)
    }
    return [math]::Round($sub + $tax, 2)
}

function Checkout($name, $customerId, $vehicleId, $lines, $payments, $notes) {
    $total = Calc-Total $lines
    $body = @{
        customerId     = $customerId
        vehicleId      = $vehicleId
        headerDiscount = 0
        notes          = $notes
        lines          = $lines
        payments       = $payments
    }
    $r = Invoke-Api -Method POST -Path "/pos/checkout" -Body $body -Headers $h
    Write-Host "  OK $name -> $($r.data.invoiceNumber) total=$($r.data.grandTotal) paid=$($r.data.paidAmount) balance=$($r.data.balanceDue)" -ForegroundColor Green
    return $r.data
}

Write-Host "`nCreating demo sales..." -ForegroundColor Cyan

# 1) Fully paid cash — walk-in style (customer 2)
$l1 = @(Line "OIL-5W30-4L" 1)
$t1 = Calc-Total $l1
Checkout "Paid cash" 2 2 $l1 @(@{ paymentMethodId = 1; amount = $t1 }) "Demo sale - full cash"

# 2) Partial — cash + on account (customer 1, credit limit 5000)
$l2 = @(Line "BRAKE-PAD-F" 2)
$t2 = Calc-Total $l2
$cash2 = [math]::Round($t2 * 0.3, 2)
$credit2 = [math]::Round($t2 - $cash2, 2)
Checkout "Partial credit" 1 1 $l2 @(
    @{ paymentMethodId = 1; amount = $cash2 }
    @{ paymentMethodId = 5; amount = $credit2 }
) "Demo sale - partial (for record payment test)"

# 3) Card with reference
$l3 = @(Line "FILTER-OIL-TOY" 2)
$t3 = Calc-Total $l3
Checkout "Card payment" 1 1 $l3 @(
    @{ paymentMethodId = 2; amount = $t3; referenceNumber = "VISA-4242-001" }
) "Demo sale - card"

# 4) Company customer — larger partial on account
$l4 = @(Line "COOLANT-1L" 10; Line "FILTER-AIR-UNI" 1)
$t4 = Calc-Total $l4
$cash4 = 50.00
$credit4 = [math]::Round($t4 - $cash4, 2)
Checkout "Company partial" 3 3 $l4 @(
    @{ paymentMethodId = 1; amount = $cash4 }
    @{ paymentMethodId = 5; amount = $credit4 }
) "Demo sale - company partial"

# 5) Small paid sale (today KPI)
$l5 = @(Line "COOLANT-1L" 3)
$t5 = Calc-Total $l5
Checkout "Small cash" 4 $null $l5 @(@{ paymentMethodId = 1; amount = $t5 }) "Demo sale - small"

Write-Host "`nDone. Open /sales or /pos to review." -ForegroundColor Cyan
$list = Invoke-Api -Method GET -Path "/sales/invoices?page=1&pageSize=10" -Headers $h
Write-Host "Total invoices: $($list.totalItems)" -ForegroundColor Yellow
