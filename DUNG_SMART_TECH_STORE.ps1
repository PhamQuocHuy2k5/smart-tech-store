$ErrorActionPreference='Stop'
$state=Join-Path $PSScriptRoot '.local/processes.json'
if(-not (Test-Path $state)){Write-Host 'No launcher process record';exit 0}
$items=Get-Content -Raw $state | ConvertFrom-Json
foreach($id in @($items.backend,$items.ai,$items.frontend)){
 if($id){
  # Stop the tracked parent process only; do not kill unrelated processes.
  $p=Get-Process -Id $id -ErrorAction SilentlyContinue
  if($p){Stop-Process -Id $id -Force -ErrorAction SilentlyContinue;Write-Host "Stopped tracked process $id"}
 }
}
Remove-Item $state -Force
Write-Host 'Check for any child processes left by npm/dotnet and stop them manually if required.'
