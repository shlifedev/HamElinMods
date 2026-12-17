# Ham Reverse Dungeon

Build a dungeon in Elin, beat it yourself, then see whether a friend can solve it in fewer moves.
Both players need this mod.
Open **Esc → Ham → Reverse Dungeon** during a game.

## Design

The first visit opens a playable 8 by 8 dungeon.
Select a tool and click a tile to replace it.
The start **R** and the exit **G** stay fixed.
Place at least one treasure.

| Tile | Rule |
|---|---|
| `.` | Erase a tile to leave an open path. |
| `X` | Walls block movement. |
| `K` | One key opens every door for the rest of this attempt. |
| `D` | A door blocks movement until you have a key. |
| `!` | A trap costs 1 HP every time you enter its tile. |
| `T` | Pick up a treasure by entering its tile. |

## Play and share

1. Click **Start challenge**.
   Click an adjacent tile to move one step up, down, left or right.
   A blocked move costs nothing.
2. Start with 3 HP, collect every treasure and reach **G** in at most 64 moves.
   At zero HP or after the last move without reaching the goal, click **Start challenge** to retry.
   **Edit my dungeon** returns to your own design.
3. After winning, click **Copy cleared dungeon** before starting another attempt or closing the window.
   Send the copied text to a friend.
4. The other player copies the text and clicks **Paste friend's code**.
   The mod replays the route to check the dungeon is solvable, displays the sender's move count and starts a fresh run.
   The other player can send back a new code after winning.

## Local data

Each edit saves the current layout to `BepInEx/config/ham.elin.reversedungeon.cfg`.
Incoming challenges never overwrite it.
A code contains the layout, a packed solution and a checksum.
It carries no player or save data and does not identify its author.
Progress in a run ends when the window closes.
Removing the mod leaves Elin saves unchanged.
