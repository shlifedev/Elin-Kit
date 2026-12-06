using System;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace HamImproveAbilityWindow {
    // Entry point. Opens the ability window with a key (K by default) and records which element rows
    // the game had before any mod added its own, so the window can name the mod behind an ability.
    // The mod has no Harmony patches; it adds a game window (AbilityWindow) and reads game state.
    [BepInPlugin(Id, "Ham Improve Ability Window", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.improveabilitywindow";
        internal static Plugin Instance;
        internal ConfigEntry<KeyboardShortcut> ToggleKey;
        internal ConfigEntry<string> View, Tab;
        internal ConfigEntry<int> IconSize;

        void Awake() {
            Instance = this;
            ToggleKey = Config.Bind("General", "ToggleKey", new KeyboardShortcut(KeyCode.K), "Opens and closes the ability window.");
            View = Config.Bind("General", "View", "grid", "How the window lists abilities: grid (icons) or list (rows).");
            Tab = Config.Bind("General", "Tab", "all", "The category the window opens with: all, attack, defense, util, ability, favAbility or mod.");
            IconSize = Config.Bind("General", "IconSize", 60, new ConfigDescription("Icon size of the cards in the Icons view. The slider in the window changes it.",
                new AcceptableValueRange<int>(AbilityWindow.IconMin, AbilityWindow.IconMax)));
            // Plugins load before the game imports the sheets of other mods, so the element table holds
            // only the game's own rows here. The importing event is a second chance for a late load.
            Guard("vanilla snapshot", Origins.Snapshot);
            Subscribe("elin.source.importing", Origins.Snapshot);
            Subscribe("elin.source.imported", Origins.Forget);
            Logger.LogInfo("READY  version=" + BuildInfo.ModVersion + "  built-for=" + BuildInfo.GameVersionText + "  key=" + ToggleKey.Value);
        }

        void Subscribe(string eventId, Action handler) {
            Action guarded = () => Guard(eventId, handler);
            Guard("subscribe " + eventId, () => BaseModManager.SubscribeEvent(eventId, guarded));
        }

        void Update() {
            try { AbilityWindow.Tick(); }
            catch (Exception e) { Warn("toggle failed: " + e); }
        }

        internal static void Guard(string what, Action action) {
            try { action(); }
            catch (Exception e) { Warn(what + " failed: " + e); }
        }

        internal static void Warn(string text) { if (Instance) Instance.Logger.LogWarning(text); }
        internal static void Note(string text) { if (Instance) Instance.Logger.LogInfo(text); }
    }
}
