param([string]$Mod = 'HamElinKit')
# Korean literals are also used by old scenario files. Verify their translations at build time.
# Check C# syntax during the same parse, including mods with no translation catalog.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Common.ps1"
$config = Get-ModConfig $Mod
$i18n = Join-Path $config.Root 'src/i18n'
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.CSharp.dll')
$sources = @(Get-ChildItem -LiteralPath (Join-Path $config.Root 'src') -Filter *.cs -File -Recurse)
foreach ($folder in $config.Shared) { $sources += @(Get-ChildItem -LiteralPath (Join-Path (Get-RepoRoot) "shared/$folder") -Filter *.cs -File -Recurse) }
$keys = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($file in $sources) {
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName))
    foreach ($diagnostic in $tree.GetDiagnostics()) {
        if ($diagnostic.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Error) {
            throw "$($file.FullName)$diagnostic"
        }
    }
    foreach ($token in $tree.GetRoot().DescendantTokens()) {
        if ($token.RawKind -eq [int][Microsoft.CodeAnalysis.CSharp.SyntaxKind]::StringLiteralToken -and $token.ValueText -match '[가-힣]') {
            [void]$keys.Add($token.ValueText)
        }
    }
}
$englishPath = Join-Path $i18n 'EN.json'
if (!(Test-Path -LiteralPath $englishPath -PathType Leaf)) {
    if ($keys.Count -or (Test-Path -Path (Join-Path $i18n '*.json') -PathType Leaf)) { throw "Missing translation catalog: $englishPath" }
    Write-Output "$($config.Name) · no translation catalog"
    return
}
$english = Get-Content -Raw -LiteralPath $englishPath | ConvertFrom-Json -AsHashtable
foreach ($key in $keys) { if (!$english.ContainsKey($key)) { throw "Missing EN translation: $key" } }
$catalogs = @(Get-ChildItem -LiteralPath $i18n -Filter *.json -File)
foreach ($catalog in $catalogs) {
    $code = $catalog.BaseName
    $table = Get-Content -Raw -LiteralPath $catalog.FullName | ConvertFrom-Json -AsHashtable
    if ($table.Count -ne $english.Count) { throw "Wrong catalog size: $code" }
    foreach ($key in $english.Keys) {
        $target = $table[$key]
        if ([string]::IsNullOrWhiteSpace($target)) { throw "Missing translation ($code): $key" }
        if ($key.Contains('{')) {
            $sourceArgs = [regex]::Matches($key, '\{\d+[^}]*\}').Value | Sort-Object
            $targetArgs = [regex]::Matches($target, '\{\d+[^}]*\}').Value | Sort-Object
            if (($sourceArgs -join '|') -cne ($targetArgs -join '|')) { throw "Changed placeholders ($code): $key" }
        }
    }
}
# Korean is the source language and has no catalog file.
Write-Output "$($config.Name) · $($catalogs.Count + 1) locales · $($english.Count) catalog entries"
