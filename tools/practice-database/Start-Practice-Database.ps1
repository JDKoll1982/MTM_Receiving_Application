<#
.SYNOPSIS
    Starts a disposable MySQL practice database and deploys the shipped SQL object tree into it.

.DESCRIPTION
    The integration tests read MTM_TEST_MYSQL_CONNECTION_STRING and deploy their own scratch schema for
    stored-procedure checks. One test - ShippedSchemaDriftGuardTests - instead compares the database named
    in that connection string against Database/Database_Deployment/Sql_Files, so that database has to hold
    the shipped objects. This script provides exactly that database, in a container, so nothing on this
    machine or on the shop network is touched.

    The SQL tree is applied in dependency order: tables, views, procedures, triggers, seeds. A few scripts
    reference a table that ships later, so every script runs with foreign key checks off, which is what the
    deployment engine does for schema objects as well.

    Re-running the script is safe: the container is recreated, the schema scripts use IF NOT EXISTS guards,
    and the seeds carry their own duplicate guards.

.PARAMETER Port
    Host port the practice server listens on. Defaults to 3307 so a real local MySQL on 3306 is untouched.

.PARAMETER Password
    Root password for the throwaway container. Defaults to a local-only value; override with -Password or
    PRACTICE_MYSQL_PASSWORD. It is never written into the repository.

.PARAMETER SkipDeploy
    Starts the container and waits for it, but does not apply the SQL tree.

.PARAMETER Quiet
    Prints only the connection string, so the script can be used inside a command substitution.

.EXAMPLE
    pwsh -NoProfile -File tools/practice-database/Start-Practice-Database.ps1

.EXAMPLE
    $env:MTM_TEST_MYSQL_CONNECTION_STRING = pwsh -NoProfile -File tools/practice-database/Start-Practice-Database.ps1 -Quiet
    dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
#>
[CmdletBinding()]
param(
    [int]$Port = 3307,
    [string]$ContainerName = 'mtm-mysql8',
    [string]$Image = 'mysql:8.0',
    [string]$Database = 'mtm_practice',
    [string]$Password = $(if ($env:PRACTICE_MYSQL_PASSWORD) { $env:PRACTICE_MYSQL_PASSWORD } else { 'MtmLocalPractice!2026' }),
    [switch]$SkipDeploy,
    [switch]$KeepExisting,
    [switch]$Quiet
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$sqlRoot = Join-Path $repo 'Database/Database_Deployment/Sql_Files'
$connectionString = "Server=127.0.0.1;Port=$Port;Uid=root;Password=$Password;Database=$Database;CharSet=utf8mb4;"

function Write-Step([string]$Message) {
    if (-not $Quiet) { Write-Host $Message }
}

function Get-MySqlClient {
    $found = Get-ChildItem 'C:\Program Files\MySQL' -Recurse -Filter mysql.exe -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1
    return $found.FullName
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'docker is not on PATH, so no practice database can be started.'
}
if (-not (Test-Path -LiteralPath $sqlRoot)) {
    throw "The shipped SQL tree was not found at $sqlRoot."
}

$exists = [bool](docker ps -a --filter "name=^$ContainerName$" --format '{{.Names}}')
if ($KeepExisting -and $exists) {
    docker start $ContainerName | Out-Null
}
else {
    docker rm -f $ContainerName 2>$null | Out-Null
    Write-Step "Starting $Image as $ContainerName on 127.0.0.1:$Port"
    docker run -d --name $ContainerName `
        -e "MYSQL_ROOT_PASSWORD=$Password" `
        -e "MYSQL_DATABASE=$Database" `
        -p "127.0.0.1:$Port`:3306" $Image `
        --character-set-server=utf8mb4 --collation-server=utf8mb4_unicode_ci | Out-Null
}

$mysqlClient = Get-MySqlClient

Write-Step 'Waiting for the server to accept connections'
$ready = $false
foreach ($attempt in 1..60) {
    Start-Sleep -Seconds 2
    $previous = $env:MYSQL_PWD
    $env:MYSQL_PWD = $Password
    try {
        if ($mysqlClient) {
            & $mysqlClient --protocol=TCP -h 127.0.0.1 -P $Port -u root -N -e 'SELECT 1;' 2>&1 | Out-Null
        }
        else {
            docker exec -e MYSQL_PWD=$Password $ContainerName mysql -uroot -N -e 'SELECT 1;' 2>&1 | Out-Null
        }
        if ($LASTEXITCODE -eq 0) { $ready = $true }
    }
    finally {
        $env:MYSQL_PWD = $previous
    }
    if ($ready) { break }
}
if (-not $ready) {
    throw "The practice server did not answer on port $Port within two minutes."
}
Write-Step 'Server ready'

if (-not $SkipDeploy) {
    $applied = 0
    $failed = @()
    $previous = $env:MYSQL_PWD
    $env:MYSQL_PWD = $Password
    try {
        foreach ($kind in 'Schemas', 'Views', 'StoredProcedures', 'Triggers', 'SeedData') {
            $folder = Join-Path $sqlRoot $kind
            if (-not (Test-Path -LiteralPath $folder)) { continue }
            foreach ($file in (Get-ChildItem $folder -Filter *.sql -Recurse -File | Sort-Object FullName)) {
                if ($mysqlClient) {
                    $output = cmd /c "`"$mysqlClient`" --protocol=TCP -h 127.0.0.1 -P $Port -u root --default-character-set=utf8mb4 --init-command=`"SET SESSION foreign_key_checks=0`" $Database < `"$($file.FullName)`" 2>&1"
                }
                else {
                    $output = Get-Content -LiteralPath $file.FullName -Raw |
                        docker exec -i -e MYSQL_PWD=$Password $ContainerName mysql -uroot --default-character-set=utf8mb4 $Database 2>&1
                }
                if ($LASTEXITCODE -ne 0) {
                    $failed += "$($file.Name): $($output -join ' ')"
                }
                else {
                    $applied++
                }
            }
        }
    }
    finally {
        $env:MYSQL_PWD = $previous
    }

    Write-Step "Deployed $applied SQL scripts into $Database"
    if ($failed.Count -gt 0) {
        $failed | ForEach-Object { Write-Host "FAILED $_" -ForegroundColor Red }
        throw "$($failed.Count) SQL script(s) did not deploy. See the list above."
    }
}

Write-Step ''
Write-Step 'Connection string for this session:'
Write-Step "  `$env:MTM_TEST_MYSQL_CONNECTION_STRING = '$connectionString'"
Write-Step ''
Write-Step 'Run the suite with:  dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj'
Write-Step "Stop the server with: docker rm -f $ContainerName"

if ($Quiet) { $connectionString }
