# Ham Wanted

- Keep item rules and hand-ins in `src/Board.cs`, native dialogs and translations in `src/Plugin.cs`.
- Use `HamHooks.Patch` for the menu and keep `touchpoints.json` current.
- The names of the `Need` values form part of the `ham_wanted_` save keys. Keep these names stable.
- Consume only from the confirmed stack after checking the current player, date, board, item protections, quantity and reward again.
- Run `pwsh mods/HamWanted/tests/Verify.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamWanted`.
- On a save copy, check the inventory and orens before and after a canceled delivery, a partial stack, a last stack and the third bounty. Reload the save, then change the date and verify the counters.
