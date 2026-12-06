# One-time setup for QuestHub Week 4. Run from this folder:  ./setup.ps1
# Uses the MySQL 8.4 you installed on Windows (service MySQL84, port 3306). Safe to run again.
# It asks for the MySQL root password once. The password is used only to create the databases and two
# limited accounts; it is never written to a file.
param([int]$Port = 3306, [string]$ServiceName = 'MySQL84')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Invoke-Step([string]$What, [scriptblock]$Command) {
    Write-Host "== $What"
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What failed." }
}

# 1. Find the mysql.exe client
$mysql = (Get-Command mysql.exe -ErrorAction SilentlyContinue).Source
if (-not $mysql) {
    $mysql = Get-ChildItem 'C:\Program Files\MySQL\MySQL Server *\bin\mysql.exe' -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $mysql) { throw 'mysql.exe was not found. Install MySQL Community Server 8.4 first.' }

# 2. Make sure the MySQL service is running
$service = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
if (-not $service) { throw "Windows service '$ServiceName' not found. Pass -ServiceName <name> (see services.msc)." }
if ($service.Status -ne 'Running') {
    Write-Host "== Starting service $ServiceName (needs an administrator terminal if this fails)"
    Start-Service $ServiceName
}

# 3. Root password: from the environment (for scripts) or typed in, hidden
$rootPassword = $env:QUESTHUB_ROOT_PASSWORD
if (-not $rootPassword) {
    $secure = Read-Host 'MySQL root password' -AsSecureString
    $rootPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
}

# 4. New random passwords for the two accounts (kept in user secrets only)
$letters = [char[]](48..57 + 65..90 + 97..122)
$appPassword = -join ($letters | Get-Random -Count 24)
$ownerPassword = -join ($letters | Get-Random -Count 24)

$sql = @"
CREATE DATABASE IF NOT EXISTS questhub CHARACTER SET utf8mb4;
CREATE DATABASE IF NOT EXISTS questhub_sql CHARACTER SET utf8mb4;
CREATE DATABASE IF NOT EXISTS questhub_lessons CHARACTER SET utf8mb4;

-- The game and API: may read and change rows, but cannot change tables
CREATE USER IF NOT EXISTS 'questhub_app'@'%' IDENTIFIED BY '$appPassword';
ALTER USER 'questhub_app'@'%' IDENTIFIED BY '$appPassword';
GRANT SELECT, INSERT, UPDATE, DELETE ON questhub.* TO 'questhub_app'@'%';

-- Migrations, SQL practice, lessons and throw-away test databases
CREATE USER IF NOT EXISTS 'questhub_owner'@'%' IDENTIFIED BY '$ownerPassword';
ALTER USER 'questhub_owner'@'%' IDENTIFIED BY '$ownerPassword';
GRANT ALL PRIVILEGES ON questhub.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON questhub_sql.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON ``questhub\_lessons%``.* TO 'questhub_owner'@'%';
GRANT ALL PRIVILEGES ON ``questhub\_test%``.* TO 'questhub_owner'@'%';
FLUSH PRIVILEGES;
"@

Write-Host "== Create databases and accounts on 127.0.0.1:$Port"
$env:MYSQL_PWD = $rootPassword          # keeps the password off the command line
try {
    $sql | & $mysql -uroot --host=127.0.0.1 "--port=$Port"
    if ($LASTEXITCODE -ne 0) { throw 'Could not log in as root or run the statements. Check the root password.' }
}
finally {
    Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    $rootPassword = $null
}

# 5. Connection strings go into .NET user secrets, outside the project folder
$base = "server=127.0.0.1;port=$Port"
$app = "$base;database=questhub;user=questhub_app;password=$appPassword"
$owner = "$base;database=questhub;user=questhub_owner;password=$ownerPassword"
$test = "$base;database=questhub_test;user=questhub_owner;password=$ownerPassword"
$lessons = "$base;database=questhub_lessons;user=questhub_owner;password=$ownerPassword"
foreach ($pair in @(@('QuestHub', $app), @('QuestHubOwner', $owner), @('QuestHubTest', $test), @('QuestHubLessons', $lessons))) {
    dotnet user-secrets set "ConnectionStrings:$($pair[0])" $pair[1] --project Data | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not store the secret $($pair[0])." }
}
Write-Host '== Connection strings stored in user secrets'

# 6. Tables
Invoke-Step 'Restore the EF tool' { dotnet tool restore }
Invoke-Step 'Apply migrations' { dotnet ef database update --project Data }
Write-Host 'Setup complete. Try:  dotnet run --project Console'
