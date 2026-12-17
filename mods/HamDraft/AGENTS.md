# Ham Draft

Read the repository instructions first.
This is a local gameplay mod without a Workshop item.

- Use `HamHooks.Patch` and `HamLog.Guard` for the system menu and game callbacks.
  Keep `touchpoints.json` aligned with the menu patch.
- Only [the new game event](https://elin-modding-resources.github.io/Elin-Decompiled/classGame.html) can schedule a draw.
  Never treat a missing flag on load as permission to draw.
- Use [Chara.ListAvailabeFeats and Chara.SetFeat](https://elin-modding-resources.github.io/Elin-Decompiled/classChara.html) for availability and grants.
  The spelling of `ListAvailabeFeats` matches Elin.
  Recheck ownership and eligibility after confirmation.
- Keep only the three candidate IDs and the chosen ID in integer dialog flags under `ham.elin.draft.`.
  Preserve the player's existing feats and the normal feat point balance.
- Run `pwsh mods/HamDraft/tests/Offer.ps1` and `pwsh scripts/CiCheck.ps1 -Mod HamDraft` before the game checks in the root instructions.
  The offline test supplies an in-memory catalog and exercises the production offer and grant logic.
- With an isolated new game, let the opening story finish, decline a pick, save, reload and reopen the menu.
  Check that the same three feats appear, one choice grants exactly one level, and no draft appears after choosing or in an unrelated older save.
