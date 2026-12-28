using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// Interactive "Training Day": a guided, clock-free walkthrough of every core verb with scripted pests.
    /// Each step shows a big objective card (title, one-line instruction, keycap glyphs), a bouncing world arrow on the
    /// target, and checks completion from real gameplay state (no fake triggers). If the player fumbles (cat dries off,
    /// wriggles free) it gently steps back. Finishing marks the tutorial done and drops straight into a shift.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        class Step
        {
            public string title, body, marker;
            public string[] keys;
            public Func<Transform> target;
            public Vector3 offset;
            public Action enter;
            public Func<bool> done;
            public Func<bool> fail;
            public int failTo = -1;
            public string failMsg;
        }

        public static TutorialController Instance { get; private set; }
        public bool Active { get; private set; }
        public int StepIndex { get; private set; }
        public int StepCount => steps.Count;
        public string CurrentTitle => Active && StepIndex < steps.Count ? steps[StepIndex].title : null;

        readonly List<Step> steps = new List<Step>();
        readonly Dictionary<PestBaseAI, PestIntent> intents = new Dictionary<PestBaseAI, PestIntent>();
        readonly List<KeyValuePair<PestBaseAI, float>> pendingOffstage = new List<KeyValuePair<PestBaseAI, float>>();
        float completeDelay = -1f, panelAnim;

        MatchStateController ms;
        PainterController painter;
        PestGrabSystem grab;
        CatPestAI cat;
        BirdPestAI bird;
        MousePestAI mouse;
        RenovationZone zone;
        WashingMachine washer;
        WindowLatch window;
        SupplyStack supply;
        Transform livingMarker;
        PainterGadgets gadgets;
        WorkSpot nailSpot;
        BootKickController kick;
        int kickBase, shakeBase;

        // UI
        CanvasGroup panel;
        RectTransform panelRt, keysRow;
        Text header, title, body, footer;
        Image check;
        readonly List<GameObject> keyObjs = new List<GameObject>();
        RectTransform dots;
        readonly List<Image> dotImgs = new List<Image>();
        float checkT = -1f;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { GameEventBus.Subscribe<PhaseChangedEvent>(OnPhase); }
        void OnDisable() { GameEventBus.Unsubscribe<PhaseChangedEvent>(OnPhase); }

        void OnPhase(PhaseChangedEvent e)
        {
            if (e.phase == MatchPhase.Tutorial) Begin();
            else if (Active) End();
        }

        public PestIntent GetIntent(PestBaseAI p) => intents.TryGetValue(p, out var i) ? i : new PestIntent { type = PestIntentType.Idle };

        // ==================================================================== lifecycle
        void Resolve()
        {
            ms = MatchStateController.Instance;
            painter = ms != null ? ms.painter : null;
            grab = painter != null ? painter.GetComponent<PestGrabSystem>() : null;
            gadgets = painter != null ? painter.GetComponent<PainterGadgets>() : null;
            kick = painter != null ? painter.GetComponent<BootKickController>() : null;
            cat = FindAnyObjectByType<CatPestAI>();
            bird = FindAnyObjectByType<BirdPestAI>();
            mouse = null;
            if (ms != null) foreach (var p in ms.Pests) if (p is MousePestAI m && !m.isDecoy) mouse = m;
            zone = null;
            // the tutorial wall: the first dirty WALLPAPER wall of the living room (both maps have one)
            foreach (var z in RenovationZone.All)
                if (z.room == RoomId.Living && z.surface == ZoneSurface.Wallpaper && !z.startsClean && (zone == null || string.CompareOrdinal(z.zoneId, zone.zoneId) < 0)) zone = z;
            washer = FindAnyObjectByType<WashingMachine>();
            window = null;
            foreach (var w in WindowLatch.All) if (w.room == RoomId.Living) window = w;
            supply = SupplyStack.Instance;
            var room = ApartmentRoom.Get(RoomId.Living);
            if (livingMarker == null) livingMarker = new GameObject("TutorialMarker_Living").transform;
            if (MapInfo.Instance != null && MapInfo.Instance.tutorialMarker != null) livingMarker.position = MapInfo.Instance.tutorialMarker.position;
            else if (room != null) livingMarker.position = room.transform.position + new Vector3(1.6f, 0f, 0f);
        }

        void Begin()
        {
            Resolve();
            if (ms == null || painter == null || cat == null || zone == null) { Debug.LogWarning("[60s] Tutorial could not resolve its scene references."); return; }
            BuildSteps();
            if (panel == null) BuildUi();
            Active = true;
            intents.Clear();
            pendingOffstage.Clear();
            if (grab != null) grab.holdTimeMultiplier = 3f;
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);
            if (window != null && !window.IsOpen) window.SetOpen(true);
            UiKit.Show(panel, true);
            GoTo(0);
        }

        void End()
        {
            Active = false;
            completeDelay = -1f;
            if (grab != null) grab.holdTimeMultiplier = 1f;
            WorldHintHud.Instance?.ClearPrimary();
            if (panel != null) UiKit.Show(panel, false);
        }

        void BuildSteps()
        {
            steps.Clear();
            steps.Add(new Step
            {
                title = "WELCOME, PAINTER!", body = "Walk into the LIVING ROOM. Look around with the mouse.", keys = new[] { "W", "A", "S", "D", "SHIFT" },
                target = () => livingMarker, offset = Vector3.up * 1.4f, marker = "LIVING ROOM",
                done = () => painter.CurrentRoom == RoomId.Living,
            });
            if (RenovationZone.Simple)
                steps.Add(new Step
                {
                    title = "RENOVATE!", body = "Hold LMB on the wall. Your tool picks itself: wallpaper slaps up strip by strip.", keys = new[] { "LMB" },
                    target = () => zone.transform, offset = Vector3.up * 0.4f, marker = "HOLD LMB",
                    done = () => zone.IsFinished,
                });
            else
            {
            steps.Add(new Step
            {
                title = "BASE COAT", body = "Wallpaper goes up in two stages. First hold LMB to ROLL a base coat over the WHOLE wall.", keys = new[] { "LMB" },
                target = () => zone.transform, offset = Vector3.up * 0.4f, marker = "ROLL THE BASE",
                done = () => zone.StageADone,
            });
            steps.Add(new Step
            {
                title = "HANG THE WALLPAPER", body = "Now the paste brush: keep holding LMB and the wallpaper strips slap on one by one.", keys = new[] { "LMB" },
                target = () => zone.transform, offset = Vector3.up * 0.4f, marker = "HANG STRIPS",
                done = () => zone.IsFinished,
            });
            }
            int sprayStep = steps.Count;
            steps.Add(new Step
            {
                title = "PEST ALERT!", body = "The CAT is clawing your fresh wall! Soak it with the water spray (RMB). A soaked pest is STOPPED.", keys = new[] { "RMB" },
                target = () => cat.transform, offset = Vector3.up * 0.7f, marker = "SPRAY IT!",
                enter = () =>
                {
                    gadgets?.Select(LeftItem.Spray);
                    if (cat.State == PestState.Offstage) cat.ReturnNow(zone.GetAttackPoint(zone.transform.position) + zone.Normal * 1.2f);
                    intents[cat] = new PestIntent { type = PestIntentType.Sabotage, zone = zone };
                },
                done = () => cat.State == PestState.Stunned || cat.State == PestState.Stuck,
            });
            steps.Add(new Step
            {
                title = "GRAB IT!", body = "Stopped is not solved: its damage is still held hostage! Walk up and press E to grab the cat.", keys = new[] { "E" },
                target = () => cat.transform, offset = Vector3.up * 0.7f, marker = "[E] GRAB!",
                done = () => grab != null && grab.Holding,
                fail = () => !cat.IsVulnerable && (grab == null || !grab.Holding), failTo = sprayStep, failMsg = "IT DRIED OFF — SPRAY IT AGAIN!",
            });
            steps.Add(new Step
            {
                title = "DUNK IT!", body = "Carry it to the washer and press E: a TIME-OUT undoes 100% of its damage AND gives you a speed boost! Watch the 4s ring.", keys = new[] { "E" },
                target = () => washer != null ? washer.transform : null, offset = Vector3.up * 1.15f, marker = "DUNK = 100%",
                done = () => cat.State == PestState.InAppliance,
                fail = () => (grab == null || !grab.Holding) && cat.State != PestState.InAppliance && cat.State != PestState.Thrown && cat.State != PestState.Offstage,
                failTo = sprayStep, failMsg = "IT WRIGGLED FREE — SPRAY AND GRAB AGAIN!",
            });
            steps.Add(new Step
            {
                title = "SPOT-FIX", body = "Clawed areas repair 2.2× faster than fresh work. Fix the damaged panel!", keys = new[] { "LMB" },
                target = () => zone.transform, offset = Vector3.up * 0.4f, marker = "FIX! ×2.2",
                enter = () => { intents[cat] = new PestIntent { type = PestIntentType.Idle }; },
                done = () => zone.IsFinished && zone.Damage < 0.01f,
            });
            int kickStep = steps.Count;
            steps.Add(new Step
            {
                title = "SLAP SHOT!", body = "It's back! Press F (or middle mouse): the mop stick slaps it across the flat like a puck. A floor landing only STUNS it.", keys = new[] { "F" },
                target = () => cat.transform, offset = Vector3.up * 0.7f, marker = "[F] SLAP IT!",
                enter = () =>
                {
                    kickBase = cat.TimesKicked;
                    gadgets?.Select(LeftItem.Spray);
                    if (cat.CurrentAppliance != null) cat.CurrentAppliance.Release();
                    Vector3 p = painter.transform.position + painter.transform.forward * 2.2f;
                    cat.ReturnNow(p);
                    intents[cat] = new PestIntent { type = PestIntentType.Sabotage, zone = zone };
                    kick?.DebugResetCooldown();
                },
                done = () => cat.TimesKicked > kickBase,
            });
            steps.Add(new Step
            {
                title = "SHAKE OR DUNK?", body = "Grab the dizzy cat (E). SHAKE it (E anywhere): quick, only 50% back. TIME-OUT (E at an appliance): 100% back + speed!", keys = new[] { "E" },
                target = () => grab != null && grab.Holding && washer != null ? washer.transform : cat.transform,
                offset = Vector3.up * 0.9f, marker = "SHAKE 50% · DUNK 100%",
                enter = () => { shakeBase = cat.TimesShaken; intents[cat] = new PestIntent { type = PestIntentType.Idle }; },
                done = () => cat.TimesShaken > shakeBase || cat.State == PestState.InAppliance || cat.State == PestState.Offstage,
                fail = () => cat.State == PestState.Active && (grab == null || !grab.Holding), failTo = kickStep, failMsg = "IT SHOOK IT OFF — KICK IT AGAIN!",
            });
            steps.Add(new Step
            {
                title = "WINDOWS", body = "A PIGEON wants in! Hold E on the open living-room window to latch it shut.", keys = new[] { "E" },
                target = () => window != null ? window.transform : null, offset = Vector3.up * 1.9f, marker = "HOLD [E] LATCH",
                enter = () =>
                {
                    Offstage(cat, 1.2f);
                    if (window != null && !window.IsOpen) window.SetOpen(true);
                    if (bird != null) { bird.EnterFromWindow(window, 5f); intents[bird] = new PestIntent { type = PestIntentType.Idle }; }
                },
                done = () => window == null || !window.IsOpen,
            });
            steps.Add(new Step
            {
                title = "SUPPLIES", body = "The MOUSE chewed your supplies: -50% speed! Hold E on the supply stack to tape it.", keys = new[] { "E" },
                target = () => supply != null ? supply.transform : null, offset = Vector3.up * 1.0f, marker = "HOLD [E] TAPE",
                enter = () =>
                {
                    if (bird != null) Offstage(bird, 0.5f);
                    if (mouse != null && supply != null)
                    {
                        mouse.ReturnNow(supply.chewPoint != null ? supply.chewPoint.position : supply.transform.position);
                        intents[mouse] = new PestIntent { type = PestIntentType.ChewSupply };
                        Offstage(mouse, 2.2f);
                    }
                    supply?.Chew(3f);
                },
                done = () => supply == null || !supply.Chewed,
            });
            if (!RenovationZone.Simple)
            steps.Add(new Step
            {
                title = "HAMMER TIME", body = "Floors and walls have WORK SPOTS: click LMB to hammer loose NAILS flush (hold LMB on wall CRACKS to fill them). Hammer one loose nail flush!", keys = new[] { "LMB" },
                target = () => nailSpot != null ? nailSpot.transform : null, offset = Vector3.up * 0.35f, marker = "HAMMER ME",
                enter = () => { nailSpot = NearestNail(); },
                done = () => nailSpot == null || nailSpot.Done,
            });
            steps.Add(new Step
            {
                title = "YOU'RE READY!", body = "60s per shift, 75%+ at the bell. STOP a raider, then CASH IN: dunk, door or window = 100% back + speed. Shake = 50%.",
                keys = new[] { "SPACE" }, target = () => null, marker = null,
                done = () => false,
            });
        }

        WorkSpot NearestNail()
        {
            WorkSpot best = null;
            float bd = float.MaxValue;
            foreach (var s in WorkSpot.All)
            {
                if (s == null || s.kind != SpotKind.Nail || !s.Workable) continue;
                float d = (s.transform.position - painter.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        void Offstage(PestBaseAI p, float after) => pendingOffstage.Add(new KeyValuePair<PestBaseAI, float>(p, Time.time + after));

        void GoTo(int i)
        {
            StepIndex = Mathf.Clamp(i, 0, steps.Count - 1);
            var s = steps[StepIndex];
            s.enter?.Invoke();
            panelAnim = 0f;
            header.text = "TRAINING · STEP " + (StepIndex + 1) + " / " + steps.Count;
            title.text = s.title;
            body.text = s.body;
            footer.text = StepIndex == steps.Count - 1 ? "[SPACE] START YOUR FIRST SHIFT     [ESC] MAIN MENU" : "[ESC] LEAVE TRAINING";
            BuildKeys(s.keys);
            for (int k = 0; k < dotImgs.Count; k++) dotImgs[k].gameObject.SetActive(k < steps.Count);
            for (int k = 0; k < dotImgs.Count; k++) dotImgs[k].color = k < StepIndex ? UiSpritePainter.Mint : k == StepIndex ? UiSpritePainter.Mustard : new Color(1, 1, 1, 0.25f);
            var tgt = s.target?.Invoke();
            if (tgt != null && s.marker != null) WorldHintHud.Instance?.SetPrimary(tgt, s.marker, s.offset);
            else WorldHintHud.Instance?.ClearPrimary();
            AudioManager.Play(Sfx.CardFlip, null, 0.8f);
        }

        void Complete()
        {
            AudioManager.Play(Sfx.ChimeComplete, null, 0.9f);
            GameEventBus.Banner("NICE!", UiSpritePainter.Mint, 1.1f);
            var tgt = steps[StepIndex].target?.Invoke();
            if (tgt != null) JuiceVfxPool.Play(Vfx.Confetti, tgt.position + steps[StepIndex].offset * 0.6f);
            checkT = 0f;
            completeDelay = 1.1f;
            WorldHintHud.Instance?.ClearPrimary();
        }

        public void Finish()
        {
            MatchStateController.TutorialCompleted = true;
            End();
            ms?.StartMatch(4, true);
        }

        /// <summary>Test hook: jump to a step.</summary>
        public void DebugGoTo(int i) { if (Active) { completeDelay = -1f; GoTo(i); } }

        void Update()
        {
            if (!Active || ms == null) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = pendingOffstage.Count - 1; i >= 0; i--)
            {
                if (Time.time < pendingOffstage[i].Value) continue;
                var p = pendingOffstage[i].Key;
                if (p != null && p.IsActiveInWorld) { JuiceVfxPool.Play(Vfx.DustPuff, p.transform.position, Quaternion.identity, null, 0.8f); p.SendOffstage(9999f); }
                pendingOffstage.RemoveAt(i);
            }
            var s = steps[StepIndex];
            if (s.title == "RENOVATE!" || s.title == "SPOT-FIX") zone.Highlight = 0.6f + Mathf.Sin(Time.time * 6f) * 0.4f;
            var tgt = s.target?.Invoke();
            if (tgt != null && s.marker != null && completeDelay < 0f) WorldHintHud.Instance?.SetPrimary(tgt, s.marker, s.offset);

            panelAnim = Mathf.Min(1f, panelAnim + dt * 4f);
            float k = 1f - Mathf.Pow(1f - panelAnim, 3f);
            panelRt.anchoredPosition = new Vector2(Mathf.Lerp(-420f, 330f, k), 40f);
            if (checkT >= 0f)
            {
                checkT += dt;
                check.gameObject.SetActive(true);
                check.rectTransform.localScale = Vector3.one * (checkT < 0.18f ? Mathf.Lerp(2.2f, 1f, checkT / 0.18f) : 1f);
                if (checkT > 1f) { checkT = -1f; check.gameObject.SetActive(false); }
            }

            if (completeDelay >= 0f)
            {
                completeDelay -= dt;
                if (completeDelay < 0f && StepIndex + 1 < steps.Count) GoTo(StepIndex + 1);
                return;
            }
            if (StepIndex == steps.Count - 1)
            {
                var cmd = ms.Input != null ? ms.Input.Read() : default;
                if (cmd.continuePressed) Finish();
                return;
            }
            if (s.done()) { Complete(); return; }
            if (s.fail != null && s.fail())
            {
                GameEventBus.Banner(s.failMsg, UiSpritePainter.Coral, 0.9f);
                GoTo(s.failTo);
            }
        }

        // ==================================================================== UI
        void BuildUi()
        {
            var ui = FindAnyObjectByType<StylizedUiController>();
            if (ui == null || ui.Canvas == null) return;
            var rootRt = UiKit.Stretch("TutorialLayer", ui.Canvas.transform);
            panel = rootRt.gameObject.AddComponent<CanvasGroup>();
            panel.blocksRaycasts = false;
            var bg = UiKit.Img(rootRt, "panel_dark", Color.white, new Vector2(0f, 0.5f), new Vector2(300, 10), new Vector2(560, 320), "ObjectiveCard");
            panelRt = bg.rectTransform;
            UiKit.Img(panelRt, "card_frame", new Color(1f, 0.85f, 0.45f, 0.14f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(552, 312), "Glow");
            header = UiKit.Txt(panelRt, "TRAINING", 18, UiSpritePainter.Mustard, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(190, -30), new Vector2(340, 26));
            title = UiKit.Txt(panelRt, "", 40, UiSpritePainter.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(275, -72), new Vector2(510, 50));
            body = UiKit.Txt(panelRt, "", 22, UiSpritePainter.Cream, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(275, -145), new Vector2(510, 96), false);
            keysRow = UiKit.Rect("Keys", panelRt, new Vector2(0f, 0f), new Vector2(26, 84), new Vector2(510, 60), new Vector2(0f, 0.5f));
            footer = UiKit.Txt(panelRt, "", 16, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(275, 24), new Vector2(510, 24), false);
            check = UiKit.Img(panelRt, "check", Color.white, new Vector2(1f, 1f), new Vector2(-46, -46), new Vector2(90, 90), "Check");
            check.gameObject.SetActive(false);
            dots = UiKit.Rect("Dots", panelRt, new Vector2(1f, 1f), new Vector2(-150, -30), new Vector2(240, 16));
            for (int i = 0; i < 14; i++)
                dotImgs.Add(UiKit.Img(dots, "circle", Color.white, new Vector2(0f, 0.5f), new Vector2(i * 17 + 8, 0), new Vector2(12, 12), "Dot" + i));
            UiKit.Show(panel, false);
        }

        void BuildKeys(string[] keys)
        {
            foreach (var o in keyObjs) if (o != null) Destroy(o);
            keyObjs.Clear();
            if (keys == null) return;
            float x = 0f;
            foreach (var k in keys)
            {
                bool mouseKey = k == "LMB" || k == "RMB";
                float w = mouseKey ? 70f : Mathf.Max(64f, 26f + k.Length * 20f);
                var cap = UiKit.Img(keysRow, mouseKey ? (k == "LMB" ? "mouse_l" : "mouse_r") : "key", Color.white, new Vector2(0f, 0.5f), new Vector2(x + w * 0.5f, 0f), new Vector2(w, mouseKey ? 70f : 64f), "Key_" + k);
                if (!mouseKey) UiKit.Txt(cap.transform, k, k.Length > 2 ? 22 : 30, UiSpritePainter.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(w, 50), false);
                else UiKit.Txt(cap.transform, k, 16, UiSpritePainter.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, -12), new Vector2(80, 24), true);
                keyObjs.Add(cap.gameObject);
                x += w + 12f;
            }
        }
    }
}
