# Changelog

Changes to Ham Rain Guard, newest first, in one section per `<major>.<minor>` series. The mod is for personal use and has no Workshop item.

## 1.0

- Keeps each rain splash effect at 400 particles or fewer, and lets only the first two 0.1-second updates of a frame add splashes. This stops the crash in `ParticleSystem.Emit` when it rains, which a speed-up such as Cheat Engine's speedhack makes likely.
