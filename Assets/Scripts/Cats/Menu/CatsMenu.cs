using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>The main menu: logo, four buttons, three panels. An ordinary list; the scene behind it (<see cref="MenuStage"/>) only plays along.</summary>
    public class CatsMenu : MonoBehaviour
    {
        public enum Page { Main, HowTo, Settings, Quit }

        public Font semi, bold;
        public Sprite[] sprites;
        public MenuStage stage;

        public Page Current { get; private set; } = Page.Main;
        public MenuKit.Device Last => kit.Last;
        readonly MenuKit kit = new MenuKit();
        public bool Leaving { get; private set; }

        const float Left = 48f, Top = -226f, PanelTime = 0.16f, LogoTime = 0.75f;
        static readonly Vector2 TL = new Vector2(0f, 1f), ML = new Vector2(0f, 0.5f), MR = new Vector2(1f, 0.5f), MC = new Vector2(0.5f, 0.5f);
        static bool logoShown;

        RectTransform canvas, logo, logoMask, signRoot; CanvasGroup logoGroup; Image scratch, signIcon; Vector2 logoLine;
        readonly Dictionary<Page, CanvasGroup> pages = new Dictionary<Page, CanvasGroup>();
        readonly Dictionary<Page, GameObject> first = new Dictionary<Page, GameObject>();
        readonly List<MenuLine> mainItems = new List<MenuLine>();
        readonly Text[] meowText = new Text[2]; readonly float[] meowAt = { -9f, -9f };
        HintChip hint; EventSystem es; GameObject lastFocus;
        float logoT, pageT = 1f, signPop; string signShown; bool quiet = true; int focusShown = -1, leftAt;

        static SettingsManager S => SettingsManager.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => logoShown = false;

        void Awake()
        {
            if (CatsMenuFlow.NeedsBoot) { enabled = false; stage.enabled = false; CatsUi.Init(semi, bold, sprites); CatsMenuFlow.Boot(); return; }       // this menu is only a stand for the loading screen, the real one comes after it
            if (!CatsMenuFlow.Smoke) return;
            enabled = false; stage.enabled = false; SceneManager.LoadScene(CatsMenuFlow.FlatScene);      // the self-check lives in the flat
        }

        void Start()
        {
            Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None;
            CatsUi.Init(semi, bold, sprites); LocArt.Begin(); LocArt.Posters(m => new Material(m));
            es = EventSystem.current; MenuLine.MouseLeads = () => Last == MenuKit.Device.Mouse;
            var go = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600f, 900f); s.matchWidthOrHeight = 0.5f;
            canvas = (RectTransform)go.transform;
            BuildLogo(); BuildMain(); BuildHowTo(); BuildSettings(); BuildQuit();
            hint = new HintChip(canvas, Vector2.zero, Vector2.zero, new Vector2(Left, 24f));
            var v = CatsUi.Label(canvas, "v" + Application.version, CatsUi.Small, CatsUi.Cream, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-20f, 14f), new Vector2(160f, 22f)); CatsUi.Rim(v, 1.5f);
            signRoot = CatsUi.Rect(canvas, "Sign", Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(54f, 54f)); CatsUi.Scrap(signRoot);
            signIcon = CatsUi.Img(CatsUi.Rect(signRoot, "Icon", MC, MC, Vector2.zero, new Vector2(38f, 38f)), null, CatsUi.Charcoal); CatsUi.Show(signRoot, false);
            for (int i = 0; i < 2; i++)
            {
                meowText[i] = CatsUi.Label(canvas, "МЯУ!", CatsUi.Title + 4, CatsUi.Cream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(160f, 40f), true);
                CatsUi.Rim(meowText[i]); CatsUi.Show(meowText[i], false);
            }
            stage.Meowed += i => meowAt[i] = Time.unscaledTime;
            logoT = logoShown ? 1f : 0f; logoShown = true; Logo();
            Open(Page.Main, first[Page.Main]);
            Relabel();
        }

        void OnDisable() { kit.Flush(); }

        // ------------------------------------------------------------------ construction
        void BuildLogo()
        {
            logo = CatsUi.Rect(canvas, "Logo", TL, TL, new Vector2(Left, -44f), new Vector2(480f, 162f)); CatsUi.Scrap(logo); logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            CatsUi.Label(logo, "NOT", 54, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(24f, -10f), new Vector2(400f, 60f), true);
            logoMask = CatsUi.Rect(logo, "Reveal", TL, TL, new Vector2(24f, -66f), new Vector2(400f, 92f)); logoMask.gameObject.AddComponent<RectMask2D>();
            var t = CatsUi.Label(logoMask, "ME-OW", 96, CatsUi.Ink(CatsUi.Brick), TextAnchor.MiddleLeft, ML, Vector2.zero, new Vector2(400f, 92f), true);
            float w = CatsUi.Width(t) + 4f; logoLine = new Vector2(w, 92f); logo.sizeDelta = new Vector2(w + 48f, 162f);
            // the cats have been here: three claw marks through the last letter
            scratch = CatsUi.Img(CatsUi.Rect(logo, "Scratch", TL, MC, new Vector2(24f + w - 10f, -104f), new Vector2(78f, 78f)), "i_claw", CatsUi.Charcoal);
            scratch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        }

        RectTransform NewPage(Page p, Vector2 size, string title)
        {
            var root = CatsUi.Rect(canvas, p.ToString(), TL, TL, new Vector2(Left, Top), size);
            pages[p] = root.gameObject.AddComponent<CanvasGroup>();
            if (title != null)
            {
                CatsUi.Scrap(root).raycastTarget = true;
                CatsUi.Label(root, title, CatsUi.Title, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(20f, -12f), new Vector2(400f, 40f), true);
            }
            root.gameObject.SetActive(false);
            return root;
        }

        static MenuLine Line(RectTransform parent, float x, float y, float w, float h, string icon, string text, int size, bool panel, UnityEngine.Events.UnityAction onClick) => MenuKit.Line(parent, x, y, w, h, icon, text, size, panel, onClick);
        void Key(MenuLine it, System.Func<string> key, bool onFocus) => kit.Key(it, key, onFocus);
        static void Column(IReadOnlyList<MenuLine> l) => MenuKit.Column(l);

        void BuildMain()
        {
            var p = NewPage(Page.Main, new Vector2(340f, 260f), null);
            void Add(float y, float w, float h, string icon, string text, int size, UnityEngine.Events.UnityAction act)
            {
                var it = Line(p, 0f, y, w, h, icon, text, size, true, act); Key(it, ConfirmKey, true); mainItems.Add(it);
            }
            Add(0f, 336f, 68f, "door", "Играть", 34, Play);
            Add(-78f, 296f, 52f, "question", "Как играть", 25, () => Enter(Page.HowTo));
            Add(-140f, 296f, 52f, "roller", "Настройки", 25, () => Enter(Page.Settings));
            Add(-202f, 296f, 52f, "run", "Выход", 25, () => Enter(Page.Quit));
            Column(mainItems); first[Page.Main] = mainItems[0].target.gameObject;
        }

        void BuildHowTo()
        {
            var p = NewPage(Page.HowTo, new Vector2(480f, 416f), "Как играть");
            CatsUi.Label(p, "Маляр делает ремонт: не дайте закончить 75%.\nА из его вещей постройте дом на чердаке.", CatsUi.Body, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(20f, -56f), new Vector2(440f, 56f));
            kit.Controls(p, -138f);
            var back = Line(p, 12f, -354f, 456f, 48f, null, "Назад", 24, false, Back); Key(back, BackKey, false);
            Column(new[] { back }); first[Page.HowTo] = back.target.gameObject;
        }

        void BuildSettings()
        {
            var p = NewPage(Page.Settings, new Vector2(480f, MenuKit.SettingsHeight), "Настройки"); float y = -54f; var list = kit.Settings(p, ref y);
            var back = Line(p, 12f, y - 4f, 456f, 46f, null, "Назад", 24, false, Back); Key(back, BackKey, false); list.Add(back);
            Column(list); first[Page.Settings] = list[0].target.gameObject;
        }

        void BuildQuit()
        {
            var p = NewPage(Page.Quit, new Vector2(400f, 176f), "Точно уходите?");
            var stay = Line(p, 12f, -58f, 376f, 50f, "cat", "Остаться", 25, false, Back); Key(stay, ConfirmKey, true);
            var go = Line(p, 12f, -112f, 376f, 50f, "run", "Выйти", 25, false, Quit); Key(go, ConfirmKey, true);
            Column(new[] { stay, go }); first[Page.Quit] = stay.target.gameObject;
        }

        // ------------------------------------------------------------------ keys of the device in hand
        string ConfirmKey() => kit.ConfirmKey();
        string BackKey() => kit.BackKey();
        string MeowKey() => kit.MeowKey();

        // ------------------------------------------------------------------ pages
        void Open(Page p, GameObject focus)
        {
            foreach (var kv in pages) kv.Value.gameObject.SetActive(kv.Key == p);
            Current = p; pageT = 0f; quiet = true;                 // a page that opens clicks once, not twice
            es.SetSelectedGameObject(focus); lastFocus = focus;
        }

        void Enter(Page p)
        {
            if (Leaving) return;
            AudioManager.Play(Sfx.UiClick); Sound.DemoSound.Play("Page_Turn");
            Open(p, first[p]);
            if (p == Page.HowTo) stage.OpenMailbox(true); else if (p == Page.Settings) stage.WakeVan(true); else stage.Farewell(true);
        }

        void Back()
        {
            if (Leaving || Current == Page.Main) return;
            var from = Current;
            if (from == Page.Settings) { S.Apply(); kit.Flush(); stage.WakeVan(false); } else if (from == Page.HowTo) stage.OpenMailbox(false); else stage.Farewell(false);
            AudioManager.Play(Sfx.UiBack); Sound.DemoSound.Play("Page_Turn");
            Open(Page.Main, mainItems[from == Page.HowTo ? 1 : from == Page.Settings ? 2 : 3].target.gameObject);
        }

        void Play()
        {
            if (Leaving) return;
            Leaving = true; leftAt = Time.frameCount; es.sendNavigationEvents = false;
            AudioManager.Play(Sfx.UiConfirm);
            CatsMenuFlow.ToFlat(Last == MenuKit.Device.Pad && kit.Pad != null ? new GamepadInput(kit.Pad) : CatDevices.KeyboardMouse, stage.Leave());
        }

        void Quit()
        {
            AudioManager.Play(Sfx.UiConfirm); S.Apply();
            Application.Quit();
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime; kit.Poll(out bool confirm, out bool extra, out bool back, out bool meow);
            Cursor.visible = Last == MenuKit.Device.Mouse;
            MenuMusic.Tick(dt); Signs(dt);

            if (Leaving)
            {
                if (confirm && Time.frameCount > leftAt + 1) CatsMenuFlow.Skip();          // the press that started it does not count
                foreach (var g in pages.Values) g.alpha = Mathf.MoveTowards(g.alpha, 0f, dt * 6f);
                logoGroup.alpha = Mathf.MoveTowards(logoGroup.alpha, 0f, dt * 6f); hint.Hide();
                return;
            }
            if (!CatsMenuFlow.Busy)
            {
                if (meow) stage.Meow();
                // focus never gets lost, whatever was clicked or closed
                var sel = es.currentSelectedGameObject;
                if (sel == null || !sel.activeInHierarchy) { sel = lastFocus != null && lastFocus.activeInHierarchy ? lastFocus : first[Current]; es.SetSelectedGameObject(sel); }
                if (sel != lastFocus) { lastFocus = sel; if (!quiet) AudioManager.Play(Sfx.UiHover); }
                quiet = false;
                if (back) { if (Current == Page.Main) Enter(Page.Quit); else Back(); }
                else if (extra) ExecuteEvents.Execute(sel, new BaseEventData(es), ExecuteEvents.submitHandler);     // the module knows only Enter
            }
            if (Leaving) return;
            if (Current == Page.Main)
                for (int i = 0; i < mainItems.Count; i++)
                    if (mainItems[i].Focused && focusShown != i) { focusShown = i; stage.Focus((MenuStage.Prop)i); }

            if (pageT < 1f) pageT = Mathf.Min(1f, pageT + dt / PanelTime);
            float e = 1f - (1f - pageT) * (1f - pageT); var cg = pages[Current];
            cg.alpha = e; ((RectTransform)cg.transform).anchoredPosition = new Vector2(Left - 24f * (1f - e), Top);
            if (logoT < 1f) { logoT = Mathf.Min(1f, logoT + Mathf.Min(dt, 0.05f) / LogoTime); Logo(); }
            hint.Set("meow", "Мяукнуть", MeowKey());
            Relabel();
        }

        void Relabel() { kit.Tick(); }

        /// <summary>Plate, then the brick line painted from left to right, then the claws.</summary>
        void Logo()
        {
            logoGroup.alpha = Mathf.Clamp01(logoT / 0.2f);
            logoMask.sizeDelta = new Vector2(logoLine.x * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.7f, logoT)), logoLine.y);
            float s = Mathf.InverseLerp(0.8f, 1f, logoT); scratch.enabled = s > 0f; scratch.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, s);
        }

        /// <summary>"?" and "!" above the painter, "МЯУ!" above the cats.</summary>
        void Signs(float dt)
        {
            if (stage.Sign != signShown)
            {
                signShown = stage.Sign; signPop = 1f;
                if (signShown != null) { signIcon.sprite = CatsUi.Icon(signShown); signIcon.color = CatsUi.Ink(signShown == "alert" ? CatsUi.Brick : CatsUi.Amber); }
            }
            CatsUi.Show(signRoot, signShown != null);
            signPop = Mathf.MoveTowards(signPop, 0f, dt * 6f); signRoot.localScale = Vector3.one * (1f + 0.5f * signPop);
            signRoot.anchoredPosition = OnCanvas(stage.painter.transform.position + Vector3.up * 1.95f);
            for (int i = 0; i < 2; i++)
            {
                float a = (Time.unscaledTime - meowAt[i]) / 0.7f; bool on = a < 1f && stage.cats[i].gameObject.activeInHierarchy;
                CatsUi.Show(meowText[i], on); if (!on) continue;
                meowText[i].rectTransform.anchoredPosition = OnCanvas(stage.cats[i].transform.position + Vector3.up * 1.05f) + Vector2.up * (26f * a);
                meowText[i].rectTransform.localScale = Vector3.one * (a < 0.15f ? Mathf.Lerp(1.5f, 1f, a / 0.15f) : 1f);
            }
        }

        Vector2 OnCanvas(Vector3 w) { var v = stage.cam.WorldToViewportPoint(w); return new Vector2(v.x * canvas.rect.width, v.y * canvas.rect.height); }
    }
}
