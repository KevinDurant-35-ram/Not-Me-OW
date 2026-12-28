using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Same-camera frames for the polish pass (Docs/Polish_Decisions.md): every work wall raw / fresh / wrecked, and what each player sees while clawing.
    /// The cat is driven through ICatInput, the same path as a pad. Output: Temp/Polish/&lt;tag&gt;_*.jpg and &lt;tag&gt;_log.txt. The tag is read from Temp/Polish/tag.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class CatsPolishLab
    {
        const string Job = "60sOfFun.PolishLab", Dir = "Temp/Polish/";
        static readonly StringBuilder log = new StringBuilder();
        static int errors; static string tag = "x";

        static CatsPolishLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Polish - Rooms", priority = 140)] public static void Rooms() => Launch("rooms");
        /// <summary>Sprite settings of the HUD pieces (Tools/Textures/polish_ui.py).</summary>
        [MenuItem("Tools/60s of Fun/Cats/Polish - Import UI", priority = 142)]
        public static void ImportUi()
        {
            foreach (var f in Directory.GetFiles("Assets/Resources/CatsUi", "*.png"))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); string n = Path.GetFileNameWithoutExtension(f);
                t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.mipmapEnabled = false; t.textureCompression = TextureImporterCompression.Uncompressed;
                bool tiled = n == "ui_paper" || n == "ui_raw"; t.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                t.spriteBorder = n == "ui_scrap" ? new Vector4(26, 26, 26, 26) : n == "ui_glow" ? new Vector4(40, 40, 40, 40) : n == "ui_key" ? new Vector4(18, 20, 18, 18) : Vector4.zero;
                var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
                t.SaveAndReimport();
            }
        }

        [MenuItem("Tools/60s of Fun/Cats/Polish - Claw View", priority = 141)] public static void Claws() => Launch("claws");

        [MenuItem("Tools/60s of Fun/Cats/Polish - Story", priority = 141)] public static void Story() => Launch("story");

        [MenuItem("Tools/60s of Fun/Cats/Polish - Whole Room", priority = 141)] public static void Sides() => Launch("sides");

        [MenuItem("Tools/60s of Fun/Cats/Polish - Screens and Frame Time", priority = 141)] public static void Screens() => Launch("screens");
        [MenuItem("Tools/60s of Fun/Cats/Polish - Menu", priority = 141)]
        public static void Menu()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty) { Debug.LogWarning("[Polish] stop Play Mode and save first"); return; }
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsMenuScenePath); Launch("menu");
        }

        [MenuItem("Tools/60s of Fun/Cats/Polish - Cat Feel", priority = 141)] public static void Feel() => Launch("feel");

        [MenuItem("Tools/60s of Fun/Cats/Polish - Guide", priority = 141)] public static void Guide() => Launch("guide");
        [MenuItem("Tools/60s of Fun/Cats/Polish - Scare and Pause", priority = 141)] public static void Scare() => Launch("scare");

        static void Launch(string job)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Polish] stop Play Mode first"); return; }
            string scene = job == "menu" ? SixtySecondsPrototypeBuilder.CatsMenuScenePath : SixtySecondsPrototypeBuilder.CatsAtticScenePath;
            if (EditorSceneManager.GetActiveScene().path != scene) { Debug.LogWarning("[Polish] open " + scene + " first"); return; }
            Directory.CreateDirectory(Dir); if (File.Exists(Dir + "done.txt")) File.Delete(Dir + "done.txt");
            SessionState.SetString(Job, job);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            string job = SessionState.GetString(Job, "");
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Job + ".back", false)) { SessionState.SetBool(Job + ".back", false); EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsAtticScenePath); }
            if (s != PlayModeStateChange.EnteredPlayMode || job == "") return;
            if (job == "menu") SessionState.SetBool(Job + ".back", true);
            SessionState.SetString(Job, "");
            tag = File.Exists(Dir + "tag.txt") ? File.ReadAllText(Dir + "tag.txt").Trim() : "x";
            log.Clear(); errors = 0; Application.logMessageReceived += OnLog;
            if (job != "menu") CatsRound.Instance.Headless = true; AudioListener.volume = 0f; CatCamera.WallAssist = !tag.StartsWith("old");
            PlayModeRunner.Run(job == "rooms" ? RoomRun() : job == "feel" ? FeelRun() : job == "guide" ? GuideRun() : job == "scare" ? ScareRun() : job == "menu" ? MenuRun() : job == "screens" ? ScreenRun() : job == "sides" ? SideRun() : job == "story" ? StoryRun() : ClawRun(), () =>
            {
                Application.logMessageReceived -= OnLog;
                File.WriteAllText(Dir + tag + "_" + job + "_log.txt", log.ToString()); File.WriteAllText(Dir + "done.txt", job + " errors=" + errors);
                Time.timeScale = 1f; CatCamera.WallAssist = true; EditorApplication.ExitPlaymode();
            }, job == "feel" ? 1f / 60f : 1f / 30f);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 20) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static void Snap(string file) { CatsLab.Shot("polish_tmp", 1280, 720); File.Copy("Temp/Cats/polish_tmp.jpg", Dir + tag + "_" + file + ".jpg", true); }

        class Pad : ICatInput
        {
            public CatCommands Next;
            public string DeviceName => "Геймпад"; public bool Connected => true; public bool HasLook => true;
            public string Key(CatAction a) => a == CatAction.Paw ? "X" : a == CatAction.Jump ? "A" : a == CatAction.Meow ? "B" : a == CatAction.Innocent ? "LT" : "A";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }

        static IEnumerable<RenovationZone> Walls => RenovationZone.All.Where(z => !z.IsFloor).OrderBy(z => z.zoneId).ToList();
        static int Solid => SfLayers.WorldMask & ~(1 << SfLayers.Pest);

        /// <summary>Room stills: one fixed camera per room, chosen by hand, looking at the work wall and the work floor.</summary>
        static readonly (string name, Vector3 from, Vector3 at)[] Views =
        {
            ("living", new Vector3(-4.3f, 1.75f, 0.35f), new Vector3(-9.6f, 0.75f, 2.6f)), ("dining", new Vector3(-2.9f, 1.9f, 0.4f), new Vector3(0.9f, 0.9f, 4.6f)),
            ("kitchen", new Vector3(4.0f, 1.9f, 3.4f), new Vector3(7.9f, 0.7f, -0.2f)), ("bedroom", new Vector3(-9.3f, 4.95f, 1.5f), new Vector3(-5.6f, 3.8f, 3.0f)),
            ("kids", new Vector3(-5.0f, 4.95f, 1.3f), new Vector3(-1.5f, 3.8f, 2.9f)), ("study", new Vector3(9.1f, 4.95f, 1.2f), new Vector3(5.5f, 3.8f, 2.8f)),
            ("hall", new Vector3(0.4f, 1.7f, -1.3f), new Vector3(-6f, 0.4f, -1.4f)), ("laundry", new Vector3(4.6f, 1.9f, -2.2f), new Vector3(4.8f, 0.3f, -4.6f)), ("bath", new Vector3(4.4f, 4.95f, -2.5f), new Vector3(4.4f, 3.2f, -4.4f))
        };

        static IEnumerator RoomRun()
        {
            var r = CatsRound.Instance; yield return W(0.4f);
            r.Join(new Pad()); r.Join(new Pad()); r.Begin(); yield return null; yield return null;
            r.painter.Script(true); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            r.cats[0].Teleport(new Vector3(-9.4f, 0.02f, -1f), Quaternion.identity); r.cats[1].Teleport(new Vector3(-9f, 0.02f, -1f), Quaternion.identity);
            var cam = new GameObject("StillCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 68f; cam.nearClipPlane = 0.05f;
            foreach (var state in new[] { "raw", "fresh", "wrecked" })
            {
                foreach (var z in RenovationZone.All)
                {
                    z.startsClean = false; z.ResetForRound(true);
                    if (state != "raw") z.DebugCompleteAll();
                    if (state == "wrecked") for (int i = 0; i < 9; i++) z.ApplySabotage(0.05f, PestKind.Cat);
                }
                yield return W(1.2f);
                foreach (var v in Views)
                {
                    cam.transform.position = v.from; cam.transform.LookAt(v.at);
                    var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                    var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = old;
                    File.WriteAllBytes(Dir + tag + "_room_" + v.name + "_" + state + ".jpg", t.EncodeToJPG(90)); Object.DestroyImmediate(t); RenderTexture.ReleaseTemporary(rt);
                }
            }
        }

        /// <summary>
        /// Film strips of what a paw does, and numbers behind the feeling: frames from the button to the first change on the wall, the size of every rip, how far body and camera move.
        /// </summary>
        static IEnumerator FeelRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; yield return W(0.3f); var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            r.painter.Script(true); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true);
            var film = new GameObject("FilmCam").AddComponent<Camera>(); film.enabled = false; film.fieldOfView = 40f; film.nearClipPlane = 0.05f;
            const int S = 250; var tiles = new List<Texture2D>(); PlayerCat who = r.cats[0]; Vector3 from = Vector3.zero, look = Vector3.zero; bool follow = false, pov = false; Vector3 off = Vector3.zero;
            Texture2D Tile()
            {
                if (pov) { var pc = who.cam.cam; film.transform.SetPositionAndRotation(pc.transform.position, pc.transform.rotation); film.fieldOfView = pc.fieldOfView; }
                else if (follow) { film.fieldOfView = 40f; film.transform.position = who.transform.position + off; film.transform.LookAt(who.transform.position + Vector3.up * 0.4f); } else { film.fieldOfView = 40f; film.transform.position = from; film.transform.LookAt(look); }
                var rt = RenderTexture.GetTemporary(S, S, 24, RenderTextureFormat.ARGB32); film.targetTexture = rt; film.Render(); film.targetTexture = null; var old = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(S, S, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, S, S), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); return t;
            }
            void Save(string n)
            {
                const int C = 8; int rows = (tiles.Count + C - 1) / C; var t = new Texture2D(S * C, S * rows, TextureFormat.RGB24, false);
                for (int i = 0; i < tiles.Count; i++) { t.SetPixels(i % C * S, (rows - 1 - i / C) * S, S, S, tiles[i].GetPixels()); Object.DestroyImmediate(tiles[i]); }
                File.WriteAllBytes(Dir + tag + "_feel_" + n + ".jpg", t.EncodeToJPG(88)); Object.DestroyImmediate(t); tiles.Clear();
            }
            var hips = r.cats.Select(c => SfUtil.FindDeep(c.transform, "Hips")).ToArray();
            for (int slot = 0; slot < 2; slot++)
            {
                who = r.cats[slot]; pov = slot == 1; foreach (var z in RenovationZone.All) { z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); var pad = slot == 0 ? a : b; r.cats[1 - slot].Teleport(new Vector3(-8.8f, 0.03f, -1.3f), Quaternion.identity); ms.DebugSetTimeRemaining(55f);
                who.Teleport(new Vector3(-9.62f, 0.03f, 1.9f), Quaternion.Euler(0f, -90f, 0f)); who.cam.Snap(); pad.Next = default; yield return W(0.4f);
                from = new Vector3(-8.35f, 0.95f, 0.9f); look = new Vector3(-9.95f, 0.62f, 1.95f); follow = false;
                var log1 = new List<string>(); int frame = 0; int firstTear = -1, firstBody = -1; Vector3 hip0 = hips[slot].position; Quaternion cam0 = who.cam.transform.rotation; float bodyMax = 0f, camMax = 0f; var quiet = hips[slot].position;
                void Note(PlayerCat c, Vector3 at, float share, RipSize size) { if (firstTear < 0) firstTear = frame; log1.Add((frame / 60f).ToString("0.00") + size.ToString()[0]); }
                float torn0 = RenovationZone.All.Sum(z => z.Damage * z.weight), t0 = Time.time; Wreckage.Ripped += Note; pad.Next.pawHeld = pad.Next.pawPressed = true;
                for (; frame < 300; frame++)
                {
                    yield return null; pad.Next.pawPressed = false; float moved = (hips[slot].position - hip0).magnitude; if (firstBody < 0 && moved > 0.02f) firstBody = frame; bodyMax = Mathf.Max(bodyMax, moved); camMax = Mathf.Max(camMax, Quaternion.Angle(cam0, who.cam.transform.rotation));
                    if (frame < 96 ? frame % 4 == 0 : frame % 12 == 0) tiles.Add(Tile());
                }
                Wreckage.Ripped -= Note; pad.Next = default; log.AppendLine("damage " + ((RenovationZone.All.Sum(z => z.Damage * z.weight) - torn0) / (Time.time - t0)).ToString("0.000") + " m2 per second, by the config " + (CatsConfig.I.standingScratchSpeed * CatsConfig.I.clawSwath * CatsConfig.I.wallScratchMultiplier).ToString("0.000")); Save("stand_" + slot); pov = false;
                log.AppendLine(who.displayName + ": button to body " + firstBody + " frames, to first tear " + firstTear + " frames; rips at " + string.Join(" ", log1) + "; body moves " + bodyMax.ToString("0.000") + " m, camera " + camMax.ToString("0.0") + " deg");
                Snap("feel_split_" + slot); yield return W(0.3f);
            }
            // along the wall
            who = r.cats[0]; r.cats[1].Teleport(new Vector3(-8.8f, 0.03f, -1.3f), Quaternion.identity); foreach (var z in RenovationZone.All) { z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(55f);
            who.Teleport(new Vector3(-4.3f, 0.03f, -0.62f), Quaternion.Euler(0f, 90f, 0f)); who.cam.Snap(); follow = true; off = new Vector3(0.5f, 0.75f, -1.75f); a.Next = default; a.Next.move = Vector2.up; a.Next.pawHeld = true; yield return W(0.15f);
            for (int i = 0; i < 64; i++) { yield return null; if (i % 4 == 0) tiles.Add(Tile()); if (i == 40) Snap("feel_run"); } Save("run"); a.Next = default; yield return W(0.2f);
            // jump and land, standing and running
            who.Teleport(new Vector3(-6.2f, 0.03f, 1.2f), Quaternion.Euler(0f, 0f, 0f)); who.cam.Snap(); off = new Vector3(1.9f, 0.5f, 0.3f); yield return W(0.3f); a.Next.jump = true; float top = 1f, low = 1f;
            var rootT = hips[0].parent; for (int i = 0; i < 64; i++) { yield return null; float s = rootT.localScale.y; top = Mathf.Max(top, s); low = Mathf.Min(low, s); if (i % 4 == 0) tiles.Add(Tile()); } Save("jump"); log.AppendLine("jump: body stretch " + top.ToString("0.00") + ", squash " + low.ToString("0.00"));
            // a strike: the fridge door
            var toy = CatToy.All.OfType<ToyDoor>().First(t => t.GetComponent<RetroFridge>() != null); Vector3 p = toy.Point + toy.transform.forward * 0.75f; p.y = 0.03f; who.Teleport(p, Quaternion.LookRotation(-toy.transform.forward)); who.cam.Snap(); off = toy.transform.right * 1.5f + toy.transform.forward * 0.9f + Vector3.up * 0.7f; yield return W(0.3f);
            a.Next.pawPressed = true; for (int i = 0; i < 48; i++) { yield return null; if (i % 3 == 0) tiles.Add(Tile()); } Save("strike");
            // digging the floor, and a run through what lies around
            who.Teleport(new Vector3(-6.4f, 0.03f, 1.2f), Quaternion.Euler(0f, -90f, 0f)); who.cam.Snap(); off = new Vector3(0.6f, 0.7f, 1.7f); yield return W(0.2f); a.Next.pawHeld = true; for (int i = 0; i < 64; i++) { yield return null; if (i % 4 == 0) tiles.Add(Tile()); } Save("dig"); a.Next = default;
            log.AppendLine("loose paper " + Wreckage.Instance.GetComponentsInChildren<MeshRenderer>().Count(x => x.name == "Paper"));
        }

        /// <summary>The first-person catch in full and short, the slipper, the dive, the pause pages and the field of view.</summary>
        static IEnumerator ScareRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; yield return W(0.4f); var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1]; foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true);
            for (int take = 0; take < 2; take++)
            {
                ms.DebugSetTimeRemaining(55f); p.ResetForRound(true); A.ResetForRound(true); foreach (var x in SandboxAppliance.All) x.ResetForRound(true); B.Teleport(new Vector3(-6.4f, 0.03f, 1.2f), Quaternion.Euler(0f, -90f, 0f)); B.cam.Snap();
                p.body.Teleport(new Vector3(-8.2f, 0f, 1.9f), Quaternion.Euler(0f, -90f, 0f)); A.Teleport(new Vector3(-9.55f, 0.03f, 1.9f), Quaternion.Euler(0f, -90f, 0f)); A.cam.Snap(); A.GuiltUntil = Time.time + 20f; a.Next = default; a.Next.pawHeld = true;
                for (int i = 0; i < 200 && !A.Held; i++) yield return null; log.AppendLine("take " + take + " held " + A.Held + " state " + p.State); a.Next = default; float t0 = Time.time; int n = 0;
                float[] at = take == 0 ? new[] { 0.2f, 0.75f, 1.02f, 1.12f, 1.5f, 1.95f, 2.45f, 2.92f, 3.3f } : new[] { 0.3f, 0.5f, 1.35f, 1.62f };
                foreach (float x in at) { while (Time.time - t0 < x) yield return null; Snap("scare_" + take + "_" + n++); }
                for (int i = 0; i < 90 && p.State == PainterState.Scold; i++) yield return null; log.AppendLine("scene lasted " + (Time.time - t0).ToString("0.00") + " s, then " + p.State + ", chip hidden " + r.GetComponentInChildren<CatsHud>()?.Halves[0].Cinema); yield return W(0.3f);
            }
            var film = new GameObject("FilmCam").AddComponent<Camera>(); film.enabled = false; film.fieldOfView = 60f; film.nearClipPlane = 0.05f; var shot = new RenderTexture(1280, 720, 24);
            // tricks
            foreach (var kind in new[] { PainterState.Dive, PainterState.Hurl })
            {
                p.ResetForRound(true); A.ResetForRound(true); foreach (var x in SandboxAppliance.All) x.ResetForRound(true); ms.DebugSetTimeRemaining(55f); p.body.Teleport(new Vector3(5.6f, 0f, -1.3f), Quaternion.Euler(0f, -90f, 0f)); float gap = kind == PainterState.Hurl ? 5.6f : 2.2f;
                A.Teleport(new Vector3(5.6f - gap, 0.03f, -1.3f), Quaternion.Euler(0f, -90f, 0f)); A.cam.Snap(); A.GuiltUntil = Time.time + 20f; a.Next = default; bool seen = false; int k = 0; float since = 0f;
                for (int i = 0; i < 260; i++)
                {
                    if (kind == PainterState.Dive || seen) a.Next.move = Vector2.up; yield return null; if (!seen && p.State == kind) { seen = true; since = Time.time; }
                    if (seen && k < 5 && Time.time - since > new[] { 0.15f, 0.4f, 0.6f, 0.85f, 1.15f }[k]) { film.transform.position = p.transform.position + new Vector3(-3.4f, 1.55f, 0.35f); film.transform.LookAt(p.transform.position + new Vector3(-0.6f, 0.5f, 0f)); film.targetTexture = shot; film.Render(); film.targetTexture = null; var old = RenderTexture.active; RenderTexture.active = shot; var pic = new Texture2D(1280, 720, TextureFormat.RGB24, false); pic.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = old; File.WriteAllBytes(Dir + tag + "_trick_" + kind + "_" + k++ + ".jpg", pic.EncodeToJPG(88)); Object.DestroyImmediate(pic); }
                    if (k == 5) break;
                }
                log.AppendLine(kind + " used " + seen + ", cat " + (A.Tumbling ? "tumbles" : A.Held ? "held" : "free") + ", painter " + p.State); a.Next = default; yield return W(0.4f);
            }
            // pause
            p.ResetForRound(true); A.ResetForRound(true); A.Teleport(new Vector3(-7.4f, 0.03f, 1.3f), Quaternion.Euler(0f, -60f, 0f)); A.cam.Snap(); yield return W(0.5f); ms.TogglePause(); for (int i = 0; i < 20; i++) yield return null; Snap("pause_main");
            var menu = SixtyFun.Cats.Menu.CatsPause.Instance; menu.Preview(1); for (int i = 0; i < 12; i++) yield return null; Snap("pause_controls"); float keep = SettingsManager.Instance.catFov; menu.Preview(2);
            foreach (float f in new[] { 50f, 90f }) { SettingsManager.Instance.catFov = f; for (int i = 0; i < 12; i++) yield return null; Snap("pause_fov" + (int)f); }
            SettingsManager.Instance.catFov = keep; menu.Preview(0); yield return null; UnityEngine.EventSystems.ExecuteEvents.Execute(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.submitHandler); yield return null; yield return null; yield return null; log.AppendLine("resumed " + !r.Paused + ", time scale " + Time.timeScale);
        }

        /// <summary>What a newcomer sees: the first steps of the lesson, then a real shift where one cat stands still.</summary>
        static IEnumerator GuideRun()
        {
            var r = CatsRound.Instance; yield return W(0.4f); bool seen = SixtyFun.Cats.Coach.CatsLesson.Seen; var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Headless = false; r.Begin(true);
            var cat = r.cats[0]; string Now() => SixtyFun.Cats.Coach.CatsLesson.Current; for (int i = 0; i < 90 && Now() != "run"; i++) yield return null;
            yield return W(0.9f); Snap("guide_1_run"); log.AppendLine("step " + Now());
            foreach (var c in r.cats) { var z = SixtyFun.Cats.Coach.CatsLesson.Wall(c); Vector3 w = SixtyFun.Cats.Coach.CatsCoach.WallPoint(c, z) + z.Normal * 1.9f + Vector3.Cross(Vector3.up, z.Normal) * (c.slot * 0.8f - 0.4f); w.y = c.transform.position.y; c.Teleport(w, Quaternion.LookRotation(-z.Normal)); c.cam.Snap(); }
            yield return W(0.6f); Snap("guide_2_near");
            foreach (var c in r.cats) { var z = SixtyFun.Cats.Coach.CatsLesson.Wall(c); c.Teleport(c.transform.position - z.Normal * 1.5f, c.transform.rotation); }
            for (int i = 0; i < 90 && Now() != "tear"; i++) yield return null; yield return W(0.5f); Snap("guide_3_tear"); a.Next.pawHeld = b.Next.pawHeld = true; yield return W(1.5f); Snap("guide_4_tearing");
            float t0 = Time.time; for (int i = 0; i < 600 && Now() == "tear"; i++) yield return null; log.AppendLine("tear step " + (Time.time - t0 + 1.5f).ToString("0.0") + " s"); a.Next = b.Next = default;
            yield return W(1.6f); Snap("guide_5_goal"); for (int i = 0; i < 400 && Now() != "bluff"; i++) yield return null; a.Next.innocent = b.Next.innocent = true; for (int i = 0; i < 1400 && Now() != "trap"; i++) yield return null; a.Next = b.Next = default;
            yield return W(1.2f); Snap("guide_6_trap"); log.AppendLine("step " + Now());
            r.ToJoin(); r.Headless = true; yield return W(0.3f); a = new Pad(); b = new Pad(); r.Join(a); r.Join(b); r.Begin(); r.Headless = false; for (int i = 0; i < 300 && r.Phase != CatsPhase.Playing; i++) yield return null;
            yield return W(2.6f); Snap("guide_7_shift"); r.cats[0].cam.transform.Rotate(0f, 0f, 0f); r.Headless = true; SixtyFun.Cats.Coach.CatsCoach.Forget(); SixtyFun.Cats.Coach.CatsLesson.Seen = seen;
        }

        static IEnumerator MenuRun()
        {
            var menu = Object.FindAnyObjectByType<SixtyFun.Cats.Menu.CatsMenu>(); yield return W(1.6f); Snap("menu_main");
            var enter = typeof(SixtyFun.Cats.Menu.CatsMenu).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var p in new[] { SixtyFun.Cats.Menu.CatsMenu.Page.HowTo, SixtyFun.Cats.Menu.CatsMenu.Page.Settings, SixtyFun.Cats.Menu.CatsMenu.Page.Quit }) { enter.Invoke(menu, new object[] { p }); yield return W(0.5f); Snap("menu_" + p); }
        }

        /// <summary>Join, pause, both verdicts, results; then what one frame of a player costs with the tearable rooms and with the plain walls from before.</summary>
        static IEnumerator ScreenRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; yield return W(0.5f); var a = new Pad(); var b = new Pad(); r.Join(a); yield return W(0.3f); Snap("screen_join");
            r.Join(b); r.Begin(); yield return null; yield return null; r.painter.Script(true);
            var cams = r.cameras.Select(c => c.GetComponent<Camera>()).ToArray(); var spots = new[] { (new Vector3(-7.4f, 0.03f, 1.3f), -90f), (new Vector3(0.5f, 0.03f, 1f), 0f), (new Vector3(-3f, 0.03f, -1.3f), -90f), (new Vector3(5.6f, 0.03f, 1.6f), 135f) };
            foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); z.ApplySabotage(0.3f, PestKind.Cat); } yield return W(1f);
            var skins = GameObject.Find("Apartment").transform.Find("Skins").GetComponentsInChildren<MeshRenderer>(); var now = skins.ToDictionary(x => x, x => x.sharedMaterial);
            var plain = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials/RetroFlatA" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).Where(m => m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null).GroupBy(m => m.GetTexture("_BaseMap")).ToDictionary(g => g.Key, g => g.First());
            var rt = new RenderTexture(960, 1080, 24); var one = new Texture2D(1, 1); var cost = new float[2];
            for (int round = 0; round < 4; round++)
            {
                bool old = round % 2 == 1; foreach (var s in skins) { var m = now[s]; if (m != null && m.name == "Wreck" && plain.TryGetValue(m.GetTexture("_CleanTex"), out var q)) s.sharedMaterial = old ? q : m; }
                foreach (var (at, yaw) in spots)
                {
                    r.cats[0].Teleport(at, Quaternion.Euler(0f, yaw, 0f)); r.cats[0].cam.Snap(); yield return null; yield return null; var cam = cams[0]; var part = cam.rect; cam.rect = new Rect(0f, 0f, 1f, 1f); cam.targetTexture = rt;      // the split-screen rect would draw a quarter
                    for (int w = 0; w < 5; w++) cam.Render();
                    var t = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) cam.Render(); RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); cost[old ? 1 : 0] += (float)t.Elapsed.TotalMilliseconds / 40f / spots.Length / 2f; RenderTexture.active = null; cam.targetTexture = null; cam.rect = part;
                }
            }
            foreach (var s in skins) s.sharedMaterial = now[s];
            log.AppendLine("one half of the screen, 960x1080: tearable rooms " + cost[0].ToString("0.00") + " ms, plain walls " + cost[1].ToString("0.00") + " ms");
            ms.TogglePause(); yield return null; yield return null; Snap("screen_pause"); ms.TogglePause(); yield return null;
            r.painter.Script(false);
            foreach (bool win in new[] { true, false })
            {
                if (!win) { r.Begin(); yield return null; yield return null; foreach (var z in RenovationZone.All) z.DebugCompleteAll(); }
                r.Pranks.On(r.Pranks.items[0].feat, 99f); foreach (var z in RenovationZone.All) if (win) z.ApplySabotage(0.4f, PestKind.Cat);
                ms.DebugSetTimeRemaining(0.3f); float g = 0f; bool shot = false; while (r.Phase != CatsPhase.Results && g < 25f) { g += 0.033f; if (!shot && r.Phase == CatsPhase.Finale && r.finale.Verdict && r.PhaseTime > 1f) { shot = true; yield return W(0.4f); Snap("screen_stamp_" + (win ? "win" : "lose")); } yield return null; }
                yield return W(0.5f); if (win) Snap("screen_results"); log.AppendLine("cats won " + r.CatsWon + ", phase " + r.Phase);
            }
            // a new shift must start whole
            r.Begin(); yield return null; yield return null; yield return null; int torn = 0, flaps = 0; foreach (var z in RenovationZone.All) { var f = Wreckage.Focus(z); torn += f.count; flaps += f.flaps.Count; }
            log.AppendLine("after restart: torn cells " + torn + ", hanging strips " + flaps + ", loose paper " + Wreckage.Instance.GetComponentsInChildren<MeshRenderer>().Count(x => x.name == "Paper"));
        }

        /// <summary>Every room: claws on each wall that has a free spot and on the far corner of the floor; then the painter must walk to a side wall and mend it.</summary>
        static IEnumerator SideRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; yield return W(0.3f);
            var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null; p.Script(true); p.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true);
            var rooms = Object.FindObjectsByType<ApartmentRoom>(FindObjectsSortMode.None).OrderBy(x => x.id).ToList(); int ok = 0, tried = 0; var A = r.cats[0]; var done = new HashSet<Panel>();
            foreach (var room in rooms)
            {
                float y = room.transform.position.y; var found = new List<string>();
                for (float x = -room.size.x * 0.5f + 0.35f; x < room.size.x * 0.5f - 0.3f; x += 0.35f)
                    for (float z = -room.size.z * 0.5f + 0.35f; z < room.size.z * 0.5f - 0.3f; z += 0.35f)
                    {
                        Vector3 at = new Vector3(room.transform.position.x + x, y, room.transform.position.z + z);
                        if (Physics.CheckCapsule(at + Vector3.up * 0.2f, at + Vector3.up * 0.3f, 0.17f, Solid, QueryTriggerInteraction.Ignore)) continue;
                        var w = Wreckage.Wall(at + Vector3.up * 0.28f, 0.5f) ?? Wreckage.Floor(at); if (w == null || !done.Add(w)) continue;
                        ms.DebugSetTimeRemaining(55f); A.Teleport(at + Vector3.up * 0.03f, w.floor ? Quaternion.identity : Quaternion.LookRotation(-w.n)); A.cam.Snap(); a.Next = default; yield return null; yield return null;
                        var got = 0f; void Sum(PlayerCat c, Vector3 q, float s, RipSize v) => got += s; Wreckage.Ripped += Sum; float before = ms.GlobalProgress; int torn = w.count; a.Next.pawHeld = true; yield return W(0.9f); tried++; Wreckage.Ripped -= Sum;
                        bool hit = got > 0f && ms.GlobalProgress < before; if (hit) ok++;
                        string n = w.floor ? "floor" : "wall " + w.n.ToString("F0") + (w.main ? " main" : ""); found.Add(n + (hit ? "" : " FAIL offer " + A.Paw.Current + " tore " + (w.count - torn)) + " " + ((w.count - torn) * 0.04f).ToString("0.0") + "m2/-" + ((before - ms.GlobalProgress) * 100f).ToString("0.0") + "%");
                        if (!w.floor && !w.main && found.Count < 2 && room.id == RoomId.Hallway) Snap("side_" + room.id + found.Count);
                        a.Next = default; yield return null;
                    }
                log.AppendLine(room.id + ": " + (found.Count == 0 ? "-" : string.Join("; ", found)));
            }
            log.AppendLine("faces that tear and move the bar: " + ok + " of " + tried);
            // the painter: only the hall-side wall of the living room is torn
            foreach (var z in RenovationZone.All) { z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(55f);
            var living = Walls.First(z => z.zoneId == "Living_W"); Vector3 spot = new Vector3(-5.5f, 0.03f, 0.05f); A.Teleport(spot, Quaternion.LookRotation(Vector3.back)); a.Next.pawHeld = true; yield return W(1.5f); a.Next = default;
            A.Teleport(new Vector3(-9f, 3.1f, -1.2f), Quaternion.identity); var face = Wreckage.Focus(living); log.AppendLine("torn face " + face.n.ToString("F0") + " cells " + face.count + " zone clean " + (living.Clean * 100f).ToString("0") + "%");
            p.Script(false); p.ResetForRound(true); p.body.Teleport(new Vector3(-6.6f, 0f, 1.6f), Quaternion.identity); int g = 0; for (; g < 240 && !p.work.Working; g++) yield return null;
            var m = face.On(p.transform.position); log.AppendLine("painter at " + p.transform.position.ToString("F1") + ", " + Vector3.Dot(p.transform.position - face.origin, face.n).ToString("0.0") + " m from that wall, works " + p.work.Working); Snap("painter_side");
            for (int i = 0; i < 90 && face.count > 0; i++) yield return null; log.AppendLine("left torn " + face.count);
        }

        /// <summary>The loop once with the real painter in the living room: he works, hears claws, comes, catches; then glue. A frame at every step.</summary>
        static IEnumerator StoryRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; yield return W(0.4f);
            var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1]; var wall = Walls.First(x => x.zoneId == "Living_W");
            foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); if (z != wall && z.zoneId != "Living_RugSide") z.DebugCompleteAll(); }
            for (int i = 0; i < 8; i++) foreach (var z in RenovationZone.All) if (z.IsFloor && z.zoneId != "Living_RugSide") z.ApplySabotage(0.1f, PestKind.Cat);
            wall.AddInstantProgress(0.35f);
            p.body.Teleport(new Vector3(-9.2f, 0f, 1.5f), Quaternion.Euler(0f, -90f, 0f));
            A.Teleport(new Vector3(-7.6f, 0.03f, 1.3f), Quaternion.Euler(0f, -90f, 0f)); B.Teleport(new Vector3(-6.4f, 0.03f, 0.9f), Quaternion.Euler(0f, -75f, 0f)); A.cam.Snap(); B.cam.Snap();
            string Say() => (60f - ms.TimeRemaining).ToString("0.0") + "s " + p.State + " mood '" + CatsHud.Mood?.Text + "' wall " + (wall.Clean * 100f).ToString("0") + "% why A=" + CatsHud.Mood?.Why(A) + " B=" + CatsHud.Mood?.Why(B);
            for (int i = 0; i < 60 && !p.work.Working; i++) yield return null;
            yield return W(0.35f); Snap("story_1_works"); log.AppendLine(Say());
            // he is called away; Ginger tears what he has just hung
            foreach (var z in RenovationZone.All) if (z == wall) z.DebugCompleteAll();
            p.body.Teleport(new Vector3(-5.2f, 0f, -1.3f), Quaternion.Euler(0f, 90f, 0f)); A.Teleport(new Vector3(-9.45f, 0.03f, 1.6f), Quaternion.Euler(0f, -90f, 0f)); A.cam.Snap(); B.Teleport(new Vector3(-8.2f, 0.03f, 2.2f), Quaternion.Euler(0f, -100f, 0f)); B.cam.Snap();
            a.Next.pawHeld = true;
            var seen = new HashSet<string>();
            for (int i = 0; i < 270; i++)
            {
                yield return null; string s = p.State.ToString();
                if (seen.Add(s)) log.AppendLine(Say());
                if (i == 50) Snap("story_2_tears");
                if (i == 200) a.Next.pawHeld = true;
                if (p.State == PainterState.Investigate && seen.Add("snapI")) { yield return W(0.4f); Snap("story_3_searches"); }
                if (p.State == PainterState.Chase && seen.Add("snapC")) { yield return W(0.15f); Snap("story_4_hunts"); }
                if (A.Held && seen.Add("snapH")) { yield return W(0.35f); Snap("story_5_caught"); var eye = A.cam.transform.position; log.AppendLine(Say() + " | camera inside the house " + (eye.x > -9.97f && eye.x < 9.4f && eye.z < 4.6f && eye.z > -6.6f)); }
                if (A.Jailed && seen.Add("snapJ")) { yield return W(0.4f); Snap("story_6_jailed"); log.AppendLine(Say()); break; }
            }
            a.Next = default; p.ResetForRound(true); A.ResetForRound(true); foreach (var x in SandboxAppliance.All) x.ResetForRound(true); ms.DebugSetTimeRemaining(30f);
            p.body.Teleport(new Vector3(-7.4f, 0f, 1.3f), Quaternion.Euler(0f, -90f, 0f)); A.Teleport(new Vector3(-9.45f, 0.03f, 2.4f), Quaternion.Euler(0f, -90f, 0f)); A.cam.Snap(); yield return W(0.2f);
            p.BecomeVictim(Gag.Glue, B); a.Next.pawHeld = true; yield return W(1.0f); Snap("story_7_stuck"); log.AppendLine(Say());
            // the last scraps of a wall
            wall.ApplySabotage(Mathf.Max(0f, wall.Clean - 0.09f), PestKind.Cat); bool bare = false; Wreckage.Ripped += Note; void Note(PlayerCat c, Vector3 at, float share, RipSize size) { if (size == RipSize.Wall) bare = true; }
            for (int i = 0; i < 150 && !bare; i++) { if (i % 30 == 0) p.CurrentGag.ToString(); yield return null; }
            yield return W(0.12f); Snap("story_8_bare"); log.AppendLine("bare " + bare + " " + Say()); Wreckage.Ripped -= Note;
            a.Next = default; a.Next.innocent = true; ms.DebugSetTimeRemaining(20f); yield return W(0.3f);
            r.Pranks.On(r.Pranks.items[0].feat, 99f); yield return W(0.5f); Snap("story_9_prank");
        }

        /// <summary>How much of the wall within a paw's reach of the claws this player really sees, 0..1.</summary>
        static float Seen(PlayerCat c, RenovationZone z, out Vector3 hit)
        {
            var col = z.GetComponent<Collider>(); hit = col.ClosestPoint(c.transform.position + Vector3.up * 0.34f);
            var cam = c.cam.cam; Vector3 right = Vector3.Cross(Vector3.up, z.Normal); int n = 0, ok = 0;
            for (float u = -0.6f; u <= 0.61f; u += 0.3f)
                for (float v = 0.1f; v <= 1.31f; v += 0.3f)
                {
                    Vector3 p = new Vector3(hit.x, z.WorldBounds.min.y + v, hit.z) + right * u + z.Normal * 0.02f; n++;
                    Vector3 s = cam.WorldToViewportPoint(p);
                    if (s.z < 0.05f || s.x < 0.02f || s.x > 0.98f || s.y < 0.02f || s.y > 0.98f) continue;
                    if (Vector3.Dot(z.Normal, cam.transform.position - p) <= 0f) continue;
                    if (Physics.Linecast(cam.transform.position, p, out var h, Solid, QueryTriggerInteraction.Ignore) && (h.point - p).sqrMagnitude > 0.02f) continue;
                    ok++;
                }
            return ok / (float)n;
        }

        /// <summary>Free places a run-up away from the wall.</summary>
        static List<Vector3> RunUps(RenovationZone z)
        {
            var bnd = z.WorldBounds; Vector3 right = Vector3.Cross(Vector3.up, z.Normal); float half = z.transform.lossyScale.x * 0.5f - 0.5f; var spots = new List<Vector3>();
            for (float u = -half; u <= half; u += 0.25f)
            {
                Vector3 on = new Vector3(bnd.center.x, bnd.min.y < 1f ? 0f : 3.05f, bnd.center.z) + right * u + z.Normal * 0.075f, from = on + z.Normal * 1.25f;
                if (Physics.CheckCapsule(from + Vector3.up * 0.2f, from + Vector3.up * 0.3f, 0.17f, Solid, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.SphereCast(from + Vector3.up * 0.24f, 0.15f, -z.Normal, out _, 0.95f, Solid, QueryTriggerInteraction.Ignore)) continue;
                spots.Add(from);
            }
            return spots;
        }

        static IEnumerator ClawRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; yield return W(0.4f);
            var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            r.painter.Script(true); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            var A = r.cats[0]; var B = r.cats[1];
            var sum = new Dictionary<string, List<float>>();
            void Add(string k, float v) { if (!sum.ContainsKey(k)) sum[k] = new List<float>(); sum[k].Add(v); }
            RenovationZone Named(string n) => Walls.First(x => x.zoneId == n);
            // two cats, two walls at a time; the living room keeps both cats on one wall, as in the "before" frames
            foreach (var (za, zb) in new[] { ("Living_W", "Living_W"), ("Bedroom_Kids", "Dining_N"), ("Kids_Void", "Kitchen_S"), ("Study_Attic", "Living_W") })
            {
                var zs = new[] { Named(za), Named(zb) }; var spots = zs.Select(RunUps).ToArray(); var pads = new[] { a, b }; bool one = za == zb;
                if (spots.Any(x => x.Count == 0)) { log.AppendLine("!! no run-up at " + za + "/" + zb); continue; }
                foreach (var (name, turn) in new[] { ("face", 0f), ("along", 90f), ("back", 180f) })
                {
                    ms.DebugSetTimeRemaining(55f); foreach (var z in zs) { z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance?.ResetForRound(true);
                    Vector2 stick = turn == 0f ? Vector2.up : turn == 90f ? Vector2.left : Vector2.down;
                    for (int i = 0; i < 2; i++)
                    {
                        var c = r.cats[i]; float yaw = Quaternion.LookRotation(-zs[i].Normal).eulerAngles.y + turn; var l = spots[i];
                        Vector3 s = l[Mathf.Clamp(one && i == 0 ? l.Count / 4 : l.Count * 3 / 4, 0, l.Count - 1)]; c.Teleport(s + Vector3.up * 0.03f, Quaternion.Euler(0f, yaw, 0f)); c.cam.Snap(); pads[i].Next = default;
                    }
                    yield return W(0.15f);
                    foreach (var p in pads) p.Next.move = stick;
                    yield return W(0.22f);
                    // the stick stays pressed towards the wall, as a player's does
                    foreach (var p in pads) { p.Next.pawHeld = true; p.Next.move = stick * 0.25f; }
                    var got = new float[2]; var worst = new[] { 1f, 1f }; int n = 0;
                    for (int i = 0; i < 40; i++)
                    {
                        yield return null; if (i < 24) continue; n++;
                        for (int k = 0; k < 2; k++) { float v = Seen(r.cats[k], zs[k], out _); got[k] += v; worst[k] = Mathf.Min(worst[k], v); }
                    }
                    if (one) Snap("claw_" + za + "_" + name);
                    for (int k = 0; k < 2; k++)
                    {
                        var c = r.cats[k]; Add(name, got[k] / n);
                        log.AppendLine((k == 0 ? za : zb) + " " + name + ": seen " + (got[k] / n * 100f).ToString("0") + "% worst " + (worst[k] * 100f).ToString("0") + "% scratching " + c.Paw.Scratching + " pitch " + c.cam.transform.eulerAngles.x.ToString("0")
                            + " dist " + Vector3.Distance(c.cam.transform.position, c.Mid).ToString("0.0") + " clean " + (zs[k].Clean * 100f).ToString("0") + "% damage " + (zs[k].Damage * zs[k].weight).ToString("0.00") + " m2");
                    }
                    foreach (var p in pads) p.Next = default; yield return W(0.1f);
                }
                // along the wall at full speed
                foreach (var z in zs) { z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance?.ResetForRound(true);
                for (int i = 0; i < 2; i++) { var c = r.cats[i]; var z = zs[i]; Vector3 right = Vector3.Cross(Vector3.up, z.Normal); var l = spots[i]; c.Teleport(l[one && i == 1 ? l.Count / 2 : 0] - z.Normal * 0.75f + Vector3.up * 0.03f, Quaternion.LookRotation(right)); c.cam.Snap(); pads[i].Next = default; pads[i].Next.move = Vector2.up; pads[i].Next.pawHeld = true; }
                var run = new float[2]; var m = new int[2];
                for (int i = 0; i < 25; i++) { yield return null; if (one && i == 16) Snap("claw_" + za + "_run"); if (i > 6) for (int k = 0; k < 2; k++) if (r.cats[k].Paw.Scratching) { run[k] += Seen(r.cats[k], zs[k], out _); m[k]++; } }
                for (int k = 0; k < 2; k++) { Add("run", m[k] > 0 ? run[k] / m[k] : 0f); log.AppendLine((k == 0 ? za : zb) + " run: seen " + (m[k] > 0 ? run[k] / m[k] * 100f : 0f).ToString("0") + "% over " + m[k] + " frames"); }
                a.Next = b.Next = default; yield return W(0.1f);
            }
            foreach (var k in sum) log.AppendLine("MEAN " + k.Key + " " + (k.Value.Average() * 100f).ToString("0") + "%  min " + (k.Value.Min() * 100f).ToString("0") + "%");
        }
    }
}
