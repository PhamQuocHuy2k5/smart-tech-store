# Run on Windows AFTER starting SQL Server and ASP.NET Core API.
# This is a genuine HTTP smoke test: any failure stops the script.
param([string]$BaseUrl = 'http://localhost:5000')
$ErrorActionPreference = 'Stop'
$stamp = [Guid]::NewGuid().ToString('N').Substring(0,12)
$email = "smoke-$stamp@example.test"
$pass = "Testing!Strong-$stamp"
function Call-Api([string]$Method,[string]$Path,$Body=$null,$Headers=@{}) {
    $args = @{ Method=$Method; Uri="$BaseUrl/api$Path"; Headers=$Headers; ErrorAction='Stop' }
    if ($null -ne $Body) { $args.ContentType='application/json'; $args.Body=($Body | ConvertTo-Json -Depth 10) }
    return Invoke-RestMethod @args
}
function Assert([bool]$Condition,[string]$Message) { if (-not $Condition) { throw "FAILED: $Message" }; Write-Host "PASS: $Message" -ForegroundColor Green }
$register = Call-Api POST '/auth/register' @{name='Smoke Tester';email=$email;password=$pass}
Assert ($null -ne $register.token) 'Registration and authentication token'
$auth = @{Authorization="Bearer $($register.token)"}
$products = @(Call-Api GET '/products')
$variant = $null
foreach($p in $products) { foreach($v in $p.variants) { if ($v.available -ge 1 -and $v.price -gt 0) {$variant=$v;break} }; if ($null -ne $variant){break} }
if ($null -eq $variant) {throw 'No saleable SKU (confirmed price > 0 AND available stock > 0). Admin must validate pricing and receive real stock. Catalog seeding alone is intentionally NOT sufficient.'}
Call-Api POST '/cart/items' @{variantId=$variant.id;quantity=1} $auth | Out-Null
$cart = @(Call-Api GET '/cart' $null $auth)
Assert ($cart.Count -ge 1) 'Cart persists product SKU'
$key = [Guid]::NewGuid().ToString()
$checkoutHeaders = @{Authorization=$auth.Authorization;'Idempotency-Key'=$key}
$body = @{recipient='Smoke Tester';phone='0900000000';address='Demo test address';paymentMethod='COD'}
$first = Call-Api POST '/orders' $body $checkoutHeaders
Assert ($first.number -like 'STS-*') 'COD order created'
$second = Call-Api POST '/orders' $body $checkoutHeaders
Assert ($second.id -eq $first.id -and $second.replayed -eq $true) 'Idempotent retry returns same order'
$orders = @(Call-Api GET '/orders/my' $null $auth)
Assert (@($orders | Where-Object {$_.id -eq $first.id}).Count -eq 1) 'Exactly one order saved for request'
$cancel = Call-Api POST "/orders/my/$($first.id)/cancel" @{} $auth
Assert ($cancel.status -eq 'Cancelled') 'Customer cancellation succeeds before confirmation'
Write-Host 'SMOKE TEST PASSED. NOTE: This test does not cover concurrent customers, SQL deadlocks or payment providers.' -ForegroundColor Green
