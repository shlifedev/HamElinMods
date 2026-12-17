# Ham Echo

Open **Esc → Ham → Ham Echo** in a loaded game.
Choose a room with the buttons numbered 1 to 4.
Each room is a separate 9 × 9 board.
The puzzle takes no game turns.

## First room

- Click the tile above **P** twice to reach plate **a**.
- Press **Record echo**. You return to **S** with echo **1**.
- Click the next tile to the right five times. As you move, echo 1 walks to **a** and stays there.
- The gate changes from **A** to **A+**. Reach **X** with all plates held to win.

## Timing

- Click an orthogonally adjacent tile to move or your own tile to wait.
- Echoes replay in step with you and stay on the last tile of their recording. Actors can overlap.
- Only an echo on a lowercase plate opens its uppercase gate. The gate must be open at the start of the turn you enter it.
- You have 32 turns per route. The line below the board shows moves as U, D, L, R and waits as dots.
- Record up to three echoes. A later echo can pass a gate held open by an earlier echo.
- **Undo turn** takes everyone back one turn. **Clear current path** rewinds all actors to the start and keeps the recordings.
- **Reset room** or switching rooms clears the paths and echoes. Closing the window preserves the current board until you quit Elin.
- Your record is the fewest turns across all recordings and the winning route. Scores are shared between saves in `BepInEx/config/ham.elin.echo.cfg`.

## Play with a friend

- **Copy echoes** copies all recorded routes for the current room. The live path is excluded.
- Send the code as text. For example, `HE1-1-UU` gives a friend the first echo in room 1.
- Select the matching room, copy the received text to the clipboard and click **Paste echoes**.
- Valid codes replace that room's current run. The game replays every recorded move before accepting the code. An invalid code leaves your run intact.
- Add another echo and copy the new code, or race to beat your friend's score.

The board never writes to the world or the save.
Removing the mod leaves your Elin saves unchanged.
