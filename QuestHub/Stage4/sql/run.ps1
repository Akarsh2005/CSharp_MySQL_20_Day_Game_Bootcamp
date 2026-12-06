# Runs a practice script in the questhub_sql database and shows the results.
# Example (from the Stage4 folder):  ./sql/run.ps1 01_schema.sql
param([Parameter(Mandatory)][string]$Script)

$root = Split-Path $PSScriptRoot -Parent
$mysql = (Get-Command mysql.exe -ErrorAction SilentlyContinue).Source
if (-not $mysql) {
    $mysql = Get-ChildItem 'C:\Program Files\MySQL\MySQL Server *\bin\mysql.exe' -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $mysql) { throw 'mysql.exe was not found. Install MySQL Community Server 8.4 first.' }

# The owner connection string was stored in user secrets by setup.ps1
$entry = dotnet user-secrets list --project (Join-Path $root 'Data') | Where-Object { $_ -like 'ConnectionStrings:QuestHubOwner = *' }
if (-not $entry) { throw 'Run setup.ps1 first.' }
$parts = @{}
($entry -split ' = ', 2)[1] -split ';' | ForEach-Object { $k, $v = $_ -split '=', 2; $parts[$k] = $v }

$path = Join-Path $PSScriptRoot $Script
$sqlPath = $path -replace '\\', '/'
$env:MYSQL_PWD = $parts['password']          # keeps the password off the command line
try {
    & $mysql "-u$($parts['user'])" "--host=$($parts['server'])" "--port=$($parts['port'])" --table -e "source $sqlPath" questhub_sql
}
finally {
    Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
}
