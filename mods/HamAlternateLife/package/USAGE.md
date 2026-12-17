# Ham Alternate Life

Compare two decisions from the same starting point, such as buying supplies or saving your money.
The mod only records observations in its own directory.
You control all saving, restoring and loading.

## Play both choices

1. Prepare a separate copy of a save you can safely restore.
   Play on a test slot and keep a checkpoint copy outside the active slot so autosaves cannot overwrite it.
   Use the same slot ID and the same local or cloud setting for both runs.
2. Load the checkpoint.
   Before taking an action, open **Esc → Ham → Alternate outcomes** and select **Start A**.
3. Make your first choice.
   Open the page again and select **Record A** when a tracked value changes.
   Use **Name choice** to label the result.
4. Restore the checkpoint copy yourself and load it into that same slot.
   Reopen the page before moving or spending a turn and select **Start B**.
5. Try the other choice and select **Record B**.
   Both results remain available until you confirm **Reset comparison**.

## Reading the results

- Each line shows the starting value, the change in A and B and the difference **B−A**.
  For example, spending 100 in A and earning 100 in B gives a cash difference of +200.
- The comparison covers turns, carried money, level, fame, karma and the number of distinct completed quest IDs.
  The time and location of each outcome appear beside its letter.
- The checkpoint check compares the character, zone, tile, date, time, turn and tracked values, including the set of completed quest IDs.
  It cannot verify hidden state or the full contents of the save.
  Use the same checkpoint copy even if another save appears identical.
- Reloading during a run interrupts it.
  Return to the checkpoint and restart that run.
  An already recorded A remains available.
- Each slot keeps one comparison in `HamAlternateLife` under Elin's local data directory on this device.
  Resetting affects only this record.
  If the file cannot be read or written, check the BepInEx log and reload after resolving the file problem.
