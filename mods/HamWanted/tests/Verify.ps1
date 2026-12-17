# Run real board logic against disposable game doubles.
$ErrorActionPreference = 'Stop'
Add-Type -Path @("$PSScriptRoot/../src/Board.cs", "$PSScriptRoot/Cases.cs")
[HamWanted.Cases]::Run()
