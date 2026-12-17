# Ham Ruins instructions

Read the root `AGENTS.md` first.
This local mod has no Workshop item.

- Keep game access in `src/Footprint.cs` read-only, within map bounds and limited to seen tiles in the player's base or tent. Never serialize game objects or coordinates.
- `src/Ruin.cs` owns the design, repair and comparison phases. Preserve the HR1 encoding, piece order and damage sequence. The same code must give both players the same puzzle.
- Keep `src/RuinsWindow.cs` on a game layer. `src/Plugin.cs` opens it via the menu target in `touchpoints.json` using `HamHooks.Patch`.
- Run `pwsh mods/HamRuins/tests/Rules.ps1` and `pwsh scripts/CheckLanguages.ps1 -Mod HamRuins` from the repository root.
- In an isolated player, scan near a base boundary and in a tent. Check placement and removal, paste a friend's code, compare after repair and pass the extended plan back. Confirm the live buildings and inventory remain unchanged.
