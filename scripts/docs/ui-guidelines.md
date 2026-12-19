# UI guidelines

## Interaction

1. Let players select, drag or click a map tile to choose IDs, quantities and targets such as `pc` or `ground`. Reserve text entry for searches and names, including scenario names.
2. Show game sprites for items, characters, tiles, spells and conditions. Put IDs in tooltips or secondary text.
3. Use the dark Unity editor palette (the `k*` colors in `Ui.cs`), 20-unit rows, 12-unit type and minimal padding.
4. Put common actions on double-click, context menus or Inspector buttons. Use expandable command forms for infrequent tasks.
5. Keep the game visible in the center. Use `OpenDialog` when an action needs confirmation.
6. Explain disabled controls in tooltips and rejected actions in the status bar and console. Use Korean source text and the existing localization system.

## Dimensions and rendering

- Wrap pixel dimensions in `S(value)`. Bake the 100–200% scale into dimensions to keep text sharp.
- `Fill`, `Outline`, `Image`, `Glyph` and `Text` draw during Repaint. Check `Painting` before calling `GUI.DrawTexture` directly.
- Use `Fit(text, style, width)` to ellipsize labels. Use `VirtualList` to draw only the visible rows in a long list.
- Handle clicks with `Pressed(rect)` on press or with `GUI.Button`. `Pressed` also clears text focus. `Over(rect)` tests the pointer and accounts for a popup covering the control.

## Inspector rows

Use these `UiFields.cs` widgets in a vertical `GUILayout` flow, with the label on the left and control on the right.

| Widget | Behavior |
|---|---|
| `Fold(key, title, icon, open, right, badge)` | Collapsible section with state stored under `key` |
| `IntRow(label, value, min, max, tip, quick)` | Integer with draggable label (Shift ×10), direct entry, −/+ and quick values |
| `FloatRow(label, value, min, max, format, tip, reset)` | Slider and readout. Right-click restores `reset`. |
| `ToggleRow(label, value, tip)` | Checkbox |
| `CheckRow(label, value, tip)` | Leading checkbox with a full-width label for switch lists in narrow docks. |
| `SegmentRow(label, index, options)` | Two to five mutually exclusive options |
| `DropRow(label, index, options)` | Dropdown with fixed choices |
| `ChoiceRow(label, source, value, set, emptyLabel, allowEmpty)` | Searchable catalog picker with thumbnails |
| `ReadRow(label, value, tint, tip)` | Read-only property |
| `ButtonRow((icon, label, tip, run, style, enabled), …)` | Horizontal buttons. Styles 0, 1 and 2 are normal, primary and destructive. |
| `ButtonFlow(width, (icon, label, tip, run, style, enabled), …)` | Wraps buttons when labels would clip. Supply a width known before layout, such as the panel width, so Layout and Repaint agree. |
| `Meter(rect, value, max, color, text, editable)` | Value bar. Editable bars respond to clicks and drags. |
| `Help(text, icon, tint)`, `Hint(text)`, `SectionLabel(text)` | Help box, secondary text and section title |
| `LiveInt(key, label, current, min, max, commit)` in `Inspector.cs` | Preview while dragging and commit the live value once on release |

Route changes to a live object through `Do("command.id", …)`. For continuous inputs, commit once on release so the console and scenario recorder each receive one entry.

## Page views

Give a page a purpose-built view when players need to see a whole state and act on rows of it, such as a resident table or a shop stock; keep command forms for single actions. Register it with `Window(pageId, width, height, draw)` from a `Register*Window` hook in its own `Win*.cs` file (see [architecture](architecture.md)).

- `draw` receives a rectangle: the Inspector body below its strip, or the body of the page's window. Lay out from that rectangle, keep working down to about 300×260 (a narrow Inspector) and scroll long content.
- Start with the key numbers, then a table, card list or thumbnail grid. Put the action on the row or in a detail strip, and show the command result after it runs.
- Cache what you read from the game and refresh during Layout a few times a second and after an action, not on every event.
- Draw names that come from the game with `DrawName` or `DrawLiteral`. `Text` runs the kit translation over its argument.
- Selecting a character or item from a view replaces the view in the Inspector until the player goes back. Prefer acting on the row when the player needs to stay in the view.
- Prefix the members of a view with its name. All views are parts of the same class.

## Popups

- `OpenPicker(anchor, source, current, pick)` shows a searchable grid for floors, walls and objects, and a list for other sources. Convert anchors to screen coordinates with `ToScreen(rect)`.
- `OpenMenu(at, MenuItem…)` opens a context menu. Insert a separator with `MenuItem.Line`.
- `OpenDialog(title, body, MenuItem…)` opens a modal confirmation. `Checked` marks a primary action and `Tint` marks a destructive one.

Popups suppress tooltips. The picker's bottom information row describes the hovered item.

## Icons and thumbnails

The icons are [Tabler Icons](https://tabler.io/icons) (MIT), which the kit carries itself, so they look the same on every system. `src/assets/icons/icons.json` names each icon and the Tabler icon behind it; `pwsh scripts/KitIcons.ps1` (Node.js) writes `src/UiIconSet.cs` from it, with the `Ic*` constants and the outlines, and `-Preview` also writes `work/kit-icons/preview.html` to look at them. To add an icon, add a line to the list, run the script and use the new constant; the script refuses a name Tabler does not have. Unity builds a dynamic font neither from bytes nor from a file of the mod, so `UiIconRaster.cs` fills the outlines into textures of the exact pixel size shown, per icon and size, and the skin drops them when the scale changes. The package ships `tabler-icons-LICENSE.txt`.

Draw an icon with `Glyph(rect, IcName, color)`, which centres it in the rectangle at 16 units; `Glyph(rect, IcName, color, size)` takes another size. `IconTile` puts an icon on a rounded plate of its own colour and `Plate` draws the plate alone. When `hasIcons == false`, which happens only when the outlines cannot be read, icon-only buttons need a text `fallback` in `IconButton`.

One meaning has one icon: before you give a page, a tab or a button an icon, look at `pageIcons` in `Editor.cs`, the tabs in `Docking.cs` and the asset kinds in `Browser.cs`, and do not reuse an icon that already stands for something else. Colour says where a page belongs: every category of the Tools panel has a `Tint` (`toolCats` in `ToolNav.cs`), and `PageTint(page)` gives it for the icon of a page in a list, a header or a card. Keep other icons in the neutral text colours, and yellow, red and green for warnings, errors and success.

The game's own font draws the middle dot (U+00B7) of the Korean source text as a speck that cannot be seen. `BuildSkin` measures it and `KitText.Display` shows a dot the font does draw in its place (`KitText.Dot`), so keep writing `·` in source text and catalogs.

Use `ThumbFor(source, id)` for data, `CardThumb(card)` for a live object and `DrawThumb(rect, thumb)` to render. At or above 1×, snap sprites to half-scale increments to preserve pixel art. Add catalog cases to `BuildThumb`, with a meaningful fallback glyph when an image is missing.

## Visual checks

Capture the affected screen with `scripts/qa/UiShots.ps1` and open the image. Inspect it at 100% and 125% and narrow the dock to check for overlap or clipping. See the [QA guide](qa.md).
