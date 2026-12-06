using System;
using System.Reflection;
using UnityEngine;

namespace HamSmartAbilities {
    // The ability the player uses to open the Smart Craft window.
    public class ActSmartCraft : Ability {
        public override bool Perform() {
            SmartCraft.Open();
            return false;
        }
    }

    // Adds the ability to the element table as a copy of the game's Quick Craft row,
    // so cost, category and targeting follow the game's own ability.
    internal static class SmartAbility {
        internal const int ElementId = 961201;
        internal const string Alias = "ActSmartCraft";
        const int QuickCraftId = 6012;
        const string IconSheet = "Media/Graphics/Icon/Element/icon_ability";

        internal static void Register() {
            var elements = EClass.sources ? EClass.sources.elements : null;
            if (elements == null || elements.rows == null || elements.map == null) return;
            if (!elements.map.TryGetValue(QuickCraftId, out var origin)) return;
            ClassCache.caches.dict[Alias] = () => new ActSmartCraft();
            if (!elements.map.TryGetValue(ElementId, out var row)) {
                row = new SourceElement.Row();
                foreach (FieldInfo field in typeof(SourceElement.Row).GetFields(BindingFlags.Instance | BindingFlags.Public))
                    field.SetValue(row, field.GetValue(origin));
                row.id = ElementId;
                row.alias = Alias;
                row.type = Alias;
                row.sort = origin.sort + 1;
                elements.rows.Add(row);
                elements.map[ElementId] = row;
                elements.alias[Alias] = row;
                Plugin.Note("Ability registered: " + Alias + " (" + ElementId + ")");
            }
            ApplyNames();
            ACT.dict[Alias] = ACT.Create(row);
            var icon = SpriteSheet.Get(IconSheet, origin.alias);
            if (icon && !SpriteSheet.dict.ContainsKey(Alias)) SpriteSheet.dict[Alias] = RedIcon(icon) ?? icon;
        }

        // A red copy of the Quick Craft icon, so the two abilities can be told apart in the list and on the hot bar.
        // The icon sheet is not readable, so the pixels come through a render texture.
        internal static Sprite RedIcon(Sprite source) {
            try {
                Texture2D sheet = source.texture;
                var copy = Pixels(source);
                int width = copy.width, height = copy.height;
                var pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Redden(pixels[i]);
                copy.SetPixels32(pixels);
                copy.Apply();
                copy.name = Alias;
                copy.filterMode = sheet.filterMode;
                copy.wrapMode = TextureWrapMode.Clamp;
                copy.hideFlags = HideFlags.HideAndDontSave;
                var sprite = Sprite.Create(copy, new Rect(0, 0, width, height), new Vector2(.5f, .5f), source.pixelsPerUnit);
                sprite.name = Alias;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            } catch (Exception e) {
                Plugin.Warn("Ability icon: " + e.Message);
                return null;
            }
        }

        // A readable copy of the part of the sheet that the sprite shows.
        internal static Texture2D Pixels(Sprite source) {
            Texture2D sheet = source.texture;
            Rect rect = source.textureRect;
            var target = RenderTexture.GetTemporary(sheet.width, sheet.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(sheet, target);
            RenderTexture.active = target;
            var copy = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(rect.x, rect.y, rect.width, rect.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return copy;
        }

        // Turns the stone behind the hammer red and keeps its shading. The cool steel of the hammer head
        // and the skin of the hand, which is much redder than the stone, stay as they are.
        static Color32 Redden(Color32 c) {
            Color.RGBToHSV(c, out float hue, out float saturation, out float value);
            if (hue > .5f && hue < .85f && saturation > .08f) return c;
            if (c.r - c.g > 45 && value > .5f) return c;
            Color shade = Color.HSVToRGB(0f, Mathf.Clamp01(saturation * 1.2f + .45f), Mathf.Clamp01(value * 1.08f));
            shade.a = c.a / 255f;
            return shade;
        }

        // The element table has an English and a Japanese column. Every other language reads the
        // English column, which a language package overwrites with its own text.
        internal static void ApplyNames() {
            var elements = EClass.sources ? EClass.sources.elements : null;
            if (elements == null || elements.map == null || !elements.map.TryGetValue(ElementId, out var row)) return;
            row.name_JP = SmartText.In("JP", "똑똑한 제작");
            row.detail_JP = SmartText.In("JP", "맵에 있는 모든 설비의 제조법을 한 화면에 모아 크래프트한다.");
            row.name = SmartText.T("똑똑한 제작");
            row.detail = SmartText.T("맵에 있는 모든 설비의 제조법을 한 화면에 모아 크래프트한다.");
        }

        internal static void Grant() {
            if (EClass.pc == null || EClass.pc.elements == null) return;
            if (EClass.sources.elements.map.ContainsKey(ElementId) && !EClass.pc.elements.Has(ElementId))
                EClass.pc.elements.SetBase(ElementId, 1);
        }
    }
}
