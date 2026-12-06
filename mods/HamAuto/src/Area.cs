using System.Collections.Generic;
using UnityEngine;

namespace HamAuto {
    // Marking an area: hold the area key and left-click a tile, move the pointer, and left-click
    // again. Every target in the rectangle is shown before anything happens, and what the player
    // made is shown as protected. The work is then one WorkJob over those tiles.
    internal static class Area {
        enum Mode { Work, Plow, Dig, Build }

        internal const int Target = 1, Guarded = 2;
        internal static bool Selecting;
        static bool scripted;                                   // marked by the QA entry: the pointer does not move the corner
        static Point first, last;
        static Thing tool;
        static Mode mode;
        static int count, guarded, releaseFrame = -10, shownX = -1, shownZ = -1;
        static readonly List<int> marks = new List<int>();      // x, z, kind for every marked tile
        static readonly Point temp = new Point();

        internal static void Cancel() {
            Selecting = false;
            marks.Clear();
        }

        static bool Usable() {
            return Auto.Ready() && Plugin.Hooked("AM_Adv.SetPressedAction") && EClass.scene.actionMode == ActionMode.Adv
                && !EClass.ui.isPointerOverUI && EClass.ui.layers.Count == 0 && !EInput.isInputFieldActive;
        }

        static bool KeyHeld() {
            var key = Plugin.Instance.AreaKey.Value;
            return key != KeyCode.None && Input.GetKey(key);
        }

        // Harmony prefix on AM_Adv.SetPressedAction: a click that marks an area must not also move the character.
        static bool BlockClick() {
            try {
                if (Selecting || Time.frameCount <= releaseFrame + 1) return false;
                return !(KeyHeld() && Input.GetMouseButtonDown(0) && Usable());
            } catch { return true; }
        }

        static Point Pointer() {
            var hit = EClass.scene.mouseTarget;
            if (hit == null || !hit.isValid || hit.pos == null || !EClass._map.bounds.Contains(hit.pos.x, hit.pos.z)) return null;
            return hit.pos;
        }

        internal static void Tick() {
            if (!Selecting) {
                if (KeyHeld() && Input.GetMouseButtonDown(0) && Usable()) {
                    var at = Pointer();
                    if (at != null) Begin(at);
                }
                return;
            }
            if (!Usable() && !EClass.ui.isPointerOverUI) { Cancel(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) || !ReferenceEquals(EClass.pc.Tool, tool)) {
                releaseFrame = Time.frameCount;
                Cancel();
                return;
            }
            if (scripted) { Draw(); return; }
            var pointer = EClass.ui.isPointerOverUI ? null : Pointer();
            if (pointer != null) Extend(pointer);
            Draw();
            if (Input.GetMouseButtonDown(0) && pointer != null) {
                releaseFrame = Time.frameCount;
                Confirm();
            }
        }

        // First corner. Also the entry for the QA harness.
        internal static void Begin(Point at, bool fromScript = false) {
            scripted = fromScript;
            tool = EClass.pc.Tool;
            mode = ModeFor(tool);
            first = at.Copy();
            last = at.Copy();
            shownX = -1;
            Selecting = true;
            releaseFrame = Time.frameCount;
            Refresh();
        }

        // Opposite corner. The longest side is limited so a slip of the pointer cannot mark half the map.
        internal static void Extend(Point at) {
            int max = Plugin.Instance.AreaMaxSide.Value - 1;
            int x = Mathf.Clamp(at.x, first.x - max, first.x + max), z = Mathf.Clamp(at.z, first.z - max, first.z + max);
            if (x == shownX && z == shownZ) return;
            last.Set(x, z);
            Refresh();
        }

        static void Refresh() {
            shownX = last.x; shownZ = last.z;
            marks.Clear();
            count = guarded = 0;
            var map = EClass._map;
            int x0 = Mathf.Min(first.x, last.x), x1 = Mathf.Max(first.x, last.x), z0 = Mathf.Min(first.z, last.z), z1 = Mathf.Max(first.z, last.z);
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) {
                if (!map.bounds.Contains(x, z)) continue;
                TaskPoint task;
                int kind = Check(mode, map, x, z, out task);
                marks.Add(x); marks.Add(z); marks.Add(kind);
                if (kind == Target) count++; else if (kind == Guarded) guarded++;
            }
        }

        // The marks are drawn with the game's own tile guides, which it clears every frame.
        static void Draw() {
            for (int i = 0; i < marks.Count; i += 3) Mark(marks[i], marks[i + 1], marks[i + 2]);
        }

        // One tile mark for this frame: a target, something protected, or a plain outline.
        internal static void Mark(int x, int z, int kind) {
            var guide = EClass.screen.guide;
            if (guide == null) return;
            temp.Set(x, z);
            // The tile numbers are the game's own: valid, invalid and plain outline.
            float tile = kind == Target ? (int)HitResult.Valid : kind == Guarded ? (int)HitResult.Invalid : (int)HitResult.Outline;
            var pass = temp.cell.HasBlock ? guide.passGuideBlock : guide.passGuideFloor;
            pass.Add(temp, tile, 0.3f);
        }

        internal static string Status() {
            if (Selecting) {
                string line = guarded > 0 ? AutoText.T("영역 지정 · 대상 {0}곳 · 보호 {1}곳", count, guarded) : AutoText.T("영역 지정 · 대상 {0}곳", count);
                return line + "\n" + AutoText.T("좌클릭으로 시작, 우클릭이나 Esc로 취소");
            }
            if (Auto.Active == null && KeyHeld() && Usable())
                return AutoText.T("영역 지정 준비") + "\n" + AutoText.T("누른 채 좌클릭하면 시작 모서리를 정한다");
            return null;
        }

        // Second corner: start the work. Also the entry for the QA harness.
        internal static string Confirm() {
            if (!Selecting) return "ERROR no area is being marked";
            int x0 = Mathf.Min(first.x, last.x), x1 = Mathf.Max(first.x, last.x), z0 = Mathf.Min(first.z, last.z), z1 = Mathf.Max(first.z, last.z);
            int targets = count;
            var used = mode;
            Cancel();
            if (targets == 0) { Indicator.Flash(AutoText.T("영역 안에 대상이 없다")); return "nothing to do"; }
            var pc = EClass.pc;
            var job = new WorkJob {
                Pick = (map, x, z) => { TaskPoint task; return Check(used, map, x, z, out task) == Target ? task : null; },
                X0 = x0, Z0 = z0, X1 = x1, Z1 = z1, Tool = pc.Tool, Hp = pc.hp
            };
            if (used == Mode.Build) job.Before = Prepare;
            Auto.Start(job);
            return "area " + used + " " + x0 + "," + z0 + " - " + x1 + "," + z1 + " targets=" + targets;
        }

        internal static string Describe() {
            return Selecting ? "marking mode=" + mode + " targets=" + count + " guarded=" + guarded : "not marking";
        }

        static Mode ModeFor(Thing held) {
            if (held == null) return Mode.Work;
            if (held.HasElement(286)) return Mode.Plow;     // farming: a hoe
            if (held.HasElement(230)) return Mode.Dig;      // digging: a shovel
            if (!held.trait.IsTool && EClass.pc.held == held && HotItemHeld.recipe != null) return Mode.Build;
            return Mode.Work;
        }

        static int failures;

        // The game's own checks can fail on an unusual tile. Such a tile is no target, and the rest of the area still works.
        static int Check(Mode kind, Map map, int x, int z, out TaskPoint task) {
            try { return Classify(kind, map, x, z, out task); }
            catch (System.Exception e) {
                task = null;
                if (failures++ < 5) Plugin.Warn("Area tile " + x + "," + z + " mode=" + kind + " failed: " + e);
                return 0;
            }
        }

        // What one tile is for the held tool: nothing, a target with its task, or something the player made.
        static int Classify(Mode kind, Map map, int x, int z, out TaskPoint task) {
            task = null;
            var cell = map.cells[x, z];
            var pc = EClass.pc;
            bool protect = Plugin.Instance.ProtectOwned.Value;
            var point = new Point(x, z);
            switch (kind) {
                case Mode.Plow: {
                    // The game's own check rules out water, objects and fields. A wall, and ground that
                    // is not soil, it finds out only while the hoe swings, so those are checked here.
                    var plow = new TaskPlow { pos = point };
                    if (cell.HasBlock || plow.GetHitResult() != HitResult.Valid) return 0;
                    var ground = cell.HasBridge ? cell.sourceBridge : cell.sourceFloor;
                    if (!ground.tag.Contains("soil")) return 0;
                    task = plow;
                    return Target;
                }
                case Mode.Dig: {
                    if (cell.HasBlock) return 0;
                    var dig = new TaskDig { pos = point, mode = TaskDig.Mode.RemoveFloor };
                    if (dig.GetHitResult() != HitResult.Valid) return 0;
                    if (protect && (cell.isModified || cell.IsFarmField)) return Guarded;
                    dig.SetTarget(pc);
                    if (dig.IsTooHard || EClass._zone.IsCrime(pc, dig)) return 0;
                    task = dig;
                    return Target;
                }
                case Mode.Build: {
                    if (pc.held == null || HotItemHeld.recipe == null) return 0;
                    // Seeds go on plowed ground that has nothing growing on it.
                    if (pc.held.trait is TraitSeed && (!cell.IsFarmField || cell.HasObj)) return 0;
                    // The game's checks for a held item read the owner of the task, which a click sets before it asks.
                    var build = new TaskBuild { recipe = HotItemHeld.recipe, held = pc.held, pos = point, owner = pc };
                    var result = build.GetHitResult();
                    if (result != HitResult.Valid && result != HitResult.Warning) return 0;
                    task = build;
                    return Target;
                }
            }
            if (cell.HasBlock) {
                if (!TaskMine.CanMine(point, pc.Tool)) return 0;
                if (protect && cell.isModified) return Guarded;
                var mine = new TaskMine { pos = point };
                mine.SetTarget(pc);
                if (mine.IsTooHard || EClass._zone.IsCrime(pc, mine)) return 0;
                task = mine;
                return Target;
            }
            if (!cell.HasObj || (!cell.isSeen && !Plugin.Instance.UnseenTargets.Value)) return 0;
            var harvest = TaskHarvest.TryGetAct(pc, point);
            if (harvest == null || harvest.mode != BaseTaskHarvest.HarvestType.Obj) return 0;
            // A crop the player sowed counts as a target once it can be harvested, and not before.
            // Only the plant record tells a sown crop from a wild one: digging next to a wild plant also marks its tile as changed.
            if (protect && map.TryGetPlant(cell) != null && !cell.CanHarvest()) return Guarded;
            harvest.SetTarget(pc);
            if (harvest.IsTooHard || EClass._zone.IsCrime(pc, harvest)) return 0;
            task = harvest;
            return Target;
        }

        // The game places a held item through its build mode, which must know the task about to run.
        static void Prepare(TaskPoint task) {
            var build = task as TaskBuild;
            if (build == null) return;
            var mode = ActionMode.Build;
            mode.bridgeHeight = -1;
            mode.recipe = build.recipe;
            mode.mold = build;
            mode.SetAltitude(build.recipe.tileType.AltitudeAsDir ? build.recipe._dir : mode.altitude);
        }
    }
}
