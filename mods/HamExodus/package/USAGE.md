# Ham Exodus

Survive three evacuations with a wagon that gets smaller each week.
This is an optional challenge with its own record.
It never moves or deletes characters, goods or settlements.

- At a permanent base you own, choose **Esc → Ham → Ham Exodus → Start challenge**.
- Use **Challenge status** to see the current home, closed bases, time left and actual wagon load.
- Gather your party at the current home, choose **Depart** and confirm.
- From confirmation to arrival, keep the party within the limits below.
- Travel normally to another permanent base of yours, or claim one on the way.
- The first such base you reach becomes your new home.
- Tents, world maps and temporary instances do not count.
- Survive until the next week before departing again.
- The third successful arrival wins immediately.

| Week | Disaster | Maximum party inventory weight | Companions | Logs required |
|---|---|---|---|---|
| 1 | Landslide | 100 s | Up to 3 | None |
| 2 | Flood | 80 s | Up to 2 | 4 for a bridge |
| 3 | Blizzard | 60 s | Up to 1 | 8 for fuel |

The wagon counts the player and all living companions' inventory weight in the game's own units.
Only companions take seats.
Logs in nested bags count and stay yours.
Disasters change the challenge rules and close bases, leaving the normal weather system alone.

- Each deadline is the seventh midnight from the start of that week, even if you arrived early.
- Arrive **before** the deadline.
- Once you leave after confirming departure, returning to that base ends the challenge.
- Death, missing a deadline or breaking a wagon limit also ends it.
- You can **Abandon challenge** at any time and start again after the run ends.

## Records

The local record under the game's data directory in `HamExodus/` is separate for each local or cloud slot.
It updates on each change of stage, independently of manual saves.
Restoring an older game save does not rewind the challenge.
The record does not sync between devices.
If a record cannot be read or written, check the BepInEx log and reload after fixing access.
Removing the mod leaves the game save usable.
