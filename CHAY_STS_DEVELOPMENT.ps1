# SMART TECH STORE: transparent, visible-process developer launcher.
# Windows PowerShell 5.1+, .NET 10 SDK, Node.js, Python 3.11/3.12, running SQL Server.
# This starts services in separate visible PowerShell windows so any runtime exception remains readable.
[CmdletBinding()]
param(
  [string]$SqlServer = 'localhost\SQLEXPRESS',
  [switch]$DemoData,
  [switch]$SkipInstall,
  [switch]$NoBrowser
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location -LiteralPath $root
$local = Join-Path $root '.local'
New-Item -ItemType Directory -Path $local -Force | Out-Null
function Step([string]$message){ Write-Host "`n[STS] $message" -ForegroundColor Cyan }
function Require([string]$exe){ if(-not (Get-Command $exe -ErrorAction SilentlyContinue)){throw "Missing $exe in PATH"} }
Require dotnet; Require npm; Require python
if(-not (& dotnet --version).Trim().StartsWith('10.')){throw 'Project targets .NET 10 SDK.'}
$pyVersion=& python -c 'import sys; print(f"{sys.version_info.major}.{sys.version_info.minor}")'
if($pyVersion -notin @('3.11','3.12')){throw "Python 3.11/3.12 required. Found $pyVersion"}
$service=Get-Service 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
if($SqlServer -match 'SQLEXPRESS' -and $service -and $service.Status -ne 'Running'){
 throw 'MSSQL$SQLEXPRESS is stopped. Start SQL Server Express from Windows Services.'
}
$secretFile=Join-Path $local 'development-secrets.json'
if(-not (Test-Path $secretFile)){
 $bytes=New-Object byte[] 48
 $rng=[Security.Cryptography.RandomNumberGenerator]::Create()
 try{
  $rng.GetBytes($bytes);$jwt=[Convert]::ToBase64String($bytes)
  $rng.GetBytes($bytes);$ai=[Convert]::ToBase64String($bytes)
 }finally{$rng.Dispose()}
 @{jwt=$jwt;ai=$ai}|ConvertTo-Json|Set-Content -LiteralPath $secretFile -Encoding UTF8
 Step 'Created development secrets locally. Do not upload .local.'
}
$secrets=Get-Content -Raw -LiteralPath $secretFile|ConvertFrom-Json
# Child PowerShell sessions inherit these environment variables; no secret is placed on their command lines.
$env:Jwt__Key=$secrets.jwt
$env:AI__InternalKey=$secrets.ai
$env:AI_INTERNAL_KEY=$secrets.ai
$env:ConnectionStrings__Default="Server=$SqlServer;Database=SmartTechStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo__AutoCreate='true'
$env:Demo__Seed=if($DemoData){'true'}else{'false'}
$env:ASPNETCORE_URLS='http://127.0.0.1:5000'
$env:VITE_API_URL='http://127.0.0.1:5000/api'
$py=Join-Path $root 'ai-service/.venv/Scripts/python.exe'
if(-not (Test-Path $py)){
 if($SkipInstall){throw 'Python .venv missing: run without -SkipInstall.'}
 Step 'Creating Python environment'
 & python -m venv (Join-Path $root 'ai-service/.venv')
 if($LASTEXITCODE -ne 0){throw 'Python virtual environment creation failed'}
}
if(-not $SkipInstall){
 Step 'Installing AI dependencies'; & $py -m pip install -r (Join-Path $root 'ai-service/requirements.txt');if($LASTEXITCODE -ne 0){throw 'pip install failed'}
 Step 'Installing frontend dependencies'; Push-Location (Join-Path $root 'frontend');try{& npm install;if($LASTEXITCODE -ne 0){throw 'npm install failed'}}finally{Pop-Location}
 Step 'Restoring .NET packages'; & dotnet restore (Join-Path $root 'backend/SmartTech.Api/SmartTech.Api.csproj');if($LASTEXITCODE -ne 0){throw 'dotnet restore failed'}
}
Step 'Building backend'
& dotnet build (Join-Path $root 'backend/SmartTech.Api/SmartTech.Api.csproj') --no-restore
if($LASTEXITCODE -ne 0){throw 'Backend compile FAILED; see build error above'}
Step 'Building frontend'
Push-Location (Join-Path $root 'frontend');try{& npm run build;if($LASTEXITCODE -ne 0){throw 'Frontend compile FAILED; see build error above'}}finally{Pop-Location}
function IsListening([int]$port){
 $client=New-Object System.Net.Sockets.TcpClient
 try{$client.Connect('127.0.0.1',$port);return $true}catch{return $false}finally{$client.Dispose()}
}
function StartVisible([string]$title,[string]$workingDir,[string]$command,[int]$port){
 if(IsListening $port){Write-Warning "Port $port already occupied; $title not started. Verify the existing process.";return}
 $wd=$workingDir.Replace("'","''")
 $code="`$Host.UI.RawUI.WindowTitle='$title'; Set-Location -LiteralPath '$wd'; $command"
 $encoded=[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code))
 Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoExit','-NoProfile','-EncodedCommand',$encoded) | Out-Null
 Write-Host "$title launched in a visible terminal (port $port)" -ForegroundColor Yellow
}
Step 'Opening backend, AI and React in visible terminals'
StartVisible 'STS Backend API' (Join-Path $root 'backend/SmartTech.Api') 'dotnet run --no-build --no-restore --no-launch-profile --urls http://127.0.0.1:5000' 5000
StartVisible 'STS FastAPI AI' (Join-Path $root 'ai-service') '.\.venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 8000' 8000
StartVisible 'STS React Frontend' (Join-Path $root 'frontend') 'npm run dev -- --host 127.0.0.1 --strictPort' 5173
Step 'Checking service readiness (HTTP failures are NOT reported as success)'
$checks=@(
 @{Label='Frontend';Url='http://127.0.0.1:5173'},
 @{Label='Backend process';Url='http://127.0.0.1:5000/api/health'},
 @{Label='SQL Server readiness';Url='http://127.0.0.1:5000/api/health/ready'},
 @{Label='FastAPI';Url='http://127.0.0.1:8000/health'}
)
$states=@{}
for($attempt=1;$attempt -le 24;$attempt++){
 foreach($check in $checks){
  try{$r=Invoke-WebRequest -Uri $check.Url -UseBasicParsing -TimeoutSec 2;$states[$check.Label]=[int]$r.StatusCode}
  catch{if($_.Exception.Response){$states[$check.Label]=[int]$_.Exception.Response.StatusCode}else{$states[$check.Label]=0}}
 }
 if((@($checks|Where-Object{$states[$_.Label] -ne 200}).Count) -eq 0){break}
 Start-Sleep -Seconds 2
}
$ready=$true
foreach($check in $checks){
 $status=$states[$check.Label]
 if($status -eq 200){Write-Host "$($check.Label): PASS HTTP 200" -ForegroundColor Green}
 else{$ready=$false;Write-Host "$($check.Label): FAIL HTTP $status ($($check.Url))" -ForegroundColor Red}
}
if($ready){Step 'READY: all four checks passed';if(-not $NoBrowser){Start-Process 'http://127.0.0.1:5173'|Out-Null}}
else{Write-Warning 'One or more checks FAILED. Read the visible terminal error. SQL Server readiness may fail even when API liveness passes.'}
Write-Host 'Development mode only. Never expose development secrets or a seeded demo database publicly.' -ForegroundColor Yellow
