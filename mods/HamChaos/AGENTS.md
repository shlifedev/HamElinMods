# Ham Chaos

Read the repository instructions first.
This is a local challenge mod without a Workshop item.

- Keep the seed-to-law order stable and independent of the game's random stream.
  The seed 42 example in `tests/Laws.ps1` protects compatibility between players.
- Store run state only in integer dialog flags with the `ham.elin.chaos.` prefix.
  A positive seed marks an active run, and a negative seed retains a finished score.
- Keep the deck immutable across saves.
  Never change the map, global rules, maximum stats or inventory.
- Register hooks through `HamHooks.Patch` and guard callbacks with `HamLog.Guard`.
  Keep the turn monitor off if either hook fails.
  Settle turns at the prefix of the active world's [GameDate.AdvanceDay](https://elin-modding-resources.github.io/Elin-Decompiled/classGameDate.html).
  Use the completed turn count from [Chara.Tick](https://elin-modding-resources.github.io/Elin-Decompiled/classChara.html) at that boundary.
- Run `pwsh mods/HamChaos/tests/Laws.ps1`, `pwsh mods/HamChaos/tests/Timing.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamChaos`.
  Follow the root build and compatibility checks when Elin is available.
- In the isolated player, decline a start, then start with seed 42 and step on a field.
  Check that the first law drains stamina, the second appears at midnight and a save reload preserves both score and resource costs.
  Retire, start again, and check that death freezes the score.
