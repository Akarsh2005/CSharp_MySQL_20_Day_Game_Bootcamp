# One-time setup for QuestHub Week 4. Run from this folder:  ./setup.ps1
# Needs Docker Desktop to be running. Safe to run again.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Invoke-Step([string]$What, [scriptblock]$Command) {
    Write-Host "== $What"
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What failed." }
}

# 1. Passwords: generated once and kept in .env, which Git ignores
if (-not (Test-Path .env)) {
    $letters = [char[]](48..57 + 65..90 + 97..122)
    $lines = foreach ($key in 'MYSQL_ROOT_PASSWORD', 'QUESTHUB_APP_PASSWORD', 'QUESTHUB_OWNER_PASSWORD') {
        "$key=" + (-join ($letters | Get-Random -Count 24))
    }
    [IO.File]::WriteAllText((Join-Path $PWD '.env'), ($lines -join "`n") + "`n")
}
$secrets = @{}
Get-Content .env | Where-Object { $_ -match '=' -and $_ -notmatch '^\s*#' } |
    ForEach-Object { $name, $value = $_ -split '=', 2; $secrets[$name] = $value }

# 2. MySQL
Invoke-Step 'Start MySQL' { docker compose up -d }
Write-Host '== Wait for MySQL'
$state = ''
for ($i = 0; $i -lt 60 -and $state -ne 'healthy'; $i++) {
    Start-Sleep -Seconds 3
    $state = docker inspect -f '{{.State.Health.Status}}' questhub-mysql
}
if ($state -ne 'healthy') { throw 'MySQL did not become healthy. Check: docker logs questhub-mysql' }

# 3. Connection strings go into .NET user secrets, outside the project folder
$base = 'server=127.0.0.1;port=3307'
$app = "$base;database=questhub;user=questhub_app;password=$($secrets.QUESTHUB_APP_PASSWORD)"
$owner = "$base;database=questhub;user=questhub_owner;password=$($secrets.QUESTHUB_OWNER_PASSWORD)"
$test = "$base;database=questhub_test;user=questhub_owner;password=$($secrets.QUESTHUB_OWNER_PASSWORD)"
$lessons = "$base;database=questhub_lessons;user=questhub_owner;password=$($secrets.QUESTHUB_OWNER_PASSWORD)"
foreach ($pair in @(@('QuestHub', $app), @('QuestHubOwner', $owner), @('QuestHubTest', $test), @('QuestHubLessons', $lessons))) {
    dotnet user-secrets set "ConnectionStrings:$($pair[0])" $pair[1] --project Data | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not store the secret $($pair[0])." }
}
Write-Host '== Connection strings stored in user secrets'

# 4. Tables
Invoke-Step 'Restore the EF tool' { dotnet tool restore }
Invoke-Step 'Apply migrations' { dotnet ef database update --project Data }
Write-Host 'Setup complete. Try:  dotnet run --project Console'
