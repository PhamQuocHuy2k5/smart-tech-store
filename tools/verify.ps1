# SMART TECH STORE: kiểm chứng cục bộ. Không bao giờ đánh dấu PASS khi bỏ qua.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$results = @()
function Run-Stage([string]$name,[string]$folder,[string]$command,[string[]]$args) {
    Push-Location (Join-Path $root $folder)
    try {
        Write-Host "`n== $name ==" -ForegroundColor Cyan
        & $command @args
        $exit = $LASTEXITCODE
        if ($exit -eq 0) { $script:results += [pscustomobject]@{ Stage=$name; Result='PASS' } }
        else { $script:results += [pscustomobject]@{ Stage=$name; Result="FAIL ($exit)" } }
    } catch {
        $script:results += [pscustomobject]@{ Stage=$name; Result="FAIL ($_)" }
    } finally { Pop-Location }
}
if (Get-Command python -ErrorAction SilentlyContinue) { Run-Stage 'AI Python tests' 'ai-service' 'python' @('-m','pytest','tests','-q') }
else { $results += [pscustomobject]@{ Stage='AI Python tests';Result='NOT RUN (python missing)' } }
if (Get-Command dotnet -ErrorAction SilentlyContinue) { Run-Stage 'ASP.NET Core build' 'backend/SmartTech.Api' 'dotnet' @('build','--nologo') }
else { $results += [pscustomobject]@{ Stage='ASP.NET Core build';Result='NOT RUN (.NET SDK missing)' } }
if ((Get-Command npm -ErrorAction SilentlyContinue) -and (Test-Path (Join-Path $root 'frontend/node_modules'))) {
    Run-Stage 'React production build' 'frontend' 'npm' @('run','build')
} else { $results += [pscustomobject]@{ Stage='React production build';Result='NOT RUN (npm/dependencies missing)' } }
Write-Host "`n== SUMMARY ==" -ForegroundColor Yellow
$results | Format-Table -AutoSize
if ($results.Result | Where-Object { $_ -ne 'PASS' }) { exit 1 }
exit 0
