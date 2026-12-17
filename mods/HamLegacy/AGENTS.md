# Ham Legacy

- This local mod records one life per save slot and invites past characters into a later settlement.
- Use `HamHooks.Patch` through `Plugin.Awake` for hooks and `HamLog.Guard` for callbacks.
- Keep the archive and the first observed skill values in `CorePath.RootData/HamLegacy`.
- Share only validated `Life` fields, never a path, a game object or a save identifier.
- Rebuild residents with native character and item types. Keep invitation UIDs in native dialog flags.
- Run `pwsh mods/HamLegacy/tests/Check.ps1` and the root build and API checks.
- On isolated copies, check a death, a new world, invite and reload, the story in conversation, a friend's code and loading without the mod.
