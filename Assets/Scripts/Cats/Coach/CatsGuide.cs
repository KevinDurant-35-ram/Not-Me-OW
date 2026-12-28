using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats.Coach
{
    /// <summary>
    /// The first shift teaches itself: tear, why, distract him, strong claws, steal, build. No practice round, nothing is locked: a step is over as soon as somebody has done it, in any order.
    /// Says one card per cat through CatsCoach; danger (a chase, a friend in jail) always goes first. Off = CatsConfig.shiftLesson, then the old CatsLesson runs.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public class CatsGuide : MonoBehaviour
    {
        public enum Beat { Off, Tear, Why, Prank, Window, Theft, Bell }
        /// <summary>What the coach does with this cat now: the guide has a card, wants silence, or has nothing to say.</summary>
        public enum Word { Pass, Silent, Card }
        const string Key = "60sOfFun.guide"; const float WhyFor = 3.4f, HouseFor = 4.5f, BellFor = 5f;
        public static CatsGuide Instance { get; private set; }
        static bool testTaught, again;
        /// <summary>Somebody on this computer has been through the first shift. Labs have their own memory.</summary>
        public static bool Taught { get => Playtest.Automation ? testTaught : PlayerPrefs.GetInt(Key, 0) == 1; set { if (Playtest.Automation) testTaught = value; else { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); } } }
        /// <summary>The shifts teach, there is no separate lesson.</summary>
        public static bool Use => CatsConfig.I.shiftLesson && CatsConfig.I.house && CatsConfig.I.mischief && CatsHouse.Instance != null && CatsHouse.Instance.Kit != null && Mischief.Instance != null && Mischief.Instance.Kit != null;
        /// <summary>From the join screen: the next shift comes with the guide, and the hints start from nothing.</summary>
        public static void Again() { Taught = false; again = true; CatsCoach.Forget(); }

        public Beat Now { get; private set; }
        public float Since => Time.time - at;
        public static bool Busy => Instance != null && Instance.Now != Beat.Off;
        /// <summary>The round that is counting down will be a guided one.</summary>
        public static bool Due => Use && !Taught && CatsRound.Instance != null && !CatsRound.Instance.Headless && CatsHouse.On && CatsHouse.Day < CatsHouse.Days && (CatsHouse.Day == 0 || again);
        /// <summary>The theft has not been spoken of yet: nobody else mentions it either.</summary>
        public static bool Quiet => Instance != null && Instance.Now >= Beat.Tear && Instance.Now <= Beat.Prank && !Instance.H.Home;

        CatsRound R; float at; readonly float[] torn = new float[2]; bool opened, rung; PlayerCat leader; RectTransform goal; CatsHud hud;
        /// <summary>Square metres each cat tears first; two of them share a wall.</summary>
        float Enough => R.cats.Length > 1 ? 1f : 1.8f;
        /// <summary>He takes his time while they learn to tear.</summary>
        public static float Pace => Instance != null && Instance.Now >= Beat.Tear && Instance.Now <= Beat.Prank && !Instance.H.Home ? 0.4f : 1f;
        PainterBrain P => R.painter; CatsHouse H => CatsHouse.Instance; Mischief M => Mischief.Instance;

        void Awake() { Instance = this; R = GetComponent<CatsRound>(); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { R.PhaseChanged += OnPhase; CatsBus.Did += OnDid; Mischief.Opened += OnOpened; }
        void OnDisable() { R.PhaseChanged -= OnPhase; CatsBus.Did -= OnDid; Mischief.Opened -= OnOpened; }

        void OnPhase(CatsPhase p)
        {
            if (p == CatsPhase.Playing) { if (Due) { torn[0] = torn[1] = 0f; opened = rung = false; leader = null; Go(Beat.Tear); } return; }
            if (Now == Beat.Off) return; if (p == CatsPhase.Finale && H.Home) Learnt(); Go(Beat.Off);
        }
        void Finish() { Learnt(); Go(Beat.Off); }
        void Learnt() { Taught = true; again = false; }
        void Go(Beat b) { Now = b; at = Time.time; Goal(b == Beat.Why); if (b == Beat.Theft && !H.Home) H.SayWant(); }
        void OnDid(Feat f, PlayerCat c, float n) { if (Now != Beat.Off && f == Feat.Damage && c != null) torn[c.slot & 1] += n; }
        void OnOpened(Trick t) { if (Now != Beat.Off) opened = true; }

        void Update()
        {
            if (Now == Beat.Off || R.Paused || R.Phase != CatsPhase.Playing) return; float t = Since;
            // whoever does it before being told does not have to hear about it
            if (!rung && H.Home) { rung = true; Go(Beat.Bell); return; }
            if (Now < Beat.Window && opened) { Go(Beat.Window); return; }
            switch (Now)
            {
                case Beat.Tear:
                    Calm(); int done = 0; foreach (var c in R.cats) if (torn[c.slot & 1] >= Enough) done++;
                    if (done == R.cats.Length || done > 0 && t > 10f || torn[0] + torn[1] > Enough * R.cats.Length || t > 30f) Go(Beat.Why); break;
                case Beat.Why: Calm(); Bob(); if (t > WhyFor) Go(Beat.Prank); break;
                case Beat.Prank: if (H.Home && MatchStateController.Instance.TimeRemaining < 6f) Finish(); else if (t > 60f) Go(Beat.Theft); break;
                case Beat.Theft: if (t < HouseFor) Calm(); break;                    // he comes back from the door right past them: the first time it goes well
                case Beat.Window: if (!Mischief.Raging) { if (H.Home) Finish(); else Go(Beat.Theft); } break;
                case Beat.Bell: if (t > BellFor) { if (!opened && MatchStateController.Instance.TimeRemaining > 12f) Go(Beat.Prank); else Finish(); } break;        // the roll went first: the prank is still to be learnt
            }
        }

        /// <summary>The first paper is torn in peace: he works on and notices nothing.</summary>
        void Calm() { foreach (var c in R.cats) { c.Untouchable = Mathf.Max(c.Untouchable, Time.time + 0.5f); c.GuiltUntil = 0f; P.senses.seen01[c.slot] = 0f; } P.senses.HasNoise = false; }

        // ------------------------------------------------------------------ what this cat should hear
        CatToy toy;
        public Word Say(PlayerCat c)
        {
            switch (Now)
            {
                case Beat.Off: return Word.Pass;
                case Beat.Tear: return torn[c.slot & 1] < Enough ? Word.Card : Word.Silent;
                case Beat.Why: return Word.Card;
                case Beat.Prank:
                    if (P.State == PainterState.Answer) return Word.Card; toy = Bait(c); if (toy == null) return Word.Pass; if (c.Innocent || c.Paw.Loot != null) return Word.Pass;
                    if (leader == null || !leader.Free) foreach (var o in R.cats) if (o.Free && (leader == null || !leader.Free || Far(o, toy.Point) < Far(leader, toy.Point))) leader = o; return Word.Card;
                case Beat.Window: return R.cats.Length > 1 && CatsHouse.Calls && H.Loot != null && Nearest(H.Loot.transform.position) == c ? Word.Pass : Word.Card;      // two of them: one wrecks, the other one is already at the roll
                case Beat.Theft: if (c.Paw.Loot != null) return Word.Pass; if (Since < HouseFor) return Word.Card; if (CatsHouse.Calls) return Word.Pass; toy = CatsCoach.Fresh(c, out _, true); return toy != null && P.State == PainterState.Work && Since > HouseFor + 2f ? Word.Card : Word.Pass;
                default: return Word.Card;
            }
        }
        /// <summary>The bell first: one press, always at the same place, and he leaves the wall. If it rests, the paint.</summary>
        CatToy Bait(PlayerCat c) { if (!P.Reachable) return null; if (M.Bell != null && M.Bell.isActiveAndEnabled && M.Bell.CanUse(c)) return M.Bell; return M.Can != null && M.Can.isActiveAndEnabled && M.Can.CanUse(c) ? M.Can : null; }
        PlayerCat Nearest(Vector3 p) { PlayerCat best = null; foreach (var c in R.cats) if (c.Free && (best == null || Far(c, p) < Far(best, p))) best = c; return best; }
        static float Far(PlayerCat c, Vector3 p) => CatsCoach.Far(c, p);

        public void Show(PlayerCat c, FocusMarker m)
        {
            string paw = c.Input.Key(CatAction.Paw), use = c.Input.Key(CatAction.Use);
            switch (Now)
            {
                case Beat.Tear:
                    var z = CatsLesson.Wall(c); if (z == null) { m.Hide(); break; } bool near = z.DistanceTo(c.transform.position + Vector3.up * 0.28f) < 0.6f;
                    if (near) m.Set(CatsCoach.WallPoint(c, z), "claw", "Держи: дери обои", paw, c.color, torn[c.slot & 1] / Enough, wall: z.Normal); else m.Set(CatsCoach.WallPoint(c, z), "run", "Беги к обоям", CatsLesson.MoveKey(c.Input), c.color); break;
                case Beat.Why: m.Set(null, "roller", "Не дай ремонту дойти до 75%", null, CatsUi.Amber); break;
                case Beat.Prank:
                    if (P.State == PainterState.Answer) { AtWall(c, m, "Он уходит! Скорее к обоям", null); break; } if (toy == null) { m.Hide(); break; }
                    if (R.cats.Length > 1 && leader != c) { AtWall(c, m, "Друг отвлечёт его. Жди у обоев", null); break; }
                    m.Set(toy.Point, toy is ToyBell ? "door" : "bucket", toy is ToyBell ? "Позвони в дверь: он уйдёт" : "Подсунь ему розовую краску", use, CatsUi.Amber); CatsCoach.Highlight.Add(toy.gameObject); break;
                case Beat.Window: AtWall(c, m, "Когти сильнее! Дери!", paw); break;
                case Beat.Theft:
                    if (Since < HouseFor) { m.Set(H.HomeAt, "home", "Из его вещей будет ваш дом", null, CatsUi.Sage); break; } if (toy == null) { m.Hide(); break; }
                    m.Set(toy.Point, "door", "Отвлеки его и укради", use, CatsUi.Amber); CatsCoach.Highlight.Add(toy.gameObject); break;
                case Beat.Bell: AtWall(c, m, "Осталось мало! Не дай доделать!", null); break;
            }
        }
        static void AtWall(PlayerCat c, FocusMarker m, string text, string key) { var z = CatsCoach.NearestWall(c, 0.2f); m.Set(z != null ? CatsCoach.WallPoint(c, z) : (Vector3?)null, "claw", text, key, CatsUi.Amber, wall: z != null ? z.Normal : (Vector3?)null); }

        // ------------------------------------------------------------------ the arrow under the bar
        void Goal(bool on)
        {
            if (goal == null) { if (!on) return; if (hud == null) hud = FindAnyObjectByType<CatsHud>(); if (hud == null || hud.TopPanel == null) return; goal = CatsUi.Rect(hud.TopPanel, "GuideArrow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(131f, -46f), new Vector2(92f, 92f)); CatsUi.Img(goal, "ui_arrow", CatsUi.Amber); goal.localRotation = Quaternion.Euler(0f, 0f, 90f); var rim = goal.gameObject.AddComponent<UnityEngine.UI.Outline>(); rim.effectColor = CatsUi.Charcoal; rim.effectDistance = new Vector2(2.5f, -2.5f); }
            CatsUi.Show(goal, on);
        }
        void Bob() { if (goal != null) goal.anchoredPosition = new Vector2(131f, -46f - Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * 18f); }
    }
}
