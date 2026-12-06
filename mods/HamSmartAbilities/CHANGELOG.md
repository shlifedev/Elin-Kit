# Changelog

Player-facing changes to Ham Smart Crafting, newest first, in one section per `<major>.<minor>` series. Add new entries to the top section. Each Steam Workshop release gets the next patch number, and the entries added since the previous release become its change note on the item's **Change Notes** tab. See [release notes](../../scripts/docs/release.md#release-notes) for the format.

## 1.0

### Settings
- The switches of the mod are in the game's Esc menu under **Ham > Smart Crafting**: craftable first, the question before a batch that could kill the character, and stopping processing before stamina runs out.

### Smart Craft
- New ability **Smart Craft**, always known, next to Quick Craft. It opens one window with the recipes of every crafting station on the current map, plus the ones you can make by hand.
- Its icon is the Quick Craft hammer on a red stone, so you can tell the two apart in the list and on the hot bar.
- You craft at a station from where you stand, as long as you could walk to it. Stations you carry and that work from the bag count too.
- A sidebar lists every station and category with its picture. Stations that are not on the map, or that you cannot walk to, stay listed in red, so you can see what is missing.
- Star a station or category to keep it under **Favorites** at the top of the sidebar.
- Sawmills, looms and other processing stations open the game's own processing window from the same sidebar, so you can switch between them without walking.
- **Craftable first** moves the recipes you can make right now to the top and groups the rest under **Cannot craft**.
- Search recipes by product or ingredient name.
- Click a missing ingredient to jump to its recipe, then go back with one click.

### Stamina warnings
- Every crafting window shows your stamina and warns when the chosen quantity would drain it and cost HP, or could kill the character from overwork.
- **Safe** sets the largest quantity that keeps stamina at zero or above.
- A batch that could kill the character asks for confirmation first.
- Repeated processing at a sawmill, loom and similar stations stops before stamina goes below zero.
