using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The small ways to drive him mad. Order = numbers in Docs/Stage8/PLAN.md.</summary>
    public enum Micro { LastWord, Underfoot, Scratch, Laces, Slipper, Gloat, Tea, Sneeze, Radio, Carton, Wrap, Rider, Photo }

    /// <summary>
    /// Stage 8: thirteen teases of one to four seconds, and the rope of his nerves they all pull at. A tease snaps a thread, a different one right after it snaps more, the same one twice snaps nothing.
    /// The last thread: a short window of strong claws and one step of anger. A tease alone never opens a window, that is what the pranks are for.
    /// Owns the rope, the things on the floor and the cats' side; what he does is in PainterBrain.Micro. Attaches itself next to CatsRound, everything is behind CatsConfig.micro.
    /// </summary>
    [DefaultExecutionOrder(447)]
    public class MicroPranks : MonoBehaviour, IRoundResettable
    {
        public static MicroPranks Instance { get; private set; }
        public static bool On => Instance != null && Instance.kit != null && CatsConfig.I.micro && Mischief.On;
        /// <summary>Has the story come to this one yet?</summary>
        public static bool Open(Micro m) => On && (!CatsHouse.On || CatsHouse.Instance.Now >= CatsConfig.I.microFrom[(int)m]);
        static CatsConfig C => CatsConfig.I; static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance;
        static readonly Color Soft = new Color(0.96f, 0.93f, 0.86f), Loud = new Color(0.94f, 0.56f, 0.47f), Gold = new Color(1f, 0.85f, 0.45f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<MicroPranks>() == null) r.gameObject.AddComponent<MicroPranks>(); }

        MicroKit kit; Transform root; public MicroKit Kit => kit;
        public ToyTea Tea { get; private set; } public ToyRadio Radio { get; private set; } public ToyCarton Carton { get; private set; } public BubbleWrap Wrap { get; private set; } public ToyLaces Laces { get; private set; } public ToyLegs Legs { get; private set; } public ToyNose Nose { get; private set; } public PhotoBooth Photo { get; private set; }

        void Awake()
        {
            Instance = this; kit = Resources.Load<MicroKit>("Micro/MicroKit"); if (kit == null) { Debug.LogWarning("[Micro] no kit"); return; }
            root = new GameObject("MicroPranks").transform; T Make<T>(string n) where T : Component { var g = new GameObject(n); g.transform.SetParent(root, false); return g.AddComponent<T>(); }
            Tea = Make<ToyTea>("Tea"); Tea.Make(kit); Radio = Make<ToyRadio>("Radio"); Radio.Make(kit); Carton = Make<ToyCarton>("Carton"); Carton.Make(kit); Wrap = Make<BubbleWrap>("BubbleWrap"); Wrap.Make(kit);
            Laces = Make<ToyLaces>("Laces"); Legs = Make<ToyLegs>("Legs"); Nose = Make<ToyNose>("Nose"); Photo = Make<PhotoBooth>("Photo"); Photo.Make(kit); gameObject.AddComponent<NervesHud>();
        }
        void Start() => MS?.RegisterResettable(this);
        void OnEnable() { CatsBus.Heard += OnHeard; CatsBus.Callout += OnCallout; CatsBus.Did += OnDid; }
        void OnDisable() { CatsBus.Heard -= OnHeard; CatsBus.Callout -= OnCallout; CatsBus.Did -= OnDid; }
        void OnDestroy() { if (Instance == this) Instance = null; if (root != null) Destroy(root.gameObject); }

        // ------------------------------------------------------------------ the rope
        /// <summary>Threads that still hold, and how many there were.</summary>
        public int Left { get; private set; } = 5; public int Full { get; private set; } = 5;
        /// <summary>How many different teases in a row, each soon after the last.</summary>
        public int Chain { get; private set; }
        public Micro Last { get; private set; } public float LastAt { get; private set; } = -99f; bool any; float healAt; public int Bursts { get; private set; }
        public readonly int[] Count = new int[13];
        /// <summary>Threads snapped, length of the series, by what.</summary>
        public static event System.Action<int, int, Micro> Snapped;
        public static event System.Action Burst;
        /// <summary>He expected this one.</summary>
        public static event System.Action<Micro> Dull;

        /// <summary>Would this one still get to him?</summary>
        public bool Fresh(Micro m) => !any || Last != m || Time.time - LastAt > C.microForget;

        /// <summary>It worked. again: a tease with rounds of its own (the radio, the box) may follow itself. Returns the threads it cost him.</summary>
        public int Tease(Micro m, PlayerCat by, bool again = false, int bonus = 0)
        {
            if (!On || MS == null || !MS.IsPlaying) return 0; Count[(int)m]++; if (by != null) CatsBus.Do(Feat.Teased, by);
            if (!again && !Fresh(m)) { LastAt = Time.time; Dull?.Invoke(m); CatsBus.Say(P.HeadPoint + Vector3.up * 0.95f, "Ага, щас.", Soft); MischiefFx.Play("not_fooled", Mischief.Instance.Top); return 0; }
            Chain = any && Time.time - LastAt < C.microChain && (Last != m || again) ? Chain + (Last != m ? 1 : 0) : 1; Last = m; LastAt = Time.time; any = true; healAt = Time.time + C.microHeal;
            int n = Mathf.Min(Left, Mathf.Clamp(Chain, 1, 3) + bonus); Left -= n; Snapped?.Invoke(n, Chain, m); for (int i = 0; i < n; i++) DemoSound.Play("Thread_Snap", P.HeadPoint, 1f, 0.92f + 0.12f * Chain + 0.07f * i);
            MischiefFx.Play("nerve_snap", Mischief.Instance.Top); CatsFeel.Hit(P.HeadPoint, 0.12f + 0.06f * n); if (Left > 0) return n;
            Bursts++; Full = Mathf.Min(9, Full + 1); Left = Full; Chain = 0; Burst?.Invoke(); DemoSound.Play("Rope_Burst", P.HeadPoint); MischiefFx.Play("nerve_burst", Mischief.Instance.Top); CatsFeel.Hit(P.HeadPoint, 0.5f, 0.07f); if (by != null) CatsBus.Do(Feat.Nerved, by);
            Mischief.Instance.Nerves(C.microRage); P.Exploded(); return n;
        }

        // ------------------------------------------------------------------ what the cats do without a toy
        float spokeAt = -9f; readonly float[] meowed = { -9f, -9f, -9f, -9f }; readonly float[] dance = { -9f, -9f, -9f, -9f }; readonly bool[] danced = new bool[4];
        /// <summary>He has just said something out loud.</summary>
        public bool Spoke => Time.time - spokeAt < 1.7f;
        void OnCallout(Vector3 at, string s, Color c) { if (On && P != null && (at - P.HeadPoint).sqrMagnitude < 1.3f && Time.time - spokeAt > 0.05f) spokeAt = Time.time; }

        /// <summary>He is stuck, or on the floor, or in tears: the best audience in the world.</summary>
        public static bool Audience => P.State == PainterState.Gagged && P.CurrentGag != Gag.Bucket && P.StateTime > 0.5f || P.State == PainterState.Breakdown && P.ActStep == 5 || P.State == PainterState.Tired || P.Down;
        float Away(PlayerCat c) { Vector3 d = P.transform.position - c.transform.position; return Mathf.Abs(d.y) > 1.6f ? 99f : new Vector2(d.x, d.z).magnitude; }

        void OnHeard(Vector3 at, float radius, Noise kind, PlayerCat by)
        {
            if (kind != Noise.Meow || by == null || !On || !MS.IsPlaying) return; float before = meowed[by.slot]; meowed[by.slot] = Time.time;
            if (P.Meowed(by)) return;                                                                    // an answer in the argument
            if (Open(Micro.Gloat) && Audience && by.Free && by.Grounded && by.Paw.Loot == null && Away(by) < 3.4f) { StartDance(by); return; }
            if (Open(Micro.LastWord) && by.Free && Away(by) < 4.5f && P.Teasable && (Spoke || P.State == PainterState.Suspicious && Time.time - before < 2.5f)) P.Argue(by);
        }

        const float DanceFor = 1.9f;
        public bool Dancing(PlayerCat c) => Time.time - dance[c.slot] < DanceFor && !danced[c.slot];
        void StartDance(PlayerCat c)
        {
            dance[c.slot] = Time.time; danced[c.slot] = false; Vector3 d = P.transform.position - c.transform.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) c.transform.rotation = Quaternion.LookRotation(d); c.Push(Vector3.zero);
            c.Act("Dance", 0, null, DanceFor, 1.15f); DemoSound.Play(c.slot == 0 ? "Gloat_Tune" : "Gloat_Tune", c.Mid, 1f, c.slot == 0 ? 1f : 0.84f); MischiefFx.Play("gloat", c.transform, Vector3.up * 0.75f, player: c.color);
        }
        void TickDance(PlayerCat c)
        {
            if (danced[c.slot] || dance[c.slot] < 0f) return; float a = Time.time - dance[c.slot]; if (!c.Free || c.Velocity.magnitude > 2.4f || !c.Grounded) { danced[c.slot] = true; return; }       // it had to run: no applause
            c.Face.mood = Mood.Smug; if (a < DanceFor - 0.15f) return; danced[c.slot] = true; if (!Audience && P.State != PainterState.Teased) return; var f = R.FriendOf(c); bool duo = f != null && Time.time - dance[f.slot] < DanceFor + 0.8f;
            if (duo && any && Last == Micro.Gloat && Time.time - LastAt < 2f) return;                 // the two of them have had their applause
            if (duo) CatsBus.Say((c.Mid + f.Mid) * 0.5f + Vector3.up * 0.7f, "ДУЭТ!", Gold); CatsBus.Say(P.HeadPoint + Vector3.up * 0.7f, duo ? "Их ДВОЕ!" : "Хватит плясать!", Loud); CatsFoley.Voice("Painter_Argue", 1f, true); P.body.Face.Shout(0.8f); Tease(Micro.Gloat, c, false, duo ? 1 : 0);
        }

        /// <summary>One scratch in the middle of the wall he is so proud of.</summary>
        void OnDid(Feat f, PlayerCat c, float n)
        {   // the first square centimetre, before he can turn it into a chase
            if (f != Feat.Damage || c == null || !On || P.State != PainterState.Admire || !Open(Micro.Scratch) || !c.Paw.Scratching || c.Paw.Sheet == null || c.Paw.Sheet.floor) return; Vector3 at = c.Paw.Sheet.Closest(c.transform.position + Vector3.up * 0.35f);
            if (Mathf.Abs(at.y - P.transform.position.y) < 1f && new Vector2(at.x - P.transform.position.x, at.z - P.transform.position.z).magnitude < 3.4f) P.OneScratch(c, at);
        }

        /// <summary>A second line under the prompt of this cat: what the moment offers. Null = nothing.</summary>
        public string Hint(PlayerCat c, out CatAction key, out string icon)
        {
            key = CatAction.Meow; icon = "meow"; if (!On || c.Input == null) return null;
            if (c.Riding) { key = CatAction.Jump; icon = "jump"; return P.ShakeSoon ? "Прыгай, пока не снял!" : "Рули! Прыжок: слезть"; }
            if (c.Boxed) { key = CatAction.Use; icon = "home"; return "Он смотрит? Замри! Вылезти"; }
            if (Open(Micro.Slipper) && Slipper.Coming(c)) { key = CatAction.Use; icon = "throw"; return "Отбить тапок!"; }
            if (!c.Free) return null; if (P.Arguing) return P.YourTurn(c) ? "Огрызнуться!" : null;
            if (Open(Micro.Scratch) && P.State == PainterState.Admire && Fresh(Micro.Scratch) && Away(c) < 3f) { key = CatAction.Paw; icon = "claw"; return "Одну царапину. Одну!"; }
            if (Open(Micro.Gloat) && Audience && Fresh(Micro.Gloat) && Away(c) < 3.4f && !Dancing(c)) return "Злорадно сплясать";
            if (Open(Micro.LastWord) && Spoke && P.Teasable && Fresh(Micro.LastWord) && Away(c) < 4.5f) return "Огрызнуться!";
            return null;
        }

        /// <summary>Things about his own person go before the roller in his hand when the cat is really close.</summary>
        public CatToy Close(PlayerCat c)
        {
            if (!On) return null; onHim ??= new CatToy[] { Nose, Laces, Legs }; foreach (var t in onHim) if (t != null && t.CanUse(c)) { Vector3 d = t.Point - c.transform.position; if (new Vector2(d.x, d.z).magnitude < t.reach && d.y < t.up && d.y > -t.down) return t; }
            return null;
        }

        CatToy[] onHim;

        void Update()
        {
            bool on = On; if (root != null && root.gameObject.activeSelf != on) root.gameObject.SetActive(on); if (!on || MS == null || !MS.IsPlaying || Time.deltaTime <= 0f) return;
            foreach (var c in R.cats) { TickDance(c); if (Open(Micro.Rider)) P.TryRide(c); }
            if (Left < Full && Time.time > healAt) { Left++; healAt = Time.time + C.microHeal; } if (Chain > 0 && Time.time - LastAt > C.microChain) Chain = 0;
        }

        public void ResetForRound(bool full)
        {
            Full = Left = C.microThreads; Chain = Bursts = 0; any = false; LastAt = spokeAt = -99f; System.Array.Clear(Count, 0, Count.Length); for (int i = 0; i < 4; i++) { dance[i] = meowed[i] = -9f; danced[i] = true; }
            foreach (var c in R.allCats) if (c != null) { if (c.Riding) c.Dismount(P.transform.position + Vector3.up, Vector3.up * 2f); }
        }

        // ------------------------------------------------------------------ a place on the floor
        /// <summary>The nearest free piece of floor to a wish: nothing in it, room for him beside it.</summary>
        public static Vector3 Spot(Vector3 wish, float half)
        {
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); for (float r = 0f; r < 2.4f; r += 0.2f) for (int i = 0; i < (r == 0f ? 1 : 12); i++)
            {
                Vector3 p = wish + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * r; if (!Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out var h, 1f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - wish.y) > 0.12f) continue;
                if (!Physics.CheckBox(h.point + Vector3.up * 0.34f, new Vector3(half, 0.28f, half), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) return h.point;
            }
            return wish;
        }
    }
}
