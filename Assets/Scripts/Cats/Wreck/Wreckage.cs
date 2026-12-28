using System;
using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum RipSize { Small, Strip, Wall }

    /// <summary>One face the claws can tear: a side of a wall between two corners, or the floor of a room.</summary>
    public class Panel
    {
        public RenovationZone zone; public bool floor, main; public Vector3 origin, u, v, n; public Vector2 size;
        public int w, h, count; public bool[] torn, live; public float[] grain; public Texture2D map; public byte[] pixels; public bool dirty, busy;
        /// <summary>What is on screen (0 whole .. 1 torn) and when a cell may start to change: a tear runs, it does not blink.</summary>
        public float[] show, start;
        public readonly List<Material> mats = new List<Material>(); public readonly Dictionary<int, PaperStrip> flaps = new Dictionary<int, PaperStrip>();
        public struct Piece { public Rect rect; public Texture paper; public Vector2 scale; public Color tint; public Vector4 grade; }
        public readonly List<Piece> pieces = new List<Piece>(); public float strips;
        /// <summary>Which hung sheets are completely off: each one is a small victory of its own.</summary>
        public bool[] gone;
        public int Sheet(float x) => Mathf.Clamp((int)(x / size.x * strips), 0, Mathf.Max(0, (int)strips - 1));
        /// <summary>No paper left on this sheet, and there was enough of it to be worth a cheer.</summary>
        public bool Bare(int sheet)
        {
            int had = 0;
            for (int x = 0; x < w; x++)
            {
                if (Sheet((x + 0.5f) * size.x / w) != sheet) continue;
                for (int y = 0; y < h; y++) { int i = y * w + x; if (!live[i]) continue; if (!torn[i]) return false; had++; }
            }
            return had * size.y / h * size.x / w > 0.6f;
        }

        public Vector2 On(Vector3 p) => new Vector2(Vector3.Dot(p - origin, u), Vector3.Dot(p - origin, v));
        public Vector3 World(Vector2 m) => origin + u * m.x + v * m.y;
        public Vector2 Mid(int i) => new Vector2((i % w + 0.5f) * size.x / w, (i / w + 0.5f) * size.y / h);
        public Vector3 Centre => World(size * 0.5f);
        bool Live(Vector2 m) { int x = Mathf.Clamp((int)(m.x / size.x * w), 0, w - 1), y = Mathf.Clamp((int)(m.y / size.y * h), 0, h - 1); return live[y * w + x]; }

        /// <summary>The nearest point that really is wall: doors and windows are holes.</summary>
        public Vector3 Closest(Vector3 p)
        {
            var m = On(p); m = new Vector2(Mathf.Clamp(m.x, 0.02f, size.x - 0.02f), Mathf.Clamp(m.y, 0.02f, size.y - 0.02f));
            if (Live(m)) return World(m);
            for (float d = 0.1f; d < 1.6f; d += 0.1f) foreach (float s in Sides) { var q = new Vector2(m.x + d * s, m.y); if (q.x > 0f && q.x < size.x && Live(q)) return World(q); }
            return World(new Vector2(-99f, 0f));
        }
        static readonly float[] Sides = { 1f, -1f };
        public float Distance(Vector3 p) => Vector3.Distance(p, Closest(p));

        /// <summary>Strips go up left to right, each from the ceiling down; only paper that hangs can be torn.</summary>
        public bool Hung(int i)
        {
            float max = zone.maxB; if (max > 0.999f) return true;
            float x = (i % w + 0.5f) / w, y = (i / w + 0.5f) / h; if (floor) return y < max;
            return Mathf.Clamp01(max * strips - Mathf.Floor(x * strips)) * 1.05f > 1f - y;
        }
        /// <summary>Is there paper left to hook into around this point?</summary>
        public bool Whole(Vector2 m, float dx, float dy)
        {
            int x0 = Mathf.Clamp((int)((m.x - dx) / size.x * w), 0, w - 1), x1 = Mathf.Clamp((int)((m.x + dx) / size.x * w), 0, w - 1), y0 = Mathf.Clamp((int)((m.y - dy) / size.y * h), 0, h - 1), y1 = Mathf.Clamp((int)((m.y + dy) / size.y * h), 0, h - 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { int i = y * w + x; if (live[i] && !torn[i] && Hung(i)) return true; }
            return false;
        }
        /// <summary>-1 or 1: the side where the nearest paper a paw can reach is; 0 = none on this wall.</summary>
        public float Toward(float x)
        {
            for (float d = 0.3f; d < size.x; d += 0.2f) { bool r = x + d < size.x - 0.1f && Whole(new Vector2(x + d, 0.8f), 0.1f, 0.6f), l = x - d > 0.1f && Whole(new Vector2(x - d, 0.8f), 0.1f, 0.6f); if (r || l) return r ? 1f : -1f; }
            return 0f;
        }
        /// <summary>A hole with whole paper right above it.</summary>
        public bool Edge(int i) => torn[i] && i + w < torn.Length && live[i + w] && !torn[i + w] && Hung(i + w);
    }

    /// <summary>
    /// Every wall of a room and its whole floor can be torn, where the claws really are. A room's walls are one job, its floor another: the numbers stay in the
    /// room's RenovationZone, this only draws them. The torn share follows the damage of the zone (Want), so more surface does not change the balance; the bar itself reads RenovationZone.BarValue.
    /// Tears appear on the beat of the claws, the painter closes them starting from where he works.
    /// Attaches itself next to CatsRound and reads the wall skins of the level; the scene does not know about it.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class Wreckage : MonoBehaviour, IRoundResettable
    {
        public static Wreckage Instance { get; private set; }
        /// <summary>Paper came off: who, where, share of the whole renovation (0..1), how big the moment is.</summary>
        public static event Action<PlayerCat, Vector3, float, RipSize> Ripped;
        const float Cell = 0.2f, Late = 1.3f, FloorLift = 0.010f, TearSpeed = 4.2f, TearWait = 0.7f;

        class Work
        {
            public RenovationZone zone; public readonly List<Panel> panels = new List<Panel>(); public int cells, count; public Panel main;
            public Vector3 last; public bool touched; public PlayerCat by; public float ripAt, peak, worth, shown = -1f; public bool bare;
        }

        readonly Dictionary<RenovationZone, Work> works = new Dictionary<RenovationZone, Work>(); readonly List<Panel> all = new List<Panel>();
        readonly List<PaperStrip> falling = new List<PaperStrip>(); readonly Stack<PaperStrip> spare = new Stack<PaperStrip>(); readonly List<int> stale = new List<int>();
        float[] cost = new float[4096]; int[] order = new int[4096]; Panel[] owner = new Panel[4096]; int[] cell = new int[4096];
        Material scrap; Shader surface; Texture2D torn, tornFloor; Texture2D[] raws;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Ripped = null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded;
            Attach();
        }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<Wreckage>() == null) r.gameObject.AddComponent<Wreckage>(); }

        void Awake()
        {
            Instance = this;
            scrap = new Material(Resources.Load<Shader>("Cats/PaperScrap")) { name = "PaperScrap" };
            torn = Resources.Load<Texture2D>("Cats/T_Torn"); tornFloor = Resources.Load<Texture2D>("Cats/T_Torn_Floor"); surface = Shader.Find("SixtyFun/RenovationSurface");
            raws = new[] { Resources.Load<Texture2D>("Cats/T_Raw_Strip"), Resources.Load<Texture2D>("Cats/T_Raw_Patch"), Resources.Load<Texture2D>("Cats/T_Raw_Paste") };
            Map(); PaperBits.Make(gameObject, all);
        }
        void Start() => MatchStateController.Instance?.RegisterResettable(this);
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var p in all) { if (p.map != null) Destroy(p.map); foreach (var m in p.mats) if (m != null) Destroy(m); }
            if (scrap != null) Destroy(scrap);
        }

        public void ResetForRound(bool full)
        {
            foreach (var k in works.Values)
            {
                k.count = 0; k.peak = k.worth = 0f; k.by = null; k.bare = k.touched = false; k.shown = -1f;
                foreach (var p in k.panels) { Array.Clear(p.torn, 0, p.torn.Length); Array.Clear(p.show, 0, p.show.Length); Array.Clear(p.gone, 0, p.gone.Length); p.busy = false; p.count = 0; p.dirty = true; }
                Flush(k);
            }
            foreach (var f in falling) Return(f); falling.Clear(); PaperBits.Clear();
        }

        // ------------------------------------------------------------------ which surfaces belong to which job
        /// <summary>Which stage of the job a room is in while its walls are raw: old paper coming off, holes being filled, paste going on.</summary>
        static int Stage(RoomId r) => r == RoomId.Living || r == RoomId.Bedroom ? 2 : r == RoomId.Kitchen || r == RoomId.Kids || r == RoomId.Laundry ? 1 : 0;

        void Map()
        {
            var walls = new Dictionary<RoomId, Work>(); var floors = new Dictionary<RoomId, Work>();
            foreach (var z in FindObjectsByType<RenovationZone>(FindObjectsSortMode.None))
            {
                var k = works[z] = new Work { zone = z }; z.LocalDamage = true;
                if (z.IsFloor) floors[z.room] = k; else walls[z.room] = k;
            }
            foreach (var k in works.Values) { if (k.zone.IsFloor) RoomFloor(k); else MainWall(k); }
            var apartment = GameObject.Find("Apartment"); var skins = apartment != null ? apartment.transform.Find("Skins") : null;
            if (skins != null) SideWalls(apartment.transform, skins, walls, floors);
            foreach (var k in works.Values) { foreach (var p in k.panels) { foreach (bool b in p.live) if (b) k.cells++; all.Add(p); p.dirty = true; } Flush(k); }
        }

        Panel Make(Work k, Vector3 origin, Vector3 u, Vector3 v, Vector3 n, Vector2 size, bool floor)
        {
            var p = new Panel { zone = k.zone, floor = floor, origin = origin, u = u, v = v, n = n, size = size, w = Mathf.Max(1, Mathf.RoundToInt(size.x / Cell)), h = Mathf.Max(1, Mathf.RoundToInt(size.y / Cell)) };
            int c = p.w * p.h; p.torn = new bool[c]; p.live = new bool[c]; p.grain = new float[c]; p.pixels = new byte[c]; p.show = new float[c]; p.start = new float[c]; p.strips = Mathf.Max(1f, Mathf.Round(size.x / 0.55f)); p.gone = new bool[(int)p.strips];
            float seed = Mathf.Abs(origin.x * 1.7f + origin.z * 3.1f) + 5f;
            for (int i = 0; i < c; i++) p.grain[i] = Mathf.PerlinNoise(i % p.w * 0.9f + seed, i / p.w * 0.35f + seed) * 0.45f;
            p.map = new Texture2D(p.w, p.h, TextureFormat.R8, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Torn" };
            k.panels.Add(p); return p;
        }

        void MainWall(Work k)
        {
            var z = k.zone; var t = z.transform; var size = new Vector2(t.lossyScale.x, t.lossyScale.y); Vector3 n = z.Normal, u = Vector3.Cross(n, Vector3.up);
            var c = t.position + n * t.lossyScale.z * 0.5f; var p = Make(k, c - u * size.x * 0.5f - Vector3.up * size.y * 0.5f, u, Vector3.up, n, size, false); p.main = true; k.main = p;
            for (int i = 0; i < p.live.Length; i++) p.live[i] = true;
            var r = z.GetComponent<Renderer>(); var m = r.sharedMaterial; var tex = m.GetTexture("_CleanTex"); var scale = m.GetTextureScale("_CleanTex"); var ink = House; var grade = HouseLook.Grade(z.room, false, false);
            if (HouseLook.Print(z.room, out var print, out var rep)) { tex = print; scale = rep; ink = Color.white; grade = Vector4.one; }
            var mat = Skin(p, tex, scale, ink, false, false); p.pieces.Add(new Panel.Piece { rect = new Rect(0f, 0f, size.x, size.y), paper = tex, scale = scale, tint = ink, grade = grade });
            var ms = r.sharedMaterials; ms[0] = mat; r.sharedMaterials = ms; r.SetPropertyBlock(null); z.OwnSkin = true;
        }

        static readonly Color House = new Color(0.76f, 0.76f, 0.74f);

        /// <summary>The job floor was a rug-sized rectangle; now it is the floor of the room.</summary>
        void RoomFloor(Work k)
        {
            var z = k.zone; var room = Array.Find(FindObjectsByType<ApartmentRoom>(FindObjectsSortMode.None), r => r.id == z.room); var b = z.GetComponent<Renderer>().bounds;
            float y = b.max.y - 0.012f + FloorLift; Vector2 lo = new Vector2(b.min.x, b.min.z), hi = new Vector2(b.max.x, b.max.z);
            if (room != null) { lo = new Vector2(room.transform.position.x - room.size.x * 0.5f + 0.075f, room.transform.position.z - room.size.z * 0.5f + 0.075f); hi = new Vector2(room.transform.position.x + room.size.x * 0.5f - 0.075f, room.transform.position.z + room.size.z * 0.5f - 0.075f); }
            var size = hi - lo; var p = Make(k, new Vector3(lo.x, y, lo.y), Vector3.right, Vector3.forward, Vector3.up, size, true); p.main = true; k.main = p;
            for (int i = 0; i < p.live.Length; i++) p.live[i] = true;
            var tex = z.GetComponent<Renderer>().sharedMaterial.GetTexture("_CleanTex"); p.pieces.Add(new Panel.Piece { rect = new Rect(Vector2.zero, size), paper = tex, scale = Vector2.one, tint = House, grade = HouseLook.Grade(z.room, true, false) });
            var mesh = new Mesh { name = "RoomFloor" }; mesh.vertices = new[] { Vector3.zero, new Vector3(size.x, 0f, 0f), new Vector3(size.x, 0f, size.y), new Vector3(0f, 0f, size.y) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            var go = new GameObject("RoomFloor_" + z.zoneId) { layer = 2 }; go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(p.origin, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Skin(p, tex, Vector2.one, House, false, false); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            z.GetComponent<Renderer>().enabled = false; z.OwnSkin = true;
        }

        /// <summary>The other walls: thin wallpaper and panelling quads the level builder put on every face. All quads of one face make one panel.</summary>
        void SideWalls(Transform apartment, Transform skins, Dictionary<RoomId, Work> walls, Dictionary<RoomId, Work> floors)
        {
            var rooms = FindObjectsByType<ApartmentRoom>(FindObjectsSortMode.None); var faces = new Dictionary<(Work, int, int), List<(Renderer r, Bounds b)>>(); var normals = new Dictionary<(Work, int, int), Vector3>();
            foreach (Transform t in skins)
            {
                if (!t.name.StartsWith("Skin_Wall_")) continue;
                var r = t.GetComponent<Renderer>(); var b = r.bounds; bool x = b.size.x < b.size.z;             // batched meshes cannot be read, the thin side of the box is enough
                string wall = t.name.Substring(5, t.name.Length - 7); wall = wall.Substring(0, wall.LastIndexOf('_')); var box = apartment.Find(wall); if (box == null || box.childCount == 0) continue;
                Renderer body = null; foreach (Transform c in box) if ((c.name.StartsWith("Wall_") || c.name.StartsWith("Zone_")) && c.TryGetComponent(out body)) break;
                if (body == null) continue;
                float side = x ? b.center.x - body.bounds.center.x : b.center.z - body.bounds.center.z; Vector3 n = (x ? Vector3.right : Vector3.forward) * Mathf.Sign(side);
                var room = Array.Find(rooms, q => q.Contains(b.center + n * 0.3f) && b.center.y > q.transform.position.y && b.center.y < q.transform.position.y + 3.1f); if (room == null) continue;
                if (!walls.TryGetValue(room.id, out var k) && !floors.TryGetValue(room.id, out k)) continue;            // gallery, stairs, attic: the painter has no job there
                var key = (k, Mathf.RoundToInt((x ? b.center.x : b.center.z) * 20f), (x ? 1 : 2) * (side > 0f ? 1 : -1));
                if (!faces.TryGetValue(key, out var l)) { faces[key] = l = new List<(Renderer, Bounds)>(); normals[key] = n; }
                l.Add((r, b));
            }
            foreach (var f in faces)
            {
                var k = f.Key.Item1; Vector3 n = normals[f.Key], u = Vector3.Cross(n, Vector3.up); var sum = f.Value[0].b; foreach (var q in f.Value) sum.Encapsulate(q.b);
                float wide = Mathf.Max(sum.size.x, sum.size.z); Vector3 c = sum.center;
                var p = Make(k, c - u * wide * 0.5f - Vector3.up * sum.size.y * 0.5f, u, Vector3.up, n, new Vector2(wide, sum.size.y), false);
                foreach (var (r, b) in f.Value)
                {
                    var m = r.sharedMaterial; if (m == null || !m.HasProperty("_BaseMap")) continue;
                    var lo = p.On(b.center) - new Vector2(Mathf.Max(b.size.x, b.size.z), b.size.y) * 0.5f; var rect = new Rect(lo, new Vector2(Mathf.Max(b.size.x, b.size.z), b.size.y));
                    for (int i = 0; i < p.live.Length; i++) if (rect.Contains(p.Mid(i))) p.live[i] = true;
                    bool panelling = m.name.Contains("DA_") || m.name.Contains("WT_"); var tex = m.GetTexture("_BaseMap"); var tint = m.GetColor("_BaseColor");
                    if (!panelling && HouseLook.Print(k.zone.room, out var print, out var rep)) { r.sharedMaterial = Skin(p, print, rep, Color.white, false, false); p.pieces.Add(new Panel.Piece { rect = rect, paper = print, scale = rep, tint = Color.white, grade = Vector4.one }); continue; }
                    r.sharedMaterial = Skin(p, tex, Vector2.one, tint, true, panelling); p.pieces.Add(new Panel.Piece { rect = rect, paper = tex, scale = new Vector2(2f, panelling ? 1.11f : 2f), tint = tint, grade = HouseLook.Grade(k.zone.room, false, panelling) });
                }
            }
        }

        Material Skin(Panel p, Texture clean, Vector2 scale, Color tint, bool skinUv, bool panelling)
        {
            var m = new Material(surface) { name = "Wreck" };
            m.SetTexture("_CleanTex", clean); m.SetTextureScale("_CleanTex", scale); m.SetTexture("_OldTex", raws[0]); m.SetTexture("_RawTex", raws[Stage(p.zone.room)]); m.SetTexture("_TornTex", p.floor ? tornFloor : torn); m.SetTexture("_TornMap", p.map);
            m.SetFloat("_Local", 1f); m.SetFloat("_IsFloor", p.floor ? 1f : 0f); m.SetFloat("_SkinUv", skinUv ? 1f : 0f); m.SetFloat("_Panelling", panelling ? 1f : 0f); m.SetColor("_HouseTint", tint); m.SetFloat("_WipeStripes", 6f);
            m.SetFloat("_Strips", p.strips); m.SetVector("_TexScale", p.size); m.SetVector("_PanelO", p.origin); m.SetVector("_PanelU", p.u); m.SetVector("_PanelV", p.v);
            HouseLook.Paint(m, p.zone.room, p.floor, p.main); p.mats.Add(m); return m;
        }

        // ------------------------------------------------------------------ questions of the others
        /// <summary>The wall a paw at this point can hook into.</summary>
        public static Panel Wall(Vector3 probe, float reach)
        {
            if (Instance == null) return null; Panel best = null;
            foreach (var p in Instance.all)
            {
                if (p.floor || p.zone.Clean < 0.02f) continue;
                float off = Vector3.Dot(probe - p.origin, p.n); if (off < 0f || off > reach) continue;
                float d = p.Distance(probe); if (d < reach) { reach = d; best = p; }
            }
            return best;
        }

        public static Panel Floor(Vector3 feet)
        {
            if (Instance == null) return null;
            foreach (var p in Instance.all) if (p.floor && p.zone.Clean > 0.02f && Under(p, feet)) return p;
            return null;
        }
        public static bool Under(Panel p, Vector3 feet) { var m = p.On(feet); return Mathf.Abs(feet.y - p.origin.y) < 0.16f && m.x > 0f && m.y > 0f && m.x < p.size.x && m.y < p.size.y; }

        /// <summary>Where the painter should stand for this job: the face that lost most, else the main one.</summary>
        public static Panel Focus(RenovationZone z)
        {
            if (Instance == null || !Instance.works.TryGetValue(z, out var k)) return null;
            Panel best = k.main; foreach (var p in k.panels) if (p.count > best.count) best = p;
            return best;
        }

        /// <summary>How far from the wall he sits: his forehead just touches it.</summary>
        public const float SeatOff = 0.62f;
        /// <summary>A free place in front of a wall of this storey, the nearest one he can walk to: here he sits down and talks to the paper.</summary>
        /// <summary>For the lab: why places were refused.</summary>
        public static string SeatLog = "";
        public static bool SeatByWall(Vector3 from, PainterBody body, out Vector3 stand, out Vector3 normal)
        {
            stand = from; normal = Vector3.forward; if (Instance == null) return false; int far = 0, hole = 0, nav = 0, box = 0; float best = 6f; int solid = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            foreach (var p in Instance.all)
            {
                if (p.floor || p.origin.y - from.y < -0.7f || p.origin.y - from.y > 1.5f) continue;                 // over a dado the paper starts at the height of his nose
                for (float x = 0.5f; x < p.size.x - 0.45f; x += 0.35f)
                {
                    Vector3 q = p.World(new Vector2(x, 0f)) + p.n * SeatOff; q.y = from.y; float d = (q - from).magnitude; if (d >= best) { far++; continue; } if (p.Distance(new Vector3(q.x, Mathf.Max(from.y + 0.8f, p.origin.y + 0.15f), q.z)) > SeatOff + 0.05f) { hole++; continue; } if (!body.Sample(q, 0.2f, out var on)) { nav++; continue; }
                    if (new Vector2(on.x - q.x, on.z - q.z).magnitude > 0.13f || Physics.CheckBox(q - p.n * 0.22f + Vector3.up * 0.6f, new Vector3(0.18f, 0.35f, 0.18f), Quaternion.identity, solid, QueryTriggerInteraction.Ignore) || !Physics.Raycast(q + Vector3.up * 0.8f, -p.n, SeatOff + 0.15f, solid, QueryTriggerInteraction.Ignore)) { box++; continue; }
                    if (Physics.Linecast(from + Vector3.up * 0.9f, q + Vector3.up * 0.9f, solid, QueryTriggerInteraction.Ignore)) d += 2.5f; if (d >= best) continue; best = d; stand = new Vector3(q.x, on.y, q.z); normal = p.n;
                }
            }
            SeatLog = "far " + far + " hole " + hole + " nav " + nav + " box " + box; return best < 6f;
        }

        // ------------------------------------------------------------------ tearing
        /// <summary>
        /// Paper comes off here, now: everything ruined since the last call, or only a share of it when a longer move spreads it out.
        /// held = the strip is in the claws, do not throw another one. quiet = part of a longer move: no sound of its own, the bar hears about it with the next loud one.
        /// narrow = a column (slide), flat = a band (run).
        /// </summary>
        public static void Rip(Panel p, Vector3 at, PlayerCat by, RipSize? size, bool held = false, bool quiet = false, float share = 1f, bool narrow = false, bool flat = false, float pitch = 1f, float volume = 0.8f)
        { if (Instance != null && p != null) Instance.Rip(Instance.works[p.zone], p, at, by, size, held, quiet, share, pitch, volume, narrow, flat); }

        /// <summary>Damage is being done here; the tear itself waits for the beat.</summary>
        public static void Touch(RenovationZone z, Vector3 at, PlayerCat by)
        {
            if (Instance == null || z == null || !Instance.works.TryGetValue(z, out var k)) return;
            k.last = at; k.by = by; k.touched = true;
        }

        /// <summary>Is there still paper near this point that nobody has paid for yet? Damage waits for its tear, so what is owed is taken off first.</summary>
        public static bool Within(Panel at, Vector3 hit, float reach)
        {
            if (Instance == null || at == null) return false; var k = Instance.works[at.zone]; int owed = Mathf.Max(0, Want(k) - k.count);
            foreach (var p in k.panels) if (p.floor == at.floor) for (int i = 0; i < p.torn.Length; i++) if (p.live[i] && !p.torn[i] && p.Hung(i) && Near(p, i, hit, reach) && --owed < 0) return true;
            return false;
        }
        static bool Near(Panel p, int i, Vector3 hit, float reach) { Vector3 d = p.World(p.Mid(i)) - hit; return d.x * d.x + d.z * d.z < reach * reach; }

        int Gather(Work k, bool wantTorn, Panel at = null, Vector3 hit = default)
        {
            int n = 0; float reach = Mischief.Reach + 0.1f;
            foreach (var p in k.panels)
                for (int i = 0; i < p.torn.Length; i++)
                {
                    if (!p.live[i] || p.torn[i] != wantTorn || !wantTorn && !p.Hung(i)) continue;
                    if (at != null && (p.floor != at.floor || !Near(p, i, hit, reach))) continue;
                    if (n == cost.Length) { Array.Resize(ref cost, n * 2); Array.Resize(ref order, n * 2); Array.Resize(ref owner, n * 2); Array.Resize(ref cell, n * 2); }
                    owner[n] = p; cell[n] = i; order[n] = n; n++;
                }
            return n;
        }

        void Rip(Work k, Panel at, Vector3 hit, PlayerCat by, RipSize? want, bool held, bool quiet, float part, float pitch, float volume, bool narrow, bool flat)
        {
            k.ripAt = Time.time; k.last = hit; k.by = by; k.touched = true;
            bool had = held || at.Whole(at.On(hit), 0.3f, 0.5f); int need = Want(k) - k.count, n = 0; if (part < 1f && need > 0) need = Mathf.Max(1, Mathf.CeilToInt(need * part));
            Vector2 lo = Vector2.one * 99f, hi = -lo; int here = 0;
            if (need > 0 && (n = Gather(k, false, at, hit)) > 0)
            {
                need = Mathf.Min(need, n); var q = at.On(hit); int home = at.Sheet(q.x); float wx = narrow ? 2.6f : flat ? 0.7f : 1.7f, wy = narrow ? 0.7f : flat ? 1.7f : 0.75f, rough = narrow || flat ? 0.5f : 1f;
                for (int j = 0; j < n; j++)
                {
                    var p = owner[j]; int i = cell[j]; var m = p.Mid(i);
                    if (p != at) { cost[j] = 3f + (p.floor != at.floor ? 8f : 0f) + Vector3.Distance(p.World(m), hit) * 1.2f + p.grain[i]; continue; }       // this face is bare: the neighbours lose their paper too
                    var d = m - q; cost[j] = p.floor ? d.magnitude + p.grain[i] : Mathf.Abs(d.x) * wx + Mathf.Abs(d.y) * wy + p.grain[i] * rough + (flat ? 0f : Mathf.Abs(p.Sheet(m.x) - home) * 1.3f);               // paper gives way upwards, sheet by sheet along the seams
                }
                Array.Sort(cost, order, 0, n);
                for (int j = 0; j < need; j++)
                {
                    var p = owner[order[j]]; int i = cell[order[j]]; p.torn[i] = true; p.count++; p.dirty = true; k.count++;
                    p.start[i] = Time.time + Mathf.Min(TearWait, Vector3.Distance(p.World(p.Mid(i)), hit) / TearSpeed);
                    if (p == at) { here++; lo = Vector2.Min(lo, p.Mid(i)); hi = Vector2.Max(hi, p.Mid(i)); }
                }
                Flush(k); if (!at.floor && by != null) Sheets(k, at, by);
            }
            if (quiet && by != null && here > 0 && !at.floor) PaperBits.Burst(at, hit, at.n * 0.9f + Vector3.up * 0.3f, 1, 1f, 0.15f);
            if (quiet || by == null || !want.HasValue) return;

            float value = k.zone.BarValue, share = Mathf.Max(0f, k.worth - value) * k.zone.weight / Mathf.Max(1f, MatchStateController.Instance.TotalWeight); k.worth = value;
            bool bare = !k.bare && k.zone.Clean < 0.03f && k.peak > 0.5f; var size = bare ? RipSize.Wall : want.Value;
            Vector3 spot = hit + at.n * 0.05f;
            bool paper = had || here > 0;
            if (at.floor) { PaperSound.Dig(by, by.transform.position, pitch, volume); if (size != RipSize.Small) PaperSound.Rip(by, spot, size, here, pitch, volume); JuiceVfxPool.Play(Vfx.WoodChips, spot, Quaternion.LookRotation(at.n), null, size == RipSize.Small ? 0.45f : 0.9f); }
            else if (!paper) PaperSound.Plaster(by, spot, volume * 0.8f);
            else PaperSound.Rip(by, spot, size, here, pitch, volume);
            if (!at.floor && !(paper && Mischief.Torn(at, spot, size)))
            {
                PaperBits.Burst(at, spot, at.n * 1.5f + Vector3.up * 1.1f, paper ? size == RipSize.Small ? 5 + Mathf.Min(here, 8) : size == RipSize.Strip ? 26 : 60 : 5, size == RipSize.Small ? 1f : 1.35f, size == RipSize.Wall ? 0.7f : size == RipSize.Strip ? 0.3f : 0.12f, paper ? 0.3f : 1f);
                if (here > 5 || !paper || size != RipSize.Small) JuiceVfxPool.Play(Vfx.DustPuff, spot, Quaternion.LookRotation(at.n), Lime(k.zone.room), size == RipSize.Small ? 0.3f : 0.7f);
            }
            foreach (var f in at.flaps.Values) { float d = (f.Tip - spot).magnitude; if (d < 1.6f) f.Nudge((size == RipSize.Small ? 5f : 11f) * (1f - d / 1.6f)); }
            if (!at.floor && here > 0)
            {
                float x = Mathf.Lerp(lo.x, hi.x, 0.5f);
                if (!held) Drop(at, new Vector2(x, hi.y), Mathf.Clamp(hi.x - lo.x + Cell, 0.22f, 0.5f), Mathf.Clamp((hi.y - lo.y + Cell) * 0.6f, 0.3f, 0.9f), by, false);
                if (here > 9 || !held && here > 4) Drop(at, new Vector2(Mathf.Lerp(lo.x, hi.x, UnityEngine.Random.value), Mathf.Lerp(lo.y, hi.y, 0.7f)), UnityEngine.Random.Range(0.14f, 0.24f), UnityEngine.Random.Range(0.18f, 0.32f), by, false);
            }
            if (size == RipSize.Small) CatsFeel.Rumble(by, 0.15f, 0.4f, 0.07f);
            else
            {
                CatsFeel.Hit(spot, bare ? 0.5f : 0.28f, bare ? 0.09f : 0.05f, by);
            }
            if (bare)
            {
                k.bare = true;
                if (!at.floor) for (int i = -2; i <= 2; i++) Drop(at, new Vector2(Mathf.Clamp(at.On(hit).x + i * 0.7f, 0.3f, at.size.x - 0.3f), at.size.y * 0.85f), 0.42f, 1.1f, by, true);
                AudioManager.Play(Sfx.StageDone); JuiceVfxPool.Play(Vfx.Shockwave, spot, Quaternion.LookRotation(at.n), by.color, 1.2f); JuiceVfxPool.Play(Vfx.Stars, spot + Vector3.up * 0.5f, Quaternion.identity, by.color, 1.4f);
                CatsBus.Say(spot + Vector3.up * 0.9f, k.zone.IsFloor ? "ПОЛУ КОНЕЦ!" : "ОБОЯМ КОНЕЦ!", by.color);
            }
            Ripped?.Invoke(by, spot, share, size);
        }

        /// <summary>
        /// How many cells should be off. A room has two or three times more wall than its zone weighs, so drawn one to one the paper vanished before it could be enjoyed:
        /// walls start slowly and catch up, a room that is worth nothing is completely bare. The first scratch always shows. Floors are one to one.
        /// </summary>
        static int Want(Work k)
        {
            float max = k.zone.maxB, d = k.zone.Damage; if (d <= 0f) return 0;
            if (k.zone.Clean < 0.02f && max > 0.02f) return Mathf.RoundToInt(max * k.cells);
            if (k.zone.IsFloor) return Mathf.RoundToInt(d * k.cells);
            return Mathf.Min(Mathf.CeilToInt(d * k.cells), Mathf.RoundToInt(max * Mathf.Pow(d / max, 1.35f) * k.cells) + 4);
        }

        void Mend(Work k, int need)
        {
            Vector3 aim = k.zone.LastWorkTime > 0f ? k.zone.LastWorkPoint : k.last; int n = Gather(k, true); need = Mathf.Min(need, n);
            for (int j = 0; j < n; j++) { Vector3 d = owner[j].World(owner[j].Mid(cell[j])) - aim; cost[j] = new Vector2(d.x, d.z).magnitude - (owner[j].floor ? 0f : d.y * 0.25f); }       // from him outwards, each strip from the top
            Array.Sort(cost, order, 0, n);
            for (int j = 0; j < need; j++) { var p = owner[order[j]]; p.torn[cell[order[j]]] = false; p.count--; p.dirty = true; k.count--; }
            foreach (var p in k.panels) for (int s = 0; s < p.gone.Length; s++) if (p.gone[s] && !p.Bare(s)) p.gone[s] = false;
            Flush(k);
        }

        readonly float[] sheetAt = { -99f, -99f }; readonly int[] sheetRow = new int[2];
        /// <summary>Whole sheets off this wall and how many in a row, for the pitch and the words.</summary>
        void Sheets(Work k, Panel p, PlayerCat by)
        {
            if (k.zone.Clean < 0.03f) return;                                                               // the wall itself is about to cheer
            for (int s = 0; s < p.gone.Length; s++)
            {
                if (p.gone[s] || !p.Bare(s)) continue;
                p.gone[s] = true; int c = by.slot & 1; sheetRow[c] = Time.time - sheetAt[c] < 7f ? Mathf.Min(sheetRow[c] + 1, 5) : 1; sheetAt[c] = Time.time; int row = sheetRow[c];
                float wide = p.size.x / p.strips, x = (s + 0.5f) * wide; Vector3 mid = p.World(new Vector2(x, Mathf.Min(1.1f, p.size.y * 0.5f))) + p.n * 0.1f;
                Drop(p, new Vector2(x, p.size.y - 0.04f), wide * 0.96f, Mathf.Min(2.1f, p.size.y * 0.8f), by, true);        // the sheet folds down over the cat from the ceiling
                PaperSound.SheetOff(mid, row); PaperBits.Burst(p, mid + Vector3.up * 0.9f, p.n * 1.2f + Vector3.up * 0.4f, 22 + 4 * row, 1.1f, 0.45f, 0.45f); AudioManager.Play(Sfx.StarTwinkle, mid, 0.5f, 0.9f + 0.12f * row);
                JuiceVfxPool.Play(Vfx.DustPuff, mid + Vector3.up * 0.8f, Quaternion.LookRotation(p.n), Lime(p.zone.room), 0.9f); JuiceVfxPool.Play(Vfx.Stars, mid, Quaternion.identity, by.color, 0.6f + 0.12f * row);
                CatsBus.Say(mid + Vector3.up * 0.55f, row < 2 ? "ПОЛОСА!" : Loc.F("ПОЛОСА ×{0}!", row), by.color);
                CatsFeel.Hit(mid, 0.26f + 0.04f * row, 0.06f, by); by.Punch(2.2f, 0f, 0f, -2f); by.Motion.Squash(-2.6f);
            }
        }

        void Flush(Work k)
        {
            bool all = !Mathf.Approximately(k.shown, k.zone.maxB); k.shown = k.zone.maxB;
            foreach (var p in k.panels)
            {
                if (!p.dirty && !all) continue;
                if (p.dirty) { p.busy = true; Run(p, 0f); }
                foreach (var m in p.mats) { m.SetFloat("_CleanProgress", k.zone.maxB); m.SetFloat("_SabotageAmount", p.count > 0 || p.busy ? 1f : 0f); }
                if (!p.floor) Hang(p);
                p.dirty = false;
            }
        }

        /// <summary>Moves the picture of a face towards its state: the front of a tear runs away from the claws.</summary>
        static void Run(Panel p, float dt)
        {
            bool more = false; float now = Time.time;
            for (int i = 0; i < p.torn.Length; i++)
            {
                float to = p.torn[i] ? 1f : 0f; if (p.show[i] == to) { p.pixels[i] = p.torn[i] ? (byte)255 : (byte)0; continue; }
                more = true; if (now >= p.start[i]) p.show[i] = Mathf.MoveTowards(p.show[i], to, dt * (p.torn[i] ? 6.5f : 9f));
                p.pixels[i] = (byte)(p.show[i] * 255f);
            }
            p.map.SetPixelData(p.pixels, 0); p.map.Apply(false); p.busy = more;
            if (!more && p.count == 0) foreach (var m in p.mats) m.SetFloat("_SabotageAmount", 0f);
        }

        // ------------------------------------------------------------------ paper in the claws
        /// <summary>A strip for a paw to hold. The caller draws it with Stretch and gives it back with Release.</summary>
        public static PaperStrip Ribbon(Panel p) { if (Instance == null) return null; return Instance.Take(p, new Vector2(p.size.x * 0.5f, 0.4f), out _); }

        public static void Release(PaperStrip f, Panel p, Vector3 v, bool big)
        {
            if (Instance == null || p == null) { f.Hide(); return; }
            f.Drop(p.n); f.Fall(v, p.zone.WorldBounds.min.y > 1f ? 3.063f : 0.014f, big, true); Instance.Keep(f);
        }

        /// <summary>A splinter of floor thrown out by the hind legs.</summary>
        public static void Toss(Panel p, Vector3 at, Vector3 v)
        {
            if (Instance == null) return; var m = p.On(at); var f = Instance.Take(p, m, out var scale);
            f.Place(at, Quaternion.LookRotation(Vector3.up, -v), UnityEngine.Random.Range(0.07f, 0.13f), UnityEngine.Random.Range(0.16f, 0.32f), m, scale, 0.1f);
            f.Fall(v, p.zone.WorldBounds.min.y > 1f ? 3.063f : 0.014f, false, true); Instance.Keep(f);
        }

        /// <summary>Dust of the plaster under this paper.</summary>
        static Color? Lime(RoomId r) { var k = HouseLook.Instance != null ? HouseLook.Instance.data.Of(r) : null; if (k == null) return null; var c = Color.Lerp(k.rawHi, Color.white, 0.25f); c.a = 0.55f; return c; }

        /// <summary>A big sheet comes down: the air under it throws up the scraps that already lie there.</summary>
        void Gust(PaperStrip from)
        {
            foreach (var f in falling) { if (f == from || !f.Lying) continue; Vector3 d = f.Tip - from.Tip; d.y = 0f; if (d.sqrMagnitude < 1.1f) f.Fly((d.sqrMagnitude > 0.01f ? d.normalized : UnityEngine.Random.insideUnitSphere) * 1.9f); }
        }

        void Keep(PaperStrip f) { if (falling.Count > 34) { Return(falling[0]); falling.RemoveAt(0); } falling.Add(f); }

        // ------------------------------------------------------------------ paper that still holds on
        void Hang(Panel p)
        {
            stale.Clear();
            foreach (var f in p.flaps) if (!p.Edge(f.Key)) stale.Add(f.Key);
            foreach (int i in stale) { Return(p.flaps[i]); p.flaps.Remove(i); }
            for (int i = 0; i < p.torn.Length && p.flaps.Count < 8; i++)
            {
                if (!p.Edge(i) || (i * 7 + i / p.w * 3) % 3 != 0 || p.flaps.ContainsKey(i) || p.flaps.ContainsKey(i - 1) || p.flaps.ContainsKey(i + 1)) continue;
                Vector2 at = p.Mid(i) + new Vector2(0f, p.size.y / p.h * 0.62f); var f = Take(p, at, out var scale);
                f.Place(p.World(at) + p.n * 0.012f, Quaternion.LookRotation(p.n, Vector3.up), 0.2f + p.grain[i] * 0.35f, 0.28f + p.grain[i] * 0.9f, at, scale, 1.7f + p.grain[i] * 2f);
                f.Pop(p.start[i]); p.flaps[i] = f;
            }
        }

        void Drop(Panel p, Vector2 top, float wide, float tall, PlayerCat by, bool big)
        {
            var f = Take(p, top - Vector2.up * 0.1f, out var scale); tall = Mathf.Max(0.15f, Mathf.Min(tall, top.y - 0.05f));
            f.Place(p.World(top) + p.n * 0.03f, Quaternion.LookRotation(p.n, Vector3.up), wide, tall, top, scale, 0.25f);
            Vector3 side = by != null ? Vector3.Project(by.transform.position - p.World(top), p.u) : Vector3.zero;
            f.Fall(p.n * (big ? 0.9f : UnityEngine.Random.Range(1.2f, 2.1f)) + p.u * UnityEngine.Random.Range(-0.5f, 0.5f) + Vector3.up * (big ? 0f : 0.9f) - side * 0.2f, p.zone.WorldBounds.min.y > 1f ? 3.063f : 0.014f, big);
            Keep(f);
        }

        PaperStrip Take(Panel p, Vector2 at, out Vector2 scale)
        {
            var piece = p.pieces[0]; foreach (var q in p.pieces) if (q.rect.Contains(at)) { piece = q; break; }
            var f = spare.Count > 0 ? spare.Pop() : new PaperStrip(transform, scrap); f.Dress(piece.paper, piece.tint, piece.grade); scale = piece.scale; return f;
        }
        void Return(PaperStrip f) { f.Hide(); spare.Push(f); }

        void LateUpdate()
        {
            foreach (var k in works.Values)
            {
                if (k.zone == null) continue;
                k.peak = Mathf.Max(k.peak, k.zone.Clean); k.worth = Mathf.Max(k.worth, k.zone.BarValue); if (k.bare && k.zone.Clean > 0.5f) { k.bare = false; k.peak = k.zone.Clean; }
                int want = Want(k);
                if (want < k.count) Mend(k, k.count - want);
                else if (want > k.count && Time.time - k.ripAt > Late)                                    // paw prints, or a claw that let go
                {
                    Vector3 at = k.touched ? k.last : k.main.floor ? k.main.Centre : k.main.World(new Vector2(k.main.size.x * 0.5f, 0.4f)); Panel near = k.main; float best = near.Distance(at);
                    foreach (var p in k.panels) { float d = p.Distance(at); if (d < best) { best = d; near = p; } }
                    Rip(k, near, at, k.by, null, true, true, 1f, 1f, 1f, false, false);
                }
                else if (!Mathf.Approximately(k.shown, k.zone.maxB)) Flush(k);
            }
            float dt = Time.deltaTime; var cats = CatsRound.Instance != null ? CatsRound.Instance.cats : Array.Empty<PlayerCat>();
            foreach (var p in all)
            {
                if (p.busy) Run(p, dt);
                foreach (var f in p.flaps.Values)
                {
                    foreach (var c in cats) if (c.Velocity.sqrMagnitude > 9f && (c.Mid - f.Tip).sqrMagnitude < 0.5f) f.Nudge(c.Velocity.magnitude * 0.35f * dt * 60f);       // the wind of a cat going by
                    f.Hanging(dt);
                }
            }
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var f = falling[i];
                if (f.Lying) foreach (var c in cats) if (c.Grounded && c.Velocity.sqrMagnitude > 7f && (c.transform.position - f.Tip).sqrMagnitude < 0.2f) { f.Fly(c.Velocity); PaperSound.Kicked(c.transform.position, c.Velocity.magnitude); break; }
                bool lay = f.Lying; if (!f.Tick(dt)) { Return(f); falling.RemoveAt(i); }
                else if (!lay && f.Lying) { PaperSound.Landed(f.Tip, f.Big); if (f.Big) Gust(f); }
            }
        }
    }

    /// <summary>One piece of wallpaper: a ribbon of nine rows that curls away from the wall, drops, flutters and lies on the floor for a while.</summary>
    public class PaperStrip
    {
        const int Rows = 9; const float Peel = 0.55f;
        static readonly int Map = Shader.PropertyToID("_BaseMap"), Tint = Shader.PropertyToID("_Tint"), Shade = Shader.PropertyToID("_Grade");
        readonly GameObject go; readonly Mesh mesh; readonly MeshRenderer r; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3[] ps = new Vector3[Rows * 2], ns = new Vector3[Rows * 2]; readonly Vector2[] uv = new Vector2[Rows * 2];
        float wide, tall, age, floor, spin, curl, rest, shake, shakeV, popAt = -1f; Vector3 vel, lastTop, lastEnd; Vector2 from, scale; bool big, down, still; float landed;
        public bool Big => big;
        public bool Lying => down && age > Peel + 0.03f;
        /// <summary>Middle of the piece, for the wind.</summary>
        public Vector3 Tip => down ? go.transform.position : go.transform.position - go.transform.up * tall * 0.5f;

        public PaperStrip(Transform parent, Material m)
        {
            go = new GameObject("Paper"); go.transform.SetParent(parent, false); go.layer = 2;
            mesh = new Mesh { name = "Paper" }; mesh.MarkDynamic();
            var rim = new Vector2[Rows * 2]; var tris = new int[(Rows - 1) * 6];
            for (int i = 0; i < Rows; i++) { float t = i / (Rows - 1f); rim[i * 2] = new Vector2(0f, 1f - t); rim[i * 2 + 1] = new Vector2(1f, 1f - t); }
            for (int i = 0; i < Rows - 1; i++) { int a = i * 2, k = i * 6; tris[k] = a + 1; tris[k + 1] = a; tris[k + 2] = a + 2; tris[k + 3] = a + 1; tris[k + 4] = a + 2; tris[k + 5] = a + 3; }
            mesh.vertices = ps; mesh.uv = uv; mesh.uv2 = rim; mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = HouseLook.Instance != null ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Dress(Texture paper, Color tint, Vector4 grade) { block.SetTexture(Map, paper); block.SetColor(Tint, tint); block.SetVector(Shade, grade); r.SetPropertyBlock(block); go.SetActive(true); go.transform.localScale = Vector3.one; }
        public void Hide() => go.SetActive(false);

        /// <summary>at = middle of the top edge; from = the same point on the wall in metres, so the pattern matches.</summary>
        public void Place(Vector3 at, Quaternion rot, float w, float h, Vector2 from, Vector2 scale, float bend)
        {
            wide = w; tall = h; curl = rest = bend; age = 0f; down = still = false; shake = shakeV = 0f; popAt = -1f; this.from = from; this.scale = scale; go.transform.SetPositionAndRotation(at, rot);
            for (int i = 0; i < Rows; i++) { float y = (from.y - i / (Rows - 1f) * h) * scale.y; uv[i * 2] = new Vector2((from.x - w * 0.5f) * scale.x, y); uv[i * 2 + 1] = new Vector2((from.x + w * 0.5f) * scale.x, y); }
            mesh.uv = uv; Bend();
        }

        void Bend()
        {
            float ds = tall / (Rows - 1f); Vector3 p = Vector3.zero;
            for (int i = 0; i < Rows; i++)
            {
                float t = i / (Rows - 1f), a = curl * t * t * 1.4f; Vector3 dir = new Vector3(0f, -Mathf.Cos(a), Mathf.Sin(a)), n = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                if (i > 0) p += dir * ds;
                ps[i * 2] = p + Vector3.left * wide * 0.5f; ps[i * 2 + 1] = p + Vector3.right * wide * 0.5f; ns[i * 2] = ns[i * 2 + 1] = n;
            }
            mesh.vertices = ps; mesh.normals = ns; mesh.RecalculateBounds();
        }

        /// <summary>Between two points in the world, e.g. the wall and a paw. bow = how far the middle hangs out. from = the wall point at the first end, so the pattern stays put.</summary>
        public void Stretch(Vector3 a, Vector3 b, Vector3 n, float w, float bow, Vector2 fromWall, Panel p, bool along)
        {
            var piece = p.pieces[0]; foreach (var q in p.pieces) if (q.rect.Contains(fromWall)) { piece = q; break; }
            Dress(piece.paper, piece.tint, piece.grade); scale = piece.scale; from = fromWall; wide = w; lastTop = a; lastEnd = b; down = false; popAt = -1f; go.transform.SetPositionAndRotation(a, Quaternion.identity);
            Vector3 mid = (a + b) * 0.5f + n * bow * 1.6f, dir = b - a; if (dir.sqrMagnitude < 1e-5f) dir = Vector3.down * 0.01f; Vector3 x = Vector3.Cross(n, Vector3.ProjectOnPlane(dir, n).normalized).normalized; float s = 0f; Vector3 last = a;
            for (int i = 0; i < Rows; i++)
            {
                float t = i / (Rows - 1f), u = 1f - t; Vector3 c = a * u * u + mid * 2f * u * t + b * t * t, tan = 2f * u * (mid - a) + 2f * t * (b - mid); s += (c - last).magnitude; last = c;
                float narrow = along ? wide : wide * Mathf.Lerp(1f, 0.72f, t);                                   // a paw gathers the paper
                ps[i * 2] = c - a - x * narrow * 0.5f; ps[i * 2 + 1] = c - a + x * narrow * 0.5f; ns[i * 2] = ns[i * 2 + 1] = Vector3.Cross(tan, x).normalized;
                if (along) { float ux = (from.x - s * Mathf.Sign(Vector3.Dot(dir, p.u)) * -1f) * scale.x; uv[i * 2] = new Vector2(ux, (from.y - narrow * 0.5f) * scale.y); uv[i * 2 + 1] = new Vector2(ux, (from.y + narrow * 0.5f) * scale.y); }
                else { float y = (from.y - s) * scale.y; uv[i * 2] = new Vector2((from.x - narrow * 0.5f) * scale.x, y); uv[i * 2 + 1] = new Vector2((from.x + narrow * 0.5f) * scale.x, y); }
            }
            tall = Mathf.Max(0.15f, s); mesh.vertices = ps; mesh.normals = ns; mesh.uv = uv; mesh.RecalculateBounds();
        }

        /// <summary>Let go after Stretch: the same length, free now.</summary>
        public void Drop(Vector3 n)
        {
            Vector3 d = lastEnd - lastTop; Vector3 up = d.sqrMagnitude > 1e-4f ? -d.normalized : Vector3.up; Vector3 f = Vector3.ProjectOnPlane(n, up); if (f.sqrMagnitude < 0.01f) f = Vector3.ProjectOnPlane(Vector3.forward, up);
            Place(lastTop, Quaternion.LookRotation(f, up), wide, tall, from, scale, 0.9f);
        }

        public void Fall(Vector3 v, float floorY, bool isBig, bool free = false) { vel = v; floor = floorY; big = isBig; spin = UnityEngine.Random.Range(-1f, 1f); if (free) age = Peel + 0.01f; }

        // ---- still on the wall: pops out when the tear gets there, shivers when something rips nearby
        public void Pop(float at) { popAt = at; go.transform.localScale = Vector3.zero; shakeV = 9f; }
        public void Nudge(float v) => shakeV = Mathf.Clamp(shakeV + v, -16f, 16f);
        public void Hanging(float dt)
        {
            if (popAt >= 0f) { float k = (Time.time - popAt) / 0.14f; if (k < 0f) return; float q = Mathf.Clamp01(k) - 1f; go.transform.localScale = Vector3.one * (1f + 2.7f * q * q * q + 1.7f * q * q); if (k >= 1f) { popAt = -1f; go.transform.localScale = Vector3.one; } }
            if (Mathf.Abs(shake) + Mathf.Abs(shakeV) < 0.01f) return;
            float h = Mathf.Min(dt, 0.033f); shakeV += (-shake * 210f - shakeV * 7f) * h; shake += shakeV * h; curl = rest + shake; Bend();
        }

        /// <summary>A cat ran through it.</summary>
        public void Fly(Vector3 v) { down = still = false; big = false; age = Mathf.Min(age, 1.5f); vel = v * UnityEngine.Random.Range(0.35f, 0.6f) + Vector3.up * UnityEngine.Random.Range(1.6f, 2.6f); spin = UnityEngine.Random.Range(-1f, 1f); go.transform.position += Vector3.up * 0.06f; }

        /// <summary>False when it is gone.</summary>
        public bool Tick(float dt)
        {
            age += dt; var t = go.transform;
            float life = big ? 14f : 9f;
            if (age > life) { float k = 1f - (age - life) / 0.5f; if (k <= 0f) return false; t.localScale = Vector3.one * k; return true; }
            if (down)
            {
                if (still) return true;                                                                    // it slaps the floor, springs up once and slides to a stop
                float a = age - landed; curl = 0.5f + (big ? 1.25f : 0.9f) * Mathf.Exp(-6.5f * a) * Mathf.Cos(15f * a); t.position += new Vector3(vel.x, 0f, vel.z) * (Mathf.Exp(-5f * a) * 0.6f * dt); still = a > 0.8f; Bend(); return true;
            }
            if (big && age < Peel) { float k = age / Peel; curl = Mathf.Lerp(0.12f, 2.7f, k * k); Bend(); return true; }                // peels from the bottom up before it lets go
            vel.y = Mathf.Max(vel.y - 7f * dt, big ? -2.3f : -1.7f); vel.x *= 1f - 1.4f * dt; vel.z *= 1f - 1.4f * dt;
            t.position += (vel + t.right * Mathf.Sin(age * 7f + spin * 3f) * 0.35f) * dt;
            t.rotation = Quaternion.AngleAxis((big ? 95f : 190f) * dt, t.right) * Quaternion.AngleAxis(spin * 160f * dt, Vector3.up) * t.rotation;
            curl = rest * 0.4f + 0.45f + Mathf.Sin(age * (big ? 7f : 11f) + spin * 5f) * (big ? 0.75f : 0.5f); Bend();        // the air bends it one way and the other
            if (t.position.y > floor + 0.05f) return true;
            down = true; landed = age;
            t.SetPositionAndRotation(new Vector3(t.position.x, floor + 0.008f, t.position.z), Quaternion.Euler(spin > 0f ? -90f : 90f, t.eulerAngles.y, 0f));
            if (spin <= 0f) t.position += Vector3.up * tall * 0.13f;
            if (big) { JuiceVfxPool.Play(Vfx.DustPuff, t.position, Quaternion.identity, null, 0.6f); }
            return true;
        }
    }
}
