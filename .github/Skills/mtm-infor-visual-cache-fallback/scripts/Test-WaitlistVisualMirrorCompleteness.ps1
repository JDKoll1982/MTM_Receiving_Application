[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $RepositoryRoot,
    [switch] $StrictDescriptions
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$catalogPath = Join-Path $root 'MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs'
$registrationPath = Join-Path $root 'MTM_Waitlist.Mock/DependencyInjection/MockServiceRegistrationExtensions.cs'
$freshnessPath = Join-Path $root 'Database/Mock/StoredProcedures/sp_visual_read_shape_freshness_get/create.sql'
$allTablesPath = Join-Path $root 'Database/Mock/AllTables.sql'
$allSpsPath = Join-Path $root 'Database/Mock/AllSPs.sql'
$descriptionPath = Join-Path $root 'Database/Mock/Bootstrap/update_table_descriptions.sql'

foreach ($path in @($catalogPath, $registrationPath, $freshnessPath, $allTablesPath, $allSpsPath)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required file not found: $path" }
}

$catalog = Get-Content -LiteralPath $catalogPath -Raw
$registration = Get-Content -LiteralPath $registrationPath -Raw
$freshness = Get-Content -LiteralPath $freshnessPath -Raw
$allTables = Get-Content -LiteralPath $allTablesPath -Raw
$allSps = Get-Content -LiteralPath $allSpsPath -Raw
$descriptions = if (Test-Path -LiteralPath $descriptionPath) { Get-Content -LiteralPath $descriptionPath -Raw } else { '' }

$shapeMatches = [regex]::Matches($catalog, 'new\s+VisualReadShape\s*\{(?<body>[\s\S]*?)\}')
if ($shapeMatches.Count -eq 0) { throw 'No VisualReadShape entries were parsed from the catalog.' }

$issues = [System.Collections.Generic.List[string]]::new()
$seenKeys = @{}
$rows = [System.Collections.Generic.List[object]]::new()

foreach ($match in $shapeMatches) {
    $body = $match.Groups['body'].Value
    $keyMatch = [regex]::Match($body, 'Key\s*=\s*"(?<v>[a-z0-9_]+)"')
    if (-not $keyMatch.Success) { continue }
    $key = $keyMatch.Groups['v'].Value
    if ($seenKeys.ContainsKey($key)) { $issues.Add("Duplicate catalog key: $key") }
    $seenKeys[$key] = $true

    $sourceMatch = [regex]::Match($body, 'SourceScriptRelativePath\s*=\s*"(?<v>[^"]+)"')
    $populationMatch = [regex]::Match($body, 'PopulationScriptRelativePath\s*=\s*"(?<v>[^"]+)"')
    if (-not $sourceMatch.Success) { $issues.Add("$key has no SourceScriptRelativePath.") }
    if (-not $populationMatch.Success) { $issues.Add("$key has no PopulationScriptRelativePath.") }

    $mirror = "visual_${key}_result"
    $stage = "${mirror}_stage"
    $get = "sp_visual_${key}_get"
    $refresh = "sp_visual_${key}_refresh"

    $required = @(
        "Database/Mock/Tables/$mirror/create.sql",
        "Database/Mock/Tables/$mirror/rollback.sql",
        "Database/Mock/Tables/$stage/create.sql",
        "Database/Mock/Tables/$stage/rollback.sql",
        "Database/Mock/StoredProcedures/$get/create.sql",
        "Database/Mock/StoredProcedures/$get/rollback.sql",
        "Database/Mock/StoredProcedures/$refresh/create.sql",
        "Database/Mock/StoredProcedures/$refresh/rollback.sql"
    )
    if ($sourceMatch.Success) { $required += $sourceMatch.Groups['v'].Value }
    if ($populationMatch.Success) { $required += $populationMatch.Groups['v'].Value }

    foreach ($relative in $required) {
        $path = Join-Path $root ($relative.Replace('/', [IO.Path]::DirectorySeparatorChar))
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            $issues.Add("$key missing artifact: $relative")
        }
    }

    if ($allTables -notmatch [regex]::Escape($mirror)) { $issues.Add("$key mirror table missing from Database/Mock/AllTables.sql: $mirror") }
    if ($allTables -notmatch [regex]::Escape($stage)) { $issues.Add("$key stage table missing from Database/Mock/AllTables.sql: $stage") }
    if ($allSps -notmatch [regex]::Escape($get)) { $issues.Add("$key get procedure missing from Database/Mock/AllSPs.sql: $get") }
    if ($allSps -notmatch [regex]::Escape($refresh)) { $issues.Add("$key refresh procedure missing from Database/Mock/AllSPs.sql: $refresh") }

    $freshnessCount = [regex]::Matches($freshness, "'$([regex]::Escape($key))'\s+AS\s+shape_key").Count
    if ($freshnessCount -ne 1) { $issues.Add("$key freshness branch count is $freshnessCount; expected exactly 1.") }

    $descriptionStatus = if ($descriptions -match [regex]::Escape($mirror) -and $descriptions -match [regex]::Escape($stage)) { 'present' } else { 'not-verified' }
    if ($StrictDescriptions -and $descriptionStatus -ne 'present') { $issues.Add("$key table descriptions were not found for mirror/stage tables.") }

    $rows.Add([pscustomobject]@{
        ShapeKey = $key
        MirrorTable = $mirror
        StageTable = $stage
        GetProcedure = $get
        RefreshProcedure = $refresh
        SourceScript = if ($sourceMatch.Success) { $sourceMatch.Groups['v'].Value } else { '' }
        PopulationScript = if ($populationMatch.Success) { $populationMatch.Groups['v'].Value } else { '' }
        DescriptionStatus = $descriptionStatus
    })
}

$registrationCount = [regex]::Matches($registration, 'IVisualReadFallback<Visual').Count
if ($registrationCount -ne $shapeMatches.Count) {
    $issues.Add("Fallback DI registrations found: $registrationCount; catalog shape entries: $($shapeMatches.Count).")
}

$rows | Format-Table -AutoSize
Write-Host "Catalog shapes: $($shapeMatches.Count)"
Write-Host "Mirror/stage tables expected: $($shapeMatches.Count * 2)"
Write-Host "Per-shape get/refresh procedures expected: $($shapeMatches.Count * 2)"
if ($issues.Count -gt 0) {
    Write-Host "`nCompleteness issues:" -ForegroundColor Red
    $issues | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    throw "Mirror completeness failed with $($issues.Count) issue(s)."
}
Write-Host 'Mirror shape completeness checks passed.'
