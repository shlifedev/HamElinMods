# Run in a fresh PowerShell 7 process. No Elin installation or real save is used.
$ErrorActionPreference = 'Stop'
$refs = @((Get-ChildItem "$PSHOME/ref/*.dll").FullName) + [Newtonsoft.Json.JsonConvert].Assembly.Location
# PowerShell ships Newtonsoft.Json targeting an earlier System.Runtime than its host.
Add-Type -CompilerOptions '/nowarn:1701' -ReferencedAssemblies $refs -Path @(
    "$PSScriptRoot/../src/Notebook.cs"
    "$PSScriptRoot/../src/Trade.cs"
    "$PSScriptRoot/NotebookChecks.cs"
    "$PSScriptRoot/../src/NotebookSearch.cs"
    "$PSScriptRoot/SearchChecks.cs"
)
$dir = Join-Path ([IO.Path]::GetTempPath()) ("HamMerchant-" + [guid]::NewGuid().ToString('N'))
try {
    Write-Output "$([NotebookChecks]::Run($dir)) merchant checks passed."
    Write-Output "$([SearchChecks]::Run()) notebook search checks passed."
} finally {
    if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
}
