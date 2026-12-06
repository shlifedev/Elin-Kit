# Using Elin Kit

Open **Esc → Elin Kit** while playing. The title and settings screens also have an **Elin Kit** button in the upper-right corner.

**Change the shortcut.** In **Settings → Input**, scroll to **Menu → Elin Kit**, select the binding and press a key. Delete clears it and Esc cancels. **Data & diagnostics → Settings & mods → Change shortcut** opens the same setting from inside the editor.

**Change the editor language.** Click the flag and language name immediately left of **×**. Each language appears under its native name. Your choice persists between sessions. Select **Follow game language** in the first row to restore automatic selection. Names supplied by Elin, such as items and regions, follow the game's language.

The editor supports English, Japanese, Simplified and Traditional Chinese, Korean, German, Spanish, French, Brazilian Portuguese, Russian, Turkish and Vietnamese. Other custom language packs use English for the editor. The reference game version is EA 23.362 Patch 1.

## Find and arrange panels

| Location | Controls |
|---|---|
| Top bar | Save protection status, dock visibility, UI scale and language |
| Bottom edge of the map | Play, select, place, paint, erase and terrain height tools, current brush, select player and focus camera |
| First left column | **Tools** tree and search, **Hierarchy** for characters, objects and inventory, **Cheats** for combat, healing and the test map |
| Second left column | **Inspector** for the selected asset, character, item or tile. You can use the map with both columns open. |
| Bottom dock | **Assets**, **Console**, scenarios, game data, image comparison and frame times |

Tabs have tinted backgrounds and a blue line above the active tab. They wrap when the dock gets narrow. In Japanese, the left-hand *Cheats* tab is labeled チート.

Drag a tab title onto the map to make a floating window. To put the Inspector beside Tools, drag its title to the right edge of the Tools column and release over the highlighted second column. Dropping it on a tab strip adds it to that stack. Right-click a tab or use **▾** in the title bar to choose a dock directly.

Drag the divider between columns to change their relative widths. Drag the edge against the map to resize the entire dock. The tab context menu can stack the columns vertically or restore the side-by-side layout. Resize a floating window by its bottom-right corner. The layout persists across sessions. To restore the default, select **Data & diagnostics → Settings & mods → Reset dock layout**.

## Cheats and the flat test map

- **Cheats → Kill all except me…** displays the region and character count before asking for confirmation. It applies the game's death handling to every living character except the player, including allies and residents. Buildings and items stay in place. **Kill enemies only** uses hostility toward the player.
- **Go to flat test map** opens a fresh 41 × 41 dirt map from an ordinary region. **Return to start point** restores the region and tile you entered from. To preserve a building for later experiments, save a sandbox checkpoint while on the test map.
- The same tab can fully heal the player, add 10,000 orens, explore nearby, advance one hour, clear the weather and display a map summary. Save protection applies to buttons that change the save.
- Choose a wall or fence in **Assets → Walls** and drag across the map. **Wall alignment → Auto** connects straight segments and corners and reconnects neighbors when you erase. Select a direction in the Inspector to set an individual tile's orientation.

## Create and edit on the map

- **Items.** Double-click an item thumbnail in **Assets → Items** to add it to the bag. A single click equips the placement tool. Click a tile or drag the asset onto the map to place it. Set quantity, material, blessing and enhancement under **Spawn options** in the Inspector.
- **Characters.** Double-click a character in Assets to summon it beside the player, or select it and click a tile to summon it there.
- **Terrain.** Select a floor, wall or object and drag to paint. Erase removes the object first, then the wall if the tile has no object.
- **Terrain height.** The height tool, the last tool at the bottom of the map, follows the rules of the build mode terrain tool. Hold the left mouse button on the map to flatten, raise or lower the ground in a round brush every 0.1 seconds. Drag while holding to move the brush. Hold Shift to change one step at a time; with Flatten, Shift levels the brush to the center tile immediately. Picking the tool opens **Tools → Map & world → Terrain height**, where you choose the mode and a brush radius from 1 to 12. That page can also apply a single step to the selected tile. The world map has no editable terrain.
- **Editing.** Use Select to inspect a character, item or tile. Click the same tile again to cycle through overlapping targets. Click or drag HP and MP bars. Drag a numeric label left or right (hold Shift for ×10), or use −/+. Choose race, job, material and status from illustrated lists.
- **Quick actions.** Right-click the map or a Hierarchy entry to teleport, walk, kill, recruit, delete or move an item into the bag.
- **Spells, conditions, effects and sounds.** Double-click an asset to use it on the current target, apply it or play it.
- **Weather, time and travel.** The corresponding Tools pages have weather buttons, time controls and a destination list at the top.

Right-click a slider to restore its default. Esc closes the popup first, then returns the active tool to Select.

## Play with the editor open

Keyboard movement and camera controls remain available over the map. Elin handles clicks on its own windows, including the bag, shortcut bar and dialogs. The active editor tool handles clicks on the map. Select **Play** (the gamepad icon at the bottom of the map) to send map clicks to the game as well.

## Protect your save

You can inspect an original save and preview display changes. On your first attempt to change save data, choose whether to create a copy or allow direct writes to the original for this session. After choosing, repeat the action.

In a copy, use **Save sandbox** to save or restore a checkpoint or return to the initial clone. To return to the original, load its slot through the game's load menu. The toolbar lock shows whether the original is read-only, writes to the original are allowed, or a sandbox copy is active.

## Tools, scenarios and the console

Search the **Tools** tree by action name. Run an action from its header using the arguments selected in its dropdowns, sliders and toggles. The star marks a favorite. The checklist button adds a scenario step.

In the bottom scenario tab, turn on recording to capture actions from the browser, Inspector and map tools. Each step can check for expected text in its result. Runs produce `run-*.json` reports. The **Console** shows action history and game warnings and exceptions. Select a row to expand the full message and stack trace.

## Files, updates and builds

- The installed mod lives in `Package/ElinDevTools` under the game installation.
- On Windows, the game data directory is `%USERPROFILE%/AppData/LocalLow/Lafrontier/Elin`. Under its `ElinDevTools/` folder, `workspace.json` stores layouts, favorites and scenarios, `run-*.json` stores reports, and `captures/` stores comparison images.
- Shortcut preferences are in `BepInEx/config/local.elin.devtools.cfg`. If a chosen key later conflicts with another binding, open the editor from Esc and assign a new one.
- After a game update, check the startup build warning. Use **Data & diagnostics → Settings & mods → Run diagnostics** to identify mismatches. The developer procedure is in `scripts/docs/game-update.md`.
- With PowerShell 7 and the .NET SDK, run `pwsh scripts/Build.ps1 -Install` from the repository root to build and install. Restart a running game to load the replacement DLL. [Source and developer documentation](https://github.com/shlifedev/Elin-Kit)
- Icons use the Windows Segoe MDL2 Assets font. Buttons fall back to text when the font is unavailable.
- The development installation kept the previous 1.0.0 DLL in `%LOCALAPPDATA%\ElinDevTools\backup`.
