using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum Thing { Roll, Hat, Roller, Bucket, Lamp }

    /// <summary>
    /// The cats' house. Five shifts, in each one a thing of the painter's to carry up to the attic: walls, a roof, a scratching post, a bed, a light. A shift won without the theft gives the thing too, but no star; a lost shift gives nothing.
    /// Owns the story so far (PlayerPrefs), the thing of the shift, the house in the attic and the evening after a shift. What he does without his thing is in PainterBrain.House.
    /// Attaches itself next to CatsRound. Everything is behind CatsConfig.house; the lesson and the old labs run without it.
    /// </summary>
    [DefaultExecutionOrder(440)]
    public class CatsHouse : MonoBehaviour, IRoundResettable
    {
        public static CatsHouse Instance { get; private set; }
        public const int Days = 5;
        /// <summary>Labs: play this shift without touching the player's story. -1 = labs go without the house.</summary>
        public static int TestDay = -1;
        public static bool On => Instance != null && Instance.kit != null && CatsConfig.I.house && CatsRound.Instance != null && !CatsRound.Instance.Training && (!Playtest.Automation || TestDay >= 0);
        static CatsConfig C => CatsConfig.I;
        CatsRound R => CatsRound.Instance; PainterBrain P => R.painter; MatchStateController MS => MatchStateController.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<CatsHouse>() == null) r.gameObject.AddComponent<CatsHouse>(); }

        // ------------------------------------------------------------------ the story so far
        const string DayKey = "60sOfFun.house.day", OwnKey = "60sOfFun.house.own", StarKey = "60sOfFun.house.stars"; int testOwn, testStars;
        /// <summary>0..4 the shift to play, 5 = the house is ready.</summary>
        public static int Day { get => Playtest.Automation ? Mathf.Max(0, TestDay) : Mathf.Clamp(PlayerPrefs.GetInt(DayKey, 0), 0, Days); private set { if (Playtest.Automation) TestDay = value; else PlayerPrefs.SetInt(DayKey, value); } }
        int Own { get => Playtest.Automation ? testOwn : PlayerPrefs.GetInt(OwnKey, 0); set { if (Playtest.Automation) testOwn = value; else PlayerPrefs.SetInt(OwnKey, value); } }
        int Stars { get => Playtest.Automation ? testStars : PlayerPrefs.GetInt(StarKey, 0); set { if (Playtest.Automation) testStars = value; else PlayerPrefs.SetInt(StarKey, value); } }
        public bool Owned(Thing t) => (Own >> (int)t & 1) == 1;
        public bool Star(Thing t) => (Stars >> (int)t & 1) == 1;
        public int StarCount { get { int n = 0; for (int i = 0; i < Days; i++) if (Star((Thing)i)) n++; return n; } }
        public static bool Begun => PlayerPrefs.GetInt(DayKey, 0) > 0;
        /// <summary>From the first shift again, with an empty attic.</summary>
        public static void StartOver() { if (Playtest.Automation) { TestDay = 0; if (Instance != null) { Instance.testOwn = Instance.testStars = 0; Instance.Furnish(); } Story.Forget(); return; }        // a lab must not wipe the player's story
            PlayerPrefs.DeleteKey(DayKey); PlayerPrefs.DeleteKey(OwnKey); PlayerPrefs.DeleteKey(StarKey); Story.Forget(); PlayerPrefs.Save(); if (Instance != null) Instance.Furnish(); }

        /// <summary>The shift being played: fixed at its start, the story itself moves on at the bell.</summary>
        public int Now { get; private set; }
        public bool HasThing => On && Now < Days;
        public Thing Kind => (Thing)Mathf.Min(Now, Days - 1);
        public static readonly string[] Icons = { "roll", "hat", "roller", "bucket", "lamp" };
        static readonly string[] Names = { "Рулон обоев", "Газетная шапка", "Валик", "Ведро", "Лампа" }, Verbs = { "Утащить рулон", "Стащить шапку", "Утащить валик", "Укатить ведро", "Утащить лампу" },
            Becomes = { "Рулон обоев. Теперь это стены!", "Газетная шапка. Теперь это крыша!", "Валик. Теперь это когтеточка!", "Ведро. Теперь это лежанка!", "Лампа. Теперь тут светло!" },
            Wants = { "Рулон на чердак: будут стены!", "Шапку на чердак: будет крыша!", "Валик на чердак: будет когтеточка!", "Ведро на чердак: будет лежанка!", "Лампу на чердак: будет свет!" },
            Goals = { "Унести рулон на чердак", "Унести шапку на чердак", "Унести валик на чердак", "Укатить ведро на чердак", "Унести лампу на чердак" },
            Cries = { "МОЙ РУЛОН!", "МОЯ ШАПКА!", "МОЙ ВАЛИК!", "ГДЕ МОЁ ВЕДРО?!", "КТО ВЗЯЛ ЛАМПУ?!" };
        public static string Name(Thing t) => Names[(int)t]; public static string Want(Thing t) => Wants[(int)t]; public static string Became(Thing t) => Becomes[(int)t]; public static string Goal(Thing t) => Goals[(int)t]; public static string Cry(Thing t) => Cries[(int)t];
        public static string Verb => Instance != null ? Verbs[(int)Instance.Kind] : "";

        /// <summary>Delivered to the attic in this shift.</summary>
        public bool Home { get; private set; }
        public PlayerCat HomeBy { get; private set; }
        /// <summary>This is the thing of this shift and it is still to be had.</summary>
        public static bool Hunts(Thing t) => On && Instance.HasThing && Instance.Kind == t && !Instance.Home;
        /// <summary>The cats carried it off in this shift: he has to do without.</summary>
        public static bool Has(Thing t) => On && Instance.Home && Instance.Kind == t;
        /// <summary>His head is bare: the hat lies on the floor or is in somebody's teeth.</summary>
        public static bool Bare => On && Instance.HasThing && Instance.Kind == Thing.Hat && (Instance.Home || Instance.trophy.State != CatLoot.Where.InHand);
        public CatLoot Loot => Kind == Thing.Roller ? RollerLoot.Instance : (CatLoot)trophy;
        /// <summary>He is in no state to run after anybody.</summary>
        public bool Safe => P != null && (P.Acting || P.State == PainterState.Gagged || P.State == PainterState.Errand);
        /// <summary>Take it now: it lies there and he is busy.</summary>
        public static bool Calls => On && !Coach.CatsGuide.Quiet && Instance.HasThing && !Instance.Home && Instance.Loot != null && Instance.Loot.State == CatLoot.Where.Floor && (Instance.Safe || Instance.Far);
        /// <summary>First shift: a beginner is shown the roll as soon as he works far enough from it.</summary>
        bool Far => Now == 0 && P != null && P.State == PainterState.Work && (P.transform.position - Loot.transform.position).magnitude > 5f;
        /// <summary>How fast he hangs paper without his thing.</summary>
        public static float WorkRate => Has(Thing.Hat) || Has(Thing.Roller) || Has(Thing.Bucket) ? C.houseSlow : On && Instance.Now == 0 ? C.houseFirst * Coach.CatsGuide.Pace : 1f;
        public static float Sight(float usual) => Has(Thing.Lamp) ? Mathf.Min(usual, C.houseSight) : usual;

        // ------------------------------------------------------------------ the clock
        /// <summary>The first shift has no clock until the roll is home (or it gets late).</summary>
        public static bool Held => On && Instance.held;
        bool held; float heldFor;
        public static float Length { get { if (!On) return MatchStateController.Balance.roundDuration; int d = Mathf.Min(Day, Days); return C.houseSeconds[Mathf.Min(d, C.houseSeconds.Length - 1)]; } }
        /// <summary>Right after the clock of the shift has been wound.</summary>
        public void StartClock() { if (!On) return; MS.SetDuration(Length); held = Now == 0; heldFor = 0f; }
        void Bell(float seconds, string line) { held = false; MS.SetDuration(seconds); Say("clock", line, CatsUi.Brick, 3.2f); }
        static void Say(string icon, string text, Color c, float seconds = 2.6f) { var h = FindAnyObjectByType<CatsHud>(); if (h != null) h.Say(icon, text, c, seconds); }

        /// <summary>What this shift is for.</summary>
        public void SayWant() => Say(Icons[(int)Kind], Want(Kind), CatsUi.Amber, 4.5f);

        // ------------------------------------------------------------------ things
        HouseKit kit; Transform root; Trophy trophy; Attic attic; int glow, chalk; float callAt; bool live, called;
        public Attic House => attic; public HouseKit Kit => kit;
        public Vector3 HomeAt => attic.Door;

        void Awake()
        {
            Instance = this; kit = Resources.Load<HouseKit>("House/HouseKit"); if (kit == null) { Debug.LogWarning("[House] no kit"); return; }
            root = new GameObject("CatsHouse").transform; attic = new GameObject("Attic").AddComponent<Attic>(); attic.transform.SetParent(root, false); attic.Build(kit, C.houseAt, C.houseYaw);
            var go = new GameObject("Trophy"); go.transform.SetParent(root, false); trophy = go.AddComponent<Trophy>(); trophy.Make(kit); go.AddComponent<LootToy>().loot = trophy; gameObject.AddComponent<HouseHud>();
        }
        void Start()
        {
            if (kit == null) return; MS?.RegisterResettable(this); if (RollerLoot.Instance != null) SfUtil.GetOrAdd<LootToy>(RollerLoot.Instance.gameObject).loot = RollerLoot.Instance; Furnish();
        }
        void OnEnable() => CatsBus.Did += OnDid;
        void OnDisable() => CatsBus.Did -= OnDid;
        void OnDestroy() { if (Instance == this) Instance = null; if (root != null) Destroy(root.gameObject); }

        /// <summary>A model as it is needed here: no lid on a bucket that is going to be a bed.</summary>
        public static void Undress(GameObject g, Thing t)
        {
            if (t != Thing.Bucket) return; foreach (var x in g.GetComponentsInChildren<Transform>(true)) if (x.name.EndsWith("_Lid") || x.name.EndsWith("_Paint")) x.gameObject.SetActive(false);
        }

        /// <summary>What the story has brought so far stands in the attic.</summary>
        public void Furnish() { if (attic != null) for (int i = 0; i < Days; i++) attic.Show((Thing)i, C.house && (On || !Playtest.Automation) && Owned((Thing)i)); }

        public void ResetForRound(bool full)
        {
            if (kit == null) return; evening = false; Home = false; HomeBy = null; held = false; called = false; glow = chalk = 0; callAt = 0f; Now = Day; if (Playtest.Automation) testOwn = (1 << Now) - 1; trophy.Clear(); Furnish(); P?.HatVisible(true); attic.Rest();
            if (!HasThing) return; attic.Aim(Kind); if (Kind != Thing.Hat && Kind != Thing.Roller) trophy.Set(Kind, C.houseThings[(int)Kind], 25f);
        }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (f != Feat.Broke || !HasThing || Home) return; if (Kind == Thing.Roller && P.HasRoller && RollerLoot.Instance.State == CatLoot.Where.InHand) P.DropRoller();
        }

        bool Clutched => P.State == PainterState.Gagged && (P.CurrentGag == Gag.Slip || P.CurrentGag == Gag.Bonk) && P.StateTime > 0.25f || P.State == PainterState.Breakdown && P.ActStep >= 2;
        /// <summary>The hat comes off when he falls and when he throws it away; he takes it back when he gets up, if it is still there.</summary>
        void Hat()
        {
            if (trophy.State == CatLoot.Where.InHand) { if (!Clutched) return; Vector3 at = P.HatLies(out bool thrown); trophy.Set(Thing.Hat, at, P.transform.eulerAngles.y + 40f); P.HatVisible(false); if (!thrown) DemoSound.Play("Hat_Throw", at, 0.8f); return; }
            if (!trophy.Stolen && !Safe) { trophy.Clear(); P.HatVisible(true); }
        }

        void Update()
        {
            if (kit == null || R == null || P == null) return; bool play = On && MS != null && MS.IsPlaying && R.Phase == CatsPhase.Playing;
            if (!play) { if (live && !R.Paused) { live = false; MischiefFx.Stop(glow); MischiefFx.Stop(chalk); glow = chalk = 0; } return; }
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (!live) { live = true; if (HasThing && !Coach.CatsGuide.Busy) SayWant(); }
            if (held) { heldFor += dt; MS.DebugSetTimeRemaining(MS.Duration); if (heldFor > C.houseLate) Bell(45f, "Маляр звонит инспектору!"); }
            if (!HasThing || Home) return;
            if (Kind == Thing.Hat) Hat();
            var loot = Loot; bool calls = Calls; MischiefFxHold(ref glow, calls, "steal_ready", loot.transform); MischiefFxHold(ref chalk, true, "chalk_" + Icons[(int)Kind], attic.Mark);
            if (calls && Time.time > callAt) { callAt = Time.time + 3f; DemoSound.PlayTake("Trophy_Glow", (int)Kind, loot.transform.position); }
            if (calls && !called && P.State == PainterState.Breakdown && P.ActStep >= 2) { called = true; Say(Icons[(int)Kind], "Хватай, пока он плачет!", CatsUi.Sage, 3f); }
            // home: carried in, or thrown in
            Vector3 d = (loot.State == CatLoot.Where.Mouth ? loot.Holder.transform.position : loot.transform.position) - attic.transform.position; bool there = loot.State != CatLoot.Where.InHand && d.y > -0.6f && d.y < 1.6f && new Vector2(d.x, d.z).magnitude < C.houseReach;
            if (there) { Deliver(loot.Holder != null ? loot.Holder : loot.LastHolder != null ? loot.LastHolder : R.cats[0]); return; }
            // he comes across it on his way: it is his again
            if (loot == trophy && trophy.Stolen && trophy.LiesFor > 2f && !Safe && P.Carrying == null && P.body.Near(trophy.transform.position, 1.2f)) { CatsBus.Say(P.HeadPoint + Vector3.up * 0.6f, "Вот ты где!", new Color(0.96f, 0.93f, 0.86f)); trophy.Back(); if (Kind == Thing.Hat) P.HatVisible(true); }
        }
        static void MischiefFxHold(ref int h, bool on, string id, Transform at) { if (on && h == 0) h = MischiefFx.Play(id, at, Vector3.up * 0.15f); else if (!on && h != 0) { MischiefFx.Stop(h); h = 0; } }

        void Deliver(PlayerCat by)
        {
            var k = Kind; Home = true; HomeBy = by; MischiefFx.Stop(glow); MischiefFx.Stop(chalk); glow = chalk = 0;
            if (k == Thing.Roller) RollerLoot.Instance.ReturnToHand(); else trophy.Clear();
            attic.Drop(k); DemoSound.Play("Home_" + k, attic.transform.position); DemoSound.Play("Loot_Ours", null, 0.9f); MischiefFx.PlayAt("loot_home", attic.Spot(k));
            CatsBus.Do(Feat.Housed, by); CatsBus.Say(by.Mid + Vector3.up * 0.6f, "НАШЕ!", by.color); foreach (var c in R.cats) { CatsFeel.Rumble(c, 0.4f, 0.5f, 0.25f); if (c.Free) c.Zoom(); }
            Say("home", Became(k), CatsUi.Sage, 3.6f); P.Robbed(k); if (held) Bell(C.houseBell, "Маляр звонит инспектору!");
        }

        // ------------------------------------------------------------------ the bell and the evening
        /// <summary>What the last shift brought, for the evening and the results. Null = nothing new.</summary>
        public Thing? Brought { get; private set; }
        public bool Stole { get; private set; } public bool Lost { get; private set; } public bool Finished { get; private set; }
        public void Settle(bool won)
        {
            Brought = null; Stole = Lost = Finished = false; if (!HasThing) return; var k = Kind; if (!won) { Lost = true; return; }
            Brought = k; Stole = Home; Own |= 1 << (int)k; if (Stole) Stars |= 1 << (int)k; Day = Now + 1; Finished = Day >= Days; if (!Playtest.Automation) PlayerPrefs.Save();
        }

        bool evening, skip; Coroutine show;
        public bool EveningDue => On && Brought.HasValue && !R.Headless;
        public bool EveningOver { get; private set; }
        /// <summary>The evening shows its line now.</summary>
        public string Line { get; private set; }
        public void BeginEvening() { EveningOver = false; skip = false; evening = true; show = StartCoroutine(Evening()); }
        public void SkipEvening() => skip = true;
        public void EndEvening() { if (show != null) StopCoroutine(show); show = null; if (!evening) return; evening = false; Line = null; HouseLamps.Focus = null; MischiefFx.StopAll(); attic.Rest(); }

        IEnumerator Wait(float s, System.Action each = null) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) { DemoSound.Loop("Attic_Air", null, 0.7f); each?.Invoke(); yield return null; } }

        /// <summary>The attic after the bell: the new thing takes its place, the cats try it, the next one is drawn in chalk.</summary>
        IEnumerator Evening()
        {
            var k = Brought.Value; var f = R.finale; yield return TearCurtain.Cover(0.35f);
            attic.Show(k, false); f.Lend(attic.Eye, attic.Look, 49f); HouseLamps.Focus = attic.transform.position + Vector3.up;
            for (int i = 0; i < R.cats.Length; i++) { var c = R.cats[i]; c.Scripted = true; c.Teleport(attic.Seat(i), attic.SeatTurn(i)); c.Clips.Play("Innocent", 0f); c.Face.mood = Mood.Calm; c.Face.lookAt = attic.Spot(k); }
            yield return TearCurtain.Open(0.45f); yield return Wait(0.35f);
            attic.Drop(k); yield return Wait(0.32f); DemoSound.Play("Home_" + k); MischiefFx.PlayAt("loot_home", attic.Spot(k)); Line = Became(k); foreach (var c in R.cats) { c.Face.mood = Mood.Happy; c.Clips.Play(c.Own("Victory"), 0.12f, 1f, true); }
            if (Stole) { yield return Wait(0.5f); DemoSound.Play("Loot_Ours"); }
            yield return Wait(1.5f); DemoSound.Play("Cat_Sniff", null, 0.9f);
            int mark = 0; if (Day < Days) { DemoSound.Play("Chalk"); attic.Aim((Thing)Day); mark = MischiefFx.Play("chalk_" + Icons[Day], attic.Mark); }
            for (int i = 0; i < R.cats.Length; i++) { var c = R.cats[i]; c.Clips.Play("LoafDown", 0.15f, 1f, true); c.Face.lookAt = null; c.Face.mood = Mood.Happy; }
            yield return Wait(0.7f); if (!skip) for (int i = 0; i < R.cats.Length; i++) { var c = R.cats[i]; c.Clips.Play("Loaf", 0.15f); c.Face.drowse = 1f; MischiefFx.PlayAt("cat_sleep", c.Mid + Vector3.up * 0.12f - c.transform.forward * 0.05f); }
            if (!skip) DemoSound.Play("Cat_Purr", null, 0.7f); yield return Wait(Finished ? 3.6f : 2.4f); foreach (var c in R.cats) c.Face.drowse = 0f; MischiefFx.Stop(mark); Line = null; EveningOver = true;
        }
    }
}
