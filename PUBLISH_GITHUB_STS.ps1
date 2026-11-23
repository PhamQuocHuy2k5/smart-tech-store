# Publish SMART TECH STORE source safely to a NEW GitHub repository.
# This script deliberately stops on existing Git history / remote to avoid exposing old secrets.
[CmdletBinding()]
param(
    [string]$Repository = 'smart-tech-store',
    [string]$Owner = 'PhamQuocHuy2k5'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

function Stop-Publish([string]$Message) { throw "PUBLISH BLOCKED: $Message" }
function Run-Git([string[]]$Arguments) {
    & git @Arguments
    if ($LASTEXITCODE -ne 0) { Stop-Publish "git $($Arguments -join ' ') failed" }
}

Write-Host "`nSMART TECH STORE | SAFE GITHUB PUBLISH" -ForegroundColor Cyan
Write-Host "Source: $root"
foreach ($app in @('git','gh')) {
    if (-not (Get-Command $app -ErrorAction SilentlyContinue)) {
        Stop-Publish "Missing $app. Install Git for Windows and GitHub CLI, then run 'gh auth login'."
    }
}

& gh auth status *> $null
if ($LASTEXITCODE -ne 0) { Stop-Publish "GitHub CLI is not authenticated. Run: gh auth login" }
$login = (& gh api user --jq '.login' 2>$null | Select-Object -First 1).Trim()
if ($LASTEXITCODE -ne 0 -or $login -ine $Owner) {
    Stop-Publish "Authenticated GitHub account '$login' is not '$Owner'."
}
if ($Repository -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{1,99}$') { Stop-Publish 'Invalid repository name.' }

# Never overwrite an existing repo, even if remote exists.
& cmd.exe /d /c "gh repo view $Owner/$Repository --json name >NUL 2>NUL"
if ($LASTEXITCODE -eq 0) { Stop-Publish "Repository $Owner/$Repository already exists. Nothing was changed." }

# Guard against ancestor Git repositories, existing history, and unexpected remotes.
$existingGitRoot = (& cmd.exe /d /c "git rev-parse --show-toplevel 2>NUL")
if ($LASTEXITCODE -eq 0) {
    $normalized = ([IO.Path]::GetFullPath($existingGitRoot)).TrimEnd('\','/')
    if ($normalized -ine ([IO.Path]::GetFullPath($root)).TrimEnd('\','/')) {
        Stop-Publish 'Project is nested inside another Git repository.'
    }
    $commits = (& git rev-list --all --count 2>$null | Select-Object -First 1)
    if ($LASTEXITCODE -ne 0 -or ([int]$commits) -gt 0) {
        Stop-Publish 'Existing Git history detected. Audit ALL commits before public publishing; this script preserves history and will not rewrite or push it automatically.'
    }
    $remotes = @(& git remote)
    if ($remotes.Count -gt 0) { Stop-Publish 'Existing remote detected. Refusing to overwrite it.' }
} else {
    Run-Git @('init')
}

Run-Git @('add','-A')
$staged = @(& git diff --cached --name-only --diff-filter=ACMR)
if ($staged.Count -eq 0) { Stop-Publish 'No files staged.' }

# Reject sensitive file paths even if incorrectly added / force-added.
$blockedNames = @(
'(^|/)(\.env(?!\.example$)(\.|$)|secrets?(/|\.|$)|private/|backups?/|credentials?\.|appsettings\.(Development|Production|Local)\.json$)',
'\.(pem|p12|pfx|key|kdbx|sqlite3?|db|bak|bacpac|mdf|ldf|dump)$',
'(^|/)(node_modules|\.venv|dist|bin|obj|\.local)/'
)
$issues = New-Object 'System.Collections.Generic.List[string]'
foreach ($path in $staged) {
    $name = ($path -replace '\\','/')
    foreach ($pat in $blockedNames) {
        if ($name -imatch $pat) { $issues.Add("Sensitive/derived path: $name"); break }
    }
}

# High-confidence secret indicators in readable source; no secret values printed.
$patterns = @(
    '-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----',
    'gh[pousr]_[A-Za-z0-9_]{30,}',
    'github_pat_[A-Za-z0-9_]{30,}',
    'sk-[A-Za-z0-9_-]{28,}',
    'AKIA[0-9A-Z]{16}',
    'AIza[0-9A-Za-z_-]{30,}',
    '(?i)(?:password|passwd|api[_-]?key|secret|access[_-]?token)\s*[=:]\s*["''](?!\s*["''])[A-Za-z0-9_!@#$%^&*+=./-]{12,}["'']'
)
foreach ($path in $staged) {
    $full = Join-Path $root $path
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
    $file = Get-Item -LiteralPath $full
    if ($file.Length -gt 2MB) { continue }
    if ($file.Extension -notin @('.cs','.ts','.tsx','.js','.mjs','.json','.md','.txt','.ps1','.py','.yml','.yaml','.xml','.sql','.html','.css','.env','.toml')) { continue }
    $content = [IO.File]::ReadAllText($file.FullName)
    foreach ($pat in $patterns) {
        if ([regex]::IsMatch($content, $pat)) { $issues.Add("Potential credential: $path"); break }
    }
}
if ($issues.Count -gt 0) {
    Write-Host 'Security review failed:' -ForegroundColor Red
    $issues | Sort-Object -Unique | ForEach-Object { Write-Host " - $_" }
    Stop-Publish 'Remove sensitive material and rerun; inspect the files, not just this basic scanner.'
}

Write-Host "Security preflight: no high-confidence matches in $($staged.Count) staged files." -ForegroundColor Green
Write-Host 'This cannot guarantee there are no personal details or undiscovered secrets.' -ForegroundColor Yellow
$identityName = (& git config user.name 2>$null)
$identityEmail = (& git config user.email 2>$null)
if ([string]::IsNullOrWhiteSpace($identityName) -or [string]::IsNullOrWhiteSpace($identityEmail)) {
    Stop-Publish 'Git author identity missing. Run git config --global user.name ... and git config --global user.email ...'
}
Run-Git @('branch','-M','main')
Run-Git @('commit','-m','Initial public source: SMART TECH STORE (development)')
Write-Host 'Creating new PUBLIC repository and pushing main...' -ForegroundColor Yellow
& gh repo create "$Owner/$Repository" --public --source . --remote origin --push --description 'SMART TECH STORE | AI-powered technology e-commerce capstone (in development)'
if ($LASTEXITCODE -ne 0) { Stop-Publish 'GitHub repository creation or push failed. No claim of successful publication.' }
& git ls-remote --exit-code origin refs/heads/main *> $null
if ($LASTEXITCODE -ne 0) { Stop-Publish 'Remote main branch was not verifiable.' }
Write-Host "SUCCESS: https://github.com/$Owner/$Repository" -ForegroundColor Green
Write-Host 'Review the repository on GitHub; keep demo/data/AI development status transparent.'
