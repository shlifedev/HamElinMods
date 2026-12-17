# No game or save required. Run in a fresh PowerShell 7 process.
$ErrorActionPreference = 'Stop'
Add-Type -Path @(
    "$PSScriptRoot/IngredientPlanChecks.cs"
    "$PSScriptRoot/../src/IngredientPlan.cs"
    "$PSScriptRoot/../src/Stamina.cs"
)
Write-Output "$([IngredientPlanChecks]::Run()) ingredient checks passed."
