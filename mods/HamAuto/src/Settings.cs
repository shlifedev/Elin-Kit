using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace HamAuto {
    // The one place to change the mod: a menu of the game's own kind, opened with the settings key.
    // Every entry writes the same config file that BepInEx reads at start.
    internal static class Settings {
        static string T(string korean) { return AutoText.T(korean); }

        // The label of the submenu every Ham mod shares in the game's system menu, and of ours inside it.
        internal const string SharedMenu = "Ham", OwnMenu = "AutoMod";

        internal static void Open() {
            var menu = EClass.ui.CreateContextMenu();
            Fill(menu);
            menu.Show();
        }

        // Harmony postfix on UIContextMenuManager.Create: the settings also stand in the menu the
        // game opens with Esc, under Ham > AutoMod, so they need no key of their own.
        static void SystemMenu(string menuName, UIContextMenu __result) {
            try {
                if (menuName != "ContextSystem" || !__result || !Plugin.Instance) return;
                Fill(Child(Child(__result, SharedMenu), OwnMenu));
            } catch (System.Exception e) {
                Plugin.Warn("System menu entry failed: " + e);
            }
        }

        // The submenu with this label, made when no mod has made it yet. Ham mods are separate
        // DLLs, so they find the shared submenu by its label and not through common code.
        static UIContextMenu Child(UIContextMenu menu, string label) {
            foreach (var popper in menu.GetComponentsInChildren<UIContextMenuPopper>(true))
                if (popper.id == label && ReferenceEquals(popper.parent, menu) && popper.menu) return popper.menu;
            var child = menu.AddChild(label);
            // The game looks the label up as a text id. Ours is a name and stays as written.
            if (child.popper && child.popper.textName) child.popper.textName.text = label;
            return child;
        }

        static void Fill(UIContextMenu menu) {
            var plugin = Plugin.Instance;
            menu.AddButton(T("단축키 안내"), ShowKeys);

            var explore = menu.AddChild(T("탐험"));
            Toggle(explore, "아이템 줍기", plugin.ExplorePickUp);
            Toggle(explore, "내 땅에서도 줍기", plugin.ExploreAtHome);
            Toggle(explore, "적과 싸우기", plugin.ExploreFight);
            Toggle(explore, "상자 열기", plugin.ExploreChests);
            Toggle(explore, "함정 해제", plugin.ExploreTraps);
            Toggle(explore, "제단 사용", plugin.ExploreShrines);
            Toggle(explore, "채집하며 탐험", plugin.ExploreGather);
            Toggle(explore, "광맥을 캐며 탐험", plugin.ExploreMine);
            Toggle(explore, "배고프면 식사", plugin.ExploreEat);
            Toggle(explore, "다 보면 아래층으로", plugin.ExploreDescend);
            Slider(explore, "쉬기 시작하는 체력 %", plugin.ExploreRestHpPercent, 0, 100);
            Slider(explore, "쉬기 시작하는 마나 %", plugin.ExploreRestManaPercent, 0, 100);
            Slider(explore, "탐험을 멈추는 체력 %", plugin.ExploreStopHpPercent, 0, 90);

            var repeat = menu.AddChild(T("반복과 영역"));
            repeat.AddButton(() => T("반복 방식") + ": " + T(TriggerName(plugin.Trigger.Value)), () => {
                plugin.Trigger.Value = (RepeatTrigger)(((int)plugin.Trigger.Value + 1) % 3);
            });
            Toggle(repeat, "비슷한 대상도 함께 (나무는 나무끼리)", plugin.SimilarTargets);
            Toggle(repeat, "아직 보지 못한 곳의 대상도 포함", plugin.UnseenTargets);
            Slider(repeat, "반복 범위 (칸)", plugin.Range, 1, 100);
            Slider(repeat, "영역 한 변의 최대 길이 (칸)", plugin.AreaMaxSide, 2, 60);

            var safety = menu.AddChild(T("안전과 보호"));
            Toggle(safety, "내가 만든 것 보호", plugin.ProtectOwned);
            Toggle(safety, "덤비는 적과 싸우고 계속하기", plugin.FightBack);
            Toggle(safety, "다치거나 적이 오면 멈추기", plugin.StopOnDanger);
            Toggle(safety, "짐이 너무 무거우면 멈추기", plugin.StopWhenOverweight);
            Slider(safety, "작업을 멈추는 스태미나 %", plugin.StopStaminaPercent, 0, 90);

            var farming = menu.AddChild(T("농사"));
            Toggle(farming, "성장 단계와 수확까지 남은 날 표시", plugin.GrowthInfo);
            Toggle(farming, "조사 키로 심은 씨앗 보기", plugin.ExamineCrop);
            Toggle(farming, "비료로 과일나무 다시 열매 맺기", plugin.RegrowFruitTrees);

            var keys = menu.AddChild(T("단축키"));
            Key(keys, "탐험 시작·중지", plugin.ExploreKey);
            Key(keys, "내려가는 계단으로 이동", plugin.StairsDownKey);
            Key(keys, "올라가는 계단으로 이동", plugin.StairsUpKey);
            Key(keys, "영역 지정", plugin.AreaKey);
            Key(keys, "같은 대상 반복", plugin.HoldKey);
            Key(keys, "작업 중지 (추가 키)", plugin.StopKey);
            Key(keys, "설정", plugin.SettingsKey);

            Toggle(menu, "상태 표시줄", plugin.ShowStatus);
        }

        static string TriggerName(RepeatTrigger trigger) {
            switch (trigger) {
                case RepeatTrigger.Always: return "항상";
                case RepeatTrigger.Off: return "끔";
            }
            return "키를 누르고 있을 때";
        }

        static void Toggle(UIContextMenu menu, string label, ConfigEntry<bool> entry) {
            menu.AddToggle(T(label), entry.Value, on => entry.Value = on);
        }

        static void Slider(UIContextMenu menu, string label, ConfigEntry<int> entry, int min, int max) {
            menu.AddSlider(T(label), value => ((int)value).ToString(), entry.Value, value => entry.Value = (int)value, min, max, true, false);
        }

        // A key is chosen in the game's own key dialog. Delete clears it there, and Esc keeps the old key.
        static void Key(UIContextMenu menu, string label, ConfigEntry<KeyCode> entry) {
            string name = T(label);
            menu.AddButton(name + ": " + Keys.Name(entry.Value), () => {
                var map = new EInput.KeyMap { action = EAction.None, key = entry.Value };
                var dialog = Dialog.Keymap(map);
                if (dialog.textDetail != null) dialog.textDetail.SetText(AutoText.T("'{0}'에 쓸 키를 누른다", name));
                dialog.SetOnKill(() => {
                    if (map.key == entry.Value) return;
                    entry.Value = map.key;
                    Indicator.Flash(name + ": " + Keys.Name(map.key));
                });
            });
        }

        internal static string KeyHelp() {
            var plugin = Plugin.Instance;
            string explore = Keys.Name(plugin.ExploreKey.Value);
            var text = new StringBuilder();
            text.Append(explore).Append("  ").AppendLine(T("탐험 시작·중지"));
            text.Append("Shift+").Append(explore).Append("  ").AppendLine(T("탐험 중 채집·채굴 전환"));
            text.Append("Ctrl+").Append(explore).Append("  ").AppendLine(T("아이템 줍기 켬·끔"));
            text.Append(Keys.Name(plugin.StairsDownKey.Value)).Append("  ").AppendLine(T("내려가는 계단으로 이동"));
            text.Append(Keys.Name(plugin.StairsUpKey.Value)).Append("  ").AppendLine(T("올라가는 계단으로 이동"));
            text.Append(Keys.Name(plugin.HoldKey.Value)).Append(" + ").Append(T("채굴·수확")).Append("  ").AppendLine(T("같은 대상 반복"));
            text.Append(Keys.Name(plugin.AreaKey.Value)).Append(" + ").Append(T("좌클릭")).Append("  ").AppendLine(T("영역 지정"));
            text.Append(Keys.Name(plugin.SettingsKey.Value)).Append("  ").AppendLine(T("설정"));
            text.Append(T("지도 클릭, 이동, Esc로 멈춘다"));
            return text.ToString();
        }

        static void ShowKeys() { Dialog.Ok(KeyHelp()); }
    }
}
