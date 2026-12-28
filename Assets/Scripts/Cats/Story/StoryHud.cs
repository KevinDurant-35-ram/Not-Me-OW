using System;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>The page of a comic round the picture: paper border, his words on a scrap, stamps, the title, the ring of skipping, and the last screen with its three buttons.</summary>
    public class StoryHud : MonoBehaviour
    {
        static readonly Vector2 MC = new Vector2(0.5f, 0.5f), BC = new Vector2(0.5f, 0f), BR = new Vector2(1f, 0f); RectTransform canvas, page, words, stamp, title, end; Text line; Image stampImg, titleImg, flash; HintChip chip; float cutT = 9f, tilt, sayUntil, stampT = -1f, titleT = -1f, offerUntil, hold, flashT = 9f; bool right;
        static readonly System.Collections.Generic.Dictionary<string, Sprite> made = new System.Collections.Generic.Dictionary<string, Sprite>();
        static Sprite Make(string n, Vector4 border = default) { if (made.TryGetValue(n, out var old) && old != null) return old; var t = Resources.Load<Texture2D>("Story/" + n); return Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), MC, 100f, 0, SpriteMeshType.FullRect, border) is Sprite s ? made[n] = s : null; }

        public void Ready()
        {
            if (canvas != null) return; var go = new GameObject("StoryCanvas", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform, false); var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 30;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600f, 900f); s.matchWidthOrHeight = 0.5f; canvas = (RectTransform)go.transform;
            stamp = CatsUi.Rect(canvas, "Stamp", MC, MC, new Vector2(0f, 20f), new Vector2(980f, 364f)); stampImg = stamp.gameObject.AddComponent<Image>(); stampImg.raycastTarget = false; title = CatsUi.Rect(canvas, "Title", MC, MC, new Vector2(0f, -205f), new Vector2(1000f, 307f)); titleImg = title.gameObject.AddComponent<Image>(); titleImg.raycastTarget = false; titleImg.sprite = Make("title");
            page = CatsUi.Fill(canvas, "Page", Vector2.zero, Vector2.one); var f = page.gameObject.AddComponent<Image>(); f.sprite = Make("frame", Vector4.one * 96f); f.type = Image.Type.Sliced; f.fillCenter = false; f.raycastTarget = false; f.pixelsPerUnitMultiplier = 1.25f;
            words = CatsUi.Rect(canvas, "Words", BC, BC, new Vector2(0f, 62f), new Vector2(500f, 78f)); CatsUi.Scrap(words); line = CatsUi.Label(words, "", 40, CatsUi.Charcoal, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(900f, 60f), true);
            chip = new HintChip(canvas, BR, BR, new Vector2(-58f, 54f)); flash = CatsUi.Img(CatsUi.Fill(canvas, "Flash", Vector2.zero, Vector2.one), null, Color.clear); Clear(); Page(false);
        }

        public void Page(bool on) { Ready(); if (!on) Clear(); CatsUi.Show(page, on); }
        public void Clear() { if (canvas == null) return; CatsUi.Show(words, false); CatsUi.Show(stamp, false); CatsUi.Show(title, false); stampT = titleT = -1f; sayUntil = 0f; flash.color = Color.clear; flashT = 9f; }
        /// <summary>A new panel lands on the page.</summary>
        public void Cut() { cutT = 0f; right = !right; tilt = right ? 0.55f : -0.55f; DemoSound.Play("Panel_In", null, 0.8f); }
        public void Say(string ru, float seconds, bool top = false) { words.anchorMin = words.anchorMax = words.pivot = top ? new Vector2(0.5f, 1f) : BC; words.anchoredPosition = new Vector2(0f, top ? -58f : 62f); line.text = Loc.T(ru); words.sizeDelta = new Vector2(CatsUi.Width(line) + 92f, 90f); words.localScale = Vector3.one * 1.3f; CatsUi.Show(words, true); sayUntil = Time.time + seconds; }
        public void Stamp(bool ok) { stampImg.sprite = Make((ok ? "stamp_yes" : "stamp_no") + (Loc.En ? "_en" : "_ru")); stampT = 0f; CatsUi.Show(stamp, true); }
        public void StampOff() { CatsUi.Show(stamp, false); stampT = -1f; }
        public void Title() { titleT = 0f; CatsUi.Show(title, true); }
        public void Flash() => flashT = 0f;
        public void Offer(float seconds) => offerUntil = Time.unscaledTime + seconds;
        public void Hold(float k) => hold = k;

        static string Button() { var i = CatsRound.Instance.inputs; return i.Count > 0 ? i[0].Key(CatAction.Confirm) : "Пробел"; }

        void LateUpdate()
        {
            if (canvas == null) return; float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime; bool on = Story.Instance != null && Story.Instance.Busy && page.gameObject.activeSelf;
            if (on) { cutT += dt; float k = Mathf.Clamp01(cutT / 0.16f), o = 1f - (1f - k) * (1f - k); page.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.004f, o); page.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(tilt * 3f, tilt * 0.25f, o)); }
            if (words.gameObject.activeSelf) { words.localScale = Vector3.Lerp(words.localScale, Vector3.one, 1f - Mathf.Exp(-16f * dt)); if (Time.time > sayUntil) CatsUi.Show(words, false); }
            if (stampT >= 0f) { stampT += dt; float k = Mathf.Clamp01(stampT / 0.07f); stamp.localScale = Vector3.one * Mathf.Lerp(2.1f, 1f, k * k); stamp.localRotation = Quaternion.Euler(0f, 0f, 7f); stampImg.color = new Color(1f, 1f, 1f, k); }
            if (titleT >= 0f) { titleT += dt; float s = titleT < 0.09f ? Mathf.Lerp(2.4f, 1f, titleT / 0.09f) : 1f + 0.10f * Mathf.Exp(-(titleT - 0.09f) * 8f) * Mathf.Cos((titleT - 0.09f) * 30f); title.localScale = Vector3.one * s; title.localRotation = Quaternion.Euler(0f, 0f, -2.5f); }
            if (flashT < 1f) { flashT += dt; flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - flashT / 0.45f)); }
            bool ask = on && !Story.Instance.Ending && (hold > 0f || Time.unscaledTime < offerUntil); if (ask) chip.Set("arrow", "Держи: пропустить", Button(), null, hold); else chip.Hide();
        }

        // ------------------------------------------------------------------ the last screen
        /// <summary>The photo of the crew, what they did, three buttons.</summary>
        public void Ending(Texture photo, string score, Action again, Action scenes, Action menu)
        {
            Ready(); Clear(); CatsUi.Show(page, true); if (end != null) Destroy(end.gameObject); end = CatsUi.Fill(canvas, "End", Vector2.zero, Vector2.one); end.gameObject.AddComponent<GraphicRaycaster>(); CatsUi.Img(CatsUi.Fill(end, "Dim", Vector2.zero, Vector2.one), null, new Color(0.14f, 0.157f, 0.133f, 0.86f));
            var card = CatsUi.Rect(end, "Photo", MC, MC, new Vector2(-300f, 6f), new Vector2(760f, 560f)); card.localRotation = Quaternion.Euler(0f, 0f, 2.6f); CatsUi.Img(card, "p_solid", CatsUi.Cream, true); var pic = CatsUi.Rect(card, "Pic", MC, MC, new Vector2(0f, 34f), new Vector2(712f, 445f)).gameObject.AddComponent<RawImage>(); pic.texture = photo; pic.raycastTarget = false; if (photo == null) pic.color = CatsUi.Track;
            CatsUi.Label(card, "Бригада № 8", 34, CatsUi.Charcoal, TextAnchor.MiddleCenter, BC, new Vector2(0f, 42f), new Vector2(600f, 44f), true);
            var a = CatsUi.Label(end, "Продолжение следует", 58, CatsUi.Sage, TextAnchor.MiddleLeft, MC, new Vector2(140f, 236f), new Vector2(560f, 70f), true); float w = CatsUi.Width(a); if (w > 560f) a.fontSize = Mathf.FloorToInt(58f * 560f / w); CatsUi.Label(end, "", 25, CatsUi.Cream, TextAnchor.UpperLeft, MC, new Vector2(142f, 178f), new Vector2(560f, 90f), true).text = score;      // already in the right language
            var items = new System.Collections.Generic.List<Menu.MenuLine>(); float y = 50f; var box = CatsUi.Rect(end, "Buttons", MC, new Vector2(0f, 1f), new Vector2(140f, 60f), new Vector2(420f, 260f)); y = 0f;
            void Add(string icon, string text, Action act) { var it = Menu.MenuKit.Line(box, 0f, y, 400f, 62f, icon, text, 30, true, () => { if (chosen) return; chosen = true; AudioManager.Play(Sfx.UiConfirm); act(); }); y -= 74f; items.Add(it); }
            chosen = false; Add("paw", "Ещё раз", again); Add("eye", "Посмотреть сцены", scenes); Add("run", "В меню", menu); Menu.MenuKit.Column(items); First = items[0].target.gameObject;
        }
        bool chosen; public GameObject First { get; private set; }
        public void EndingOff() { if (end != null) Destroy(end.gameObject); end = null; First = null; Page(false); }
    }
}
