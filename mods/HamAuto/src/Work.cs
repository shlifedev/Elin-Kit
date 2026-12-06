using System.Collections.Generic;
using UnityEngine;

namespace HamAuto {
    // A job that works through targets one after another: the repeat of an act the player started,
    // or every target of an area the player marked. The work itself is the game's own task
    // (TaskMine, TaskHarvest, TaskPlow ...), so walking, skill checks, experience and loot stay
    // exactly as in a manual click.
    internal sealed class WorkJob : Job {
        const int SearchFrames = 40;
        internal static int Fights;             // fights started by work jobs since the game started, for the QA entry
        internal TargetKey Key;                 // repeat: the kind of target the first act defined. Null for an area.
        internal Picker Pick;                   // the task for a tile, or null when the tile is no target
        internal System.Action<TaskPoint> Before;   // called with the chosen task just before it starts
        internal string Act, Name;              // localized names for the status line
        internal int X0, Z0, X1, Z1;            // the tiles this job may work on
        internal Point Target;
        internal Thing Tool;
        internal int Hp, Misses, SearchFrame;
        internal readonly HashSet<int> Skip = new HashSet<int>();
        readonly HashSet<int> outOfReach = new HashSet<int>();   // hostiles a fight could not hurt
        Chara foe;
        int foeHp;
        bool fighting, retried;

        internal bool IsArea { get { return Key == null; } }

        internal override string Status() {
            string line = fighting && foe != null ? AutoText.T("전투 중 · {0}", foe.Name)
                : IsArea ? AutoText.T("{0} 영역 작업 · {1}회", Act, Done) : AutoText.T("{0} 반복 · {1} · {2}회", Act, Name, Done);
            return line + "\n" + AutoText.T("지도 클릭, 이동, Esc로 멈춘다");
        }

        internal override string Summary(string reason) {
            return IsArea ? AutoText.T("{0} 영역 작업 끝 · {1}회 · {2}", Act, Done, reason) : AutoText.T("{0} 반복 끝 · {1}회 · {2}", Act, Done, reason);
        }

        internal override void Tick() {
            var pc = EClass.pc;
            var ai = pc.ai;
            if (fighting) {
                if (ReferenceEquals(ai, Current) && ai.IsRunning) {
                    if (TooHurt()) Auto.Stop("체력이 낮다");
                    return;
                }
                // The fight is over. A hostile it could not hurt, for example behind bars, is not fought again.
                if (foe != null && !foe.isDead && foe.ExistsOnMap && foe.hp >= foeHp) outOfReach.Add(foe.uid);
                fighting = false;
                foe = null;
                Current = null;
                Hp = pc.hp;
                SearchFrame = 0;
            }
            if (Threat()) return;
            if (Current != null && ReferenceEquals(ai, Current)) {
                if (ai.IsRunning) return;
            } else if (Current != null && !pc.HasNoGoal && ai.IsRunning) {
                // The player, or the game, started another act while the job was running.
                var key = Key != null ? Targets.Describe(ai) : null;
                if (key == null || !Targets.Same(key, Key)) { Auto.Stop("다른 행동을 시작했다"); return; }
                Current = ai;
                Target = ((TaskPoint)ai).pos.Copy();
                SearchFrame = 0;
                return;
            }
            if (Current != null) {
                Finish();
                Current = null;
                if (Auto.Active != this) return;
            }
            Next();
        }

        // The current act has ended. A failed act is not repeated at once: its target is set aside,
        // and the job comes back to it once when nothing else is left.
        void Finish() {
            if (Current.status == AIAct.Status.Success) { Done++; Misses = 0; return; }
            Misses++;
            Plugin.Note("Failed at " + Target + ": " + Current.GetType().Name);
            Skip.Add(Target.x + Target.z * EClass._map.Size);
            if (Misses >= 3) Auto.Stop("계속 실패했다");
        }

        void Next() {
            var pc = EClass.pc;
            var plugin = Plugin.Instance;
            if (!ReferenceEquals(pc.Tool, Tool)) {
                // The last seed or tile of a stack is placed on the map itself, so it is neither destroyed nor in the bag.
                bool used = Tool != null && (Tool.isDestroyed || Tool.Num <= 0 || Tool.GetRootCard() != pc);
                Auto.Stop(used ? "손에 든 것을 다 썼다" : "도구가 바뀌었다");
                return;
            }
            int percent = plugin.StopStaminaPercent.Value;
            if (percent > 0 && pc.stamina.value * 100 < pc.stamina.max * percent) { Auto.Stop("스태미나가 부족하다"); return; }
            if (Safety.Overweight()) { Auto.Stop("짐이 너무 무겁다"); return; }
            var task = Targets.FindNext(this);
            if (task == null) {
                // The game marks a tile as seen when it draws it. A wall uncovered by the last act
                // becomes a target a few frames later, so look again before giving up.
                if (SearchFrame == 0) SearchFrame = Time.frameCount;
                if (Time.frameCount - SearchFrame < SearchFrames) return;
                // A target can fail for a passing reason, such as a creature standing in the way.
                // Before the job ends, every target that failed gets one more try.
                if (Skip.Count > 0 && !retried) {
                    retried = true;
                    Plugin.Note("Retrying " + Skip.Count + " failed targets");
                    Skip.Clear();
                    Misses = 0;
                    SearchFrame = 0;
                    return;
                }
                if (IsArea) { Auto.Stop("남은 대상이 없다"); return; }
                // A repeat names its reach, so the player can tell a far target from one the job does not take.
                string left = Targets.Explain(this);
                if (left != null) Plugin.Note(left);
                Auto.Stop("남은 대상이 없다", AutoText.T("범위 {0}칸", plugin.Range.Value));
                return;
            }
            SearchFrame = 0;
            Current = task;
            Target = task.pos.Copy();
            if (Act == null) Act = task.Name;
            if (Key != null) Name = Targets.NameAt(Key, task.pos);
            // The game retargets a task to the pointer while the right button repeats an act. This one keeps its own target.
            AM_Adv.actCount = 0;
            if (Before != null) Before(task);
            pc.SetAIImmediate(task);
        }

        // Damage, or a hostile that is after the party. True when the job stopped or turned to fight.
        // A hostile that has not noticed the party is no reason to interrupt work.
        bool Threat() {
            var plugin = Plugin.Instance;
            var pc = EClass.pc;
            bool hurt = pc.hp < Hp;
            Hp = pc.hp;
            // After a hit any hostile in sight counts: the one that hit may not have the party as its target yet.
            var hostile = Safety.Hostile(!hurt);
            if (hostile != null && plugin.FightBack.Value && !outOfReach.Contains(hostile.uid)) {
                if (TooHurt()) { Auto.Stop("체력이 낮다"); return true; }
                // The interrupted target stays a target, and the job returns to it after the fight.
                foe = hostile;
                foeHp = hostile.hp;
                fighting = true;
                Fights++;
                Plugin.Note("Fight: " + hostile.Name);
                Current = new GoalAutoCombat(hostile);
                pc.SetAIImmediate(Current);
                return true;
            }
            if (!plugin.StopOnDanger.Value) return false;
            if (hurt) { Auto.Stop("피해를 입었다"); return true; }
            if (hostile != null) { Auto.Stop("적이 나타났다", hostile.Name); return true; }
            return false;
        }

        static bool TooHurt() {
            var pc = EClass.pc;
            int stop = Plugin.Instance.ExploreStopHpPercent.Value;
            return pc.IsCriticallyWounded() || (stop > 0 && pc.hp * 100 < pc.MaxHP * stop);
        }
    }
}
