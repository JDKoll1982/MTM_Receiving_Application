#requires -Version 7.0
<#
.SYNOPSIS
Inspects, snapshots, and clones the MTM Receiving database into the exact test database.

.DESCRIPTION
Phases:
  Inspect  Read-only source inventory and consistency verdict.
  Capture  Canonical mysqldump --single-transaction archive written outside the repository.
  Apply    Recreates mtm_receiving_application_test from the archive. Requires -ApproveRecreate.
  Verify   Re-dumps the target canonically and compares it with the snapshot archive.

The target database name must be exactly mtm_receiving_application_test. Every other value exits
non-zero before connecting. Credentials are read from the local appsettings.json and placed only in
a transient, current-user-only MySQL option file that is removed in finally.

.PARAMETER Phase
Inspect, Capture, Apply, or Verify.

.PARAMETER TargetDatabase
Must be exactly mtm_receiving_application_test.

.PARAMETER SourceDatabase
Must be exactly mtm_receiving_application. Read-only; never written to.

.PARAMETER SnapshotDirectory
Protected local directory outside the repository. Defaults to
%LOCALAPPDATA%\MTM\TestDatabaseSnapshot.

.PARAMETER ConfigPath
Path to the JSON file holding ConnectionStrings:MySql. Defaults to the repository appsettings.json.

.PARAMETER ApproveRecreate
Required for -Phase Apply. Confirms explicit operator approval to drop and recreate the target.
#>
[CmdletBinding()]
param(
    [string]$Phase = '',
    [string]$TargetDatabase = '',
    [string]$SourceDatabase = 'mtm_receiving_application',
    [string]$SnapshotDirectory = '',
    [string]$ConfigPath = '',
    [switch]$ApproveRecreate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:AllowedTargetDatabase = 'mtm_receiving_application_test'
$script:AllowedSourceDatabase = 'mtm_receiving_application'
$script:ValidPhases = @('Inspect', 'Capture', 'Apply', 'Verify')
$script:RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))

function Assert-TargetDatabase {
    param([string]$Value)

    if ([string]::IsNullOrEmpty($Value) -or $Value -cne $script:AllowedTargetDatabase) {
        throw "Refused: target database must be exactly '$($script:AllowedTargetDatabase)'. Received '$Value'."
    }
}

function Assert-SourceDatabase {
    param([string]$Value)

    if ([string]::IsNullOrEmpty($Value) -or $Value -cne $script:AllowedSourceDatabase) {
        throw "Refused: source database must be exactly '$($script:AllowedSourceDatabase)'. Received '$Value'."
    }
}

function Assert-Phase {
    param([string]$Value)

    if ($script:ValidPhases -cnotcontains $Value) {
        throw "Refused: phase must be one of $($script:ValidPhases -join ', '). Received '$Value'."
    }
}

function Resolve-SnapshotDirectory {
    param([string]$Value)

    $raw = if ([string]::IsNullOrWhiteSpace($Value)) {
        if ([string]::IsNullOrWhiteSpace($env:LOCALAPPDATA)) {
            throw 'Refused: LOCALAPPDATA is not set, so pass -SnapshotDirectory explicitly.'
        }
        Join-Path $env:LOCALAPPDATA 'MTM\TestDatabaseSnapshot'
    } else {
        $Value
    }

    $full = [System.IO.Path]::GetFullPath($raw)
    $repoWithSeparator = $script:RepoRoot.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar

    if ($full.Equals($script:RepoRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
        $full.StartsWith($repoWithSeparator, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refused: snapshot directory '$full' must be outside the repository."
    }

    return $full
}

function Get-MySqlConnectionSettings {
    param([Parameter(Mandatory)][string]$Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Connection configuration not found: $Path"
    }

    $config = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    $connectionString = $null
    if ($config.PSObject.Properties.Name -contains 'ConnectionStrings' -and
        $config.ConnectionStrings.PSObject.Properties.Name -contains 'MySql') {
        $connectionString = [string]$config.ConnectionStrings.MySql
    }

    if ([string]::IsNullOrWhiteSpace($connectionString)) {
        throw "ConnectionStrings:MySql was not found in $Path"
    }

    $parts = @{}
    foreach ($segment in ($connectionString -split ';')) {
        if ([string]::IsNullOrWhiteSpace($segment)) { continue }
        $pair = $segment -split '=', 2
        if ($pair.Count -eq 2) { $parts[$pair[0].Trim().ToLowerInvariant()] = $pair[1].Trim() }
    }

    $server = $parts['server']
    $user = if ($parts.ContainsKey('user id')) { $parts['user id'] } elseif ($parts.ContainsKey('uid')) { $parts['uid'] } else { $parts['user'] }
    $password = if ($parts.ContainsKey('password')) { $parts['password'] } else { $parts['pwd'] }
    $port = if ($parts.ContainsKey('port')) { [int]$parts['port'] } else { 3306 }

    if ([string]::IsNullOrWhiteSpace($server) -or [string]::IsNullOrWhiteSpace($user)) {
        throw "ConnectionStrings:MySql in $Path is missing Server or user."
    }

    return [pscustomobject]@{
        Server   = $server
        Port     = $port
        User     = $user
        Password = if ($null -eq $password) { '' } else { $password }
    }
}

function ConvertTo-MySqlOptionValue {
    param([string]$Value)

    if ($Value -match '[\s;#"''\\]') {
        return '"' + (($Value -replace '\\', '\\') -replace '"', '\"') + '"'
    }
    return $Value
}

function New-MySqlClientOptionFile {
    param([Parameter(Mandatory)]$Settings)

    $path = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-clone-{0}.cnf" -f [guid]::NewGuid().ToString('N'))
    $lines = @(
        '[client]',
        "host=$(ConvertTo-MySqlOptionValue $Settings.Server)",
        "port=$($Settings.Port)",
        "user=$(ConvertTo-MySqlOptionValue $Settings.User)",
        "password=$(ConvertTo-MySqlOptionValue $Settings.Password)"
    )
    [System.IO.File]::WriteAllText($path, ($lines -join "`n") + "`n", [System.Text.UTF8Encoding]::new($false))

    if ($IsWindows) {
        $currentUser = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
        $acl = New-Object System.Security.AccessControl.FileSecurity
        $acl.SetAccessRuleProtection($true, $false)
        $rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
            $currentUser,
            [System.Security.AccessControl.FileSystemRights]::FullControl,
            [System.Security.AccessControl.AccessControlType]::Allow)
        $acl.AddAccessRule($rule)
        Set-Acl -LiteralPath $path -AclObject $acl
    }

    return $path
}

function Remove-MySqlClientOptionFile {
    param([string]$Path)

    if ($Path -and (Test-Path -LiteralPath $Path)) {
        Remove-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    }
}

function Get-MySqlTool {
    param([Parameter(Mandatory)][ValidateSet('mysql', 'mysqldump')][string]$Name)

    $command = Get-Command "$Name.exe" -ErrorAction SilentlyContinue
    if ($null -eq $command) { $command = Get-Command $Name -ErrorAction SilentlyContinue }
    if ($null -eq $command) { throw "Required MySQL client tool '$Name' was not found on PATH." }
    return $command.Source
}

function Invoke-MySqlRaw {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [Parameter(Mandatory)][string]$Sql,
        [string]$Database = '',
        [switch]$IncludeHeaders
    )

    $mysql = Get-MySqlTool -Name 'mysql'
    $arguments = @("--defaults-extra-file=$OptionFile", '--batch', '--raw', '--default-character-set=utf8mb4')
    if (-not $IncludeHeaders) { $arguments += '--skip-column-names' }
    if ($Database) { $arguments += "--database=$Database" }
    $arguments += @('--execute', $Sql)

    $output = & $mysql @arguments 2>&1
    $exitCode = $LASTEXITCODE
    $text = @($output | ForEach-Object { "$_" } | Where-Object { $_ -notmatch '^mysql: \[Warning\]' })

    if ($exitCode -ne 0) {
        throw "MySQL query failed with exit code ${exitCode}: $($text -join ' | ')"
    }
    return $text
}

function ConvertFrom-TsvRows {
    param([AllowEmptyCollection()][string[]]$Lines = @())

    $rows = @($Lines | Where-Object { $_ -ne $null -and $_ -ne '' })
    if ($rows.Count -lt 2) { return @() }

    $headers = $rows[0] -split "`t"
    $result = foreach ($line in $rows[1..($rows.Count - 1)]) {
        $values = $line -split "`t"
        $obj = [ordered]@{}
        for ($i = 0; $i -lt $headers.Count; $i++) {
            $obj[$headers[$i].Trim().ToLowerInvariant()] = if ($i -lt $values.Count) { $values[$i] } else { '' }
        }
        [pscustomobject]$obj
    }
    return @($result)
}

function Invoke-MySqlRows {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [Parameter(Mandatory)][string]$Sql,
        [string]$Database = ''
    )

    $lines = @(Invoke-MySqlRaw -OptionFile $OptionFile -Sql $Sql -Database $Database -IncludeHeaders)
    return @(ConvertFrom-TsvRows -Lines $lines)
}

function Get-ServerIdentity {
    param([Parameter(Mandatory)][string]$OptionFile)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql @'
SELECT VERSION() AS version,
       @@hostname AS hostname,
       @@port AS port,
       @@gtid_mode AS gtid_mode,
       @@log_bin AS log_bin,
       @@read_only AS read_only,
       @@sql_mode AS sql_mode
'@)
    if ($rows.Count -eq 0) { throw 'Could not read server identity.' }
    $r = $rows[0]
    return [pscustomobject]@{
        Version  = $r.version
        Hostname = $r.hostname
        Port     = [int]$r.port
        GtidMode = $r.gtid_mode
        LogBin   = $r.log_bin
        ReadOnly = $r.read_only
        SqlMode  = $r.sql_mode
    }
}

function Get-SchemaInfo {
    param([Parameter(Mandatory)][string]$OptionFile, [Parameter(Mandatory)][string]$Schema)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql "SELECT DEFAULT_CHARACTER_SET_NAME AS charset_name, DEFAULT_COLLATION_NAME AS collation_name FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = '$Schema'")
    if ($rows.Count -eq 0) { return $null }
    return [pscustomobject]@{
        Name      = $Schema
        Charset   = $rows[0].charset_name
        Collation = $rows[0].collation_name
    }
}

function Get-SchemaObjects {
    param([Parameter(Mandatory)][string]$OptionFile, [Parameter(Mandatory)][string]$Schema)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql "SELECT TABLE_NAME AS name, TABLE_TYPE AS type, COALESCE(ENGINE, '') AS engine FROM information_schema.TABLES WHERE TABLE_SCHEMA = '$Schema' ORDER BY TABLE_TYPE, TABLE_NAME")
    $objects = foreach ($r in $rows) {
        [pscustomobject]@{
            Name   = $r.name
            Type   = $r.type
            Engine = $r.engine
        }
    }
    return @($objects)
}

function Get-ObjectCounts {
    param([Parameter(Mandatory)][string]$OptionFile, [Parameter(Mandatory)][string]$Schema)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql @"
SELECT
    (SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = '$Schema' AND TABLE_TYPE = 'BASE TABLE') AS base_tables,
    (SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = '$Schema' AND TABLE_TYPE = 'VIEW') AS views,
    (SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA = '$Schema' AND ROUTINE_TYPE = 'PROCEDURE') AS procedures,
    (SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA = '$Schema' AND ROUTINE_TYPE = 'FUNCTION') AS functions,
    (SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA = '$Schema') AS triggers,
    (SELECT COUNT(*) FROM information_schema.EVENTS WHERE EVENT_SCHEMA = '$Schema') AS events
"@)
    if ($rows.Count -eq 0) { throw 'Could not read object counts.' }
    $row = $rows[0]

    return [pscustomobject]@{
        BaseTables = [int]$row.base_tables
        Views      = [int]$row.views
        Procedures = [int]$row.procedures
        Functions  = [int]$row.functions
        Triggers   = [int]$row.triggers
        Events     = [int]$row.events
    }
}

function Get-EnabledEventCount {
    param([Parameter(Mandatory)][string]$OptionFile, [Parameter(Mandatory)][string]$Schema)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql "SELECT COUNT(*) AS enabled_events FROM information_schema.EVENTS WHERE EVENT_SCHEMA = '$Schema' AND STATUS = 'ENABLED'")
    if ($rows.Count -eq 0) { return 0 }
    return [int]$rows[0].enabled_events
}

function Get-ActiveQueries {
    param([Parameter(Mandatory)][string]$OptionFile)

    $rows = @(Invoke-MySqlRows -OptionFile $OptionFile -Sql @'
SELECT ID AS id, USER AS user, HOST AS host, DB AS db, COMMAND AS command, TIME AS time, STATE AS state, LEFT(COALESCE(INFO, ''), 200) AS info
FROM information_schema.PROCESSLIST
WHERE ID <> CONNECTION_ID()
  AND COMMAND NOT IN ('Sleep', 'Daemon')
'@ | Where-Object { $null -ne $_ })
    return $rows
}

function Get-BinlogPosition {
    param([Parameter(Mandatory)][string]$OptionFile)

    try {
        $lines = @(Invoke-MySqlRaw -OptionFile $OptionFile -Sql 'SHOW MASTER STATUS')
        if ($lines.Count -eq 0) { return [pscustomobject]@{ File = ''; Position = '' } }
        $fields = $lines[0] -split "`t"
        return [pscustomobject]@{ File = $fields[0]; Position = if ($fields.Count -gt 1) { $fields[1] } else { '' } }
    } catch {
        return [pscustomobject]@{ File = ''; Position = '' }
    }
}

function Test-ConsistencyVerdict {
    param(
        [AllowEmptyCollection()][object[]]$Tables = @(),
        [int]$EnabledEventCount = 0,
        [AllowEmptyCollection()][object[]]$ActiveQueries = @()
    )

    $blockers = [System.Collections.Generic.List[string]]::new()
    $baseTables = @($Tables | Where-Object { $_.Type -eq 'BASE TABLE' })

    if ($baseTables.Count -eq 0) {
        $blockers.Add('No base tables were returned for the source schema.')
    }

    $nonInnoDb = @($baseTables | Where-Object { $_.Engine -ne 'InnoDB' })
    if ($nonInnoDb.Count -gt 0) {
        $names = ($nonInnoDb | ForEach-Object { $_.Name }) -join ', '
        $blockers.Add("Non-transactional base tables prevent a single consistent snapshot: $names")
    }

    if ($EnabledEventCount -gt 0) {
        $blockers.Add("$EnabledEventCount enabled scheduled event(s) could modify data outside the snapshot.")
    }

    $ddlPattern = '^\s*(ALTER|CREATE|DROP|RENAME|TRUNCATE|OPTIMIZE|REPAIR)\b'
    $activeDdl = @($ActiveQueries | Where-Object {
        $command = [string]$_.command
        $info = [string]$_.info
        $command -match '^(Query|Prepare|Execute|Alter|Create|Drop)$' -and $info -match $ddlPattern
    })
    if ($activeDdl.Count -gt 0) {
        $ids = ($activeDdl | ForEach-Object { "$($_.id):$($_.info)" }) -join ' | '
        $blockers.Add("Active DDL detected in PROCESSLIST: $ids")
    }

    return [pscustomobject]@{
        Valid    = ($blockers.Count -eq 0)
        Blockers = @($blockers)
    }
}

function Get-Inspection {
    param([Parameter(Mandatory)][string]$OptionFile)

    $source = $script:AllowedSourceDatabase
    $server = Get-ServerIdentity -OptionFile $OptionFile
    $schema = Get-SchemaInfo -OptionFile $OptionFile -Schema $source
    if ($null -eq $schema) { throw "Source database '$source' does not exist on the configured server." }

    $objects = @(Get-SchemaObjects -OptionFile $OptionFile -Schema $source)
    $counts = Get-ObjectCounts -OptionFile $OptionFile -Schema $source
    $enabledEvents = Get-EnabledEventCount -OptionFile $OptionFile -Schema $source
    $activeQueries = @(Get-ActiveQueries -OptionFile $OptionFile | Where-Object { $null -ne $_ })
    $verdict = Test-ConsistencyVerdict -Tables $objects -EnabledEventCount $enabledEvents -ActiveQueries $activeQueries
    $grants = @(Invoke-MySqlRaw -OptionFile $OptionFile -Sql 'SHOW GRANTS')

    $mysqlPath = Get-MySqlTool -Name 'mysql'
    $dumpPath = Get-MySqlTool -Name 'mysqldump'
    $mysqlVersion = ((& $mysqlPath --version) | Select-Object -First 1)
    $dumpVersion = ((& $dumpPath --version) | Select-Object -First 1)

    return [pscustomobject]@{
        CapturedAtUtc  = [DateTime]::UtcNow.ToString('o')
        SourceDatabase = $source
        Server         = $server
        Schema         = $schema
        ObjectCounts   = $counts
        Engines        = @($objects | Where-Object { $_.Type -eq 'BASE TABLE' } | Group-Object Engine | ForEach-Object { [pscustomobject]@{ Engine = $_.Name; Tables = $_.Count } })
        Objects        = $objects
        EnabledEvents  = $enabledEvents
        ActiveQueries  = @($activeQueries)
        Grants         = @($grants)
        ExportTools    = [pscustomobject]@{ MySql = $mysqlPath; MySqlVersion = $mysqlVersion; MySqlDump = $dumpPath; MySqlDumpVersion = $dumpVersion }
        Consistency    = $verdict
    }
}

function ConvertTo-CanonicalDumpArguments {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [Parameter(Mandatory)][string]$ResultFile,
        [Parameter(Mandatory)][string]$Schema
    )

    return @(
        "--defaults-extra-file=$OptionFile",
        '--single-transaction',
        '--skip-lock-tables',
        '--no-tablespaces',
        '--set-gtid-purged=OFF',
        '--routines',
        '--triggers',
        '--events',
        '--hex-blob',
        '--default-character-set=utf8mb4',
        '--skip-extended-insert',
        '--order-by-primary',
        '--skip-comments',
        '--skip-dump-date',
        "--result-file=$ResultFile",
        $Schema
    )
}

function ConvertTo-QuotedArgument {
    param([string]$Value)

    if ($Value -match '[\s"]') {
        return '"' + ($Value -replace '"', '\"') + '"'
    }
    return $Value
}

function Invoke-NativeTool {
    param(
        [Parameter(Mandatory)][string]$FilePath,
        [Parameter(Mandatory)][string[]]$ArgumentList,
        [Parameter(Mandatory)][string]$StdOutPath,
        [Parameter(Mandatory)][string]$StdErrPath,
        [string]$StdInPath = ''
    )

    $argumentString = ($ArgumentList | ForEach-Object { ConvertTo-QuotedArgument $_ }) -join ' '
    $parameters = @{
        FilePath               = $FilePath
        ArgumentList           = $argumentString
        NoNewWindow            = $true
        Wait                   = $true
        PassThru               = $true
        RedirectStandardOutput = $StdOutPath
        RedirectStandardError  = $StdErrPath
    }
    if ($StdInPath) { $parameters['RedirectStandardInput'] = $StdInPath }

    $process = Start-Process @parameters
    return $process.ExitCode
}

function Get-FileSha256 {
    param([Parameter(Mandatory)][string]$Path)

    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-CanonicalDumpStats {
    param(
        [Parameter(Mandatory)][string]$ArchivePath,
        [Parameter(Mandatory)][string[]]$BaseTables
    )

    $statLines = @{}
    foreach ($table in $BaseTables) {
        $statLines[$table] = [System.Collections.Generic.List[string]]::new()
    }

    $insertPattern = '^INSERT INTO `(?<table>[^`]+)` VALUES '
    $matchedLines = 0
    foreach ($line in [System.IO.File]::ReadLines($ArchivePath)) {
        $match = [regex]::Match($line, $insertPattern)
        if (-not $match.Success) { continue }
        $matchedLines++
        $table = $match.Groups['table'].Value
        if (-not $statLines.ContainsKey($table)) {
            $statLines[$table] = [System.Collections.Generic.List[string]]::new()
        }
        $statLines[$table].Add($line)
    }

    if ($matchedLines -eq 0) {
        throw "No INSERT rows were recognised in '$ArchivePath'. The canonical dump parser did not match."
    }

    $stats = foreach ($table in ($statLines.Keys | Sort-Object)) {
        $lines = $statLines[$table]
        $text = [string]::Join("`n", $lines)
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($text)
        $digest = [System.Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
        [pscustomobject]@{
            Table  = $table
            Rows   = $lines.Count
            Digest = $digest
        }
    }

    return @($stats)
}

function Test-ArchiveContainsNoSourceAddressing {
    param([Parameter(Mandatory)][string]$ArchivePath)

    $patterns = @(
        '^\s*USE\s+',
        '^\s*CREATE\s+DATABASE\b',
        '^\s*DROP\s+DATABASE\b',
        '^\s*ALTER\s+DATABASE\b',
        '^\s*CREATE\s+SCHEMA\b',
        '^\s*DROP\s+SCHEMA\b'
    )

    $findings = [System.Collections.Generic.List[string]]::new()
    $lineNumber = 0
    foreach ($line in [System.IO.File]::ReadLines($ArchivePath)) {
        $lineNumber++
        foreach ($pattern in $patterns) {
            if ($line -match $pattern) {
                $findings.Add("line ${lineNumber}: $($line.Substring(0, [Math]::Min(120, $line.Length)))")
                break
            }
        }
    }

    if ($findings.Count -gt 0) {
        throw "Refused: the snapshot archive contains database-selection statements: $($findings -join ' | ')"
    }
}

function Get-BaseTableNames {
    param([Parameter(Mandatory)][string]$OptionFile, [Parameter(Mandatory)][string]$Schema)

    $rows = Invoke-MySqlRows -OptionFile $OptionFile -Sql "SELECT TABLE_NAME AS name FROM information_schema.TABLES WHERE TABLE_SCHEMA = '$Schema' AND TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME"
    return @($rows | ForEach-Object { $_.name })
}

function Get-LatestManifest {
    param([Parameter(Mandatory)][string]$Directory)

    $path = Join-Path $Directory 'latest.manifest.json'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "No snapshot manifest found at $path. Run -Phase Capture first."
    }
    return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
}

function Write-JsonFile {
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)]$Value)

    $json = $Value | ConvertTo-Json -Depth 12
    $temp = "$Path.tmp"
    [System.IO.File]::WriteAllText($temp, $json, [System.Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $temp -Destination $Path -Force
}

function Invoke-InspectPhase {
    param([Parameter(Mandatory)]$Settings)

    $optionFile = New-MySqlClientOptionFile -Settings $Settings
    try {
        $inspection = Get-Inspection -OptionFile $optionFile
        $inspection | ConvertTo-Json -Depth 12 | Write-Output
        if (-not $inspection.Consistency.Valid) {
            throw "Consistency blocker: $($inspection.Consistency.Blockers -join ' ')"
        }
    } finally {
        Remove-MySqlClientOptionFile -Path $optionFile
    }
}

function Invoke-CapturePhase {
    param([Parameter(Mandatory)]$Settings, [Parameter(Mandatory)][string]$Directory)

    $optionFile = New-MySqlClientOptionFile -Settings $Settings
    try {
        $inspection = Get-Inspection -OptionFile $optionFile
        if (-not $inspection.Consistency.Valid) {
            throw "Consistency blocker: $($inspection.Consistency.Blockers -join ' ')"
        }

        New-Item -ItemType Directory -Path $Directory -Force | Out-Null
        $timestamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
        $archiveName = "snapshot-$($script:AllowedSourceDatabase)-$timestamp.sql"
        $archivePath = Join-Path $Directory $archiveName
        $tempArchive = "$archivePath.partial"

        $binlogBefore = Get-BinlogPosition -OptionFile $optionFile
        $dumpPath = Get-MySqlTool -Name 'mysqldump'
        $stdoutPath = Join-Path $Directory "capture-$timestamp.stdout"
        $stderrPath = Join-Path $Directory "capture-$timestamp.stderr"
        $arguments = ConvertTo-CanonicalDumpArguments -OptionFile $optionFile -ResultFile $tempArchive -Schema $script:AllowedSourceDatabase
        $exitCode = Invoke-NativeTool -FilePath $dumpPath -ArgumentList $arguments -StdOutPath $stdoutPath -StdErrPath $stderrPath
        $stderrText = if (Test-Path -LiteralPath $stderrPath) { Get-Content -LiteralPath $stderrPath -Raw } else { '' }
        Remove-Item -LiteralPath $stdoutPath, $stderrPath -Force -ErrorAction SilentlyContinue
        if ($exitCode -ne 0) {
            Remove-Item -LiteralPath $tempArchive -Force -ErrorAction SilentlyContinue
            throw "mysqldump failed with exit code ${exitCode}: $($stderrText.Trim())"
        }
        if (-not (Test-Path -LiteralPath $tempArchive -PathType Leaf)) {
            throw 'mysqldump produced no archive file.'
        }

        Test-ArchiveContainsNoSourceAddressing -ArchivePath $tempArchive
        Move-Item -LiteralPath $tempArchive -Destination $archivePath -Force

        $binlogAfter = Get-BinlogPosition -OptionFile $optionFile
        $baseTables = @(Get-BaseTableNames -OptionFile $optionFile -Schema $script:AllowedSourceDatabase)
        $tableStats = Get-CanonicalDumpStats -ArchivePath $archivePath -BaseTables $baseTables
        $objectCounts = Get-ObjectCounts -OptionFile $optionFile -Schema $script:AllowedSourceDatabase

        $changedDuringCapture = ($binlogBefore.File -ne $binlogAfter.File) -or ($binlogBefore.Position -ne $binlogAfter.Position)

        $manifest = [pscustomobject]@{
            SchemaVersion             = 1
            CapturedAtUtc             = [DateTime]::UtcNow.ToString('o')
            SourceDatabase            = $script:AllowedSourceDatabase
            TargetDatabase            = $script:AllowedTargetDatabase
            ArchiveFileName           = $archiveName
            ArchiveByteLength         = (Get-Item -LiteralPath $archivePath).Length
            ArchiveSha256             = Get-FileSha256 -Path $archivePath
            Server                    = $inspection.Server
            Schema                    = $inspection.Schema
            ObjectCounts              = $objectCounts
            BaseTables                = @($baseTables)
            TableStats                = @($tableStats)
            BinlogBefore              = $binlogBefore
            BinlogAfter               = $binlogAfter
            SourceChangedDuringWindow = [bool]$changedDuringCapture
        }

        Write-JsonFile -Path (Join-Path $Directory "manifest-$timestamp.json") -Value $manifest
        Write-JsonFile -Path (Join-Path $Directory 'latest.manifest.json') -Value $manifest

        $manifest | ConvertTo-Json -Depth 12 | Write-Output
    } finally {
        Remove-MySqlClientOptionFile -Path $optionFile
    }
}

function Invoke-ApplyPhase {
    param([Parameter(Mandatory)]$Settings, [Parameter(Mandatory)][string]$Directory)

    $manifest = Get-LatestManifest -Directory $Directory
    $archivePath = Join-Path $Directory $manifest.ArchiveFileName
    if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
        throw "Snapshot archive not found: $archivePath"
    }
    if ((Get-FileSha256 -Path $archivePath) -ne [string]$manifest.ArchiveSha256) {
        throw 'Refused: snapshot archive SHA-256 does not match its manifest.'
    }
    Test-ArchiveContainsNoSourceAddressing -ArchivePath $archivePath

    $optionFile = New-MySqlClientOptionFile -Settings $Settings
    try {
        $target = $script:AllowedTargetDatabase
        $createSql = "DROP DATABASE IF EXISTS ``$target``; CREATE DATABASE ``$target`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
        Invoke-MySqlRaw -OptionFile $optionFile -Sql $createSql | Out-Null

        $mysqlPath = Get-MySqlTool -Name 'mysql'
        $loadOut = Join-Path $Directory 'apply.stdout'
        $loadErr = Join-Path $Directory 'apply.stderr'
        $arguments = @("--defaults-extra-file=$optionFile", '--batch', '--raw', '--default-character-set=utf8mb4', "--database=$target")
        $exitCode = Invoke-NativeTool -FilePath $mysqlPath -ArgumentList $arguments -StdOutPath $loadOut -StdErrPath $loadErr -StdInPath $archivePath
        $errText = if (Test-Path -LiteralPath $loadErr) { Get-Content -LiteralPath $loadErr -Raw } else { '' }
        Remove-Item -LiteralPath $loadOut, $loadErr -Force -ErrorAction SilentlyContinue
        if ($exitCode -ne 0) {
            throw "Loading the snapshot into '$target' failed with exit code ${exitCode}: $($errText.Trim())"
        }

        $result = [pscustomobject]@{
            AppliedAtUtc    = [DateTime]::UtcNow.ToString('o')
            TargetDatabase  = $target
            ArchiveFileName = $manifest.ArchiveFileName
            ArchiveSha256   = $manifest.ArchiveSha256
            ExitCode        = $exitCode
        }
        $result | ConvertTo-Json -Depth 6 | Write-Output
    } finally {
        Remove-MySqlClientOptionFile -Path $optionFile
    }
}

function Invoke-VerifyPhase {
    param([Parameter(Mandatory)]$Settings, [Parameter(Mandatory)][string]$Directory)

    $manifest = Get-LatestManifest -Directory $Directory
    $archivePath = Join-Path $Directory $manifest.ArchiveFileName
    if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
        throw "Snapshot archive not found: $archivePath"
    }
    if ((Get-FileSha256 -Path $archivePath) -ne [string]$manifest.ArchiveSha256) {
        throw 'Snapshot archive no longer matches its manifest; verification cannot be anchored.'
    }

    $optionFile = New-MySqlClientOptionFile -Settings $Settings
    try {
        $target = $script:AllowedTargetDatabase
        $targetSchema = Get-SchemaInfo -OptionFile $optionFile -Schema $target
        if ($null -eq $targetSchema) { throw "Target database '$target' does not exist." }

        $timestamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
        $targetDump = Join-Path $Directory "verify-$timestamp.sql"
        $stdoutPath = Join-Path $Directory "verify-$timestamp.stdout"
        $stderrPath = Join-Path $Directory "verify-$timestamp.stderr"
        try {
            $dumpPath = Get-MySqlTool -Name 'mysqldump'
            $arguments = ConvertTo-CanonicalDumpArguments -OptionFile $optionFile -ResultFile $targetDump -Schema $target
            $exitCode = Invoke-NativeTool -FilePath $dumpPath -ArgumentList $arguments -StdOutPath $stdoutPath -StdErrPath $stderrPath
            $stderrText = if (Test-Path -LiteralPath $stderrPath) { Get-Content -LiteralPath $stderrPath -Raw } else { '' }
            if ($exitCode -ne 0) {
                throw "mysqldump of the target failed with exit code ${exitCode}: $($stderrText.Trim())"
            }

            $targetHash = Get-FileSha256 -Path $targetDump
            $archiveHash = [string]$manifest.ArchiveSha256
            $wholeFileMatch = ($targetHash -eq $archiveHash)

            $targetStats = @(Get-CanonicalDumpStats -ArchivePath $targetDump -BaseTables @($manifest.BaseTables))
            $archiveStats = @($manifest.TableStats)
            $archiveByName = @{}
            foreach ($s in $archiveStats) { $archiveByName[[string]$s.Table] = $s }
            $targetByName = @{}
            foreach ($s in $targetStats) { $targetByName[[string]$s.Table] = $s }

            $tableComparisons = foreach ($name in @($archiveByName.Keys | Sort-Object)) {
                $expected = $archiveByName[$name]
                $actual = $targetByName[$name]
                $rowsMatch = $null -ne $actual -and ([int]$expected.Rows -eq [int]$actual.Rows)
                $digestMatch = $null -ne $actual -and ([string]$expected.Digest -ceq [string]$actual.Digest)
                [pscustomobject]@{
                    Table         = $name
                    ArchiveRows   = [int]$expected.Rows
                    TargetRows    = if ($null -ne $actual) { [int]$actual.Rows } else { -1 }
                    ArchiveDigest = [string]$expected.Digest
                    TargetDigest  = if ($null -ne $actual) { [string]$actual.Digest } else { '' }
                    Match         = ($rowsMatch -and $digestMatch)
                }
            }
            $extraTargetTables = @($targetByName.Keys | Where-Object { -not $archiveByName.ContainsKey($_) })

            $targetCounts = Get-ObjectCounts -OptionFile $optionFile -Schema $target
            $expectedCounts = $manifest.ObjectCounts
            $countClasses = @('BaseTables', 'Views', 'Procedures', 'Functions', 'Triggers', 'Events')
            $inventoryComparisons = foreach ($property in $countClasses) {
                $expectedValue = [int]$expectedCounts.$property
                $actualValue = [int]$targetCounts.$property
                [pscustomobject]@{
                    ObjectClass  = $property
                    ArchiveValue = $expectedValue
                    TargetValue  = $actualValue
                    Match        = ($expectedValue -eq $actualValue)
                }
            }

            $tableMismatches = @($tableComparisons | Where-Object { -not $_.Match })
            $inventoryMismatches = @($inventoryComparisons | Where-Object { -not $_.Match })
            $verified = $wholeFileMatch -and ($tableMismatches.Count -eq 0) -and ($inventoryMismatches.Count -eq 0) -and ($extraTargetTables.Count -eq 0)

            $result = [pscustomobject]@{
                VerifiedAtUtc   = [DateTime]::UtcNow.ToString('o')
                TargetDatabase  = $target
                ArchiveFileName = $manifest.ArchiveFileName
                ArchiveSha256   = $archiveHash
                TargetDumpSha256 = $targetHash
                WholeFileMatch  = $wholeFileMatch
                Inventory       = @($inventoryComparisons)
                Tables          = @($tableComparisons)
                ExtraTargetTables = @($extraTargetTables)
                Verified        = [bool]$verified
            }
            $result | ConvertTo-Json -Depth 12 | Write-Output

            if (-not $verified) {
                $details = @()
                if (-not $wholeFileMatch) { $details += 'whole-file SHA-256 differs' }
                foreach ($m in $tableMismatches) { $details += "table $($m.Table) differs (rows $($m.ArchiveRows)/$($m.TargetRows))" }
                foreach ($m in $inventoryMismatches) { $details += "inventory $($m.ObjectClass) differs ($($m.ArchiveValue)/$($m.TargetValue))" }
                if ($extraTargetTables.Count -gt 0) { $details += "unexpected target tables: $($extraTargetTables -join ', ')" }
                throw "Verification failed: $($details -join '; ')"
            }
        } finally {
            Remove-Item -LiteralPath $targetDump, $stdoutPath, $stderrPath -Force -ErrorAction SilentlyContinue
        }
    } finally {
        Remove-MySqlClientOptionFile -Path $optionFile
    }
}

$isDotSourced = ($MyInvocation.InvocationName -eq '.')
if (-not $isDotSourced) {
    try {
        Assert-Phase -Value $Phase
        Assert-SourceDatabase -Value $SourceDatabase
        Assert-TargetDatabase -Value $TargetDatabase
        if ($Phase -eq 'Apply' -and -not $ApproveRecreate) {
            throw 'Refused: -Phase Apply requires -ApproveRecreate to confirm explicit operator approval.'
        }

        $resolvedConfig = if ([string]::IsNullOrWhiteSpace($ConfigPath)) { Join-Path $script:RepoRoot 'appsettings.json' } else { $ConfigPath }
        $resolvedSnapshotDirectory = Resolve-SnapshotDirectory -Value $SnapshotDirectory

        switch ($Phase) {
            'Inspect' {
                $settings = Get-MySqlConnectionSettings -Path $resolvedConfig
                Invoke-InspectPhase -Settings $settings
            }
            'Capture' {
                $settings = Get-MySqlConnectionSettings -Path $resolvedConfig
                Invoke-CapturePhase -Settings $settings -Directory $resolvedSnapshotDirectory
            }
            'Apply' {
                if (-not (Test-Path -LiteralPath $resolvedSnapshotDirectory -PathType Container)) {
                    throw "Snapshot directory not found: $resolvedSnapshotDirectory"
                }
                $settings = Get-MySqlConnectionSettings -Path $resolvedConfig
                Invoke-ApplyPhase -Settings $settings -Directory $resolvedSnapshotDirectory
            }
            'Verify' {
                if (-not (Test-Path -LiteralPath $resolvedSnapshotDirectory -PathType Container)) {
                    throw "Snapshot directory not found: $resolvedSnapshotDirectory"
                }
                $settings = Get-MySqlConnectionSettings -Path $resolvedConfig
                Invoke-VerifyPhase -Settings $settings -Directory $resolvedSnapshotDirectory
            }
        }
        exit 0
    } catch {
        [Console]::Error.WriteLine("ERROR: $($_.Exception.Message)")
        exit 1
    }
}
