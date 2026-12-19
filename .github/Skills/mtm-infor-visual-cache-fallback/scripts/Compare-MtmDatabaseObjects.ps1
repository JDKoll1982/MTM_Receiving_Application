[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]] $RepositoryPaths,
    [Parameter(Mandatory = $true)]
    [string] $OutputCsv
)

$ErrorActionPreference = 'Stop'
$rows = foreach ($repoInput in $RepositoryPaths) {
    $repo = (Resolve-Path -LiteralPath $repoInput).Path
    Get-ChildItem -LiteralPath $repo -Recurse -File -Filter '*.sql' |
        Where-Object { $_.FullName -notmatch '[\\/](\.git|bin|obj|packages)[\\/]' } |
        ForEach-Object {
            $file = $_
            $content = Get-Content -LiteralPath $file.FullName -Raw
            $objects = @(
                @{ Type='TABLE'; Pattern='(?im)\bCREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?[`"]?([A-Za-z0-9_]+)' },
                @{ Type='PROCEDURE'; Pattern='(?im)\bCREATE\s+(?:DEFINER\s*=\s*[^ ]+\s+)?PROCEDURE\s+[`"]?([A-Za-z0-9_]+)' },
                @{ Type='FUNCTION'; Pattern='(?im)\bCREATE\s+(?:DEFINER\s*=\s*[^ ]+\s+)?FUNCTION\s+[`"]?([A-Za-z0-9_]+)' },
                @{ Type='VIEW'; Pattern='(?im)\bCREATE\s+(?:OR\s+REPLACE\s+)?(?:ALGORITHM\s*=\s*\w+\s+)?(?:DEFINER\s*=\s*[^ ]+\s+)?VIEW\s+[`"]?([A-Za-z0-9_]+)' },
                @{ Type='TRIGGER'; Pattern='(?im)\bCREATE\s+(?:DEFINER\s*=\s*[^ ]+\s+)?TRIGGER\s+[`"]?([A-Za-z0-9_]+)' }
            )
            foreach ($obj in $objects) {
                foreach ($m in [regex]::Matches($content, $obj.Pattern)) {
                    [pscustomobject]@{
                        Repository = Split-Path $repo -Leaf
                        ObjectType = $obj.Type
                        ObjectName = $m.Groups[1].Value
                        RelativePath = $file.FullName.Substring($repo.Length).TrimStart('\','/')
                        FileHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
                    }
                }
            }
        }
}
$rows | Sort-Object ObjectType,ObjectName,Repository | Export-Csv -NoTypeInformation -Encoding UTF8 -Path $OutputCsv
Write-Host "SQL object inventory written to: $OutputCsv"
Write-Host "Note: lexical inventory only. Inspect complete definitions and dependencies before changing anything."
