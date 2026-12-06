using UnityEngine;
using UnityEngine.UI;

namespace HamAuto {
    // Tells the player what the mod is about to do and what it is doing, in the two places where
    // the game itself tells it, and in the game's own lettering. While the player aims, the cue
    // stands under the game's act hint beside the pointer. While a job runs, and for a moment after
    // it stops, one line stands on the game's progress gauge under the character. Nothing here
    // takes clicks or covers the map with a panel.
    internal static class Indicator {
        const float StopSeconds = 4f, FlashSeconds = 2f, HintSeconds = 4f;
        const float AimY = 34f;                 // under the game's act hint, in the units of its own offsets
        const float WorkLift = 17f;             // from the middle of the gauge to the foot of the line
        static string flash;
        static float flashTime = -100f, jobTime = -100f;
        static Job hinted;
        static Text aim, work;
        static string aimShown, workShown;

        // The text of the cue and of the line, for the QA entry.
        internal static string Current { get; private set; }

        internal static void Tick() {
            string aimText = null, workText = null;
            if (Auto.Ready() && Plugin.Instance.ShowStatus.Value) {
                string area = Area.Status();
                workText = Work();
                aimText = area ?? (Auto.Active == null ? Armed() : null);
                Current = area ?? workText ?? aimText;
            } else {
                Current = null;
            }
            if (aimText != null && !aim) aim = BuildAim();
            if (workText != null && !work) work = BuildWork();
            Show(aim, aimText, ref aimShown, 24);
            Show(work, workText, ref workShown, 14);
            Place();
        }

        // A short notice, such as a switch the player just flipped with a key.
        internal static void Flash(string text) {
            flash = text;
            flashTime = Time.unscaledTime;
            Auto.LastStopTime = -100f;
        }

        // The line on the gauge: a notice, the running job, or how the last job ended.
        static string Work() {
            if (flash != null && Time.unscaledTime - flashTime < FlashSeconds) return flash;
            var job = Auto.Active;
            if (job != null) {
                if (!ReferenceEquals(job, hinted)) { hinted = job; jobTime = Time.unscaledTime; }
                string status = job.Status();
                // How to stop is said once, when the job starts. After that the line is as short as it can be.
                int hint = status.IndexOf('\n');
                if (hint > 0 && Time.unscaledTime - jobTime > HintSeconds) status = status.Substring(0, hint);
                return status;
            }
            hinted = null;
            if (Auto.LastSummary != null && Time.unscaledTime - Auto.LastStopTime < StopSeconds) return Auto.LastSummary;
            return null;
        }

        // The cue beside the pointer while a repeat is armed: how many targets the act under the
        // pointer would continue with. Their tiles are marked as long as the cue shows.
        static string Armed() {
            var plugin = Plugin.Instance;
            if (plugin.Trigger.Value == RepeatTrigger.Off && !Repeat.ForceArmed) return null;
            if (!Repeat.Armed() || EClass.ui.IsActive) { Preview.Clear(); return null; }
            if (Preview.Update()) {
                Preview.Draw();
                return AutoText.T("반복 · 대상 {0}곳", Preview.Count);
            }
            // With the key held and nothing to repeat under the pointer, the key is still acknowledged.
            return plugin.Trigger.Value == RepeatTrigger.Hold && EClass.pc.Tool != null ? AutoText.T("반복 준비") : null;
        }

        static void Show(Text label, string text, ref string shown, int small) {
            if (!label) { shown = null; return; }
            if (text == null) {
                if (label.gameObject.activeSelf) label.gameObject.SetActive(false);
                return;
            }
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            if (text == shown) return;
            shown = text;
            // The game's interface font has no middle dot and leaves a wide hole for it.
            text = text.Replace(" · ", "  ");
            int hint = text.IndexOf('\n');
            label.text = hint < 0 ? text : text.Substring(0, hint) + "\n<size=" + small + ">" + text.Substring(hint + 1) + "</size>";
        }

        // Called again late in the frame, after the game has moved its own hints.
        internal static void Place() {
            if (!Auto.Ready()) return;
            if (aim && aim.gameObject.activeSelf) {
                var hud = EClass.ui.hud;
                // The game scales the offsets of its pointer hints this way, so the cue keeps its place beside them.
                float scale = Mathf.Max(1f, EClass.screen.Zoom) / EClass.core.uiScale;
                aim.rectTransform.anchoredPosition = new Vector2(hud.rightTextPos.x, AimY) * scale;
                if (Preview.Forced != null && hud.transRight) {
                    Vector3 at = Camera.main.WorldToScreenPoint(Preview.Forced.PositionAuto());
                    at.z = 0f;
                    hud.transRight.position = at;
                    hud.transRight.SetActive(true);
                }
            }
            if (work && work.gameObject.activeSelf) {
                var gauge = GaugeText();
                if (gauge) {
                    var from = gauge.rectTransform;
                    work.rectTransform.position = from.position + new Vector3(0f, WorkLift * from.lossyScale.y, 0f);
                }
            }
        }

        static Text GaugeText() {
            var turn = EClass.ui ? EClass.ui.autoTurn : null;
            return turn && turn.gauge ? turn.gauge.textNow : null;
        }

        // A sibling of the game's act hints at the pointer, with their font, size and outline.
        static Text BuildAim() {
            var hud = EClass.ui.hud;
            Text like = hud.textWheel ? hud.textWheel : hud.textRight;
            if (!like || !hud.transRight) return null;
            var label = Make("HamAutoAim", hud.transRight, like);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 1f);
            rect.localScale = like.rectTransform.localScale;
            label.alignment = TextAnchor.UpperLeft;
            label.color = new Color(1f, .87f, .45f, 1f);
            aimShown = null;
            return label;
        }

        // A line over the game's progress gauge, with the lettering of the gauge.
        static Text BuildWork() {
            var like = GaugeText();
            if (!like) return null;
            // The gauge is switched off between acts, so the line lives beside it and not inside it.
            var label = Make("HamAutoStatus", EClass.ui.autoTurn.transform.parent, like);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, 0f);
            rect.localScale = Vector3.one;
            label.alignment = TextAnchor.LowerCenter;
            label.fontSize = like.fontSize + 3;
            label.color = new Color(.97f, .91f, .74f, 1f);
            if (!label.GetComponent<Outline>()) {
                var edge = label.gameObject.AddComponent<Outline>();
                edge.effectColor = new Color(0f, 0f, 0f, .8f);
                edge.effectDistance = new Vector2(1f, -1f);
            }
            workShown = null;
            return label;
        }

        // A plain text with the look of one of the game's texts: its font, size, outlines and shadow.
        static Text Make(string name, Transform parent, Text like) {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.sizeDelta = Vector2.zero;
            label.font = like.font;
            label.fontSize = like.fontSize;
            label.fontStyle = like.fontStyle;
            label.lineSpacing = like.lineSpacing;
            label.material = like.material;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = true;
            label.raycastTarget = false;
            foreach (var effect in like.GetComponents<Shadow>()) {
                // Outline is a kind of Shadow, so this copies both.
                var copy = (Shadow)label.gameObject.AddComponent(effect.GetType());
                copy.effectColor = effect.effectColor;
                copy.effectDistance = effect.effectDistance;
                copy.useGraphicAlpha = effect.useGraphicAlpha;
            }
            label.gameObject.SetActive(false);
            return label;
        }
    }
}
