using BepInEx.Configuration;
using UnityEngine;

namespace HamAuto {
    // The mod's hotkeys. They are ignored while the player types, and while a window or a menu is open.
    internal static class Keys {
        static bool Down(ConfigEntry<KeyCode> entry) {
            return entry.Value != KeyCode.None && Input.GetKeyDown(entry.Value);
        }

        internal static void Tick() {
            if (EInput.isInputFieldActive) return;
            var plugin = Plugin.Instance;
            if (Down(plugin.SettingsKey) && EClass.ui.layers.Count == 0) { Settings.Open(); return; }
            if (EClass.ui.IsActive) return;
            if (Down(plugin.ExploreKey)) {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) Explore.CycleMode();
                else if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) Explore.TogglePickUp();
                else Explore.Toggle();
                return;
            }
            if (Down(plugin.StairsDownKey)) { Explore.WalkToStairs(true); return; }
            if (Down(plugin.StairsUpKey)) { Explore.WalkToStairs(false); return; }
            if (plugin.ExamineCrop.Value && EInput.action == EAction.Examine && !EClass.ui.isPointerOverUI) Farming.Examine();
        }

        // The name of a key as the player reads it in the status line and the settings.
        internal static string Name(KeyCode key) {
            switch (key) {
                case KeyCode.None: return "-";
                case KeyCode.LeftShift: return "Shift";
                case KeyCode.RightShift: return "RShift";
                case KeyCode.LeftControl: return "Ctrl";
                case KeyCode.RightControl: return "RCtrl";
                case KeyCode.LeftAlt: return "Alt";
                case KeyCode.RightAlt: return "RAlt";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
            }
            return key.ToString();
        }
    }
}
