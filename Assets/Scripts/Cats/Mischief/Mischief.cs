using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum Trick { Glue, Slip, Bucket, Bonk, Loaf, Bell, Pink, Paws, Elastic, Phone, Fan, Ladder, Nerves }

    /// <summary>
    /// The angry painter: a successful prank opens a few seconds of strong claws, different pranks drive him up four steps to a breakdown, and he remembers every trick.
    /// Owns the rules, the things at his workplace, and what can be seen and heard of his temper. What he does about it is in PainterBrain.Mischief.
    /// Attaches itself next to CatsRound. Everything is behind CatsConfig.mischief; the lesson runs without it.
    /// </summary>
    [DefaultExecutionOrder(450)]
    public class Mischief : MonoBehaviour, IRoundResettable
    {
        public static Mischief Instance { get; private set; }
        public static bool On => Instance != null && Instance.kit != null && CatsConfig.I.mischief && CatsRound.Instance != null && !CatsRound.Instance.Training;
        static CatsConfig C => CatsConfig.I;
        CatsRound R => CatsRound.Instance;
        PainterBrain P => R.painter;
        MatchStateController MS => MatchStateController.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<Mischief>() == null) r.gameObject.AddComponent<Mischief>(); }

        MischiefKit kit; Transform root;
        public ToyBell Bell { get; private set; }
        public ToyPinkCan Can { get; private set; }

        void Awake()
        {
            Instance = this; kit = Resources.Load<MischiefKit>("Mischief/MischiefKit"); if (kit == null) { Debug.LogWarning("[Mischief] no kit"); return; }
            MischiefFx.Warm(); root = new GameObject("Mischief").transform; Props(); gameObject.AddComponent<MischiefHud>();
        }
        void Start() => MS?.RegisterResettable(this);
        void OnEnable() { CatsBus.Did += OnDid; Wreckage.Ripped += OnRip; }
        void OnDisable() { CatsBus.Did -= OnDid; Wreckage.Ripped -= OnRip; }
        void OnDestroy() { if (Instance == this) Instance = null; if (root != null) Destroy(root.gameObject); foreach (var m in made) if (m != null) Destroy(m); }

        // ------------------------------------------------------------------ memory, steps, the window
        readonly int[] seen = new int[13]; int last = -1; float rageUntil = -1f, barAt; Trick rageBy;
        /// <summary>0 content, 1 grumbles, 2 boils, 3 breaks down.</summary>
        public int Stage { get; private set; }
        public bool Broke { get; private set; }
        public bool BreakDue { get; private set; }
        /// <summary>Claws are strong now.</summary>
        public static bool Raging => Instance != null && Time.time < Instance.rageUntil && On;
        public Trick RageBy => rageBy;
        public float RageLeft => Mathf.Max(0f, rageUntil - Time.time);
        /// <summary>The window has just closed: share of the renovation it cost, 0..1.</summary>
        public static event System.Action<float> Closed;
        public static event System.Action<Trick> Opened;
        /// <summary>He knows this one already: the same trick twice in a row, or one he has seen too often.</summary>
        public static event System.Action<Trick> Stale;
        /// <summary>For tests and bots.</summary>
        public int Seen(Trick t) => seen[(int)t]; public int Last => last;

        /// <summary>How much longer (or not at all) this trick holds him: whole, half, never again.</summary>
        public float Hold(Trick t) { if (Grace) return 1f; int n = seen[(int)t]; return n == 0 ? 1f : n == 1 ? 0.5f : 0f; }

        /// <summary>A cat has got out of his revenge: its next prank works in full, even one he knows.</summary>
        public bool Grace;

        /// <summary>A trick worked. The same one twice in a row neither angers him further nor opens the window.</summary>
        public bool Landed(Trick t, PlayerCat by, bool open = true)
        {
            if (Grace) { Grace = false; if (seen[(int)t] > 0) CatsBus.Say(P.HeadPoint + Vector3.up * 0.95f, "Я же заклеил!", new Color(0.94f, 0.56f, 0.47f)); last = -1; }
            seen[(int)t]++; bool fresh = last != (int)t; last = (int)t; if (!fresh) { Stale?.Invoke(t); return false; }
            if (open) Open(t);
            int top = Broke ? 2 : 3; if (Stage < top) { Stage++; Raised(); }
            return true;
        }

        public void Open(Trick t) => Open(t, C.rageSeconds);
        /// <summary>The breakdown: strong claws to its end.</summary>
        public void OpenFor(float seconds) => Open(rageBy, seconds);
        void Open(Trick t, float seconds)
        {
            if (!On || MS == null || !MS.IsPlaying) return;
            bool again = Raging; if (!again) barAt = MS.GlobalProgress; rageBy = t; rageUntil = Time.time + seconds;
            DemoSound.Play("Rage_Open", null, 0.75f);
            for (int i = 0; i < R.cats.Length; i++)
            {
                var c = R.cats[i]; MischiefFx.Stop(ring[i]);
                MischiefFx.Play("rampage_start", Back(c), player: c.color); ring[i] = MischiefFx.Play("rampage_ring", c.transform, window: seconds, player: c.color); CatsFeel.Rumble(c, 0.4f, 0.5f, 0.2f); Glow(i, true);
            }
            Opened?.Invoke(t);
        }
        /// <summary>The rope of his nerves has burst (MicroPranks): a short window and a step of anger, but no trick for him to remember.</summary>
        public void Nerves(float seconds) { if (!On) return; Open(Trick.Nerves, Mathf.Max(seconds, RageLeft)); if (Stage < (Broke ? 2 : 3)) { Stage++; Raised(); } }
        public void CloseSoon(float seconds) { if (Raging) rageUntil = Mathf.Min(rageUntil, Time.time + seconds); }
        void Shut(bool show)
        {
            if (rageUntil < 0f) return; rageUntil = -1f; for (int i = 0; i < ring.Length; i++) { MischiefFx.Stop(ring[i]); ring[i] = 0; Glow(i, false); }
            if (!show) return; DemoSound.Play("Rage_Close"); foreach (var c in R.cats) MischiefFx.Play("rampage_end", Back(c), player: c.color); Closed?.Invoke(Mathf.Max(0f, barAt - MS.GlobalProgress));
        }
        readonly int[] ring = new int[2];

        /// <summary>Strength of these claws. Zoomies and the window are never multiplied with each other.</summary>
        public static float Claws(PlayerCat c) => Raging ? C.rageClaws : c.Zooming ? C.zoomClaws : 1f;
        public static float Solo => On ? 1f : C.soloScratchMultiplier;
        public static float Reach => C.clawReach + (Raging ? C.rageReach : 0f);

        void Raised()
        {
            DemoSound.Play("Anger_Up", P.HeadPoint, 1f, Stage == 1 ? 0.95f : Stage == 2 ? 1f : 1.08f); next = Time.time + (Stage == 1 ? 1.5f : 0.4f);
            if (Stage == 2) { MischiefFx.Play("anger2_enter", earR); MischiefFx.Play("anger2_enter", earL, mirror: true); }
            if (Stage == 3) BreakDue = true;
        }
        /// <summary>He is over it: grumbling again, and one trick is new to him once more.</summary>
        public void Calmed()
        {
            BreakDue = false; Broke = true; Stage = 1; int worst = 0; for (int i = 1; i < seen.Length; i++) if (seen[i] > seen[worst]) worst = i; if (seen[worst] > 0) seen[worst]--; if (last == worst) last = -1; next = Time.time + 3f;
        }
        public void BreakStarted() => BreakDue = false;

        /// <summary>He knows this one.</summary>
        public void Refuse(Trick t, string line)
        {
            Stale?.Invoke(t);
            MischiefFx.Play("not_fooled", top); CatsBus.Say(P.HeadPoint + Vector3.up * 0.7f, line, new Color(0.94f, 0.56f, 0.47f)); CatsFoley.Voice("Painter_Shout", 0.8f); P.body.Face.Shout(0.5f);
        }

        // ------------------------------------------------------------------ innocence
        struct Hole { public Vector3 at; public float time; }
        readonly Hole[] holes = new Hole[16]; int hole; readonly float[] did = new float[4];
        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (f != Feat.Damage || c == null || n <= 0f) return; did[c.slot] = Time.time; ref var h = ref holes[hole]; Vector3 p = c.transform.position;
            if (Time.time - h.time < 1f && (h.at - p).sqrMagnitude < 0.25f) { h.time = Time.time; return; }
            hole = (hole + 1) % holes.Length; holes[hole] = new Hole { at = p, time = Time.time };
        }
        /// <summary>Honest eyes next to a hole that is still warm convince nobody.</summary>
        public bool ByFreshHole(Vector3 p) { foreach (var h in holes) if (h.time > 0f && Time.time - h.time < C.freshHoleSeconds && (h.at - p).sqrMagnitude < C.freshHoleMetres * C.freshHoleMetres) return true; return false; }
        public float CleanFor(PlayerCat c) => Time.time - did[c.slot];

        // ------------------------------------------------------------------ things: the bell, the sheet, the can
        Transform top, earL, earR, sheet, tray; Renderer sheetSkin; Material sheetMat; readonly List<Object> made = new List<Object>(); readonly Transform[] backs = new Transform[4];
        /// <summary>Above the painter's hat: effects that must not cover his face.</summary>
        public Transform Top => top;
        public Transform Back(PlayerCat c) { var t = backs[c.slot]; if (t == null) { t = backs[c.slot] = new GameObject("Back").transform; t.SetParent(c.transform, false); t.localPosition = new Vector3(0f, 0.42f, -0.05f); } return t; }
        Transform Point(string n) { var t = new GameObject(n).transform; t.SetParent(root, false); return t; }

        /// <summary>A loose copy of a model: no colliders, no part in his navigation.</summary>
        public static GameObject Spawn(GameObject prefab, Transform parent, string name)
        {
            var go = Instantiate(prefab, parent); go.name = name;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t != null && t.name.StartsWith("COL_")) t.gameObject.SetActive(false);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            return go;
        }
        public MischiefKit Kit => kit;

        void Props()
        {
            top = Point("Top"); earL = Point("EarL"); earR = Point("EarR");
            var b = Spawn(kit.doorbell, root, "Doorbell"); b.transform.SetPositionAndRotation(C.bellAt, Quaternion.identity); Bell = b.AddComponent<ToyBell>();
            var c = Spawn(kit.can, root, "PinkCan"); Can = c.AddComponent<ToyPinkCan>(); c.SetActive(false);
            tray = Spawn(kit.tray, root, "PinkTray").transform; tray.gameObject.SetActive(false);
            sheet = new GameObject("WorkSheet").transform; sheet.SetParent(root, false); sheet.gameObject.AddComponent<MeshFilter>().sharedMesh = Paper(0.62f, 1.05f, 0.05f);
            sheetSkin = sheet.gameObject.AddComponent<MeshRenderer>(); sheetSkin.sharedMaterial = sheetMat = Keep(new Material(kit.toon)); sheetSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sheet.gameObject.SetActive(false);
            crooked = new Crooked[5]; var wide = Paper(0.52f, 1.5f, 0f);
            for (int i = 0; i < crooked.Length; i++) { var g = new GameObject("CrookedStrip" + i); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = wide; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Keep(new Material(kit.toon)); r.enabled = false; crooked[i] = new Crooked { skin = r }; }
            for (int i = 0; i < swaths.Length; i++) swaths[i] = PaintSwath.Make(root);
        }
        T Keep<T>(T o) where T : Object { made.Add(o); return o; }

        /// <summary>A sheet lying on its back (y up), or, turned, hanging on a wall. curl lifts the far end like a roll.</summary>
        Mesh Paper(float w, float l, float curl)
        {
            const int N = 10; var v = new Vector3[(N + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new List<int>();
            for (int i = 0; i <= N; i++) { float k = i / (float)N, e = Mathf.Max(0f, (k - 0.7f) / 0.3f), a = e * 5.5f, y = curl * (1f - Mathf.Cos(a)), z = (Mathf.Min(k, 0.7f) - 0.5f) * l + curl * Mathf.Sin(a) + (curl <= 0f ? Mathf.Max(0f, k - 0.7f) * l : 0f); for (int s = 0; s < 2; s++) { v[i * 2 + s] = new Vector3((s - 0.5f) * w, y, z); uv[i * 2 + s] = new Vector2(s * w, k * l); } if (i < N) { int q = i * 2; tri.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3, q, q + 1, q + 2, q + 1, q + 3, q + 2 }); } }
            var m = Keep(new Mesh { name = "Paper", vertices = v, uv = uv, triangles = tri.ToArray() }); var n = new Vector3[v.Length]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up; m.normals = n; m.RecalculateBounds(); return m;
        }
        void Print(Material m, RoomId room) { if (HouseLook.Print(room, out var t, out var per)) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", per); } m.SetFloat("_OutlineWidth", 0f); m.SetFloat("_VertexAO", 0f); }

        Vector3 placeAt, placeN; bool placed, canPlaced; float canReady; RoomId placeRoom;
        public Vector3 CanAt { get; private set; }
        /// <summary>When he last had his roller on a wall.</summary>
        public float WorkedAt { get; private set; } = -9f;
        public Vector3 WorkedFrom { get; private set; } public Vector3 LastWall { get; private set; } public Vector3 LastN { get; private set; } public RenovationZone LastZone { get; private set; }
        public Vector3 TrayAt => tray.gameObject.activeSelf && Flat(tray.position - P.transform.position) < 1.6f ? tray.position : P.transform.position + P.transform.right * 0.8f;
        /// <summary>The can has been tipped into his tray; he has not noticed yet.</summary>
        public bool Poured { get; private set; }
        public PlayerCat PouredBy { get; private set; }
        public void Pour(PlayerCat by) { Poured = true; PouredBy = by; }
        public void PourDone(float wait) { Poured = false; if (canPlaced) Can.gameObject.SetActive(true); canReady = Time.time + wait; }
        public bool CanReady => canPlaced && !Poured && Time.time > canReady && !P.Acting;

        /// <summary>Lying here is lying on his work.</summary>
        public bool AtWork(Vector3 p) => placed && Mathf.Abs(p.y - placeAt.y) < 0.5f && (SheetOut && Flat(p - sheet.position) < 0.75f || Flat(p - placeAt) < C.loafMetres);
        /// <summary>A cat has lain down where he is heading.</summary>
        public bool Taken { get { if (!SheetOut) return false; foreach (var c in R.cats) if (c.Free && c.Innocent && AtWork(c.transform.position)) return true; return false; } }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        public Vector3 SheetAt => sheet.position; /// <summary>A sheet he has walked away from is just paper.</summary>
        public bool SheetOut => placed && sheet.gameObject.activeSelf && (Flat(sheet.position - P.transform.position) < 2.6f || P.work.Next(out var goes, out _) && Flat(goes - placeAt) < 1.2f);

        /// <summary>He brings his things along: a sheet of paper on one side of him, the tray and the can on the other.</summary>
        void Place(float dt)
        {
            var w = P.work; bool at = P.State == PainterState.Work && w.Working && w.Wall(out _, out _); if (at) { WorkedAt = Time.time; WorkedFrom = P.transform.position; LastZone = w.Zone; w.Wall(out var lw, out var ln); LastWall = lw; LastN = ln; }
            if (P.State != PainterState.Work || !w.Next(out var me, out var n)) return; if (placed && (me - placeAt).magnitude < 0.7f && Vector3.Dot(n, placeN) > 0.9f) return;
            foreach (var c in R.cats) if (c.Innocent && AtWork(c.transform.position) && Flat(P.transform.position - c.transform.position) < 3f) return;
            placed = true; placeAt = me; placeN = n; placeRoom = w.Zone != null ? w.Zone.room : RoomId.Living; Vector3 side = Vector3.Cross(Vector3.up, n), back = me + n * 0.12f; int first = Random.value < 0.5f ? 1 : -1; bool lies = false; canPlaced = false; int taken = 0; from = me;
            foreach (int s in new[] { first, -first }) if (!lies && Free(back + side * s * 0.95f, 0.33f, out var on) && P.Beside(on, me, out _)) { lies = true; taken = s; sheet.SetPositionAndRotation(on + Vector3.up * 0.018f, Quaternion.LookRotation(n) * Quaternion.Euler(0f, 12f * s, 0f)); Print(sheetMat, placeRoom); }
            foreach (int s in new[] { -first, first }) if (!canPlaced && s != taken && Tray(back, side * s, n, out var on, out var far))
            { canPlaced = true; tray.SetPositionAndRotation(on, Quaternion.LookRotation(-n)); CanAt = far; Can.Set(far, (on - far).normalized); }
            sheet.gameObject.SetActive(lies); tray.gameObject.SetActive(canPlaced); Can.gameObject.SetActive(canPlaced && !Poured); pop = 0f; if (lies) PaperPop(sheet.position);
        }
        /// <summary>Room for the tray and, beside or behind it, for the can.</summary>
        bool Tray(Vector3 back, Vector3 side, Vector3 n, out Vector3 on, out Vector3 far)
        {
            far = default; foreach (var a in new[] { side * 0.66f, side * 0.8f, side * 0.66f + n * 0.3f, side * 0.45f + n * 0.6f, side * 0.15f + n * 0.8f }) if (Free(back + a, 0.17f, out on)) foreach (var d in new[] { side * 0.42f, n * 0.42f, side * 0.3f + n * 0.3f, n * 0.42f - side * 0.2f }) if (Free(on + d, 0.11f, out far)) return true;
            on = default; return false;
        }
        float pop = 1f;
        void PaperPop(Vector3 at) => AudioManager.Play(Sfx.ClothRustle, at, 0.35f, 1.3f);
        Vector3 from;
        bool Free(Vector3 p, float r, out Vector3 on) => P.body.Sample(p, 0.12f, out on) && !Physics.Linecast(from + Vector3.up * 0.4f, on + Vector3.up * 0.4f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && !Physics.CheckBox(on + Vector3.up * 0.3f, new Vector3(r, 0.22f, r) * 0.9f, Quaternion.identity, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ what he leaves on the wall
        public readonly PaintSwath[] swaths = new PaintSwath[2];
        class Crooked { public MeshRenderer skin; public float born = -9f, fall = -1f; public Vector3 n, v; public Quaternion rot; }
        /// <summary>For the lab.</summary>
        public string CrookedNow { get { string s = ""; foreach (var k in crooked) if (k.skin.enabled) s += k.skin.transform.position.ToString("F2") + " "; return s; } }
        Crooked[] crooked; int nextCrooked; float crookedAt;
        void OnRip(PlayerCat c, Vector3 at, float share, RipSize size)
        {
            if (!On) return;
            foreach (var s in swaths) if (s.Busy && Beside(s.transform.position + Vector3.up * 0.8f, at, 0.6f)) s.Drop(-s.transform.forward * 1.1f + Vector3.up * 0.4f);
            foreach (var k in crooked) if (k.skin.enabled && k.fall < 0f && Beside(k.skin.transform.position, at, 0.55f)) { k.fall = 0f; k.v = k.n * 1.2f + Vector3.up * 0.5f; }
        }
        static bool Beside(Vector3 a, Vector3 b, float r) => Flat(a - b) < r && Mathf.Abs(a.y - b.y) < 1.7f;

        /// <summary>Boiling hands hang the paper three to five degrees off.</summary>
        void Crooks(float dt)
        {
            var w = P.work;
            if (Stage == 2 && P.State == PainterState.Work && w.Working && Time.time > crookedAt && w.Wall(out var at, out var n))
            {
                crookedAt = Time.time + 1.6f; var k = crooked[nextCrooked]; nextCrooked = (nextCrooked + 1) % crooked.Length; Vector3 side = Vector3.Cross(Vector3.up, n); float s = nextCrooked % 2 == 0 ? 1f : -1f;
                Print(k.skin.sharedMaterial, w.Zone.room); k.n = n; k.fall = -1f; k.born = Time.time; k.skin.transform.SetPositionAndRotation(at + side * s * 0.34f + n * (0.008f + 0.002f * nextCrooked), Quaternion.AngleAxis(s * Random.Range(3f, 5f), n) * Quaternion.LookRotation(Vector3.up, n)); k.skin.enabled = true;
            }
            foreach (var k in crooked)
            {
                if (!k.skin.enabled) continue; var t = k.skin.transform; t.localScale = new Vector3(1f, 1f, Mathf.SmoothStep(0.02f, 1f, (Time.time - k.born) / 0.35f)); if (k.fall < 0f) continue;
                k.fall += dt; k.v += Vector3.down * 5f * dt; t.position += k.v * dt; t.Rotate(140f * dt, 25f * dt, 0f, Space.Self); if (k.fall > 0.9f) k.skin.enabled = false;
            }
        }

        // ------------------------------------------------------------------ sight and sound of his temper
        float next, steamAt, shakeAt, flush; int hum, boilL, boilR; Material[] skins; static readonly int Flush = Shader.PropertyToID("_Flush"), FlushAt = Shader.PropertyToID("_FlushAt");
        bool Quiet => P.State == PainterState.Gagged || P.State == PainterState.Scripted || P.Acting;

        void Temper(float dt)
        {
            bool free = !Quiet, calm = free && (P.State == PainterState.Work || P.State == PainterState.Admire || P.State == PainterState.LookAround || P.State == PainterState.Doubt);
            bool sings = Stage == 0 && P.State == PainterState.Work && P.work.Working || Stage == 0 && P.State == PainterState.Admire;
            Hold(ref hum, sings, "anger0_hum", top); bool boils = Stage >= 2 && P.State != PainterState.Breakdown && !(P.State == PainterState.Gagged && P.CurrentGag == Gag.Bucket) && P.State != PainterState.Scripted;
            Hold(ref boilR, boils, "anger2_boil", earR); Hold(ref boilL, boils, "anger2_boil", earL, true);
            if (sings && Time.time > next) { next = Time.time + Random.Range(8f, 14f); CatsFoley.Voice("Painter_Hum", 0.8f); }
            if (Stage == 1 && calm && Time.time > next) { next = Time.time + Random.Range(4f, 6f); MischiefFx.Play("anger1_grumble", top); CatsFoley.Voice("Painter_Grumble", 0.8f); }
            if (boils)
            {
                DemoSound.Loop("Boil_Loop", P.HeadPoint, 0.5f);
                if (Time.time > steamAt) { steamAt = Time.time + Mathf.Lerp(3f, 1.4f, Mathf.Clamp01((Time.time - boilFrom) / 8f)); DemoSound.Play("Steam_Ears", P.HeadPoint); }
                if (calm && Time.time > shakeAt) { shakeAt = Time.time + 1.5f; DemoSound.Play("Roller_Shake", P.body.GripPoint, 0.8f); }
            }
            else boilFrom = Time.time;
            flush = Mathf.MoveTowards(flush, Stage == 2 ? 1f : Stage == 3 ? 0.75f : 0f, dt); Blush(flush);
        }
        float boilFrom;
        static void Hold(ref int h, bool on, string id, Transform at, bool mirror = false) { if (on && h == 0) h = MischiefFx.Play(id, at, mirror: mirror); else if (!on && h != 0) { MischiefFx.Stop(h); h = 0; } }

        /// <summary>Face and ears go red: a share of red on skin colours around his head (ToonLit).</summary>
        public void Blush(float k)
        {
            if (skins == null) { var l = new List<Material>(); foreach (var r in P.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(Flush)) l.Add(Keep(r.material)); skins = l.ToArray(); }
            Vector3 h = P.body.Head.position + Vector3.up * 0.1f; foreach (var m in skins) { m.SetFloat(Flush, k); m.SetVector(FlushAt, h); }
        }

        readonly TrailRenderer[] glows = new TrailRenderer[8]; Material glowMat;
        /// <summary>Claws that glow: two short bright ribbons behind the front paws.</summary>
        void Glow(int slot, bool on)
        {
            var c = R.allCats[slot]; if (glowMat == null) { glowMat = Keep(EmergentMessSystem.MakeTransparentUnlit("ClawGlow")); glowMat.SetColor("_BaseColor", new Color(1f, 0.80f, 0.34f, 0.9f)); }
            for (int i = 0; i < 2; i++)
            {
                ref var t = ref glows[slot * 2 + i];
                if (t == null) { var paw = SfUtil.FindDeep(c.transform, i == 0 ? "PawF.L" : "PawF.R"); if (paw == null) continue; var go = new GameObject("Glow") { layer = c.gameObject.layer }; go.transform.SetParent(paw, false); t = go.AddComponent<TrailRenderer>(); t.sharedMaterial = glowMat; t.time = 0.22f; t.minVertexDistance = 0.02f; t.widthCurve = AnimationCurve.Linear(0f, 0.055f, 1f, 0f); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                t.emitting = on; if (!on) continue; t.Clear();
            }
        }

        /// <summary>A tear, right where the paper gives. Returns true when the new scraps replace the old ones.</summary>
        public static bool Torn(Panel p, Vector3 at, RipSize size)
        {
            if (!On || size == RipSize.Wall || p == null || p.floor) return false; Color tone = PaperBits.Tone(p, at);
            if (size == RipSize.Strip) MischiefFx.PlayAt("wreck_strip", at, tone); else MischiefFx.PlayAt("wreck_small", at, tone);
            if (Raging) { MischiefFx.PlayAt("rampage_claw", at, tone); DemoSound.Play("Claw_Heavy", at, 0.8f); }
            return true;
        }

        // ------------------------------------------------------------------ tick
        public void ResetForRound(bool full)
        {
            System.Array.Clear(seen, 0, seen.Length); System.Array.Clear(holes, 0, holes.Length); for (int i = 0; i < did.Length; i++) did[i] = -99f; last = -1; Grace = false; Stage = 0; Broke = BreakDue = placed = canPlaced = Poured = false; canReady = 0f; next = Time.time + 2f; flush = 0f; crookedAt = 0f;
            Shut(false); Clear();
        }
        void Clear()
        {
            hum = boilL = boilR = 0; MischiefFx.StopAll(); if (sheet == null) return; sheet.gameObject.SetActive(false); tray.gameObject.SetActive(false); Can.gameObject.SetActive(false); placed = false;
            foreach (var s in swaths) s.Clear(); foreach (var k in crooked) k.skin.enabled = false; if (P != null) Blush(0f);
        }
        bool live;

        void LateUpdate()
        {
            if (kit == null || R == null || P == null) return; bool on = On; if (Bell.gameObject.activeSelf != on) Bell.gameObject.SetActive(on);
            bool play = on && MS != null && MS.IsPlaying; if (!play) { if (live && (MS == null || !R.Paused)) { live = false; Shut(false); Clear(); } return; }
            live = true; float dt = Time.deltaTime; if (dt <= 0f) return;
            Vector3 h = P.body.Head.position; Vector3 r = P.transform.right; top.position = h + Vector3.up * (P.State == PainterState.Breakdown ? 0.52f : 0.74f); earL.position = h + Vector3.up * 0.13f - r * 0.27f; earR.position = h + Vector3.up * 0.13f + r * 0.27f;
            MischiefFx.Dim = ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout ? 0.8f : 1f;
            if (rageUntil > 0f && Time.time >= rageUntil) Shut(true);
            Place(dt); pop = Mathf.Min(1f, pop + dt * 4f); float z = 1f + 0.25f * Mathf.Sin(pop * Mathf.PI) * (1f - pop); if (placed) { sheet.localScale = new Vector3(z, 1f, z); tray.localScale = Vector3.one * z; }
            Crooks(dt); Temper(dt);
        }
    }
}
