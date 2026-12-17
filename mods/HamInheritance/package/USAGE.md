# Ham Inheritance

Leave one building material for the next generation.
Use local saves on the same installation.
Cloud saves and Elin Kit practice copies are excluded.

1. Put an ordinary log or ingot directly in your bag.
   Remove it from your hand and hotbar and clear the important mark.
2. Choose **Esc → Ham → Inheritance → Leave**, select the material and confirm.
   This takes one unit, even from a larger stack.
   Save the game to commit the gift.
3. Create your next local character with the mod active.
   Save once after entering the game to reserve the gift for that character.
   The first new character to save with an invitation becomes the only heir.
4. On that character, choose **Esc → Ham → Inheritance → Inherit** and confirm.
   If your bag is full, make space and retry.
   Save again after receiving the item.

## Restrictions

- Only identified, stackable, unmodified logs and ingots are supported.
  Personal names, enchantments, sockets, charges, blessings, curses, lost property and items belonging to others are excluded.
  The item must stack with a newly generated unit and match its material, color, rarity, identification state and effects.
  A changed item definition can prevent delivery.
- Only one gift can be in transit at a time.
  Each local save slot can send once and receive once.
  After receiving and saving, the heir can leave a gift for the next generation.
  Finish a pending transfer before deleting either character or removing the mod.
- The game keeps ordinary items and numeric receipts in its own saves.
  The mod keeps the pending item's details and the slot IDs of past senders and heirs in `HamInheritance/transfer.json` under Elin's data folder.
  Keep this file with your saves when moving installations.
  Editing, deleting or independently restoring these files can strand an item or defeat the one-time limit.

## Interrupted transfers

- If a save fails, save again or reload that same character.
  Reloading a sender before the withdrawal clears an unconfirmed gift.
  Reloading the heir before the claim lets that heir try again.
- A saved transfer is final.
  Loading an earlier backup does not reopen a completed gift.
  The mod leaves a damaged journal untouched.
