# Run the actual menu plugin and laws against an in-memory clock, character and hook registrar.
$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot/../src/Laws.cs", "$PSScriptRoot/../src/Plugin.cs", "$PSScriptRoot/Timing.cs"
[Timing]::Run()
'PASS Ham Chaos timing'
