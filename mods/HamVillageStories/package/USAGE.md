# Ham Village Stories

Visit a base with residents and open **Esc → Ham → Village news**.
You can also read the news later from anywhere in the Ham settings window.
Use **Older entries** and **Newer entries** to browse ten stories at a time.

- Each day's first report counts living residents observed on that base map, excluding the player and livestock.
- Watch for reports on meals, music, fishing, farming, gathering, mining, crafting, animal care, cleaning and meditation.
  The reporter samples running actions every half second, so it can miss brief activities.
  A report says what a resident was doing, without claiming a result.
- Each activity and level increase appears at most once per resident, village and game day.
  The movement column mentions the first resident seen changing position in each village that day.
  Nothing is inferred from a resident's job or from time spent away.

## Storage

The newest 200 stories stay in `HamVillageStories` under Elin's local data directory.
Local and cloud slots have separate records on this device, even with the same ID.
Names keep their original language.
Going back to an older save keeps these reports and skips the same activities when you replay that day.
An activity can appear again if its report has left the 200-story history.
Reports from older versions remain readable, but those without resident and village IDs may repeat after a rollback.
If recording fails, check the BepInEx log and reload after correcting the file problem.
Removing the mod leaves your game save untouched.
