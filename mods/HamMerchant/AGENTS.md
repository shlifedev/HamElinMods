# Ham Merchant instructions

Read the repository instructions in the root `AGENTS.md` first.
This mod has no Workshop item.

## Boundaries

- `src/Trade.cs` observes the active merchant chest in a trade window.
  Never scan zone merchants, generate a chest or call a restock method.
  Check the price call against `mods/HamElinKit/src/WinTrade.cs` after a game update.
- `src/Notebook.cs` holds visit data only.
  Keep files separate by save ID and cloud status.
  Preserve unreadable notebooks.
- `src/Plugin.cs` installs the Esc menu entry through `HamHooks.Patch` and watches for shop visits.
- `src/NotebookWindow.cs` uses the game's layer and HamOptionsUi to browse the local file.
  Keep it read-only and label prices as observations from the last visit.
- Translate every Korean string into all catalogs under `src/i18n/`.

## Checks

Run from the repository root.

```powershell
pwsh mods/HamMerchant/tests/CheckNotebook.ps1
pwsh scripts/CiCheck.ps1 -Mod HamMerchant
pwsh scripts/Build.ps1 -Mod HamMerchant
pwsh scripts/ApiCheck.ps1 -Mod HamMerchant
```

In an isolated player, enter a town and open the notebook before visiting a shop.
Open a trade, buy the last item of one stack and close the trade.
Visit a second merchant and travel to another zone.
Search for an item sold at one of the two stores and compare the currencies, remaining quantities and visit times.
Check an empty shop, long names, scrolling and closing with Esc.
Select an existing query and replace it with Korean, Japanese or Chinese text.
Repeat in the middle of a query and check the caret and the suffix.
Switch away with Alt+Tab and return while the field is focused.
Verify that composition resumes and that leaving or closing the field releases input.
Change slots and verify that the notebook does not carry over.
