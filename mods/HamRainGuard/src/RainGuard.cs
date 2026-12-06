using System;
using UnityEngine;

namespace HamRainGuard {
    // GameUpdater.Update100ms emits up to splashCount rain splashes (twice as many in heavy rain) per call with
    // the legacy ParticleSystem.Emit. That call ignores maxParticles: a system pushed past 1000 particles
    // corrupts the heap and the game crashes on a later reallocation. The game invokes Update100ms on a
    // repeating timer, and after a long frame Unity runs the missed calls back to back, up to
    // 0.333 s × Time.timeScale worth of them, with no particle update in between.
    //
    // Before each call this lowers splashCount so that the busiest system cannot pass the budget even if every
    // splash lands in it, and lets only the first few calls of a frame add splashes. After the call the
    // original value is put back, also when the call throws.
    public static class RainGuard {
        internal const int DefaultBudget = 400, DefaultCallsPerFrame = 2;
        const float MaxShareOfLimit = 0.4f;
        static int frame = -1, callsThisFrame;
        static int trimmed, skipped, peak, failures;
        static float nextReport;

        public static void Before(out int __state) {
            __state = -1;
            try {
                var weather = EClass.world?.weather;
                var map = EClass._map;
                var scene = EClass.scene;
                var setting = EClass.setting;
                if (weather == null || map == null || !scene || setting?.weather == null) return;
                if (!weather.IsRaining || map.IsIndoor) return;
                int original = setting.weather.splashCount;
                if (original <= 0) return;
                if (Time.frameCount != frame) { frame = Time.frameCount; callsThisFrame = 0; }
                callsThisFrame++;

                int perSplash = weather.CurrentCondition == Weather.Condition.RainHeavy ? 2 : 1;
                int alive = Math.Max(Alive(scene.psRainSplash), Alive(scene.psRainSplashWater));
                if (alive > peak) peak = alive;
                int allowed = callsThisFrame > CallsPerFrame() ? 0 : Math.Max(0, (Budget(scene) - alive) / perSplash);
                if (allowed >= original) return;
                if (allowed == 0) skipped++; else trimmed++;
                __state = original;
                setting.weather.splashCount = allowed;
            } catch (Exception e) {
                // Keep the game's own behavior when something here is missing; report the first few failures.
                if (failures++ < 3) Plugin.Warn("Rain guard check failed: " + e);
            }
        }

        public static void After(int __state) {
            if (__state < 0) return;
            try { EClass.setting.weather.splashCount = __state; }
            catch (Exception e) { if (failures++ < 3) Plugin.Warn("Rain guard restore failed: " + e); }
        }

        // The splash system and the systems its sub-emitters fill, whichever holds the most particles.
        static int Alive(ParticleSystem ps) {
            if (!ps) return 0;
            int most = ps.particleCount;
            var sub = ps.subEmitters;
            for (int i = 0; i < sub.subEmittersCount; i++) {
                var child = sub.GetSubEmitterSystem(i);
                if (child && child.particleCount > most) most = child.particleCount;
            }
            return most;
        }

        // The configured budget, never more than 40% of the smallest particle limit involved.
        internal static int Budget(Scene scene) {
            int limit = Math.Min(Limit(scene.psRainSplash), Limit(scene.psRainSplashWater));
            int configured = Plugin.Instance ? Plugin.Instance.Budget.Value : DefaultBudget;
            return Math.Max(0, Math.Min(configured, (int)(limit * MaxShareOfLimit)));
        }

        static int Limit(ParticleSystem ps) {
            if (!ps) return int.MaxValue;
            int limit = ps.main.maxParticles;
            var sub = ps.subEmitters;
            for (int i = 0; i < sub.subEmittersCount; i++) {
                var child = sub.GetSubEmitterSystem(i);
                if (child) limit = Math.Min(limit, child.main.maxParticles);
            }
            return limit;
        }

        static int CallsPerFrame() => Math.Max(1, Plugin.Instance ? Plugin.Instance.CallsPerFrame.Value : DefaultCallsPerFrame);

        // Once a minute, a log line when splashes were held back, for checking the guard in a live game.
        internal static void Report() {
            if (Time.realtimeSinceStartup < nextReport) return;
            nextReport = Time.realtimeSinceStartup + 60f;
            if (trimmed + skipped > 0) Plugin.Note($"Rain splashes held back in {trimmed} updates, skipped in {skipped}; most particles alive {peak}");
            trimmed = skipped = peak = 0;
        }

        internal static string State() {
            var scene = EClass.scene;
            return $"trimmed={trimmed} skipped={skipped} peak={peak} failures={failures} hooks-failed={Plugin.HookFailures.Count} " +
                   $"budget={(scene ? Budget(scene) : -1)} callsPerFrame={CallsPerFrame()} splashCount={EClass.setting?.weather?.splashCount}";
        }
    }
}
