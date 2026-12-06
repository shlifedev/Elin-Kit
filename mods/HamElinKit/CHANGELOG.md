# Changelog

Player-facing changes to Elin Kit, newest first, in one section per `<major>.<minor>` series. Add new entries to the top section. Each Steam Workshop release gets the next patch number, and the entries added since the previous release become its change note on the item's **Change Notes** tab. See [release notes](../../scripts/docs/release.md#release-notes) for the format.

## 2.1

### Esc menu
- Elin Kit moved into **Ham**, a submenu of the Esc menu that Ham mods share: **Esc → Ham → Elin Kit**.

### Cheats
- Cheats are grouped by category under **Workspace → Cheats** in the Tools tree. Click Cheats to see every category, or one category to see only that one.
- **Medals**: collect the hidden medals of the current map, or of every zone you have visited. A list shows the zones that still hide medals, with a button to travel there.
- **Rule switches**: the game's developer options for invulnerability, weight limits, instant crafting, all recipes, building restrictions, returning from anywhere, encounters, recruitment and marriage, map reveal and more, with presets for building, exploring and relationships. A toolbar badge shows how many are on. They turn off when you load another save.
- **Player**: refill survival needs, cure ether disease and mutations, and set karma, fame and feat points.
- **Companions**: heal every companion or revive fallen ones without the wait or cost.
- **Combat**: a damage meter with a summonable training dummy, showing total, per-turn average, peak and last damage.
- **Map and time**: wait in place for 10 or 100 turns.
- **Debug logs**: show the game's combat AI and dice logs in the console.

### Map editing
- **Terrain height** tool with build mode rules: hold on the map to flatten, raise or lower the ground in a round brush. Its mode and brush radius are in the new **Terrain height** tab next to Assets.

### Tools panel
- The Tools panel is organized by what you want to do: pick Home, Items, Characters, Map, World, Base, Display or Data on the left to list its pages with a short description of each. **All** keeps the former tree, and search still finds any page or action.
- **Page views**: Home & residents, Quests, Shops, Factions & faith, Bags & equipment, Feats & conditions and Spells show a view of their own in the Inspector, which takes the page name as its title. The command forms are one click away.
- **Windows**: open any page in its own window from its row, the right-click menu or the page view, and keep several open while you work. Press Esc to close a window you clicked.
- Favorites moved from the top of the tree to their own category, the first on the left. Cheats are now under **Home → Cheats**.

### Dedicated windows
- **Base management**: base level, ranking and experience, money, food and knowledge with steppers, a sortable resident table, policies with Admin Points, and research. Away from home it offers to travel to each of your bases.
- **Quest journal**: running quests by type with search and details, the zone's request board with accept buttons, and the game's quest list.
- **Shops and economy**: the zone's merchants with their stock as a table or grid, restock and invest buttons, and the zone's development.
- **Factions and guilds**: every faction with its relation bar and guild rank and contribution, adjustable on the selected row.
- **Faith**: your god, piety and prayer state, and a card for each god with a Convert button that asks first.
- **Bags and equipment**: the player's, a character's or a tile's items as a grid, containers you can open, an equipment strip, and move, equip and drop actions.
- **Feats and conditions**: a character's feats, attributes, skills and conditions with search, steppers and a duration slider.
- **Spells and abilities**: a spellbook with refill, cast, cooldown and grant or revoke controls for the player or the selected character.

### Tools tree
- **Favorites** are always at the top of the Tools tree. Hover a page or action and click the star at the end of its row, or right-click the row, to add or remove it. Right-click a favorite to move it up or down.

### Fixes
- Selecting a character with a negative attribute in the Inspector changed it to 0 in the save.
- Many action names and result lines showed garbled text in languages other than Korean, such as "Strength and strength." for changing a faction relation.
- Remove from favorites and the favorites hint showed wrong text in every language other than Korean.
- Quick value buttons in number rows are hidden rather than cut off in narrow docks.

## 2.0

- Visual editor that opens inside Elin, replacing the form-based 1.0: asset browser, map tools, Inspector, Hierarchy, save sandbox, scenarios, game data tables and console.
