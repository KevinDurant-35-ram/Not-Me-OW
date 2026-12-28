using System;
using System.Collections;
using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Stage 5: the story, played in the flat itself by the real characters. The intro once, a note on the door before every new shift, the evenings in the attic, the finale and the last screen.
    /// This part is the stage: when what is shown, the camera, the actors, the props, how a scene is skipped and how everything is put back. The scenes are in Story.Intro, Story.Evenings, Story.Finale; his first revenge is in StoryRevenge.
    /// Attaches itself next to CatsRound. Everything is behind CatsConfig.story and needs the house of stage 2.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public partial class Story : MonoBehaviour
    {
        public static Story Instance { get; private set; }
        public static bool On => Instance != null && Instance.kit != null && CatsConfig.I.story && CatsHouse.On;
        /// <summary>The same, without asking what kind of round has just ended: after the lesson Training is still on.</summary>
        static bool Ready => Instance != null && Instance.kit != null && CatsConfig.I.story && CatsConfig.I.house && CatsHouse.Instance != null && CatsHouse.Instance.Kit != null && (!Playtest.Automation || CatsHouse.TestDay >= 0);
        CatsRound R => CatsRound.Instance; PainterBrain P => R.painter; MatchStateController MS => MatchStateController.Instance; Attic House => CatsHouse.Instance.House;
        PlayerCat Ginger => R.allCats[0]; PlayerCat Bordo => R.allCats[1];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<Story>() == null) { r.gameObject.AddComponent<Story>(); r.gameObject.AddComponent<StoryRewind>(); r.gameObject.AddComponent<StoryRevenge>(); r.gameObject.AddComponent<GaryTalk>(); } }

        StoryKit kit; public StoryKit Kit => kit; Camera cam; StoryHud hud;
        void Awake()
        {
            Instance = this; kit = Resources.Load<StoryKit>("Story/StoryKit"); if (kit == null) { Debug.LogWarning("[Story] no kit"); return; } hud = gameObject.AddComponent<StoryHud>();
        }
        void OnDestroy() { if (Instance == this) Instance = null; Clean(); if (crew != null) Destroy(crew); if (cam != null) Destroy(cam.gameObject); }

        // ------------------------------------------------------------------ what has been seen
        const string Key = "60sOfFun.story"; static int testSeen; public const int IntroBit = 0, NoteBit = 1, RevengeBit = 6, EndBit = 7;
        static int Seen { get => Playtest.Automation ? testSeen : PlayerPrefs.GetInt(Key, 0); set { if (Playtest.Automation) testSeen = value; else { PlayerPrefs.SetInt(Key, value); PlayerPrefs.Save(); } } }
        public static bool Saw(int bit) => (Seen >> bit & 1) == 1;
        public static void Mark(int bit) => Seen |= 1 << bit;
        /// <summary>The story from its first picture again.</summary>
        public static void Forget() { if (Playtest.Automation) testSeen = 0; else PlayerPrefs.DeleteKey(Key); }

        // ------------------------------------------------------------------ when
        class Scene { public string name; public Func<IEnumerator> play; public int bit = -1; } readonly List<Scene> queue = new List<Scene>(); bool passing;
        /// <summary>A scene is on the screen (from the first curtain to the last).</summary>
        public bool Busy { get; private set; }
        public string Now { get; private set; } = "";

        /// <summary>The round is about to begin. True = something has to be told first; the round is started again from here afterwards.</summary>
        public bool Before(bool training)
        {
            if (passing) { passing = false; return false; } if (Busy) return true; if (!Ready || R.Headless) return false; int day = CatsHouse.Day; queue.Clear();
            if (!training && day >= CatsHouse.Days && !Saw(EndBit)) { queue.Add(new Scene { name = "finale", play = Finale, bit = EndBit }); queue.Add(new Scene { name = "after", play = After }); Go(true, LastScreen); return true; }        // he left before the end last time
            if (day == 0 && !Saw(IntroBit)) queue.Add(new Scene { name = "intro", play = Intro, bit = IntroBit }); if (!training && day < CatsHouse.Days && !Saw(NoteBit + day)) queue.Add(new Scene { name = "note" + (day + 1), play = () => Note(day), bit = NoteBit + day });
            if (queue.Count == 0) return false; Go(true, () => { passing = true; R.Begin(training); }); return true;
        }

        /// <summary>The evening after a shift that was won, and after the fifth one the end of the story. then = where the round goes on.</summary>
        public void Evening(Thing t, bool stole, bool finished, Action then)
        {
            queue.Clear(); queue.Add(new Scene { name = "evening" + ((int)t + 1), play = () => Attic_(t, stole) });
            if (!finished) { Go(false, then); return; }
            queue.Add(new Scene { name = "finale", play = Finale, bit = EndBit }); queue.Add(new Scene { name = "after", play = After }); Go(false, LastScreen);
        }

        /// <summary>For the lab and the last screen: these scenes, one after another.</summary>
        public void Tell(string which, Action then)
        {
            queue.Clear(); foreach (var w in which.Split(' '))
            {
                int n = w.Length > 0 && char.IsDigit(w[w.Length - 1]) ? w[w.Length - 1] - '0' : 0;
                queue.Add(new Scene { name = w, play = w == "intro" ? Intro : w.StartsWith("note") ? () => Note(n - 1) : w.StartsWith("evening") ? () => Attic_((Thing)(n - 1), true) : w == "finale" ? Finale : (Func<IEnumerator>)After });
            }
            Go(true, then);
        }

        void Go(bool fresh, Action then) { Busy = true; R.StoryPhase(); StartCoroutine(Show(fresh, then)); }

        bool skip, over; /// <summary>For the lab: every shot but these rushes by.</summary>
        public string Only;
        IEnumerator Show(bool fresh, Action then)
        {
            hud.Ready(); yield return TearCurtain.Cover(0.35f); if (fresh) MS.GoToMainMenu(); Open();
            for (int i = 0; i < queue.Count; i++)
            {
                var q = queue[i]; Now = q.name; skip = over = false; armed = false; held = 0f; hud.Page(true); var run = StartCoroutine(Run(q.play())); yield return null; yield return null; StartCoroutine(TearCurtain.Open(0.45f)); hud.Offer(3.5f);
                while (!over && !skip) yield return null;
                if (skip) DemoSound.Play("Skip_Done"); yield return TearCurtain.Cover(0.3f); StopCoroutine(run); if (q.bit >= 0) Mark(q.bit); Clean(); Cast();
            }
            Now = ""; Close(); hud.Page(false); Busy = false; then?.Invoke(); yield return TearCurtain.Open(0.45f);
        }
        IEnumerator Run(IEnumerator e) { yield return e; over = true; }

        /// <summary>Back at the join screen in the middle of something.</summary>
        public void Abort() { if (!Busy) return; StopAllCoroutines(); Close(); hud.Page(false); Busy = false; Now = ""; StartCoroutine(TearCurtain.Open(0.3f)); }

        // ------------------------------------------------------------------ skipping: hold for 0.8 s
        float held; bool armed; /// <summary>Labs hold the button here.</summary>
        public bool FakeHold; public const float HoldFor = 0.8f;
        static bool Pressed()
        {
            var k = Keyboard.current; if (k != null && (k.spaceKey.isPressed || k.enterKey.isPressed || k.escapeKey.isPressed || k.eKey.isPressed)) return true; var m = Mouse.current; if (m != null && m.leftButton.isPressed) return true;
            foreach (var g in Gamepad.all) if (g.buttonSouth.isPressed || g.startButton.isPressed) return true; return false;
        }
        void Update()
        {
            if (Ending) Space();
            if (!Busy || Now == "" || skip || over) { hud?.Hold(0f); return; } bool down = Pressed() || FakeHold; if (!down) armed = true; float was = held;
            held = down && armed ? held + Mathf.Min(0.05f, Time.unscaledDeltaTime) : 0f; if (Time.captureDeltaTime > 0f && down && armed) held = was + Time.captureDeltaTime; if (was <= 0f && held > 0f) skipSound = DemoSound.Play("Skip_Hold"); if (held <= 0f && skipSound != null) { if (skipSound.isPlaying) skipSound.Stop(); skipSound = null; }
            hud.Hold(held / HoldFor); if (held >= HoldFor) { skip = true; held = 0f; }
        }
        AudioSource skipSound;
        /// <summary>Back from another window: a key that was down when he left has to be pressed anew.</summary>
        void OnApplicationFocus(bool on) { armed = false; held = 0f; }

        // ------------------------------------------------------------------ the set
        StoryPuppet pG, pB, pP, pI; readonly List<StoryPuppet> cast = new List<StoryPuppet>(); readonly List<UnityEngine.Object> props = new List<UnityEngine.Object>(); readonly List<Renderer> hidden = new List<Renderer>(); Light fill; bool open; Action<float> eyeNow, afterNow; float shotT, lastT, shake;

        void Open()
        {
            open = true; R.finale.End(); foreach (var c in R.cameras) c.GetComponent<Camera>().enabled = false;
            if (cam == null)
            {
                var g = Instantiate(R.finale.cam.gameObject); g.name = "StoryCamera"; cam = g.GetComponent<Camera>(); g.SetActive(true); cam.nearClipPlane = 0.03f;
                fill = new GameObject("StoryFill").AddComponent<Light>(); fill.type = LightType.Point; fill.range = 4f; fill.shadows = LightShadows.None; fill.color = new Color(1f, 0.90f, 0.80f); fill.transform.SetParent(g.transform, false); fill.transform.localPosition = new Vector3(-0.35f, 0.45f, 0.1f);
            }
            cam.enabled = true; fill.intensity = 0f; foreach (var c in R.allCats) c.gameObject.SetActive(true); pG ??= new StoryPuppet(Ginger.transform, kit.Of("CatGinger"), false, 0.2f); pB ??= new StoryPuppet(Bordo.transform, kit.Of("CatTuxedo"), false, 0.7f); pP ??= new StoryPuppet(P.transform, kit.Of("Painter"), true, 0.4f); pI ??= new StoryPuppet(R.finale.inspector.transform, kit.Of("Painter"), true, 0.9f); Cast();
        }

        /// <summary>Everybody off the set and neutral.</summary>
        void Cast()
        {
            foreach (var c in R.allCats) { c.ResetForRound(true); c.Character.ResetForRound(true); c.Scripted = true; c.Teleport(new Vector3(9f + c.slot, -8f, 4f), Quaternion.identity); Calm(c.Face); }
            P.Script(true); P.HatVisible(true); P.body.Hold(Tool.None); P.body.Teleport(new Vector3(9f, -8f, -1.2f), Quaternion.identity); P.body.Clips.Play("Idle", 0f, 1f, true); Calm(P.body.Face); R.finale.inspector.gameObject.SetActive(false); foreach (var p in cast) p.Reset(); cast.Clear();
        }
        static void Calm(CharacterFace f) { if (f == null) return; f.mood = Mood.Calm; f.lookAt = null; f.drowse = f.overact = 0f; f.pupils = 1f; }

        void Clean()
        {
            eyeNow = afterNow = null; shake = 0f; foreach (var p in cast) { p.Restore(); p.Reset(); } foreach (var o in props) if (o != null) Destroy(o); props.Clear(); foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
            MischiefFx.StopAll(); if (hud != null) hud.Clear(); if (CatsHouse.Instance != null && CatsHouse.Instance.House != null) House.Shine = 1f; if (view != null) { view.targetTexture = null; Destroy(view.gameObject); view = null; } if (Mischief.Instance != null) Mischief.Instance.Blush(0f); if (R != null && P != null) P.transform.localScale = Vector3.one;
        }

        void Close()
        {
            if (!open) return; open = false; Clean(); Cast(); cam.enabled = false; HouseLamps.Focus = null; foreach (var c in R.allCats) { c.Scripted = false; c.ResetForRound(true); } R.allCats[1].gameObject.SetActive(R.inputs.Count != 1);
            P.body.Teleport(R.finale.painterAt.position, R.finale.painterAt.rotation); P.Script(false); foreach (var c in R.cameras) c.GetComponent<Camera>().enabled = true; if (CatsHouse.Instance != null) CatsHouse.Instance.Furnish();
        }

        /// <summary>Before anybody else thinks about this frame: the bones go back to where the clips left them.</summary>
        public void Rewind() { foreach (var p in cast) p.Restore(); }
        void LateUpdate()
        {
            if (!open) return; float dt = Time.deltaTime; foreach (var p in cast) p.Apply(Mathf.Max(dt, 1e-4f)); eyeNow?.Invoke(shotT); afterNow?.Invoke(shotT);
            if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) shake = 0f;
            if (shake > 0.001f) { float t = Time.unscaledTime * 31f; cam.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 1f) - 0.5f) * shake * 7f, (Mathf.PerlinNoise(2f, t) - 0.5f) * shake * 7f, (Mathf.PerlinNoise(t, 5f) - 0.5f) * shake * 9f); shake = Mathf.MoveTowards(shake, 0f, dt * 2.6f); }
        }

        // ------------------------------------------------------------------ one shot
        /// <summary>act = what happens (before the poses), eye = where the camera is (after them), after = what hangs on the actors. All get seconds since the cut. A new panel lies down on the page.</summary>
        IEnumerator Shot(string name, float seconds, Action<float> act, Action<float> eye, Action<float> after = null, bool cut = true)
        {
            foreach (int h in loops) MischiefFx.Stop(h); loops.Clear(); Now = Now.Split('/')[0] + "/" + name; eyeNow = eye; afterNow = after; shotT = 0f; lastT = -1f; if (cut) hud.Cut();
            while (shotT < seconds) { act?.Invoke(shotT); HouseLamps.Focus ??= cam.transform.position; yield return null; lastT = shotT; shotT += string.IsNullOrEmpty(Only) || Only.Contains(name) ? Time.deltaTime : 0.2f; }
        }
        readonly List<int> loops = new List<int>();
        /// <summary>An effect that would go on for ever: until the next cut.</summary>
        void Hum(string id, Vector3 at, float scale = 1f) => loops.Add(MischiefFx.PlayAt(id, at, scale: scale));
        /// <summary>This moment of the shot is now (once).</summary>
        bool At(float t) => lastT < t && shotT >= t;
        static float S(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Out(float a, float b, float t) { float k = Mathf.InverseLerp(a, b, t); return 1f - Mathf.Pow(1f - k, 3f); }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 L(Vector3 a, Vector3 b, float k) => Vector3.LerpUnclamped(a, b, k);
        void Eye(Vector3 from, Vector3 at, float fov, float roll = 0f) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from) * Quaternion.Euler(0f, 0f, roll)); cam.fieldOfView = fov; }
        void Music(string name, float vol = 0.8f) => CatsScore.Instance?.Scene(name, vol);
        static void Snd(string set, float vol = 1f, float pitch = 1f) => DemoSound.Play(set, null, vol, pitch);

        // ------------------------------------------------------------------ actors
        StoryPuppet Act(StoryPuppet p) { if (!cast.Contains(p)) cast.Add(p); return p; }
        StoryPuppet Cat(PlayerCat c, Vector3 at, float yaw, string clip = "Idle", Mood mood = Mood.Calm, float drowse = 0f) { c.Teleport(at, Quaternion.Euler(0f, yaw, 0f)); c.Clips.Play(clip, 0f, 1f, true); c.Face.mood = mood; c.Face.lookAt = null; c.Face.drowse = drowse; c.Face.overact = 0f; var p = c == Ginger ? pG : pB; p.Reset(); return Act(p); }
        StoryPuppet Man(Vector3 at, float yaw, string clip = "Idle", Mood mood = Mood.Calm, Tool tool = Tool.None) { P.body.Teleport(at, Quaternion.Euler(0f, yaw, 0f)); P.body.Hold(tool); P.body.Clips.Play(clip, 0f, 1f, true); P.body.Face.mood = mood; P.body.Face.lookAt = null; pP.Reset(); return Act(pP); }
        StoryPuppet Boss(Vector3 at, float yaw, string clip = "Idle", Mood mood = Mood.Suspicious) { var i = R.finale.inspector; i.gameObject.SetActive(true); i.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); i.Play(clip, 0f, 1f, true); i.GetComponent<CharacterFace>().mood = mood; pI.Reset(); return Act(pI); }
        void ManAway() => P.body.Teleport(new Vector3(9f, -8f, -1.2f), Quaternion.identity);
        void CatAway(PlayerCat c) => c.Teleport(new Vector3(9f + c.slot, -8f, 4f), Quaternion.identity);
        CharacterFace Gary => P.body.Face;
        /// <summary>He says it: the words on a scrap below, the mouth moves.</summary>
        void Line(string ru, float seconds, string voice = null, float vol = 1f, bool top = false) { hud.Say(ru, seconds, top); if (voice != null) Snd(voice, vol); Gary.Shout(Mathf.Min(1.1f, seconds * 0.6f), 0.55f); }
        static void Turn(Transform t, float yaw, float rate) => t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0f, yaw, 0f), rate * Time.deltaTime);
        /// <summary>On a straight line at this speed, facing along it. True = there.</summary>
        bool Walk(Vector3 from, Vector3 to, float t, float speed) { float len = (to - from).magnitude, k = Mathf.Clamp01(t * speed / Mathf.Max(0.01f, len)); P.transform.position = Vector3.Lerp(from, to, k); if (k < 1f) { Vector3 d = to - from; d.y = 0f; P.transform.rotation = Quaternion.RotateTowards(P.transform.rotation, Quaternion.LookRotation(d), 520f * Time.deltaTime); P.body.Clips.Gait("Walk", speed); } else P.body.Clips.Play("Idle", 0.15f); return k >= 1f; }

        // ------------------------------------------------------------------ props
        T Keep<T>(T o) where T : UnityEngine.Object { props.Add(o); return o; }
        Transform Put(GameObject model, Vector3 at, float yaw = 0f, float scale = 1f) { var g = Keep(Mischief.Spawn(model, null, "Story_" + model.name)); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = Vector3.one * scale; return g.transform; }
        Transform Empty(string n, Vector3 at, float yaw = 0f) { var g = Keep(new GameObject("Story_" + n)); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); return g.transform; }
        static Texture2D Tex(string n) => Resources.Load<Texture2D>("Story/" + n);
        static string Lang(string n) => n + (Loc.En ? "_en" : "_ru");

        /// <summary>A flat picture in the flat: a note, a name on the wall, a shadow. at = its middle, out = the side it is seen from.</summary>
        class Sticker
        {
            public Transform t; public Material m; public float w, h; Vector3 left;
            /// <summary>Only the left share of it, as if it were being written.</summary>
            public void Write(float k) { k = Mathf.Clamp01(k); t.gameObject.SetActive(k > 0.002f); t.localScale = new Vector3(w * k, h, 1f); t.position = left + t.right * (w * k * 0.5f); m.SetTextureScale("_BaseMap", new Vector2(k, 1f)); }
            public void Begin() => left = t.position - t.right * w * 0.5f;
            public float Alpha { set { var c = m.GetColor("_BaseColor"); c.a = value; m.SetColor("_BaseColor", c); t.gameObject.SetActive(value > 0.004f); } }
        }
        static Mesh quad;
        static Mesh Quad() { if (quad == null) { quad = new Mesh { name = "StoryQuad", hideFlags = HideFlags.DontSave, vertices = new[] { V(-0.5f, -0.5f, 0f), V(0.5f, -0.5f, 0f), V(0.5f, 0.5f, 0f), V(-0.5f, 0.5f, 0f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; quad.RecalculateNormals(); quad.RecalculateBounds(); } return quad; }
        Sticker Pic(string tex, Vector3 at, Vector3 outward, float w, float h, float roll = 0f, float light = 0.92f, int layer = 0, Vector3? up = null) => Pic(Tex(tex), at, outward, w, h, roll, light, layer, up);
        Sticker Pic(Texture tex, Vector3 at, Vector3 outward, float w, float h, float roll = 0f, float light = 0.92f, int layer = 0, Vector3? up = null)
        {
            var g = Keep(new GameObject("Story_Pic")); g.AddComponent<MeshFilter>().sharedMesh = Quad(); var m = Keep(EmergentMessSystem.MakeTransparentUnlit("Story")); m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(light, light, light, 1f)); m.SetFloat("_Cull", 0f); m.renderQueue = 3000 + layer;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; g.transform.SetPositionAndRotation(at + outward * (0.002f * layer), Quaternion.LookRotation(-outward, up ?? Vector3.up) * Quaternion.Euler(0f, 0f, roll)); g.transform.localScale = new Vector3(w, h, 1f);
            var s = new Sticker { t = g.transform, m = m, w = w, h = h }; s.Begin(); return s;
        }

        Material Paint(Color c) { var m = Keep(new Material(kit.toon)); m.SetTexture("_BaseMap", Texture2D.whiteTexture); m.SetColor("_BaseColor", c); return m; }
        Transform Shape(PrimitiveType k, Transform parent, Vector3 at, Vector3 size, Material m) { var g = GameObject.CreatePrimitive(k); Destroy(g.GetComponent<Collider>()); if (parent == null) Keep(g); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = size; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return g.transform; }
        /// <summary>Wallpaper of the living room as a material.</summary>
        Material Wallpaper(float light = 1f) { var m = Keep(new Material(kit.toon)); if (HouseLook.Print(RoomId.Living, out var print, out var per)) { m.SetTexture("_BaseMap", print); m.SetTextureScale("_BaseMap", per); } m.SetColor("_BaseColor", new Color(light, light, light)); m.SetFloat("_OutlineWidth", 0f); m.SetFloat("_VertexAO", 0f); m.SetFloat("_Cull", 0f); return m; }

        /// <summary>A sheet of wallpaper on a wall that can come off from the top: Peel(0) hangs, Peel(1) has rolled down to the floor.</summary>
        class Paper
        {
            public Transform t; public Mesh mesh; public float w, h; const int N = 36; readonly Vector3[] v = new Vector3[(N + 1) * 2];
            public void Peel(float k)
            {
                float y0 = h * (1f - k), r = Mathf.Lerp(0.30f, 0.16f, k);
                for (int i = 0; i <= N; i++) { float y = h * i / N, z = 0f, s = y - y0; if (s > 0f) { float a = s / r; if (a < Mathf.PI) { y = y0 + r * Mathf.Sin(a); z = r * (1f - Mathf.Cos(a)); } else { y = Mathf.Max(0.02f, y0 - (s - Mathf.PI * r)); z = 2f * r + 0.05f * Mathf.Sin(s * 7f); } } v[i * 2] = new Vector3(-w / 2f, y, z); v[i * 2 + 1] = new Vector3(w / 2f, y, z); }
                mesh.vertices = v; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            }
            public Paper(float w, float h) { this.w = w; this.h = h; mesh = new Mesh { name = "StoryPaper" }; var u = new Vector2[v.Length]; var q = new int[N * 6]; for (int i = 0; i <= N; i++) { u[i * 2] = new Vector2(0f, h * i / N); u[i * 2 + 1] = new Vector2(w, h * i / N); if (i == N) break; int a = i * 2, b = i * 6; q[b] = a; q[b + 1] = a + 1; q[b + 2] = a + 2; q[b + 3] = a + 1; q[b + 4] = a + 3; q[b + 5] = a + 2; } mesh.vertices = v; mesh.uv = u; mesh.triangles = q; Peel(0f); }
        }
        /// <summary>at = the middle of its lower edge on the wall.</summary>
        Paper Sheet(Vector3 at, Vector3 outward, float w, float h, float light = 1f) { var p = new Paper(w, h); Keep(p.mesh); var g = Keep(new GameObject("Story_Sheet")); p.t = g.transform; g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(outward)); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Wallpaper(light); return p; }

        /// <summary>Loose things in the way of the actors or the camera. Walls, floors and big furniture stay.</summary>
        void Hide(Vector3 min, Vector3 max, float biggest = 1.6f)
        {
            var b = new Bounds(); b.SetMinMax(min, max); foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.enabled && b.Contains(r.bounds.center) && (r.bounds.size.x < biggest && r.bounds.size.z < biggest && r.bounds.size.y < 2.3f || r.bounds.size.y > 0.002f && r.bounds.size.y < 0.6f && r.bounds.max.y < b.min.y + 0.75f && r.bounds.size.x < 3.2f && r.bounds.size.z < 3.2f && !r.name.Contains("Floor_") && !r.name.Contains("Skirting")) && r.GetComponentInParent<PlayerCat>() == null && r.GetComponentInParent<PainterBrain>() == null && r.GetComponentInParent<CharacterAnimator>() == null && r.GetComponentInParent<Attic>() == null && !r.name.StartsWith("Story_") && !r.name.StartsWith("Kit_") && r.transform.root.name.IndexOf("Story_") != 0) { r.enabled = false; hidden.Add(r); }
        }
        /// <summary>Everything that was hidden after this mark is back.</summary>
        void Unhide(int mark) { for (int i = hidden.Count - 1; i >= mark; i--) { if (hidden[i] != null) hidden[i].enabled = true; hidden.RemoveAt(i); } }
        void Hide(Transform t) { foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); } }
    }

    /// <summary>Runs before everybody: the poses of the last frame are taken off again.</summary>
    [DefaultExecutionOrder(-1000)]
    public class StoryRewind : MonoBehaviour { void Update() { if (Story.Instance != null) Story.Instance.Rewind(); StoryRevenge.Rewind(); } }
}
