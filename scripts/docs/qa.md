# Testing Elin Kit

Run QA on Windows with PowerShell 7, the .NET SDK and Steam running. The harness copies the player executable and a save slot, links game data with junctions, and redirects save paths to the temporary player. It reads the original save and installed mod DLL without writing to either. The user's game can stay open.

## Which check to run

| Command | Coverage | When |
|---|---|---|
| `scripts/ApiCheck.ps1` | Game references and named integration points in the installed game (2,398 references and 35 named targets in the original baseline) | Every build and after a game update |
| `scripts/qa/Verify.ps1` | Original-save write blocking, unsaved progress in a clone, spawning, placement, save/reload, character damage, render capture, flooring, terrain height, travel, hidden medals in the active map and in a saved map left behind by travel, checkpoint restore and scenarios | Command or sandbox changes and game updates |
| `scripts/qa/Verify.ps1 -Suite interface` | Open every page, enumerate every catalog, learn a spell and craft a workbench | Page or catalog registration changes |
| `scripts/qa/UiShots.ps1 -Script <file>` | Screenshots, synthetic clicks and diagnostics | UI changes and game updates |

By default the harness copies the most recently written ordinary slot. Use `-SourceSlot <folder>` to select a fixture. The checks assume a character in town with bag space. Travel and crafting outcomes can vary with other saves.

Results live in `%LOCALAPPDATA%\ElinDevTools\qa-*` or `ui-*`. By default the harness keeps logs and PNGs and removes the large player and save copies. Pass `-Keep` to retain them.

## UI scenario syntax

Files under `scripts/qa/scenarios/` contain one step per line. A pipe separates fields and `#` introduces a comment. Files can mix harness steps from `scripts/qa/UiFixture.cs` and mod verbs from `src/Automation.cs`.

| Harness step | Effect |
|---|---|
| `load` | Load the save copy and wait for the world. |
| `wait\|frames` | Wait the specified frame count. Allow 20–60 frames for images. |
| `shot\|name` | Capture `name.png`. |
| `mouse\|click\|x\|y`, `rclick`, `dbl`, `move`, `drag\|x1\|y1\|x2\|y2` | Send mouse messages using player-window coordinates. |
| `key\|virtualKeyCode` | Send key-down and key-up messages. |
| `mousepos` | Log the pointer position reported by the engine. |

| Additional harness step | Effect |
|---|---|
| `assert-rule\|field\|0·1` | Check the expected value of a CoreDebug boolean switch. |
| `assert-status\|text` | Look for a substring in the editor's last Korean source status message. |
| `assert-pc\|karma·fame·feat·sleepiness·hungerphase·corruption\|value` | Check the exact player value. |
| `remember-turns`, `assert-turns\|minimum` | Record elapsed player turns and check how many have passed. |
| `assert-meter\|minimum` | Require at least this much cumulative damage. |
| `plant-medal` | Put one hidden medal on the player tile so the medal buttons have something to collect. |
| `end-drama\|maxFrames` | Dismiss the tutorial dialog if it appears before the frame limit. |
| `assert-living\|id\|count`, `assert-origin`, `assert-flat`, `assert-wall\|dx\|dz\|direction` | Check living counts, return coordinates (wait up to 600 frames), the flat map or wall alignment. |

| Mod verb | Effect |
|---|---|
| `open`, `close`, `home` | Open or close the editor, or show the home page. |
| `go\|pageId` | Open a tool page. |
| `tab\|left\|n`, `tab\|bottom\|n`, `dock\|left\|bottom\|right`, `scale\|factor`, `icon\|size` | Select tabs, set dock visibility (0/1), scale the UI or size icons. |
| `kind\|type`, `facet\|category`, `query\|text` | Filter the asset browser. |
| `asset\|type\|id`, `use` | Select an asset as the brush or run its double-click action. |
| `pc`, `card\|chara\|id`, `card\|thing\|id`, `bagitem\|id`, `tile\|dx\|dz` | Select the player, a map entity, a bag item or a player-relative tile. |
| `tool\|name`, `act\|dx\|dz`, `menu\|dx\|dz` | Switch tool, act on a tile or open its context menu. |
| `picker\|catalogId\|current`, `assetmenu`, `gate`, `dismiss` | Open the picker, asset menu or save gate, or dismiss the popup. |
| `unlock` | Permit original-slot writes for this session in the isolated copy. |
| `capture\|0·1` | Simulate the pointer over a dock to capture input during a test. |
| `do\|commandId\|args…` | Run a registered command. |
| `fold\|key\|0·1`, `filter\|text` | Set section fold state or filter the tool tree. |
| `state` | Report tool, selection, brush, popup, dock width and last status message. |

The verbs call the same handlers as the UI. For example, `act` calls `SceneAct` and `use` calls `QuickUse`.

| Scenario | Coverage |
|---|---|
| `update-smoke.txt` | Self-test and six representative screenshots after a game update |
| `screens.txt` | 25 screenshots from title to the major panels |
| `tools.txt` | Map tools, multiple asset types and 125% scale |
| `quick-panels.txt` | Weather and travel buttons, NPC Inspector |
| `input.txt` | Drag three dock boundaries and open the asset context menu |
| `languages.txt` | Open from the system menu, switch four game languages, load additional translations, bind/clear/cancel a shortcut and open with the new key |
| `terrain-height.txt` | Terrain height tool, bottom-dock tab and palette chip, raising and flattening near the player, English labels |
| `cheat-tree.txt` | Nested cheat pages in the tool tree, a category page with folded command forms, collecting a planted hidden medal, the medal zone list, the terrain height tab and English labels |
| `docking.txt` | Column bounds, divider dragging, width persistence, split orientation, docking into an empty second column, 100% and 125% scale and bottom map tools |
| `cheats.txt` | Cheats dock, every tile on the flat map, wall placement/fast drag/erase alignment, hostile versus friendly characters, individual and grouped rule switches and reset, combat logging, karma, fame, feat points, survival stats, ether disease, companion healing/recruitment/death/revival, waiting turns, dummy damage, English and Japanese captures, automatic switch reset after reload, save/reload and return to the entry tile |

`mouse` coordinates depend on window size. The `gesture` steps calculate coordinates from the current dock or map-tool position before sending mouse messages.

## Limits and screenshot review

- Synthetic mouse messages reach IMGUI but do not move `Input.mousePosition`. Verify physical hover, tile hit testing, map drop targets, clicks through to game windows, and the transition between docks and the viewport in a live game. `act` supplies a tile directly.
- Korean IME composition in search fields, other PCs and mod sets, and systems missing the icon font require separate checks.
- Unity skips rendering and `OnGUI` in a hidden window. `UiShots.ps1` places its window off-screen without focus. `Verify.ps1` runs hidden and its captures can be black.
- The isolated player loads other installed mods. Check the source of red error banners, including unrelated patch failures and rejected user-folder copies. Inspect glyphs, thumbnails, clipping, overlap, selection and hover colors, and popup placement.
- Compare the status bar with the text after `=>` in `ui.log`. The script returns a nonzero exit code on `ERROR` or `FAILED`. Report manual checks separately from automated results.

## Cleanup and known behavior

An active QA folder contains junctions and hard links into the game installation. The harness detaches junctions on exit. After an interrupted run, use `Clear-QaRun <folder>` from `scripts/qa/QaCommon.ps1`. It warns and skips cleanup when links remain. Removing a hard link leaves the game file intact.

- The interface suite actually crafts a workbench. On first craft, the tutorial fairy can interrupt. The harness closes that dialog and retries. `Tutorial dialogue ended by the test` and `retry 1` are expected when the run ends in `PASS`.
- If the save lists an unavailable mod (such as the old package ID `local.elin.devtools`), Modding Kit shows a missing-mod confirmation after loading. It blocks cloning. Both harnesses dismiss that dialog as the player would by continuing and log `Missing-mod warning dismissed`. Other dialogs remain open.
- `cheats.txt` increases fame, which can trigger a first-time tutorial. An open dialogue can postpone travel. The scenario uses `end-drama` before reload. `DRAMA ended by the test` is expected.
- An unfocused test window does not advance turns on its own. The interface suite uses `capture|1` to exercise the `AllowActionInput` path that advances a pending AI turn while the editor owns input.
- To test the version warning, run `pwsh scripts/Build.ps1 -OutputPath scripts/out/mismatch/ElinDevTools.dll -TestMvid 00000000-0000-0000-0000-000000000001` and pass the resulting DLL to `UiShots.ps1 -Dll`. Keep the mismatch build out of the game installation.
