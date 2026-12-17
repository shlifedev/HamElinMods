# Ham Legacy

Open **Esc → Ham → Past lives** in a loaded game.
The mod starts tracking your base skill ranks the first time you load the character.

- Before your first death, hold something from your bag and choose **Remember the held item**.
  This records its name and refreshes your portrait without taking the item.
  Without a choice, the mod uses the item in hand or an equipped item at death, when available.
- Your first observed death adds your character to the archive, even if you later revive.
  Open a record to see the character's sprite, former job, last location, most improved skill and keepsake.
  Ties favor the higher current rank, then the lower skill ID.
- In a different world, visit a base you own with a free resident slot and an empty tile nearby.
  Open the record and choose **Invite to base** to add a permanent resident.
  Labor, crafting and general skills produce a fruit merchant.
  Other specialties produce a trainer.
  The resident uses the game's own appearance for that role and race.
  Its old job is restored, and it gets up to 20 ranks of its specialty if it had fewer.
  It carries a wooden keepsake engraved with the item name.
  Ask about the past life in conversation.
- Choose **Copy record** and send the code to a friend.
  They can copy it to the clipboard and choose **Paste a friend's record**.
  The code includes the name, sprite pixels when available, race, job, specialty, skill growth, last place and keepsake name.
  The recipient needs the same race and job available to invite the character.

The archive in `HamLegacy/archive.json` under Elin's data folder keeps the latest eight records, including imports, and tracks skill baselines for the last 32 save slots.
Adding a ninth record retires the oldest entry and its past-life conversation.
A resident already placed stays in the game.
Each record can be invited once per receiving world.
A saved invitation uses a native dialog flag and a normal resident, so removing the mod keeps the world playable.
