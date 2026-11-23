$ErrorActionPreference='Continue'
$checks=@(
 @{name='ASP.NET Core process';url='http://localhost:5000/api/health'},
 @{name='SQL Server readiness';url='http://localhost:5000/api/health/ready'},
 @{name='FastAPI';url='http://localhost:8000/health'},
 @{name='React / Vite';url='http://localhost:5173'}
)
$failed=0
foreach($item in $checks){
 try{
  $response=Invoke-WebRequest -UseBasicParsing -Uri $item.url -TimeoutSec 4
  if($response.StatusCode -eq 200){Write-Host "PASS $($item.name)" -ForegroundColor Green}
  else{Write-Host "FAIL $($item.name): HTTP $($response.StatusCode)" -ForegroundColor Red;$failed++}
 }catch{Write-Host "FAIL $($item.name): $($_.Exception.Message)" -ForegroundColor Red;$failed++}
}
if($failed){exit 1}else{Write-Host '4/4 smoke checks passed; business workflows still require integration testing.';exit 0}
