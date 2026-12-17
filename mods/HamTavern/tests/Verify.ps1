# Exercise production order logic without installing the game or opening a save.
$ErrorActionPreference = 'Stop'
Add-Type -Path @("$PSScriptRoot/../src/Tavern.cs", "$PSScriptRoot/Cases.cs")
[HamTavern.Cases]::Run()
