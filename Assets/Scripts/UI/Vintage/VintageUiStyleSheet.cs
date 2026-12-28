using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// v7 "Warm Mid-Century Cartoon Print" style sheet: one palette, one type ramp, one outline / shadow rule.
    ///  Paper Cream #FAF3E0 · Ink Charcoal #1F1A17 (3-4px outlines, hard offset shadow (+4,-4), zero blur)
    ///  Vermilion #E24E2B · Paint Mint #34B889 · Mustard #F3B70A
    /// Labels are UPPERCASE, 1-2 words; numerals are tabular (monospace digits of the runtime face).
    /// Every builder here sets raycastTarget = false unless asked, so decorative HUD never eats clicks.
    /// </summary>
    public static class VintageUiStyleSheet
    {
        public static readonly Color Cream = new Color32(0xFA, 0xF3, 0xE0, 0xFF);
        public static readonly Color Ink = new Color32(0x1F, 0x1A, 0x17, 0xFF);
        public static readonly Color Vermilion = new Color32(0xE2, 0x4E, 0x2B, 0xFF);
        public static readonly Color Mint = new Color32(0x34, 0xB8, 0x89, 0xFF);
        public static readonly Color Mustard = new Color32(0xF3, 0xB7, 0x0A, 0xFF);
        public static readonly Color CreamDim = new Color32(0xE9, 0xDF, 0xC6, 0xFF);
        public static readonly Color InkSoft = new Color32(0x1F, 0x1A, 0x17, 0x99);

        public const int Outline = 4;
        public static readonly Vector2 ShadowOffset = new Vector2(4f, -4f);
        public const float SafePad = 32f;

        // type ramp (reference 1920x1080)
        public const int Display = 44, Title = 30, Label = 22, Small = 17, Numeral = 30;

        public static Font Face => UiKit.Font;

        /// <summary>Hard ink drop shadow (+4,-4), zero blur.</summary>
        public static Shadow HardShadow(Graphic g, float scale = 1f)
        {
            var sh = SfUtil.GetOrAdd<Shadow>(g.gameObject);
            sh.effectColor = Ink;
            sh.effectDistance = ShadowOffset * scale;
            sh.useGraphicAlpha = true;
            return sh;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false, bool raycast = false)
        {
            var rt = Rect(parent, name, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null && sprite.border.sqrMagnitude > 0f) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            img.preserveAspect = !sliced && sprite != null;
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool shadow = false)
        {
            var rt = Rect(parent, name, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Face;
            t.fontStyle = FontStyle.Bold;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            if (shadow) HardShadow(t, 0.6f);
            return t;
        }

        /// <summary>Ink keycap with a cream legend ("F", "RMB", "E").</summary>
        public static RectTransform Keycap(Transform parent, string key, Vector2 anchor, Vector2 pos, float height = 34f)
        {
            float w = Mathf.Max(height, 16f + key.Length * height * (key.Length > 3 ? 0.36f : 0.44f));
            var cap = Img(parent, "Key_" + key, VintageUiSpriteForge.Get("keycap"), Color.white, anchor, pos, new Vector2(w, height), true);
            Txt(cap.transform, "Legend", key, Mathf.RoundToInt(height * (key.Length > 3 ? 0.42f : 0.56f)), Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(w, height));
            return cap.rectTransform;
        }

        public static string Upper(string s) => string.IsNullOrEmpty(s) ? s : s.ToUpperInvariant();
    }
}
