# Ham Diary

Load a character, then open **Esc → Ham → Adventure diary**.
The diary also appears in the shared Ham settings window.
It starts recording automatically.

- Read the game date, turn and location at the start of each entry.
- The newest events appear first, ten at a time.
  Use **Older entries** and **Newer entries** to turn pages.
- The diary records arrivals, new quest completion IDs, changes in level, fame and karma, and increases in base attributes and skills.
  Equipment bonuses do not count.
- The mod compares observations half a second apart during play.
  Changes that cancel each other between readings and repeated completions with the same quest ID can go unrecorded.
  Place, quest and skill names keep the language used when they were recorded.

## Storage

The diary keeps the latest 500 events per save ID under `HamDiary` in Elin's local data directory.
Local and cloud slots with the same ID have separate diaries on this device.
Loading a save starts a new observation without removing earlier entries, even when you return to an older point.
Removing the mod leaves your game save untouched.
If the diary cannot read or write its file, it stops recording for that session and reports the error in the BepInEx log.
