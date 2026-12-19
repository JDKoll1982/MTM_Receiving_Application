[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$skillRoot = Split-Path -Parent $PSScriptRoot
$required = @(
    'SKILL.md',
    'references/source-audit.md',
    'references/waitlist-shape-catalog.md',
    'references/receiving-operation-inventory.md',
    'references/database-change-rules.md',
    'references/cache-fallback-contract.md',
    'templates/architecture-map.template.md',
    'templates/database-object-inventory.template.md',
    'templates/change-plan.template.md',
    'scripts/Get-MtmRepoInventory.ps1',
    'scripts/Get-MtmReceivingVisualOperationInventory.ps1',
    'scripts/Test-WaitlistVisualMirrorCompleteness.ps1',
    'scripts/Compare-MtmDatabaseObjects.ps1'
)
foreach ($relative in $required) {
    $path = Join-Path $skillRoot $relative
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing required skill file: $relative" }
}
$skill = Get-Content -Raw (Join-Path $skillRoot 'SKILL.md')
foreach ($phrase in @(
    '024-database-full-snapshot-clone',
    'VisualReadFallback.cs',
    'mtm_mock',
    'GetSameDayReceivingQuantityAsync',
    'VisualQueryFixtures',
    'askUser',
    'ApplicationIntent=ReadOnly'
)) {
    if ($skill -notmatch [regex]::Escape($phrase)) { throw "SKILL.md missing required instruction: $phrase" }
}
Write-Host "Skill package structural checks passed."
