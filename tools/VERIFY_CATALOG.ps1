# Read-only catalog smoke check after starting the application with -DemoData.
$ErrorActionPreference='Stop'
try {
 $data=Invoke-RestMethod 'http://localhost:5000/api/products' -TimeoutSec 15
 $real=@($data | Where-Object {$_.slug -in @('macbook-air-m2-midnight','iphone-15','samsung-galaxy-s24-ultra','nintendo-switch-oled')})
 Write-Host "Catalog reachable. Products: $(@($data).Count); representative real models: $($real.Count)" -ForegroundColor Cyan
 if($real.Count -lt 4){Write-Warning 'Seed missing: run Development with -DemoData and check backend logs.';exit 1}
} catch {Write-Error "API catalog not available: $_";exit 1}
