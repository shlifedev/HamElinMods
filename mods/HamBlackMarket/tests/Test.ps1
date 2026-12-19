# Compile the shipped plugin with an in-memory menu, wallet and save.
$ErrorActionPreference = 'Stop'
$source = @(Get-ChildItem "$PSScriptRoot/../src/*.cs", "$PSScriptRoot/*.cs")
Add-Type -Path $source.FullName
[Tests]::Run()
"PASS HamBlackMarket"
