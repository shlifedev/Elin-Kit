using UnityEngine;

namespace HamAuto {
    // Rules every job shares: how the player stops a job, and what counts as a threat.
    internal static class Safety {
        internal static bool ForceStop;   // set by the QA entry in place of the keyboard and the pointer
        internal static bool Scripted;    // set by the QA entry: the real keyboard and pointer of the machine do not stop a job
        static int scanFrame;
        static Chara aggro, visible;

        // A map click, a movement key, Esc or the extra stop key.
        internal static bool StopRequested() {
            if (ForceStop) { ForceStop = false; return true; }
            if (Scripted || EInput.isInputFieldActive) return false;
            var stopKey = Plugin.Instance.StopKey.Value;
            string by = null;
            if (Input.GetKeyDown(KeyCode.Escape)) by = "Esc";
            else if (stopKey != KeyCode.None && Input.GetKeyDown(stopKey)) by = "stop key";
            else if (EInput.axis != Vector2.zero) by = "movement " + EInput.axis;
            else if ((Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) && !EClass.ui.isPointerOverUI) by = "click";
            if (by == null) return false;
            Plugin.Note("Stop requested by " + by);
            return true;
        }

        // The nearest hostile creature in sight, or null. With aggroOnly, only one that is after the
        // party: a hostile that has not noticed anyone is no reason to interrupt work.
        internal static Chara Hostile(bool aggroOnly) {
            // Looking for hostiles every frame is wasted work. A few times a second is enough.
            if (Time.frameCount - scanFrame >= 15) {
                scanFrame = Time.frameCount;
                aggro = visible = null;
                var pc = EClass.pc;
                int aggroGap = int.MaxValue, visibleGap = int.MaxValue;
                var charas = EClass._map.charas;
                for (int i = 0; i < charas.Count; i++) {
                    var c = charas[i];
                    if (c == null || c.isDead || !c.IsHostile() || c.IsPCFactionOrMinion) continue;
                    int gap = pc.pos.Distance(c.pos);
                    if (gap > 8 || !pc.CanSeeLos(c)) continue;
                    if (gap < visibleGap) { visible = c; visibleGap = gap; }
                    if (c.enemy != null && c.enemy.IsPCFactionOrMinion && gap < aggroGap) { aggro = c; aggroGap = gap; }
                }
            }
            var found = aggroOnly ? aggro : visible;
            return found != null && !found.isDead && found.ExistsOnMap ? found : null;
        }

        internal static bool Overweight() {
            return Plugin.Instance.StopWhenOverweight.Value && EClass.pc.burden.GetPhase() >= StatsBurden.OverWeight;
        }
    }
}
