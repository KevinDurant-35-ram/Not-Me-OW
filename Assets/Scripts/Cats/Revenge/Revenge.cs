using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum Vow { None, Film, Socks }

    /// <summary>
    /// Stage 3. When he boils and gets hold of a cat, he takes his revenge, once a shift: the bathroom with its doorway taped up, or socks on all four paws when the bathroom is too far.
    /// Both give the cat something to do at once, a friend is twice as fast, and both end by themselves. Also here: the trail of twelve wet paws he cannot leave alone.
    /// What he does is in PainterBrain.Revenge. Attaches itself next to CatsRound; everything is behind CatsConfig.revenge.
    /// </summary>
    [DefaultExecutionOrder(445)]
    public class Revenge : MonoBehaviour, IRoundResettable
    {
        public static Revenge Instance { get; private set; }
        public static bool On => Instance != null && CatsConfig.I.revenge && Mischief.On;
        static CatsConfig C => CatsConfig.I; CatsRound R => CatsRound.Instance; MatchStateController MS => MatchStateController.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<Revenge>() == null) r.gameObject.AddComponent<Revenge>(); }

        Transform root; readonly List<Object> made = new List<Object>(); T Keep<T>(T o) where T : Object { made.Add(o); return o; }
        void Awake() { Instance = this; root = new GameObject("Revenge").transform; BuildFilm(); }
        void Start()
        {
            MS?.RegisterResettable(this); foreach (var p in FindObjectsByType<ToyProp>(FindObjectsSortMode.None)) if (p.GetComponent<StareDrop>() == null) p.gameObject.AddComponent<StareDrop>();
            foreach (var h in C.elasticAt) { var g = new GameObject("ElasticHook"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(h, Quaternion.Euler(0f, h.w, 0f)); g.AddComponent<ElasticHook>(); }
        }
        void OnDestroy() { if (Instance == this) Instance = null; if (root != null) Destroy(root.gameObject); foreach (var o in made) if (o != null) Destroy(o); }

        /// <summary>For tests: the next catch brings this, whatever the mood.</summary>
        public Vow Force; bool taken;
        /// <summary>What he has in mind for the cat he has just caught. Asking counts as doing it.</summary>
        public Vow Swear(PainterBrain p)
        {
            if (Force != Vow.None) { var f = Force; Force = Vow.None; taken = true; return f; }
            if (!On || taken || Mischief.Instance.Stage < 2 || CatsHouse.On && CatsHouse.Instance.Now < C.revengeFrom || MS.TimeRemaining < 14f) return Vow.None;
            taken = true; return p.body.PathLength(Front) < C.revengeFar ? Vow.Film : Vow.Socks;
        }

        // ------------------------------------------------------------------ the film over the bathroom doorway
        const float Wide = 1.44f, High = 2.26f; Transform film, sign; Material skin, signSkin; BoxCollider wall; float torn, upFor, fall = -1f, clawAt; int stage; Vector3 v;
        public bool Up { get; private set; } public bool Closed { get; private set; }
        public Vector3 Front => C.filmAt + Vector3.forward * 0.72f; public Vector3 Inside => C.filmAt - Vector3.forward * 0.95f; public Vector3 Middle => C.filmAt + Vector3.up * 0.55f;
        public PlayerCat Prisoner { get; private set; }

        void BuildFilm()
        {
            film = new GameObject("Film").transform; film.SetParent(root, false); film.position = C.filmAt + Vector3.up * High; skin = Keep(EmergentMessSystem.MakeTransparentUnlit("Film")); skin.SetTexture("_BaseMap", Resources.Load<Texture2D>("Fx/T_Fx_Film")); skin.SetTextureScale("_BaseMap", new Vector2(0.25f, 1f)); skin.SetFloat("_Cull", 0f);
            film.gameObject.AddComponent<MeshFilter>().sharedMesh = Sheet(Wide, High); var r = film.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wall = new GameObject("FilmWall").AddComponent<BoxCollider>(); wall.transform.SetParent(root, false); wall.transform.position = C.filmAt + Vector3.up * High * 0.5f; wall.size = new Vector3(Wide, High, 0.08f); wall.enabled = false;
            sign = new GameObject("Sign").transform; sign.SetParent(film, false); sign.localPosition = new Vector3(0.02f, -0.62f, 0.02f); sign.localRotation = Quaternion.Euler(0f, 0f, 5f); signSkin = Keep(new Material(Shader.Find("Universal Render Pipeline/Unlit"))); signSkin.SetFloat("_Cull", 0f); sign.gameObject.AddComponent<MeshFilter>().sharedMesh = Sheet(-0.64f, 0.40f); sign.gameObject.AddComponent<MeshRenderer>().sharedMaterial = signSkin;
            film.gameObject.SetActive(false);
        }
        /// <summary>Hangs from its upper edge.</summary>
        Mesh Sheet(float w, float h) { var m = Keep(new Mesh { name = "Sheet" }); m.vertices = new[] { new Vector3(-w / 2f, -h, 0f), new Vector3(w / 2f, -h, 0f), new Vector3(w / 2f, 0f, 0f), new Vector3(-w / 2f, 0f, 0f) }; m.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }

        /// <summary>Strip after strip, 1 to 3. With the last one it holds.</summary>
        public void Strip(int n, PlayerCat in_)
        {
            if (n == 1) { Prisoner = in_; Up = true; Closed = false; torn = upFor = 0f; stage = 0; fall = -1f; film.SetPositionAndRotation(C.filmAt + Vector3.up * High, Quaternion.identity); film.gameObject.SetActive(true); sign.gameObject.SetActive(false); wall.enabled = true; Frame(0); }
            film.localScale = new Vector3(1f, n / 3f, 1f); Vector3 at = C.filmAt + Vector3.up * (High * (1f - (n - 0.6f) / 3f)) + Vector3.right * (n % 2 == 0 ? -0.4f : 0.4f) + Vector3.forward * 0.1f; DemoSound.PlayTake("Tape_Pull", n - 1, at); MischiefFx.PlayAt("revenge_tape", at); if (n == 3) Closed = true;
        }
        public void Sign() { if (!Up) return; signSkin.SetTexture("_BaseMap", Resources.Load<Texture2D>(Loc.En ? "Revenge/sign_en" : "Revenge/sign_ru")); sign.gameObject.SetActive(true); DemoSound.Play("Sign_Slap", sign.position); }
        void Frame(int i) => skin.SetTextureOffset("_BaseMap", new Vector2(0.25f * i, 0f));

        /// <summary>This cat has the film in reach of its claws.</summary>
        public static bool Reach(PlayerCat c) { var q = Instance; if (q == null || !q.Closed || !q.Up) return false; Vector3 d = c.transform.position - C.filmAt; return Mathf.Abs(d.z) < 0.85f && Mathf.Abs(d.x) < 0.95f && Mathf.Abs(d.y) < 0.9f; }
        public Vector3 FaceFilm(PlayerCat c) => new Vector3(0f, 0f, c.transform.position.z > C.filmAt.z ? -1f : 1f);
        public float Torn => torn;

        /// <summary>From inside three seconds, a friend from outside half of that.</summary>
        public void Tear(PlayerCat c, float dt)
        {
            bool outside = c.transform.position.z > C.filmAt.z; torn += dt / (outside ? C.filmFriend : C.filmAlone); Vector3 at = Middle + Vector3.right * Mathf.Clamp(c.transform.position.x - C.filmAt.x, -0.4f, 0.4f) + Vector3.forward * (outside ? 0.12f : -0.12f);
            if (Time.time > clawAt) { clawAt = Time.time + 0.38f; MischiefFx.PlayAt("film_claw", at); DemoSound.Play(stage == 0 ? "Film_Claw" : "Film_Stretch", at); CatsFeel.Rumble(c, 0.2f, 0.3f, 0.08f); if (outside) { MischiefFx.PlayAt("rescue_pull", at); CatsBus.Hear(at, 4f, Noise.Rescue, c); } }
            int s = Mathf.Min(3, Mathf.FloorToInt(torn * 3f)); if (s == stage) return; stage = s; Frame(Mathf.Min(3, s));
            if (s == 2) { DemoSound.Play("Film_Hole", at); MischiefFx.PlayAt("film_eye", at); } else if (s == 1) DemoSound.Play("Film_Claw", at);
            if (torn >= 1f) Pop(c);
        }

        void Pop(PlayerCat by)
        {
            if (!Up || fall >= 0f) return; Closed = false; wall.enabled = false; fall = 0f; v = Vector3.forward * 1.2f + Vector3.up * 0.8f; DemoSound.Play("Film_Rip", Middle); MischiefFx.PlayAt("film_pop", Middle);
            var p = Prisoner; Prisoner = null; if (p == null) return; p.Zoom("СВОБОДА!"); CatsFeel.Hit(p.transform.position, 0.35f, 0.05f, p); Mischief.Instance.Grace = true;                        // the last word is the cat's
            CatsBus.Do(by != null && by != p ? Feat.Rescued : Feat.Escaped, by != null ? by : p);
        }

        // ------------------------------------------------------------------ socks
        class Feet { public float left; public GameObject[] socks; public float slipAt, stepAt; public SockToy toy; } readonly Feet[] feet = new Feet[4]; static readonly string[] Paws = { "PawF.L", "PawF.R", "PawB.L", "PawB.R" };
        public static bool Socked(PlayerCat c) => Instance != null && c != null && Instance.feet[c.slot] != null && Instance.feet[c.slot].left > 0f;
        /// <summary>One more sock, 0 to 3.</summary>
        public void Sock(PlayerCat c, int n)
        {
            var f = feet[c.slot]; if (f == null || f.socks == null || f.socks[0] == null)
            {
                f = feet[c.slot] = new Feet { socks = new GameObject[4] }; var wool = Keep(new Material(Mischief.Instance.Kit.toon)); wool.SetTexture("_BaseMap", Texture2D.whiteTexture); wool.SetColor("_BaseColor", new Color(0.80f, 0.24f, 0.22f)); var band = Keep(new Material(wool)); band.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.84f));
                for (int i = 0; i < 4; i++)
                {
                    var paw = SfUtil.FindDeep(c.transform, Paws[i]); var g = new GameObject("Sock" + i) { layer = c.gameObject.layer }; Vector3 leg = (paw.parent.position - paw.position).normalized, toe = Vector3.ProjectOnPlane(c.transform.forward, leg); if (toe.sqrMagnitude < 0.05f) toe = Vector3.ProjectOnPlane(-c.transform.up, leg);      // along this leg, however it hangs just now
                    g.transform.SetPositionAndRotation(paw.position, Quaternion.LookRotation(toe, leg)); g.transform.SetParent(paw, true); f.socks[i] = g;
                    void Bit(PrimitiveType k, Vector3 at, Vector3 s, Material m) { var b = GameObject.CreatePrimitive(k); b.layer = c.gameObject.layer; Destroy(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localPosition = at; b.transform.localScale = s; var r = b.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                    Bit(PrimitiveType.Sphere, new Vector3(0f, 0.005f, 0.015f), new Vector3(0.115f, 0.085f, 0.145f), wool); Bit(PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.092f, 0.032f, 0.092f), wool); Bit(PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0f), new Vector3(0.1f, 0.011f, 0.1f), band); g.SetActive(false);
                }
                f.toy = c.gameObject.AddComponent<SockToy>(); f.toy.cat = c;
            }
            f.socks[n].SetActive(true); f.left = C.sockSeconds; DemoSound.PlayTake("Sock_On", n, f.socks[n].transform.position); MischiefFx.PlayAt("sock_on", f.socks[n].transform.position + Vector3.up * 0.08f);
        }
        void Off(PlayerCat c, int n) { var f = feet[c.slot]; if (!f.socks[n].activeSelf) return; f.socks[n].SetActive(false); Vector3 at = f.socks[n].transform.position; DemoSound.Play("Sock_Off", at); MischiefFx.PlayAt("sock_off", at + Vector3.up * 0.06f); }
        public void AllOff(PlayerCat c, bool loud) { var f = feet[c.slot]; if (f == null) return; f.left = 0f; for (int i = 0; i < 4; i++) if (loud) Off(c, i); else if (f.socks[i] != null) f.socks[i].SetActive(false); if (loud) Mischief.Instance.Grace = true; }
        /// <summary>Claws in wool: a squeak and nothing on the wall.</summary>
        public void Slip(PlayerCat c, Vector3 at) { var f = feet[c.slot]; if (Time.time < f.slipAt) return; f.slipAt = Time.time + 0.45f; DemoSound.Play("Sock_Squeak", at); MischiefFx.PlayAt("sock_slip", at); }

        void Feets(float dt)
        {
            foreach (var c in R.cats)
            {
                var f = feet[c.slot]; if (f == null || f.left <= 0f || c.Held) continue; float s = c.Velocity.magnitude; f.left -= dt * (s > 2f ? 1f : 0.4f);
                for (int i = 0; i < 4; i++) if (f.left < C.sockSeconds * (3 - i) / 4f) Off(c, i);
                if (s > 1f && c.Grounded && Time.time > f.stepAt) { f.stepAt = Time.time + 0.2f; DemoSound.Play("Sock_Step", c.transform.position); c.Motion.Squash(1.5f); }
                if (f.left <= 0f) Mischief.Instance.Grace = true;
            }
        }

        // ------------------------------------------------------------------ twelve wet paws
        public struct Print { public Vector3 at; public float yaw; } readonly List<Print>[] walks = { new List<Print>(), new List<Print>(), new List<Print>(), new List<Print>() }; readonly float[] lastPrint = new float[4]; float readyAt = -99f, tiredUntil;
        public readonly List<Print> Trail = new List<Print>(); public PlayerCat TrailBy { get; private set; }
        /// <summary>A cat with paint on its paws has put one down (PlayerCat).</summary>
        public static void Step(PlayerCat c, Vector3 at, float yaw)
        {
            if (!On) return; var q = Instance; var w = q.walks[c.slot]; if (Time.time - q.lastPrint[c.slot] > 4f) w.Clear(); q.lastPrint[c.slot] = Time.time; w.Add(new Print { at = at, yaw = yaw });
            DemoSound.Play("Paw_Wet", at); MischiefFx.PlayAt("paw_step", at + Vector3.up * 0.05f); if (w.Count < C.trailSteps) return;
            q.Trail.Clear(); q.Trail.AddRange(w); w.Clear(); q.TrailBy = c; q.readyAt = Time.time;
        }
        public bool TrailReady => On && TrailBy != null && Time.time - readyAt < 20f && Time.time > tiredUntil;
        public void TrailDone(float quiet) { TrailBy = null; tiredUntil = Time.time + quiet; }

        // ------------------------------------------------------------------ tick
        public void ResetForRound(bool full)
        {
            taken = false; Up = Closed = false; Prisoner = null; fall = -1f; if (film != null) film.gameObject.SetActive(false); if (wall != null) wall.enabled = false; Trail.Clear(); TrailBy = null; tiredUntil = 0f; readyAt = -99f; foreach (var w in walks) w.Clear();
            if (R != null) foreach (var c in R.allCats) if (c != null) AllOff(c, false);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || R == null || MS == null || !MS.IsPlaying) return; Feets(dt); if (!Up) return;
            if (fall >= 0f) { fall += dt; v += Vector3.down * 6f * dt; film.position += v * dt; film.Rotate(70f * dt, 0f, 18f * dt, Space.Self); if (fall > 0.9f) { Up = false; film.gameObject.SetActive(false); } return; }
            if (!Closed || StoryRevenge.Holding) return; upFor += dt; if (Prisoner != null && upFor < C.filmLasts && !(Prisoner.transform.position.z > C.filmAt.z + 0.3f)) return; Pop(null);          // the tape gives up by itself, or nobody is in there
        }
    }

    /// <summary>A friend pulls the socks off with its teeth.</summary>
    public class SockToy : CatToy
    {
        public PlayerCat cat;
        void Awake() { reach = 0.9f; up = 0.6f; down = 0.6f; }
        public override string Verb => "Стянуть носки";
        public override string Clip => "Steal";
        public override float Pace => 1f;
        public override float Lock => 0.5f;
        public override CatTouch Touch => CatTouch.None;
        public override Vector3 Point => cat.Mid;
        public override bool CanUse(PlayerCat other) => other != cat && cat.Free && Revenge.Socked(cat);
        public override void Use(PlayerCat other) { Revenge.Instance.AllOff(cat, true); CatsBus.Do(Feat.Rescued, other); cat.Zoom("СВОБОДА!"); }
    }
}
