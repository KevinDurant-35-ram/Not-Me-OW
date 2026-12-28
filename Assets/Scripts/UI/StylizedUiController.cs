using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// The whole 2D layer, built in code from forged sprites (v4 "clean" layout):
    ///  MENU    left: title + one clear button column · right: map picker cards with live previews
    ///  HUD     top-centre STATUS (timer pill, shift chip, progress bar with the 75% line) · top-right ACTIVE CARDS ·
    ///          top-left ALERTS (stacked chips, only when active) · centre crosshair + one-line PROMPT + hold ring ·
    ///          bottom-centre TOOL BELT (LMB tool | 2-6 gadgets with cooldown sweeps, selected name above)
    ///  FEEDBACK one banner slot (deduped), floating world popups, progress flashes, ready pings
    ///  OVERLAYS pause (settings + controls), round / shift results, onboarding, how-to.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class StylizedUiController : MonoBehaviour
    {
        public UiSpriteLibrary library;
        public Camera worldCamera;

        public Canvas Canvas { get; private set; }
        public CardDraftUi DraftUi { get; private set; }
        public DirectionalPingHud Pings { get; private set; }
        public WorldHintHud Hints { get; private set; }
        public PopupHud Popups { get; private set; }
        /// <summary>v7 anti-slop HUD + upgrade tree screen.</summary>
        public MinimalVintageHud Vintage { get; private set; }
        public UpgradeTreeUi TreeUi { get; private set; }
        public string LastBanner { get; private set; }
        public int BannersShown { get; private set; }
        public string LastPrompt => promptText != null ? promptText.text : null;
        public int ActiveAlerts { get; private set; }
        /// <summary>Trailer capture: keep the status + feedback, hide the belt, prompt, crosshair, hints and alerts.</summary>
        public static bool TrailerMode;
        Image beltImg;

        CanvasGroup menu, howTo, onboarding, hud, pause, roundResults, shiftResults, banners;
        GameObject newBadge;
        Text onboardPrompt;
        // HUD: status
        Text timeText, roundText, pctText;
        Image clockImg, timerPill, barFill, barFlash, crosshair, holdRing;
        Image raidChip, raidIcon; Text raidText; string raidIconShown;
        RectTransform timerRt, barRt, pctRt, modRow;
        float shownProgress, lastProgress, flashT, pctPunch, lastSecond = -1f;
        bool passAnnounced;
        readonly List<Image> modIcons = new List<Image>();
        // HUD: prompt
        Text promptText;
        // HUD: alerts
        class Alert { public RectTransform rt; public Text text; public Image icon; public bool on; }
        Alert alertSupply, alertBlackout, alertZone;
        // HUD: belt
        Image lmbIcon; Text lmbKey, selectedLabel;
        RectTransform lmbRt, selectedRt, vacuumSlot;
        RectTransform[] gadgetSlots; Image[] gadgetCd, gadgetRing, gadgetIcon; float[] lastReady;
        PainterToolSystem hudTools; PainterGadgets hudGadgets; string lmbShown; int selShown = -1;
        // banner (single slot)
        Text bannerText; float bannerAge = 99f;
        // pause
        Text pauseTitle;
        GameObject pauseInGameButtons, pauseMenuButtons;
        readonly List<Image> difficultyButtons = new List<Image>();
        Text shakeLabel, surveyLabel, greyboxLabel;
        // D3 "another shift?" survey on the round results screen
        GameObject rrSurvey;
        Text rrSurveyText;
        // results
        Image rrStamp; Text rrStampText, rrPct, rrAwards, rrFooter; Image rrGaugeFill; RectTransform rrGauge;
        float rrAnimT, rrTarget;
        Image srStamp; Text srStampText, srAvg, srAwards, srRounds, srRotation;
        // v7.5 inspection grades (B / A / S) under the stamps
        Text rrGrade, srGrade;
        public string LastGrade { get; private set; }
        public string LastShiftGrade { get; private set; }
        float srAnimT;
        // menu map cards
        readonly List<Image> mapCards = new List<Image>();
        readonly List<GameObject> mapSelected = new List<GameObject>();
        Image onboardFill;

        MatchStateController MS => MatchStateController.Instance;
        static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        Color K => UiSpritePainter.Charcoal;
        Color Cream => UiSpritePainter.Cream;
        const float AlertX = 254f;
        static readonly Color Dim = new Color(0.98f, 0.95f, 0.88f, 0.62f);

        void Awake()
        {
            UiKit.Library = library;
            EnsureEventSystem();
            BuildCanvas();
            BuildMenu();
            BuildHowTo();
            BuildOnboarding();
            BuildHud();
            BuildBanners();
            BuildPause();
            BuildRoundResults();
            BuildShiftResults();
            var draftGo = new GameObject("CardDraftUi", typeof(RectTransform));
            draftGo.transform.SetParent(Canvas.transform, false);
            DraftUi = draftGo.AddComponent<CardDraftUi>();
            DraftUi.Build(this);
            var pingGo = new GameObject("DirectionalPings", typeof(RectTransform));
            pingGo.transform.SetParent(hud.transform, false);
            Pings = pingGo.AddComponent<DirectionalPingHud>();
            Pings.Build(worldCamera);
            var hintGo = new GameObject("WorldHints", typeof(RectTransform));
            hintGo.transform.SetParent(hud.transform, false);
            hintGo.transform.SetSiblingIndex(0);
            Hints = hintGo.AddComponent<WorldHintHud>();
            Hints.Build(worldCamera);
            var popGo = new GameObject("Popups", typeof(RectTransform));
            popGo.transform.SetParent(hud.transform, false);
            popGo.transform.SetSiblingIndex(1);
            Popups = popGo.AddComponent<PopupHud>();
            Popups.Build(worldCamera, bannerText.rectTransform);
            var vGo = new GameObject("MinimalVintageHud", typeof(RectTransform));
            vGo.transform.SetParent(Canvas.transform, false);
            vGo.transform.SetSiblingIndex(hud.transform.GetSiblingIndex() + 1);
            Vintage = vGo.AddComponent<MinimalVintageHud>();
            Vintage.Build(worldCamera);
            var tGo = new GameObject("UpgradeTreeUi", typeof(RectTransform));
            tGo.transform.SetParent(Canvas.transform, false);
            TreeUi = tGo.AddComponent<UpgradeTreeUi>();
            TreeUi.Build(Canvas);
            ApplyVintageMode();
            ShowOnly(menu);
        }

        void OnEnable()
        {
            GameEventBus.Subscribe<PhaseChangedEvent>(OnPhase);
            GameEventBus.Subscribe<BannerEvent>(OnBanner);
            GameEventBus.Subscribe<PromptEvent>(OnPrompt);
            GameEventBus.Subscribe<RoundEndedEvent>(OnRoundEnded);
            GameEventBus.Subscribe<ShiftEndedEvent>(OnShiftEnded);
            GameEventBus.Subscribe<RoundStartedEvent>(OnRoundStarted);
            GameEventBus.Subscribe<CardDraftedEvent>(OnDrafted);
            GameEventBus.Subscribe<DraftStartedEvent>(OnDraftStarted);
            TrailerCaptureTools.HudVisibilityChanged += OnHudHidden;
        }

        void OnDisable()
        {
            GameEventBus.Unsubscribe<PhaseChangedEvent>(OnPhase);
            GameEventBus.Unsubscribe<BannerEvent>(OnBanner);
            GameEventBus.Unsubscribe<PromptEvent>(OnPrompt);
            GameEventBus.Unsubscribe<RoundEndedEvent>(OnRoundEnded);
            GameEventBus.Unsubscribe<ShiftEndedEvent>(OnShiftEnded);
            GameEventBus.Unsubscribe<RoundStartedEvent>(OnRoundStarted);
            GameEventBus.Unsubscribe<CardDraftedEvent>(OnDrafted);
            GameEventBus.Unsubscribe<DraftStartedEvent>(OnDraftStarted);
            TrailerCaptureTools.HudVisibilityChanged -= OnHudHidden;
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }

        void BuildCanvas()
        {
            var go = new GameObject("UI_Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
        }

        /// <summary>Small dark key-cap chip ("LMB", "2", "Q").</summary>
        static Text Chip(Transform parent, string label, Vector2 anchor, Vector2 pos, int size = 16)
        {
            float w = Mathf.Max(28f, 14f + label.Length * size * 0.62f);
            var bg = UiKit.Img(parent, "panel_dark", Color.white, anchor, pos, new Vector2(w, size + 12f), "Chip_" + label);
            return UiKit.Txt(bg.transform, label, size, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(w, size + 10f), false, "Label");
        }

        // ================================================================== MENU
        void BuildMenu()
        {
            menu = UiKit.Group(Canvas.transform, "MainMenu");
            UiKit.Img(menu.transform, null, new Color(0.08f, 0.05f, 0.03f, 0.42f), C, Vector2.zero, new Vector2(4000, 4000), "Shade");
            // left column: identity + one clean action list
            var left = UiKit.Rect("Left", menu.transform, new Vector2(0, 0.5f), new Vector2(380, 0), new Vector2(640, 1000));
            UiKit.Txt(left, "60s OF FUN", 104, UiSpritePainter.Mustard, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(180, -120), new Vector2(1000, 130), true, "Title");
            UiKit.Txt(left, "Renovate the flat. Outsmart the pests. Beat the bell.", 26, Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(180, -205), new Vector2(1000, 40), true, "Tagline");
            string[] labels = { "PLAY SHIFT  ·  4 × 60s", "QUICK ROUND  ·  60s", "TUTORIAL", "HOW TO PLAY", "SETTINGS", "QUIT" };
            UnityEngine.Events.UnityAction[] acts =
            {
                () => MS?.StartMatch(4, false),
                () => MS?.StartMatch(1, false),
                () => MS?.StartTutorial(),
                () => UiKit.Show(howTo, !howTo.gameObject.activeSelf),
                () => OpenSettings(true),
                Quit
            };
            float y = 120f;
            for (int i = 0; i < labels.Length; i++)
            {
                bool primary = i == 0;
                var size = primary ? new Vector2(480, 86) : new Vector2(440, 64);
                var b = UiKit.Btn(left, labels[i], C, new Vector2(primary ? -80 : -100, y), size, acts[i], "button", primary ? 32 : 26);
                if (primary) b.GetComponent<Image>().color = new Color(0.62f, 1f, 0.85f);
                if (i == 2)
                {
                    newBadge = UiKit.Img(b.transform, "panel_dark", Color.white, new Vector2(1, 0.5f), new Vector2(84, 0), new Vector2(150, 40), "NewBadge").gameObject;
                    UiKit.Txt(newBadge.transform, "NEW? START HERE", 15, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(150, 36), false);
                }
                y -= primary ? 100f : 76f;
            }
            UiKit.Txt(left, "Renovate the flat · LMB work · RMB stun · E grab & dunk · F slap shot", 20, Dim, TextAnchor.MiddleLeft, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(640, 30), false, "Footer");

            // right column: map picker
            var right = UiKit.Rect("MapPicker", menu.transform, new Vector2(1, 0.5f), new Vector2(-330, 10), new Vector2(560, 820));
            UiKit.Txt(right, "CHOOSE A FLAT", 30, UiSpritePainter.Mustard, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(520, 44), true);
            for (int i = 0; i < MapCatalog.Count; i++)
            {
                int idx = i;
                var card = UiKit.Img(right, "panel", Color.white, new Vector2(0.5f, 1f), new Vector2(0, -235 - i * 380), new Vector2(520, 350), "MapCard_" + i);
                card.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { AudioManager.Play(Sfx.UiConfirm); OnMapPicked((MapId)idx); });
                card.gameObject.AddComponent<UiHoverPunch>().hoverScale = 1.03f;
                var prevSprite = UiKit.S(MapCatalog.PreviewSprites[i]);
                var prev = UiKit.Img(card.transform, null, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -122), new Vector2(480, 216), "Preview");
                prev.sprite = prevSprite;
                prev.color = prevSprite != null ? Color.white : new Color(0.3f, 0.28f, 0.26f);
                prev.preserveAspect = false;
                UiKit.Txt(card.transform, MapCatalog.Names[i], 32, K, TextAnchor.MiddleLeft, new Vector2(0.5f, 0f), new Vector2(0, 84), new Vector2(480, 40), false, "Name");
                UiKit.Txt(card.transform, MapCatalog.Taglines[i], 19, new Color(0.3f, 0.27f, 0.25f), TextAnchor.UpperLeft, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(480, 50), false, "Tagline");
                var sel = UiKit.Img(card.transform, "panel_dark", Color.white, new Vector2(1f, 1f), new Vector2(-82, -34), new Vector2(140, 40), "Selected");
                UiKit.Txt(sel.transform, "SELECTED", 18, UiSpritePainter.Mint, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(140, 36), false);
                mapCards.Add(card);
                mapSelected.Add(sel.gameObject);
            }
            RefreshMapCards();
        }

        void OnMapPicked(MapId id)
        {
            if (MapCatalog.Choose(id)) return; // scene is loading
            RefreshMapCards();
        }

        void RefreshMapCards()
        {
            var cur = MapCatalog.Current;
            for (int i = 0; i < mapCards.Count; i++)
            {
                bool on = (int)cur == i;
                mapCards[i].color = on ? new Color(0.72f, 1f, 0.88f) : new Color(1f, 1f, 1f, 0.92f);
                mapSelected[i].SetActive(on);
            }
        }

        void BuildHowTo()
        {
            howTo = UiKit.Group(menu.transform, "HowTo");
            UiKit.Img(howTo.transform, null, new Color(0.05f, 0.04f, 0.04f, 0.6f), C, Vector2.zero, new Vector2(4000, 4000), "Shade").raycastTarget = true;
            var p = UiKit.Img(howTo.transform, "panel", Color.white, C, Vector2.zero, new Vector2(1060, 700), "Panel");
            UiKit.Txt(p.transform, "HOW TO PLAY", 44, UiSpritePainter.Coral, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(900, 60), false);
            UiKit.Txt(p.transform, "Be ≥75% renovated when the bell rings.   WORK → RAID! → STOP → DUNK → WORK", 22, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(1000, 36), false);
            string[] heads = { "1 · RENOVATE", "2 · STOP IT", "3 · CASH IN" };
            string[] bodies =
            {
                RenovationZone.Simple ? "Hold LMB on a wall or floor.\nYour tool follows the surface.\n\nReach 75% by the bell.\nTouch-ups on damaged work go faster." : "Fill cracks, hang wallpaper, drive nails or mop.\nLMB uses the right tool for the surface.",
                "A raider steals progress: the bar\nshows it as -X% HOSTAGE.\n\nRMB: gadget (Q / wheel swaps)\nSPRAY · MALLET · AIR HORN\nF / MMB: MOP SLAP SHOT\n\nStunned = raid clock PAUSED,\nbut the damage is still held!",
                "E grabs a stunned pest (4s!).\nDUNK (E at an appliance) or\nLMB out the door / window:\n100% UNDONE + SPEED BOOST.\nSHAKE (E elsewhere): only 50%.\nSlap it into an appliance,\nthe door or a window = 100%!\n\nE also latches windows, tapes\nsupplies, flips the fuse box.",
            };
            for (int i = 0; i < 3; i++)
            {
                var col = UiKit.Img(p.transform, "panel_dark", Color.white, C, new Vector2((i - 1) * 335, -50), new Vector2(315, 470), "Col" + i);
                UiKit.Txt(col.transform, heads[i], 30, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(300, 44), false);
                UiKit.Txt(col.transform, bodies[i], 19, Cream, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(280, 360), false);
            }
            UiKit.Btn(p.transform, "GOT IT", new Vector2(0.5f, 0f), new Vector2(0, -4), new Vector2(220, 60), () => UiKit.Show(howTo, false), "button", 26);
            UiKit.Show(howTo, false);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================== ONBOARDING
        void BuildOnboarding()
        {
            onboarding = UiKit.Group(Canvas.transform, "Onboarding");
            UiKit.Img(onboarding.transform, null, new Color(0.08f, 0.06f, 0.05f, 0.75f), C, Vector2.zero, new Vector2(4000, 4000), "Shade");
            UiKit.Txt(onboarding.transform, "YOUR SHIFT IN 3 STEPS", 50, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(1400, 70));
            string[][] panels =
            {
                new[] { "roller", "hammer", "RENOVATE", "Hold LMB on walls and floors.", "Reach 75% before the bell rings." },
                new[] { "cat", "bird", "STOP IT!", "RMB spray · F mop slap shot.", "Stunned = raid clock paused." },
                new[] { "mopstick", "washer", "CASH IN", "E grab, E at an appliance.", "Dunk = 100% undone + speed!" },
            };
            for (int i = 0; i < 3; i++)
            {
                var p = UiKit.Img(onboarding.transform, "panel", Color.white, C, new Vector2((i - 1) * 520, 10), new Vector2(480, 440), "Step" + i);
                UiKit.Img(p.transform, "badge", UiSpritePainter.Mustard, new Vector2(0, 1), new Vector2(40, -40), new Vector2(64, 64));
                UiKit.Txt(p.transform, (i + 1).ToString(), 38, K, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(40, -38), new Vector2(60, 60), false);
                UiKit.Img(p.transform, panels[i][0], Color.white, C, new Vector2(-80, 70), new Vector2(170, 170));
                UiKit.Img(p.transform, panels[i][1], Color.white, C, new Vector2(85, 60), new Vector2(150, 150));
                UiKit.Txt(p.transform, panels[i][2], 40, UiSpritePainter.Coral, TextAnchor.MiddleCenter, C, new Vector2(0, -75), new Vector2(460, 54));
                UiKit.Txt(p.transform, panels[i][3] + "\n" + panels[i][4], 23, K, TextAnchor.UpperCenter, C, new Vector2(0, -150), new Vector2(440, 80), false);
            }
            var bar = UiKit.Img(onboarding.transform, "bar_bg", Color.white, C, new Vector2(0, -290), new Vector2(600, 22), "Bar");
            onboardFill = UiKit.Img(bar.transform, "bar_fill", UiSpritePainter.Mustard, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(0, 14), "Fill");
            onboardFill.rectTransform.pivot = new Vector2(0, 0.5f);
            onboardPrompt = UiKit.Txt(onboarding.transform, "WORK  →  RAID!  →  STOP  →  DUNK  →  WORK          [SPACE] START     [T] TUTORIAL", 26, Cream, TextAnchor.MiddleCenter, C, new Vector2(0, -340), new Vector2(1400, 40));
        }

        // ================================================================== HUD
        void BuildHud()
        {
            hud = UiKit.Group(Canvas.transform, "HUD");

            // ---- STATUS (top centre): timer pill, shift chip, progress bar with the 75% line
            var status = UiKit.Rect("Status", hud.transform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(760, 230), new Vector2(0.5f, 1f));
            timerPill = UiKit.Img(status, "panel_dark", Color.white, new Vector2(0.5f, 1f), new Vector2(0, -44), new Vector2(236, 84), "TimerPill");
            timerRt = timerPill.rectTransform;
            clockImg = UiKit.Img(timerRt, "alarm_clock", Color.white, new Vector2(0, 0.5f), new Vector2(44, 2), new Vector2(60, 60), "Clock");
            timeText = UiKit.Txt(timerRt, "60.0", 56, Cream, TextAnchor.MiddleCenter, C, new Vector2(26, 2), new Vector2(170, 76), true, "Time");
            roundText = UiKit.Txt(status, "SHIFT 1/4 · MON", 18, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -102), new Vector2(400, 24), true, "Round");
            var barBg = UiKit.Img(status, "bar_bg", Color.white, new Vector2(0.5f, 1f), new Vector2(-30, -138), new Vector2(560, 30), "ProgressBar");
            barRt = barBg.rectTransform;
            barFill = UiKit.Img(barRt, "bar_fill", UiSpritePainter.Mint, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(0, 20), "Fill");
            barFill.rectTransform.pivot = new Vector2(0, 0.5f);
            barFlash = UiKit.Img(barRt, "bar_fill", new Color(1f, 1f, 1f, 0f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(0, 20), "Flash");
            barFlash.rectTransform.pivot = new Vector2(0, 0.5f);
            float goalX = 6 + 548 * 0.75f;
            UiKit.Img(barRt, null, UiSpritePainter.Coral, new Vector2(0, 0.5f), new Vector2(goalX, 0), new Vector2(5, 40), "GoalLine");
            UiKit.Txt(barRt, "75%", 15, UiSpritePainter.Coral, TextAnchor.MiddleCenter, new Vector2(0, 0.5f), new Vector2(goalX, -28), new Vector2(60, 20), true, "GoalLabel");
            pctText = UiKit.Txt(status, "20%", 30, Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(312, -138), new Vector2(100, 40), true, "Pct");
            pctRt = pctText.rectTransform;
            // raid chip: who raids next / where the raid is / time left
            raidChip = UiKit.Img(status, "panel_dark", Color.white, new Vector2(0.5f, 1f), new Vector2(0, -198), new Vector2(380, 42), "RaidChip");
            raidIcon = UiKit.Img(raidChip.rectTransform, "cat", Color.white, new Vector2(0f, 0.5f), new Vector2(28, 0), new Vector2(36, 36), "Icon");
            raidText = UiKit.Txt(raidChip.rectTransform, "", 19, Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(206, 0), new Vector2(320, 36), false, "Text");

            // ---- ACTIVE CARDS (top right): icons only
            modRow = UiKit.Rect("Modifiers", hud.transform, new Vector2(1, 1), new Vector2(-28, -48), new Vector2(560, 60), new Vector2(1, 0.5f));

            // ---- ALERTS (top left): stacked chips, only when active
            alertSupply = MakeAlert("supply", "SUPPLIES CHEWED −50% · HOLD E", UiSpritePainter.Pink);
            alertBlackout = MakeAlert("fuse", "BLACKOUT · FUSE BOX: HALLWAY", UiSpritePainter.Mustard);
            alertZone = MakeAlert("star", "IN THE ZONE · +25% SPEED", UiSpritePainter.Mint);

            // ---- CENTRE: crosshair, hold ring, one-line prompt
            crosshair = UiKit.Img(hud.transform, "crosshair", Color.white, C, Vector2.zero, new Vector2(26, 26), "Crosshair");
            holdRing = UiKit.Img(hud.transform, "ring", UiSpritePainter.Mustard, C, Vector2.zero, new Vector2(62, 62), "HoldRing");
            holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = (int)Image.Origin360.Top; holdRing.fillClockwise = true; holdRing.fillAmount = 0f;
            holdRing.gameObject.SetActive(false);
            promptText = UiKit.Txt(hud.transform, "", 27, Cream, TextAnchor.MiddleCenter, C, new Vector2(0, -60), new Vector2(900, 40), true, "Prompt");
            promptText.supportRichText = true;

            // ---- TOOL BELT (bottom centre)
            var belt = UiKit.Img(hud.transform, "panel_dark", new Color(1f, 1f, 1f, 0.92f), new Vector2(0.5f, 0f), new Vector2(10, 60), new Vector2(620, 96), "Belt");
            beltImg = belt;
            var bt = belt.rectTransform;
            var lmb = UiKit.Img(bt, "badge", Color.white, C, new Vector2(-240, 4), new Vector2(86, 86), "Tool_LMB");
            lmbRt = lmb.rectTransform;
            lmbIcon = UiKit.Img(lmbRt, "roller", Color.white, C, new Vector2(0, 2), new Vector2(62, 62), "Icon");
            lmbKey = Chip(lmbRt, "LMB", new Vector2(0.5f, 0f), new Vector2(0, -4), 15);
            UiKit.Img(bt, null, new Color(1f, 1f, 1f, 0.18f), C, new Vector2(-180, 0), new Vector2(3, 64), "Divider");
            string[] icons = { "spray", "mallet", "horn", "net", "laser" };
            int n = icons.Length;
            gadgetSlots = new RectTransform[n]; gadgetCd = new Image[n]; gadgetRing = new Image[n]; gadgetIcon = new Image[n]; lastReady = new float[n];
            for (int i = 0; i < n; i++)
            {
                var slot = UiKit.Img(bt, "badge", Color.white, C, new Vector2(-112 + i * 76, 2), new Vector2(64, 64), "Gadget_" + icons[i]);
                gadgetRing[i] = UiKit.Img(slot.transform, "ring", UiSpritePainter.Mustard, C, Vector2.zero, new Vector2(78, 78), "Ring");
                gadgetRing[i].transform.SetAsFirstSibling();
                gadgetIcon[i] = UiKit.Img(slot.transform, icons[i], Color.white, C, new Vector2(0, 1), new Vector2(46, 46), "Icon");
                var cdImg = UiKit.Img(slot.transform, "circle", new Color(0.1f, 0.1f, 0.14f, 0.66f), C, Vector2.zero, new Vector2(58, 58), "Cooldown");
                cdImg.type = Image.Type.Filled; cdImg.fillMethod = Image.FillMethod.Radial360; cdImg.fillOrigin = (int)Image.Origin360.Top; cdImg.fillClockwise = false; cdImg.fillAmount = 0f;
                gadgetCd[i] = cdImg;
                Chip(slot.transform, (i + 2).ToString(), new Vector2(0f, 1f), new Vector2(4, -4), 14);
                gadgetSlots[i] = slot.rectTransform;
                lastReady[i] = 1f;
            }
            vacuumSlot = UiKit.Img(bt, "badge", Color.white, C, new Vector2(262, 2), new Vector2(64, 64), "Tool_vacuum").rectTransform;
            UiKit.Img(vacuumSlot, "vacuum", Color.white, C, new Vector2(0, 1), new Vector2(46, 46));
            Chip(vacuumSlot, "Q", new Vector2(0f, 1f), new Vector2(4, -4), 14);
            selectedLabel = UiKit.Txt(hud.transform, "", 22, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(40, 128), new Vector2(500, 30), true, "SelectedGadget");
            selectedLabel.supportRichText = true;
            selectedRt = selectedLabel.rectTransform;
        }

        Alert MakeAlert(string icon, string text, Color tint)
        {
            var a = new Alert();
            var bg = UiKit.Img(hud.transform, "panel_dark", Color.white, new Vector2(0f, 1f), new Vector2(AlertX, -50), new Vector2(460, 52), "Alert_" + icon);
            a.rt = bg.rectTransform;
            UiKit.Img(a.rt, null, tint, new Vector2(0f, 0.5f), new Vector2(6, 0), new Vector2(6, 40), "Stripe");
            a.icon = UiKit.Img(a.rt, icon, Color.white, new Vector2(0f, 0.5f), new Vector2(36, 0), new Vector2(40, 40), "Icon");
            a.text = UiKit.Txt(a.rt, text, 19, tint, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(258, 0), new Vector2(390, 44), false, "Text");
            bg.gameObject.SetActive(false);
            return a;
        }

        void RefreshModifiers()
        {
            foreach (var i in modIcons) if (i != null) Destroy(i.gameObject);
            modIcons.Clear();
            if (MS == null) return;
            var list = MS.Modifiers.active;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null) continue;
                var b = UiKit.Img(modRow, "badge", c.side == CardSide.Painter ? Color.white : new Color(1f, 0.62f, 0.56f), new Vector2(1, 0.5f), new Vector2(-28 - i * 62, 0), new Vector2(56, 56), "Mod_" + c.id);
                UiKit.Img(b.transform, string.IsNullOrEmpty(c.iconName) ? "star" : c.iconName, Color.white, C, Vector2.zero, new Vector2(38, 38));
                modIcons.Add(b);
            }
        }

        // ================================================================== BANNER (one slot, deduped)
        void BuildBanners()
        {
            banners = UiKit.Group(Canvas.transform, "Banners");
            banners.blocksRaycasts = false;
            bannerText = UiKit.Txt(banners.transform, "", 52, Cream, TextAnchor.MiddleCenter, C, new Vector2(0, 250), new Vector2(1500, 80), true, "Banner");
            bannerText.gameObject.SetActive(false);
        }

        void OnBanner(BannerEvent e)
        {
            bool same = e.text == LastBanner && bannerAge < 1.4f;
            LastBanner = e.text;
            if (same) { bannerAge = Mathf.Min(bannerAge, 0.12f); return; } // repeat = keep it up, no extra noise
            BannersShown++;
            bannerAge = 0f;
            bannerText.text = e.text;
            bannerText.color = e.color;
            bannerText.fontSize = Mathf.RoundToInt(48 * Mathf.Clamp(e.size, 0.7f, 1.3f));
            bannerText.gameObject.SetActive(!TrailerCaptureTools.HudHidden);
            AudioManager.Play(Sfx.BannerDing, null, 0.4f);
        }

        void UpdateBanner(float dt)
        {
            if (bannerText == null || !bannerText.gameObject.activeSelf) return;
            bannerAge += dt;
            float a = bannerAge;
            float punch = 1f + 0.14f * (1f - Mathf.SmoothStep(0f, 1f, a / 0.19f));
            bannerText.transform.localScale = Vector3.one * punch;
            var col = bannerText.color; col.a = Mathf.Clamp01((1.7f - a) / 0.3f); bannerText.color = col;
            if (a > 1.7f) bannerText.gameObject.SetActive(false);
        }

        void OnPrompt(PromptEvent e)
        {
            if (promptText == null) return;
            promptText.text = FormatPrompt(e.text);
            bool showHold = e.holdProgress > 0.001f;
            if (holdRing.gameObject.activeSelf != showHold) holdRing.gameObject.SetActive(showHold);
            if (showHold) holdRing.fillAmount = Mathf.Clamp01(e.holdProgress);
        }

        /// <summary>"[LMB] HAMMER (1/2)" -> key in mustard, verb in cream.</summary>
        static string FormatPrompt(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            int open = p.IndexOf('['), close = p.IndexOf(']');
            if (open < 0 || close <= open) return p;
            return p.Substring(0, open) + "<color=#FFD45C>" + p.Substring(open, close - open + 1) + "</color>" + p.Substring(close + 1);
        }

        // ================================================================== PAUSE / SETTINGS
        void BuildPause()
        {
            pause = UiKit.Group(Canvas.transform, "Pause");
            UiKit.Img(pause.transform, null, new Color(0.06f, 0.05f, 0.05f, 0.72f), C, Vector2.zero, new Vector2(4000, 4000), "Shade").raycastTarget = true;
            var p = UiKit.Img(pause.transform, "panel_dark", Color.white, C, Vector2.zero, new Vector2(1360, 780), "Panel");
            pauseTitle = UiKit.Txt(p.transform, "PAUSED", 56, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(800, 70));
            var sm = SettingsManager.Instance;
            // left: settings
            var left = UiKit.Rect("Settings", p.transform, C, new Vector2(-250, 20), new Vector2(780, 560));
            UiKit.Txt(left, "SETTINGS", 24, Dim, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(760, 30), false);
            float y = 200;
            UiKit.SliderRow(left, "MOUSE SENS", 0.02f, 0.5f, sm != null ? sm.mouseSensitivity : 0.12f, new Vector2(0, y), v => { if (sm) { sm.mouseSensitivity = v; sm.Apply(); } }, out _); y -= 62;
            UiKit.SliderRow(left, "FOV", 70f, 105f, sm != null ? sm.fov : 85f, new Vector2(0, y), v => { if (sm) { sm.fov = v; sm.Apply(); } }, out _); y -= 62;
            UiKit.SliderRow(left, "MASTER", 0f, 1f, sm != null ? sm.masterVolume : 0.9f, new Vector2(0, y), v => { if (sm) { sm.masterVolume = v; sm.Apply(); } }, out _); y -= 62;
            UiKit.SliderRow(left, "SFX", 0f, 1f, sm != null ? sm.sfxVolume : 0.9f, new Vector2(0, y), v => { if (sm) { sm.sfxVolume = v; sm.Apply(); } }, out _); y -= 62;
            UiKit.SliderRow(left, "MUSIC", 0f, 1f, sm != null ? sm.musicVolume : 0.55f, new Vector2(0, y), v => { if (sm) { sm.musicVolume = v; sm.Apply(); } }, out _); y -= 74;
            var shakeBtn = UiKit.Btn(left, "SCREEN SHAKE: ON", C, new Vector2(0, y), new Vector2(400, 56), () =>
            {
                if (sm) { sm.screenShake = !sm.screenShake; sm.Apply(); }
                RefreshSettingsLabels();
            }, "button", 24);
            shakeLabel = shakeBtn.GetComponentInChildren<Text>();
            y -= 72;
            string[] diffs = { "CHILL", "CHAOTIC", "NIGHTMARE" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UiKit.Btn(left, diffs[i], C, new Vector2((i - 1) * 230, y), new Vector2(210, 56), () =>
                {
                    if (sm) { sm.difficulty = (DifficultyPreset)idx; sm.Apply(); }
                    RefreshSettingsLabels();
                }, "button", 24);
                difficultyButtons.Add(b.GetComponent<Image>());
            }
            // D2 / D3 playtest switches
            y -= 72;
            var surveyBtn = UiKit.Btn(left, "PLAYTEST: OFF", C, new Vector2(-190, y), new Vector2(360, 52), () => { Playtest.SetSurvey(!Playtest.Survey); RefreshSettingsLabels(); }, "button", 22);
            surveyLabel = surveyBtn.GetComponentInChildren<Text>();
            var greyBtn = UiKit.Btn(left, "GREYBOX: OFF", C, new Vector2(190, y), new Vector2(360, 52), () => { Playtest.SetGreybox(!Playtest.Greybox); RefreshSettingsLabels(); }, "button", 22);
            greyboxLabel = greyBtn.GetComponentInChildren<Text>();
            // right: controls reference
            var right = UiKit.Img(p.transform, "panel", new Color(1f, 1f, 1f, 0.08f), C, new Vector2(420, 20), new Vector2(430, 560), "Controls");
            UiKit.Txt(right.transform, "CONTROLS", 24, Dim, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(380, 30), false);
            string[,] rows =
            {
                { "WASD", "move" }, { "SHIFT / SPACE", "sprint / hop" }, { "LMB", "work (smart tool)" }, { "RMB", "use gadget" },
                { "F · MMB", "mop slap shot" }, { "Q · WHEEL", "swap gadget" }, { "E", "grab · dunk · latch" }, { "ESC", "pause" }, { "F9 · F10", "clean HUD · slow-mo" },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = -84 - i * 50;
                UiKit.Txt(right.transform, rows[i, 0], 20, UiSpritePainter.Mustard, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-70, ry), new Vector2(240, 34), false);
                UiKit.Txt(right.transform, rows[i, 1], 20, Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(120, ry), new Vector2(200, 34), false);
            }
            pauseInGameButtons = UiKit.Rect("InGameButtons", p.transform, new Vector2(0.5f, 0f), new Vector2(0, 64), new Vector2(900, 70)).gameObject;
            UiKit.Btn(pauseInGameButtons.transform, "RESUME", C, new Vector2(-290, 0), new Vector2(260, 64), () => MS?.TogglePause(), "button", 28);
            UiKit.Btn(pauseInGameButtons.transform, "RESTART SHIFT", C, new Vector2(0, 0), new Vector2(280, 64), () => { Time.timeScale = 1f; MS?.Rematch(); }, "button", 24);
            UiKit.Btn(pauseInGameButtons.transform, "MAIN MENU", C, new Vector2(290, 0), new Vector2(260, 64), () => { Time.timeScale = 1f; MS?.GoToMainMenu(); }, "button", 26);
            pauseMenuButtons = UiKit.Rect("MenuButtons", p.transform, new Vector2(0.5f, 0f), new Vector2(0, 64), new Vector2(900, 70)).gameObject;
            UiKit.Btn(pauseMenuButtons.transform, "BACK", C, Vector2.zero, new Vector2(300, 64), () => { UiKit.Show(pause, false); UiKit.Show(menu, true); }, "button", 28);
            RefreshSettingsLabels();
        }

        /// <summary>D3: "ANOTHER SHIFT?" answer, logged by PlaytestTelemetry (one answer per shift).</summary>
        public void AnswerSurvey(bool yes)
        {
            MS?.Telemetry?.Answer(yes);
            if (rrSurvey != null && rrSurvey.activeSelf)
            {
                rrSurveyText.text = yes ? "THANKS! · YES" : "THANKS! · NO";
                foreach (var b in rrSurvey.GetComponentsInChildren<Button>()) b.gameObject.SetActive(false);
            }
            AudioManager.Play(Sfx.UiConfirm, null, 0.7f);
        }

        void RefreshSettingsLabels()
        {
            var sm = SettingsManager.Instance;
            if (shakeLabel != null) shakeLabel.text = "SCREEN SHAKE: " + (sm == null || sm.screenShake ? "ON" : "OFF");
            if (surveyLabel != null) surveyLabel.text = "PLAYTEST SURVEY: " + (Playtest.Survey ? "ON" : "OFF");
            if (greyboxLabel != null) greyboxLabel.text = "GREYBOX (NO FX): " + (Playtest.Greybox ? "ON" : "OFF");
            for (int i = 0; i < difficultyButtons.Count; i++)
                difficultyButtons[i].color = sm != null && (int)sm.difficulty == i ? UiSpritePainter.Mint : Color.white;
        }

        void OpenSettings(bool fromMenu)
        {
            pauseTitle.text = fromMenu ? "SETTINGS" : "PAUSED";
            pauseInGameButtons.SetActive(!fromMenu);
            pauseMenuButtons.SetActive(fromMenu);
            RefreshSettingsLabels();
            UiKit.Show(pause, true);
            if (fromMenu) UiKit.Show(menu, false);
        }

        // ================================================================== RESULTS
        void BuildRoundResults()
        {
            roundResults = UiKit.Group(Canvas.transform, "RoundResults");
            UiKit.Img(roundResults.transform, null, new Color(0.06f, 0.05f, 0.05f, 0.72f), C, Vector2.zero, new Vector2(4000, 4000), "Shade").raycastTarget = true;
            var p = UiKit.Img(roundResults.transform, "panel", Color.white, C, new Vector2(0, -10), new Vector2(980, 720), "Panel");
            UiKit.Txt(p.transform, "INSPECTION", 36, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(900, 50), false);
            rrStamp = UiKit.Img(p.transform, "stamp_pass", Color.white, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(720, 140), "Stamp");
            rrStampText = UiKit.Txt(rrStamp.transform, "INSPECTION PASSED!", 60, UiSpritePainter.Green, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(700, 130), false);
            rrGrade = UiKit.Txt(p.transform, "", 26, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -248), new Vector2(900, 32), false, "Grade");
            rrGauge = UiKit.Img(p.transform, "bar_bg", Color.white, new Vector2(0.5f, 1), new Vector2(-60, -290), new Vector2(700, 50), "Gauge").rectTransform;
            rrGaugeFill = UiKit.Img(rrGauge, "bar_fill", UiSpritePainter.Mint, new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(0, 36), "Fill");
            rrGaugeFill.rectTransform.pivot = new Vector2(0, 0.5f);
            UiKit.Img(rrGauge, null, UiSpritePainter.Coral, new Vector2(0, 0.5f), new Vector2(8 + 684 * 0.75f, 0), new Vector2(6, 64), "GoalLine");
            rrPct = UiKit.Txt(p.transform, "0%", 52, K, TextAnchor.MiddleLeft, new Vector2(0.5f, 1), new Vector2(390, -290), new Vector2(200, 64), false);
            UiKit.Txt(p.transform, "COMEDY AWARDS", 26, UiSpritePainter.Coral, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(900, 40), false);
            rrAwards = UiKit.Txt(p.transform, "", 24, K, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -490), new Vector2(880, 190), false);
            rrFooter = UiKit.Txt(p.transform, "[SPACE] CONTINUE    [R] REMATCH", 22, new Color(0.45f, 0.4f, 0.36f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(900, 34), false);
            rrSurvey = UiKit.Rect("Survey", p.transform, new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(900, 50)).gameObject;
            rrSurveyText = UiKit.Txt(rrSurvey.transform, "ANOTHER SHIFT?", 26, UiSpritePainter.Coral, TextAnchor.MiddleRight, C, new Vector2(-170, 0), new Vector2(420, 44), false);
            UiKit.Btn(rrSurvey.transform, "[Y] YES", C, new Vector2(110, 0), new Vector2(150, 46), () => AnswerSurvey(true), "button", 22);
            UiKit.Btn(rrSurvey.transform, "[N] NO", C, new Vector2(280, 0), new Vector2(150, 46), () => AnswerSurvey(false), "button", 22);
            rrSurvey.SetActive(false);
            UiKit.Btn(p.transform, "CONTINUE", new Vector2(0.5f, 0), new Vector2(-165, 56), new Vector2(300, 66), () => MS?.ContinueFromResults(), "button", 28);
            UiKit.Btn(p.transform, "REMATCH [R]", new Vector2(0.5f, 0), new Vector2(165, 56), new Vector2(300, 66), () => MS?.Rematch(), "button", 28);
        }

        void BuildShiftResults()
        {
            shiftResults = UiKit.Group(Canvas.transform, "ShiftResults");
            UiKit.Img(shiftResults.transform, null, new Color(0.06f, 0.05f, 0.05f, 0.78f), C, Vector2.zero, new Vector2(4000, 4000), "Shade").raycastTarget = true;
            var p = UiKit.Img(shiftResults.transform, "panel", Color.white, C, Vector2.zero, new Vector2(1120, 840), "Panel");
            UiKit.Txt(p.transform, "END OF SHIFT · FINAL INSPECTION", 36, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(1060, 50), false);
            srStamp = UiKit.Img(p.transform, "stamp_pass", Color.white, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(780, 140), "Stamp");
            srStampText = UiKit.Txt(srStamp.transform, "INSPECTION PASSED!", 64, UiSpritePainter.Green, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(760, 130), false);
            srGrade = UiKit.Txt(p.transform, "", 28, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(1000, 34), false, "Grade");
            srAvg = UiKit.Txt(p.transform, "AVERAGE 0%", 34, UiSpritePainter.Coral, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -293), new Vector2(900, 44), false);
            srRounds = UiKit.Txt(p.transform, "", 26, K, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -340), new Vector2(1060, 40), false);
            UiKit.Txt(p.transform, "COMEDY AWARDS", 26, UiSpritePainter.Coral, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -395), new Vector2(900, 40), false);
            srAwards = UiKit.Txt(p.transform, "", 24, K, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -530), new Vector2(1040, 210), false);
            srRotation = UiKit.Txt(p.transform, "", 19, new Color(0.45f, 0.4f, 0.36f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(1060, 34), false);
            UiKit.Btn(p.transform, "REMATCH [R]", new Vector2(0.5f, 0), new Vector2(-180, 66), new Vector2(320, 72), () => MS?.Rematch(), "button", 28);
            UiKit.Btn(p.transform, "MAIN MENU", new Vector2(0.5f, 0), new Vector2(180, 66), new Vector2(320, 72), () => MS?.GoToMainMenu(), "button", 28);
        }

        static string Awards(ComedyStats s)
        {
            var lines = new List<string>();
            void Add(string label, int v) { if (v > 0) lines.Add(label + ": " + v); }
            Add("Basket Cases", s.baskets); Add("Spin Cycles Run", s.spins); Add("Pests Chilled", s.frozen); Add("Time-Outs", s.timeouts);
            Add("Chandelier Hangs", s.chandeliers); Add("Home Runs", s.homeRuns); Add("Outta Here!", s.outtaHere); Add("Scruff Shakes", s.shakes);
            Add("Paint-Coated Assists", s.paintAssists); Add("Trick Shots", s.trickShots); Add("Combos", s.combos); Add("Zones Finished", s.zonesFinished);
            if (lines.Count == 0) return "No awards... the pests were too polite?";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Count; i++) { sb.Append(lines[i]); sb.Append(i % 2 == 0 && i < lines.Count - 1 ? "        " : "\n"); }
            return sb.ToString();
        }

        void OnRoundEnded(RoundEndedEvent e)
        {
            rrTarget = e.percent;
            rrAnimT = 0f;
            rrStamp.sprite = UiKit.S(e.passed ? "stamp_pass" : "stamp_fail");
            rrStampText.text = e.passed ? "INSPECTION PASSED!" : "EVICTED!";
            rrStampText.color = e.passed ? UiSpritePainter.Green : UiSpritePainter.Red;
            LastGrade = e.passed ? MatchStateController.InspectionGrade(e.percent) : null;
            rrGrade.text = LastGrade ?? "UNDER 75% · TRY AGAIN";
            rrGrade.color = LastGrade == null ? UiSpritePainter.Red : e.percent >= 0.995f ? UiSpritePainter.Mustard : UiSpritePainter.Green;
            rrAwards.text = Awards(MS != null ? MS.roundStats : new ComedyStats());
            if (rrSurvey != null)
            {
                rrSurvey.SetActive(Playtest.Survey);
                rrSurveyText.text = "ANOTHER SHIFT?";
                foreach (var b in rrSurvey.GetComponentsInChildren<Button>(true)) b.gameObject.SetActive(true);
            }
            bool last = MS == null || MS.Round >= MS.TotalRounds;
            rrFooter.text = last ? "[SPACE] SHIFT RESULTS    [R] REMATCH" : "[SPACE] CARD DRAFT    [R] REMATCH";
            AudioManager.Play(e.passed ? Sfx.Fanfare : Sfx.Buzzer, null, 0.9f);
        }

        void OnShiftEnded(ShiftEndedEvent e)
        {
            srAnimT = 0f;
            srStamp.sprite = UiKit.S(e.passed ? "stamp_pass" : "stamp_fail");
            srStampText.text = e.passed ? "INSPECTION PASSED!" : "EVICTED!";
            srStampText.color = e.passed ? UiSpritePainter.Green : UiSpritePainter.Red;
            LastShiftGrade = e.passed ? MatchStateController.InspectionGrade(e.average) : null;
            srGrade.text = LastShiftGrade ?? "UNDER 75% · TRY AGAIN";
            srGrade.color = LastShiftGrade == null ? UiSpritePainter.Red : e.average >= 0.995f ? UiSpritePainter.Mustard : UiSpritePainter.Green;
            srAvg.text = "SHIFT AVERAGE  " + UiKit.Pct(e.average);
            var sb = new System.Text.StringBuilder();
            if (MS != null)
                for (int i = 0; i < MS.roundPercents.Count; i++)
                {
                    float p = MS.roundPercents[i];
                    sb.Append(MatchStateController.DayName(i + 1).Substring(0, 3)).Append(' ').Append(UiKit.Pct(p)).Append(p >= MatchStateController.Balance.passThreshold ? " PASS" : " FAIL");
                    if (i < MS.roundPercents.Count - 1) sb.Append("     ");
                }
            srRounds.text = sb.ToString();
            srAwards.text = Awards(MS != null ? MS.shiftStats : new ComedyStats());
            if (MS != null) srRotation.text = MapCatalog.Names[(int)MapCatalog.Current] + "  ·  PAINTER: " + MS.rotation.CurrentPainter + "  ·  BEST SHIFT " + UiKit.Pct(MS.rotation.bestShiftAverage[MS.rotation.painterIndex]);
            AudioManager.Play(e.passed ? Sfx.Fanfare : Sfx.Buzzer, null, 1f);
        }

        void OnRoundStarted(RoundStartedEvent e)
        {
            RefreshModifiers();
            passAnnounced = false;
            if (MS != null) { shownProgress = lastProgress = MS.GlobalProgress; }
        }
        void OnDrafted(CardDraftedEvent e) => RefreshModifiers();
        void OnDraftStarted(DraftStartedEvent e)
        {
            if (e.draft != null && e.draft.TreeMode && TreeUi != null) { DraftUi.Hide(); TreeUi.Show(e.draft, e.nextRound); }
            else DraftUi.Show(e.draft, e.nextRound);
        }

        /// <summary>
        /// v7: the old dark HUD (status pill, 6-slot belt, alert chips, raid chip, centre banner, crosshair, world hints)
        /// is replaced by MinimalVintageHud. The old objects stay alive (tests read LastBanner / LastPrompt) but hidden.
        /// </summary>
        static void Mute(GameObject go, bool muted)
        {
            var g = SfUtil.GetOrAdd<CanvasGroup>(go);
            g.alpha = muted ? 0f : 1f;
            g.blocksRaycasts = !muted;
            g.interactable = !muted;
        }

        void ApplyVintageMode()
        {
            bool v = MinimalVintageHud.Enabled;
            // the legacy widgets move into one muted container (alpha 0) - their own SetActive / CanvasGroup logic keeps
            // running (tests read LastPrompt / ActiveAlerts) but nothing reaches the screen. Popups stay live.
            var muted = hud.transform.Find("LegacyMuted");
            if (muted == null)
            {
                muted = UiKit.Stretch("LegacyMuted", hud.transform);
                var kids = new List<Transform>();
                foreach (Transform c in hud.transform) if (c != muted && (Popups == null || c != Popups.transform)) kids.Add(c);
                foreach (var c in kids) c.SetParent(muted, false);
                muted.SetAsFirstSibling();
            }
            Mute(muted.gameObject, v);
            if (bannerText != null) Mute(bannerText.gameObject, v);
        }

        void OnHudHidden(bool hidden)
        {
            hud.alpha = hidden ? 0f : 1f;
            banners.alpha = hidden ? 0f : 1f;
        }

        // ================================================================== PHASES
        void ShowOnly(CanvasGroup g)
        {
            foreach (var x in new[] { menu, onboarding, hud, pause, roundResults, shiftResults })
                if (x != null) UiKit.Show(x, x == g);
            UiKit.Show(banners, true);
            banners.blocksRaycasts = false;
            if (g != menu) UiKit.Show(howTo, false);
            if (hud != null) { hud.alpha = TrailerCaptureTools.HudHidden ? 0f : 1f; }
        }

        void OnPhase(PhaseChangedEvent e)
        {
            if (e.phase != MatchPhase.CardDraft && TreeUi != null) TreeUi.Hide();
            switch (e.phase)
            {
                case MatchPhase.MainMenu: ShowOnly(menu); DraftUi.Hide(); RefreshMapCards(); if (newBadge) newBadge.SetActive(!MatchStateController.TutorialCompleted); break;
                case MatchPhase.Tutorial: ShowOnly(hud); DraftUi.Hide(); break;
                case MatchPhase.Onboarding: ShowOnly(onboarding); break;
                case MatchPhase.Playing: ShowOnly(hud); DraftUi.Hide(); break;
                case MatchPhase.Paused: ShowOnly(hud); OpenSettings(false); break;
                case MatchPhase.RoundResults: ShowOnly(roundResults); break;
                case MatchPhase.CardDraft: ShowOnly(null); break;
                default: break;
                case MatchPhase.ShiftResults: ShowOnly(shiftResults); break;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (hud == null) return; // hot-reloaded mid-play: UI is rebuilt on the next scene load
            UpdateBanner(dt);
            var ms = MS;
            if (ms == null) return;

            if (ms.Phase == MatchPhase.Onboarding)
            {
                onboardFill.rectTransform.sizeDelta = new Vector2(590f * (1f - Mathf.Clamp01(ms.PhaseTimer / MatchStateController.OnboardingAutoStart)), 14);
                onboardPrompt.color = Color.Lerp(Cream, UiSpritePainter.Mustard, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.tKey.wasPressedThisFrame) ms.StartTutorial();
            }

            bool tm = TrailerMode;
            if (!MinimalVintageHud.Enabled && beltImg != null && beltImg.gameObject.activeSelf == tm)
            {
                beltImg.gameObject.SetActive(!tm); selectedLabel.gameObject.SetActive(!tm); promptText.gameObject.SetActive(!tm);
                crosshair.gameObject.SetActive(!tm); Hints.gameObject.SetActive(!tm); Pings.gameObject.SetActive(!tm);
            }
            if (ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Paused || ms.Phase == MatchPhase.Tutorial)
            {
                UpdateStatus(ms, dt);
                UpdateAlerts(ms, dt);
                bool vac = ms.Modifiers.Has(ModifierId.IndustrialVacuum);
                if (vacuumSlot.gameObject.activeSelf != vac) vacuumSlot.gameObject.SetActive(vac);
                UpdateBelt(ms, dt);
            }

            if (ms.Phase == MatchPhase.RoundResults)
            {
                var kbd = UnityEngine.InputSystem.Keyboard.current;
                if (rrSurvey != null && rrSurvey.activeSelf && kbd != null)
                {
                    if (kbd.yKey.wasPressedThisFrame) AnswerSurvey(true);
                    else if (kbd.nKey.wasPressedThisFrame) AnswerSurvey(false);
                }
                rrAnimT += dt;
                float s = rrAnimT < 0.25f ? Mathf.Lerp(2.6f, 1f, rrAnimT / 0.25f) : 1f;
                if (rrAnimT - dt < 0.25f && rrAnimT >= 0.25f) AudioManager.Play(Sfx.Stamp, null, 1f);
                rrStamp.rectTransform.localScale = Vector3.one * s;
                rrStamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -6f);
                float g = Mathf.Clamp01((rrAnimT - 0.3f) / 1.2f);
                float shown = rrTarget * (1f - Mathf.Pow(1f - g, 3f));
                rrGaugeFill.rectTransform.sizeDelta = new Vector2(684f * shown, 36);
                rrGaugeFill.color = shown >= MatchStateController.Balance.passThreshold ? UiSpritePainter.Mint : UiSpritePainter.Coral;
                rrPct.text = UiKit.Pct(shown);
            }
            if (ms.Phase == MatchPhase.ShiftResults)
            {
                srAnimT += dt;
                float s = srAnimT < 0.3f ? Mathf.Lerp(2.8f, 1f, srAnimT / 0.3f) : 1f;
                if (srAnimT - dt < 0.3f && srAnimT >= 0.3f) AudioManager.Play(Sfx.Stamp, null, 1f);
                srStamp.rectTransform.localScale = Vector3.one * s;
                srStamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -5f);
            }
        }

        void UpdateStatus(MatchStateController ms, float dt)
        {
            float t = Mathf.Max(0f, ms.TimeRemaining);
            bool training = ms.Phase == MatchPhase.Tutorial;
            timeText.text = training ? "∞" : t.ToString(t < 10f ? "0.0" : "00", System.Globalization.CultureInfo.InvariantCulture);
            bool final = ms.FinalStretch && !training;
            timeText.color = final ? new Color(1f, 0.45f, 0.4f) : Cream;
            // every whole second in the final stretch: the pill thumps
            float sec = Mathf.Ceil(t);
            if (final && sec != lastSecond) timerRt.localScale = Vector3.one * 1.16f;
            lastSecond = sec;
            timerRt.localScale = Vector3.Lerp(timerRt.localScale, Vector3.one, 1f - Mathf.Exp(-10f * dt));
            timerPill.color = final ? Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : Color.white;
            clockImg.rectTransform.localRotation = Quaternion.Euler(0, 0, final ? Mathf.Sin(Time.unscaledTime * 40f) * 10f : 0f);
            roundText.text = training ? "TRAINING" : ms.TotalRounds > 1 ? "SHIFT " + ms.Round + "/" + ms.TotalRounds + " · " + MatchStateController.DayName(ms.Round) : "QUICK ROUND";

            float p = ms.GlobalProgress;
            float goal = MatchStateController.Balance.passThreshold;
            if (p > lastProgress + 0.0005f) { flashT = 1f; pctPunch = Mathf.Min(1f, pctPunch + (p - lastProgress) * 40f + 0.3f); }
            if (!passAnnounced && p >= goal && lastProgress < goal && ms.Phase == MatchPhase.Playing)
            {
                passAnnounced = true;
                GameEventBus.Banner("75% — NOW HOLD IT!", UiSpritePainter.Mint, 1.1f);
                AudioManager.Play(Sfx.StageDone, null, 0.9f, 1.2f);
            }
            lastProgress = p;
            shownProgress = Mathf.Lerp(shownProgress, p, 1f - Mathf.Exp(-9f * dt));
            float w = 548f * Mathf.Clamp01(shownProgress);
            barFill.rectTransform.sizeDelta = new Vector2(w, 20);
            barFill.color = p >= goal ? UiSpritePainter.Mint : Color.Lerp(UiSpritePainter.Coral, UiSpritePainter.Mustard, p / goal);
            flashT = Mathf.MoveTowards(flashT, 0f, dt * 4f);
            barFlash.rectTransform.sizeDelta = new Vector2(w, 20);
            barFlash.color = new Color(1f, 1f, 1f, flashT * 0.55f);
            pctPunch = Mathf.MoveTowards(pctPunch, 0f, dt * 3f);
            pctRt.localScale = Vector3.one * (1f + pctPunch * 0.25f);
            pctText.text = UiKit.Pct(p);
            pctText.color = p >= goal ? UiSpritePainter.Mint : Cream;
            UpdateRaidChip(ms, training);
            if (TrailerMode && raidChip.gameObject.activeSelf) raidChip.gameObject.SetActive(false);
        }

        void UpdateRaidChip(MatchStateController ms, bool training)
        {
            var co = PestCoordinator.Instance;
            bool show = !training && co != null && ms.Phase != MatchPhase.Tutorial;
            if (raidChip.gameObject.activeSelf != show) raidChip.gameObject.SetActive(show);
            if (!show) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
            PestBaseAI who = co.State == RaidState.Calm ? co.NextRaider : co.Raider;
            string icon = who == null ? "star" : who.kind == PestKind.Cat ? "cat" : who.kind == PestKind.Bird ? "bird" : "mouse";
            if (icon != raidIconShown) { raidIconShown = icon; raidIcon.sprite = UiKit.S(icon); }
            string name = who == null ? "" : who.kind == PestKind.Cat ? "CAT" : who.kind == PestKind.Bird ? "PIGEON" : "MOUSE";
            switch (co.State)
            {
                case RaidState.Calm:
                    float t = Mathf.Max(0f, co.TimeToNextRaid);
                    raidText.text = "NEXT RAID: " + name + "  " + Mathf.CeilToInt(t) + "s";
                    raidText.color = t < 4f ? Color.Lerp(Cream, UiSpritePainter.Coral, pulse) : Dim;
                    raidChip.color = Color.white;
                    break;
                case RaidState.Warning:
                    raidText.text = (co.CurrentVariant == RaidVariant.Sneak ? name + " SNEAKING IN…  " : name + " INCOMING → " + SfUtil.RoomName(co.RaidRoom) + "  ") + Mathf.CeilToInt(co.WarningLeft) + Extra(co);
                    raidText.color = UiSpritePainter.Coral;
                    raidChip.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.45f), pulse);
                    break;
                default:
                    raidText.text = (co.FinalRush ? "FINAL RUSH! " : "") + name + " RAID! " + SfUtil.RoomName(co.RaidRoom) + "  " + Mathf.CeilToInt(Mathf.Max(0f, co.RaidTimeLeft)) + "s" + Extra(co);
                    raidText.color = Color.Lerp(UiSpritePainter.Coral, Color.white, pulse * 0.4f);
                    raidChip.color = Color.Lerp(new Color(1f, 0.55f, 0.5f), Color.white, pulse * 0.5f);
                    break;
            }
            raidIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, co.State == RaidState.Calm ? 0f : Mathf.Sin(Time.unscaledTime * 14f) * 10f);
        }

        /// <summary>"  +1" / "  +2" when several raids overlap (chaos director).</summary>
        static string Extra(PestCoordinator co) => co.ActiveRaids.Count > 1 ? "   +" + (co.ActiveRaids.Count - 1) + " MORE" : "";

        void UpdateAlerts(MatchStateController ms, float dt)
        {
            bool chewed = SupplyStack.Instance != null && SupplyStack.Instance.Chewed;
            var light = ApartmentLightingController.Instance;
            bool bo = light != null && light.Blackout;
            if (bo) alertBlackout.text.text = "BLACKOUT " + Mathf.CeilToInt(light.BlackoutRemaining) + "s · FUSE BOX: HALLWAY";
            bool zone = ms.InTheZone;
            int n = 0;
            float y = -50f;
            foreach (var (a, on) in new[] { (alertBlackout, bo), (alertSupply, chewed), (alertZone, zone) })
            {
                if (a.rt.gameObject.activeSelf != on)
                {
                    a.rt.gameObject.SetActive(on);
                    if (on) { a.rt.localScale = new Vector3(1.15f, 1.15f, 1f); AudioManager.Play(Sfx.Pop, null, 0.35f, 0.8f); }
                }
                if (!on) continue;
                n++;
                a.rt.anchoredPosition = Vector2.Lerp(a.rt.anchoredPosition, new Vector2(AlertX, y), 1f - Mathf.Exp(-12f * dt));
                a.rt.localScale = Vector3.Lerp(a.rt.localScale, Vector3.one, 1f - Mathf.Exp(-10f * dt));
                a.icon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 6f) * 6f);
                y -= 60f;
            }
            ActiveAlerts = n;
            if (TrailerMode) foreach (var al in new[] { alertBlackout, alertSupply, alertZone }) if (al.rt.gameObject.activeSelf) al.rt.gameObject.SetActive(false);
        }

        void UpdateBelt(MatchStateController ms, float dt)
        {
            if (lmbIcon == null || ms.painter == null) return;
            if (hudTools == null) hudTools = ms.painter.GetComponent<PainterToolSystem>();
            if (hudGadgets == null) hudGadgets = ms.painter.GetComponent<PainterGadgets>();
            if (hudTools != null)
            {
                string icon;
                if (ms.Modifiers.Has(ModifierId.PaintBazooka)) icon = "bazooka";
                else switch (hudTools.ContextTool)
                {
                    case WorkTool.PasteBrush: icon = "brush"; break;
                    case WorkTool.Hammer: icon = "hammer"; break;
                    case WorkTool.PuttyKnife: icon = "putty"; break;
                    case WorkTool.Mop: icon = "mop"; break;
                    default: icon = "roller"; break;
                }
                if (icon != lmbShown)
                {
                    lmbShown = icon;
                    lmbIcon.sprite = UiKit.S(icon);
                    lmbRt.localScale = Vector3.one * 1.22f;
                }
                lmbRt.localScale = Vector3.Lerp(lmbRt.localScale, Vector3.one * (hudTools.IsPainting ? 1.06f : 1f), 1f - Mathf.Exp(-12f * dt));
            }
            if (hudGadgets == null || gadgetSlots == null) return;
            int cur = (int)hudGadgets.Current;
            if (cur != selShown)
            {
                selShown = cur;
                string key = (LeftItem)cur == LeftItem.Laser ? "HOLD RMB" : "RMB";
                selectedLabel.text = "<color=#FFF3DE>" + key + "</color>  " + PainterGadgets.Names[cur];
                selectedRt.localScale = Vector3.one * 1.25f;
            }
            selectedRt.localScale = Vector3.Lerp(selectedRt.localScale, Vector3.one, 1f - Mathf.Exp(-12f * dt));
            for (int i = 0; i < gadgetSlots.Length; i++)
            {
                var item = (LeftItem)i;
                bool sel = cur == i;
                float ready = hudGadgets.Ready01(item);
                if (ready >= 0.999f && lastReady[i] < 0.999f && item != LeftItem.Spray && item != LeftItem.Laser)
                {
                    gadgetSlots[i].localScale = Vector3.one * 1.4f;
                    AudioManager.Play(Sfx.ReadyPing, null, 0.35f, 1f + i * 0.05f);
                }
                lastReady[i] = ready;
                float targetScale = sel ? 1.18f : 0.9f;
                gadgetSlots[i].localScale = Vector3.one * Mathf.Lerp(gadgetSlots[i].localScale.x, targetScale, 1f - Mathf.Exp(-14f * dt));
                gadgetSlots[i].anchoredPosition = new Vector2(gadgetSlots[i].anchoredPosition.x, Mathf.Lerp(gadgetSlots[i].anchoredPosition.y, sel ? 10f : 2f, 1f - Mathf.Exp(-14f * dt)));
                gadgetCd[i].fillAmount = 1f - ready;
                gadgetIcon[i].color = ready >= 0.999f ? Color.white : new Color(0.75f, 0.75f, 0.78f);
                var rc = gadgetRing[i].color;
                rc.a = Mathf.MoveTowards(rc.a, sel ? 1f : 0f, dt * 6f);
                gadgetRing[i].color = rc;
                if (item == LeftItem.Laser && sel && hudGadgets.LaserOn) gadgetRing[i].color = new Color(1f, 0.3f, 0.25f, 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 20f));
            }
        }
    }
}
