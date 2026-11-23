param([string]$BaseUrl='http://localhost:5000')
$ErrorActionPreference = 'Stop'
function Check([string]$path,[int]$expected) {
  $url = $BaseUrl.TrimEnd('/') + $path
  try { $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 8
        $status = [int]$response.StatusCode }
  catch { if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode } else { throw "NOT RUN: $url - $_" } }
  Write-Host "$path => HTTP $status (expected $expected)"
  if ($status -ne $expected) { throw "FAIL: unexpected HTTP status for $path" }
}
Check '/api/health' 200
Check '/api/health/ready' 200
Write-Host 'PASS: live API responds and database is reachable' -ForegroundColor Green
