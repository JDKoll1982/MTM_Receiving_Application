<#
.SYNOPSIS
    Reports the health of the MTM Receiving Application developer toolchain.

.DESCRIPTION
    Checks the required and optional command line tools, the .NET SDK, the VS Code extensions, the
    workspace MCP configuration, the Serena HTTP server, and the repository's build configuration.
    Prints one line per check and returns a non-zero exit code when a required check fails.

    The script never installs or updates anything. Use -Build to also run the solution build and the
    test project build, which takes about two minutes.

.PARAMETER Build
    Also builds the solution and the test project to prove the toolchain can compile the repository.

.PARAMETER Quiet
    Only prints failures, warnings and the summary.

.EXAMPLE
    pwsh -NoProfile -File tools/development/Test-DeveloperToolchain.ps1

.EXAMPLE
    pwsh -NoProfile -File tools/development/Test-DeveloperToolchain.ps1 -Build
#>
[CmdletBinding()]
param(
    [switch] $Build,
    [switch] $Quiet
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$script:results = [System.Collections.Generic.List[object]]::new()

function Add-Result {
    param(
        [Parameter(Mandatory)] [string] $Check,
        [Parameter(Mandatory)] [ValidateSet('Pass', 'Warn', 'Fail', 'Skip')] [string] $Status,
        [string] $Detail = '',
        [switch] $Required
    )

    $script:results.Add([pscustomobject]@{
            Check    = $Check
            Status   = $Status
            Required = [bool]$Required
            Detail   = $Detail
        })
}

function Test-CommandVersion {
    param(
        [Parameter(Mandatory)] [string] $Name,
        [string] $VersionArgs = '--version',
        [switch] $Required
    )

    $command = Get-Command $Name -ErrorAction SilentlyContinue
    $exePath = if ($command) { $command.Source } else { $null }

    if (-not $exePath) {
        # A tool installed after this shell started is on the persisted user PATH but not on $env:Path.
        foreach ($directory in (([Environment]::GetEnvironmentVariable('Path', 'User') -split ';') | Where-Object { $_ })) {
            $candidate = Join-Path $directory "$Name.exe"
            if (Test-Path $candidate) { $exePath = $candidate; break }
        }
    }

    if (-not $exePath) {
        Add-Result -Check $Name -Status ($Required ? 'Fail' : 'Warn') -Detail 'not found on PATH' -Required:$Required
        return
    }

    $version = ''
    try {
        $version = (& $exePath $VersionArgs 2>&1 | Select-Object -First 1) -join ''
    } catch {
        $version = 'version query failed'
    }
    Add-Result -Check $Name -Status 'Pass' -Detail ($version.Trim()) -Required:$Required
}

Write-Host 'MTM developer toolchain health check' -ForegroundColor Cyan
Write-Host "Repository: $repoRoot"
Write-Host ''

# --- Command line tools -------------------------------------------------------------------------
Test-CommandVersion -Name 'dotnet' -Required
Test-CommandVersion -Name 'git' -Required
Test-CommandVersion -Name 'gh' -VersionArgs '--version'
Test-CommandVersion -Name 'node' -Required
Test-CommandVersion -Name 'npm' -Required
Test-CommandVersion -Name 'uv' -Required
Test-CommandVersion -Name 'trivy'
Test-CommandVersion -Name 'semgrep'
Test-CommandVersion -Name 'serena'

$codeCommand = Get-Command 'code' -ErrorAction SilentlyContinue
if ($codeCommand) {
    $codeVersion = (& $codeCommand.Source --version 2>&1 | Select-Object -First 1)
    Add-Result -Check 'code' -Status 'Pass' -Detail $codeVersion -Required
} else {
    Add-Result -Check 'code' -Status 'Fail' -Detail 'VS Code CLI not found on PATH' -Required
}

# --- .NET SDK -----------------------------------------------------------------------------------
try {
    $sdks = & dotnet --list-sdks 2>&1
    $sdk10 = $sdks | Where-Object { $_ -match '^10\.' }
    if ($sdk10) {
        Add-Result -Check '.NET SDK 10' -Status 'Pass' -Detail ($sdk10 -join '; ') -Required
    } else {
        Add-Result -Check '.NET SDK 10' -Status 'Fail' -Detail "no 10.x SDK. Installed: $($sdks -join '; ')" -Required
    }
} catch {
    Add-Result -Check '.NET SDK 10' -Status 'Fail' -Detail $_.Exception.Message -Required
}

# --- VS Code extensions -------------------------------------------------------------------------
$requiredExtensions = @(
    'ms-dotnettools.csdevkit',
    'ms-dotnettools.csharp',
    'ms-dotnettools.msbuild-binlog-analyzer',
    'cweijan.vscode-mysql-client2',
    'mtm-local.csharp-xaml-graph'
)

if ($codeCommand) {
    $installed = & $codeCommand.Source --list-extensions 2>&1
    foreach ($extension in $requiredExtensions) {
        if ($installed -contains $extension) {
            Add-Result -Check "extension $extension" -Status 'Pass' -Required
        } else {
            Add-Result -Check "extension $extension" -Status 'Fail' -Detail 'not installed' -Required
        }
    }

    foreach ($optional in 'semgrep.semgrep', 'sonarsource.sonarlint-vscode') {
        if ($installed -contains $optional) {
            Add-Result -Check "extension $optional" -Status 'Pass'
        } else {
            Add-Result -Check "extension $optional" -Status 'Warn' -Detail 'not installed'
        }
    }
}

# --- MCP configuration --------------------------------------------------------------------------
$mcpPath = Join-Path $repoRoot '.mcp.json'
$expectedServers = 'oraios/serena', 'microsoft-learn', 'context7', 'winapp'
if (Test-Path $mcpPath) {
    try {
        $registered = (Get-Content $mcpPath -Raw | ConvertFrom-Json).mcpServers.PSObject.Properties.Name
        $missing = $expectedServers | Where-Object { $registered -notcontains $_ }
        if ($missing) {
            Add-Result -Check '.mcp.json servers' -Status 'Warn' -Detail "missing: $($missing -join ', ')"
        } else {
            Add-Result -Check '.mcp.json servers' -Status 'Pass' -Detail ($registered -join ', ')
        }

        if ($registered -match 'binlog') {
            Add-Result -Check 'duplicate binlog MCP' -Status 'Warn' -Detail 'the extension already manages it'
        }
    } catch {
        Add-Result -Check '.mcp.json servers' -Status 'Fail' -Detail $_.Exception.Message -Required
    }
} else {
    Add-Result -Check '.mcp.json servers' -Status 'Fail' -Detail 'file missing' -Required
}

$vscodeMcpPath = Join-Path $repoRoot '.vscode/mcp.json'
if (Test-Path $vscodeMcpPath) {
    try {
        $servers = (Get-Content $vscodeMcpPath -Raw | ConvertFrom-Json).servers
        $count = @($servers.PSObject.Properties).Count
        if ($count -eq 0) {
            Add-Result -Check '.vscode/mcp.json empty' -Status 'Pass'
        } else {
            Add-Result -Check '.vscode/mcp.json empty' -Status 'Warn' -Detail "$count duplicate registration(s)"
        }
    } catch {
        Add-Result -Check '.vscode/mcp.json empty' -Status 'Warn' -Detail $_.Exception.Message
    }
}

# --- Serena server ------------------------------------------------------------------------------
try {
    $listening = Get-NetTCPConnection -LocalPort 24300 -State Listen -ErrorAction Stop
    Add-Result -Check 'Serena MCP port 24300' -Status 'Pass' -Detail "pid $($listening[0].OwningProcess)"
} catch {
    Add-Result -Check 'Serena MCP port 24300' -Status 'Warn' -Detail 'not listening; run the Serena start task'
}

# --- Repository configuration -------------------------------------------------------------------
if (Test-Path (Join-Path $repoRoot 'global.json')) {
    Add-Result -Check 'no global.json' -Status 'Warn' -Detail 'SDK pinning was introduced'
} else {
    Add-Result -Check 'no global.json' -Status 'Pass'
}

$propsPath = Join-Path $repoRoot 'Directory.Build.props'
if (Test-Path $propsPath) {
    $props = Get-Content $propsPath -Raw
    $hasSdkPin = $props -match '<WindowsSdkPackageVersion>'
    $auditCount = ([regex]::Matches($props, '<NuGetAuditSuppress')).Count
    $status = $hasSdkPin ? 'Pass' : 'Warn'
    Add-Result -Check 'Directory.Build.props' -Status $status -Detail "WindowsSdkPackageVersion=$hasSdkPin, NuGetAuditSuppress=$auditCount"
} else {
    Add-Result -Check 'Directory.Build.props' -Status 'Fail' -Detail 'file missing' -Required
}

$solutionPath = Join-Path $repoRoot 'MTM_Receiving_Application.slnx'
if (Test-Path $solutionPath) {
    $solutionText = Get-Content $solutionPath -Raw
    if ($solutionText -match 'MTM_Receiving_Application\.Tests') {
        Add-Result -Check 'test project outside solution' -Status 'Warn' -Detail 'solution now builds tests; update the guidance'
    } else {
        Add-Result -Check 'test project outside solution' -Status 'Pass'
    }
}

# --- Optional builds ----------------------------------------------------------------------------
if ($Build) {
    Push-Location $repoRoot
    try {
        & dotnet build MTM_Receiving_Application.slnx --nologo -v:minimal | Out-Null
        Add-Result -Check 'solution build' -Status ($LASTEXITCODE -eq 0 ? 'Pass' : 'Fail') -Required

        & dotnet build 'MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj' --nologo -v:minimal | Out-Null
        Add-Result -Check 'test project build' -Status ($LASTEXITCODE -eq 0 ? 'Pass' : 'Fail') -Required
    } finally {
        Pop-Location
    }
} else {
    Add-Result -Check 'solution build' -Status 'Skip' -Detail 'use -Build to run'
}

# --- Report -------------------------------------------------------------------------------------
$colourFor = @{ Pass = 'Green'; Warn = 'Yellow'; Fail = 'Red'; Skip = 'DarkGray' }
foreach ($result in $script:results) {
    if ($Quiet -and $result.Status -in 'Pass', 'Skip') { continue }
    $detail = if ($result.Detail) { "  $($result.Detail)" } else { '' }
    Write-Host ("[{0}] {1,-42}{2}" -f $result.Status.ToUpperInvariant(), $result.Check, $detail) -ForegroundColor $colourFor[$result.Status]
}

$failures = @($script:results | Where-Object { $_.Status -eq 'Fail' })
$warnings = @($script:results | Where-Object { $_.Status -eq 'Warn' })
$passed = @($script:results | Where-Object { $_.Status -eq 'Pass' })
Write-Host ''
Write-Host ("Summary: {0} passed, {1} warned, {2} failed" -f $passed.Count, $warnings.Count, $failures.Count)

if ($failures.Count -gt 0) { exit 1 }
exit 0
