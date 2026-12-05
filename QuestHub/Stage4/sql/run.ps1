# Runs a practice script in the questhub_sql database and shows the results.
# Example (from the Stage4 folder):  ./sql/run.ps1 01_schema.sql
param([Parameter(Mandatory)][string]$Script)

$root = Split-Path $PSScriptRoot -Parent
$line = Get-Content (Join-Path $root '.env') | Where-Object { $_ -like 'QUESTHUB_OWNER_PASSWORD=*' }
if (-not $line) { throw 'Run setup.ps1 first.' }

$path = Join-Path $PSScriptRoot $Script
$env:MYSQL_PWD = ($line -split '=', 2)[1]          # keeps the password off the command line
try {
    docker cp $path questhub-mysql:/tmp/practice.sql | Out-Null
    docker exec -e MYSQL_PWD questhub-mysql mysql -uquesthub_owner --table -e "source /tmp/practice.sql" questhub_sql
}
finally {
    Remove-Item Env:MYSQL_PWD
}
