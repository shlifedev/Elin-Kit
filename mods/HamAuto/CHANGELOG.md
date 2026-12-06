# Changelog

Player-facing changes to Ham Auto Explore & Work, newest first, in one section per `<major>.<minor>` series. Add new entries to the top section. Each Steam Workshop release gets the next patch number, and the entries added since the previous release become its change note on the item's **Change Notes** tab. See [release notes](../../scripts/docs/release.md#release-notes) for the format.

## 0.1

### Explore
- Press **L** to explore: the character walks to the nearest place it has not seen until the map is explored.
- On the way it picks up items, fights, opens containers, disarms traps, uses shrines, rests when hurt and eats when hungry. Each has its own switch.
- **Shift+L** switches gathering and vein mining while exploring, and **Ctrl+L** switches item pickup.
- **,** and **.** walk to the stairs down and up.
- Exploring can take the stairs down when a floor is done. This is off at first.

### Repeat
- Hold **Left Shift** while you start mining or harvesting, and the character continues with the nearest target of the same kind: the same wall and material, or a plant of the same family, so any tree after a tree. A switch limits this to one species.
- While you hold the key and point at a target, a cue beside the pointer counts the targets the repeat would take, and they are marked on the map.
- The repeat reaches 30 tiles from the first target, up to 100 in the settings, and includes targets in places the character has not seen yet. A switch leaves those out.
- A target that fails is tried once more before the job ends.

### Areas
- Hold **Left Alt** and left-click to mark an area, then left-click again to work on everything in it with the tool or item in hand: mine, harvest, plow, dig, sow or place.
- The targets are highlighted before anything starts, and what you built or sowed is shown as protected.

### Farming
- A plant under the pointer shows its growth stage, the days until harvest and whether it is watered.
- The examine key on a plant you sowed shows the seed it grew from.
- Fertilizer lets a picked fruit tree on a field bear fruit again. This can be switched off.

### Control and safety
- One line on the game's progress gauge under the character shows what the mod is doing, how much is done and why it stopped. The game's message log keeps the reason.
- Click the map, press a movement key or press Esc to stop any job.
- Jobs stop on their own when stamina or health runs low or when the character is overweight.
- When an enemy that is after you comes into view during repeating or area work, the character fights it and then goes back to the work. A switch makes the work stop instead.
- Walls and floors you built and plants you sowed are left alone, and a job never continues into a crime.
- One settings menu has every switch, limit and key. It is in the game's Esc menu under **Ham > Auto Explore & Work**, the submenu that Ham mods share.
- Every key can be changed there. The keys that start something take a combination such as **Shift+L**, and the key dialog has buttons to clear the key and to cancel.
