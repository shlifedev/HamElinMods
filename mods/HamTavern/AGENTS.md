# Ham Tavern

- Keep order rules and item checks in `src/Tavern.cs` and native dialogs in `src/Plugin.cs`.
- Use `HamHooks.Patch` for the system menu. Keep `touchpoints.json` in sync.
- Keep guest IDs stable. Store only integers in the player's `ham_tavern_` dialog flags.
- Recheck the game date, character, order, exact stack and quote at confirmation. Do not take items from inside bags or storage.
- Run `pwsh mods/HamTavern/tests/Verify.ps1` to exercise the order logic with game doubles, then `pwsh scripts/CiCheck.ps1 -Mod HamTavern`.
- On a save copy, check the menu at home and away, cancel and confirm a dish from page two, save and reload, then advance the date. Verify the meal count, orens, visits and critic unlock.
