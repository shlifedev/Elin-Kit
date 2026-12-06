using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace HamSmartAbilities {
    // Test entry for the QA harness (scripts/qa: `call|HamSmartAbilities.Automation|Run|<step>`).
    // It drives the same code paths as the player's clicks and never runs on its own.
    public static class Automation {
        public static string Run(string step) {
            var p = (step ?? "").Split('|');
            switch (p[0]) {
                case "open": SmartCraft.Open(); return "opened";
                case "ability": {
                    var element = EClass.pc.elements.GetElement(SmartAbility.ElementId);
                    if (element == null) return "ERROR ability missing";
                    return element.GetType().Name + " " + element.Name + " | " + element.source.GetDetail();
                }
                case "use-ability": {
                    var pc = EClass.pc;
                    var act = pc.elements.GetElement(SmartAbility.Alias)?.act ?? ACT.Create(SmartAbility.Alias);
                    var cost = act.GetCost(pc);
                    string before = act.GetType().Name + " value=" + act.Value + " potential=" + act.vPotential + " cost=" + cost.type + ":" + cost.cost
                        + " cooldown=" + pc.HasCooldown(act.id) + " valid=" + act.ValidatePerform(pc, null, null) + " chance=" + pc.CalcCastingChance(act, 1);
                    bool turn = pc.UseAbility(act);
                    return (SmartCraft.Layer ? "" : "ERROR ") + before + " => turn=" + turn + " window=" + (SmartCraft.Layer ? "open" : "closed");
                }
                case "vanilla": EClass.ui.AddLayer<LayerCraft>().SetFactory(null); return "vanilla quick craft";
                case "vanilla-station": {
                    var thing = EClass._map.things.FirstOrDefault(t => t.id == p[1] && t.IsInstalled);
                    if (thing == null) return "ERROR no installed " + p[1];
                    if (thing.trait is TraitCrafter crafter && !crafter.IsFactory) LayerDragGrid.CreateCraft(crafter);
                    else EClass.ui.AddLayer<LayerCraft>().SetFactory(thing);
                    return "vanilla " + thing.Name;
                }
                case "stations":
                    return string.Join("; ", EClass._map.things.Where(t => t.IsInstalled && t.trait is TraitCrafter)
                        .Select(t => t.id + ":" + t.trait.GetType().Name + "@" + t.pos.x + "," + t.pos.z));
                case "icon": {
                    // Saves the Quick Craft icon and the Smart Craft icon side by side, four times enlarged.
                    var quick = EClass.sources.elements.map[6012].GetSprite();
                    var smart = EClass.sources.elements.map[SmartAbility.ElementId].GetSprite();
                    if (smart == quick || smart.texture == quick.texture) return "ERROR the ability uses the Quick Craft icon";
                    var plain = SmartAbility.Pixels(quick);
                    var red = smart.texture;
                    int w = red.width, h = red.height;
                    const int Zoom = 4;
                    var sheet = new Texture2D(w * 2 * Zoom, h * Zoom, TextureFormat.RGBA32, false);
                    for (int y = 0; y < h * Zoom; y++)
                        for (int x = 0; x < w * 2 * Zoom; x++) {
                            int sx = x / Zoom, sy = y / Zoom;
                            sheet.SetPixel(x, y, sx < w ? plain.GetPixel(sx, sy) : red.GetPixel(sx - w, sy));
                        }
                    Directory.CreateDirectory(Plugin.DataDir);
                    string file = Path.Combine(Plugin.DataDir, "ability-icon.png");
                    File.WriteAllBytes(file, sheet.EncodeToPNG());
                    return "icon " + w + "x" + h + " saved to " + file;
                }
                case "dump": {
                    Directory.CreateDirectory(Plugin.DataDir);
                    string path = Path.Combine(Plugin.DataDir, p[1] + ".txt");
                    var text = new StringBuilder();
                    foreach (var layer in EClass.ui.layers) Dump(layer.transform, 0, text, p.Length > 2 ? int.Parse(p[2]) : 99);
                    File.WriteAllText(path, text.ToString());
                    return "dumped " + EClass.ui.layers.Count + " layers to " + path;
                }
                default: return SmartCraft.Automate(p);
            }
        }

        static void Dump(Transform t, int depth, StringBuilder text, int maxDepth) {
            text.Append(' ', depth * 2).Append(t.gameObject.activeSelf ? "" : "(off) ").Append(t.name);
            if (t is RectTransform r)
                text.Append("  pos=").Append(r.anchoredPosition).Append(" size=").Append(r.rect.size).Append(" anchor=").Append(r.anchorMin).Append(r.anchorMax).Append(" pivot=").Append(r.pivot);
            foreach (var c in t.GetComponents<Component>()) {
                if (!c || c is Transform || c is CanvasRenderer) continue;
                text.Append("  [").Append(c.GetType().Name);
                if (c is Text label) text.Append(" \"").Append((label.text ?? "").Replace("\n", "\\n")).Append("\" font=").Append(label.font ? label.font.name : "-").Append(" size=").Append(label.fontSize).Append(" color=").Append(ColorUtility.ToHtmlStringRGBA(label.color)).Append(" align=").Append(label.alignment);
                else if (c is Image image) text.Append(" sprite=").Append(image.sprite ? image.sprite.name : "-").Append(" color=").Append(ColorUtility.ToHtmlStringRGBA(image.color)).Append(" type=").Append(image.type);
                else if (c is LayoutGroup group) text.Append(" padding=").Append(group.padding).Append(" align=").Append(group.childAlignment);
                else if (c is LayoutElement element) text.Append(" min=").Append(element.minWidth).Append('x').Append(element.minHeight).Append(" pref=").Append(element.preferredWidth).Append('x').Append(element.preferredHeight).Append(" flex=").Append(element.flexibleWidth).Append('x').Append(element.flexibleHeight);
                text.Append(']');
            }
            text.Append('\n');
            if (depth >= maxDepth) return;
            for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, text, maxDepth);
        }
    }
}
