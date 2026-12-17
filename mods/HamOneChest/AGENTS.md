# Ham One Chest instructions

Apply the root contributor instructions.
This local challenge has no Workshop item.

- Keep the slot and midnight rules in `src/Challenge.cs`, live storage observations in `src/Survey.cs`, and menus and external records in `src/Plugin.cs`.
- Keep the challenge read-only with respect to characters, inventory, chests and saves.
- Patch through `HamHooks.Patch` and list every target in `touchpoints.json`.
- Run `pwsh mods/HamOneChest/tests/Rules.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamOneChest -StrictGenerated` before the build and API checks.
- In an isolated player, check an ordinary chest beside a locked one, a second container in a tent, loose and nested stacks, dragging, an equipped item, party cargo, a day change, and a reload away from home.
