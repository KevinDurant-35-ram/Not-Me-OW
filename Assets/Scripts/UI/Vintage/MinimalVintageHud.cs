using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// v7 anti-slop HUD (under 10% of the viewport, warm cartoon-print style), v7.5 clarity pass:
    ///  TOP CENTRE   clock badge (shakes + turns vermilion only in the last 15s) · paint-roller progress bar with the 75% flag,
    ///               % numeral, a pulsing vermilion "stolen %" segment + "-X%" HOSTAGE tag while raids hold damage · SHIFT pill.
    ///               Under the bar: the RECLAIM callout (+X% SAVED! mint · +X% HALF SAVED mustard · −X% LOST vermilion);
    ///               the stolen segment flashes mint and snaps back into the fill when damage is undone. Under that the gag TOAST.
    ///  TOP LEFT     situational ALERT chips, only while active (−50% SPEED · TAPE HALLWAY, BLACKOUT · FUSE HALLWAY).
    ///  BOTTOM RIGHT exactly two badges: Boot [F] (radial cooldown, pops + mustard flash when ready) and Gadget [RMB].
    ///  CENTRE       dot reticle (opens over paintable walls / kickable pests), 4s wriggle-free CARRY ring while holding,
    ///               "-50%" tag while working with chewed supplies, keycap-and-one-word prompt in range only ([LMB] FIX! ×2.2).
    ///  WORLD        raid pips (DirectionalPestPipHud), CARRY BEACONS (free appliances / front door / open windows, only while
    ///               holding; the nearest one clamps to the screen edge), fuse beacon in a blackout, the tutorial objective arrow.
    ///  EDGES        speed-boost speed-lines + mint rim.
    /// Everything conditional is pooled and deactivated while idle, so the calm HUD stays lean.
    /// </summary>
    public class MinimalVintageHud : MonoBehaviour
    {
        public static bool Enabled = true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Enabled = true; }

        public CanvasGroup Group { get; private set; }
        public DirectionalPestPipHud Pips { get; private set; }
        /// <summary>The top-level layout groups (tests check they never overlap and stay inside the safe area).</summary>
        public RectTransform[] LayoutGroups { get; private set; }
        public string ShownPrompt { get; private set; }
        public string LastToast { get; private set; }
        public float ReticleOpen { get; private set; }
        public float StolenShown { get; private set; }
        public int BootReadyPops { get; private set; }
        public bool GadgetDotsVisible => dots != null && dots[0] != null && dots[0].gameObject.activeSelf;

        // ---- v7.5 read-outs (tests / capture tools)
        /// <summary>"-12%" while raids hold damage hostage, null when nothing is stolen.</summary>
        public string HostageText => hostageRt != null && hostageRt.gameObject.activeSelf ? hostageText.text : null;
        public string LastReclaim { get; private set; }
        public Color LastReclaimColor { get; private set; }
        public bool ReclaimVisible => reclaimPill != null && reclaimPill.gameObject.activeSelf;
        public int ReclaimsShown { get; private set; }
        public bool CarryRingVisible => carryRing != null && carryRing.gameObject.activeSelf;
        public float CarryRingFill => CarryRingVisible ? carryRing.fillAmount : 0f;
        public Color CarryRingColor => carryRing != null ? carryRing.color : Color.clear;
        public int VisibleBeacons { get; private set; }
        public readonly List<string> BeaconLabels = new List<string>();
        public bool BeaconClamped { get; private set; }
        public int ActiveAlerts { get; private set; }
        public readonly List<string> AlertTexts = new List<string>();
        public bool SlowTagVisible => slowTag != null && slowTag.gameObject.activeSelf;
        public bool ObjectiveVisible => objRt != null && objRt.gameObject.activeSelf;
        public string ObjectiveLabel => ObjectiveVisible ? objText.text : null;
        public int ToastsShown { get; private set; }

        Camera cam;
        RectTransform root, strip, badges, reticle, prompt, toastRt, reclaimRt, alertsRt, beaconLayer, objRt, objArrowRt;
        Text clockText, pctText, shiftText, toast, promptWord, promptKeyText, bootKeyText, hostageText, reclaimText, slowTag, objText;
        Image clockIcon, barFill, barStolen, flag, bootSweep, bootFlash, gadgetIcon, gadgetSweep, dot, ring, holdRing, speedLines, rim, promptKey, carryRing, reclaimPill, objArrow, objPill;
        RectTransform clockRt, bootRt, gadgetRt, promptKeyRt, hostageRt;
        Image[] dots;
        float shownProgress, toastAge = 99f, bootPop, bootFlashA, promptPop, lastSecond = -1f, ringOpen, ringOpenV;
        float reclaimAge = 99f, reclaimFlash;
        Color reclaimFlashColor;
        string shownGadgetIcon;
        BootKickController boot;
        PainterGadgets gadgets;
        PainterToolSystem tools;
        PestGrabSystem grab;
        int toastBaseSize;

        class Chip { public RectTransform rt; public Image bg; public Text text; }
        Chip chipSupply, chipBlackout;

        class Beacon { public RectTransform rt, arrowRt; public Image pill, arrow; public Text label; }
        struct BeaconTarget { public Vector3 pos; public string label; public Color tint; public bool clamp; public float dist; }
        readonly List<Beacon> beacons = new List<Beacon>();
        readonly List<BeaconTarget> targets = new List<BeaconTarget>(12);
        readonly Queue<KeyValuePair<string, Color>> toastQueue = new Queue<KeyValuePair<string, Color>>();

        const float BarW = 460f, BarH = 30f, Inset = 6f;
        const float ToastW = 640f, ToastMinShow = 0.55f, ToastLife = 1.25f, ReclaimLife = 1.9f;
        const int MaxBeacons = 6;

        static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        static Color Ink => VintageUiStyleSheet.Ink;
        static Color Cream => VintageUiStyleSheet.Cream;

        public void Build(Camera worldCamera)
        {
            cam = worldCamera;
            root = (RectTransform)transform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            Group = gameObject.AddComponent<CanvasGroup>();
            Group.blocksRaycasts = false; Group.interactable = false;
            VintageUiSpriteForge.Prewarm();
            var S = (System.Func<string, Sprite>)VintageUiSpriteForge.Get;
            float pad = VintageUiStyleSheet.SafePad;

            // ---- edges first (behind everything)
            speedLines = VintageUiStyleSheet.Img(root, "SpeedLines", S("speedlines"), new Color(1, 1, 1, 0), C, Vector2.zero, Vector2.zero);
            Stretch(speedLines.rectTransform); speedLines.preserveAspect = false;
            rim = VintageUiStyleSheet.Img(root, "BoostRim", S("rim"), new Color(VintageUiStyleSheet.Mint.r, VintageUiStyleSheet.Mint.g, VintageUiStyleSheet.Mint.b, 0f), C, Vector2.zero, Vector2.zero, true);
            Stretch(rim.rectTransform);
            // world markers: carry / fuse beacons, raid pips
            beaconLayer = VintageUiStyleSheet.Rect(root, "Beacons", C, Vector2.zero, Vector2.zero);
            Stretch(beaconLayer);
            for (int i = 0; i < MaxBeacons; i++) beacons.Add(MakeBeacon(i));
            var pipGo = new GameObject("RaidPips", typeof(RectTransform));
            pipGo.transform.SetParent(root, false);
            Pips = pipGo.AddComponent<DirectionalPestPipHud>();
            Pips.Build(worldCamera);

            // ---- TOP CENTRE strip
            strip = VintageUiStyleSheet.Rect(root, "TopStrip", new Vector2(0.5f, 1f), new Vector2(0, -pad), new Vector2(850, 88), new Vector2(0.5f, 1f));
            clockIcon = VintageUiStyleSheet.Img(strip, "Clock", S("clock_face"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(-380, 0), new Vector2(88, 88));
            clockRt = clockIcon.rectTransform;
            VintageUiStyleSheet.HardShadow(clockIcon, 0.75f);
            clockText = VintageUiStyleSheet.Txt(clockRt, "Time", "60", 30, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, -1), new Vector2(70, 40));
            var track = VintageUiStyleSheet.Img(strip, "ProgressTrack", S("track"), Color.white, C, new Vector2(-45, -4), new Vector2(BarW, BarH), true);
            VintageUiStyleSheet.HardShadow(track, 0.75f);
            barFill = VintageUiStyleSheet.Img(track.rectTransform, "Fill", S("fill"), VintageUiStyleSheet.Mint, new Vector2(0f, 0.5f), new Vector2(Inset, 0), new Vector2(0, BarH - Inset * 2), true);
            barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            barStolen = VintageUiStyleSheet.Img(track.rectTransform, "Stolen", S("fill"), VintageUiStyleSheet.Vermilion, new Vector2(0f, 0.5f), new Vector2(Inset, 0), new Vector2(0, BarH - Inset * 2), true);
            barStolen.rectTransform.pivot = new Vector2(0f, 0.5f);
            float goalX = Inset + (BarW - Inset * 2) * MatchStateController.Balance.passThreshold;
            VintageUiStyleSheet.Img(track.rectTransform, "GoalTick", null, Ink, new Vector2(0f, 0.5f), new Vector2(goalX, 0), new Vector2(4, BarH - 4));
            flag = VintageUiStyleSheet.Img(track.rectTransform, "GoalFlag", S("flag"), Color.white, new Vector2(0f, 0.5f), new Vector2(goalX - 10, BarH * 0.5f + 14), new Vector2(34, 34));
            // hostage tag: "-X%" hangs under the stolen segment (inside the strip)
            var hostagePill = VintageUiStyleSheet.Img(track.rectTransform, "Hostage", S("pill"), VintageUiStyleSheet.Vermilion, new Vector2(0f, 0.5f), new Vector2(BarW * 0.5f, -26), new Vector2(66, 24), true);
            hostageRt = hostagePill.rectTransform;
            hostageText = VintageUiStyleSheet.Txt(hostageRt, "Amount", "-0%", VintageUiStyleSheet.Small, Cream, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(64, 22));
            hostageRt.gameObject.SetActive(false);
            var pctPill = VintageUiStyleSheet.Img(strip, "PctPill", S("pill"), Color.white, C, new Vector2(240, -4), new Vector2(104, 46), true);
            VintageUiStyleSheet.HardShadow(pctPill, 0.75f);
            pctText = VintageUiStyleSheet.Txt(pctPill.rectTransform, "Pct", "20%", VintageUiStyleSheet.Numeral, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(100, 44));
            var shiftPill = VintageUiStyleSheet.Img(strip, "ShiftPill", S("pill"), Color.white, C, new Vector2(366, -4), new Vector2(128, 34), true);
            VintageUiStyleSheet.HardShadow(shiftPill, 0.6f);
            shiftText = VintageUiStyleSheet.Txt(shiftPill.rectTransform, "Shift", "SHIFT 1/4", VintageUiStyleSheet.Small, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(124, 30));

            // ---- reclaim callout: directly under the progress bar (its own slot: never fights the gag toast)
            reclaimRt = VintageUiStyleSheet.Rect(root, "Reclaim", new Vector2(0.5f, 1f), new Vector2(-45, -pad - 92), new Vector2(300, 34), new Vector2(0.5f, 1f));
            reclaimPill = VintageUiStyleSheet.Img(reclaimRt, "Pill", S("pill"), VintageUiStyleSheet.Mint, C, Vector2.zero, new Vector2(250, 32), true);
            VintageUiStyleSheet.HardShadow(reclaimPill, 0.6f);
            reclaimText = VintageUiStyleSheet.Txt(reclaimPill.rectTransform, "Text", "", VintageUiStyleSheet.Label, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(246, 30));
            reclaimPill.gameObject.SetActive(false);

            // ---- toast (small, under the reclaim slot) - gags only ("SPIN CYCLE!", "HOME RUN!", "SHAKEN!")
            toastRt = VintageUiStyleSheet.Rect(root, "Toast", new Vector2(0.5f, 1f), new Vector2(0, -pad - 134), new Vector2(ToastW, 40), new Vector2(0.5f, 1f));
            toastBaseSize = 28;
            toast = VintageUiStyleSheet.Txt(toastRt, "Text", "", toastBaseSize, VintageUiStyleSheet.Mustard, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(ToastW, 40), true);
            toast.gameObject.SetActive(false);

            // ---- TOP LEFT situational alerts (only while something is wrong)
            alertsRt = VintageUiStyleSheet.Rect(root, "Alerts", new Vector2(0f, 1f), new Vector2(pad, -pad), new Vector2(340, 88), new Vector2(0f, 1f));
            chipSupply = MakeChip("Supply", VintageUiStyleSheet.Cream, VintageUiStyleSheet.Vermilion);
            chipBlackout = MakeChip("Blackout", VintageUiStyleSheet.Mustard, Ink);

            // ---- BOTTOM RIGHT badges
            badges = VintageUiStyleSheet.Rect(root, "Badges", new Vector2(1f, 0f), new Vector2(-pad, pad), new Vector2(240, 150), new Vector2(1f, 0f));
            bootRt = Badge(badges, "Boot", new Vector2(-6, 12), "mopstick", "F", out bootSweep, out _, out bootKeyText);
            bootFlash = VintageUiStyleSheet.Img(bootRt, "Flash", S("ring_thin"), new Color(VintageUiStyleSheet.Mustard.r, VintageUiStyleSheet.Mustard.g, VintageUiStyleSheet.Mustard.b, 0f), C, Vector2.zero, new Vector2(124, 124));
            gadgetRt = Badge(badges, "Gadget", new Vector2(-124, 12), "spray", "RMB", out gadgetSweep, out gadgetIcon, out _);
            dots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                dots[i] = VintageUiStyleSheet.Img(gadgetRt, "Dot" + i, S("dot"), Color.white, C, new Vector2(-18 + i * 18, 62), new Vector2(14, 14));
                dots[i].gameObject.SetActive(false);
            }

            // ---- CENTRE reticle (+ carry ring, slow tag) + prompt
            reticle = VintageUiStyleSheet.Rect(root, "Reticle", C, Vector2.zero, new Vector2(84, 84));
            carryRing = VintageUiStyleSheet.Img(reticle, "CarryRing", S("ring_bold"), VintageUiStyleSheet.Mint, C, Vector2.zero, new Vector2(80, 80));
            carryRing.type = Image.Type.Filled; carryRing.fillMethod = Image.FillMethod.Radial360; carryRing.fillOrigin = (int)Image.Origin360.Top; carryRing.fillClockwise = false; carryRing.fillAmount = 1f;
            carryRing.gameObject.SetActive(false);
            ring = VintageUiStyleSheet.Img(reticle, "Ring", S("ring_thin"), new Color(Cream.r, Cream.g, Cream.b, 0f), C, Vector2.zero, new Vector2(40, 40));
            holdRing = VintageUiStyleSheet.Img(reticle, "Hold", S("ring_thin"), VintageUiStyleSheet.Mustard, C, Vector2.zero, new Vector2(54, 54));
            holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360; holdRing.fillOrigin = (int)Image.Origin360.Top; holdRing.fillAmount = 0f;
            holdRing.gameObject.SetActive(false);
            dot = VintageUiStyleSheet.Img(reticle, "Dot", S("dot"), Color.white, C, Vector2.zero, new Vector2(12, 12));
            slowTag = VintageUiStyleSheet.Txt(reticle, "SlowTag", "-50%", VintageUiStyleSheet.Small, VintageUiStyleSheet.Vermilion, TextAnchor.MiddleCenter, C, new Vector2(0, -31), new Vector2(64, 20), true);
            slowTag.gameObject.SetActive(false);
            prompt = VintageUiStyleSheet.Rect(root, "Prompt", C, new Vector2(0, -66), new Vector2(300, 42));
            promptKey = VintageUiStyleSheet.Img(prompt, "Key", S("keycap"), Color.white, new Vector2(0.5f, 0.5f), new Vector2(-50, 0), new Vector2(42, 38), true);
            promptKeyRt = promptKey.rectTransform;
            promptKeyText = VintageUiStyleSheet.Txt(promptKeyRt, "Legend", "E", 20, Cream, TextAnchor.MiddleCenter, C, new Vector2(0, 2), new Vector2(60, 38));
            promptWord = VintageUiStyleSheet.Txt(prompt, "Word", "GRAB", 28, Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(70, 0), new Vector2(220, 40), true);
            prompt.gameObject.SetActive(false);

            // ---- tutorial objective arrow (mirrors WorldHintHud's primary target: the legacy layer is muted)
            objRt = VintageUiStyleSheet.Rect(root, "Objective", C, Vector2.zero, new Vector2(10, 10));
            objArrowRt = VintageUiStyleSheet.Rect(objRt, "ArrowPivot", C, Vector2.zero, Vector2.zero);
            objArrow = VintageUiStyleSheet.Img(objArrowRt, "Arrow", S("arrow"), VintageUiStyleSheet.Mustard, C, new Vector2(0, 0), new Vector2(70, 70));
            VintageUiStyleSheet.HardShadow(objArrow, 0.75f);
            objPill = VintageUiStyleSheet.Img(objRt, "Label", S("pill"), Cream, C, new Vector2(0, 62), new Vector2(220, 40), true);
            VintageUiStyleSheet.HardShadow(objPill, 0.6f);
            objText = VintageUiStyleSheet.Txt(objPill.rectTransform, "Text", "", VintageUiStyleSheet.Label, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(216, 36));
            objRt.gameObject.SetActive(false);

            LayoutGroups = new[] { strip, toastRt, badges, reticle, prompt, reclaimRt, alertsRt };
            foreach (var g in GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        RectTransform Badge(RectTransform parent, string name, Vector2 pos, string icon, string key, out Image sweep, out Image iconImg, out Text keyText)
        {
            var b = VintageUiStyleSheet.Img(parent, name, VintageUiSpriteForge.Get("badge"), Color.white, new Vector2(1f, 0f), pos, new Vector2(104, 104));
            VintageUiStyleSheet.HardShadow(b);
            iconImg = VintageUiStyleSheet.Img(b.rectTransform, "Icon", VintageUiSpriteForge.Get(icon), Color.white, C, new Vector2(0, 4), new Vector2(68, 68));
            sweep = VintageUiStyleSheet.Img(b.rectTransform, "Cooldown", VintageUiSpriteForge.Get("disc"), new Color(Ink.r, Ink.g, Ink.b, 0.58f), C, Vector2.zero, new Vector2(90, 90));
            sweep.type = Image.Type.Filled; sweep.fillMethod = Image.FillMethod.Radial360; sweep.fillOrigin = (int)Image.Origin360.Top; sweep.fillClockwise = false; sweep.fillAmount = 0f;
            var cap = VintageUiStyleSheet.Keycap(b.rectTransform, key, new Vector2(0.5f, 0f), new Vector2(0, -8), 36f);
            keyText = cap.GetComponentInChildren<Text>();
            return b.rectTransform;
        }

        Chip MakeChip(string name, Color bg, Color fg)
        {
            var c = new Chip();
            c.bg = VintageUiStyleSheet.Img(alertsRt, name, VintageUiSpriteForge.Get("pill"), bg, new Vector2(0f, 1f), Vector2.zero, new Vector2(330, 38), true);
            c.rt = c.bg.rectTransform;
            c.rt.pivot = new Vector2(0f, 1f);
            VintageUiStyleSheet.HardShadow(c.bg, 0.6f);
            c.text = VintageUiStyleSheet.Txt(c.rt, "Text", "", 18, fg, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(316, 34));
            c.rt.gameObject.SetActive(false);
            return c;
        }

        Beacon MakeBeacon(int i)
        {
            var b = new Beacon();
            b.rt = VintageUiStyleSheet.Rect(beaconLayer, "Beacon" + i, C, Vector2.zero, new Vector2(10, 10));
            b.arrowRt = VintageUiStyleSheet.Rect(b.rt, "ArrowPivot", C, Vector2.zero, Vector2.zero);
            b.arrow = VintageUiStyleSheet.Img(b.arrowRt, "Arrow", VintageUiSpriteForge.Get("arrow"), VintageUiStyleSheet.Mint, C, new Vector2(0, 30), new Vector2(26, 26));
            b.pill = VintageUiStyleSheet.Img(b.rt, "Pill", VintageUiSpriteForge.Get("pill"), Cream, C, Vector2.zero, new Vector2(120, 32), true);
            VintageUiStyleSheet.HardShadow(b.pill, 0.55f);
            b.label = VintageUiStyleSheet.Txt(b.pill.rectTransform, "Label", "", VintageUiStyleSheet.Small, Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(150, 28));
            b.rt.gameObject.SetActive(false);
            return b;
        }

        void OnEnable()
        {
            GameEventBus.Subscribe<BannerEvent>(OnBanner);
            GameEventBus.Subscribe<RaidResolvedEvent>(OnRaidResolved);
            GameEventBus.Subscribe<PhaseChangedEvent>(OnPhase);
        }
        void OnDisable()
        {
            GameEventBus.Unsubscribe<BannerEvent>(OnBanner);
            GameEventBus.Unsubscribe<RaidResolvedEvent>(OnRaidResolved);
            GameEventBus.Unsubscribe<PhaseChangedEvent>(OnPhase);
        }

        void OnPhase(PhaseChangedEvent e)
        {
            if (e.phase == MatchPhase.Playing || e.phase == MatchPhase.Paused) return;
            toastQueue.Clear();
            if (toast != null) { toast.gameObject.SetActive(false); toastAge = 99f; }
            reclaimAge = 99f; reclaimFlash = 0f;
            if (reclaimPill != null) reclaimPill.gameObject.SetActive(false);
        }

        /// <summary>The raid payoff has its own slot under the bar; the toast keeps the gag ("SPIN CYCLE!", "SHAKEN!").</summary>
        public static bool IsReclaimBanner(string t) => t.Contains("REPELLED") || t.Contains("HALF SAVED") || t.Contains("GOT AWAY");

        /// <summary>Banners become small toasts; raid announcements are left to the pips, raid payoffs to the reclaim callout.</summary>
        void OnBanner(BannerEvent e)
        {
            if (string.IsNullOrEmpty(e.text)) return;
            string t = e.text;
            if (Playtest.Greybox && !Playtest.IsInfoBanner(t)) return;   // D3: no gag captions
            if (t.Contains("RAID") && !t.Contains("REPELLED")) return;
            if (IsReclaimBanner(t)) return;
            t = t.Replace("  ", " · ").Trim();   // v7.5: never truncate - two-part banners keep both parts
            Color c = e.color; c.a = 1f;
            if (toast.gameObject.activeSelf && t == LastToast && toastAge < 1.2f) { toastAge = Mathf.Min(toastAge, 0.1f); return; }
            if (toast.gameObject.activeSelf && toastAge < ToastMinShow)
            {
                // same frame / too soon: queue it instead of overwriting the gag that is on screen
                foreach (var q in toastQueue) if (q.Key == t) return;
                if (toastQueue.Count >= 2) toastQueue.Dequeue();
                toastQueue.Enqueue(new KeyValuePair<string, Color>(t, c));
                return;
            }
            ShowToast(t, c);
        }

        void ShowToast(string t, Color c)
        {
            if (Playtest.Greybox && !Playtest.IsInfoBanner(t)) return;   // D3: also drops gags queued before greybox
            LastToast = t;
            toastAge = 0f;
            ToastsShown++;
            toast.text = t;
            toast.fontSize = toastBaseSize;
            // shrink to fit instead of clipping
            for (int i = 0; i < 8 && toast.preferredWidth > ToastW - 8f && toast.fontSize > 18; i++) toast.fontSize -= 2;
            toast.color = c.grayscale > 0.85f ? VintageUiStyleSheet.Cream : c;
            toast.gameObject.SetActive(true);
        }

        void OnRaidResolved(RaidResolvedEvent e)
        {
            string pct = (100f * e.percent).ToString(e.percent < 0.1f ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture);
            bool tiny = e.percent < 0.0005f;
            string text; Color bg, fg;
            switch (e.outcome)
            {
                case RaidOutcome.Full: text = tiny ? "RAID STOPPED!" : "+" + pct + "% SAVED!"; bg = VintageUiStyleSheet.Mint; fg = Ink; break;
                case RaidOutcome.Half: text = tiny ? "HALF SAVED" : "+" + pct + "% HALF SAVED"; bg = VintageUiStyleSheet.Mustard; fg = Ink; break;
                default: text = tiny ? "IT GOT AWAY" : "−" + pct + "% LOST"; bg = VintageUiStyleSheet.Vermilion; fg = Cream; break;
            }
            LastReclaim = text;
            LastReclaimColor = bg;
            ReclaimsShown++;
            reclaimAge = 0f;
            reclaimText.text = text;
            reclaimText.color = fg;
            reclaimPill.color = bg;
            float w = Mathf.Clamp(reclaimText.preferredWidth + 34f, 150f, 296f);
            reclaimPill.rectTransform.sizeDelta = new Vector2(w, 32);
            reclaimText.rectTransform.sizeDelta = new Vector2(w - 4f, 30);
            reclaimPill.gameObject.SetActive(true);
            // the stolen segment flashes and snaps back into the fill (mint / mustard) or burns away (vermilion)
            reclaimFlash = 1f;
            reclaimFlashColor = bg;
        }

        void Bind(MatchStateController ms)
        {
            if (ms == null || ms.painter == null) return;
            if (boot == null) { boot = ms.painter.GetComponent<BootKickController>(); if (boot != null) boot.BecameReady += OnBootReady; }
            if (gadgets == null) gadgets = ms.painter.GetComponent<PainterGadgets>();
            if (tools == null) tools = ms.painter.GetComponent<PainterToolSystem>();
            if (grab == null) grab = ms.painter.GetComponent<PestGrabSystem>();
        }

        void OnDestroy() { if (boot != null) boot.BecameReady -= OnBootReady; }

        void OnBootReady() { bootPop = 1f; bootFlashA = 1f; BootReadyPops++; }

        public void SetVisible(bool on) { if (Group != null) { Group.alpha = on && !TrailerCaptureTools.HudHidden ? 1f : 0f; } }

        void Update()
        {
            var ms = MatchStateController.Instance;
            if (ms == null || Group == null) return;
            bool live = Enabled && (ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Paused || ms.Phase == MatchPhase.Tutorial);
            Group.alpha = live && !TrailerCaptureTools.HudHidden ? 1f : 0f;
            if (!live) return;
            Bind(ms);
            float dt = Time.unscaledDeltaTime;
            UpdateStrip(ms, dt);
            UpdateAlerts(ms, dt);
            UpdateBadges(dt);
            UpdateCentre(ms, dt);
            UpdateEdges(ms, dt);
            bool tm = StylizedUiController.TrailerMode;
            if (badges.gameObject.activeSelf == tm) { badges.gameObject.SetActive(!tm); reticle.gameObject.SetActive(!tm); alertsRt.gameObject.SetActive(!tm); }
        }

        void LateUpdate()
        {
            var ms = MatchStateController.Instance;
            if (ms == null || Group == null || cam == null) { if (cam == null) cam = Camera.main; return; }
            bool live = Enabled && ms.IsLive && !StylizedUiController.TrailerMode;
            UpdateBeacons(ms, live);
            UpdateObjective(ms, live);
        }

        void UpdateStrip(MatchStateController ms, float dt)
        {
            bool training = ms.Phase == MatchPhase.Tutorial;
            float t = Mathf.Max(0f, ms.TimeRemaining);
            clockText.text = training ? "--" : Mathf.CeilToInt(t).ToString("00");
            bool last = !training && ms.IsPlaying && t <= 15f;
            clockText.color = last ? VintageUiStyleSheet.Vermilion : Ink;
            float sec = Mathf.Ceil(t);
            if (last && sec != lastSecond) clockRt.localScale = Vector3.one * 1.14f;
            lastSecond = sec;
            clockRt.localScale = Vector3.Lerp(clockRt.localScale, Vector3.one, 1f - Mathf.Exp(-10f * dt));
            clockRt.localRotation = Quaternion.Euler(0, 0, last ? Mathf.Sin(Time.unscaledTime * 38f) * 7f : 0f);
            clockRt.anchoredPosition = new Vector2(-380 + (last ? Mathf.Sin(Time.unscaledTime * 51f) * 1.5f : 0f), 0);
            shiftText.text = training ? "TRAINING" : ms.TotalRounds > 1 ? "SHIFT " + ms.Round + "/" + ms.TotalRounds : "QUICK";

            float p = ms.GlobalProgress, goal = MatchStateController.Balance.passThreshold;
            shownProgress = Mathf.Lerp(shownProgress, p, 1f - Mathf.Exp(-9f * dt));
            float inner = BarW - Inset * 2f;
            float w = Mathf.Max(0f, inner * Mathf.Clamp01(shownProgress));
            barFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(BarH - Inset * 2, w), BarH - Inset * 2);
            barFill.color = p >= goal ? VintageUiStyleSheet.Mint : VintageUiStyleSheet.Mustard;
            barFill.enabled = shownProgress > 0.005f;
            pctText.text = Mathf.RoundToInt(p * 100f) + "%";
            pctText.color = p >= goal ? VintageUiStyleSheet.Mint : Ink;
            flag.rectTransform.localRotation = Quaternion.Euler(0, 0, p >= goal ? Mathf.Sin(Time.unscaledTime * 6f) * 6f : 0f);

            // stolen %: what active raids hold hostage right now (pulses at the end of the fill)
            float stolen = 0f;
            var co = PestCoordinator.Instance;
            if (co != null && ms.TotalWeight > 0f)
                foreach (var r in co.ActiveRaids)
                    if (r != null && r.state == RaidState.Raid) stolen += r.StolenFraction(ms.TotalWeight);
            // when a raid resolves the segment eases out slower so the flash reads (it snaps into the fill / burns away)
            StolenShown = Mathf.Lerp(StolenShown, stolen, 1f - Mathf.Exp(-(reclaimFlash > 0f ? 6f : 10f) * dt));
            float sw = inner * Mathf.Clamp01(StolenShown);
            bool showStolen = sw > 1.5f;
            barStolen.enabled = showStolen;
            reclaimFlash = Mathf.MoveTowards(reclaimFlash, 0f, dt / 0.7f);
            if (showStolen)
            {
                barStolen.rectTransform.anchoredPosition = new Vector2(Inset + w, 0);
                barStolen.rectTransform.sizeDelta = new Vector2(Mathf.Min(sw, inner - w + 0.01f) + 2f, BarH - Inset * 2);
                Color c;
                if (reclaimFlash > 0f) { c = Color.Lerp(reclaimFlashColor, Color.white, 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 22f))); c.a = 0.6f + 0.4f * reclaimFlash; }
                else { c = VintageUiStyleSheet.Vermilion; c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)); }
                barStolen.color = c;
            }

            // hostage tag: the exact amount the raiders hold right now
            bool hostage = stolen > 0.005f;
            if (hostageRt.gameObject.activeSelf != hostage) { hostageRt.gameObject.SetActive(hostage); if (hostage) hostageRt.localScale = Vector3.one * 1.25f; }
            if (hostage)
            {
                hostageText.text = "-" + Mathf.Max(1, Mathf.RoundToInt(stolen * 100f)) + "%";
                float x = Mathf.Clamp(Inset + w + Mathf.Min(sw, inner - w) * 0.5f, 36f, BarW - 36f);
                hostageRt.anchoredPosition = new Vector2(x, -26f);
                hostageRt.localScale = Vector3.Lerp(hostageRt.localScale, Vector3.one, 1f - Mathf.Exp(-12f * dt));
            }

            // reclaim callout
            if (reclaimPill.gameObject.activeSelf)
            {
                reclaimAge += dt;
                float pop = 1f + 0.22f * (1f - Ease.OutCubic(Mathf.Clamp01(reclaimAge / 0.22f)));
                reclaimPill.rectTransform.localScale = Vector3.one * pop;
                float a = Mathf.Clamp01((ReclaimLife - reclaimAge) / 0.3f);
                var pc = reclaimPill.color; pc.a = a; reclaimPill.color = pc;
                var tc = reclaimText.color; tc.a = a; reclaimText.color = tc;
                if (reclaimAge > ReclaimLife) reclaimPill.gameObject.SetActive(false);
            }

            // toast (+ queue)
            if (toast.gameObject.activeSelf)
            {
                toastAge += dt;
                if (toastQueue.Count > 0 && toastAge >= ToastMinShow) { var n = toastQueue.Dequeue(); ShowToast(n.Key, n.Value); }
                float pop = 1f + 0.18f * (1f - Ease.OutCubic(toastAge / 0.2f));
                toastRt.localScale = Vector3.one * pop;
                var c = toast.color; c.a = Mathf.Clamp01((ToastLife - toastAge) / 0.25f); toast.color = c;
                if (toastAge > ToastLife) toast.gameObject.SetActive(false);
            }
            else if (toastQueue.Count > 0) { var n = toastQueue.Dequeue(); ShowToast(n.Key, n.Value); }
        }

        void UpdateAlerts(MatchStateController ms, float dt)
        {
            var supply = SupplyStack.Instance;
            bool chewed = supply != null && supply.Chewed;
            var light = ApartmentLightingController.Instance;
            bool bo = light != null && light.Blackout;
            AlertTexts.Clear();
            int n = 0;
            float y = 0f;
            if (SetChip(chipBlackout, bo, bo ? "BLACKOUT · FUSE " + SfUtil.RoomName(light.fuseSparkPoint != null ? ApartmentRoom.Locate(light.fuseSparkPoint.position) : RoomId.Hallway) : null, ref y, dt)) n++;
            if (SetChip(chipSupply, chewed, chewed ? "−50% SPEED · TAPE " + SfUtil.RoomName(ApartmentRoom.Locate(supply.transform.position)) : null, ref y, dt)) n++;
            ActiveAlerts = n;
        }

        bool SetChip(Chip c, bool on, string text, ref float y, float dt)
        {
            if (c.rt.gameObject.activeSelf != on)
            {
                c.rt.gameObject.SetActive(on);
                if (on) { c.rt.localScale = Vector3.one * 1.18f; c.rt.anchoredPosition = new Vector2(0f, y); AudioManager.Play(Sfx.Pop, null, 0.35f, 0.8f); }
            }
            if (!on) return false;
            if (c.text.text != text)
            {
                c.text.text = text;
                c.text.fontSize = 18;
                for (int i = 0; i < 5 && c.text.preferredWidth > 310f; i++) c.text.fontSize--;   // fit, never clip
            }
            AlertTexts.Add(text);
            c.rt.anchoredPosition = Vector2.Lerp(c.rt.anchoredPosition, new Vector2(0f, y), 1f - Mathf.Exp(-12f * dt));
            c.rt.localScale = Vector3.Lerp(c.rt.localScale, Vector3.one, 1f - Mathf.Exp(-10f * dt));
            c.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 5f) * 1.2f);
            y -= 48f;
            return true;
        }

        void UpdateBadges(float dt)
        {
            if (boot != null)
            {
                bootSweep.fillAmount = boot.IsReady ? 0f : 1f - boot.Ready01;
            }
            bootPop = Mathf.MoveTowards(bootPop, 0f, dt * 4f);
            bootRt.localScale = Vector3.one * (1f + 0.22f * Ease.Wobble(1f - bootPop, 1.5f, 3f) * (bootPop > 0f ? 1f : 0f) + 0.12f * bootPop);
            bootFlashA = Mathf.MoveTowards(bootFlashA, 0f, dt * 3f);
            var fc = bootFlash.color; fc.a = bootFlashA; bootFlash.color = fc;
            bootFlash.rectTransform.localScale = Vector3.one * (1f + 0.4f * (1f - bootFlashA));

            if (gadgets != null)
            {
                string icon = gadgets.Current == LeftItem.Mallet ? "mallet" : gadgets.Current == LeftItem.AirHorn ? "horn" : "spray";
                if (icon != shownGadgetIcon) { shownGadgetIcon = icon; gadgetIcon.sprite = VintageUiSpriteForge.Get(icon); gadgetRt.localScale = Vector3.one * 1.15f; }
                gadgetRt.localScale = Vector3.Lerp(gadgetRt.localScale, Vector3.one, 1f - Mathf.Exp(-12f * dt));
                float r = gadgets.Ready01(gadgets.Current);
                gadgetSweep.fillAmount = r >= 0.999f ? 0f : 1f - r;
                int n = gadgets.UnlockedCount;
                bool show = n >= 2;
                int k = 0;
                for (int i = 0; i < 3; i++)
                {
                    bool unlocked = PainterGadgets.IsUnlocked((LeftItem)i);
                    bool on = show && unlocked;
                    if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on);
                    if (!on) continue;
                    dots[i].rectTransform.anchoredPosition = new Vector2(-(n - 1) * 9f + k * 18f, 62f);
                    dots[i].color = (int)gadgets.Current == i ? VintageUiStyleSheet.Mustard : VintageUiStyleSheet.CreamDim;
                    k++;
                }
            }
        }

        void UpdateCentre(MatchStateController ms, float dt)
        {
            bool holding = grab != null && grab.Holding;
            // reticle opens over paintable surfaces and kickable / grabbable pests
            bool open = false;
            if (tools != null)
            {
                open = (tools.AimedZone != null && !tools.AimedZone.IsFinished) || tools.AimedPest != null;
                if (!open && boot != null && boot.IsReady && tools.AimedPest == null && KickableAhead(ms)) open = true;
            }
            SpringSolver.Step(ref ringOpen, ref ringOpenV, open ? 1f : 0f, 5f, 0.45f, dt);
            ReticleOpen = ringOpen;
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, ringOpen);
            var rc = Cream; rc.a = Mathf.Clamp01(ringOpen); ring.color = rc;

            // hold progress
            float hold = tools != null ? tools.HoldProgress : 0f;
            bool showHold = hold > 0.001f;
            if (holdRing.gameObject.activeSelf != showHold) holdRing.gameObject.SetActive(showHold);
            if (showHold) holdRing.fillAmount = Mathf.Clamp01(hold);

            // v7.5 carry ring: how long until it wriggles free (vermilion in the final second)
            bool carry = holding && !grab.Busy;
            if (carryRing.gameObject.activeSelf != carry) { carryRing.gameObject.SetActive(carry); if (carry) carryRing.rectTransform.localScale = Vector3.one * 1.3f; }
            if (carry)
            {
                float left = grab.HoldRemaining;
                carryRing.fillAmount = grab.HoldFraction;
                bool panic = left <= 1f;
                Color cc = panic ? VintageUiStyleSheet.Vermilion : Color.Lerp(VintageUiStyleSheet.Mustard, VintageUiStyleSheet.Mint, Mathf.Clamp01((left - 1f) / Mathf.Max(0.5f, grab.HoldMax * 0.5f)));
                carryRing.color = cc;
                float beat = panic ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f)) : 1f;
                carryRing.rectTransform.localScale = Vector3.Lerp(carryRing.rectTransform.localScale, Vector3.one * beat, 1f - Mathf.Exp(-14f * dt));
            }

            // v7.5 "-50%" on the reticle while working with chewed supplies
            bool stolen = tools != null && tools.ToolStolen;
            bool slow = stolen || tools != null && tools.IsPainting && SupplyStack.Instance != null && SupplyStack.Instance.Chewed;
            if (slowTag.gameObject.activeSelf != slow) slowTag.gameObject.SetActive(slow);
            if (slow) { string st = stolen ? "NO ROLLER!" : "-50%"; if (slowTag.text != st) slowTag.text = st; }

            // prompt: keycap + one word, only when something is in range
            string p = tools != null ? tools.CurrentPrompt : null;
            bool fix = false;
            if (string.IsNullOrEmpty(p) || p.StartsWith("[LMB]") && !holding)
            {
                p = boot != null && boot.IsReady && !holding && KickableAhead(ms) ? "[F] SLAP!" : null;
                // v7.5 spot-fix payoff: aiming at pest damage says how much faster it repairs
                if (p == null && !holding && tools != null && tools.AimedZone != null && tools.AimedZone.Damage > 0.01f) fix = true;
            }
            string key = null, word = null;
            if (fix) { key = "LMB"; word = "FIX! ×" + MatchStateController.Balance.spotFixMultiplier.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }
            else if (!string.IsNullOrEmpty(p)) Split(p, out key, out word);
            bool show = !string.IsNullOrEmpty(word);
            string shown = show ? "[" + key + "] " + word : null;
            if (shown != ShownPrompt)
            {
                ShownPrompt = shown;
                promptPop = 0f;
                if (show)
                {
                    promptKeyText.text = key;
                    float kw = Mathf.Max(42f, 18f + key.Length * 14f);
                    promptKeyRt.sizeDelta = new Vector2(kw, 38f);
                    promptWord.text = word;
                    promptWord.color = fix ? VintageUiStyleSheet.Mint : Cream;
                    float ww = Mathf.Min(220f, promptWord.preferredWidth);
                    float total = kw + 12f + ww;
                    promptKeyRt.anchoredPosition = new Vector2(-total * 0.5f + kw * 0.5f, 0);
                    promptWord.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + kw + 12f + 110f, 0);
                }
            }
            if (prompt.gameObject.activeSelf != show) prompt.gameObject.SetActive(show);
            if (show)
            {
                promptPop = Mathf.Min(1f, promptPop + dt / 0.2f);
                prompt.localScale = Vector3.one * Ease.OutBack(promptPop, 2.2f);
            }
        }

        bool KickableAhead(MatchStateController ms)
        {
            if (cam == null || ms == null) return false;
            float range = MatchStateController.Balance.bootRange;
            var ct = cam.transform;
            foreach (var p in ms.Pests)
            {
                if (p == null || !(p.IsActiveInWorld || p.State == PestState.Dizzy) || p.InBootFlight) continue;
                Vector3 to = p.CenterPosition - ct.position;
                if (to.magnitude > range) continue;
                if (Vector3.Angle(new Vector3(ct.forward.x, 0, ct.forward.z), new Vector3(to.x, 0, to.z)) < 30f) return true;
            }
            return false;
        }

        /// <summary>"[E] GRAB!" -> key "E", word "GRAB!" (first word only: no sentences on screen).</summary>
        public static void Split(string p, out string key, out string word)
        {
            key = null; word = null;
            int o = p.IndexOf('['), c = p.IndexOf(']');
            if (o < 0 || c <= o) return;
            key = p.Substring(o + 1, c - o - 1).Trim();
            string rest = p.Substring(c + 1).Trim();
            int sp = rest.IndexOf(' ');
            word = (sp > 0 ? rest.Substring(0, sp) : rest).Trim().ToUpperInvariant();
            if (word.Length > 12) word = word.Substring(0, 12);
        }

        // ------------------------------------------------------------------ v7.5 world markers
        public static string ApplianceLabel(SandboxAppliance a)
        {
            switch (a.kind)
            {
                case ApplianceKind.WashingMachine: return "WASHER";
                case ApplianceKind.LaundryBasket: return "BASKET";
                case ApplianceKind.Fridge: return "FRIDGE";
                case ApplianceKind.Closet: return "CLOSET";
                default: return "FAN";
            }
        }

        void GatherBeacons(MatchStateController ms)
        {
            targets.Clear();
            Vector3 eye = cam.transform.position;
            if (grab != null && grab.Holding)
            {
                foreach (var a in SandboxAppliance.All)
                {
                    if (a == null || a.Occupant != null) continue;
                    targets.Add(new BeaconTarget { pos = a.DunkPoint + Vector3.up * 0.55f, label = ApplianceLabel(a), tint = VintageUiStyleSheet.Mint, dist = Vector3.Distance(eye, a.DunkPoint) });
                }
                var door = SwingingFrontDoor.Instance;
                if (door != null) targets.Add(new BeaconTarget { pos = door.transform.position + Vector3.up * 2.35f, label = "HOME RUN!", tint = VintageUiStyleSheet.Vermilion, dist = Vector3.Distance(eye, door.transform.position) });
                foreach (var w in WindowLatch.All)
                    if (w != null && w.IsOpen) targets.Add(new BeaconTarget { pos = w.transform.position + Vector3.up * 1.75f, label = "YEET!", tint = VintageUiStyleSheet.Mustard, dist = Vector3.Distance(eye, w.transform.position) });
                // the nearest finisher always shows (clamped to the screen edge with an arrow when it is off-screen)
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < targets.Count; i++) if (targets[i].dist < bd) { bd = targets[i].dist; best = i; }
                if (best >= 0) { var t = targets[best]; t.clamp = true; targets[best] = t; }
                targets.Sort((x, y) => x.clamp != y.clamp ? (x.clamp ? -1 : 1) : x.dist.CompareTo(y.dist));
            }
            var light = ApartmentLightingController.Instance;
            if (light != null && light.Blackout && light.fuseSparkPoint != null)
                targets.Insert(0, new BeaconTarget { pos = light.fuseSparkPoint.position + Vector3.up * 0.45f, label = "FUSE!", tint = VintageUiStyleSheet.Mustard, clamp = true, dist = Vector3.Distance(eye, light.fuseSparkPoint.position) });
        }

        void UpdateBeacons(MatchStateController ms, bool live)
        {
            int used = 0;
            BeaconLabels.Clear();
            BeaconClamped = false;
            if (live)
            {
                GatherBeacons(ms);
                Vector2 half = root.rect.size * 0.5f;
                float t = Time.unscaledTime;
                for (int i = 0; i < targets.Count && used < beacons.Count; i++)
                {
                    var bt = targets[i];
                    if (!Project(bt.pos, half, bt.clamp, out Vector2 sp, out bool clamped, out Vector2 dir)) continue;
                    var b = beacons[used++];
                    if (!b.rt.gameObject.activeSelf) { b.rt.gameObject.SetActive(true); b.rt.localScale = Vector3.one * 0.6f; }
                    if (b.label.text != bt.label)
                    {
                        b.label.text = bt.label;
                        float w = Mathf.Clamp(b.label.preferredWidth + 26f, 70f, 160f);
                        b.pill.rectTransform.sizeDelta = new Vector2(w, 32f);
                        b.label.rectTransform.sizeDelta = new Vector2(w, 28f);
                    }
                    b.arrow.color = bt.tint;
                    b.pill.color = Color.Lerp(Cream, bt.tint, 0.18f);
                    float bob = clamped ? 0f : Mathf.Sin(t * 4f + i) * 4f;
                    Vector2 at = sp + new Vector2(0f, bob);
                    // never sit on the reticle / carry ring: lift a beacon that projects onto the screen centre
                    if (!clamped && Mathf.Abs(at.x) < 90f && at.y > -90f && at.y < 92f) at.y = 92f + bob;
                    b.rt.anchoredPosition = at;
                    // on screen: arrow points down at the target; clamped: points outward to it, just beyond the pill
                    float ang = clamped ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f : 180f;
                    b.arrowRt.localRotation = Quaternion.Euler(0, 0, ang);
                    float halfW = b.pill.rectTransform.sizeDelta.x * 0.5f;
                    b.arrow.rectTransform.anchoredPosition = new Vector2(0f, clamped ? Mathf.Abs(dir.x) * (halfW + 14f) + Mathf.Abs(dir.y) * 30f : 30f);
                    float s = clamped ? 0.95f + 0.06f * Mathf.Sin(t * 6f) : Mathf.Clamp(6f / Mathf.Max(1f, bt.dist), 0.72f, 1f);
                    b.rt.localScale = Vector3.Lerp(b.rt.localScale, Vector3.one * s, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                    BeaconLabels.Add(bt.label);
                    BeaconClamped |= clamped;
                }
            }
            for (int i = used; i < beacons.Count; i++) if (beacons[i].rt.gameObject.activeSelf) beacons[i].rt.gameObject.SetActive(false);
            VisibleBeacons = used;
        }

        void UpdateObjective(MatchStateController ms, bool live)
        {
            var hints = WorldHintHud.Instance;
            bool show = live && ms.Phase == MatchPhase.Tutorial && hints != null && hints.PrimaryTarget != null && !string.IsNullOrEmpty(hints.PrimaryLabel);
            Vector2 sp = Vector2.zero, dir = Vector2.down;
            bool clamped = false;
            if (show) show = Project(hints.PrimaryWorldPoint, root.rect.size * 0.5f, true, out sp, out clamped, out dir);
            if (objRt.gameObject.activeSelf != show) { objRt.gameObject.SetActive(show); if (show) objRt.localScale = Vector3.one * 0.5f; }
            if (!show) return;
            if (objText.text != hints.PrimaryLabel)
            {
                objText.text = hints.PrimaryLabel;
                float w = Mathf.Clamp(objText.preferredWidth + 34f, 120f, 300f);
                objPill.rectTransform.sizeDelta = new Vector2(w, 40f);
                objText.rectTransform.sizeDelta = new Vector2(w - 4f, 36f);
            }
            float t = Time.unscaledTime;
            if (clamped)
            {
                objRt.anchoredPosition = sp;
                objArrowRt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                objArrow.rectTransform.anchoredPosition = Vector2.zero;
                objPill.rectTransform.anchoredPosition = -dir * 64f;
            }
            else
            {
                // bouncing arrow pointing down at the goal, label above it
                objRt.anchoredPosition = sp + new Vector2(0f, 46f + Mathf.Abs(Mathf.Sin(t * 5f)) * 18f);
                objArrowRt.localRotation = Quaternion.Euler(0, 0, 180f);
                objArrow.rectTransform.anchoredPosition = Vector2.zero;
                objPill.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            }
            objRt.localScale = Vector3.Lerp(objRt.localScale, Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.05f), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        }

        /// <summary>World -> HUD-local position. Off-screen points clamp to the edge (inside the safe area) when asked.</summary>
        bool Project(Vector3 world, Vector2 half, bool clampIfOff, out Vector2 screen, out bool clamped, out Vector2 dir)
        {
            clamped = false;
            dir = Vector2.down;
            Vector3 vp = cam.WorldToViewportPoint(world);
            bool on = vp.z > 0.1f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.12f && vp.y < 0.86f;
            if (on)
            {
                screen = new Vector2((vp.x - 0.5f) * half.x * 2f, (vp.y - 0.5f) * half.y * 2f);
                return true;
            }
            screen = Vector2.zero;
            if (!clampIfOff) return false;
            Vector3 local = cam.transform.InverseTransformPoint(world);
            Vector2 d = new Vector2(local.x, local.y);
            if (local.z < 0f) d.y = Mathf.Min(d.y, -0.2f);
            if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
            d.Normalize();
            float sx = (half.x - 120f) / Mathf.Max(0.001f, Mathf.Abs(d.x));
            float sy = (half.y - 150f) / Mathf.Max(0.001f, Mathf.Abs(d.y));
            screen = d * Mathf.Min(sx, sy);
            dir = d;
            clamped = true;
            return true;
        }

        void UpdateEdges(MatchStateController ms, float dt)
        {
            float boost = ms.painter != null && !Playtest.Greybox ? Mathf.Clamp01(ms.painter.SpeedBoostRemaining / 0.6f) : 0f;
            var sc = speedLines.color; sc.a = Mathf.Lerp(sc.a, boost * (0.42f + 0.12f * Mathf.Sin(Time.unscaledTime * 30f)), 1f - Mathf.Exp(-12f * dt)); speedLines.color = sc;
            speedLines.rectTransform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 23f));
            var rcol = rim.color; rcol.a = Mathf.Lerp(rcol.a, boost * 0.55f, 1f - Mathf.Exp(-10f * dt)); rim.color = rcol;
        }
    }
}
