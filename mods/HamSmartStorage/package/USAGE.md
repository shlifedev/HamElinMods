# Using Ham Smart Storage

Ham Smart Storage adds the **Smart Storage** ability (`ActSmartStorage`) next to **Quick Craft**, with a wooden chest on a red ability stone. You can put it on the hot bar or bind an optional hotkey in **Esc → Ham → settings → Smart Storage** (or click the gear icon in the top-right corner of the Smart Storage window). You can also read the built-in illustrated guide at any time from **Esc → Ham → Ham Guide**.

The mod keeps vanilla storage rules intact: slot counts, cooling, decay, weight, stacking and container filters never change. Live transfers work only on maps owned by your faction (`IsPCFaction`) or while standing inside a tent (`Zone_Tent`), and only with unlocked containers your character can walk to. Outside your bases you can still open the window to inspect read-only snapshots of visited bases and tents.

To keep fetching items a matter of walking, turn on **Use containers read-only** under **World balance** in settings. The window then never moves items: `Open`, `Dump`, drag and drop, `Shift`/`Ctrl`/`Alt` clicks and the withdraw menu are off, and clicking an item walks your character to its container, opens it and points at the item.

## Window overview

- **Header (top)**: draggable title bar displaying the active scope or container's icon and name (click a container name or choose `Rename` in its sidebar menu to edit it inline; submit blank to restore the default name), capacity gauge bar pill (plus a filtered-count badge when narrowed), `Open` (vanilla container window) and `Walk` (`AI_Goto`) when one container is selected, `Dump` (deposits eligible bag items using vanilla autodump settings), a gear button that opens Smart Storage's page in the shared Ham settings window (reopening Smart Storage when closed), and close button.
- **Sidebar (left)**: `All`, starred favorites (`★`), containers on the current map (unreachable or locked ones stay listed in red with the reason; hover a container row to show `Walk`, which walks your character to it, and its gear icon, which opens Elin's native container settings menu; right-click a row for its menu without closing the window; drop dragged items directly onto the row to move them there), root item categories (`Ctrl+click` adds/removes categories from the selection), and saved read-only snapshots of other bases and visited tents.
- **Toolbar**: text search (name, material, container name, identified elements and genes; supports Korean Hangul initial-consonant / chosung queries such as `ㅍㅅ`, Japanese Hiragana/Katakana matching, full-width spaces and matching across full-width and half-width ASCII in names and queries, and live IME composition, with an optional **Clear search when closing** setting in **General**), custom horizontally grouped multi-select dropdown popovers for `Status` (3 columns by kind, `Any` / `All`) and `Effect` (balanced compact columns for shorter groups and full-width multi-column sections for large groups such as enchant, grouped by attribute, combat, resist, skill, food, enchant and other, `Any` / `All` with inline search), custom `Sort` popover (`Asc` / `Desc`), visual grouping toggle, and a `Reset` button whenever a query, filter or non-default sort is active.
- **Main area**: resizable, compact virtualized icon grid (`36`, `40` default, or `44 px` slot size in settings; drag any corner or edge to resize and reflow columns). Transient action messages appear briefly in a floating bordered bar at the bottom of the grid with no permanent footer bar. Hover any slot for the game's tooltip plus its source container name. The grid scrolls with the mouse wheel or its scroll bar; pressing and dragging inside it never moves the list, so a drag only ever moves an item.
  - **`All` view sections**: live items are divided into labeled sections per unlocked container (each with its icon, name, mini fill bar, slot count and gear button; click the header to drill into that container). Drag an item onto any section or its empty drop strip to deposit straight into that box.
  - Left-click: pick up with Elin's native drag cursor (click-click or hold-drag-release over UI) and drop onto the hot bar, main inventory / floating bags, equipment window, ground, a container section, or a sidebar container row. Right-click while holding left mouse places one item. With **Use containers read-only** on, it closes the window instead, walks to the container, opens it and marks the item's slot with the game's guide frame (a magic chest turns to the page that holds it).
    Dropping a bag item on a container's sidebar row targets that container even if another is selected.
    Dropping it into a single container's grid targets the selected container.
    If the destination is locked or unreachable, single items and whole stacks stay in place.
  - `Shift+click` / `Shift+drag` (and right-drag sweep): highlights the active target bag (or Smart Storage when hovering a floating player bag) and transfers clicked or swept stacks identically to vanilla containers. While `Shift` is held over your bags, the destination container is framed in the sidebar and in the grid (and named in a strip at the bottom of the grid when its section is out of view) without moving the list, while items that cannot currently be deposited are shaded in soft red. Once an item is actually deposited in `All` view, the grid scrolls minimally if needed to bring its container section into view. When a specific container or category is selected on the left, `Shift+click` / `Shift+drag` from your inventory ignores items that do not match the target container's vanilla distribution rules (manual drag-and-drop still lets you place any item intentionally). In `All` view, deposits route automatically by existing stack match, vanilla filter priority, matching category, then free space (special containers stay excluded from automatic routing, and important `c_isImportant` items stay protected).
  - `Ctrl+click`: opens Elin's native split slider menu (`Alt+click` drops eligible items).
  - Right-click: menu to withdraw all/half/one, open the original container or walk to it.
  - Grouped mode combines items with the same card ID, material, `refVal` and identified state into one slot with a bundle count.
    Click the slot to drag or quick-move individual stacks from the strip above the grid.
    In **All**, each container section has its own groups.

## Snapshots

When you open Smart Storage, save the game or leave a player base or tent, a read-only JSON snapshot is written under `%USERPROFILE%/AppData/LocalLow/Lafrontier/Elin/HamSmartStorage/` per save ID. Tents are external zones in Elin (`Zone_Tent`), so standing inside a tent supports live transfers, while viewing a tent from outside uses its latest saved snapshot when enabled.

## While away

- Enable **Save read-only snapshots of visited bases** and, for tents, **Show tent snapshots**.
- Turn on **Report stock changes on return** under **Smart Storage → While away** in Ham settings.
  It starts off.
- Leave your base or tent and come back to compare quantities before the regular snapshot refreshes.
  Loading a save at home does not count as a return.
  The message log shows up to three entries with shortages first.
  **This return** on the same settings page lists all entries until you leave.
- Right-click an item in a local container and select **Low stock alerts** to set a minimum of 1, 5, 10, 20, 50 or 100 for this location.
  A warning appears on return if the total is below that minimum, including zero.
  Choose **Remove alert** in the item menu or on the settings page even if the item runs out.
- Totals combine stacks of the same item, material and variant across included containers.
  Moving stacks between those containers leaves the total unchanged.
  Shipping, delivery and bank deposit containers never count.
  The figures show observed quantities at departure and arrival, without guessing what caused the change.
- If a container is locked or unreachable, the included types change or a container is added or removed, the report skips both changes and warnings.
  An alert uses the container types selected when you set it.
  If you change those types, select the minimum again to apply it to the new selection.
- Departure counts and alerts are stored with the snapshots for each save.
  Local and cloud slots keep separate departure counts and alerts even when they share an ID.
  Deleting a snapshot also clears its departure count for the current slot.
  Returning with snapshots or reports off discards that trip's counts.

## Removing the mod

Remove the mod folder at any time. Items stay in their original containers, unknown elements are ignored by Elin, and hot bar slots are saved under Quick Craft via `HamAbilitySlots`.
