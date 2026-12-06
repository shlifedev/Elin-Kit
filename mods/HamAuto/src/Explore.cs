using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HamAuto {
    // Exploring: walk to the nearest place the character has not seen, and on the way pick up
    // items, open containers, disarm traps, use shrines, fight, rest and eat, each as its switch
    // allows. Every step is an act of the game (AI_Goto, GoalAutoCombat, AI_OpenLock ...), so it
    // costs the same time and gives the same results as doing it by hand.
    internal sealed class ExploreJob : Job {
        enum Step { None, Walk, Item, Chest, Trap, Shrine, Gather, Stairs, Fight, Rest, Eat }

        struct Find {
            internal Step Step;
            internal int X, Z;
            internal Thing Thing;
            internal TaskPoint Task;
        }

        const int MaxTries = 4;
        static int[] walked, looked;
        static int stamp;
        static readonly Queue<int> queue = new Queue<int>();
        static readonly string[] VeinCategories = { "ore", "gem", "crystal" };

        internal static bool ForceFog, ForceAway;            // set by the QA entry: treat the map as one with fog, or as one away from home
        internal int Picked, Opened, Floors;
        internal bool ChangingZone;                          // the job itself is taking the stairs
        Step step;
        int target = -1, lastHp, foeHp, fightHp, restHp, restMana, restFails, scanFrame, idleFrame;
        Chara foe;
        Thing lockTarget, walkItem;
        int walkItemNum;
        readonly HashSet<int> skip = new HashSet<int>();     // tiles this job gave up on
        readonly HashSet<int> stalled = new HashSet<int>();  // hostiles a fight could not reach
        readonly Dictionary<int, int> tries = new Dictionary<int, int>();
        HashSet<string> ignored;
        string ignoredSource;

        internal override string Status() {
            string what;
            switch (step) {
                case Step.Item: what = "줍기"; break;
                case Step.Chest: what = "상자"; break;
                case Step.Trap: what = "함정"; break;
                case Step.Shrine: what = "제단"; break;
                case Step.Gather: what = "채집"; break;
                case Step.Stairs: what = "계단"; break;
                case Step.Fight: what = "전투"; break;
                case Step.Rest: what = "휴식"; break;
                case Step.Eat: what = "식사"; break;
                default: what = "이동"; break;
            }
            return AutoText.T("탐험 · {0} · 주운 것 {1}개", AutoText.T(what), Picked)
                + "\n" + AutoText.T("지도 클릭, 이동, Esc로 멈춘다");
        }

        internal override string Summary(string reason) {
            return AutoText.T("탐험 끝 · 주운 것 {0}개 · {1}", Picked, reason);
        }

        // The job moved to another floor by the stairs it took itself.
        internal void EnterZone() {
            ChangingZone = false;
            ZoneUid = EClass._zone.uid;
            Floors++;
            Current = null;
            step = Step.None;
            target = -1;
            skip.Clear();
            stalled.Clear();
            tries.Clear();
            lastHp = EClass.pc.hp;
        }

        internal override void Tick() {
            var pc = EClass.pc;
            var plugin = Plugin.Instance;
            var ai = pc.ai;
            // Asleep, paralyzed or in a menu: nothing to decide until the character can act again.
            if (pc.IsDisabled || EClass.ui.layers.Count > 0) return;
            if (ai is GoalEndTurn && ai.IsRunning) return;
            if (lastHp == 0) lastHp = pc.hp;
            if (pc.hp < lastHp) stalled.Clear();
            lastHp = pc.hp;
            int stopHp = plugin.ExploreStopHpPercent.Value;
            if (stopHp > 0 && pc.hp * 100 < pc.MaxHP * stopHp) { Auto.Stop("체력이 낮다"); return; }

            bool busy = Current != null && ReferenceEquals(ai, Current) && ai.IsRunning;
            if (!(busy && step == Step.Fight) && Time.frameCount - scanFrame >= 10) {
                scanFrame = Time.frameCount;
                var hostile = Hostile();
                if (hostile != null) {
                    if (!plugin.ExploreFight.Value || pc.IsCriticallyWounded()) { Auto.Stop("적이 나타났다", hostile.Name); return; }
                    Fight(hostile);
                    return;
                }
            }
            if (busy) {
                // Walking toward a place that has come into view in the meantime: choose again.
                if (step != Step.Walk || target < 0 || !Seen(target)) return;
            } else if (Current != null && !pc.HasNoGoal && ai.IsRunning && !ReferenceEquals(ai, Current)) {
                Auto.Stop("다른 행동을 시작했다");
                return;
            } else if (Current != null) {
                Finished();
                Current = null;
            }
            Decide();
        }

        static bool Seen(int index) {
            int size = EClass._map.Size;
            return EClass._map.cells[index % size, index / size].isSeen;
        }

        // The act this job started has ended.
        void Finished() {
            var pc = EClass.pc;
            switch (step) {
                case Step.Fight:
                    // A hostile the fight could not hurt, for example behind bars, is left alone until it hurts the character.
                    if (foe != null && !foe.isDead && foe.ExistsOnMap && foe.hp >= foeHp && pc.hp >= fightHp) stalled.Add(foe.uid);
                    foe = null;
                    break;
                case Step.Rest:
                    if (pc.hp <= restHp && pc.mana.value <= restMana) restFails++; else restFails = 0;
                    break;
                case Step.Eat: {
                    // Eating takes the food in hand. Take the tool back.
                    var held = EClass.player.currentHotItem as HotItemHeld;
                    if (held != null && held.Thing != null && !held.Thing.isDestroyed && pc.held != held.Thing) pc.HoldCard(held.Thing);
                    break;
                }
                case Step.Chest:
                    if (lockTarget != null && lockTarget.c_lockLv > 0) skip.Add(Index(lockTarget.pos));
                    lockTarget = null;
                    break;
                case Step.Gather:
                    if (Current.status == AIAct.Status.Success) Done++; else if (target >= 0) skip.Add(target);
                    break;
                case Step.Item:
                    // Stepping on the tile lets the game pick the item up before this job asks for it.
                    if (walkItem != null && (walkItem.isDestroyed || walkItem.GetRootCard() == pc)) { Picked += walkItemNum; Done++; }
                    break;
            }
            walkItem = null;
            step = Step.None;
        }

        void Decide() {
            var pc = EClass.pc;
            var plugin = Plugin.Instance;
            if (Safety.Overweight()) { Auto.Stop("짐이 너무 무겁다"); return; }
            if (TryRest() || TryEat()) return;
            Find found;
            if (!Scan(out found)) {
                if (plugin.ExploreDescend.Value && TryStairs(true)) return;
                // The game marks tiles as seen a moment after the character moves. Look once more before giving up.
                if (idleFrame == 0) idleFrame = Time.frameCount;
                if (Time.frameCount - idleFrame >= 30) Auto.Stop("더 탐험할 곳이 없다");
                return;
            }
            idleFrame = 0;
            int index = found.X + found.Z * EClass._map.Size;
            var at = new Point(found.X, found.Z);
            int gap = pc.pos.Distance(at);
            switch (found.Step) {
                case Step.Walk:
                    if (gap <= 1) { skip.Add(index); return; }
                    Go(Step.Walk, at, 1, index);
                    return;
                case Step.Item:
                    if (gap > 1) {
                        walkItem = found.Thing;
                        walkItemNum = found.Thing.Num;
                        Go(Step.Item, at, at.cell.blocked ? 1 : 0, index);
                        return;
                    }
                    if (!Take(found.Thing)) skip.Add(index);
                    EClass.player.EndTurn(false);
                    return;
                case Step.Chest: {
                    if (gap > 1) { Go(Step.Chest, at, 1, index); return; }
                    var chest = found.Thing;
                    if (chest.c_lockLv > 0) {
                        lockTarget = chest;
                        Start(Step.Chest, index, new AI_OpenLock { target = chest });
                        return;
                    }
                    int before = Picked;
                    foreach (var item in chest.things.ToList()) if (Wanted(item)) Take(item);
                    if (Picked > before) Opened++;
                    skip.Add(index);
                    EClass.player.EndTurn(false);
                    return;
                }
                case Step.Trap: {
                    if (gap > 1) { Go(Step.Trap, at, 1, index); return; }
                    var trap = (TraitTrap)found.Thing.trait;
                    Bump(index);
                    // The same roll as the game's own disarm act: a failed attempt can set the trap off.
                    if (!trap.TryDisarmTrap(pc) && pc.Evalue(1656) < 3 && EClass.rnd(2) == 0) trap.ActivateTrap(pc);
                    EClass.player.EndTurn(false);
                    return;
                }
                case Step.Shrine: {
                    if (gap > 1) { Go(Step.Shrine, at, 1, index); return; }
                    skip.Add(index);
                    found.Thing.trait.OnUse(pc);
                    EClass.player.EndTurn(false);
                    return;
                }
                case Step.Gather:
                    Bump(index);
                    AM_Adv.actCount = 0;
                    Start(Step.Gather, index, found.Task);
                    return;
            }
        }

        void Start(Step next, int index, AIAct act) {
            step = next;
            target = index;
            Current = act;
            EClass.pc.SetAIImmediate(act);
        }

        void Go(Step next, Point at, int dist, int index) {
            if (Bump(index)) return;
            Start(next, index, new AI_Goto(at, dist));
        }

        // Counts an attempt on a tile. True when the tile has had its chances and is given up.
        bool Bump(int index) {
            int count;
            tries.TryGetValue(index, out count);
            tries[index] = ++count;
            if (count <= MaxTries) return false;
            skip.Add(index);
            return true;
        }

        static int Index(Point p) { return p.x + p.z * EClass._map.Size; }

        // ---- threats ----

        Chara Hostile() {
            var pc = EClass.pc;
            Chara best = null;
            int bestGap = int.MaxValue;
            var charas = EClass._map.charas;
            for (int i = 0; i < charas.Count; i++) {
                var c = charas[i];
                if (c == null || c.isDead || !c.IsHostile() || c.IsPCFactionOrMinion || stalled.Contains(c.uid)) continue;
                int gap = pc.pos.Distance(c.pos);
                if (gap >= bestGap || gap > 8 || !pc.CanSeeLos(c)) continue;
                best = c;
                bestGap = gap;
            }
            return best;
        }

        void Fight(Chara hostile) {
            var pc = EClass.pc;
            if (Current != null && step != Step.Fight) Finished();
            foe = hostile;
            foeHp = hostile.hp;
            fightHp = pc.hp;
            Start(Step.Fight, -1, new GoalAutoCombat(hostile));
        }

        // ---- needs ----

        bool TryRest() {
            var plugin = Plugin.Instance;
            var pc = EClass.pc;
            int hp = plugin.ExploreRestHpPercent.Value, mana = plugin.ExploreRestManaPercent.Value;
            if (restFails >= 2) return false;
            bool low = (hp > 0 && pc.hp * 100 < pc.MaxHP * hp) || (mana > 0 && pc.mana.max > 0 && pc.mana.value * 100 < pc.mana.max * mana);
            if (!low) return false;
            restHp = pc.hp;
            restMana = pc.mana.value;
            Start(Step.Rest, -1, new AI_Meditate());
            return true;
        }

        bool TryEat() {
            var pc = EClass.pc;
            int phase = pc.hunger.GetPhase();
            if (phase < StatsHunger.Hungry) return false;
            Thing food = null;
            // Only prepared food that is not marked as important, as the game chooses for its own auto eating.
            if (Plugin.Instance.ExploreEat.Value) food = pc.things.Find(t => pc.CanEat(t, true) && !t.c_isImportant);
            if (food == null) {
                if (phase < StatsHunger.Starving) return false;
                Auto.Stop("배가 고프다");
                return true;
            }
            Start(Step.Eat, -1, new AI_Eat { target = food });
            return true;
        }

        // ---- stairs ----

        // Walks to the stairs down and takes them. With auto false this is the player's own request.
        internal bool TryStairs(bool auto) {
            var pc = EClass.pc;
            var zone = EClass._zone;
            if (zone.IsPCFaction || (zone.IsNefia && zone.Boss != null)) return false;
            var stairs = Stairs(true);
            if (stairs == null) return false;
            int index = Index(stairs.pos);
            if (skip.Contains(index)) return false;
            if (pc.pos.Equals(stairs.pos)) {
                // Arrived without the game's automatic entry, which the player can switch off.
                ChangingZone = true;
                if (!((TraitNewZone)stairs.trait).MoveZone()) { ChangingZone = false; skip.Add(index); return false; }
                return true;
            }
            if (Bump(index)) return false;
            ChangingZone = true;
            Start(Step.Stairs, index, new AI_Goto(stairs.pos, 0));
            return true;
        }

        internal static Thing Stairs(bool down) {
            var things = EClass._map.things;
            Thing best = null;
            int bestGap = int.MaxValue;
            for (int i = 0; i < things.Count; i++) {
                var t = things[i];
                var stairs = t.trait as TraitStairs;
                if (stairs == null || !t.IsInstalled || !t.pos.cell.isSeen || (down ? !stairs.IsDownstairs : !stairs.IsUpstairs)) continue;
                int gap = EClass.pc.pos.Distance(t.pos);
                if (gap < bestGap) { best = t; bestGap = gap; }
            }
            return best;
        }

        // ---- what is worth going to ----

        // A flood over open ground from the character. The nearest thing of interest wins, and at
        // the same distance the more urgent kind. Only the game's pathfinder decides the real path.
        bool Scan(out Find found) {
            found = default(Find);
            var map = EClass._map;
            var pc = EClass.pc;
            var plugin = Plugin.Instance;
            var zone = EClass._zone;
            int size = map.Size;
            if (walked == null || walked.Length != size * size) { walked = new int[size * size]; looked = new int[size * size]; stamp = 0; }
            stamp++;
            queue.Clear();
            bool home = zone.IsPCFaction && !ForceAway;
            bool pick = plugin.ExplorePickUp.Value && (!home || plugin.ExploreAtHome.Value);
            bool chests = plugin.ExploreChests.Value && !home;
            bool traps = plugin.ExploreTraps.Value && !home;
            bool shrines = plugin.ExploreShrines.Value && !home;
            bool gather = plugin.ExploreGather.Value, mine = plugin.ExploreMine.Value;
            bool fog = zone.UseFog || ForceFog;
            bool protect = plugin.ProtectOwned.Value;
            RefreshIgnored();
            bool any = false;
            int bestDepth = 0;
            walked[pc.pos.x + pc.pos.z * size] = stamp;
            queue.Enqueue(pc.pos.x); queue.Enqueue(pc.pos.z); queue.Enqueue(0);
            while (queue.Count > 0) {
                int x = queue.Dequeue(), z = queue.Dequeue(), depth = queue.Dequeue();
                if (any && depth > bestDepth) break;
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) {
                    int tx = x + dx, tz = z + dz;
                    if (tx < 0 || tz < 0 || tx >= size || tz >= size || !map.bounds.Contains(tx, tz)) continue;
                    int index = tx + tz * size;
                    var cell = map.cells[tx, tz];
                    if (looked[index] != stamp) {
                        looked[index] = stamp;
                        if (!skip.Contains(index)) {
                            Find here;
                            if (Look(map, cell, tx, tz, fog, pick, chests, traps, shrines, gather, mine, home, protect, out here)
                                && (!any || here.Step < found.Step)) {
                                found = here; any = true; bestDepth = depth;
                            }
                        }
                    }
                    if ((dx != 0 || dz != 0) && walked[index] != stamp && !cell.blocked) {
                        walked[index] = stamp;
                        queue.Enqueue(tx); queue.Enqueue(tz); queue.Enqueue(depth + 1);
                    }
                }
            }
            return any;
        }

        bool Look(Map map, Cell cell, int x, int z, bool fog, bool pick, bool chests, bool traps, bool shrines, bool gather, bool mine, bool home, bool protect, out Find found) {
            found = new Find { X = x, Z = z };
            var pc = EClass.pc;
            if (!cell.isSeen) {
                if (!fog || cell.blocked) return false;
                found.Step = Step.Walk;
                return true;
            }
            var things = cell.Things;
            if (things != null && things.Count > 0 && (pick || chests || traps || shrines)) {
                Find best = found;
                bool any = false;
                for (int i = 0; i < things.Count; i++) {
                    var t = things[i];
                    if (t == null || t.isDestroyed || t.isHidden) continue;
                    Step kind = Step.None;
                    if (traps && t.IsInstalled && t.trait is TraitTrap) {
                        if (((TraitTrap)t.trait).CanDisarmTrap) kind = Step.Trap;
                    } else if (chests && t.trait is TraitContainer && Lootable(t)) {
                        kind = Step.Chest;
                    } else if (shrines && t.IsInstalled && t.trait is TraitShrine) {
                        var shrine = (TraitShrine)t.trait;
                        string id = shrine.Shrine.id;
                        // A shrine that asks for a choice, or that calls a fight, is left to the player.
                        if (shrine.CanUse(pc) && id != "material" && id != "armor" && id != "strife") kind = Step.Shrine;
                    } else if (pick && t.placeState == PlaceState.roaming && Wanted(t)) {
                        kind = Step.Item;
                    }
                    if (kind == Step.None || (any && kind >= best.Step)) continue;
                    best.Step = kind; best.Thing = t; any = true;
                }
                if (any) { found = best; return true; }
            }
            if (gather && cell.HasObj && !cell.HasBlock) {
                // On the player's land only wild plants count: nothing sown, nothing on a field.
                if (!(home && protect && (cell.isModified || cell.IsFarmField || map.TryGetPlant(cell) != null))) {
                    var harvest = TaskHarvest.TryGetAct(pc, new Point(x, z));
                    if (harvest != null && harvest.mode == BaseTaskHarvest.HarvestType.Obj && !ignored.Contains(cell.sourceObj.alias)) {
                        harvest.SetTarget(pc);
                        if (!harvest.IsTooHard && !EClass._zone.IsCrime(pc, harvest)) { found.Step = Step.Gather; found.Task = harvest; return true; }
                    }
                }
            }
            if (mine && cell.HasBlock && System.Array.IndexOf(VeinCategories, cell.matBlock.category) >= 0 && !(protect && cell.isModified)) {
                var point = new Point(x, z);
                if (TaskMine.CanMine(point, pc.Tool)) {
                    var task = new TaskMine { pos = point };
                    task.SetTarget(pc);
                    if (!task.IsTooHard && !EClass._zone.IsCrime(pc, task)) { found.Step = Step.Gather; found.Task = task; return true; }
                }
            }
            return false;
        }

        // A container on the floor that this job may open: not someone's property, not a trap in
        // disguise, and either locked within the character's skill or holding something wanted.
        bool Lootable(Thing chest) {
            if (chest.isNPCProperty || chest.isLostProperty || chest.trait is TraitChestMerchant || !chest.trait.CanOpenContainer) return false;
            if (chest.placeState != PlaceState.roaming && !chest.IsInstalled) return false;
            if (!chest.c_idRefCard.IsEmpty()) return false;
            if (chest.c_lockLv > 0) {
                var pc = EClass.pc;
                // The game's own rule for an attempt: lockpicking skill, better with a lockpick.
                bool lockpick = pc.things.Find<TraitLockpick>() != null;
                int skill = lockpick ? pc.Evalue(280) + 10 : pc.Evalue(280) / 2 + 2;
                return skill > chest.c_lockLv;
            }
            foreach (var item in chest.things) if (Wanted(item)) return true;
            return false;
        }

        // An item the character would pick up: free to take, room in the bag, and let through by
        // the game's own pickup filter and by the mod's ignore list.
        bool Wanted(Thing t) {
            if (t == null || t.isDestroyed || t.isNPCProperty || t.ignoreAutoPick || t.isHidden || t.isMasked) return false;
            if (ignored.Contains(t.id) || ignored.Contains(t.category.id) || ignored.Contains(t.category.GetRoot().id)) return false;
            if (!EClass.pc.things.GetDest(t).IsValid) return false;
            if (!EClass.core.config.game.advancedMenu) return true;
            var filter = EClass.player.dataPick;
            if ((filter.noRotten && t.IsDecayed) || (filter.onlyRottable && t.trait.Decay == 0)) return false;
            if (filter.userFilter) {
                var result = filter.IsFilterPass(t.GetName(NameStyle.Full, 1));
                if (result == Window.SaveData.FilterResult.PassWithoutFurtherTest) return true;
                if (result == Window.SaveData.FilterResult.Block) return false;
            }
            if (filter.advDistribution) return filter.cats.Contains(t.category.uid);
            var flag = t.category.GetRoot().id.ToEnum<ContainerFlag>();
            if (flag == ContainerFlag.none) flag = ContainerFlag.other;
            return !filter.flag.HasFlag(flag);
        }

        bool Take(Thing t) {
            var pc = EClass.pc;
            if (t == null || t.isDestroyed) return false;
            var root = t.GetRootCard();
            if (root.ExistsOnMap && root.pos.Distance(pc.pos) > 1) return false;
            int num = t.Num;
            var got = pc.Pick(t);
            // A full bag leaves the item where it was.
            if (got != null && got.parent == EClass._zone) return false;
            Picked += num;
            Done++;
            return true;
        }

        void RefreshIgnored() {
            string source = Plugin.Instance.ExploreIgnore.Value ?? "";
            if (ignored != null && source == ignoredSource) return;
            ignoredSource = source;
            ignored = new HashSet<string>(source.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0));
        }
    }

    // Starting and stopping the explore job, and the walk to the stairs on request.
    internal static class Explore {
        internal static void Toggle() {
            if (Auto.Active is ExploreJob) { Auto.Stop("직접 멈췄다"); return; }
            Auto.Start(new ExploreJob());
        }

        // Explore only, gather, mine veins, or both. The same order as the key the player may know from other mods.
        internal static void CycleMode() {
            var plugin = Plugin.Instance;
            bool gather = plugin.ExploreGather.Value, mine = plugin.ExploreMine.Value;
            if (!gather && !mine) gather = true;
            else if (gather && !mine) { gather = false; mine = true; }
            else if (!gather) gather = true;
            else gather = mine = false;
            plugin.ExploreGather.Value = gather;
            plugin.ExploreMine.Value = mine;
            Indicator.Flash(AutoText.T(gather && mine ? "탐험하며 채집하고 광맥을 캔다" : gather ? "탐험하며 채집한다" : mine ? "탐험하며 광맥을 캔다" : "탐험만 한다"));
        }

        internal static void TogglePickUp() {
            var entry = Plugin.Instance.ExplorePickUp;
            entry.Value = !entry.Value;
            Indicator.Flash(AutoText.T(entry.Value ? "아이템 줍기: 켬" : "아이템 줍기: 끔"));
        }

        // The player asked to walk to the stairs. The game enters them on arrival, as after a click on the stairs.
        internal static void WalkToStairs(bool down) {
            var stairs = ExploreJob.Stairs(down);
            if (stairs == null) { Indicator.Flash(AutoText.T(down ? "내려가는 계단을 아직 보지 못했다" : "올라가는 계단을 아직 보지 못했다")); return; }
            if (Auto.Active != null) Auto.Stop("직접 멈췄다");
            Indicator.Flash(AutoText.T(down ? "내려가는 계단으로 간다" : "올라가는 계단으로 간다"));
            EClass.pc.SetAIImmediate(new AI_Goto(stairs.pos, 0));
        }
    }
}
