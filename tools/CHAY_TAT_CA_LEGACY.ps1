# SMART TECH STORE V2.1: single-command DEVELOPMENT launcher with visible-window fallback.
# Call from any folder: powershell -ExecutionPolicy Bypass -File .\CHAY_TAT_CA.ps1 -SqlServer 'LAPTOP-FGT2G759\SQLEXPRESS' -DemoData
param([string]$SqlServer='localhost\SQLEXPRESS',[switch]$DemoData,[switch]$SkipInstall)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
Write-Host 'SMART TECH STORE V2.1 - DEVELOPMENT' -ForegroundColor Cyan
Write-Host "Project: $root"
Write-Host 'Builds backend/frontend, starts AI and verifies SQL Server.'
Write-Host 'Demo catalog: 250 reference products, no invented prices or stock.' -ForegroundColor Yellow
if(-not (Test-Path (Join-Path $root 'backend/SmartTech.Api/SmartTech.Api.csproj'))){throw 'Backend project missing.'}
if(-not (Test-Path (Join-Path $root 'frontend/package.json'))){throw 'Frontend package.json missing.'}
$service=Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
if($SqlServer -match 'SQLEXPRESS' -and $service -and $service.Status -ne 'Running'){
 throw 'SQL Server Express installed but stopped. Start the MSSQL$SQLEXPRESS Windows service.'
}
$cmd=@('-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $root 'CHAY_SMART_TECH_STORE.ps1'),'-SqlServer',$SqlServer)
if($DemoData){$cmd+='-DemoData'}
if($SkipInstall){$cmd+='-SkipInstall'}
& powershell.exe @cmd
if($LASTEXITCODE -eq 0){Write-Host 'Open http://127.0.0.1:5173' -ForegroundColor Green;exit 0}

# Some Windows configurations terminate redirected/background subprocesses upon
# launcher exit. If so, open visible terminal windows retaining runtime output.
Write-Warning 'Background startup not ready. Checking for failed/closed services.'
$local=Join-Path $root '.local'
$secretFile=Join-Path $local 'development-secrets.json'
if(-not (Test-Path $secretFile)){throw 'Development secrets were not created; see the error above.'}
$secrets=Get-Content -Raw $secretFile | ConvertFrom-Json
$env:Jwt__Key=$secrets.jwt
$env:AI__InternalKey=$secrets.ai
$env:AI_INTERNAL_KEY=$secrets.ai
$env:ConnectionStrings__Default="Server=$SqlServer;Database=SmartTechStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo__AutoCreate='true'
$env:Demo__Seed=if($DemoData){'true'}else{'false'}
$env:ASPNETCORE_URLS='http://127.0.0.1:5000'
$env:VITE_API_URL='http://127.0.0.1:5000/api'
function Listening([int]$port){
 try{$client=New-Object System.Net.Sockets.TcpClient;$client.Connect('127.0.0.1',$port);$client.Close();return $true}catch{return $false}
}
# Build was already checked by the main launcher; show direct startup errors.
$escapedRoot=$root.Replace("'","''")
$aiPython=Join-Path $root 'ai-service/.venv/Scripts/python.exe'
if(-not (Test-Path $aiPython)){throw 'Missing AI Python environment. Run the launcher without -SkipInstall.'}
if(-not (Listening 5000)){
 Write-Host 'Opening visible backend terminal...' -ForegroundColor Cyan
 Start-Process powershell.exe -ArgumentList @('-NoExit','-NoProfile','-Command',"Set-Location -LiteralPath '$escapedRoot'; dotnet run --project .\backend\SmartTech.Api\SmartTech.Api.csproj --no-launch-profile --urls http://127.0.0.1:5000")
}
if(-not (Listening 8000)){
 Write-Host 'Opening visible FastAPI terminal...' -ForegroundColor Cyan
 Start-Process powershell.exe -ArgumentList @('-NoExit','-NoProfile','-Command',"Set-Location -LiteralPath '$escapedRoot\ai-service'; .\.venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 8000")
}
if(-not (Listening 5173)){
 Write-Host 'Opening visible React terminal...' -ForegroundColor Cyan
 Start-Process powershell.exe -ArgumentList @('-NoExit','-NoProfile','-Command',"Set-Location -LiteralPath '$escapedRoot\frontend'; npm run dev -- --host 127.0.0.1")
}
Write-Host 'Visible terminals opened (or ports already occupied). Keep them open while using the website.' -ForegroundColor Yellow
Write-Host 'If one closes with an error, use its visible console output; SQL readiness is a separate check.'
Start-Sleep -Seconds 6
& (Join-Path $root 'tools/VERIFY_RUNTIME.ps1') -Root $root
Write-Host 'Browser URL: http://127.0.0.1:5173' -ForegroundColor Cyan
