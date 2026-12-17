# Ham Exodus instructions

Apply the root contributor instructions.
This local challenge has no Workshop item.

- Keep the calendar, wagon and zone rules in `src/Evacuation.cs`.
- Keep game access, menus and external records in `src/Plugin.cs`.
- Patch through `HamHooks.Patch` and list each target in `touchpoints.json`.
- Never transfer cargo, damage a base or write challenge fields into a save.
- Run `pwsh mods/HamExodus/tests/Rules.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamExodus -StrictGenerated` before the build and API checks.
- In an isolated player, test a direct trip, travel through a tent, a missed deadline, an overloaded party, a return to a closed base, a reload and all three arrivals.
