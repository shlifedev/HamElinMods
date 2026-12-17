# Ham Blueprint

Build a courtyard with ordinary walls at your base.
The mod scores your work without placing or removing anything.

1. Bring at least 15 walls of the same material and stand in the center of a clear 5×5 plot at your base.
2. Choose **Esc → Ham → Building challenge** and confirm.
3. Build on the perimeter, leaving the middle tile of the last row open.
   The plot stays where you started.
   Columns follow increasing map X and rows follow increasing Z.
   The brackets follow your character inside the plot.
4. Finish before 180 real seconds pass, including time spent in menus.
   The panel shows seconds left, placements used out of 17 and walls in place out of 15.

```text
#####
#...#
#...#
#...#
##.##
```

- Build a wall at each `#` and keep each `.` free of blocks.
  An `O` is correct and an `X` needs removal.
- The first wall sets the material.
  A different wall material ends the challenge.
- Each new block or change of wall material observed on the plot costs one placement.
  Removing a block does not refund a placement.
  The challenge ends as soon as the remaining placements cannot cover all missing walls.
- The result appears in the message log.
  Leaving the zone, loading a save or choosing the same menu entry and confirming ends the run.
  Construction follows normal game rules and stays in the world.

Build from the repository root with `pwsh scripts/Build.ps1 -Mod HamBlueprint`.
