using System.Collections;
using UnityEngine;

namespace SixtyFun.Cats.Coach
{
    /// <summary>
    /// The practice shift: the core loop once, in order, in the real flat. Run, tear, bluff, trap, (rescue,) steal, then straight into a real shift.
    /// One goal on screen at a time, nothing to read before doing, no clock, and the painter cannot catch anybody.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public class CatsLesson : MonoBehaviour
    {
        const string SeenKey = "60sOfFun.catsLesson";
        const float Enough = 2.2f, Wide = 2.4f;                          // m² of wallpaper per cat; metres
        public static float GiveUp = 45f;                                        // nobody gets stuck in a tutorial
        public static bool Seen { get => PlayerPrefs.GetInt(SeenKey, 0) == 1; set { PlayerPrefs.SetInt(SeenKey, value ? 1 : 0); PlayerPrefs.Save(); } }
        public static string Progress { get; private set; } = "";
        public static string Current { get; private set; } = "";

        CatsRound R; CatsHud hud; FocusMarker[] marks; Coroutine run;
        readonly bool[] done = new bool[2];
        readonly float[] torn = new float[2];
        bool fooled, trapped, rescued, stolen, hold;
        float lureUntil, lureT, puddleT; PlayerCat lurer; GluePuddle puddle;
        RectTransform goal; UnityEngine.UI.Image goalArrow;
        int step, steps;

        PainterBrain P => R.painter;
        static RenovationZone wall;

        /// <summary>The first wall must be a short run away (not the one behind the cats' backs) and freshly papered.</summary>
        public static void Prepare(PlayerCat c)
        {
            wall = null; float bd = float.MaxValue;
            foreach (var z in RenovationZone.All)
            {
                if (z == null || z.IsFloor || z.transform.lossyScale.x < Wide) continue;            // room for two cats, not a strip behind a bookcase
                Vector3 d = z.GetAttackPoint(c.transform.position) - c.transform.position; float up = Mathf.Abs(d.y); d.y = 0f;
                if (up > 1f || d.magnitude < 3.5f) continue;
                if (d.magnitude < bd) { bd = d.magnitude; wall = z; }
            }
            if (wall != null) wall.startsClean = true;
        }

        void Awake() { R = GetComponent<CatsRound>(); }
        void OnEnable() { R.PhaseChanged += OnPhase; CatsBus.Did += OnDid; CatsBus.Heard += OnHeard; }
        void OnDisable() { R.PhaseChanged -= OnPhase; CatsBus.Did -= OnDid; CatsBus.Heard -= OnHeard; }

        void OnPhase(CatsPhase p)
        {
            if (run != null) { StopCoroutine(run); run = null; Clear(); if (P.State == PainterState.Scripted && !R.Training) P.Script(false); }
            if (p == CatsPhase.Playing && R.Training) run = StartCoroutine(Run());
        }

        void Clear()
        {
            CatsCoach.Highlight.Clear(); Current = ""; hold = false; lureUntil = 0f;
            if (marks != null) foreach (var m in marks) m.Hide();
            if (hud != null && hud.Halves != null) foreach (var h in hud.Halves) h.MuteFriend = h.MuteInnocent = false;
            CatsUi.Show(goal, false);
        }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (!R.Training || c == null) return;
            switch (f)
            {
                case Feat.Damage: torn[c.slot & 1] += n; break;
                case Feat.Fooled: fooled = true; break;
                case Feat.Glued: trapped = true; break;
                case Feat.Rescued: rescued = true; break;
                case Feat.Stole: stolen = true; break;
            }
        }

        /// <summary>In the trap step a meow calls him to the far side of the puddle, so the walk there leads through it.</summary>
        void OnHeard(Vector3 at, float r, Noise n, PlayerCat by) { if (R.Training && n == Noise.Meow && Current == "trap" && Puddle()) { lureUntil = Time.time + 6f; lureT = 0f; lurer = by; } }

        bool Puddle()
        {
            if (puddle != null && puddle.Active) return true;
            if (Time.time < puddleT) return false;
            puddleT = Time.time + 0.25f; puddle = null;
            foreach (var g in FindObjectsByType<GluePuddle>(FindObjectsSortMode.None)) if (g.Active) puddle = g;
            return puddle != null;
        }

        void Update()
        {
            if (!R.Training || R.Phase != CatsPhase.Playing || R.Paused) return;
            MatchStateController.Instance.DebugSetTimeRemaining(MatchStateController.Balance.roundDuration);      // the clock stands still
            foreach (var c in R.cats) c.Untouchable = Time.time + 1f;
            if (Current != "bluff")                                      // no revenge for the last step in the middle of the next one
            {
                foreach (var c in R.cats) { c.GuiltUntil = 0f; P.senses.seen01[c.slot] = 0f; }
                if (Current != "trap") P.senses.HasNoise = false;
            }
            // he waits where he is while the cats are busy with something else: does not wander off, does not finish the flat
            if (hold && P.State != PainterState.Scripted && P.State != PainterState.Gagged) { P.Script(true); P.body.Clips.Play("Idle", 0.2f); }
            if (!hold && P.State == PainterState.Scripted) P.Script(false);
            if (P.State == PainterState.Scripted) P.body.Tick(Time.deltaTime);
            if (Time.time < lureUntil && P.Alert == 0 && puddle != null && (lureT -= Time.deltaTime) <= 0f)
            {
                lureT = 0.6f; Vector3 d = puddle.transform.position - P.transform.position; d.y = 0f;
                CatsBus.Hear(puddle.transform.position + d.normalized * 1.3f, 200f, Noise.Door, lurer);
            }
        }

        // ------------------------------------------------------------------ the lesson
        delegate void View(PlayerCat c, FocusMarker m);

        IEnumerator Run()
        {
            if (hud == null) hud = FindAnyObjectByType<CatsHud>();
            while (hud == null || hud.Halves == null) yield return null;
            if (marks == null)
            {
                marks = new[] { new FocusMarker(hud.Halves[0], R.allCats[0], 1.3f), new FocusMarker(hud.Halves[1], R.allCats[1], 1.3f) };
                goal = CatsUi.Rect(hud.TopPanel, "GoalArrow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(131f, -46f), new Vector2(92f, 92f));
                goalArrow = CatsUi.Img(goal, "ui_arrow", CatsUi.Amber); goal.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var rim = goal.gameObject.AddComponent<UnityEngine.UI.Outline>(); rim.effectColor = CatsUi.Charcoal; rim.effectDistance = new Vector2(2.5f, -2.5f);
            }
            Clear();
            CatsCoach.Forget();
            bool duo = R.cats.Length > 1; step = 0; steps = duo ? 6 : 5; Progress = "1/" + steps;
            fooled = trapped = rescued = stolen = false; torn[0] = torn[1] = 0f; puddle = null;
            hold = true;                                                 // first the hands, then the enemy
            yield return new WaitForSeconds(0.5f);

            yield return Step("run", (c, m) => { var z = Wall(c); m.Set(z != null ? CatsCoach.WallPoint(c, z) : (Vector3?)null, "run", "Беги к обоям", MoveKey(c.Input), c.color); },
                c => { var z = Wall(c); return z == null || z.DistanceTo(c.transform.position + Vector3.up * 0.28f) < 0.6f; });

            torn[0] = torn[1] = 0f;
            yield return Step("tear", (c, m) => { var z = Wall(c); m.Set(z != null ? CatsCoach.WallPoint(c, z) : (Vector3?)null, "claw", "Держи: дери обои", c.Input.Key(CatAction.Paw), c.color, torn[c.slot] / Enough, wall: z != null ? z.Normal : (Vector3?)null); },
                c => torn[c.slot] >= Enough || Wall(c) == null || wall != null && wall.Clean <= 0.12f && torn[c.slot] > 0.3f);

            // why: the bar. The only step without a task, so it is short
            Current = "goal"; CatsUi.Show(goal, true); AudioManager.Play(Sfx.CardFlip, null, 0.55f, 1.1f);
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                goal.anchoredPosition = new Vector2(131f, -46f - Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * 18f);
                foreach (var c in R.cats) marks[c.slot].Set(null, "roller", "Не дай ремонту дойти до 75%", null, CatsUi.Amber);
                yield return null;
            }
            CatsUi.Show(goal, false);

            hold = false; float call = 0f;
            yield return Step("bluff", (c, m) =>
            {
                call -= Time.deltaTime / R.cats.Length;
                if (call <= 0f && P.Alert == 0) { call = 1.5f; CatsBus.Hear(R.cats[0].transform.position, 400f, Noise.Meow, R.cats[0]); }
                hud.Halves[c.slot].MuteInnocent = true;
                if (P.Target == c) m.Set(null, "alert", "Он видел! Удирай за угол", null, CatsUi.Brick, 0f, false);
                else m.Set(null, "innocent", c.Innocent ? "Замри. Ты ни при чём" : "Он идёт! Держи: честные глаза", c.Innocent ? null : c.Input.Key(CatAction.Innocent), CatsUi.Amber, 0f, false);
            }, c => fooled |= c.Innocent && (P.State == PainterState.LookAround || P.State == PainterState.Doubt));

            var glue = FindAnyObjectByType<ToyGlue>(); trapped = false;
            if (glue != null)
                yield return Step("trap", (c, m) =>
                {
                    CatsCoach.Highlight.Clear(); hold = !Puddle();
                    if (Puddle()) m.Set(puddle.transform.position + Vector3.up * 0.2f, "meow", Time.time < lureUntil ? "Идёт прямо в клей…" : "Мяукни: заманишь его в клей", c.Input.Key(CatAction.Meow), CatsUi.Sage);
                    else if (glue.CanUse(c)) { CatsCoach.Highlight.Add(glue.gameObject); m.Set(glue.Point, "glue", "Разлей клей", c.Input.Key(CatAction.Use), CatsUi.Amber); }
                    else m.Set(null, "glue", "Клей сейчас нальётся", null, CatsUi.Amber);
                }, c => trapped);
            CatsCoach.Highlight.Clear();

            if (duo)
            {
                PlayerCat saver = R.cats[0], prey = R.cats[1]; hold = true; SandboxAppliance jail = null; rescued = false;
                while (P.State == PainterState.Gagged) yield return null;
                yield return Step("rescue", (c, m) =>
                {
                    if (!prey.Jailed && !rescued && prey.Free)
                    {
                        jail = Nearest(saver); if (jail == null) { rescued = true; return; }
                        prey.Seize(P.body.CarrySocket); jail.Accept(prey, false);
                    }
                    if (jail == null) return;
                    if (!rescued && prey.Jailed) jail.KeepFor(3f);
                    CatsCoach.Highlight.Clear(); CatsCoach.Highlight.Add(jail.gameObject);
                    hud.Halves[c.slot].MuteFriend = true;
                    if (c == saver) m.Set(jail.DunkPoint + Vector3.up * 0.3f, "rescue", "Держи: вытащи друга", c.Input.Key(CatAction.Use), CatsUi.Sage, c.Paw.RescueProgress);
                    else m.Set(null, "caught", "Попался! Друг тебя вытащит", null, CatsUi.Brick);
                }, c => rescued);
                if (prey.Jailed && jail != null) jail.Release();
                CatsCoach.Highlight.Clear();
            }

            stolen = false; hold = false;
            yield return Step("steal", (c, m) => m.Set(P.Alert > 0 ? (Vector3?)null : P.HeadPoint, "roller", P.RollerExposed ? "Стащи валик у маляра" : "Дождись, пока он красит", P.RollerExposed ? c.Input.Key(CatAction.Use) : null, CatsUi.Amber), c => { hold |= stolen && CatsConfig.I.lessonAttic; return stolen; });                    // he stands there with empty hands while they are told where the things go

            // what the stolen things are for; the first shift then plays it in earnest, with the clock standing still
            if (CatsConfig.I.lessonAttic && CatsConfig.I.house && CatsHouse.Instance != null && CatsHouse.Instance.House != null)
            {
                Current = "attic"; AudioManager.Play(Sfx.CardFlip, null, 0.55f, 1.1f);
                for (float t = 0f; t < 4.2f; t += Time.deltaTime)
                {
                    foreach (var c in R.cats) marks[c.slot].Set(CatsHouse.Instance.HomeAt, "home", "Его вещи неси на чердак!", null, CatsUi.Sage);
                    yield return null;
                }
            }

            Current = "end"; Seen = true;
            foreach (var c in R.cats) { marks[c.slot].Hide(); JuiceVfxPool.Play(Vfx.Confetti, c.Mid + Vector3.up * 0.8f); }
            AudioManager.Play(Sfx.Fanfare, null, 0.8f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                foreach (var c in R.cats) marks[c.slot].Set(null, "trophy", "Всё умеешь. Теперь всерьёз!", null, CatsUi.Sage);
                yield return null;
            }
            run = null; Clear();
            R.Begin();
        }

        /// <summary>One goal for everybody; whoever is ready sees a check mark and waits for the friend.</summary>
        IEnumerator Step(string id, View view, System.Func<PlayerCat, bool> ok)
        {
            Current = id; Progress = ++step + "/" + steps; done[0] = done[1] = false;
            foreach (var c in R.cats) marks[c.slot].Fresh();
            float left = GiveUp;
            while (true)
            {
                bool all = true;
                foreach (var c in R.cats)
                {
                    var m = marks[c.slot];
                    if (!done[c.slot] && ok(c)) { done[c.slot] = true; m.Praise(R.cats.Length > 1 ? "Есть!" : "Отлично!", true); }
                    if (!done[c.slot]) { all = false; view(c, m); }
                    else if (m.Praising) m.TickPraise();
                    else { m.Hide(); m.Set(null, "check", "Ждём друга", null, CatsUi.Sage); }
                }
                left -= Time.deltaTime;
                if (all || left <= 0f) break;
                yield return null;
            }
            for (float t = 0f; t < 0.95f; t += Time.deltaTime) { foreach (var c in R.cats) if (marks[c.slot].Praising) marks[c.slot].TickPraise(); else marks[c.slot].Hide(); yield return null; }
            foreach (var h in hud.Halves) h.MuteFriend = h.MuteInnocent = false;
        }

        public static RenovationZone Wall(PlayerCat c) => wall != null && wall.Clean > 0.12f ? wall : CatsCoach.NearestWall(c, 0.12f);

        static SandboxAppliance Nearest(PlayerCat c)
        {
            SandboxAppliance best = null; float bd = float.MaxValue;
            foreach (var a in SandboxAppliance.All)
            {
                if (a == null || a.Occupant != null || a is ChandelierFan) continue;
                float d = Vector3.Distance(a.transform.position, c.transform.position); if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        public static string MoveKey(ICatInput i) => i is KeyboardMouseInput ? "WASD" : i is ArrowsInput ? Loc.T("Стрелки") : Loc.T("Левый стик");
    }
}
