# Ham Rain Guard

A personal fix for a crash when it rains. Nothing to open or press: the mod works on its own.

## What it fixes

When it rains outdoors, the game adds splash particles every 0.1 seconds. Each splash effect holds at most 1000 particles, and Unity crashes once one goes past that limit. After a long frame, such as entering a map, the game runs the missed 0.1-second updates in a row. With a speed-up that raises `Time.timeScale`, such as Cheat Engine's speedhack, there are enough of them to push the splashes past 1000.

The mod keeps each splash effect at 400 particles or fewer, and lets only the first two updates of a frame add splashes. Normal rain stays below that, so it looks the same. In heavy rain right after a long frame, a few splashes are left out.

## Settings

`BepInEx/config/ham.elin.rainguard.cfg`

| Setting | Default | Meaning |
|---|---|---|
| `ParticleBudget` | 400 | Most splash particles alive in one effect. Values above 400 (40% of the limit) are lowered to 400. |
| `SplashCallsPerFrame` | 2 | How many updates of one frame may add splashes. |

## Checking it

With the mod loaded, the BepInEx log shows `READY ... failed-hooks=0`. When splashes were held back, a line `Rain splashes held back ...` appears at most once a minute.

Removing the mod is safe: it adds nothing to saves.
