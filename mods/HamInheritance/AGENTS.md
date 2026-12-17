# Ham Inheritance

- Use `HamHooks.Patch` for the Esc menu and guard game events with `HamLog.Guard`.
- Keep one parcel per local data folder under `CorePath.RootData/HamInheritance`.
- Reserve before touching the bag. Seal a transfer only after a matching saved receipt.
- Accept only ordinary logs and ingots whose native stacking rules and generated properties match.
- Never write a save file or store game objects. A native dialog flag is the receipt.
- Run `pwsh mods/HamInheritance/tests/Check.ps1` plus the root checks.
- On isolated save copies, test cancellation, a failed save, the next new character, a full bag, a merged stack, repeated claims and loading without the mod.
