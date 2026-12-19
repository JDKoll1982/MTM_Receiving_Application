#requires -Version 7.0
<#
.SYNOPSIS
Replaces the home development MySQL databases with a full multi-database backup.

.DESCRIPTION
Drops every non-system schema on the home MySQL server and loads the multi-database
SQL dump produced from 172.16.1.104.

The script is read-only by default: run it with -WhatIf to print the schemas that would
be dropped and the databases that would be restored. Without -WhatIf it asks for a typed
confirmation unless -ApproveWipe is supplied.

Before wiping, the current home schemas are saved to a timestamped file under
Database\Backups (ignored by Git). If the import or the post-import verification fails,
the pre-restore backup is loaded back automatically.

Credentials are read from ConnectionStrings:MySql in appsettings.json (or -ConfigPath),
or from the MYSQL_PWD environment variable, and are written only to a transient
current-user option file that is removed in finally. The target server must be a loopback
address, so this script can never touch 172.16.1.104.

Definer accounts present in the backup but missing on the home server (for example root@%)
are rewritten to the connected local account in a temporary copy of the dump. The backup
file is never modified and no MySQL login account is created.

.PARAMETER BackupFile
Path to the multi-database dump. Defaults to the newest mtm_all_databases_full_*.sql in
the repository root.

.PARAMETER Server
Home MySQL host. Must be 127.0.0.1, localhost or ::1. Defaults to 127.0.0.1.

.PARAMETER Port
Home MySQL port. Defaults to the port in the connection configuration, or 3306.

.PARAMETER ConfigPath
Path to the JSON file holding ConnectionStrings:MySql. Defaults to appsettings.json in
the repository root.

.PARAMETER MySqlBinDirectory
Folder holding mysql.exe and mysqldump.exe. Defaults to PATH, then the MySQL 8.0 install
folder.

.PARAMETER PreRestoreBackupDirectory
Folder for the automatic safety dump. Defaults to Database\Backups in the repository root.

.PARAMETER ApproveWipe
Skip the interactive typed confirmation. -WhatIf still prevents any change.

.PARAMETER SkipPreRestoreBackup
Do not save the current home schemas before wiping. Not recommended.

.EXAMPLE
.\Restore-HomeDevelopmentDatabase.ps1 -WhatIf

.EXAMPLE
.\Restore-HomeDevelopmentDatabase.ps1 -ApproveWipe
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [string]$BackupFile = '',
    [string]$Server = '127.0.0.1',
    [int]$Port = 0,
    [string]$ConfigPath = '',
    [string]$MySqlBinDirectory = '',
    [string]$PreRestoreBackupDirectory = '',
    [switch]$ApproveWipe,
    [switch]$SkipPreRestoreBackup
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RepoRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$script:SystemSchemas = @('information_schema', 'mysql', 'performance_schema', 'sys')
$script:AllowedServers = @('127.0.0.1', 'localhost', '::1')
$script:MySqlPath = ''
$script:MySqlDumpPath = ''
$script:MySqlBinDirectory = $MySqlBinDirectory

function ConvertTo-MySqlOptionValue {
    param([string]$Value)

    if ($Value -match '[\s;#"''\\]') {
        return '"' + (($Value -replace '\\', '\\') -replace '"', '\"') + '"'
    }
    return $Value
}

function New-MySqlClientOptionFile {
    param([Parameter(Mandatory)]$Settings)

    $path = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-home-restore-{0}.cnf" -f [guid]::NewGuid().ToString('N'))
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
        Set-Acl -LiteralPath $path -AclObject $acl -WhatIf:$false -Confirm:$false
    }

    return $path
}

function Remove-MySqlClientOptionFile {
    param([string]$Path)

    if ($Path -and (Test-Path -LiteralPath $Path)) {
        Remove-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue -WhatIf:$false -Confirm:$false
    }
}

function Get-MySqlTool {
    param([Parameter(Mandatory)][ValidateSet('mysql', 'mysqldump')][string]$Name)

    if (-not [string]::IsNullOrWhiteSpace($script:MySqlBinDirectory)) {
        $exe = Join-Path $script:MySqlBinDirectory "$Name.exe"
        if (Test-Path -LiteralPath $exe -PathType Leaf) { return $exe }
        $plain = Join-Path $script:MySqlBinDirectory $Name
        if (Test-Path -LiteralPath $plain -PathType Leaf) { return $plain }
        throw "MySQL tool '$Name' was not found in '$($script:MySqlBinDirectory)'."
    }

    $command = Get-Command "$Name.exe" -ErrorAction SilentlyContinue
    if ($null -eq $command) { $command = Get-Command $Name -ErrorAction SilentlyContinue }
    if ($null -ne $command) { return $command.Source }

    $fallback = Join-Path 'C:\Program Files\MySQL\MySQL Server 8.0\bin' "$Name.exe"
    if (Test-Path -LiteralPath $fallback -PathType Leaf) { return $fallback }

    throw "Required MySQL client tool '$Name' was not found on PATH."
}

function Get-ConfiguredConnection {
    $candidate = if ([string]::IsNullOrWhiteSpace($ConfigPath)) {
        Join-Path $script:RepoRoot 'appsettings.json'
    } else {
        $ConfigPath
    }

    $result = [pscustomobject]@{
        User     = 'root'
        Password = ''
        Port     = 3306
    }

    if (Test-Path -LiteralPath $candidate -PathType Leaf) {
        $config = Get-Content -LiteralPath $candidate -Raw | ConvertFrom-Json
        $connectionString = $null
        if ($config.PSObject.Properties.Name -contains 'ConnectionStrings' -and
            $null -ne $config.ConnectionStrings -and
            $config.ConnectionStrings.PSObject.Properties.Name -contains 'MySql') {
            $connectionString = [string]$config.ConnectionStrings.MySql
        }

        if (-not [string]::IsNullOrWhiteSpace($connectionString)) {
            $parts = @{}
            foreach ($segment in ($connectionString -split ';')) {
                if ([string]::IsNullOrWhiteSpace($segment)) { continue }
                $pair = $segment -split '=', 2
                if ($pair.Count -eq 2) { $parts[$pair[0].Trim().ToLowerInvariant()] = $pair[1].Trim() }
            }

            if ($parts.ContainsKey('user id')) { $result.User = $parts['user id'] }
            elseif ($parts.ContainsKey('uid')) { $result.User = $parts['uid'] }
            elseif ($parts.ContainsKey('user')) { $result.User = $parts['user'] }

            if ($parts.ContainsKey('password')) { $result.Password = $parts['password'] }
            elseif ($parts.ContainsKey('pwd')) { $result.Password = $parts['pwd'] }

            if ($parts.ContainsKey('port')) {
                $parsedPort = 0
                if ([int]::TryParse($parts['port'], [ref]$parsedPort) -and $parsedPort -gt 0) {
                    $result.Port = $parsedPort
                }
            }
        }
    } elseif (-not [string]::IsNullOrWhiteSpace($ConfigPath)) {
        throw "Connection configuration not found: $candidate"
    }

    if (-not [string]::IsNullOrEmpty($env:MYSQL_PWD)) {
        $result.Password = $env:MYSQL_PWD
    }

    return $result
}

function Get-HomeConnectionSettings {
    $allowed = $script:AllowedServers | Where-Object {
        $_.Equals($Server, [System.StringComparison]::OrdinalIgnoreCase)
    }
    if (-not $allowed) {
        throw "Refused: target server '$Server' is not a loopback home host. Allowed values: $($script:AllowedServers -join ', '). The production server 172.16.1.104 is never a valid target."
    }

    $configured = Get-ConfiguredConnection
    $effectivePort = if ($Port -gt 0) { $Port } else { $configured.Port }
    $user = $configured.User
    $password = $configured.Password

    if ([string]::IsNullOrEmpty($password)) {
        if (-not [Environment]::UserInteractive) {
            throw 'No MySQL password available. Set MYSQL_PWD or configure ConnectionStrings:MySql in appsettings.json.'
        }
        $secure = Read-Host -AsSecureString -Prompt "MySQL password for $user@${Server}:${effectivePort}"
        $password = [System.Net.NetworkCredential]::new('', $secure).Password
    }

    return [pscustomobject]@{
        Server   = $Server
        Port     = $effectivePort
        User     = $user
        Password = $password
    }
}

function Resolve-BackupFile {
    if ([string]::IsNullOrWhiteSpace($BackupFile)) {
        $candidate = Get-ChildItem -LiteralPath $script:RepoRoot -File -Filter 'mtm_all_databases_full_*.sql' |
            Sort-Object LastWriteTimeUtc -Descending |
            Select-Object -First 1
        if ($null -eq $candidate) {
            throw "No backup file found. Place a mtm_all_databases_full_*.sql file in '$($script:RepoRoot)' or pass -BackupFile."
        }
        return $candidate.FullName
    }

    $candidatePath = $BackupFile
    if (-not [System.IO.Path]::IsPathRooted($candidatePath)) {
        $repoCandidate = Join-Path $script:RepoRoot $candidatePath
        if (Test-Path -LiteralPath $repoCandidate -PathType Leaf) {
            $candidatePath = $repoCandidate
        }
    }
    $resolved = Resolve-Path -LiteralPath $candidatePath -ErrorAction Stop
    if (-not (Test-Path -LiteralPath $resolved.Path -PathType Leaf)) {
        throw "Backup file not found: $BackupFile"
    }
    return $resolved.Path
}

function Get-BackupInfo {
    param([Parameter(Mandatory)][string]$Path)

    $databases = [System.Collections.Generic.List[string]]::new()
    $definers = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    $counts = @{ Tables = 0; Views = 0; Routines = 0; Triggers = 0 }
    $firstLine = ''
    $lineNumber = 0
    $databasePattern = [regex]::new('^CREATE DATABASE\s+/\*!32312 IF NOT EXISTS\*/\s+`(?<name>[^`]+)`')
    $definerPattern = [regex]::new('DEFINER=`(?<user>[^`]+)`@`(?<host>[^`]+)`')

    foreach ($line in [System.IO.File]::ReadLines($Path)) {
        $lineNumber++
        if ($lineNumber -eq 1) { $firstLine = $line }

        $match = $databasePattern.Match($line)
        if ($match.Success) { $databases.Add($match.Groups['name'].Value) }

        if ($line.StartsWith('CREATE TABLE ', [System.StringComparison]::Ordinal)) { $counts.Tables++ }
        if ($line.StartsWith('/*!50001 CREATE VIEW `', [System.StringComparison]::Ordinal)) { $counts.Views++ }
        if ($line.StartsWith('CREATE DEFINER=', [System.StringComparison]::Ordinal)) { $counts.Routines++ }
        if ($line -match 'TRIGGER `') { $counts.Triggers++ }

        if ($line.Contains('DEFINER=', [System.StringComparison]::Ordinal)) {
            foreach ($definerMatch in $definerPattern.Matches($line)) {
                [void]$definers.Add("$($definerMatch.Groups['user'].Value)@$($definerMatch.Groups['host'].Value)")
            }
        }
    }

    if ($firstLine -notmatch '^-- MySQL dump') {
        throw "Refused: '$Path' is not a mysqldump file (first line: '$firstLine')."
    }
    if ($databases.Count -eq 0) {
        throw "Refused: '$Path' contains no CREATE DATABASE statement."
    }
    foreach ($database in $databases) {
        if ($script:SystemSchemas -contains $database.ToLowerInvariant()) {
            throw "Refused: '$Path' contains the system schema '$database'."
        }
        if ($database -notmatch '^[A-Za-z0-9_$]+$') {
            throw "Refused: '$Path' contains unsupported schema name '$database'."
        }
    }

    return [pscustomobject]@{
        Path      = $Path
        Databases = @($databases)
        Definers  = $definers
        Tables    = $counts.Tables
        Views     = $counts.Views
        Routines  = $counts.Routines
        Triggers  = $counts.Triggers
        Sha256    = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}

function Invoke-MySqlQuery {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [Parameter(Mandatory)][string]$Sql,
        [string]$Database = ''
    )

    $arguments = @(
        "--defaults-extra-file=$OptionFile",
        '--batch',
        '--skip-column-names',
        '--default-character-set=utf8mb4'
    )
    if (-not [string]::IsNullOrWhiteSpace($Database)) { $arguments += "--database=$Database" }
    $arguments += @('-e', $Sql)

    $lines = & $script:MySqlPath @arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        $message = (@($lines) | ForEach-Object { $_.ToString() }) -join ' '
        throw "MySQL command failed (exit $LASTEXITCODE): $message"
    }
    return @(@($lines) | ForEach-Object { $_.ToString() })
}

function Get-UserSchemas {
    param([Parameter(Mandatory)][string]$OptionFile)

    $quoted = ($script:SystemSchemas | ForEach-Object { "'$_'" }) -join ', '
    $sql = "SELECT SCHEMA_NAME FROM information_schema.SCHEMATA WHERE SCHEMA_NAME NOT IN ($quoted) ORDER BY SCHEMA_NAME;"
    $lines = @(Invoke-MySqlQuery -OptionFile $OptionFile -Sql $sql)
    return @($lines | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
}

function Get-TargetAccountKeys {
    param([Parameter(Mandatory)][string]$OptionFile)

    $lines = @(Invoke-MySqlQuery -OptionFile $OptionFile -Sql 'SELECT user, host FROM mysql.user;')
    $keys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    foreach ($line in $lines) {
        if ([string]::IsNullOrWhiteSpace($line)) { continue }
        $pair = $line -split "`t", 2
        if ($pair.Count -eq 2) { [void]$keys.Add("$($pair[0])@$($pair[1])") }
    }
    return ,$keys
}

function Get-CurrentAccount {
    param([Parameter(Mandatory)][string]$OptionFile)

    $rows = @(Invoke-MySqlQuery -OptionFile $OptionFile -Sql 'SELECT CURRENT_USER();')
    if ($rows.Count -lt 1 -or [string]::IsNullOrWhiteSpace($rows[0])) {
        throw 'Unable to determine the connected MySQL account.'
    }
    return $rows[0].Trim()
}

function Get-TargetObjectCounts {
    param([Parameter(Mandatory)][string]$OptionFile)

    $quoted = ($script:SystemSchemas | ForEach-Object { "'$_'" }) -join ', '
    $sql = @"
SELECT
  (SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA NOT IN ($quoted) AND TABLE_TYPE='BASE TABLE'),
  (SELECT COUNT(*) FROM information_schema.VIEWS WHERE TABLE_SCHEMA NOT IN ($quoted)),
  (SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA NOT IN ($quoted)),
  (SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA NOT IN ($quoted));
"@
    $rows = @(Invoke-MySqlQuery -OptionFile $OptionFile -Sql $sql)
    if ($rows.Count -lt 1) { throw 'Could not read restored object counts.' }
    $parts = $rows[0] -split "`t"
    if ($parts.Count -lt 4) { throw "Unexpected object count row: $($rows[0])" }

    return [pscustomobject]@{
        Tables   = [int]$parts[0]
        Views    = [int]$parts[1]
        Routines = [int]$parts[2]
        Triggers = [int]$parts[3]
    }
}

function Remove-AllUserSchemas {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [AllowEmptyCollection()][string[]]$Schemas = @()
    )

    if ($Schemas.Count -eq 0) { return }
    $statements = foreach ($schema in $Schemas) {
        $escaped = $schema -replace '`', '``'
        "DROP DATABASE IF EXISTS ``$escaped``;"
    }
    Invoke-MySqlQuery -OptionFile $OptionFile -Sql ($statements -join "`n") | Out-Null
}

function Backup-HomeSchemas {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [AllowEmptyCollection()][string[]]$Schemas = @()
    )

    if ($Schemas.Count -eq 0) { return $null }
    if ($SkipPreRestoreBackup) {
        Write-Warning 'Skipping the automatic pre-restore backup (-SkipPreRestoreBackup).'
        return $null
    }

    $directory = if ([string]::IsNullOrWhiteSpace($PreRestoreBackupDirectory)) {
        Join-Path $script:RepoRoot 'Database\Backups'
    } else {
        [System.IO.Path]::GetFullPath($PreRestoreBackupDirectory)
    }
    New-Item -ItemType Directory -Path $directory -Force | Out-Null

    $timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $backupPath = Join-Path $directory "home_dev_pre_restore_$timestamp.sql"
    $stdoutPath = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-predump-{0}.out" -f [guid]::NewGuid().ToString('N'))
    $stderrPath = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-predump-{0}.err" -f [guid]::NewGuid().ToString('N'))
    try {
        $arguments = @(
            "--defaults-extra-file=$OptionFile",
            '--default-character-set=utf8mb4',
            '--single-transaction',
            '--skip-lock-tables',
            '--quick',
            '--routines',
            '--triggers',
            '--events',
            '--hex-blob',
            '--set-gtid-purged=OFF',
            '--no-tablespaces',
            '--add-drop-database',
            "--result-file=$backupPath",
            '--databases'
        ) + $Schemas
        $exitCode = Invoke-NativeTool -FilePath $script:MySqlDumpPath -ArgumentList $arguments -StdOutPath $stdoutPath -StdErrPath $stderrPath
        $errText = ''
        if (Test-Path -LiteralPath $stderrPath) {
            $rawError = Get-Content -LiteralPath $stderrPath -Raw -ErrorAction SilentlyContinue
            if ($null -ne $rawError) { $errText = [string]$rawError }
        }
        if ($exitCode -ne 0) {
            Remove-Item -LiteralPath $backupPath -Force -ErrorAction SilentlyContinue
            throw "Pre-restore backup failed with exit code ${exitCode}: $($errText.Trim())"
        }
        return $backupPath
    } finally {
        Remove-Item -LiteralPath $stdoutPath, $stderrPath -Force -ErrorAction SilentlyContinue
    }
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

function Invoke-SqlFileLoad {
    param(
        [Parameter(Mandatory)][string]$OptionFile,
        [Parameter(Mandatory)][string]$SqlPath
    )

    $stdoutPath = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-load-{0}.out" -f [guid]::NewGuid().ToString('N'))
    $stderrPath = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-load-{0}.err" -f [guid]::NewGuid().ToString('N'))
    try {
        $arguments = @("--defaults-extra-file=$OptionFile", '--default-character-set=utf8mb4', '--batch', '--raw')
        $exitCode = Invoke-NativeTool -FilePath $script:MySqlPath -ArgumentList $arguments -StdOutPath $stdoutPath -StdErrPath $stderrPath -StdInPath $SqlPath
        $errText = ''
        if (Test-Path -LiteralPath $stderrPath) {
            $rawError = Get-Content -LiteralPath $stderrPath -Raw -ErrorAction SilentlyContinue
            if ($null -ne $rawError) { $errText = [string]$rawError }
        }
        return [pscustomobject]@{
            ExitCode = $exitCode
            StdErr   = $errText.Trim()
        }
    } finally {
        Remove-Item -LiteralPath $stdoutPath, $stderrPath -Force -ErrorAction SilentlyContinue
    }
}

function Write-RewrittenDump {
    param(
        [Parameter(Mandatory)]$Backup,
        [Parameter(Mandatory)]$ExistingAccounts,
        [Parameter(Mandatory)][string]$CurrentAccount
    )

    $missing = @($Backup.Definers | Where-Object { -not $ExistingAccounts.Contains($_) } | Sort-Object)
    if ($missing.Count -eq 0) { return $null }

    $currentMatch = [regex]::Match($CurrentAccount, '^(?<user>.+)@(?<host>[^@]+)$')
    if (-not $currentMatch.Success) {
        throw "Unexpected CURRENT_USER() value '$CurrentAccount'."
    }
    $currentToken = '`' + $currentMatch.Groups['user'].Value + '`@`' + $currentMatch.Groups['host'].Value + '`'

    $text = [System.IO.File]::ReadAllText($Backup.Path, [System.Text.Encoding]::UTF8)
    foreach ($account in $missing) {
        $accountMatch = [regex]::Match($account, '^(?<user>[^@]+)@(?<host>.+)$')
        if (-not $accountMatch.Success) { continue }
        $missingToken = '`' + $accountMatch.Groups['user'].Value + '`@`' + $accountMatch.Groups['host'].Value + '`'
        $text = $text.Replace("DEFINER=$missingToken", "DEFINER=$currentToken")
        Write-Host "Definer '$account' is missing on the home server; rewriting it to '$CurrentAccount' in a temporary restore copy."
    }

    $tempPath = Join-Path ([System.IO.Path]::GetTempPath()) ("mtm-home-restore-{0}.sql" -f [guid]::NewGuid().ToString('N'))
    [System.IO.File]::WriteAllText($tempPath, $text, [System.Text.UTF8Encoding]::new($false))
    return $tempPath
}

$backupPath = Resolve-BackupFile
$backup = Get-BackupInfo -Path $backupPath
$settings = Get-HomeConnectionSettings
$optionFile = New-MySqlClientOptionFile -Settings $settings
$tempRewrittenDump = $null

try {
    $script:MySqlPath = Get-MySqlTool -Name 'mysql'
    $script:MySqlDumpPath = Get-MySqlTool -Name 'mysqldump'

    $existingSchemas = @(Get-UserSchemas -OptionFile $optionFile)
    $currentAccount = Get-CurrentAccount -OptionFile $optionFile

    Write-Host "Backup file : $($backup.Path)"
    Write-Host "  Databases : $($backup.Databases.Count) -> $($backup.Databases -join ', ')"
    Write-Host "  Objects   : $($backup.Tables) tables, $($backup.Views) views, $($backup.Routines) routines, $($backup.Triggers) triggers"
    Write-Host "  SHA-256   : $($backup.Sha256)"
    Write-Host "Home server : $($settings.Server):$($settings.Port) as $currentAccount"
    if ($existingSchemas.Count -eq 0) {
        Write-Host '  Current schemas : (none)'
    } else {
        Write-Host "  Current schemas : $($existingSchemas.Count) -> $($existingSchemas -join ', ')"
    }
    Write-Host 'These home schemas will be DROPPED and replaced by the backup databases.'

    $targetDescription = "$($settings.Server):$($settings.Port) ($currentAccount)"
    $action = "Drop $($existingSchemas.Count) home schema(s) and restore $($backup.Databases.Count) database(s) from '$($backup.Path)'"
    if (-not $PSCmdlet.ShouldProcess($targetDescription, $action)) {
        return
    }

    if (-not $ApproveWipe) {
        $answer = Read-Host -Prompt 'Type WIPE to confirm dropping the home schemas and restoring the backup'
        if ($answer -cne 'WIPE') {
            throw 'Aborted: confirmation was not given.'
        }
    }

    $existingAccounts = Get-TargetAccountKeys -OptionFile $optionFile
    $preRestoreBackupPath = Backup-HomeSchemas -OptionFile $optionFile -Schemas $existingSchemas
    if ($preRestoreBackupPath) { Write-Host "Pre-restore backup saved: $preRestoreBackupPath" }

    $tempRewrittenDump = Write-RewrittenDump -Backup $backup -ExistingAccounts $existingAccounts -CurrentAccount $currentAccount
    $importPath = if ($tempRewrittenDump) { $tempRewrittenDump } else { $backup.Path }

    try {
        Write-Host "Dropping $($existingSchemas.Count) home schema(s)..."
        Remove-AllUserSchemas -OptionFile $optionFile -Schemas $existingSchemas

        Write-Host "Restoring $($backup.Databases.Count) database(s)..."
        $load = Invoke-SqlFileLoad -OptionFile $optionFile -SqlPath $importPath
        if ($load.ExitCode -ne 0) {
            throw "Restore failed with exit code $($load.ExitCode): $($load.StdErr)"
        }

        $restoredSchemas = @(Get-UserSchemas -OptionFile $optionFile)
        $expected = @($backup.Databases | Sort-Object)
        $actual = @($restoredSchemas | Sort-Object)
        $schemasMatch = ($expected.Count -eq $actual.Count)
        if ($schemasMatch) {
            for ($index = 0; $index -lt $expected.Count; $index++) {
                if ($expected[$index] -cne $actual[$index]) { $schemasMatch = $false; break }
            }
        }
        if (-not $schemasMatch) {
            throw "Verification failed: restored schemas do not match the backup. Expected: $($expected -join ', '). Actual: $($actual -join ', ')."
        }

        $counts = Get-TargetObjectCounts -OptionFile $optionFile
        if ($counts.Tables -ne $backup.Tables -or $counts.Views -ne $backup.Views -or
            $counts.Routines -ne $backup.Routines -or $counts.Triggers -ne $backup.Triggers) {
            throw "Verification failed: object counts differ from the backup. Expected tables=$($backup.Tables) views=$($backup.Views) routines=$($backup.Routines) triggers=$($backup.Triggers); actual tables=$($counts.Tables) views=$($counts.Views) routines=$($counts.Routines) triggers=$($counts.Triggers)."
        }

        Write-Host "Restore complete and verified: $($actual.Count) databases, $($counts.Tables) tables, $($counts.Views) views, $($counts.Routines) routines, $($counts.Triggers) triggers."
    } catch {
        $restoreFailure = $_
        Write-Warning "Restore failed: $($restoreFailure.Exception.Message)"
        $rollbackOk = $false
        if ($preRestoreBackupPath) {
            Write-Warning "Rolling back the home server from '$preRestoreBackupPath'..."
            try {
                $currentSchemas = @(Get-UserSchemas -OptionFile $optionFile)
                Remove-AllUserSchemas -OptionFile $optionFile -Schemas $currentSchemas
                $rollback = Invoke-SqlFileLoad -OptionFile $optionFile -SqlPath $preRestoreBackupPath
                if ($rollback.ExitCode -ne 0) {
                    Write-Warning "Rollback failed with exit code $($rollback.ExitCode): $($rollback.StdErr)"
                } else {
                    $rollbackOk = $true
                    Write-Host 'Rollback complete: the pre-restore home schemas were restored.'
                }
            } catch {
                Write-Warning "Rollback failed: $($_.Exception.Message)"
            }
        } else {
            Write-Warning 'No pre-restore backup was available to roll back from.'
        }

        if ($rollbackOk) {
            throw "Home database restore failed and was rolled back. Original error: $($restoreFailure.Exception.Message)"
        }
        throw $restoreFailure
    }
} finally {
    if ($tempRewrittenDump -and (Test-Path -LiteralPath $tempRewrittenDump)) {
        Remove-Item -LiteralPath $tempRewrittenDump -Force -ErrorAction SilentlyContinue
    }
    Remove-MySqlClientOptionFile -Path $optionFile
}
