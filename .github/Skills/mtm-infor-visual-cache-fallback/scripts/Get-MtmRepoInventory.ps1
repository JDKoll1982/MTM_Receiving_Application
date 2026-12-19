[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]] $RepositoryPaths,
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

$extensions = @(
    '.sln', '.slnx', '.csproj', '.vbproj', '.fsproj', '.props', '.targets',
    '.cs', '.vb', '.fs', '.xaml', '.json', '.config', '.xml', '.yml', '.yaml',
    '.sql', '.md', '.ps1', '.sh'
)
$interesting = '(?i)(mock|module_mock|infor|visual|cache|snapshot|fallback|database|stored.?proc|migration|schema)'
$summary = [System.Collections.Generic.List[object]]::new()

foreach ($repoInput in $RepositoryPaths) {
    $repo = (Resolve-Path -LiteralPath $repoInput).Path
    $repoName = Split-Path $repo -Leaf
    $repoOut = Join-Path $OutputDirectory $repoName
    New-Item -ItemType Directory -Force -Path $repoOut | Out-Null

    $gitBranch = ''
    $gitCommit = ''
    $gitStatus = ''
    if (Test-Path (Join-Path $repo '.git')) {
        $gitBranch = (& git -C $repo branch --show-current 2>$null | Out-String).Trim()
        $gitCommit = (& git -C $repo rev-parse HEAD 2>$null | Out-String).Trim()
        $gitStatus = (& git -C $repo status --short 2>$null | Out-String).Trim()
    }

    $allFiles = Get-ChildItem -LiteralPath $repo -Recurse -File -Force |
        Where-Object {
            $_.FullName -notmatch '[\\/](\.git|bin|obj|packages|node_modules|\.vs)[\\/]' -and
            ($extensions -contains $_.Extension.ToLowerInvariant() -or $_.Name -match '(?i)^dockerfile')
        }

    $fileRows = foreach ($f in $allFiles) {
        [pscustomobject]@{
            RelativePath = $f.FullName.Substring($repo.Length).TrimStart('\','/')
            Extension = $f.Extension
            Length = $f.Length
            LastWriteTimeUtc = $f.LastWriteTimeUtc.ToString('o')
            InterestingPath = [bool]($f.FullName -match $interesting)
        }
    }
    $fileRows | Export-Csv -NoTypeInformation -Encoding UTF8 -Path (Join-Path $repoOut 'files.csv')

    $matches = foreach ($f in $allFiles | Where-Object { $_.Length -lt 5MB -and $_.Extension -in @('.cs','.sql','.json','.config','.xml','.md','.ps1','.yml','.yaml','.csproj','.props','.targets') }) {
        Select-String -LiteralPath $f.FullName -Pattern $interesting -List -ErrorAction SilentlyContinue |
            ForEach-Object {
                [pscustomobject]@{
                    RelativePath = $_.Path.Substring($repo.Length).TrimStart('\','/')
                    LineNumber = $_.LineNumber
                    Match = $_.Line.Trim()
                }
            }
    }
    $matches | Export-Csv -NoTypeInformation -Encoding UTF8 -Path (Join-Path $repoOut 'keyword-hits.csv')

    $summary.Add([pscustomobject]@{
        Repository = $repoName
        Path = $repo
        Branch = $gitBranch
        Commit = $gitCommit
        WorkingTreeStatus = $gitStatus
        FileCount = @($allFiles).Count
        KeywordHitCount = @($matches).Count
        Output = $repoOut
    })
}
$summary | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $OutputDirectory 'repository-summary.json')
$summary | Format-Table -AutoSize
Write-Host "Inventory written to: $OutputDirectory"
