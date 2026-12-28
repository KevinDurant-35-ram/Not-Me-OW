using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>Lines, sliders, switches and key plates shared by the main menu and the pause menu, so both look and answer the same.</summary>
    public class MenuKit
    {
        static readonly Vector2 TL = new Vector2(0f, 1f), ML = new Vector2(0f, 0.5f), MR = new Vector2(1f, 0.5f), MC = new Vector2(0.5f, 0.5f);
        public readonly List<Action> relabel = new List<Action>();
        float saveAt = -1f;
        static SettingsManager S => SettingsManager.Instance;

        // ------------------------------------------------------------------ the device in hand
        public enum Device { Keys, Mouse, Pad }
        public Device Last { get; private set; } = Device.Keys;
        public Gamepad Pad { get; private set; }
        readonly KeyboardMouseInput keys = new KeyboardMouseInput();
        public ICatInput InHand => Last == Device.Pad && Pad != null ? new GamepadInput(Pad) : (ICatInput)keys;
        bool Sony => Pad is UnityEngine.InputSystem.DualShock.DualShockGamepad;
        public string ConfirmKey() => Last == Device.Pad ? InHand.Key(CatAction.Confirm) : Last == Device.Mouse ? Loc.T("ЛКМ") : "Enter";
        public string BackKey() => Last == Device.Pad ? (Sony ? Loc.T("Круг") : "B") : "Esc";
        public string MeowKey() => Last == Device.Pad ? (Sony ? Loc.T("Треугольник") : "Y") : "Q";

        /// <summary>What was pressed this frame on any device. extra = a confirm the UI module does not know about (space).</summary>
        public void Poll(out bool confirm, out bool extra, out bool back, out bool meow)
        {
            confirm = extra = back = meow = false; var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.anyKey.wasPressedThisFrame)
            {
                Last = Device.Keys; extra = k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame; confirm = extra || k.enterKey.wasPressedThisFrame;
                back = k.escapeKey.wasPressedThisFrame; meow = k.qKey.wasPressedThisFrame || k.slashKey.wasPressedThisFrame;
            }
            if (m != null && (m.delta.ReadValue().sqrMagnitude > 4f || m.leftButton.wasPressedThisFrame)) { Last = Device.Mouse; confirm |= m.leftButton.wasPressedThisFrame; }
            foreach (var g in Gamepad.all)
            {
                bool a = g.buttonSouth.wasPressedThisFrame, b = g.buttonEast.wasPressedThisFrame, y = g.buttonNorth.wasPressedThisFrame;
                if (!(a || b || y || g.dpad.ReadValue().sqrMagnitude > 0.2f || g.leftStick.ReadValue().sqrMagnitude > 0.2f)) continue;
                Last = Device.Pad; Pad = g; confirm |= a; back |= b; meow |= y;
            }
            if (Last == Device.Pad && (Pad == null || !Pad.added)) Last = Device.Keys;
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A line that can hold the focus. onClick null = the caller puts its own Selectable on it.</summary>
        public static MenuLine Line(RectTransform parent, float x, float y, float w, float h, string icon, string text, int size, bool panel, UnityEngine.Events.UnityAction onClick)
        {
            var rt = CatsUi.Rect(parent, text, TL, ML, new Vector2(x, y - h * 0.5f), new Vector2(w, h));
            var it = rt.gameObject.AddComponent<MenuLine>();
            if (panel) it.back = CatsUi.Scrap(rt);
            else
            {
                it.rest = new Color(1f, 1f, 1f, 0f); it.lit = new Color(CatsUi.Charcoal.r, CatsUi.Charcoal.g, CatsUi.Charcoal.b, 0.12f); it.grow = 0.015f;
                it.back = CatsUi.Img(rt, "p_solid", it.rest, true);
            }
            it.back.raycastTarget = true;
            it.accent = CatsUi.Img(CatsUi.Rect(rt, "Accent", ML, ML, Vector2.zero, new Vector2(0f, h - 18f)), null, CatsUi.Ink(CatsUi.Brick));
            float tx = 16f;
            if (icon != null)
            {
                float q = h * 0.55f; tx = 70f;
                it.icon = CatsUi.Img(CatsUi.Rect(rt, "Icon", ML, MC, new Vector2(37f, 0f), new Vector2(q, q)), "i_" + icon, CatsUi.Charcoal);
            }
            it.label = CatsUi.Label(rt, text, size, CatsUi.Charcoal, TextAnchor.MiddleLeft, ML, new Vector2(tx, 0f), new Vector2(w - tx, h), true);
            if (onClick != null)
            {
                var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = it.back; b.onClick.AddListener(onClick); it.target = b;
            }
            return it;
        }

        /// <summary>Plate with a key of the device in hand.</summary>
        public void Plate(Transform parent, Vector2 anchor, Vector2 pos, Func<string> key, Func<bool> visible)
        {
            var bg = CatsUi.Img(CatsUi.Rect(parent, "Key", anchor, MR, pos, new Vector2(40f, 30f)), "ui_key", CatsUi.Amber, true);
            var t = CatsUi.Label(bg.transform, "", CatsUi.Small, CatsUi.Charcoal, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(10f, 30f), true);
            relabel.Add(() =>
            {
                CatsUi.Show(bg, visible == null || visible()); string k = key(); if (t.text == k) return;
                t.text = k; bg.rectTransform.sizeDelta = new Vector2(Mathf.Max(32f, CatsUi.Width(t) + 16f), 30f);
            });
        }

        public void Key(MenuLine it, Func<string> key, bool onFocus) => Plate(it.transform, MR, new Vector2(-12f, 0f), key, onFocus ? () => it.Focused : (Func<bool>)null);

        public static void Column(IReadOnlyList<MenuLine> l)
        {
            for (int i = 0; i < l.Count; i++)
                l[i].target.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = l[(i + l.Count - 1) % l.Count].target, selectOnDown = l[(i + 1) % l.Count].target };
        }

        /// <summary>"Icon, words, key" rows of the controls page.</summary>
        public void Controls(RectTransform p, float top)
        {
            void Row(int i, string icon, string text, Func<string> key)
            {
                float y = top - i * 42f;
                CatsUi.Img(CatsUi.Rect(p, "I" + i, TL, MC, new Vector2(38f, y), new Vector2(32f, 32f)), "i_" + icon, CatsUi.Ink(CatsUi.Brick));
                CatsUi.Label(p, text, CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleLeft, TL, new Vector2(68f, y), new Vector2(300f, 36f));
                Plate(p, new Vector2(1f, 1f), new Vector2(-20f, y), key, null);
            }
            Row(0, "claw", "Портить ремонт", () => InHand.Key(CatAction.Paw));
            Row(1, "jump", "Прыгать", () => InHand.Key(CatAction.Jump));
            Row(2, "meow", "Отвлекать маляра", MeowKey);
            Row(3, "innocent", "Сделать невинный вид", () => InHand.Key(CatAction.Innocent));
            Row(4, "paw", "Брать, толкать, спасать", () => InHand.Key(CatAction.Use));
        }

        // ------------------------------------------------------------------ settings
        public const float SettingsHeight = 556f;

        /// <summary>All settings from y down; returns the lines and where the next one goes. Every change is felt at once and saved a moment later.</summary>
        public List<MenuLine> Settings(RectTransform p, ref float y)
        {
            const float Row = 40f; var list = new List<MenuLine>(); float at = y;
            void Slide(string text, int min, int max, float now, Action<float> set, Func<int, string> show)
            {
                var it = Line(p, 12f, at, 456f, 38f, null, text, CatsUi.Body, false, null); at -= Row; list.Add(it);
                var rt = CatsUi.Rect(it.transform, "Slider", MR, MR, new Vector2(-76f, 0f), new Vector2(170f, 36f));
                CatsUi.Img(rt, null, Color.clear).raycastTarget = true;
                var track = CatsUi.Rect(rt, "Track", MC, MC, Vector2.zero, new Vector2(170f, 9f)); CatsUi.Img(track, null, CatsUi.Track);
                var fill = CatsUi.Fill(track, "Fill", Vector2.zero, Vector2.one); CatsUi.Img(fill, null, CatsUi.Sage);
                var area = CatsUi.Fill(rt, "HandleArea", Vector2.zero, Vector2.one);
                var knob = CatsUi.Rect(area, "Handle", MC, MC, Vector2.zero, new Vector2(9f, -14f)); CatsUi.Img(knob, null, CatsUi.Charcoal);
                var val = CatsUi.Label(it.transform, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleRight, MR, new Vector2(-14f, 0f), new Vector2(56f, 40f), true);
                var s = rt.gameObject.AddComponent<Slider>(); s.transition = Selectable.Transition.None; s.fillRect = fill; s.handleRect = knob;
                s.wholeNumbers = true; s.minValue = min; s.maxValue = max; s.SetValueWithoutNotify(Mathf.Round(now)); val.text = show((int)s.value);
                s.onValueChanged.AddListener(v => { set(v); val.text = show((int)v); saveAt = Time.unscaledTime + 0.4f; AudioManager.Play(Sfx.UiHover); });
                it.target = s;
            }
            void Toggle(string text, Func<bool> get, Action<bool> set)
            {
                var it = Line(p, 12f, at, 456f, 38f, null, text, CatsUi.Body, false, () => { set(!get()); saveAt = Time.unscaledTime + 0.4f; AudioManager.Play(Sfx.UiClick); }); at -= Row; list.Add(it);
                var val = CatsUi.Label(it.transform, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleRight, MR, new Vector2(-14f, 0f), new Vector2(100f, 40f), true);
                relabel.Add(() => { bool on = get(); val.text = Loc.T(on ? "Вкл" : "Выкл"); val.color = on ? CatsUi.Ink(CatsUi.Sage) : new Color(0.14f, 0.157f, 0.133f, 0.55f); });
            }
            string Pct(int v) => v * 5 + "%";
            // named in both languages: whoever needs this line cannot read the other one
            var tongue = Line(p, 12f, at, 456f, 38f, null, "Язык / Language", CatsUi.Body, false, () => { Loc.Use(!Loc.En); AudioManager.Play(Sfx.CardFlip, null, 0.8f); }); at -= Row; list.Add(tongue);
            var which = CatsUi.Label(tongue.transform, "", CatsUi.Body, CatsUi.Ink(CatsUi.Brick), TextAnchor.MiddleRight, MR, new Vector2(-14f, 0f), new Vector2(160f, 40f), true); relabel.Add(() => which.text = Loc.En ? "English" : "Русский");
            if (SettingsManager.HasGraphics)
            {
                var look = Line(p, 12f, at, 456f, 38f, null, "Графика", CatsUi.Body, false, () => { S.SetGraphics((S.graphics + 1) % 3); saveAt = Time.unscaledTime + 0.4f; AudioManager.Play(Sfx.UiClick); }); at -= Row; list.Add(look);
                var level = CatsUi.Label(look.transform, "", CatsUi.Body, CatsUi.Ink(CatsUi.Brick), TextAnchor.MiddleRight, MR, new Vector2(-14f, 0f), new Vector2(160f, 40f), true); relabel.Add(() => level.text = Loc.T(S.graphics == 0 ? "Высокая" : S.graphics == 1 ? "Средняя" : "Низкая"));
            }
            Slide("Угол обзора", 50, 90, S.catFov, v => S.catFov = v, v => v + "°");
            Slide("Дистанция камеры", 14, 26, S.catDistance * 20f, v => S.catDistance = v / 20f, Pct);
            Slide("Мышь", 1, 20, S.mouseSensitivity / 0.024f, v => S.mouseSensitivity = v * 0.024f, v => v.ToString());
            Slide("Общая громкость", 0, 20, S.masterVolume * 20f, v => S.masterVolume = v / 20f, Pct);
            Slide("Музыка", 0, 20, S.musicVolume * 20f, v => S.musicVolume = v / 20f, Pct);
            Slide("Звуки", 0, 20, S.sfxVolume * 20f, v => S.sfxVolume = v / 20f, Pct);
            Toggle("Тряска камеры", () => S.screenShake, v => S.screenShake = v);
            Toggle("Страшная поимка", () => S.catchScene, v => S.catchScene = v);
            Toggle("Полный экран", () => S.fullscreen, v => S.SetFullscreen(v));
            y = at; return list;
        }

        public void Tick()
        {
            if (saveAt >= 0f && Time.unscaledTime >= saveAt) { saveAt = -1f; S.Apply(); }
            foreach (var r in relabel) r();
        }

        /// <summary>The page closes or the scene ends: do not lose the last change.</summary>
        public void Flush() { if (S != null && saveAt >= 0f) S.Apply(); saveAt = -1f; }
    }
}
