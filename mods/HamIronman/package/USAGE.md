# Ham Ironman

Survive at least 300 player turns and visit three different local maps in one run.
Reach both goals in either order.

1. Leave your base or tent with at most 12 unequipped stacks.
   Each bag and each stack inside it use a slot.
   A stack of many items still uses one slot.
   Ability shortcuts in your bag or on the hotbar use no slots.
   Unequipped items on the hotbar still count.
2. Choose **Esc → Ham → Ironman challenge** and confirm.
   The game must be able to detect crafting actions before a run can start.
3. Read the counters at the upper left in order of turns, distinct places and occupied slots.
   Your starting local map counts.
   The world map and repeat visits do not add places.
4. Stay alive and avoid crafting, your bases and tents.
   Starting a crafting action, entering a base or tent, dying or carrying a thirteenth stack ends the run in failure.
   The game still performs your actions and keeps all items.
5. Read the result in the message log or open the menu again.
   While a run is active, the menu lets you review the rules or abandon the run.

The challenge tracks the current game session.
Loading a save clears the run and its result.
It does not change save files or delete a character on failure.

Build from the repository root with `pwsh scripts/Build.ps1 -Mod HamIronman`.
