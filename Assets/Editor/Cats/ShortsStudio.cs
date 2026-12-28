using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// A film set for vertical clips (TikTok, Shorts, Reels): the real flat and the real characters, a free 9:16 camera, actors that follow a script.
    /// Every game frame is one film frame, piped straight into ffmpeg. No text and no sound here: those are added afterwards from the marks file.
    /// Order: Temp/Shorts/args.txt = "job scale every", e.g. "v1 0.33 1" for a quick look, "v1 1 1" for the real thing.
    /// Output: Recordings/Shorts/{job}.mp4 and {job}_marks.tsv (time, kind, name, volume, pitch). Nothing in the scene is saved.
    /// </summary>
    [InitializeOnLoad]
    public static partial class ShortsStudio
    {
        const string Job = "60sOfFun.Shorts", Tmp = "Temp/Shorts/"; static string Out = "Recordings/Shorts/";
        public static float Fps = 30f;                 // 60 only for the finals of the trailer (Trailer.cs)
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly StringBuilder log = new StringBuilder(), marks = new StringBuilder(); static int errors;
        static float fixedWas; static int langWas = -1; const string LangPref = "60sOfFun.lang"; static string job; static float scale = 1f; static int every = 1;

        static ShortsStudio() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Shorts - Film (Temp-Shorts-args)", priority = 190)]
        public static void Film()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Shorts] stop Play Mode first"); return; }
            if (EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Shorts] open the level first"); return; }
            Directory.CreateDirectory(Tmp); Directory.CreateDirectory(Out); File.Delete(Tmp + "done.txt"); File.Delete(Tmp + "log.txt");
            SessionState.SetString(Job, File.ReadAllText(Tmp + "args.txt").Trim()); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            string order = SessionState.GetString(Job, ""); if (order == "") return;
            if (s == PlayModeStateChange.EnteredEditMode) { double when = EditorApplication.timeSinceStartup + 0.5; void Next() { if (EditorApplication.timeSinceStartup < when) return; EditorApplication.update -= Next; EditorApplication.EnterPlaymode(); } EditorApplication.update += Next; return; }     // the next clip of the order
            if (s != PlayModeStateChange.EnteredPlayMode) return;
            var a = order.Split(' '); var jobs = a[0].Split(','); job = jobs[0]; a[0] = string.Join(",", jobs.Skip(1)); SessionState.SetString(Job, jobs.Length > 1 ? string.Join(" ", a) : ""); bool last = jobs.Length == 1; scale = a.Length > 1 ? float.Parse(a[1], Inv) : 1f; every = a.Length > 2 ? int.Parse(a[2]) : 1;
            V2 = false; log.Clear(); marks.Clear(); heads.Clear(); cut = null; errors = 0; frame = 0; props.Clear(); marks2.Clear(); sheets.Clear(); poses.Clear(); tp1 = null; W0 = Mathf.RoundToInt(1080 * scale / 2f) * 2; H0 = Mathf.RoundToInt(1920 * scale / 2f) * 2; TrailerStart();
            ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; AudioManager.OnPlayed += OnSfx; AudioListener.volume = 0f; CatsRound.Instance.Headless = true;
            langWas = PlayerPrefs.HasKey(LangPref) ? PlayerPrefs.GetInt(LangPref) : -1; Loc.Use(true); bits.Clear(); lit.Clear(); UnityEngine.Random.InitState(7); var clock = System.Diagnostics.Stopwatch.StartNew();
            fixedWas = Time.fixedDeltaTime; Time.fixedDeltaTime = 1f / Fps;             // Step() advances by the fixed delta
            PlayModeRunner.Run(Whole(), () =>
            {
                CloseFilm(); CloseLenses(); if (langWas < 0) PlayerPrefs.DeleteKey(LangPref); else PlayerPrefs.SetInt(LangPref, langWas); PlayerPrefs.Save(); Time.fixedDeltaTime = fixedWas; HouseLamps.Focus = null; Time.timeScale = 1f; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioManager.OnPlayed -= OnSfx; AudioListener.volume = 1f;
                File.WriteAllText(Out + job + "_marks.tsv", marks.ToString()); File.WriteAllText(Out + job + "_track.tsv", heads.ToString()); File.AppendAllText(Tmp + "log.txt", job + " errors=" + errors + " frames=" + frame + " seconds=" + clock.Elapsed.TotalSeconds.ToString("0") + "\n" + log);
                if (last) File.WriteAllText(Tmp + "done.txt", "all done");
                EditorApplication.ExitPlaymode();
            }, 1f / Fps);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 20) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        // ------------------------------------------------------------------ the set
        class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => true; public string Key(CatAction a) => "";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }
        static CatsRound R; static PainterBrain P; static PlayerCat A, B; static Pad pa, pb; static Camera cam; static DepthOfField dof; static Volume vol; static ColorAdjustments grade; static Vignette vig;
        static readonly List<GameObject> props = new List<GameObject>();

        static IEnumerator Whole()
        {
            R = CatsRound.Instance; P = R.painter; yield return new PlayModeRunner.WaitSeconds(0.4f); pa = new Pad(); pb = new Pad(); R.Join(pa); R.Join(pb); R.Begin(); yield return null; yield return null;
            P.Script(true); A = R.cats[0]; B = R.cats[1];
            cam = new GameObject("FilmCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.03f; cam.farClipPlane = 60f; cam.allowHDR = true; cam.useOcclusionCulling = false;
            var game = R.cameras[0].GetComponent<Camera>().GetUniversalAdditionalCameraData(); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; d.volumeLayerMask = game.volumeLayerMask;
            foreach (var c in R.cameras) c.GetComponent<Camera>().enabled = false;
            vol = new GameObject("FilmVolume").AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 500f; for (int i = 0; i < 32; i++) if ((d.volumeLayerMask & (1 << i)) != 0) { vol.gameObject.layer = i; break; }
            vol.profile = ScriptableObject.CreateInstance<VolumeProfile>(); dof = vol.profile.Add<DepthOfField>(true); dof.mode.value = DepthOfFieldMode.Off; grade = vol.profile.Add<ColorAdjustments>(false); vig = vol.profile.Add<Vignette>(false);
            Cast(); HideHelpers(); Fresh(); yield return new PlayModeRunner.WaitSeconds(3f);          // let the confetti of finished walls settle
            log.AppendLine("dt " + Time.deltaTime);
            yield return Scene(job);
        }

        /// <summary>Arrows, outlines and tutorial glow belong to the player, not to the audience.</summary>
        static void HideHelpers() { foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { string n = m.GetType().Name; if (n == "GuideBeacon" || n == "FocusMarker" || n == "ToyOutline" || n == "CatsCoach") { m.enabled = false; foreach (Transform t in m.transform) if (n == "GuideBeacon" || n == "FocusMarker") t.gameObject.SetActive(false); } } foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.renderMode == RenderMode.WorldSpace) c.enabled = false; }

        static void Fresh() { foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); }
        static void Wrecked(int hits = 14, Func<RenovationZone, bool> which = null) { foreach (var z in RenovationZone.All) if (which == null || which(z)) for (int i = 0; i < hits; i++) z.ApplySabotage(0.05f, PestKind.Cat); }
        static RenovationZone Zone(string id) => RenovationZone.All.First(z => z.name.Contains(id));
        /// <summary>Paper falls off the wall at this point, no cat needed.</summary>
        static void Tear(string zone, Vector3 at, float share, PlayerCat by = null, RipSize size = RipSize.Strip) { var z = Zone(zone); z.ApplySabotage(share, PestKind.Cat); Wreckage.Touch(z, at, by ?? A); var p = Wreckage.Wall(at, 0.8f) ?? Wreckage.Focus(z); Wreckage.Rip(p, at, by ?? A, size); }

        // ------------------------------------------------------------------ actors
        static void Man(float x, float z, float yaw, string clip = "Idle", Mood mood = Mood.Calm, Tool tool = Tool.None, float y = 0f) { P.body.Teleport(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); P.body.Hold(tool); P.body.Clips.Play(clip, 0f, 1f, true); P.body.Face.mood = mood; P.body.Face.lookAt = null; P.body.Face.pupils = 1f; }
        static void Pose(PlayerCat c, float x, float z, float yaw, string clip = "Idle", Mood mood = Mood.Calm, float y = 0.02f, float spd = 1f) { if (c.Held || c.Jailed) c.ResetForRound(true); c.Scripted = true; c.Teleport(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); c.Clips.Play(clip, 0f, spd, true); c.Face.mood = mood; c.Face.lookAt = null; c.Face.drowse = 0f; c.Face.overact = 0f; }
        static void Free(PlayerCat c, float x, float z, float yaw, float y = 0.02f) { if (c.Held || c.Jailed) c.ResetForRound(true); c.Scripted = false; c.Teleport(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); if (c.cam != null) c.cam.Snap(); }
        static void Away(PlayerCat c) { Pose(c, 9f + c.slot, 4f, 0f, "Idle", Mood.Calm, -8f); }
        static void ManAway() => Man(9f, -1.2f, 0f, "Idle", Mood.Calm, Tool.None, -8f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float S(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Out3(float a, float b, float t) { float k = Mathf.InverseLerp(a, b, t); return 1f - Mathf.Pow(1f - k, 3f); }
        /// <summary>Put an actor on a straight line at a walking pace and turn him along it.</summary>
        static void Along(Transform t, Vector3 from, Vector3 to, float k) { t.position = Vector3.Lerp(from, to, k); Vector3 d = to - from; d.y = 0f; if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d); }

        static Shader toon; static Material Toon(Color c, Texture tex = null) { toon ??= Shader.Find("SixtyFun/ToonLit"); var m = new Material(toon); m.SetColor("_BaseColor", c); if (tex != null) m.SetTexture("_BaseMap", tex); return m; }
        static Material Flat(Texture tex, Color c, bool clear = true) { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); if (clear) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3100; } m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", c); return m; }
        static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null) { var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); if (parent != null) g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; props.Add(g); return g; }
        static Texture2D Pic(string file) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(File.ReadAllBytes("Tools/Shorts/" + file)); t.wrapMode = TextureWrapMode.Clamp; return t; }

        static void Trot(PlayerCat c, Vector3 from, Vector3 to, float k, float speed, string gait = "Trot") { Along(c.transform, from, to, k); if (k < 1f) c.Clips.Gait(gait, speed); }
        static void Play(PlayerCat c, string clip, Mood mood, float fade = 0.15f, float spd = 1f) { c.Clips.Play(clip, fade, spd, true); c.Face.mood = mood; }
        static void Play(string clip, Mood mood, float fade = 0.15f, float spd = 1f) { P.body.Clips.Play(clip, fade, spd, true); P.body.Face.mood = mood; }
        static void Carry(PlayerCat c) { if (c.Held) return; c.Scripted = false; c.Seize(P.body.CarrySocket); }
        static void Turn(Transform t, float yaw, float rate) => t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0f, yaw, 0f), rate * Time.deltaTime);

        /// <summary>The real paint bucket, but obedient.</summary>
        static GameObject Bucket() { var b = CatToy.All.OfType<ToyBucket>().First(x => x.galleryDrop); var g = Object.Instantiate(b.gameObject); foreach (var m in g.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m); foreach (var x in g.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(x); foreach (var x in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x); foreach (var r in b.GetComponentsInChildren<Renderer>()) r.enabled = false; g.transform.SetPositionAndRotation(b.transform.position, b.transform.rotation); g.transform.localScale = b.transform.lossyScale; props.Add(g); return g; }
        static void OnHead(GameObject b, float size) { b.transform.SetParent(P.HatBone, true); b.transform.localScale = Vector3.one; var w = b.transform.lossyScale; b.transform.localScale = new Vector3(size / w.x, size / w.y, size / w.z); b.transform.position = P.HeadPoint + Vector3.up * 0.30f + P.transform.forward * 0.03f; b.transform.rotation = P.transform.rotation * Quaternion.Euler(180f, 0f, 8f); P.HatVisible(false); }

        static Mesh Ring(float r, float w) { const int N = 40, M = 10; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= N; i++) for (int j = 0; j <= M; j++) { float a = i * Mathf.PI * 2f / N, b = j * Mathf.PI * 2f / M; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var q = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b); v.Add(d * r + q * w); n.Add(q); if (i < N && j < M) { int k = i * (M + 1) + j; t.AddRange(new[] { k, k + 1, k + M + 1, k + 1, k + M + 2, k + M + 1 }); } } var m = new Mesh { vertices = v.ToArray(), normals = n.ToArray(), triangles = t.ToArray() }; return m; }
        static GameObject Halo(PlayerCat c) { var g = new GameObject("Halo"); g.AddComponent<MeshFilter>().sharedMesh = Ring(0.13f, 0.016f); var m = Flat(null, new Color(1f, 0.86f, 0.35f) * 1.6f, false); g.AddComponent<MeshRenderer>().sharedMaterial = m; props.Add(g); return g; }
        static Vector3 Eyes(PlayerCat c) => (SfUtil.FindDeep(c.transform, "Blink.L").position + SfUtil.FindDeep(c.transform, "Blink.R").position) * 0.5f;
        /// <summary>Pixel sunglasses. Children of an empty that follows the eyes.</summary>
        static GameObject Shades() { var g = new GameObject("Shades"); props.Add(g); var k = Flat(null, new Color(0.02f, 0.02f, 0.03f), false); var w = Flat(null, Color.white, false); const float u = 0.0125f; void Px(int x, int y, int sx, int sy, Material m, float z = 0f) => Prim(PrimitiveType.Cube, g.transform, new Vector3((x + sx * 0.5f) * u, -(y + sy * 0.5f) * u, z), new Vector3(sx * u, sy * u, u), m); Px(-13, 0, 26, 2, k); foreach (int s in new[] { -11, 1 }) { Px(s, 2, 10, 2, k); Px(s + 1, 4, 8, 2, k); Px(s + 2, 6, 5, 1, k); Px(s + 2, 2, 1, 1, w, u * 0.6f); Px(s + 3, 3, 1, 1, w, u * 0.6f); Px(s + 4, 2, 1, 1, w, u * 0.6f); Px(s + 5, 3, 1, 1, w, u * 0.6f); } return g; }
        /// <summary>Fur a little darker or lighter for this set only.</summary>
        static void Tint(PlayerCat c, float k) { foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) { var q = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(q.r * k, q.g * k, q.b * k, q.a)); } }
        /// <summary>Furniture in the way of the camera.</summary>
        static void Clear(Bounds b, float biggest = 2.2f) { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && b.Contains(r.bounds.center) && r.bounds.size.x < biggest && r.bounds.size.z < biggest && r.GetComponentInParent<PlayerCat>() == null && r.GetComponentInParent<PainterBrain>() == null) r.enabled = false; }

        // ------------------------------------------------------------------ camera
        static void Eye(Vector3 from, Vector3 at, float fov, float roll = 0f) { cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(at - from) * Quaternion.Euler(0f, 0f, roll); cam.fieldOfView = fov; }
        static void Focus(float metres, float aperture = 2.2f, float lens = 60f) { if (metres <= 0f) { dof.mode.value = DepthOfFieldMode.Off; return; } dof.mode.value = DepthOfFieldMode.Bokeh; dof.focusDistance.value = metres; dof.aperture.value = aperture; dof.focalLength.value = lens; }
        static Light fill;
        /// <summary>A soft light beside the camera, so that the dark cat has a face. Moves with the camera; 0 = off.</summary>
        static void Fill(float power, float right = -0.35f, float up = 0.45f) { if (fill == null) { fill = new GameObject("FilmFill").AddComponent<Light>(); fill.type = LightType.Point; fill.range = 3.6f; fill.shadows = LightShadows.None; fill.color = new Color(1f, 0.90f, 0.80f); fill.transform.SetParent(cam.transform, false); } fill.intensity = power; fill.transform.localPosition = new Vector3(right, up, 0.1f); }
        static void Shake(float amount) { float t = Time.unscaledTime + frame * 0.071f; cam.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(frame * 0.71f, 1f) - 0.5f) * amount, (Mathf.PerlinNoise(2f, frame * 0.77f) - 0.5f) * amount, (Mathf.PerlinNoise(frame * 0.63f, 5f) - 0.5f) * amount); }

        // ------------------------------------------------------------------ film
        static int frame, W0, H0; static System.Diagnostics.Process ff; static Stream pipe; static Texture2D read; static RenderTexture rt, fin; static byte[] buf;
        static float Now => frame / Fps;
        static void Mark(string name, string kind = "mark", float v = 1f, float p = 1f) => marks.AppendLine(Now.ToString("0.000", Inv) + "\t" + kind + "\t" + name + "\t" + v.ToString("0.00", Inv) + "\t" + p.ToString("0.00", Inv));
        static bool rolling; static void OnSfx(Sfx s, Vector3? at, float v, float p) { if (rolling) Mark(s.ToString(), "sfx", v, p); }

        static void OpenFilm()
        {
            var i = new System.Diagnostics.ProcessStartInfo(File.ReadAllText("Tools/Shorts/ffmpeg.txt").Trim(), "-y -v error -f rawvideo -pix_fmt rgb24 -s " + W0 + "x" + H0 + " -r " + (Fps / every).ToString(Inv) + " -i - -vf vflip -c:v libx264 -preset " + (scale > 0.9f ? "medium -crf 13" : "veryfast -crf 20") + " -pix_fmt yuv420p -color_range tv \"" + Path.GetFullPath(Out + job + (scale > 0.9f ? "" : "_draft") + ".mp4") + "\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
            ff = System.Diagnostics.Process.Start(i) ; pipe = ff.StandardInput.BaseStream;
        }
        static void CloseFilm() { rolling = false; if (ff == null) return; pipe.Flush(); pipe.Close(); ff.WaitForExit(60000); ff = null; pipe = null; RenderTexture.active = null; if (rt != null) { rt.Release(); rt = null; } if (acc != null) { acc.Release(); acc = null; } if (fin != null) { fin.Release(); fin = null; } mean = null; shutter = false; }

        static void Snap()
        {
            if (rt == null) { int ms = Mathf.Max(4, CatsLab.Samples); rt = new RenderTexture(W0, H0, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = ms }; read = new Texture2D(W0, H0, TextureFormat.RGB24, false); }
            int shots = shutter && scale > 0.9f ? 9 : 1; RenderTexture src = rt; cam.targetTexture = rt;
            if (shots == 1) cam.Render();
            else
            {
                if (acc == null) acc = new RenderTexture(W0, H0, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); var was = RenderTexture.active; RenderTexture.active = acc; GL.Clear(false, true, Color.clear); RenderTexture.active = was; Mean().SetFloat("_K", 1f / shots); float fovNow = cam.fieldOfView;
                for (int i = 1; i <= shots; i++) { float k = 0.5f + 0.5f * i / shots; Between(k); cam.fieldOfView = Mathf.Lerp(fov0, fovNow, k); cam.Render(); Graphics.Blit(rt, acc, Mean()); }
                Between(1f); cam.fieldOfView = fovNow; if (fin == null) fin = new RenderTexture(W0, H0, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(acc, fin); src = fin;
            }
            fov0 = cam.fieldOfView; cam.targetTexture = null; var old = RenderTexture.active; RenderTexture.active = src; read.ReadPixels(new Rect(0, 0, W0, H0), 0, 0); RenderTexture.active = old;
        }
        static void Print() { if (frame % every == 0) { if (ff == null) OpenFilm(); Snap(); var raw = read.GetRawTextureData<byte>(); if (buf == null || buf.Length != raw.Length) buf = new byte[raw.Length]; raw.CopyTo(buf); pipe.Write(buf, 0, buf.Length); } Heads(); frame++; }

        /// <summary>One shot: act = what the actors do before the frame, eye = where the camera is after it. Both get seconds since the cut.</summary>
        static void Act() { foreach (var p in new[] { pA, pB, pP }) { p.Save(); p.Apply(1f / Fps); } }
        static void Rest() { foreach (var p in new[] { pA, pB, pP }) p.Restore(); }
        static IEnumerator Shot(string name, float seconds, Action<float> act, Action<float> eye, Action<float> after = null)
        {
            Mark(name, "shot"); rolling = true; foreach (var k in marks2) if (k.t != null) Object.DestroyImmediate(k.t.gameObject); marks2.Clear(); int n = Mathf.RoundToInt(seconds * Fps); MatchStateController.Instance.DebugSetTimeRemaining(50f);
            for (int i = 0; i < n; i++) { float t = i / Fps; if (i == 0) eye(0f); act?.Invoke(t);          // the camera first, so that "look into the lens" is right from the first frame
                yield return null; Act(); eye(t); after?.Invoke(t); StepInk(); Track(i == 0); HouseLamps.Focus ??= cam.transform.position; if (i == n - 1 && cut != null) { shutter = false; Print(); Cutout(); } else Print(); Rest(); }
            rolling = false;
        }
        /// <summary>The set moves, the film does not: settle poses and light between cuts.</summary>
        static IEnumerator Settle(int frames = 8, Action<float> act = null) { for (int i = 0; i < frames; i++) { act?.Invoke(i / Fps); yield return null; } }
        static bool At(float t, float when) => t >= when - 0.0001f && t < when + 1f / Fps - 0.0001f;
        static void Still(string file) { Snap(); File.WriteAllBytes(Tmp + file + ".jpg", read.EncodeToJPG(90)); }
    }
}
