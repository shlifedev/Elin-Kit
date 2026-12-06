# Using Ham Smart Crafting

The mod adds the **Smart Craft** ability. Your character always knows it. Find it in the ability list next to **Quick Craft** and use it like any other ability, or drag it to the hot bar. Its icon is the Quick Craft hammer on a red stone. Like Quick Craft, it works on local maps and not on the world map.

The mod supports English, Japanese, Simplified and Traditional Chinese, Korean, German, Spanish, French, Brazilian Portuguese, Russian, Turkish and Vietnamese, and follows the game language. Other language packs see English. The reference game version is EA 23.362 Patch 1.

## The window

Smart Craft opens the game's crafting window with one extra panel on the left.

| Part | What it does |
|---|---|
| Sidebar | **All**, every crafting station, every processing station and every category of the current map, each with a small picture: the station itself, or a product of the category. Click a row to show its recipes. Click the star left of a row to keep it under **Favorites** at the top. |
| Recipe list | The recipes of the selected row. Each recipe names the station that makes it. |
| Product panel | The game's own panel: ingredients, quantity and the **Craft** button, plus the station line and the stamina warning. |

Type in the search box to filter recipes by product or ingredient name.

**Craftable first**, above the list, moves the recipes you can make right now to the top. The others stay visible under **Cannot craft**. Clear the box to list everything in the game's order.

## Favorites

Every station and category row has a faint star on its left. Click it to add the row to **Favorites**, a group at the top of the sidebar, and click it again to remove it. A favorite row works like the original: a crafting station or category shows its recipes, and a processing station opens its window.

Favorites are shared by all your saves. On a map that has neither the station nor a recipe for it, a starred station is not listed, and it returns on the maps that do.

## Stations

You craft from where you stand. The mod uses a station when your character could walk to it, however far away it is. The sidebar shows the walking distance in tiles. When the map has several stations of one kind, the nearest one you can reach is used.

| Sidebar status | Meaning |
|---|---|
| a number of tiles | The station is on this map and you can walk to it. |
| **Inventory** | You carry the station and it works from the bag. |
| **No path** (red) | The station is on this map, but something blocks the way, such as walls or water. Its recipes are listed and cannot be crafted. |
| **None** (red) | You know recipes for this station, but the map has none. |

Ingredients come from the same places as in the game's crafting window, including containers when **Use Stocked Ingredients** is on.

## Processing stations

Sawmills, looms, stonecutters and similar stations do not have recipe lists. Click one under **Processors** to open the game's processing window for it. The sidebar stays beside that window, so you can move from one station to the next, or back to the recipes, without walking.

## Missing ingredients

When an ingredient is missing and something on this map can make it, its slot shows a hammer. Click the hammer, or the empty slot, to jump to that recipe. If a processing station makes it, that station opens. **Back** at the top of the product panel returns to the recipe you came from.

## Stamina warnings

Crafting costs stamina once per item. When stamina is below zero, each further item costs HP, and a long batch can kill the character. The mod shows this before you start, in this window and in every other crafting window of the game.

- The product panel shows your current stamina.
- An orange line tells you from which item the batch starts to cost HP and how much damage to expect.
- A red line tells you at which item the character could die.
- **Safe** sets the largest quantity that keeps stamina at zero or above.
- Starting a batch that could kill the character asks for confirmation.
- At processing stations the game repeats until the ingredients run out. The mod stops the repetition before stamina goes below zero and says so in the log.

The forecast uses the worst case for feats that randomize stamina use, so the real cost can be lower.

## Settings

Press **Esc** and open **Ham > Smart Crafting** for the three switches, all on by default. **Ham** is a submenu that Ham mods share. The same switches and the list of favorites are in `BepInEx/config/ham.elin.smartabilities.cfg`.

| Setting | Effect |
|---|---|
| `CraftableFirst` | The state of the **Craftable first** box. |
| `ConfirmLethalCraft` | Ask before a batch that could kill the character. |
| `StopProcessingBeforeExhaustion` | Stop repeated processing before stamina goes below zero. |
| `Favorites` | The starred sidebar rows. The stars in the window edit it. |

## Removing the mod

You can remove the mod at any time. Saves made with it still load, and the ability disappears from the list. If Smart Craft sits on the hot bar, take it off before you remove the mod: without the mod that slot shows a different ability.
