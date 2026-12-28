using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// The pause menu: the main menu's paper, buttons and habits over the frozen flat. Opens by itself whenever the round is paused; any device may drive it.
    /// The settings page keeps the game visible, so the field of view is chosen by looking at it.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class CatsPause : MonoBehaviour
    {
        enum Page { Main, Controls, Settings }
        const float Left = 48f, Top = -226f, PanelTime = 0.16f;
        static readonly Vector2 TL = new Vector2(0f, 1f), ML = new Vector2(0f, 0.5f), MC = new Vector2(0.5f, 0.5f);
        public static CatsPause Instance { get; private set; }

        CatsRound R => CatsRound.Instance;
        readonly MenuKit kit = new MenuKit();
        readonly Dictionary<Page, CanvasGroup> pages = new Dictionary<Page, CanvasGroup>(); readonly Dictionary<Page, GameObject> first = new Dictionary<Page, GameObject>();
        readonly List<MenuLine> items = new List<MenuLine>();
        RectTransform canvas, logo; CanvasGroup logoGroup, all; Image dim, scratch; Text status, again, title; HintChip hint; EventSystem es;
        GameObject lastFocus; Page page; float pageT, openT, dimNow; bool open, quiet; int openedAt; System.Action leave;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnDisable() => kit.Flush();

        void Start()
        {
            var go = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 20;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600f, 900f); s.matchWidthOrHeight = 0.5f;
            canvas = (RectTransform)go.transform; all = go.AddComponent<CanvasGroup>();
            dim = CatsUi.Img(CatsUi.Fill(canvas, "Dim", Vector2.zero, Vector2.one), null, Color.clear);
            BuildLogo(); BuildMain(); BuildControls(); BuildSettings();
            hint = new HintChip(canvas, Vector2.zero, Vector2.zero, new Vector2(Left, 24f));
            canvas.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ construction
        void BuildLogo()
        {
            logo = CatsUi.Rect(canvas, "Logo", TL, TL, new Vector2(Left, -44f), new Vector2(330f, 162f)); CatsUi.Scrap(logo); logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            title = CatsUi.Label(logo, "ПАУЗА", 78, CatsUi.Ink(CatsUi.Brick), TextAnchor.UpperLeft, TL, new Vector2(24f, -12f), new Vector2(400f, 92f), true);
            status = CatsUi.Label(logo, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleLeft, TL, new Vector2(26f, -126f), new Vector2(420f, 30f), true);
            scratch = CatsUi.Img(CatsUi.Rect(logo, "Scratch", TL, MC, Vector2.zero, new Vector2(78f, 78f)), "i_claw", CatsUi.Charcoal);
            scratch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f); FitLogo();
        }

        void FitLogo() { float w = CatsUi.Width(title); logo.sizeDelta = new Vector2(Mathf.Max(330f, w + 60f), 162f); scratch.rectTransform.anchoredPosition = new Vector2(26f + w, -58f); }

        RectTransform NewPage(Page p, Vector2 size, string title)
        {
            var root = CatsUi.Rect(canvas, p.ToString(), TL, TL, new Vector2(Left, Top), size); pages[p] = root.gameObject.AddComponent<CanvasGroup>();
            if (title != null)
            {
                CatsUi.Scrap(root).raycastTarget = true;
                CatsUi.Label(root, title, CatsUi.Title, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(20f, -12f), new Vector2(400f, 40f), true);
            }
            root.gameObject.SetActive(false); return root;
        }

        void BuildMain()
        {
            var p = NewPage(Page.Main, new Vector2(340f, 400f), null); float y = 0f;
            MenuLine Add(float w, float h, string icon, string text, int size, UnityEngine.Events.UnityAction act)
            {
                var it = MenuKit.Line(p, 0f, y, w, h, icon, text, size, true, act); y -= h + 10f; kit.Key(it, kit.ConfirmKey, true); items.Add(it); return it;
            }
            Add(336f, 68f, "paw", "Продолжить", 34, () => Close(R.Resume));
            again = Add(316f, 52f, "clock", "Смена заново", 25, () => Close(R.Restart)).label;
            Add(316f, 52f, "question", "Управление", 25, () => Enter(Page.Controls));
            Add(316f, 52f, "roller", "Настройки", 25, () => Enter(Page.Settings));
            Add(316f, 52f, "cat", "Сменить игроков", 25, () => Close(R.Leave));
            over = Add(316f, 52f, "home", "Историю с начала", 25, StartOver).label;
            Add(316f, 52f, "run", "В главное меню", 25, () => Close(R.LeaveToMenu));
            MenuKit.Column(items); first[Page.Main] = items[0].target.gameObject;
        }

        Text over; float sureUntil;
        /// <summary>The cats' house from the first shift. Asks once more: the same line has to be pressed twice.</summary>
        void StartOver()
        {
            if (Time.unscaledTime > sureUntil) { sureUntil = Time.unscaledTime + 4f; Sound.DemoSound.Play("Reset_Ask"); return; }
            sureUntil = 0f; CatsHouse.StartOver(); Close(R.Restart);
        }

        void BuildControls()
        {
            var p = NewPage(Page.Controls, new Vector2(480f, 340f), "Управление"); kit.Controls(p, -78f);
            var back = MenuKit.Line(p, 12f, -278f, 456f, 48f, null, "Назад", 24, false, Back); kit.Key(back, kit.BackKey, false);
            MenuKit.Column(new[] { back }); first[Page.Controls] = back.target.gameObject;
        }

        void BuildSettings()
        {
            var p = NewPage(Page.Settings, new Vector2(480f, MenuKit.SettingsHeight), "Настройки"); float y = -54f; var list = kit.Settings(p, ref y);
            var back = MenuKit.Line(p, 12f, y - 4f, 456f, 46f, null, "Назад", 24, false, Back); kit.Key(back, kit.BackKey, false); list.Add(back);
            MenuKit.Column(list); first[Page.Settings] = list[0].target.gameObject;
        }

        // ------------------------------------------------------------------ open and close
        void Open()
        {
            open = true; openT = 0f; openedAt = Time.frameCount; leave = null; canvas.gameObject.SetActive(true);
            es = EventSystem.current;
            if (es == null)
            {
                var go = new GameObject("PauseEvents"); go.transform.SetParent(transform, false); es = go.AddComponent<EventSystem>();
                var m = go.AddComponent<InputSystemUIInputModule>(); m.AssignDefaultActions(); m.deselectOnBackgroundClick = false;
            }
            es.enabled = true; MenuLine.MouseLeads = () => kit.Last == MenuKit.Device.Mouse;
            AudioManager.Play(Sfx.CardFlip, null, 0.7f, 0.9f); Show(Page.Main, first[Page.Main]);
        }

        /// <summary>The action itself waits for the end of the frame: the press that chose it must not make a cat jump.</summary>
        void Close(System.Action then) { if (leave != null) return; AudioManager.Play(Sfx.UiConfirm); leave = then; }

        void LateUpdate()
        {
            if (leave == null) return;
            var a = leave; leave = null; kit.Flush(); a();
        }

        void Shut()
        {
            open = false; kit.Flush(); if (es != null) es.SetSelectedGameObject(null); canvas.gameObject.SetActive(false);                       // the cursor belongs to MatchStateController again
        }

        void Show(Page p, GameObject focus)
        {
            foreach (var kv in pages) kv.Value.gameObject.SetActive(kv.Key == p);
            page = p; pageT = 0f; quiet = true; es.SetSelectedGameObject(focus); lastFocus = focus;
        }

        void Enter(Page p) { AudioManager.Play(Sfx.UiClick); Sound.DemoSound.Play("Page_Turn"); Show(p, first[p]); }
        void Back()
        {
            if (page == Page.Main) { Close(R.Resume); return; }
            var from = page; kit.Flush(); AudioManager.Play(Sfx.UiBack); Sound.DemoSound.Play("Page_Turn"); Show(Page.Main, items[from == Page.Controls ? 2 : 3].target.gameObject);
        }

        // ------------------------------------------------------------------ every frame, on the wall clock
        void Update()
        {
            if (canvas == null || R == null) return;
            if (R.Paused != open) { if (R.Paused) Open(); else Shut(); }
            if (!open) return;
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            kit.Poll(out _, out bool extra, out bool back, out _);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = kit.Last == MenuKit.Device.Mouse;

            var sel = es.currentSelectedGameObject;
            if (sel == null || !sel.activeInHierarchy) { sel = lastFocus != null && lastFocus.activeInHierarchy ? lastFocus : first[page]; es.SetSelectedGameObject(sel); }
            if (sel != lastFocus) { lastFocus = sel; if (!quiet) AudioManager.Play(Sfx.UiHover); }
            quiet = false;
            if (Time.frameCount > openedAt + 1 && leave == null)                                  // the press that paused does not count
            {
                bool start = false; foreach (var g in UnityEngine.InputSystem.Gamepad.all) start |= g.startButton.wasPressedThisFrame;
                if (back) Back(); else if (start) Close(R.Resume);
                else if (extra) ExecuteEvents.Execute(sel, new BaseEventData(es), ExecuteEvents.submitHandler);
            }

            openT = Mathf.Min(1f, openT + dt / 0.22f); float o = 1f - (1f - openT) * (1f - openT);
            logoGroup.alpha = o; logo.anchoredPosition = new Vector2(Left, -44f + 30f * (1f - o)); logo.localRotation = Quaternion.Euler(0f, 0f, -5f * (1f - o));
            float s = Mathf.InverseLerp(0.6f, 1f, openT); scratch.enabled = s > 0f; scratch.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, s);
            dimNow = Mathf.MoveTowards(dimNow, page == Page.Settings ? 0.12f : 0.58f, dt * 4f); dim.color = new Color(0.14f, 0.157f, 0.133f, dimNow * o);
            pageT = Mathf.Min(1f, pageT + dt / PanelTime); float e = 1f - (1f - pageT) * (1f - pageT); var cg = pages[page];
            cg.alpha = e; ((RectTransform)cg.transform).anchoredPosition = new Vector2(Left - 24f * (1f - e), Top);
            bool lost = R.PauseReason != null && !R.AllConnected;
            over.text = Loc.T(Time.unscaledTime < sureUntil ? "Точно? Нажми ещё раз" : "Историю с начала");
            FitLogo(); again.text = Loc.T(R.Training ? "Пропустить урок" : "Смена заново");
            status.text = lost ? Loc.T(R.PauseReason) : R.Training ? Loc.T("Урок подождёт") : Loc.F("Осталось {0} с, ремонт {1}%", Mathf.CeilToInt(MatchStateController.Instance.TimeRemaining), Mathf.FloorToInt(MatchStateController.Instance.GlobalProgress * 100f));
            status.color = lost ? CatsUi.Ink(CatsUi.Brick) : CatsUi.Charcoal;
            hint.Set("run", page == Page.Main ? "Вернуться в игру" : "Назад", kit.BackKey());
            kit.Tick();
        }

        /// <summary>For the lab: show a page without a device.</summary>
        public void Preview(int p) => Show((Page)p, first[(Page)p]);
    }
}
