using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>One place for the look of the Cats HUD: palette, fonts, sizes, panel / text / icon factories (mockups: Docs/UI_Refs).</summary>
    public static class CatsUi
    {
        public static readonly Color Charcoal = Hex(0x242822), Cream = Hex(0xF4EDDB), Sage = Hex(0xAFCA9A), Brick = Hex(0xF08F77), Amber = Hex(0xF1C478);
        public static readonly Color Muted = new Color(0.957f, 0.929f, 0.859f, 0.62f), Track = Hex(0x5B6156);
        public const int Small = 17, Body = 22, Title = 30, Big = 46, Huge = 96;

        public static Font Semi, Bold;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        public static void Init(Font semi, Font bold, Sprite[] all)
        {
            Semi = semi; Bold = bold; sprites.Clear();
            foreach (var s in all) if (s != null) sprites[s.name] = s;
            foreach (var s in Resources.LoadAll<Sprite>("CatsUi")) sprites[s.name] = s;
        }

        public static Sprite Sprite(string n) => sprites.TryGetValue(n, out var s) ? s : null;
        public static Sprite Icon(string n) => sprites.TryGetValue("i_" + n, out var s) ? s : null;

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Img(RectTransform rt, string sprite, Color c, bool sliced = false)
        {
            var i = rt.gameObject.AddComponent<Image>();
            if (sprite != null && sprites.TryGetValue(sprite, out var s)) i.sprite = s;
            i.color = c; i.raycastTarget = false;
            if (sliced) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.4f; }
            return i;
        }

        public static Image Panel(RectTransform rt) => Img(rt, "p_panel", Color.white, true);
        /// <summary>A torn piece of paper: everything the cats own or need to know now. Ink on it is dark.</summary>
        public static Image Scrap(RectTransform rt) { var i = Img(rt, "ui_scrap", Color.white, true); i.pixelsPerUnitMultiplier = 1.5f; return i; }
        /// <summary>The bright colours of the dark panels, as ink on paper.</summary>
        public static Color Ink(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return s < 0.2f ? Charcoal : Color.HSVToRGB(h, Mathf.Clamp01(s * 1.6f + 0.25f), Mathf.Min(v, 0.42f)); }

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool bold = false)
        {
            Vector2 pivot = new Vector2(((int)align % 3) * 0.5f, 1f - ((int)align / 3) * 0.5f);
            return Label(Rect(parent, "Text", anchor, pivot, pos, box), text, size, c, align, bold);
        }

        public static Text Label(RectTransform rt, string text, int size, Color c, TextAnchor align, bool bold = false)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold ? Bold : Semi; t.text = Loc.T(text); t.fontSize = size; t.color = c; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; LocText.On(t, text);
            return t;
        }

        /// <summary>Dark rim for text that floats over the scene without a panel.</summary>
        public static void Rim(Text t, float w = 2f)
        {
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.14f, 0.157f, 0.133f, 0.95f); o.effectDistance = new Vector2(w, -w);
            var o2 = t.gameObject.AddComponent<Outline>(); o2.effectColor = o.effectColor; o2.effectDistance = new Vector2(w, w);
        }

        public static void Show(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        public static float Width(Text t) => t.preferredWidth;
    }

    /// <summary>"Icon + word + key" chip from the mockup; sizes itself to the words.</summary>
    public class HintChip
    {
        public readonly RectTransform root;
        readonly Image icon, keyBg, fill;
        readonly Text word, key;
        string last;
        float pop;

        public HintChip(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Color? player = null)
        {
            root = CatsUi.Rect(parent, "Hint", anchor, pivot, pos, new Vector2(200f, 50f));
            CatsUi.Scrap(root);
            fill = CatsUi.Img(CatsUi.Fill(root, "Progress", Vector2.zero, new Vector2(0f, 1f)), "p_solid", new Color(CatsUi.Sage.r, CatsUi.Sage.g, CatsUi.Sage.b, 0.75f), true);
            fill.rectTransform.offsetMin = new Vector2(8f, 9f); fill.rectTransform.offsetMax = new Vector2(0f, -9f);
            icon = CatsUi.Img(CatsUi.Rect(root, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(27f, 27f)), null, CatsUi.Charcoal);
            word = CatsUi.Label(root, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(10f, 40f), true);
            keyBg = CatsUi.Img(CatsUi.Rect(root, "Key", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(40f, 32f)), "ui_key", player ?? CatsUi.Amber, true);
            key = CatsUi.Label(keyBg.transform, "", CatsUi.Small, CatsUi.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 30f), true);
        }

        public float Width => root.sizeDelta.x;
        /// <summary>The key goes down and up by itself: shows the press instead of describing it. Hold = stays down longer.</summary>
        public void Press(float t) { float k = Mathf.Repeat(t, 1.3f), d = k < 0.12f ? k / 0.12f : k < 0.75f ? 1f : Mathf.Clamp01(1f - (k - 0.75f) / 0.12f); keyBg.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.08f, 0.96f, d); keyBg.rectTransform.anchoredPosition = new Vector2(-14f, Mathf.Lerp(5f, -2f, d)); }

        public void Set(string ic, string text, string k, Color? mark = null, float progress = 0f)
        {
            CatsUi.Show(root, true); text = Loc.T(text); k = Loc.T(k);
            string sig = ic + text + k;
            if (sig != last)
            {
                last = sig; pop = 1f;
                icon.sprite = CatsUi.Icon(ic); word.text = text; key.text = k ?? "";
                bool hasKey = !string.IsNullOrEmpty(k);
                CatsUi.Show(keyBg, hasKey);
                float kw = hasKey ? Mathf.Max(34f, CatsUi.Width(key) + 18f) : 0f;
                keyBg.rectTransform.sizeDelta = new Vector2(kw, 32f);
                root.sizeDelta = new Vector2(50f + CatsUi.Width(word) + (hasKey ? 12f + kw + 14f : 20f), 50f);
            }
            icon.color = mark.HasValue ? CatsUi.Ink(mark.Value) : CatsUi.Charcoal;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f); fill.enabled = progress > 0.01f;
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 6f);
            root.localScale = Vector3.one * (1f + 0.12f * pop);
        }

        /// <summary>Stand next to the thing it talks about (canvas point of this half) instead of a fixed place.</summary>
        public void At(Vector2 p)
        {
            bool fresh = !root.gameObject.activeSelf || last == null; root.anchorMin = root.anchorMax = Vector2.zero;
            root.anchoredPosition = fresh || (root.anchoredPosition - p).sqrMagnitude > 90000f ? p : Vector2.Lerp(root.anchoredPosition, p, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
        }

        public void Hide() { last = null; CatsUi.Show(root, false); }
    }
}
