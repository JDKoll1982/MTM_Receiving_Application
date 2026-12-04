#Requires -Version 7.0
<#
.SYNOPSIS
    Scaffolds a visual refresh image-prompt document under docs/prompts/.

.DESCRIPTION
    Copies templates/visual-refresh-prompt-doc.md into <Path>/docs/prompts/<page-slug>-visual-refresh-prompt.md
    and fills the metadata placeholders (page name, date, model, aspect ratio, image size, screenshot).

    The prompt body, screen inventory, and risk notes are left as placeholders for the agent to complete.

.PARAMETER Path
    Repository root. Defaults to the current directory.

.PARAMETER PageName
    Human-readable page name, for example 'End of Day Reports'.

.PARAMETER ScreenshotPath
    Path of the screenshot the prompt was written from. Recorded in the document for traceability.

.PARAMETER Model
    Gemini image model id. Defaults to gemini-nano-banana-2.1.

.PARAMETER AspectRatio
    Output aspect ratio. Defaults to 16:9.

.PARAMETER ImageSize
    Output image size (0.5K, 1K, 2K, 4K). Defaults to 2K.

.PARAMETER Force
    Overwrite the document if it already exists.

.EXAMPLE
    pwsh .github/Skills/ui-beautify-prompt/scripts/New-VisualRefreshPromptDoc.ps1 -PageName 'End of Day Reports' -ScreenshotPath 'C:\shots\eod.png'
#>
[CmdletBinding()]
param(
    [Parameter()]
    [string]$Path = '.',

    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$PageName,

    [Parameter()]
    [string]$ScreenshotPath = '',

    [Parameter()]
    [ValidatePattern('^[a-z0-9.\-]+$')]
    [string]$Model = 'gemini-nano-banana-2.1',

    [Parameter()]
    [ValidateSet('1:1', '2:3', '3:2', '3:4', '4:3', '4:5', '5:4', '9:16', '16:9', '21:9', '1:4', '4:1', '1:8', '8:1')]
    [string]$AspectRatio = '16:9',

    [Parameter()]
    [ValidateSet('0.5K', '1K', '2K', '4K')]
    [string]$ImageSize = '2K',

    [Parameter()]
    [switch]$Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path -LiteralPath $Path).Path
Write-Verbose "Repository root: $repositoryRoot"

$templatePath = Join-Path -Path $PSScriptRoot -ChildPath '..\templates\visual-refresh-prompt-doc.md'
$templatePath = (Resolve-Path -LiteralPath $templatePath).Path

if (-not (Test-Path -LiteralPath $templatePath -PathType Leaf)) {
    throw "Template not found: $templatePath"
}

$slug = ($PageName.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
if ([string]::IsNullOrWhiteSpace($slug)) {
    throw "PageName '$PageName' does not produce a usable file name."
}

$targetDirectory = Join-Path -Path $repositoryRoot -ChildPath 'docs\prompts'
$targetPath = Join-Path -Path $targetDirectory -ChildPath "$slug-visual-refresh-prompt.md"

if ((Test-Path -LiteralPath $targetPath) -and -not $Force) {
    throw "Refusing to overwrite existing document: $targetPath. Re-run with -Force to replace it."
}

if (-not (Test-Path -LiteralPath $targetDirectory -PathType Container)) {
    New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
    Write-Verbose "Created directory: $targetDirectory"
}

$content = Get-Content -LiteralPath $templatePath -Raw
$replacements = [ordered]@{
    '[PAGE_NAME]'       = $PageName
    '[DATE]'            = (Get-Date -Format 'yyyy-MM-dd')
    '[MODEL_ID]'        = $Model
    '[ASPECT_RATIO]'    = $AspectRatio
    '[IMAGE_SIZE]'      = $ImageSize
    '[SCREENSHOT_PATH]' = $ScreenshotPath
}

foreach ($token in $replacements.Keys) {
    $content = $content.Replace($token, $replacements[$token])
}

$remaining = [regex]::Matches($content, '\[[A-Z0-9_]+\]') |
    ForEach-Object { $_.Value } |
    Sort-Object -Unique

[System.IO.File]::WriteAllText($targetPath, $content, [System.Text.UTF8Encoding]::new($false))
Write-Verbose "Wrote document: $targetPath"

if ($remaining.Count -gt 0) {
    Write-Warning "Placeholders still to complete: $($remaining -join ', ')"
}

Write-Output $targetPath
