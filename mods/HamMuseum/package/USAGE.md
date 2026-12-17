# Ham Museum

Choose **Esc → Ham → Collection museum** with a save loaded.
The museum records observations without taking items or moving creatures.

- **Survey bag and a 5-tile radius** records carried items, including bag contents.
  On local maps it also records living creatures and other characters within five tiles and in line of sight.
  It skips hidden or masked items, hidden characters, party members and summons.
- **Items** and **Creatures** show the latest discoveries first.
  Use the arrows to browse pages and choose a record to see where and on which turn you first recorded it.
  The museum keeps one example per game ID in each category, using its name at the time of observation.
- **Exhibit** adds a record to the gallery.
  A star marks displayed records.
  Select a record and choose **Remove from gallery** to free a place without losing the record.
- **Gallery** shows up to five of your selections.
  The museum displays the records even after the items or creatures are gone.

Museum records are local JSON files in `HamMuseum` under the game's data directory.
Local and cloud save slots have separate catalogs.
Loading an older save in the same slot keeps that slot's discoveries.
The game save contains no museum data.

Build from the repository root with `pwsh scripts/Build.ps1 -Mod HamMuseum`.
