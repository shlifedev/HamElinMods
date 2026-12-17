# Ham Echo instructions

Read the root `AGENTS.md` first.
This local mod has no Workshop item.

- Keep `src/Puzzle.cs` independent of Unity and the save. Echoes replay positions from their recorded routes in creation order.
- Preserve room numbers, layouts and move semantics for `HE1` codes. Validate by simulating every move on a separate board before replacing the active one.
- `src/Plugin.cs` uses `HamHooks.Patch` for the system menu. Keep only turn records in the mod config.
- `src/EchoWindow.cs` uses a game layer and buttons. Keep movement turn-based and avoid intercepting world input.
- Run `pwsh mods/HamEcho/tests/Rules.ps1` and `pwsh scripts/CheckLanguages.ps1 -Mod HamEcho` from the repository root.
- In an isolated player, solve the first room as described in the guide. Check code import, closing and reopening the board, then restart the player to check records.
