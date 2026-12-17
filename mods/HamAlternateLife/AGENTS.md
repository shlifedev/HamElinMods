# Ham Alternate Life instructions

- Read the root contributor instructions first.
- Read live values only.
  The player owns every checkpoint copy, save and load.
- Keep completed comparisons in this mod's own data directory, separated by slot ID and cloud flag.
  Keep active run state in memory and require the same observed checkpoint after a reload.
- Run `pwsh mods/HamAlternateLife/tests/Run.ps1` and the root checks.
- Use isolated save copies to try both choices, a different checkpoint, a cancelled rename and both reset buttons.
  Check that the first result survives the manual reload and the game save remains untouched by this mod.
