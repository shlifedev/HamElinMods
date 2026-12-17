# Ham Merchant

Open a merchant's trade window to record the shop's stock.
You can leave without buying anything.
Walking through town or talking to a merchant without opening the trade window does not reveal any stock.

## Find a shop

1. Open **Esc → Ham → Merchant notebook** on the map.
2. Select a shop on the left to see the last visit time, goods, quantities and unit prices.
3. Type part of an item name to show shops that sold it and the matching goods.
   A town, merchant or shop title also finds that shop and shows its full list.
   You can replace selected text using Korean, Japanese or Chinese input and keep typing after switching back to the game.
4. Close the notebook with **×**, Esc or a right-click.

Most recent visits come first.
The list uses the names and currency you saw at the time.
A dash means that a positive price was unavailable.
An empty shop stays in the list and replaces its previous stock.

## What updates the notebook

The notebook records a shop when its trading inventory opens and updates when the stacks or counts change while you trade.
It reads the merchant's existing sales chest.
Shops that use a different inventory have no entry.
Reopen the trade window to refresh a price that changed without a stock change.
The notebook never checks distant shops, restocks them or makes purchases.

## Local data and removal

The notebook keeps one local JSON file per save slot under `HamMerchant` in Elin's user data folder.
Local and cloud slots use separate files, even if their IDs match.
The files stay on this computer.
A visit updates your notebook immediately, so loading an earlier game save in the same slot does not rewind those notes.

Remove the package to disable the mod.
Your game saves need no conversion.
The local notebooks remain available if you install it again.
