# Ham Reverse Dungeon instructions

- Keep `src/Dungeon.cs` independent of Unity and Elin.
  Version the code format if the rules, board dimensions, symbols or route encoding change.
  Never accept an imported layout until its proof has played to the exit.
- `src/DungeonWindow.cs` owns editing and playing inside an Elin layer.
  Only edits to the player's own design may write to the plugin config.
  Pasting a challenge must leave that design intact.
- Run `pwsh mods/HamReverseDungeon/tests/Play.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamReverseDungeon -StrictGenerated`.
- On an isolated game copy, check board clicks, button visibility, Esc, the clipboard exchange, an invalid paste and the saved design after a restart.
