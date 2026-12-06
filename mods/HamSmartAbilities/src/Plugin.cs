using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace HamSmartAbilities {
    // Entry point. Registers the "Smart Craft" ability and the hooks that extend the crafting windows.
    // Every hook is optional: a failed patch is recorded and the rest of the mod keeps working.
    [BepInPlugin(Id, "Ham Smart Crafting", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.smartabilities";
        internal static Plugin Instance;
        internal static readonly List<string> HookFailures = new List<string>();
        internal static string DataDir => Path.Combine(CorePath.RootData, "HamSmartAbilities");
        internal BepInEx.Configuration.ConfigEntry<bool> CraftableFirst, ConfirmLethal, StopBeforeExhaustion;
        internal BepInEx.Configuration.ConfigEntry<string> Favorites;
        Harmony harmony;
        Game grantedGame;

        void Awake() {
            Instance = this;
            CraftableFirst = Config.Bind("General", "CraftableFirst", true, "List recipes that can be made right now first and group the rest at the bottom.");
            ConfirmLethal = Config.Bind("General", "ConfirmLethalCraft", true, "Ask before starting a batch that could kill the character through exhaustion.");
            StopBeforeExhaustion = Config.Bind("General", "StopProcessingBeforeExhaustion", true, "Stop repeated processing (sawmill, spinner, ...) before stamina drops below zero.");
            Favorites = Config.Bind("General", "Favorites", "", "Starred sidebar rows, separated by commas, such as st:workbench,pr:sawmill,cat:meal.");
            harmony = new Harmony(Id);
            Subscribe("elin.source.imported", SmartAbility.Register);
            Subscribe("elin.source.lang_set", SmartAbility.ApplyNames);
            Guard("ability", SmartAbility.Register);
            Hooks.Install(this);
            Logger.LogInfo("READY  version=" + BuildInfo.ModVersion + "  built-for=" + BuildInfo.GameVersionText + "  failed-hooks=" + HookFailures.Count);
        }

        void Subscribe(string eventId, Action handler) {
            Action guarded = () => Guard(eventId, handler);
            Guard("subscribe " + eventId, () => BaseModManager.SubscribeEvent(eventId, guarded));
        }

        internal static void Guard(string what, Action action) {
            try { action(); }
            catch (Exception e) { Warn(what + " failed: " + e); }
        }

        internal static void Warn(string text) { if (Instance) Instance.Logger.LogWarning(text); }
        internal static void Note(string text) { if (Instance) Instance.Logger.LogInfo(text); }

        // Patches one game method. Names used here are listed in touchpoints.json.
        internal void Hook(Type type, string method, string prefix = null, string postfix = null, Type[] args = null, bool getter = false) {
            string name = type.Name + "." + method;
            try {
                var target = getter ? AccessTools.PropertyGetter(type, method) : AccessTools.Method(type, method, args);
                if (target == null) throw new MissingMethodException(name);
                harmony.Patch(target,
                    prefix == null ? null : new HarmonyMethod(typeof(Hooks), prefix),
                    postfix == null ? null : new HarmonyMethod(typeof(Hooks), postfix));
            } catch (Exception e) {
                HookFailures.Add(name);
                Logger.LogWarning("Hook failed: " + name + "  " + e.Message);
            }
        }

        void Update() {
            // The ability is always known. Grant it once per loaded game, whichever way the game started.
            if (!EClass.core || !EClass.core.IsGameStarted || EClass.game == null || EClass.game.isLoading) return;
            if (!ReferenceEquals(grantedGame, EClass.game) && EClass.pc != null) {
                grantedGame = EClass.game;
                Guard("grant", SmartAbility.Grant);
            }
            SmartCraft.Tick();
        }
    }
}
