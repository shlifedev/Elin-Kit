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

Toolbar and header icons use Segoe MDL2 Assets glyphs (the `Ic*` constants in `Ui.cs`). Verify each new code point visually. When `hasIcons == false`, icon-only buttons need a text `fallback` in `IconButton`.

Use `ThumbFor(source, id)` for data, `CardThumb(card)` for a live object and `DrawThumb(rect, thumb)` to render. At or above 1×, snap sprites to half-scale increments to preserve pixel art. Add catalog cases to `BuildThumb`, with a meaningful fallback glyph when an image is missing.

## Visual checks

Capture the affected screen with `scripts/qa/UiShots.ps1` and open the image. Inspect it at 100% and 125% and narrow the dock to check for overlap or clipping. See the [QA guide](qa.md).
