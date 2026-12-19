[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RepositoryRoot,
    [Parameter(Mandatory = $true)]
    [string] $OutputCsv
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$servicePath = Join-Path $root 'Module_Core/Services/Database/Service_InforVisualConnect.cs'
$daoPath = Join-Path $root 'Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs'
$receiverDaoPath = Join-Path $root 'Module_Core/Data/InforVisual/Dao_InforVisualReceiver.cs'

foreach ($path in @($servicePath, $daoPath)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required source file not found: $path" }
}

function Get-MethodBlocks {
    param([string] $Path)
    $lines = Get-Content -LiteralPath $Path
    $starts = @()
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^\s*public\s+(async\s+)?Task') { $starts += $i }
    }
    for ($n = 0; $n -lt $starts.Count; $n++) {
        $start = $starts[$n]
        $end = if ($n + 1 -lt $starts.Count) { $starts[$n + 1] } else { $lines.Count }
        $block = @($lines[$start..($end - 1)])
        $blockText = $block -join [Environment]::NewLine
        $nameMatch = [regex]::Match($blockText, '\b(?<name>[A-Za-z_]\w*Async)\s*\(')
        if (-not $nameMatch.Success) { continue }
        $queryNames = @(
            [regex]::Matches($blockText, 'LoadAndPrepareQuery\(\s*(?:"(?<q>[^"]+)"|[\r\n\s]*"(?<q2>[^"]+)")') |
            ForEach-Object {
                if ($_.Groups['q'].Success) { $_.Groups['q'].Value } else { $_.Groups['q2'].Value }
            }
        )
        # Also capture dynamically selected spec-search script families and other SQL file literals.
        $sqlNames = @([regex]::Matches($blockText, '"(?<q>\d{2}_[A-Za-z0-9_]+\.sql)"') | ForEach-Object { $_.Groups['q'].Value })
        [pscustomobject]@{
            Line = $start + 1
            Method = $nameMatch.Groups['name'].Value
            UsesJsonMockMode = [bool]($blockText -match 'if\s*\(UseMockData\)'),
            DaoCalls = (([regex]::Matches($blockText, '(?:_dao|_receiverDao)\.(?<call>\w+Async)') | ForEach-Object { $_.Groups['call'].Value } | Select-Object -Unique) -join ';')
            SqlFiles = ((@($queryNames) + @($sqlNames) | Where-Object { $_ } | Select-Object -Unique) -join ';')
        }
    }
}

$rows = Get-MethodBlocks -Path $servicePath
$daoRows = @()
$daoRows += Get-MethodBlocks -Path $daoPath
if (Test-Path -LiteralPath $receiverDaoPath) { $daoRows += Get-MethodBlocks -Path $receiverDaoPath }

$daoByName = @{}
foreach ($row in $daoRows) { $daoByName[$row.Method] = $row.SqlFiles }

$combined = foreach ($row in $rows) {
    $daoMethod = $row.DaoCalls.Split(';') | Where-Object { $_ } | Select-Object -First 1
    $sql = $row.SqlFiles
    if (-not $sql -and $daoMethod -and $daoByName.ContainsKey($daoMethod)) { $sql = $daoByName[$daoMethod] }
    [pscustomobject]@{
        ServiceMethod = $row.Method
        ServiceLine = $row.Line
        HasJsonMockModeBranch = $row.UsesJsonMockMode
        DAOCall = $row.DaoCalls
        SqlFiles = $sql
        Classification = if ($row.Method -eq 'TestConnectionAsync') { 'probe-not-cache-shape' } else { 'requires-review' }
    }
}
$combined | Export-Csv -NoTypeInformation -Encoding UTF8 -Path $OutputCsv
$combined | Format-Table -AutoSize
Write-Host "Inventory written to: $OutputCsv"
