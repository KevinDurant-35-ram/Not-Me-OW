using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats.Coach
{
    /// <summary>
    /// Hints during a real shift. Rules that keep the attention on the game:
    /// one hint per player at a time; urgent beats useful; it appears only when the player is stuck or in trouble;
    /// what the player has done three times is never explained again; pauses between hints.
    /// Attaches itself next to CatsRound, the scene does not know about it.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public class CatsCoach : MonoBehaviour
    {
        public enum Topic { None, Haul, Grab, Rescue, Flee, Bluff, Lead, Stale, Rage, Steal, Prank, Trick, Scratch }
        const int Known = 3;
        const float MinShow = 1.6f, Gap = 2.5f, StuckFirst = 1.2f, StuckNew = 4f, StuckKnown = 9f, Danger = 0.6f;

        /// <summary>Objects that glow because a hint or the lesson points at them.</summary>
        public static readonly HashSet<GameObject> Highlight = new HashSet<GameObject>();

        class Mind
        {
            public PlayerCat cat; public FocusMarker mark; public Topic topic; public float since, quietUntil, usefulAt, damage;
            public CatToy toy; public bool loaf; public CatsGuide.Beat beat; public RenovationZone wall; public float think;
        }

        readonly Mind[] minds = new Mind[2];
        CatsRound R; CatsHud hud; CatsLesson lesson; CatsGuide guide; bool on; float staleUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded;
            Attach();
        }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach()
        {
            Highlight.Clear();
            var r = FindAnyObjectByType<CatsRound>(); if (r == null || r.GetComponent<CatsCoach>() != null) return;
            r.gameObject.AddComponent<CatsLesson>(); r.gameObject.AddComponent<CatsGuide>(); r.gameObject.AddComponent<CatsCoach>();
            if (CoachSmoke.Folder != null) r.gameObject.AddComponent<CoachSmoke>();
        }

        // ------------------------------------------------------------------ what the players already know
        static string Name(Topic t) => "60sOfFun.coach." + t;
        static int Skill(Topic t) => PlayerPrefs.GetInt(Name(t), 0);
        static void Learn(Topic t) { int n = Skill(t); if (n < Known) PlayerPrefs.SetInt(Name(t), n + 1); }
        public static void Forget() { foreach (Topic t in System.Enum.GetValues(typeof(Topic))) PlayerPrefs.DeleteKey(Name(t)); foreach (Trick t in System.Enum.GetValues(typeof(Trick))) PlayerPrefs.DeleteKey(TrickName(t)); tried.Clear(); }
        // pranks they have pulled off at least once: only the others are suggested
        static readonly HashSet<Trick> tried = new HashSet<Trick>(); static string TrickName(Trick t) => "60sOfFun.coach.trick." + t;
        static bool Tried(Trick t) => tried.Contains(t) || !Playtest.Automation && PlayerPrefs.GetInt(TrickName(t), 0) == 1;
        void OnOpened(Trick t) { if (!on) return; tried.Add(t); if (!Playtest.Automation) PlayerPrefs.SetInt(TrickName(t), 1); foreach (var m in minds) if (m != null && m.topic == Topic.Trick) Drop(m, 0f); }
        void OnClosed(float cost) { if (on) Learn(Topic.Rage); }
        void OnStale(Trick t) { if (on && Skill(Topic.Stale) < 2 && Time.time > staleUntil) { Learn(Topic.Stale); staleUntil = Time.time + 3.2f; } }

        void Awake() { R = GetComponent<CatsRound>(); lesson = GetComponent<CatsLesson>(); guide = GetComponent<CatsGuide>(); }
        void OnEnable() { CatsBus.Did += OnDid; Mischief.Opened += OnOpened; Mischief.Closed += OnClosed; Mischief.Stale += OnStale; }
        void OnDisable() { CatsBus.Did -= OnDid; Mischief.Opened -= OnOpened; Mischief.Closed -= OnClosed; Mischief.Stale -= OnStale; Highlight.Clear(); }
        void Start() { hud = FindAnyObjectByType<CatsHud>(); R.Pranks.Completed += OnPrank; }
        void OnDestroy() { if (R != null && R.Pranks != null) R.Pranks.Completed -= OnPrank; }

        Mind Of(PlayerCat c) { foreach (var m in minds) if (m != null && m.cat == c) return m; return null; }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (!on) return;
            var m = Of(c); if (m == null) return;
            if (f != Feat.Caught && f != Feat.Sprayed) m.usefulAt = Time.time;
            switch (f)
            {
                case Feat.Damage: m.damage += n; if (m.topic == Topic.Scratch && m.damage > 0.8f) Done(m, "Так его!"); break;
                case Feat.Rescued: Done(m, "Спас!", Topic.Rescue); break;
                case Feat.Escaped: case Feat.Vent: Done(m, "Ушёл!", Topic.Flee); break;
                case Feat.Fooled: Done(m, "Поверил!", Topic.Bluff); break;
                case Feat.Stole: Done(m, "Валик твой!", Topic.Steal); break;
                case Feat.Housed: Done(m, "Наше!", Topic.Haul); break;
            }
        }

        void OnPrank(PrankList.Prank p) { if (on) foreach (var m in minds) if (m != null && m.topic == Topic.Prank) { Learn(Topic.Prank); Drop(m, Gap); } }

        /// <summary>The skill counts even without a hint; the praise shows only as an answer to one.</summary>
        void Done(Mind m, string praise, Topic t = Topic.Scratch)
        {
            Learn(t);
            if (m.topic != t) return;
            m.mark.Praise(praise, false); Drop(m, Gap);
        }

        void Drop(Mind m, float quiet) { m.topic = Topic.None; m.quietUntil = Time.time + quiet; m.toy = null; }

        // ------------------------------------------------------------------ tick
        void LateUpdate()
        {
            if (hud == null || hud.Halves == null) return;
            bool want = R.Phase == CatsPhase.Playing && !R.Training && !R.Headless;
            if (want != on)
            {
                on = want; Highlight.Clear();
                foreach (var h in hud.Halves) h.MuteFriend = h.MuteInnocent = false;
                for (int i = 0; i < 2; i++)
                {
                    if (minds[i] == null) minds[i] = new Mind { cat = R.allCats[i], mark = new FocusMarker(hud.Halves[i], R.allCats[i], 1f) };
                    var m = minds[i]; m.topic = Topic.None; m.mark.Hide(); m.usefulAt = Time.time; m.quietUntil = Time.time + 1f; m.toy = null; m.wall = null;
                }
                if (!on) PlayerPrefs.Save();
            }
            if (!on) return;
            Highlight.Clear();
            foreach (var m in minds)
            {
                if (R.Paused || !m.cat.gameObject.activeSelf) { m.mark.Hide(); continue; }
                Tick(m);
            }
        }

        void Tick(Mind m)
        {
            var half = hud.Halves[m.cat.slot];
            var t = Choose(m);
            bool urgent = t != Topic.None && (t < Topic.Steal);
            bool keep = m.topic != Topic.None && Time.time - m.since < MinShow && t != Topic.None && t > m.topic;
            if (t != m.topic && !keep)
            {
                if (t != Topic.None && !urgent && Time.time < m.quietUntil) t = Topic.None;
                if (t == Topic.None && m.topic != Topic.None) m.quietUntil = Mathf.Max(m.quietUntil, Time.time + Gap);
                m.topic = t; m.since = Time.time; m.damage = 0f;
                if (t != Topic.None) m.mark.Fresh();
            }
            half.MuteFriend = m.topic == Topic.Rescue; half.MuteInnocent = m.topic == Topic.Bluff;
            if (m.topic == Topic.None) { if (m.mark.Praising) m.mark.TickPraise(); else m.mark.Hide(); return; }
            Show(m);
        }

        /// <summary>Somebody who has never done it is shown at once, a learner after a pause, the rest only when really stuck.</summary>
        static float Wait(Topic t) { int s = Skill(t); return s == 0 ? StuckFirst : s < Known ? StuckNew : StuckKnown; }

        /// <summary>The single most important thing for this cat right now.</summary>
        Topic Choose(Mind m)
        {
            var c = m.cat; var p = R.painter;
            if (!c.Free || c.Input == null) return Topic.None;
            float near = Vector3.Distance(p.transform.position, c.transform.position); var h = CatsHouse.On ? CatsHouse.Instance : null;
            if (h != null && c.Paw.Loot != null && c.Paw.Loot == h.Loot && h.HasThing && !h.Home) { m.usefulAt = Time.time; return Topic.Haul; }
            if (p.Target == c && p.Alert == 2) { m.usefulAt = Time.time; return Skill(Topic.Flee) < Known ? Topic.Flee : Topic.None; }
            var f = R.FriendOf(c);
            if (f != null && f.Jailed && f.CurrentAppliance != null) return Topic.Rescue;
            var word = guide != null ? guide.Say(c) : CatsGuide.Word.Pass; if (word != CatsGuide.Word.Pass) { m.usefulAt = Time.time; if (word == CatsGuide.Word.Silent && m.topic == Topic.Lead) m.mark.Praise("Так его!", false); return word == CatsGuide.Word.Card ? Topic.Lead : Topic.None; }
            if (CatsHouse.Calls && Far(c, h.Loot.transform.position) < 16f && (f == null || !f.Free || Far(c, h.Loot.transform.position) <= Far(f, h.Loot.transform.position))) return Topic.Grab;
            if (p.Alert == 1 && near < 7f && Time.time > c.GuiltUntil && c.Paw.Loot == null && !c.Dirty && Skill(Topic.Bluff) < Known) return c.Innocent ? Topic.None : Topic.Bluff;
            if (Time.time < staleUntil && c.Paw.Loot == null) return Topic.Stale;
            if (c.Paw.Loot != null || c.Innocent || c.Paw.Scratching) { m.usefulAt = Time.time; return Topic.None; }
            if (Mischief.Raging && Skill(Topic.Rage) < Known && Wall(m) != null) return Topic.Rage;
            float idle = Time.time - m.usefulAt;
            if (MatchStateController.Instance.GlobalProgress > Danger && p.RollerExposed && near < 10f && idle > 2f && Skill(Topic.Steal) < Known) return Topic.Steal;
            if (idle < Wait(Topic.Scratch)) return Topic.None;
            // a prank they have never tried goes before the tasks of the shift
            if ((m.topic == Topic.Trick ? Time.time - m.since < 9f : idle > StuckNew && (m.topic != Topic.Scratch || Time.time - m.since > 3.5f)) && MatchStateController.Instance.TimeRemaining > 14f && NewTrick(m)) return Topic.Trick;
            // the arrow to a prank and the arrow to a wall take turns, otherwise one of them is never seen
            if (m.topic == Topic.Prank && Time.time - m.since < 7f || Skill(Topic.Scratch) > 0 && m.topic != Topic.Scratch && MatchStateController.Instance.TimeRemaining > 12f)
                if (idle > Wait(Topic.Prank) && Prank(m) != null) return Topic.Prank;
            return idle > Wait(Topic.Scratch) && Wall(m) != null ? Topic.Scratch : Topic.None;
        }

        PrankList.Prank wanted;
        CatToy Prank(Mind m)
        {
            foreach (var p in R.Pranks.items)
            {
                if (p.Done || p.clean) continue;
                if (m.toy != null && m.toy.CanUse(m.cat) && Fits(m.toy, p.feat)) { wanted = p; return m.toy; }
                CatToy best = null; float bd = 14f;
                foreach (var t in CatToy.All)
                {
                    if (t == null || !t.isActiveAndEnabled || !Fits(t, p.feat) || !t.CanUse(m.cat)) continue;
                    float d = Far(m.cat, t.Point); if (d < bd) { bd = d; best = t; }
                }
                if (best != null) { m.toy = best; wanted = p; return best; }
            }
            return null;
        }

        static bool Fits(CatToy t, Feat f) => f switch
        {
            Feat.Bucketed => t is ToyBucket b && b.High, Feat.Slipped => t is ToyBucket g && !g.High, Feat.Glued => t is ToyGlue,
            Feat.Bonked => t is ToyDoor, Feat.Blackout => t is ToyFuse, Feat.Vent => t is ToyVent, _ => false
        };

        /// <summary>The nearest prank with a thing to press that still works on him; any = also those they know. Null = none now.</summary>
        public static CatToy Fresh(PlayerCat c, out Trick which, bool any = false)
        {
            which = Trick.Bell; var M = Mischief.Instance; var p = CatsRound.Instance.painter; if (!Mischief.On || !p.Reachable || p.State != PainterState.Work && p.State != PainterState.Admire) return null; CatToy best = null; float bd = any ? 60f : 16f; var big = BigPranks.On ? BigPranks.Instance : null;
            void Look(CatToy t, Trick k) { if (t == null || !t.isActiveAndEnabled || !any && Tried(k) || M.Hold(k) <= 0f || M.Last == (int)k || !t.CanUse(c)) return; float d = Far(c, t.Point); if (d < bd) { bd = d; best = t; w = k; } }
            w = which; Look(M.Bell, Trick.Bell); Look(M.Can, Trick.Pink); if (big != null) { Look(big.Phone, Trick.Phone); Look(big.Fan, Trick.Fan); } which = w; return best;
        }
        static Trick w;
        /// <summary>Something new for this cat: the ladder while he stands on it, his paper to lie on, or a thing.</summary>
        bool NewTrick(Mind m)
        {
            var c = m.cat; var M = Mischief.Instance; if (!Mischief.On) return false; m.toy = null; m.loaf = false;
            if (BigPranks.On && !Tried(Trick.Ladder) && BigPranks.Instance.Ladder != null && BigPranks.Instance.Ladder.CanUse(c)) { m.toy = BigPranks.Instance.Ladder; return true; }
            if (!Tried(Trick.Loaf) && Tried(Trick.Bell) && R.painter.State == PainterState.Work && M.SheetOut && M.Hold(Trick.Loaf) > 0f && M.CleanFor(c) > CatsConfig.I.loafCleanSeconds && Far(c, M.SheetAt) < 12f) { m.loaf = true; return true; }
            m.toy = Fresh(c, out _); return m.toy != null;
        }

        public static float Far(PlayerCat c, Vector3 at) { Vector3 d = at - c.transform.position; return new Vector2(d.x, d.z).magnitude + Mathf.Abs(d.y) * 2.5f; }

        RenovationZone Wall(Mind m)
        {
            if (m.wall != null && m.wall.Clean > 0.15f && Time.time < m.think) return m.wall;
            m.think = Time.time + 2f; m.wall = NearestWall(m.cat, 0.3f);
            return m.wall;
        }

        public static RenovationZone NearestWall(PlayerCat c, float clean)
        {
            RenovationZone best = null; float bd = float.MaxValue;
            foreach (var z in RenovationZone.All)
            {
                if (z == null || z.IsFloor || z.Clean < clean) continue;
                float d = Far(c, z.GetAttackPoint(c.transform.position)); if (d < bd) { bd = d; best = z; }
            }
            return best;
        }

        public static Vector3 WallPoint(PlayerCat c, RenovationZone z) => z.GetComponent<Collider>().ClosestPoint(c.transform.position + Vector3.up * 0.6f);

        static ToyVent Vent(PlayerCat c)
        {
            ToyVent best = null; float bd = 8f;
            foreach (var t in CatToy.All) if (t is ToyVent v && v.CanUse(c)) { float d = Far(c, v.Point); if (d < bd) { bd = d; best = v; } }
            return best;
        }

        void Show(Mind m)
        {
            var c = m.cat; var k = c.Input; string paw = k.Key(CatAction.Paw), use = k.Key(CatAction.Use);
            switch (m.topic)
            {
                case Topic.Haul: m.mark.Set(CatsHouse.Instance.HomeAt, "home", "Неси на чердак!", null, CatsUi.Sage); break;
                case Topic.Grab: if (!CatsHouse.Calls) { Drop(m, 0f); return; } m.mark.Set(CatsHouse.Instance.Loot.transform.position + Vector3.up * 0.2f, CatsHouse.Icons[(int)CatsHouse.Instance.Kind], CatsHouse.Verb, use, CatsUi.Amber); break;
                case Topic.Rescue:
                    var a = R.FriendOf(c)?.CurrentAppliance; if (a == null) { Drop(m, 0f); return; }
                    m.mark.Set(a.DunkPoint + Vector3.up * 0.3f, "rescue", c.Paw.Current == CatPaw.Offer.Rescue ? null : "Вытащи друга!", null, CatsUi.Sage); Highlight.Add(a.gameObject); break;
                case Topic.Flee:
                    var v = Vent(c);
                    if (v != null) { m.mark.Set(v.Point, "vent", "Ныряй в вентиляцию!", use, CatsUi.Brick); Highlight.Add(v.gameObject); }
                    else m.mark.Set(null, "run", "Удирай! Спрячься за угол", null, CatsUi.Brick);
                    break;
                case Topic.Bluff: m.mark.Set(null, "innocent", "Он ищет! Держи: честные глаза", k.Key(CatAction.Innocent), CatsUi.Amber); break;
                case Topic.Lead: if (m.beat != guide.Now) { m.beat = guide.Now; m.mark.Fresh(); } guide.Show(c, m.mark); break;
                case Topic.Stale: m.mark.Set(null, "innocent", "Это он уже знает. Придумай другое!", null, CatsUi.Brick); break;
                case Topic.Rage: if (Wall(m) == null) { Drop(m, 0f); return; } m.mark.Set(WallPoint(c, m.wall) + m.wall.Normal * 0.1f, "claw", "Когти сильнее! Дери!", paw, CatsUi.Amber, wall: m.wall.Normal); break;
                case Topic.Trick:
                    if (m.loaf) { m.mark.Set(Mischief.Instance.SheetAt + Vector3.up * 0.1f, "innocent", "Ляг на его обои: растает", k.Key(CatAction.Innocent), CatsUi.Amber); break; }
                    if (m.toy == null) { Drop(m, 0f); return; } m.mark.Set(m.toy.Point, m.toy is ToyPinkCan ? "bucket" : "door", m.toy.Verb, use, CatsUi.Amber); Highlight.Add(m.toy.gameObject); break;
                case Topic.Steal: m.mark.Set(R.painter.HeadPoint, "roller", "Подкрадись и стащи валик", use, CatsUi.Amber); break;
                case Topic.Prank:
                    if (Prank(m) == null) { Drop(m, 0f); return; }
                    m.mark.Set(m.toy.Point, wanted.icon, wanted.text, use, CatsUi.Amber); Highlight.Add(m.toy.gameObject); break;
                case Topic.Scratch:
                    if (Wall(m) == null) { Drop(m, 0f); return; }
                    m.mark.Set(WallPoint(c, m.wall) + m.wall.Normal * 0.1f, "claw", "Держи: дери обои", paw, c.color, wall: m.wall.Normal); break;
            }
        }
    }
}
