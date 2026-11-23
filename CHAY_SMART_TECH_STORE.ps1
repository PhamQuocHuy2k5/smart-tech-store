# SMART TECH STORE - one-command DEVELOPMENT launcher (Windows PowerShell 5.1+)
# Requires locally installed SQL Server, .NET 10 SDK, Node.js 22+, Python 3.11/3.12.
param(
  [string]$SqlServer = 'localhost',
  [switch]$DemoData,
  [switch]$SkipInstall
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$local=Join-Path $root '.local'
New-Item -ItemType Directory -Force -Path $local | Out-Null
function Need([string]$program,[string]$hint){
 if (-not (Get-Command $program -ErrorAction SilentlyContinue)) {throw "Missing $program. $hint"}
}
Need 'dotnet' 'Install .NET 10 SDK from dotnet.microsoft.com/download.'
Need 'npm' 'Install Node.js LTS from nodejs.org.'
Need 'python' 'Install Python 3.11 or 3.12 and add it to PATH.'
$dotver = (& dotnet --version).Trim()
if (-not $dotver.StartsWith('10.')) { throw "This project targets .NET 10; current SDK is $dotver. Install .NET 10 SDK." }
$pythonVersion = & python -c 'import sys; print(sys.version_info.major, sys.version_info.minor, sep=chr(46))'
if ($pythonVersion -notin @('3.11','3.12')) {Write-Warning "Python $pythonVersion found; recommended 3.11/3.12 for AI dependencies."}
# Secrets generated once per local machine and never committed to Git.
$secretFile=Join-Path $local 'development-secrets.json'
if (-not (Test-Path $secretFile)) {
  $buf=New-Object byte[] 48
  $rng=[System.Security.Cryptography.RandomNumberGenerator]::Create()
  try{$rng.GetBytes($buf)}finally{$rng.Dispose()}
  $jwt=[Convert]::ToBase64String($buf)
  $rng=[System.Security.Cryptography.RandomNumberGenerator]::Create()
  try{$rng.GetBytes($buf)}finally{$rng.Dispose()}
  $ai=[Convert]::ToBase64String($buf)
  @{jwt=$jwt;ai=$ai} | ConvertTo-Json | Set-Content -Encoding UTF8 $secretFile
  Write-Host 'Created local development credentials in .local/ (do not share this directory).' -ForegroundColor Cyan
}
$secrets=Get-Content -Raw $secretFile | ConvertFrom-Json
$env:Jwt__Key=$secrets.jwt
$env:AI__InternalKey=$secrets.ai
$env:AI_INTERNAL_KEY=$secrets.ai
$env:ConnectionStrings__Default="Server=$SqlServer;Database=SmartTechStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo__AutoCreate='true'
$env:Demo__Seed=if($DemoData){'true'}else{'false'}
$env:ASPNETCORE_URLS='http://localhost:5000'
$env:VITE_API_URL='http://localhost:5000/api'
$pythonExe=Join-Path $root 'ai-service/.venv/Scripts/python.exe'
if (-not (Test-Path $pythonExe)) {
  if($SkipInstall){throw 'Missing ai-service/.venv. Run without -SkipInstall on first launch.'}
  & python -m venv (Join-Path $root 'ai-service/.venv')
  if ($LASTEXITCODE -ne 0) {throw 'Could not create Python virtual environment.'}
}
if(-not $SkipInstall){
  Write-Host 'Installing required AI packages...' -ForegroundColor Cyan
  & $pythonExe -m pip install -r (Join-Path $root 'ai-service/requirements.txt')
  if($LASTEXITCODE -ne 0){throw 'pip install failed. Check internet/proxy.'}
  Write-Host 'Installing frontend packages...' -ForegroundColor Cyan
  Push-Location (Join-Path $root 'frontend')
  try{& npm install; if($LASTEXITCODE -ne 0){throw 'npm install failed. Check internet/proxy.'}}finally{Pop-Location}
  Write-Host 'Restoring backend packages...' -ForegroundColor Cyan
  Push-Location (Join-Path $root 'backend/SmartTech.Api')
  try{& dotnet restore; if($LASTEXITCODE -ne 0){throw 'dotnet restore failed. Check NuGet access.'}}finally{Pop-Location}
}
# Build gates: never claim services are ready if source does not compile.
Write-Host 'Checking backend build...' -ForegroundColor Cyan
Push-Location (Join-Path $root 'backend/SmartTech.Api')
try {
  & dotnet build --no-restore
  if ($LASTEXITCODE -ne 0) { throw 'Backend build FAILED. Correct compile errors before launching.' }
} finally { Pop-Location }
Write-Host 'Checking frontend production build...' -ForegroundColor Cyan
Push-Location (Join-Path $root 'frontend')
try {
  & npm run build
  if ($LASTEXITCODE -ne 0) { throw 'Frontend production build FAILED. Correct TypeScript/Vite errors before launching.' }
} finally { Pop-Location }
$logDir=Join-Path $local 'logs'; New-Item -ItemType Directory -Force -Path $logDir | Out-Null
Write-Host 'Starting SQL Server-dependent backend, AI service and web frontend...' -ForegroundColor Cyan
$backend=Start-Process -FilePath 'dotnet' -ArgumentList @('run','--no-build','--no-restore','--no-launch-profile') -WorkingDirectory (Join-Path $root 'backend/SmartTech.Api') -RedirectStandardOutput (Join-Path $logDir 'backend.out.log') -RedirectStandardError (Join-Path $logDir 'backend.err.log') -PassThru
$ai=Start-Process -FilePath $pythonExe -ArgumentList @('-m','uvicorn','app.main:app','--host','127.0.0.1','--port','8000') -WorkingDirectory (Join-Path $root 'ai-service') -RedirectStandardOutput (Join-Path $logDir 'ai.out.log') -RedirectStandardError (Join-Path $logDir 'ai.err.log') -PassThru
$npm=(Get-Command npm.cmd -ErrorAction SilentlyContinue)
if(-not $npm){throw 'npm.cmd not found on Windows'}
$frontend=Start-Process -FilePath $npm.Source -ArgumentList @('run','dev','--','--host','127.0.0.1') -WorkingDirectory (Join-Path $root 'frontend') -RedirectStandardOutput (Join-Path $logDir 'frontend.out.log') -RedirectStandardError (Join-Path $logDir 'frontend.err.log') -PassThru
@{backend=$backend.Id;ai=$ai.Id;frontend=$frontend.Id} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $local 'processes.json')
function Probe([string]$url){try{$resp=Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 2;return $resp.StatusCode -eq 200}catch{return $false}}
$ready=$false
for($i=0;$i -lt 35;$i++){
 Start-Sleep -Seconds 2
 if((Probe 'http://localhost:5000/api/health/ready') -and (Probe 'http://localhost:8000/health') -and (Probe 'http://localhost:5173')){$ready=$true;break}
 if($backend.HasExited -or $ai.HasExited -or $frontend.HasExited){break}
}
if($ready){Write-Host 'READY: http://localhost:5173' -ForegroundColor Green;Start-Process 'http://localhost:5173' | Out-Null}
else{
 Write-Warning 'At least one service failed readiness. Showing per-service evidence:'
 foreach($item in @(@{label='React';url='http://127.0.0.1:5173'},@{label='Backend API';url='http://localhost:5000/api/health'},@{label='SQL readiness';url='http://localhost:5000/api/health/ready'},@{label='AI service';url='http://127.0.0.1:8000/health'})){
  $status='UNAVAILABLE'
  try{$resp=Invoke-WebRequest -UseBasicParsing -Uri $item.url -TimeoutSec 3;$status='HTTP '+[int]$resp.StatusCode}
  catch{if($_.Exception.Response){$status='HTTP '+[int]$_.Exception.Response.StatusCode}}
  Write-Host ($item.label+': '+$status)
 }
 Write-Host "SQL Server configured as: $SqlServer"
 foreach($name in @('backend.err.log','backend.out.log','ai.err.log','ai.out.log','frontend.err.log','frontend.out.log')){
  $path=Join-Path $logDir $name
  if(Test-Path $path){Write-Host "----- $name -----" -ForegroundColor Yellow; Get-Content $path -Tail 18}
 }
 exit 1
}
Write-Host 'Stop services with .\DUNG_SMART_TECH_STORE.ps1'
