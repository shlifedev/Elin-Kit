using UnityEngine;

namespace HamAuto {
    // One unit of automated work: repeating an act, working through an area, or exploring.
    internal abstract class Job {
        internal int ZoneUid, StartFrame, Done;
        internal AIAct Current;                             // the act this job gave the character, while it runs
        internal abstract string Status();                  // the status line while the job runs
        internal abstract string Summary(string reason);    // one line after the job stopped
        internal abstract void Tick();                      // every frame, after the checks all jobs share
    }

    // The one scheduler of the mod. At most one job runs, and only the running job gives the
    // character its next act. Starting a job ends the one before it.
    internal static class Auto {
        internal static Job Active;
        internal static string LastStop, LastSummary;
        internal static float LastStopTime = -100f;

        internal static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
                && EClass.pc != null && EClass._zone != null && EClass._map != null && !EClass._zone.IsRegion;
        }

        internal static void Tick() {
            var job = Active;
            if (!Ready()) {
                // An explore job that took the stairs itself waits for the next floor to load.
                var travelling = job as ExploreJob;
                bool keep = travelling != null && travelling.ChangingZone && EClass.core && EClass.core.IsGameStarted && EClass.pc != null
                    && !EClass.pc.isDead && (EClass._zone == null || !EClass._zone.IsRegion);
                if (!keep) Active = null;
                Repeat.Forget();
                Area.Cancel();
                return;
            }
            Plugin.Instance.HookLate();
            Keys.Tick();
            Area.Tick();
            job = Active;
            if (job == null) { Repeat.Watch(); return; }
            if (EClass._zone.uid != job.ZoneUid) {
                var explore = job as ExploreJob;
                if (explore == null || !explore.ChangingZone) { Stop("지역을 벗어났다"); return; }
                explore.EnterZone();
            }
            if (EClass.pc.isDead) { Stop("쓰러졌다"); return; }
            if (Time.frameCount > job.StartFrame + 1 && Safety.StopRequested()) { Stop("직접 멈췄다"); return; }
            job.Tick();
        }

        internal static void Start(Job job) {
            if (Active != null) Stop("다른 작업을 시작했다");
            job.ZoneUid = EClass._zone.uid;
            job.StartFrame = Time.frameCount;
            Active = job;
            LastStop = null;
            Safety.ForceStop = false;
            Plugin.Note("Started: " + job.GetType().Name + "  " + job.Status().Replace("\n", " / "));
        }

        internal static void Stop(string reason, string detail = null) {
            var job = Active;
            if (job == null) return;
            Active = null;
            var pc = EClass.pc;
            // Leave an act that is still walking or working. Acts the game does not let the player cancel finish on their own.
            if (pc != null && pc.ai != null && ReferenceEquals(pc.ai, job.Current) && pc.ai.IsRunning && pc.ai.CanManualCancel()) pc.ai.Cancel();
            Repeat.Forget(pc != null ? pc.ai : null);
            LastStop = reason;
            LastSummary = job.Summary(AutoText.T(reason) + (detail != null ? " (" + detail + ")" : ""));
            LastStopTime = Time.unscaledTime;
            // The line on the screen is gone in a few seconds. The game's log keeps why the job ended.
            if (reason != "직접 멈췄다" && reason != "다른 작업을 시작했다" && Plugin.Instance.ShowStatus.Value && Ready()) {
                string line = LastSummary.Replace(" · ", ", ");   // the log font has no middle dot
                Plugin.Guard("Log line", () => { Msg.SetColor(new Color(.62f, .78f, .92f)); Msg.SayRaw(line); });
            }
            Plugin.Note("Stopped: " + job.GetType().Name + "  " + reason + (detail != null ? " (" + detail + ")" : "") + "  done=" + job.Done);
        }

        // Drops the job without touching the game. Used when the mod itself failed.
        internal static void Abort() { Active = null; Repeat.Forget(); Area.Cancel(); }
    }
}
