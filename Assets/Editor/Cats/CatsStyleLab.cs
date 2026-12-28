using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Camera protocol of the visual pass (Docs/Visual_Polish_Log.md). Same views, same moment, the game's own post-processing.
    /// Rooms: one still per room and state. Heroes: each player's own camera with a cat at the wall and a cat on the open floor, the painter beside them,
    /// plus a colour mask of the three heroes, so Tools/Visual/contrast.py can measure how well they separate. Play: the real split screen with HUD.
    /// Temp/Polish/tag.txt = file prefix; Temp/Polish/variant.txt = quick look tests separated by '+', undone when Play Mode ends.
    /// </summary>
    [InitializeOnLoad]
    public static class CatsStyleLab
    {
        const string Job = "60sOfFun.StyleLab", Dir = "Temp/Polish/";
        static readonly StringBuilder log = new StringBuilder(); static string tag = "x"; static int errors; static System.Action undo;

        static CatsStyleLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Style - Rooms", priority = 160)] public static void Rooms() => Launch("rooms");
        [MenuItem("Tools/60s of Fun/Cats/Style - Heroes", priority = 160)] public static void Heroes() => Launch("heroes");
        /// <summary>Rooms and Heroes in one Play Mode, for quick loops over the whole house.</summary>
        [MenuItem("Tools/60s of Fun/Cats/Style - Rooms and Heroes", priority = 160)] public static void Both() => Launch("both");
        /// <summary>Poses differ from run to run and move the result by about 7 views of 230, so a number for the log is taken three times: tags a, b, c.</summary>
        [MenuItem("Tools/60s of Fun/Cats/Style - Heroes x 3", priority = 160)] public static void Thrice() => Launch("heroes3");
        [MenuItem("Tools/60s of Fun/Cats/Style - Play", priority = 160)] public static void Play() => Launch("play");
        [MenuItem("Tools/60s of Fun/Cats/Style - Living Only", priority = 161)] public static void Living() => Launch("living");
        [MenuItem("Tools/60s of Fun/Cats/Style - Hall Only", priority = 161)] public static void Hall() => Launch("hall");
        [MenuItem("Tools/60s of Fun/Cats/Style - Dining Only", priority = 161)] public static void Dining() => Launch("dining");
        [MenuItem("Tools/60s of Fun/Cats/Style - Kitchen Only", priority = 161)] public static void Kitchen() => Launch("kitchen");
        [MenuItem("Tools/60s of Fun/Cats/Style - Bedroom Only", priority = 161)] public static void Bedroom() => Launch("bedroom");
        [MenuItem("Tools/60s of Fun/Cats/Style - Kids Only", priority = 161)] public static void Kids() => Launch("kids");
        [MenuItem("Tools/60s of Fun/Cats/Style - Study Only", priority = 161)] public static void Study() => Launch("study");
        [MenuItem("Tools/60s of Fun/Cats/Style - Laundry Only", priority = 161)] public static void Laundry() => Launch("laundry");
        [MenuItem("Tools/60s of Fun/Cats/Style - Bath Only", priority = 161)] public static void Bath() => Launch("bath");
        [MenuItem("Tools/60s of Fun/Cats/Style - Other Places", priority = 161)] public static void Other() => Launch("places");
        [MenuItem("Tools/60s of Fun/Cats/Style - Frame Time", priority = 161)] public static void Time_() => Launch("time");
        [MenuItem("Tools/60s of Fun/Cats/Style - Frame Time Probe", priority = 161)] public static void Probe_() => Launch("probe");
        [MenuItem("Tools/60s of Fun/Cats/Style - Is Anything Missing", priority = 161)] public static void Missing_() => Launch("missing");
        [MenuItem("Tools/60s of Fun/Cats/Style - Motion", priority = 161)] public static void Motion() => Launch("motion");

        [MenuItem("Tools/60s of Fun/Cats/Style - Lamp Life", priority = 161)] public static void Lamp() => Launch("lamp");

        [MenuItem("Tools/60s of Fun/Cats/Style - Sofa Corner", priority = 161)] public static void Sofa() => Launch("sofa");

        static void Launch(string job)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Style] stop Play Mode first"); return; }
            if (EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Style] open the level first"); return; }
            Directory.CreateDirectory(Dir); if (File.Exists(Dir + "style_done.txt")) File.Delete(Dir + "style_done.txt");
            SessionState.SetString(Job, job); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            string job = SessionState.GetString(Job, ""); if (s != PlayModeStateChange.EnteredPlayMode || job == "") return;
            SessionState.SetString(Job, ""); tag = File.Exists(Dir + "tag.txt") ? File.ReadAllText(Dir + "tag.txt").Trim() : "x"; log.Clear(); errors = 0;
            ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; var clock = System.Diagnostics.Stopwatch.StartNew();
            begun = false; PlayModeRunner.Run(job == "rooms" ? RoomRun(States) : job == "both" ? BothRun() : job == "places" ? PlacesRun() : job == "heroes3" ? ThriceRun() : job == "time" ? TimeRun() : job == "probe" ? ProbeRun() : job == "missing" ? MissingRun() : job == "heroes" ? HeroRun(States, null, false) : job == "play" ? HeroRun(new[] { "fresh", "wrecked" }, null, true) : job == "motion" ? MotionRun() : job == "lamp" ? LampRun() : job == "sofa" ? SofaRun() : LivingRun(job), () =>
            {
                HouseLamps.Focus = null; ShaderUtil.allowAsyncCompilation = true; undo?.Invoke(); undo = null; Application.logMessageReceived -= OnLog; log.AppendLine("seconds " + clock.Elapsed.TotalSeconds.ToString("0"));
                File.WriteAllText(Dir + tag + "_style_" + job + "_log.txt", log.ToString()); File.WriteAllText(Dir + "style_done.txt", job + " errors=" + errors + " seconds=" + clock.Elapsed.TotalSeconds.ToString("0"));
                EditorApplication.ExitPlaymode();
            }, 1f / 30f);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 20) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Геймпад"; public bool Connected => true; public bool HasLook => true;
            public string Key(CatAction a) => a == CatAction.Paw ? "X" : a == CatAction.Jump ? "A" : a == CatAction.Meow ? "B" : a == CatAction.Innocent ? "LT" : "A";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }

        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static int Solid => SfLayers.WorldMask & ~(1 << SfLayers.Pest);
        static readonly string[] States = { "raw", "half", "fresh", "wrecked", "dark" };

        /// <summary>The first nine are the views of "Polish - Rooms", so old frames stay comparable.</summary>
        static readonly (string name, RoomId id, Vector3 from, Vector3 at)[] Views =
        {
            ("living", RoomId.Living, new Vector3(-4.3f, 1.75f, 0.35f), new Vector3(-9.6f, 0.75f, 2.6f)), ("dining", RoomId.Dining, new Vector3(-2.9f, 1.9f, 0.4f), new Vector3(0.9f, 0.9f, 4.6f)),
            ("kitchen", RoomId.Kitchen, new Vector3(4.0f, 1.9f, 3.4f), new Vector3(7.9f, 0.7f, -0.2f)), ("bedroom", RoomId.Bedroom, new Vector3(-9.3f, 4.95f, 1.5f), new Vector3(-5.6f, 3.8f, 3.0f)),
            ("kids", RoomId.Kids, new Vector3(-5.0f, 4.95f, 1.3f), new Vector3(-1.5f, 3.8f, 2.9f)), ("study", RoomId.Study, new Vector3(9.1f, 4.95f, 1.2f), new Vector3(5.5f, 3.8f, 2.8f)),
            ("hall", RoomId.Hallway, new Vector3(0.4f, 1.7f, -1.3f), new Vector3(-6f, 0.4f, -1.4f)), ("laundry", RoomId.Laundry, new Vector3(4.6f, 1.9f, -2.2f), new Vector3(4.8f, 0.3f, -4.6f)), ("bath", RoomId.Bathroom, new Vector3(4.4f, 4.95f, -2.5f), new Vector3(4.4f, 3.2f, -4.4f))
        };

        static void Set(string state)
        {
            var light = ApartmentLightingController.Instance; if (light.Blackout) light.EndBlackout(false);
            foreach (var z in RenovationZone.All)
            {
                z.startsClean = false; z.ResetForRound(true);
                if (state == "half") z.AddInstantProgress(0.5f); else if (state != "raw") z.DebugCompleteAll();
            }
            Wreckage.Instance.ResetForRound(true);
            if (state == "wrecked") foreach (var z in RenovationZone.All) for (int i = 0; i < 9; i++) z.ApplySabotage(0.05f, PestKind.Cat);
            if (state == "dark") light.StartBlackout(60f);
        }

        static Texture2D Grab(Camera cam, int w, int h, bool flat = false)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, flat ? 1 : CatsLab.Samples); var was = cam.targetTexture; var rect = cam.rect;
            cam.rect = new Rect(0f, 0f, 1f, 1f); cam.targetTexture = rt; cam.Render(); cam.targetTexture = was; cam.rect = rect;             // a player's camera draws only its half of the screen
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); return t;
        }
        static void Save(Texture2D t, string file, bool exact = false) { File.WriteAllBytes(Dir + tag + "_" + file, exact ? t.EncodeToPNG() : t.EncodeToJPG(92)); Object.DestroyImmediate(t); }

        /// <summary>A still camera that sees what a player's camera would: same post-processing and anti-aliasing.</summary>
        static Camera Still()
        {
            var cam = new GameObject("StillCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 68f; cam.nearClipPlane = 0.05f; cam.allowHDR = true;
            var game = CatsRound.Instance.cameras[0].GetComponent<Camera>().GetUniversalAdditionalCameraData(); var d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.antialiasing = game.antialiasing; d.antialiasingQuality = game.antialiasingQuality; d.volumeLayerMask = game.volumeLayerMask; return cam;
        }

        static IEnumerator Begin(Pad a, Pad b, bool plain = false)
        {
            if (begun) yield break; begun = true; var r = CatsRound.Instance; yield return W(0.4f); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null; r.painter.Script(true); r.painter.body.Clips.Play("Idle", 0f);
            if (!plain) undo = Variant(File.Exists(Dir + "variant.txt") ? File.ReadAllText(Dir + "variant.txt").Trim() : "");
        }

        /// <summary>Where the painter has no job but cats run: gallery, stairs, attic, front door.</summary>
        static readonly (string name, Vector3 cat, Vector3 from, Vector3 at)[] Places =
        {
            ("gallery", new Vector3(-6f, 3.08f, -1f), new Vector3(-9.2f, 4.9f, -0.6f), new Vector3(-1f, 3.7f, -1.1f)), ("galleryeast", new Vector3(6f, 3.08f, -1f), new Vector3(9.2f, 4.9f, -0.6f), new Vector3(1f, 3.7f, -1.1f)),
            ("overlook", new Vector3(0.3f, 3.08f, -0.2f), new Vector3(1.4f, 4.7f, -0.4f), new Vector3(-0.6f, 1.2f, 3.6f)), ("stairs", new Vector3(-1.2f, 0.4f, -2.6f), new Vector3(-0.3f, 1.8f, -0.9f), new Vector3(-0.9f, 1.3f, -4.8f)),
            ("stairsup", new Vector3(0.7f, 2.3f, -4f), new Vector3(0.7f, 4.8f, -1.2f), new Vector3(0.3f, 2.0f, -5.2f)), ("attic", new Vector3(3.3f, 3.08f, 2.6f), new Vector3(4.9f, 4.8f, 4.2f), new Vector3(2.4f, 3.3f, 1.4f)), ("door", new Vector3(-9f, 0.03f, -1.6f), new Vector3(-8.2f, 1.7f, -0.7f), new Vector3(-9.2f, 0.7f, -2.6f))
        };
        static IEnumerator PlacesRun()
        {
            yield return Begin(new Pad(), new Pad()); var r = CatsRound.Instance; var cam = Still(); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            foreach (var state in new[] { "fresh", "dark" })
            {
                Set(state); yield return W(1.2f);
                foreach (var v in Places)
                {
                    MatchStateController.Instance.DebugSetTimeRemaining(50f); for (int i = 0; i < 2; i++) r.cats[i].Teleport(v.cat + Vector3.right * i * 0.5f, Quaternion.Euler(0f, 40f, 0f)); r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return null; yield return null; yield return null; r.cats[0].cam.Snap(); yield return null;
                    cam.transform.position = v.from; cam.transform.LookAt(v.at); Save(Grab(cam, 960, 540), "place_" + v.name + "_" + state + ".jpg"); Save(Grab(r.cats[0].cam.cam, 480, 540), "placecat_" + v.name + "_" + state + ".jpg");
                }
            }
        }

        /// <summary>What a frame costs in every room, and which part of the light costs it. Measured twice, because the first room pays for warming up.</summary>
        static IEnumerator TimeRun()
        {
            yield return Begin(new Pad(), new Pad()); var r = CatsRound.Instance; Set("fresh"); yield return null; yield return null; var spots = Views.ToDictionary(v => v.name, v => Find(v.id)); Set("wrecked"); yield return W(3f); var sun = ApartmentLightingController.Instance.sun; var lamps = Object.FindAnyObjectByType<HouseLamps>();
            for (int pass = 0; pass < 2; pass++) foreach (var v in Views)
            {
                var s = spots[v.name]; MatchStateController.Instance.DebugSetTimeRemaining(50f); var face = Quaternion.LookRotation(-s.n); r.cats[0].Teleport(s.wall + Vector3.up * 0.03f, face); r.cats[1].Teleport(s.floor + Vector3.up * 0.03f, face); r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); for (int i = 0; i < 4; i++) yield return null;
                var cam = r.cats[0].cam.cam; var line = new StringBuilder("  time " + v.name + " all " + Cost(cam).ToString("0.00")); var on = lamps.lamps.Where(l => l.beam.shadows != LightShadows.None).ToArray();
                foreach (var l in on) l.beam.shadows = LightShadows.None; line.Append(" | no lamp shadows " + Cost(cam).ToString("0.00")); foreach (var l in on) l.beam.enabled = false; line.Append(" | no lamps " + Cost(cam).ToString("0.00")); foreach (var l in on) { l.beam.enabled = true; l.beam.shadows = LightShadows.Soft; }
                sun.shadows = LightShadows.None; line.Append(" | no sun shadow " + Cost(cam).ToString("0.00")); sun.shadows = LightShadows.Soft; line.Append(" | again all " + Cost(cam).ToString("0.00") + " | burning " + string.Join(" ", on.Select(l => l.beam.transform.parent.name == "HouseLook" ? l.beam.name : l.beam.transform.parent.name))); log.AppendLine(line.ToString());
            }
        }

        /// <summary>Why a room is slow: the same frame with one thing missing at a time. The room is the first word of variant.txt, bedroom if it is empty.</summary>
        static IEnumerator ProbeRun()
        {
            yield return Begin(new Pad(), new Pad(), true); var r = CatsRound.Instance; string name = File.Exists(Dir + "variant.txt") ? File.ReadAllText(Dir + "variant.txt").Trim() : ""; var v = Views.FirstOrDefault(x => x.name == name); if (v.name == null) v = Views[3]; Set("fresh"); yield return null; yield return null; var s = Find(v.id);
            void Stand() { MatchStateController.Instance.DebugSetTimeRemaining(50f); var face = Quaternion.LookRotation(-s.n); r.cats[0].Teleport(s.wall + Vector3.up * 0.03f, face); r.cats[1].Teleport(s.floor + Vector3.up * 0.03f, face); r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); }
            var cam = r.cats[0].cam.cam; var d = cam.GetUniversalAdditionalCameraData(); void Say(string what) => log.AppendLine("  probe " + v.name + " " + what + " " + Cost(cam).ToString("0.00"));
            foreach (var state in new[] { "fresh", "wrecked" }) { Set(state); Stand(); yield return W(state == "wrecked" ? 3f : 1f); Stand(); yield return null; yield return null; Say(state); }
            d.renderPostProcessing = false; Say("no post"); d.renderPostProcessing = true; var aa = d.antialiasing; d.antialiasing = AntialiasingMode.None; Say("no fxaa"); d.antialiasing = aa;
            var feature = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset").rendererFeatures[0]; feature.SetActive(false); Say("no ssao"); feature.SetActive(true);
            int mask = cam.cullingMask; cam.cullingMask = 0; Say("nothing drawn"); cam.cullingMask = mask; float farWas = cam.farClipPlane; cam.farClipPlane = 6f; Say("only 6 m deep"); cam.farClipPlane = farWas;
            var all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray(); var planes = GeometryUtility.CalculateFrustumPlanes(cam); var seen = all.Where(x => GeometryUtility.TestPlanesAABB(planes, x.bounds)).ToArray(); log.AppendLine("  renderers " + all.Length + ", in view " + seen.Length);
            string Group(Renderer x) { var m = x.sharedMaterial; return x.GetType().Name + " / " + (m == null ? "none" : m.shader.name) + (x.transform.root.name == "Apartment" ? "" : " / " + x.transform.root.name); }
            foreach (var g in all.GroupBy(Group).OrderByDescending(g => g.Count()).Take(16)) { var l = g.ToArray(); foreach (var x in l) x.forceRenderingOff = true; Say("without " + l.Length + " (" + l.Count(x => System.Array.IndexOf(seen, x) >= 0) + " in view) " + g.Key); foreach (var x in l) x.forceRenderingOff = false; }
            Say("again all");
        }

        /// <summary>"Bake What Walls Hide" must not change a single picture: every room from many places at two heights in four directions, with and without it, in the same moment.</summary>
        static IEnumerator MissingRun()
        {
            yield return Begin(new Pad(), new Pad()); Set("wrecked"); Park(); yield return W(3f); var cam = Still(); cam.nearClipPlane = CatsRound.Instance.cats[0].cam.cam.nearClipPlane; int views = 0, bad = 0; Object.DestroyImmediate(Grab(cam, 64, 36));
            foreach (var room in ApartmentRoom.All.ToArray())
            {
                HouseLamps.Focus = room.transform.position; yield return null; yield return null; int stepX = Mathf.Max(3, Mathf.RoundToInt(room.size.x / 1.6f)), stepZ = Mathf.Max(3, Mathf.RoundToInt(room.size.z / 1.2f));
                for (int x = 0; x < stepX; x++) for (int z = 0; z < stepZ; z++) foreach (float y in new[] { 0.45f, 1.8f })
                {
                    Vector3 p = room.transform.position + new Vector3(((x + 0.5f) / stepX - 0.5f) * (room.size.x - 0.5f), y, ((z + 0.5f) / stepZ - 0.5f) * (room.size.z - 0.5f)); if (Physics.CheckSphere(p, 0.12f, Solid, QueryTriggerInteraction.Ignore)) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        cam.transform.SetPositionAndRotation(p, Quaternion.Euler(y > 1f ? 18f : 2f, 45f + 90f * k, 0f)); cam.useOcclusionCulling = false; var a = Grab(cam, 256, 144); cam.useOcclusionCulling = true; var b = Grab(cam, 256, 144); var pa = a.GetPixels32(); var pb = b.GetPixels32(); int off = 0;
                        for (int i = 0; i < pa.Length; i++) if (Mathf.Abs(pa[i].r - pb[i].r) + Mathf.Abs(pa[i].g - pb[i].g) + Mathf.Abs(pa[i].b - pb[i].b) > 45) off++;
                        views++; if (off > 40) { bad++; log.AppendLine("  missing " + room.id + " " + p.ToString("F2") + " turn " + k + " pixels " + off); if (bad <= 12) { Save(a, "missing_" + bad + "_full.jpg"); Save(b, "missing_" + bad + "_cut.jpg"); continue; } } Object.DestroyImmediate(a); Object.DestroyImmediate(b);
                    }
                }
            }
            log.AppendLine("views " + views + ", different " + bad);
        }

        static IEnumerator ThriceRun() { string own = tag; foreach (var k in new[] { "a", "b", "c" }) { tag = own + k; yield return HeroRun(States, null, false); yield return W(0.37f); } tag = own; }

        static bool begun;
        static IEnumerator BothRun() { yield return RoomRun(States); HouseLamps.Focus = null; yield return HeroRun(States, null, false); }

        static void Park()
        {
            var r = CatsRound.Instance; r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            r.cats[0].Teleport(new Vector3(-9.4f, 0.02f, -1f), Quaternion.identity); r.cats[1].Teleport(new Vector3(-9f, 0.02f, -1f), Quaternion.identity);
        }

        static IEnumerator RoomRun(string[] states, string only = null)
        {
            yield return Begin(new Pad(), new Pad()); Park(); var cam = Still();
            foreach (var state in states)
            {
                Set(state); MatchStateController.Instance.DebugSetTimeRemaining(50f); yield return W(state == "wrecked" ? 2.8f : 1.2f);          // a tear needs time to run across the wall
                foreach (var v in Views) { if (only != null && v.name != only) continue; HouseLamps.Focus = new Vector3(v.id == RoomId.Hallway ? -3.4f : v.at.x, ApartmentRoom.Get(v.id).transform.position.y, v.at.z); yield return null; yield return null; cam.transform.position = v.from; cam.transform.LookAt(v.at); Save(Grab(cam, 1280, 720), "room_" + v.name + "_" + state + ".jpg"); }
            }
        }

        class Spot { public Vector3 wall, floor, man; public Vector3 n; public float clear = -1f; public bool hasMan, hasFloor; }

        static bool Free(Vector3 p, float r = 0.17f) => !Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * (r + 0.15f), r, Solid, QueryTriggerInteraction.Ignore);

        /// <summary>Where a cat can claw this room's wall with room for the camera behind it, where one can stand in the open, and where the painter fits next to them.</summary>
        static Spot Find(RoomId id)
        {
            var room = ApartmentRoom.Get(id); var s = new Spot(); if (room == null) return s; float y = room.transform.position.y; Vector3 c = room.transform.position; var open = new List<Vector3>();
            for (float x = -room.size.x * 0.5f + 0.35f; x < room.size.x * 0.5f - 0.3f; x += 0.25f)
                for (float z = -room.size.z * 0.5f + 0.35f; z < room.size.z * 0.5f - 0.3f; z += 0.25f)
                {
                    Vector3 at = new Vector3(c.x + x, y, c.z + z); if (!Free(at)) continue; open.Add(at);
                    var w = Wreckage.Wall(at + Vector3.up * 0.28f, 0.55f); if (w == null || w.floor) continue;
                    float back = Physics.SphereCast(at + Vector3.up * 0.6f, 0.2f, w.n, out var h, 3f, Solid, QueryTriggerInteraction.Ignore) ? h.distance : 3f;
                    var m = w.On(at); float edge = Mathf.Min(m.x, w.size.x - m.x), score = back + Mathf.Min(edge, 1.5f) * 0.8f + (w.main ? 0.6f : 0f);
                    if (score > s.clear) { s.clear = score; s.wall = at; s.n = w.n; }
                }
            if (s.clear < 0f) return s;
            Vector3 side = Vector3.Cross(Vector3.up, s.n); float best = 99f;
            foreach (var p in open)
            {
                Vector3 d = p - s.wall; float along = Mathf.Abs(Vector3.Dot(d, side)), off = Vector3.Dot(d, s.n), q = Mathf.Abs(along - 1.0f) + Mathf.Abs(off - 1.5f);
                if (along > 0.55f && q < best) { best = q; s.floor = p; s.hasFloor = true; }
            }
            best = 99f;
            foreach (var p in open)
            {
                Vector3 d = p - s.wall; float along = Vector3.Dot(d, side), off = Vector3.Dot(d, s.n), other = s.hasFloor ? Mathf.Sign(Vector3.Dot(s.floor - s.wall, side)) : 1f, q = Mathf.Abs(along * -other - 1.2f) + Mathf.Abs(off - 0.35f);
                if (Mathf.Abs(along) > 0.8f && q < best && Free(p, 0.3f)) { best = q; s.man = p; s.hasMan = true; }
            }
            return s;
        }

        /// <summary>Milliseconds for one half of the screen, 960 x 1080, waiting for the GPU. "Polish - Screens and Frame Time" says the same but keeps the split-screen rect, so it draws a quarter.</summary>
        static float Cost(Camera cam)
        {
            var rt = new RenderTexture(960, 1080, 24) { antiAliasing = CatsLab.Samples }; var one = new Texture2D(1, 1); var was = cam.targetTexture; var rect = cam.rect; cam.rect = new Rect(0f, 0f, 1f, 1f); cam.targetTexture = rt; float best = 99f;
            void Wait() { RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
            for (int i = 0; i < 6; i++) cam.Render(); Wait();
            for (int k = 0; k < 3; k++) { var t = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) cam.Render(); Wait(); best = Mathf.Min(best, (float)t.Elapsed.TotalMilliseconds / 40f); }
            cam.targetTexture = was; cam.rect = rect; Object.DestroyImmediate(rt); Object.DestroyImmediate(one); return best;
        }

        static readonly Color[] Ids = { Color.red, Color.green, Color.blue };

        /// <summary>The same frame with the heroes as flat red (Ginger), green (Bordo) and blue (painter), nothing else touched.</summary>
        static Texture2D Mask(Camera cam, int w, int h, Material[] flat)
        {
            var r = CatsRound.Instance; var who = new[] { r.cats[0].gameObject, r.cats[1].gameObject, r.painter.gameObject }; var kept = new List<(Renderer, Material[])>();
            for (int i = 0; i < 3; i++) foreach (var x in who[i].GetComponentsInChildren<Renderer>()) { if (!(x is SkinnedMeshRenderer)) continue; kept.Add((x, x.sharedMaterials)); int k = i; x.sharedMaterials = x.sharedMaterials.Select(_ => flat[k]).ToArray(); }
            var d = cam.GetUniversalAdditionalCameraData(); bool post = d.renderPostProcessing; var aa = d.antialiasing; d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None;
            var t = Grab(cam, w, h, true); d.renderPostProcessing = post; d.antialiasing = aa; foreach (var (x, m) in kept) x.sharedMaterials = m; return t;
        }

        static IEnumerator HeroRun(string[] states, string only, bool split)
        {
            var a = new Pad(); var b = new Pad(); yield return Begin(a, b); var r = CatsRound.Instance; Set("fresh"); yield return null; yield return null;
            var spots = Views.ToDictionary(v => v.name, v => Find(v.id)); var flat = Ids.Select(c => { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }).ToArray();
            foreach (var kv in spots) log.AppendLine(kv.Key + " wall " + kv.Value.wall.ToString("F2") + " n " + kv.Value.n.ToString("F0") + " floor " + (kv.Value.hasFloor ? kv.Value.floor.ToString("F2") : "-") + " man " + (kv.Value.hasMan ? kv.Value.man.ToString("F2") : "-"));
            foreach (var state in states)
            {
                Set(state); yield return W(1.0f);
                foreach (var v in Views)
                {
                    if (only != null && v.name != only) continue; var s = spots[v.name]; if (s.clear < 0f) { log.AppendLine("!! no spot in " + v.name); continue; }
                    MatchStateController.Instance.DebugSetTimeRemaining(50f); var face = Quaternion.LookRotation(-s.n);
                    r.cats[0].Teleport(s.wall + Vector3.up * 0.03f, face); r.cats[1].Teleport((s.hasFloor ? s.floor : s.wall + s.n) + Vector3.up * 0.03f, face);
                    r.painter.body.Teleport(s.hasMan ? s.man : new Vector3(8.9f, 0f, -1.2f), Quaternion.LookRotation(s.n)); a.Next = b.Next = default; r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return null; yield return null; r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return null;
                    if (split) { CatsLab.Shot("style_tmp", 1920, 1080); File.Copy("Temp/Cats/style_tmp.jpg", Dir + tag + "_play_" + v.name + "_" + state + ".jpg", true); continue; }
                    for (int i = 0; i < 2; i++) { var cam = r.cats[i].cam.cam; string n = "hero_" + v.name + "_" + state + "_" + i; Save(Grab(cam, 640, 720), n + ".jpg"); Save(Mask(cam, 640, 720, flat), n + "_mask.png", true); }
                    if (state == "wrecked") log.AppendLine("  cost " + v.name + " " + Cost(r.cats[0].cam.cam).ToString("0.00") + " / " + Cost(r.cats[1].cam.cam).ToString("0.00") + " ms, half a screen, players 1 / 2");
                }
            }
            foreach (var m in flat) Object.DestroyImmediate(m);
        }

        /// <summary>Extra stills of a room that is being worked on.</summary>
        static readonly (string room, string name, Vector3 from, Vector3 at)[] Close =
        {
            ("hall", "east", new Vector3(0.9f, 1.6f, -1.1f), new Vector3(8.5f, 0.6f, -1.45f)), ("hall", "south", new Vector3(-5.0f, 1.25f, -0.6f), new Vector3(-5.4f, 1.2f, -2.3f)), ("hall", "low", new Vector3(-3.9f, 0.65f, -0.95f), new Vector3(-3.95f, 0.45f, -2.3f)),
            ("hall", "north", new Vector3(-3.6f, 1.25f, -2.1f), new Vector3(-3.3f, 1.2f, -0.4f)), ("hall", "floor", new Vector3(-7.6f, 2.2f, -1.4f), new Vector3(-6.6f, 0f, -1.35f)), ("hall", "phone", new Vector3(-2.6f, 1.3f, -1.7f), new Vector3(-1.9f, 1.05f, -0.4f)), ("hall", "speed", new Vector3(4.2f, 1.1f, -1.9f), new Vector3(3.6f, 1.1f, -0.4f)),
            ("dining", "table", new Vector3(-0.15f, 1.35f, 1.95f), new Vector3(0.05f, 0.85f, 3.4f)), ("dining", "left", new Vector3(-1.9f, 1.35f, 2.5f), new Vector3(-2.0f, 1.25f, 4.6f)), ("dining", "right", new Vector3(1.9f, 1.35f, 2.4f), new Vector3(1.8f, 1.25f, 4.6f)), ("dining", "garland", new Vector3(-0.3f, 0.9f, 0.5f), new Vector3(-0.3f, 1.9f, 4.5f)),
            ("dining", "floor", new Vector3(-0.1f, 2.7f, -0.05f), new Vector3(-0.1f, 0f, 1.5f)), ("dining", "west", new Vector3(-1.9f, 1.0f, 3.2f), new Vector3(-3.5f, 0.95f, 3.7f)), ("dining", "south", new Vector3(0.9f, 1.1f, 1.7f), new Vector3(0.6f, 0.95f, -0.2f)),
            ("kitchen", "work", new Vector3(7.6f, 1.35f, 2.0f), new Vector3(7.75f, 1.2f, -0.2f)), ("kitchen", "pots", new Vector3(7.45f, 1.25f, 2.15f), new Vector3(8.4f, 0.8f, 1.6f)), ("kitchen", "floor", new Vector3(5.6f, 2.6f, 0.2f), new Vector3(5.7f, 0f, 1.7f)), ("kitchen", "stove", new Vector3(5.9f, 1.4f, 1.6f), new Vector3(7.0f, 1.0f, 4.4f)),
            ("kitchen", "west", new Vector3(5.0f, 1.2f, 3.0f), new Vector3(3.1f, 1.05f, 3.4f)), ("kitchen", "east", new Vector3(7.5f, 1.3f, 0.9f), new Vector3(9.3f, 1.15f, 0.6f)), ("kitchen", "southwest", new Vector3(4.0f, 1.2f, 1.9f), new Vector3(3.8f, 1.05f, -0.2f)),
            ("bedroom", "work", new Vector3(-7.5f, 4.35f, 2.35f), new Vector3(-5.5f, 4.25f, 2.3f)), ("bedroom", "vanity", new Vector3(-6.75f, 4.35f, 1.85f), new Vector3(-5.95f, 3.95f, 0.95f)), ("bedroom", "floor", new Vector3(-9.0f, 5.35f, 2.2f), new Vector3(-7.3f, 3.05f, 2.35f)), ("bedroom", "bed", new Vector3(-7.3f, 4.5f, 1.35f), new Vector3(-9.0f, 3.65f, 3.2f)),
            ("bedroom", "door", new Vector3(-7.9f, 4.4f, 3.0f), new Vector3(-8.5f, 4.25f, 0.7f)), ("bedroom", "lamp", new Vector3(-6.7f, 4.6f, 1.4f), new Vector3(-7.7f, 5.5f, 2.5f)), ("bedroom", "wardrobe", new Vector3(-7.0f, 4.3f, 2.3f), new Vector3(-6.2f, 4.15f, 4.2f)),
            ("kids", "work", new Vector3(-3.5f, 4.35f, 2.3f), new Vector3(-1.4f, 4.2f, 2.2f)), ("kids", "chest", new Vector3(-3.3f, 4.1f, 2.4f), new Vector3(-2.9f, 3.6f, 4.4f)), ("kids", "bed", new Vector3(-3.2f, 4.4f, 2.0f), new Vector3(-5.2f, 4.1f, 3.6f)), ("kids", "floor", new Vector3(-4.6f, 5.35f, 2.3f), new Vector3(-3.0f, 3.05f, 2.3f)), ("kids", "door", new Vector3(-3.4f, 4.4f, 3.2f), new Vector3(-4.3f, 4.2f, 0.7f)), ("kids", "lamp", new Vector3(-4.3f, 4.5f, 1.3f), new Vector3(-3.4f, 5.5f, 2.4f)),
            ("study", "work", new Vector3(7.5f, 4.35f, 2.2f), new Vector3(5.4f, 4.25f, 2.2f)), ("study", "desk", new Vector3(7.2f, 4.4f, 2.5f), new Vector3(7.3f, 3.95f, 4.4f)), ("study", "floor", new Vector3(8.6f, 5.35f, 2.3f), new Vector3(7.0f, 3.05f, 2.3f)), ("study", "safe", new Vector3(7.9f, 4.35f, 2.8f), new Vector3(8.6f, 4.3f, 0.7f)), ("study", "window", new Vector3(7.4f, 4.4f, 2.0f), new Vector3(9.3f, 4.3f, 1.9f)), ("study", "lamp", new Vector3(6.2f, 4.5f, 1.4f), new Vector3(7.3f, 5.5f, 2.5f)),
            ("laundry", "south", new Vector3(4.8f, 0.95f, -2.8f), new Vector3(4.8f, 0.9f, -5.4f)), ("laundry", "west", new Vector3(5.2f, 1.4f, -3.3f), new Vector3(3.1f, 1.35f, -3.4f)), ("laundry", "east", new Vector3(4.4f, 1.4f, -3.4f), new Vector3(6.5f, 1.25f, -3.1f)), ("laundry", "floor", new Vector3(4.8f, 2.2f, -2.7f), new Vector3(4.75f, 0f, -3.9f)), ("laundry", "lamp", new Vector3(3.9f, 1.3f, -2.8f), new Vector3(4.8f, 2.4f, -3.3f)),
            ("bath", "south", new Vector3(4.5f, 4.35f, -3.0f), new Vector3(4.2f, 4.05f, -5.4f)), ("bath", "west", new Vector3(5.3f, 4.4f, -3.5f), new Vector3(3.1f, 4.1f, -3.4f)), ("bath", "mirror", new Vector3(4.3f, 4.5f, -3.7f), new Vector3(6.0f, 4.4f, -3.8f)), ("bath", "floor", new Vector3(4.8f, 5.3f, -2.8f), new Vector3(4.5f, 3.05f, -3.8f))
        };
        /// <summary>The same with every wall and floor stripped, to read what is written underneath.</summary>
        static readonly (string room, string name, Vector3 from, Vector3 at)[] Bare =
        {
            ("hall", "race", new Vector3(-5.7f, 1.55f, -0.55f), new Vector3(-6.3f, 1.55f, -2.3f)), ("hall", "marks", new Vector3(-3.75f, 0.6f, -1.0f), new Vector3(-3.75f, 0.45f, -2.3f)), ("hall", "long", new Vector3(-9.3f, 1.7f, -1.3f), new Vector3(-2f, 0.7f, -1.45f)),
            ("dining", "guests", new Vector3(-1.95f, 1.45f, 2.6f), new Vector3(-2.1f, 1.45f, 4.6f)), ("dining", "eaten", new Vector3(1.8f, 1.45f, 2.6f), new Vector3(1.75f, 1.45f, 4.6f)), ("dining", "mice", new Vector3(2.0f, 0.5f, 1.0f), new Vector3(2.05f, 0.35f, -0.2f)), ("dining", "whole", new Vector3(-0.2f, 1.9f, 0.1f), new Vector3(-0.2f, 1.0f, 4.6f)),
            ("kitchen", "recipes", new Vector3(7.8f, 1.5f, 2.0f), new Vector3(7.85f, 1.5f, -0.2f)), ("kitchen", "stash", new Vector3(5.4f, 1.7f, 0.1f), new Vector3(5.6f, 0f, 1.3f)), ("kitchen", "pie", new Vector3(5.2f, 1.4f, 3.2f), new Vector3(3.1f, 1.35f, 3.6f)), ("kitchen", "whole", new Vector3(4.0f, 1.9f, 3.6f), new Vector3(7.6f, 0.9f, -0.2f)),
            ("bedroom", "concert", new Vector3(-7.6f, 4.55f, 2.6f), new Vector3(-5.5f, 4.5f, 2.6f)), ("bedroom", "sheep", new Vector3(-7.7f, 4.6f, 2.6f), new Vector3(-9.95f, 4.5f, 3.3f)), ("bedroom", "clock", new Vector3(-8.2f, 4.6f, 2.2f), new Vector3(-6.95f, 3.05f, 2.4f)), ("bedroom", "whole", new Vector3(-9.3f, 4.95f, 1.5f), new Vector3(-5.6f, 3.9f, 2.7f)),
            ("kids", "family", new Vector3(-3.7f, 4.6f, 2.2f), new Vector3(-1.4f, 4.5f, 2.2f)), ("kids", "vova", new Vector3(-3.6f, 4.6f, 2.6f), new Vector3(-2.2f, 4.6f, 4.7f)), ("kids", "toys", new Vector3(-4.4f, 4.7f, 2.0f), new Vector3(-3.1f, 3.05f, 1.9f)), ("kids", "whole", new Vector3(-5.0f, 4.95f, 1.3f), new Vector3(-1.5f, 3.8f, 2.9f)),
            ("study", "contract", new Vector3(7.7f, 4.6f, 2.3f), new Vector3(5.4f, 4.5f, 2.3f)), ("study", "bill", new Vector3(7.6f, 4.6f, 2.6f), new Vector3(8.9f, 4.6f, 4.7f)), ("study", "clues", new Vector3(8.3f, 4.7f, 1.8f), new Vector3(7.4f, 3.05f, 2.0f)), ("study", "whole", new Vector3(9.1f, 4.95f, 1.2f), new Vector3(5.5f, 3.8f, 2.8f)),
            ("laundry", "missing", new Vector3(5.3f, 1.5f, -3.0f), new Vector3(5.3f, 1.5f, -5.4f)), ("laundry", "rules", new Vector3(5.6f, 1.5f, -3.5f), new Vector3(3.1f, 1.5f, -3.6f)), ("laundry", "socks", new Vector3(4.8f, 1.9f, -2.7f), new Vector3(4.8f, 0f, -3.8f)), ("laundry", "whole", new Vector3(4.6f, 1.9f, -2.2f), new Vector3(4.8f, 0.3f, -4.6f)),
            ("bath", "fish", new Vector3(5.6f, 4.6f, -3.6f), new Vector3(3.1f, 4.6f, -3.7f)), ("bath", "who", new Vector3(4.2f, 4.6f, -2.9f), new Vector3(4.2f, 4.6f, -5.4f)), ("bath", "duck", new Vector3(5.4f, 4.7f, -3.6f), new Vector3(4.7f, 3.05f, -3.8f)), ("bath", "whole", new Vector3(4.4f, 4.95f, -2.5f), new Vector3(4.4f, 3.2f, -4.4f))
        };

        /// <summary>One room in every state: stills, heroes with masks, split screen while clawing. Under a minute, for quick loops.</summary>
        static IEnumerator LivingRun(string room)
        {
            var a = new Pad(); var b = new Pad(); yield return Begin(a, b, true); var r = CatsRound.Instance; Set("fresh"); yield return null; yield return null; var v = Views.First(x => x.name == room); var s = Find(v.id); var cam = Still(); string own = tag;
            var takes = File.Exists(Dir + "variant.txt") ? File.ReadAllLines(Dir + "variant.txt").Select(x => x.Trim()).Where(x => x.Length > 0).DefaultIfEmpty("").ToArray() : new[] { "" };
            var flat = Ids.Select(c => { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }).ToArray();
            cam.transform.position = v.from; cam.transform.LookAt(v.at); Object.DestroyImmediate(Grab(cam, 64, 36));         // the first frame after a shader change is not to be trusted
            foreach (var take in takes)
            {
            int eq = take.IndexOf('='); tag = eq > 0 ? take.Substring(0, eq) : own; Set("fresh"); yield return null; undo?.Invoke(); undo = Variant(eq > 0 ? take.Substring(eq + 1) : take);
            foreach (var state in States)
            {
                Set(state); Park(); MatchStateController.Instance.DebugSetTimeRemaining(50f); yield return W(state == "wrecked" ? 5f : 1.1f); if (room != "living") { HouseLamps.Focus = new Vector3(v.id == RoomId.Hallway ? -3.4f : v.at.x, ApartmentRoom.Get(v.id).transform.position.y, v.at.z); yield return null; yield return null; }
                cam.transform.position = v.from; cam.transform.LookAt(v.at); Save(Grab(cam, 1280, 720), "room_" + room + "_" + state + ".jpg");
                foreach (var c in Close) if (c.room == room && (state == "raw" || state == "wrecked" || state == "fresh")) { HouseLamps.Focus = new Vector3(c.at.x, ApartmentRoom.Get(v.id).transform.position.y, c.at.z); yield return null; yield return null; cam.transform.position = c.from; cam.transform.LookAt(c.at); Save(Grab(cam, 1280, 720), "close_" + room + "_" + c.name + "_" + state + ".jpg"); }
                HouseLamps.Focus = null;
                var face = Quaternion.LookRotation(-s.n); r.cats[0].Teleport(s.wall + Vector3.up * 0.03f, face); r.cats[1].Teleport(s.floor + Vector3.up * 0.03f, face); r.painter.body.Teleport(s.man, Quaternion.LookRotation(s.n)); r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return null; yield return null; r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return null;
                for (int i = 0; i < 2; i++) { var c = r.cats[i].cam.cam; string n = "hero_" + room + "_" + state + "_" + i; Save(Grab(c, 640, 720), n + ".jpg"); Save(Mask(c, 640, 720, flat), n + "_mask.png", true); }
                if (state == "wrecked") log.AppendLine("  cost " + tag + ": " + Cost(r.cats[0].cam.cam).ToString("0.00") + " / " + Cost(r.cats[1].cam.cam).ToString("0.00") + " ms, half a screen, players 1 / 2");
                if (state == "fresh") { a.Next.pawHeld = true; yield return W(1.6f); }
                CatsLab.Shot("style_tmp", 1920, 1080); File.Copy("Temp/Cats/style_tmp.jpg", Dir + tag + "_play_" + room + "_" + state + ".jpg", true); a.Next = default; yield return null;
            }
            }
            if (Bare.Any(x => x.room == room))
            {
                Set("fresh"); Park(); foreach (var z in RenovationZone.All) for (int i = 0; i < 40; i++) z.ApplySabotage(0.05f, PestKind.Cat); yield return W(6f);
                foreach (var (_, n, from, at) in Bare.Where(x => x.room == room))
                { HouseLamps.Focus = new Vector3(at.x, ApartmentRoom.Get(v.id).transform.position.y, at.z); yield return null; yield return null; cam.transform.position = from; cam.transform.LookAt(at); Save(Grab(cam, 1280, 720), "bare_" + room + "_" + n + ".jpg"); }
                HouseLamps.Focus = null;
            }
            tag = own; foreach (var m in flat) Object.DestroyImmediate(m);
        }

        /// <summary>Covers and curtains: cats dropped on the seats (do they stand on the cloth?), light and dark, and the hem of a curtain over four seconds.</summary>
        static IEnumerator SofaRun()
        {
            var a = new Pad(); var b = new Pad(); yield return Begin(a, b); var r = CatsRound.Instance; var cam = Still(); cam.fieldOfView = 52f; Object.DestroyImmediate(Grab(cam, 64, 36));
            foreach (var state in new[] { "fresh", "dark" })
            {
                Set(state); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); r.cats[0].Teleport(new Vector3(-7.0f, 0.75f, 3.70f), Quaternion.Euler(0f, 180f, 0f)); r.cats[1].Teleport(new Vector3(-4.85f, 0.75f, 3.15f), Quaternion.Euler(0f, 245f, 0f)); yield return W(1.6f);
                for (int i = 0; i < 2; i++) log.AppendLine(state + " cat " + i + " stands at " + r.cats[i].transform.position.ToString("F2") + " grounded " + r.cats[i].Grounded);
                cam.transform.position = new Vector3(-7.1f, 1.45f, 0.55f); cam.transform.LookAt(new Vector3(-6.55f, 0.62f, 3.9f)); Save(Grab(cam, 1280, 720), "sofa_" + state + ".jpg");
                cam.transform.position = new Vector3(-6.7f, 1.15f, 1.75f); cam.transform.LookAt(new Vector3(-4.75f, 0.55f, 3.3f)); Save(Grab(cam, 1280, 720), "chair_" + state + ".jpg");
                Park(); yield return null; yield return null; Save(Grab(cam, 1280, 720), "ghost_" + state + ".jpg");
            }
            Set("fresh"); r.cats[0].Teleport(new Vector3(-9f, 0.03f, -1.3f), Quaternion.identity); cam.transform.position = new Vector3(-7f, 1.6f, 2.2f); cam.transform.LookAt(new Vector3(-7f, 1.55f, 4.6f)); cam.fieldOfView = 62f; for (int i = 0; i < 6; i++) { yield return W(0.7f); Save(Grab(cam, 640, 480), "curtain_" + i + ".jpg"); }
        }

        /// <summary>The moth, the jolt of a big rip and the stutter after a blackout, as one player sees them.</summary>
        static IEnumerator LampRun()
        {
            var a = new Pad(); var b = new Pad(); yield return Begin(a, b); var r = CatsRound.Instance; Set("fresh"); yield return W(3f); var s = Find(RoomId.Living); var life = GameObject.Find("WorkLamp_Living").GetComponent<LampLife>();
            r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); r.cats[1].Teleport(new Vector3(-5.6f, 0.03f, 1.2f), Quaternion.Euler(0f, -80f, 0f)); r.cats[0].Teleport(s.wall + s.n * 0.9f + Vector3.up * 0.03f, Quaternion.LookRotation(-s.n)); r.cats[0].cam.Snap(); r.cats[1].cam.Snap(); yield return W(0.5f);
            typeof(LampLife).GetField("next", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(life, Time.time);
            for (int i = 0; i < 8; i++) { yield return W(0.6f); Save(Grab(r.cats[1].cam.cam, 640, 720), "lamp_moth_" + i + ".jpg"); }
            r.cats[0].Teleport(s.wall + Vector3.up * 0.03f, Quaternion.LookRotation(-s.n)); r.cats[0].cam.Snap(); yield return null; a.Next.pawHeld = true; var beam = life.beam.transform; float most = 0f; var rest = beam.localRotation; for (int i = 0; i < 240; i++) { yield return null; most = Mathf.Max(most, Quaternion.Angle(rest, beam.localRotation)); } a.Next = default; log.AppendLine("lamp swings up to " + most.ToString("0.0") + " degrees while a cat strips the wall for 8 s");
            ApartmentLightingController.Instance.StartBlackout(30f); yield return W(0.5f); ApartmentLightingController.Instance.EndBlackout(false); var line = new StringBuilder("lamp after a blackout:"); for (int i = 0; i < 28; i++) { yield return null; if (i % 2 == 0) line.Append(" " + life.beam.intensity.ToString("0")); } log.AppendLine(line.ToString());
        }

        /// <summary>Consecutive frames of a cat running through the hall and the living room, to catch shimmer and shadow crawl.</summary>
        static IEnumerator MotionRun()
        {
            var a = new Pad(); var b = new Pad(); yield return Begin(a, b); var r = CatsRound.Instance; Set("wrecked"); yield return W(1f);
            r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); r.cats[1].Teleport(new Vector3(-9f, 0.03f, -1.3f), Quaternion.identity); r.cats[0].Teleport(new Vector3(-1f, 0.03f, -1.35f), Quaternion.Euler(0f, -90f, 0f)); r.cats[0].cam.Snap(); yield return null; a.Next.move = Vector2.up; yield return W(0.4f);
            for (int i = 0; i < 12; i++) { yield return null; Save(Grab(r.cats[0].cam.cam, 640, 720), "motion_" + i.ToString("00") + ".jpg"); }
        }

        // ------------------------------------------------------------------ quick look tests, runtime only
        static System.Action Variant(string names)
        {
            var back = new List<System.Action>();
            foreach (var n in names.Split('+').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                log.AppendLine("variant " + n);
                if (n == "nossao")
                {
                    var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); var f = data.rendererFeatures[0]; bool was = f.isActive; f.SetActive(false); back.Add(() => f.SetActive(was));
                }
                else if (n == "msaa2" || n == "msaa4" || n == "smaa" || n == "noaa")
                {
                    var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); int was = rp.msaaSampleCount; if (n[0] == 'm') { rp.msaaSampleCount = n == "msaa2" ? 2 : 4; back.Add(() => { rp.msaaSampleCount = was; EditorUtility.ClearDirty(rp); }); }
                    foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.GetUniversalAdditionalCameraData().antialiasing = n == "smaa" ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
                }
                else if (n == "nocovers") foreach (var x in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) { if (x.name.StartsWith("Cover_")) x.gameObject.SetActive(false); }
                else if (n == "nocurtains") foreach (var x in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (x.name == "Kit_Curtain_Open") x.enabled = false; }
                else if (n == "nosunshadow") { var l = GameObject.Find("Sun").GetComponent<Light>(); l.shadows = LightShadows.None; }
                else if (n == "nolamps") foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (l.type == LightType.Point) l.enabled = false; }
                else if (n == "darkwall") foreach (var m in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Select(x => x.sharedMaterial).Where(m => m != null && m.name == "Wreck" && m.GetFloat("_IsFloor") < 0.5f).Distinct()) m.SetColor("_HouseTint", m.GetColor("_HouseTint") * 0.5f);
                else log.AppendLine("!! unknown variant " + n);
            }
            return () => { foreach (var x in back) x(); };
        }
    }
}
