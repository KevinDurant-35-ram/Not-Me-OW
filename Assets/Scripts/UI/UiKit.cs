using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>Tiny code-first uGUI factory with the cartoon / vintage-repair look (bold outlined text, forged sprites).</summary>
    public static class UiKit
    {
        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static UiSpriteLibrary Library;

        public static Sprite S(string name)
        {
            var s = Library != null ? Library.Get(name) : null;
            return s != null ? s : UiSpritePainter.RuntimeSprite(name);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Img(Transform parent, string sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, string name = null)
        {
            var rt = Rect(name ?? ("Img_" + sprite), parent, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = string.IsNullOrEmpty(sprite) ? null : S(sprite);
            img.color = color;
            img.raycastTarget = false;
            if (img.sprite != null && img.sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Txt(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, bool outline = true, string name = null)
        {
            var rt = Rect(name ?? "Text", parent, anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = UiSpritePainter.Charcoal;
                o.effectDistance = new Vector2(Mathf.Max(2f, size / 14f), -Mathf.Max(2f, size / 14f));
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.45f);
                sh.effectDistance = new Vector2(0, -Mathf.Max(3f, size / 9f));
            }
            return t;
        }

        public static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, string sprite = "button", int fontSize = 34)
        {
            var img = Img(parent, sprite, Color.white, anchor, pos, size, "Btn_" + label);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.8f, 0.7f);
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            b.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
            if (onClick != null) b.onClick.AddListener(onClick);
            Txt(img.transform, label, fontSize, UiSpritePainter.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 2), size, false, "Label");
            img.gameObject.AddComponent<UiHoverPunch>();
            return b;
        }

        public static Slider SliderRow(Transform parent, string label, float min, float max, float value, Vector2 pos, Action<float> onChange, out Text valueText)
        {
            var row = Rect("Row_" + label, parent, new Vector2(0.5f, 0.5f), pos, new Vector2(760, 56));
            Txt(row, label, 28, UiSpritePainter.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(130, 0), new Vector2(260, 50));
            var bg = Img(row, "bar_bg", Color.white, new Vector2(0.5f, 0.5f), new Vector2(70, 0), new Vector2(380, 34), "Track");
            bg.raycastTarget = true;
            var fillArea = Rect("FillArea", bg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 24));
            var fill = Img(fillArea, "bar_fill", UiSpritePainter.Mint, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0, 24), "Fill");
            fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(1, 1); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect("HandleArea", bg.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(350, 34));
            var handle = Img(handleArea, "circle", UiSpritePainter.Mustard, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40, 40), "Handle");
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f); handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            var s = bg.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = value;
            var vt = Txt(row, value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), 26, UiSpritePainter.Mustard, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-50, 0), new Vector2(110, 50));
            valueText = vt;
            s.onValueChanged.AddListener(v => { vt.text = v.ToString(max > 10 ? "0" : "0.##", System.Globalization.CultureInfo.InvariantCulture); onChange?.Invoke(v); });
            return s;
        }

        public static CanvasGroup Group(Transform parent, string name)
        {
            var rt = Stretch(name, parent);
            return rt.gameObject.AddComponent<CanvasGroup>();
        }

        public static void Show(CanvasGroup g, bool on)
        {
            if (g == null) return;
            g.alpha = on ? 1f : 0f;
            g.interactable = on;
            g.blocksRaycasts = on;
            if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
        }

        public static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
    }

    /// <summary>Punchy hover scale for buttons and cards.</summary>
    public class UiHoverPunch : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public float hoverScale = 1.07f;
        float target = 1f;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { target = hoverScale; if (Time.unscaledTime - lastHoverSfx > 0.06f) { lastHoverSfx = Time.unscaledTime; AudioManager.Play(Sfx.UiHover, null, 0.7f); } }
        static float lastHoverSfx = -1f;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { target = 1f; }
        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
