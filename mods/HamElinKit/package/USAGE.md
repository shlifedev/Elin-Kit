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
| First left column | **Tools** tree and search, **Hierarchy** for characters, objects and inventory, **Cheats** for rule switches, player and party actions, combat, damage measurement, map and time tools, the test map, hidden medals and debug logs |
| Second left column | **Inspector** for the selected asset, character, item or tile. You can use the map with both columns open. |
| Bottom dock | **Assets**, **Terrain height**, **Console**, scenarios, game data, image comparison and frame times |

In the Tools tree, **Workspace → Cheats** holds one entry per cheat category. Click **Cheats** to see every category in the Inspector, or a category to see only that one. The arrow left of Cheats folds the categories away. The command forms of a category stay folded under **Command forms** at the bottom of its page; use them for values the buttons do not offer or to add scenario steps.

Tabs have tinted backgrounds and a blue line above the active tab. They wrap when the dock gets narrow. In Japanese, the left-hand *Cheats* tab is labeled チート.

Drag a tab title onto the map to make a floating window. To put the Inspector beside Tools, drag its title to the right edge of the Tools column and release over the highlighted second column. Dropping it on a tab strip adds it to that stack. Right-click a tab or use **▾** in the title bar to choose a dock directly.

Drag the divider between columns to change their relative widths. Drag the edge against the map to resize the entire dock. The tab context menu can stack the columns vertically or restore the side-by-side layout. Resize a floating window by its bottom-right corner. The layout persists across sessions. To restore the default, select **Data & diagnostics → Settings & mods → Reset dock layout**.

## Cheats and the flat test map

- **Cheats → Kill all except me…** displays the region and character count before asking for confirmation. It applies the game's death handling to every living character except the player, including allies and residents. Buildings and items stay in place. **Kill enemies only** uses hostility toward the player.
- **Go to flat test map** opens a fresh 41 × 41 dirt map from an ordinary region. **Return to start point** restores the region and tile you entered from. To preserve a building for later experiments, save a sandbox checkpoint while on the test map.
- The same tab can fully heal the player, add 10,000 orens, explore nearby, advance one hour, clear the weather and display a map summary. Save protection applies to buttons that change the save.
- **Rule switches** expose in-game developer options for invulnerability, weight limits, eating when full, instant crafting, all recipes, automatic identification, building restrictions, returning from anywhere, instant return, encounters, recruitment and marriage, unlimited interest and full map reveal. The building, exploration and relationship presets enable related switches together. Clicking a fully active preset turns off just its switches. Hover a switch to see what it changes.
- While switches are active, a yellow badge shows their count in the toolbar. Hover for the list or click to open Cheats. Switches are session-only. Loading a different save or returning from a clone to the original turns off switches enabled by Elin Kit, including invulnerability.
- **Player** can improve hunger, sleepiness, stamina, bladder, hygiene and sanity, and cleanse ether disease and ether mutations. Drag labels or use −/+ to adjust karma, fame and feat points. Negative karma makes the player a criminal. Fame is capped at 5,000 without an adventurer's license. The first increase can trigger a tutorial.
- **Companions** can fully heal all traveling companions or revive fallen companions without the usual wait or cost. The header shows the number down.
- **Damage measurement** can summon an immobile hostile dummy near the selected tile or start measuring a selected character. During measurement the target survives and its HP refills every frame. The meter shows total damage, turns, average per turn, peak and last damage. Ending measurement records the result in the console. Multiple hits per frame count together, and damage above remaining HP is capped at that HP.
- **Map and time** can make the player wait in place for 10 or 100 turns. Enemies in view or attacks can interrupt the wait. The flat test map buttons are in the same category, and **Combat** holds damage measurement.
- **Medals.** Zones hide medals that you normally find by waiting on their tile. **Collect medals here** puts every hidden medal of the current map in your bag; the button shows how many are left. **Collect medals in all zones…** saves the game, takes the hidden medals out of the current map and the saved maps of every visited zone, puts them in your bag and saves again. Zones you have never visited have no map yet, so their medals appear on the next visit. **Find zones with medals** lists the zones that still hide medals with their counts; unvisited zones are dimmed and **Go** travels to a zone. User maps have no hidden medals.
- Enable combat AI or dice logging to show the game's debug output in the console. Ordinary game messages appear alongside it while enabled. Turn logging off when finished.
- Choose a wall or fence in **Assets → Walls** and drag across the map. **Wall alignment → Auto** connects straight segments and corners and reconnects neighbors when you erase. Select a direction in the Inspector to set an individual tile's orientation.

## Create and edit on the map

- **Items.** Double-click an item thumbnail in **Assets → Items** to add it to the bag. A single click equips the placement tool. Click a tile or drag the asset onto the map to place it. Set quantity, material, blessing and enhancement under **Spawn options** in the Inspector.
- **Characters.** Double-click a character in Assets to summon it beside the player, or select it and click a tile to summon it there.
- **Terrain.** Select a floor, wall or object and drag to paint. Erase removes the object first, then the wall if the tile has no object.
- **Terrain height.** The height tool, the last tool at the bottom of the map, follows the rules of the build mode terrain tool. Hold the left mouse button on the map to flatten, raise or lower the ground in a round brush every 0.1 seconds. Drag while holding to move the brush. Hold Shift to change one step at a time; with Flatten, Shift levels the brush to the center tile immediately. Picking the tool, or clicking its chip next to the tools, opens the **Terrain height** tab next to Assets in the bottom dock, where you choose the mode and a brush radius from 1 to 12. The tab can also apply a single step to the selected tile. The world map has no editable terrain.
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

Search the **Tools** tree by action name. Run an action from its header using the arguments selected in its dropdowns, sliders and toggles. The checklist button adds a scenario step.

**Favorites** sit at the top of the **Tools** tree. Hover a page or action and click the star at the right edge of its row, or right-click the row and choose **Add to favorites**. Click a filled star to remove it. Right-click a favorite to move it up or down. The star in a page header or action form does the same.

In the bottom scenario tab, turn on recording to capture actions from the browser, Inspector and map tools. Each step can check for expected text in its result. Runs produce `run-*.json` reports. The **Console** shows action history and game warnings and exceptions. Select a row to expand the full message and stack trace.

## Files, updates and builds

- The installed mod lives in `Package/ElinDevTools` under the game installation.
- On Windows, the game data directory is `%USERPROFILE%/AppData/LocalLow/Lafrontier/Elin`. Under its `ElinDevTools/` folder, `workspace.json` stores layouts, favorites and scenarios, `run-*.json` stores reports, and `captures/` stores comparison images.
- Shortcut preferences are in `BepInEx/config/local.elin.devtools.cfg`. If a chosen key later conflicts with another binding, open the editor from Esc and assign a new one.
- After a game update, check the startup build warning. Use **Data & diagnostics → Settings & mods → Run diagnostics** to identify mismatches. The developer procedure is in `scripts/docs/game-update.md`.
- With PowerShell 7 and the .NET SDK, run `pwsh scripts/Build.ps1 -Install` from the repository root to build and install. Restart a running game to load the replacement DLL. [Source and developer documentation](https://github.com/shlifedev/Ham-Elin-Mods)
- Icons use the Windows Segoe MDL2 Assets font. Buttons fall back to text when the font is unavailable.
- The development installation kept the previous 1.0.0 DLL in `%LOCALAPPDATA%\ElinDevTools\backup`.
