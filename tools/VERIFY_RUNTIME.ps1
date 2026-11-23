# Read-only runtime diagnosis: does not create or modify the database.
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Continue'
Write-Host "SMART TECH STORE - runtime inspection" -ForegroundColor Cyan
Write-Host "Root: $Root"
$checks=@(
  @{Name='Frontend React';Url='http://127.0.0.1:5173'},
  @{Name='Backend liveness';Url='http://127.0.0.1:5000/api/health'},
  @{Name='Backend + SQL Server';Url='http://127.0.0.1:5000/api/health/ready'},
  @{Name='FastAPI AI';Url='http://127.0.0.1:8000/health'}
)
foreach ($check in $checks) {
 try {
  $r=Invoke-WebRequest -UseBasicParsing -Uri $check.Url -TimeoutSec 5
  Write-Host ("{0,-25} HTTP {1} {2}" -f $check.Name,[int]$r.StatusCode,$check.Url) -ForegroundColor Green
 } catch {
  $status=$null
  if($_.Exception.Response){$status=[int]$_.Exception.Response.StatusCode}
  if($status){Write-Host ("{0,-25} HTTP {1}" -f $check.Name,$status) -ForegroundColor Yellow}
  else{Write-Host ("{0,-25} UNAVAILABLE - {1}" -f $check.Name,$_.Exception.Message) -ForegroundColor Red}
 }
}
Write-Host "\nSQL Server service:" -ForegroundColor Cyan
Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue | Format-Table Name,Status -AutoSize
$logdir=Join-Path $Root '.local/logs'
if(Test-Path $logdir){
 foreach($name in 'backend.err.log','backend.out.log','ai.err.log','ai.out.log','frontend.err.log','frontend.out.log'){
  $f=Join-Path $logdir $name
  if(Test-Path $f){Write-Host "\n-- $name --" -ForegroundColor Cyan; Get-Content $f -Tail 12}
 }
} else {Write-Host "No local logs found: $logdir"}
