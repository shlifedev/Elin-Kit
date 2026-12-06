using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace HamRainGuard {
    // Entry point. Keeps the rain splash particle systems far below their particle limit, because Unity's
    // legacy ParticleSystem.Emit does not respect maxParticles and corrupts memory once a system passes it.
    // A failed hook is recorded and the game runs on without the guard.
    [BepInPlugin(Id, "Ham Rain Guard", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.rainguard";
        internal static Plugin Instance;
        internal static readonly List<string> HookFailures = new List<string>();
        internal ConfigEntry<int> Budget, CallsPerFrame;
        Harmony harmony;

        void Awake() {
            Instance = this;
            Budget = Config.Bind("General", "ParticleBudget", RainGuard.DefaultBudget,
                "Most rain splash particles alive in one system. The game's limit is 1000 and Unity crashes past it. " +
                "Values above 40% of the limit are lowered to 40%.");
            CallsPerFrame = Config.Bind("General", "SplashCallsPerFrame", RainGuard.DefaultCallsPerFrame,
                "How many of the game's 0.1-second updates may add splashes in one frame. After a long frame the game " +
                "runs several updates at once, and more with a higher Time.timeScale (Cheat Engine's speedhack sets it).");
            harmony = new Harmony(Id);
            Hook(typeof(GameUpdater), "Update100ms", prefix: nameof(RainGuard.Before), finalizer: nameof(RainGuard.After));
            Logger.LogInfo("READY  version=" + BuildInfo.ModVersion + "  built-for=" + BuildInfo.GameVersionText + "  failed-hooks=" + HookFailures.Count);
        }

        void Update() { RainGuard.Report(); }

        internal static void Warn(string text) { if (Instance) Instance.Logger.LogWarning(text); }
        internal static void Note(string text) { if (Instance) Instance.Logger.LogInfo(text); }

        // Patches one game method. Names used here are listed in touchpoints.json.
        void Hook(Type type, string method, string prefix = null, string postfix = null, string finalizer = null) {
            string name = type.Name + "." + method;
            try {
                var target = AccessTools.Method(type, method);
                if (target == null) throw new MissingMethodException(name);
                harmony.Patch(target,
                    prefix == null ? null : new HarmonyMethod(typeof(RainGuard), prefix),
                    postfix == null ? null : new HarmonyMethod(typeof(RainGuard), postfix),
                    finalizer: finalizer == null ? null : new HarmonyMethod(typeof(RainGuard), finalizer));
            } catch (Exception e) {
                HookFailures.Add(name);
                Logger.LogWarning("Hook failed: " + name + "  " + e.Message);
            }
        }
    }
}
