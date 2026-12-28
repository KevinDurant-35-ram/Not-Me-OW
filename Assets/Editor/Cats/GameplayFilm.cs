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
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Footage for the gameplay trailer. The game runs by its own rules, the cats are played through their buttons; only the way to the place is shortened.
    /// Every scene is filmed at once by: A = ginger's own camera, B = bordeaux's own camera, D = a free camera beside the living scene, H = the HUD alone (colour over alpha).
    /// Temp/Cats/gfilm_args.txt: scene names, and fps=30 scale=1 lang=ru. Output: Recordings/GameplayTrailer/Takes/{scene}_{A,B,D,H}.mp4 + {scene}.tsv (sounds, cameras, threads, words). Nothing is saved in the scene.
    /// </summary>
    [InitializeOnLoad]
    public static class GameplayFilm
    {
        const string Job = "60sOfFun.GameplayFilm", Dir = "Temp/Cats/", LangPref = "60sOfFun.lang"; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly StringBuilder log = new StringBuilder(); static int errors, langWas; static float Fps = 30f, scale = 1f; static bool en, tall; static string Out => "Recordings/GameplayTrailer/" + (en ? "Takes_en/" : "Takes/");
        static GameplayFilm() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Gameplay Film", priority = 192)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Film] open the level in edit mode"); return; }
            File.Delete(Dir + "gfilm_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        static string[] order; static int seedNow = -1; static float fixedWas;
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; order = File.ReadAllText(Dir + "gfilm_args.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            string Arg(string k, string d) => order.FirstOrDefault(x => x.StartsWith(k + "="))?.Substring(k.Length + 1) ?? d; Fps = float.Parse(Arg("fps", "30"), Inv); scale = float.Parse(Arg("scale", "1"), Inv); en = Arg("lang", "ru") == "en"; tall = Arg("tall", "0") == "1";
            ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7); Directory.CreateDirectory(Out);
            langWas = PlayerPrefs.HasKey(LangPref) ? PlayerPrefs.GetInt(LangPref) : -1; Loc.Use(en); CatsBus.Callout += OnWords; fixedWas = Time.fixedDeltaTime; Time.fixedDeltaTime = 1f / Fps; eyeCam = null; uiCam = null; hud = null;
            PlayModeRunner.Run(All(), () =>
            {
                Cut(); CatsBus.Callout -= OnWords; CatsHouse.TestDay = -1; Time.fixedDeltaTime = fixedWas; if (langWas < 0) PlayerPrefs.DeleteKey(LangPref); else PlayerPrefs.SetInt(LangPref, langWas); PlayerPrefs.Save(); HouseLamps.Focus = null;
                ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "gfilm_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "gfilm_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode();
            }, 1f / Fps);
        }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 14) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "gfilm_log.txt", log.ToString()); }

        // ------------------------------------------------------------------ the driver: one step of the game, then one picture of every camera
        static IEnumerator All()
        {
            yield return new PlayModeRunner.WaitSeconds(0.4f); CatPaw.OneButton = false;
            foreach (var name in order.Where(x => !x.Contains("="))) { var clock = System.Diagnostics.Stopwatch.StartNew(); Say("== " + name); fix = null; subject = null; Other = null; HouseLamps.Focus = null; R.Headless = true; int at = name.IndexOf('@'); seedNow = at < 0 ? -1 : int.Parse(name.Substring(at + 1)); yield return Drive(Scene(at < 0 ? name : name.Substring(0, at))); Cut(); Say("   took " + clock.Elapsed.TotalSeconds.ToString("0") + " s"); }
        }
        static IEnumerator Drive(IEnumerator root)
        {
            var st = new Stack<IEnumerator>(); st.Push(root);
            while (st.Count > 0)
            {
                var top = st.Peek(); bool more; try { more = top.MoveNext(); } catch (Exception e) { errors++; Say("!! " + e); yield break; }
                if (!more) { st.Pop(); continue; } if (top.Current is IEnumerator n) { st.Push(n); continue; } yield return null; if (rolling) { string bad = null; try { Grab(); } catch (Exception e) { bad = e.ToString(); } if (bad != null) { errors++; Say("!! grab " + bad); yield break; } }
            }
        }
        static IEnumerator W(float s) { for (int i = 0; i < Mathf.CeilToInt(s * Fps); i++) yield return null; }
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * Fps && !f(); i++) yield return null; }

        // ------------------------------------------------------------------ cameras and tape
        class Tape { public System.Diagnostics.Process p; public Stream s; public RenderTexture rt; public Texture2D tex; public byte[] buf; }
        static readonly Dictionary<char, Tape> tapes = new Dictionary<char, Tape>(); static Camera eyeCam, uiCam; static Canvas hud; static bool rolling; static int frame; static StringBuilder tape; static string take; static int Wd, Hg;
        static string F(float f) => f.ToString("0.####", Inv); static string F(Vector3 v) => F(v.x) + " " + F(v.y) + " " + F(v.z);
        static void Mark(string s) { tape?.AppendLine("M\t" + frame + "\t" + s); if (rolling) Say("   " + frame + " " + s); }

        static void Roll(string name, string cams = "AD")
        {
            Cut(); Wd = Mathf.RoundToInt(1920 * scale / 2f) * 2; Hg = Mathf.RoundToInt(1080 * scale / 2f) * 2; if (seedNow >= 0) name += "@" + seedNow; take = name; frame = 0; tape = new StringBuilder(); tape.AppendLine("F\t" + F(Fps) + "\t" + Wd + "\t" + Hg); Rig();
            if (tall) foreach (var (w, v) in new[] { ('D', 'X'), ('A', 'Y'), ('B', 'Z') }) if (cams.IndexOf(w) >= 0) cams += v;
            foreach (char k in cams)
            {
                bool h = k == 'H', v = "XYZ".IndexOf(k) >= 0; int Wd = v ? GameplayFilm.Hg : GameplayFilm.Wd, Hg = v ? GameplayFilm.Wd : GameplayFilm.Hg; var t = new Tape { rt = new RenderTexture(Wd, Hg, 24, RenderTextureFormat.ARGB32) { antiAliasing = h ? 1 : 4 }, tex = new Texture2D(Wd, Hg, h ? TextureFormat.RGBA32 : TextureFormat.RGB24, false) };
                var i = new System.Diagnostics.ProcessStartInfo(File.ReadAllText("Tools/Shorts/ffmpeg.txt").Trim(), "-y -v error -f rawvideo -pix_fmt " + (h ? "rgba" : "rgb24") + " -s " + Wd + "x" + Hg + " -r " + F(Fps) + " -i - " + (h ? "-filter_complex \"[0]vflip,split[a][b];[b]alphaextract,format=rgb24[m];[a]format=rgb24[c];[c][m]vstack\"" : "-vf vflip") + " -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p \"" + Path.GetFullPath(Out + name + "_" + k + ".mp4") + "\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
                t.p = System.Diagnostics.Process.Start(i); t.s = t.p.StandardInput.BaseStream; tapes[k] = t;
            }
            eyeSet = false; AudioManager.OnClip = Heard; rolling = true;
        }
        static void Cut()
        {
            rolling = false; AudioManager.OnClip = null; if (tapes.Count == 0) return; foreach (var t in tapes.Values) { t.s.Flush(); t.s.Close(); t.p.WaitForExit(60000); t.rt.Release(); Object.DestroyImmediate(t.rt); Object.DestroyImmediate(t.tex); } tapes.Clear();
            File.WriteAllText(Out + take + ".tsv", tape.ToString()); Say("   " + take + ": " + frame + " frames"); tape = null;
        }
        static void Heard(AudioClip c, Vector3? at, float v, float p) { var path = AssetDatabase.GetAssetPath(c); if (path != "") tape?.AppendLine("S\t" + frame + "\t" + path + "\t" + F(v) + "\t" + F(p) + "\t" + (at.HasValue ? F(at.Value) : "-")); }
        static void OnWords(Vector3 p, string s, Color c) { tape?.AppendLine("T\t" + frame + "\t" + F(p) + "\t" + ColorUtility.ToHtmlStringRGB(c) + "\t" + s.Replace("\n", " ")); }

        static void Rig()
        {
            if (eyeCam == null)
            {
                eyeCam = new GameObject("GFilmEye").AddComponent<Camera>(); eyeCam.enabled = false; eyeCam.nearClipPlane = 0.05f; eyeCam.farClipPlane = 60f; eyeCam.useOcclusionCulling = false; var game = R.cameras[0].GetComponent<Camera>(); eyeCam.cullingMask = game.cullingMask & ~(1 << 30); var g = game.GetUniversalAdditionalCameraData(); var d = eyeCam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.volumeLayerMask = g.volumeLayerMask; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                uiCam = new GameObject("GFilmHud").AddComponent<Camera>(); uiCam.enabled = false; uiCam.clearFlags = CameraClearFlags.SolidColor; uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f); uiCam.cullingMask = 1 << 30; uiCam.allowHDR = false; uiCam.GetUniversalAdditionalCameraData().renderPostProcessing = false; uiCam.nearClipPlane = 0.1f; uiCam.farClipPlane = 10f; uiCam.transform.position = new Vector3(0f, -200f, 0f);
            }
            if (hud == null) hud = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "CatsCanvas"); Helpers();
        }
        /// <summary>Arrows and outlines belong to the player, not to the audience.</summary>
        static void Helpers() { foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { string n = m.GetType().Name; if (n == "GuideBeacon" || n == "FocusMarker" || n == "ToyOutline") { m.enabled = false; foreach (Transform t in m.transform) if (n != "ToyOutline") t.gameObject.SetActive(false); } } }

        static void Take(char k, Camera c)
        {
            var t = tapes[k]; int Wd = t.rt.width, Hg = t.rt.height; bool v = Hg > Wd; float was = c.aspect, lensWas = c.fieldOfView; var r = c.rect; if (v) c.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(lensWas * 0.5f * Mathf.Deg2Rad) * 1.7f); c.rect = new Rect(0f, 0f, 1f, 1f); c.aspect = (float)Wd / Hg; c.targetTexture = t.rt; c.Render(); c.targetTexture = null; c.rect = r; if ("ABYZ".IndexOf(k) >= 0) c.aspect = was;
            var o = RenderTexture.active; RenderTexture.active = t.rt; t.tex.ReadPixels(new Rect(0, 0, Wd, Hg), 0, 0); RenderTexture.active = o; var raw = t.tex.GetRawTextureData<byte>(); t.buf ??= new byte[raw.Length]; raw.CopyTo(t.buf); t.s.Write(t.buf, 0, t.buf.Length);
            tape.AppendLine("E\t" + frame + "\t" + k + "\t" + F(c.transform.position) + "\t" + F(c.transform.right) + "\t" + F(c.transform.up) + "\t" + F(c.transform.forward) + "\t" + F(c.fieldOfView)); if (v) c.fieldOfView = lensWas;
        }
        static void Grab()
        {
            Frame(); foreach (var c in R.cameras) c.GetComponent<Camera>().enabled = false;
            if (tapes.ContainsKey('H')) { hud.renderMode = RenderMode.ScreenSpaceCamera; hud.worldCamera = uiCam; hud.planeDistance = 1f; uiCam.targetTexture = tapes['H'].rt; foreach (var x in hud.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 30; Canvas.ForceUpdateCanvases(); Take('H', uiCam); }
            foreach (var x in new[] { ('A', 0), ('B', 1), ('Y', 0), ('Z', 1) }) if (tapes.ContainsKey(x.Item1)) Take(x.Item1, R.cameras[x.Item2].GetComponent<Camera>()); foreach (char k in "DX") if (tapes.ContainsKey(k)) Take(k, eyeCam);
            foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (s.isPlaying && s.clip != null && s.volume > 0.004f && s.loop) { var path = AssetDatabase.GetAssetPath(s.clip); if (path != "" && !path.Contains("/Music/")) tape.AppendLine("L\t" + frame + "\t" + path + "\t" + F(s.volume) + "\t" + F(s.pitch) + "\t" + (s.spatialBlend > 0.5f ? F(s.transform.position) : "-") + "\t" + s.GetInstanceID()); }
            var n = MicroPranks.Instance; tape.AppendLine("R\t" + frame + "\t" + n.Left + "\t" + n.Full + "\t" + n.Chain + "\t" + F(MS.GlobalProgress) + "\t" + F(MS.TimeRemaining) + "\t" + P.State + "\t" + (Mischief.Raging ? 1 : 0)); frame++;
        }

        // where the free camera stands
        static Func<(Vector3 eye, Vector3 at, float fov)> fix; static Func<Vector3> subject, Other; static bool eyeSet; static Vector3 eyeAt, eyeTo; static int lost; static float back = 3.8f, face = 1.6f, lens = 52f;
        static void Frame()
        {
            if (R.Phase != CatsPhase.Playing && R.finale.cam.enabled) { eyeCam.transform.SetPositionAndRotation(R.finale.cam.transform.position, R.finale.cam.transform.rotation); eyeCam.fieldOfView = R.finale.cam.fieldOfView; return; }
            if (fix != null) { var f = fix(); eyeCam.transform.position = f.eye; eyeCam.transform.rotation = Quaternion.LookRotation(f.at - f.eye); eyeCam.fieldOfView = f.fov; return; }
            Vector3 a = subject != null ? subject() : P.transform.position, b = Other != null ? Other() : a; if ((a - b).magnitude > 4.5f) b = a; int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); bool Sees(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
            float tall = subject != null ? 0.35f : 1.3f; Vector3 mid = (a + b) * 0.5f + Vector3.up * tall * 0.6f, head = a + Vector3.up * tall, low = b + Vector3.up * 0.25f; Vector3 fwd = subject != null ? Vector3.zero : P.transform.forward;
            lost = eyeSet && ((eyeAt - mid).magnitude > back * 1.9f || !Sees(eyeAt, head)) ? lost + 1 : 0; if (lost > 0.3f * Fps || eyeSet && (eyeAt - head).magnitude < 1.1f) eyeSet = false;
            if (!eyeSet)
            {
                float best = -99f; for (int i = 0; i < 48; i++) for (int e = 0; e < 3; e++)
                {
                    Vector3 d = Quaternion.Euler(-8f - 13f * e, i * 7.5f, 0f) * Vector3.forward; float free = Physics.SphereCast(mid, 0.15f, d, out var h, back, mask, QueryTriggerInteraction.Ignore) ? h.distance : back; Vector3 q = mid + d * (free - 0.15f);
                    float s = Mathf.Min(free, back) - 0.2f * e + (Sees(q, head) ? 3f : 0f) + (Sees(q, low) ? 3f : 0f) + face * Vector3.Dot(d, fwd) - (Mathf.Abs(Vector3.Dot(d, fwd)) > 0.95f ? 0.6f : 0f); s -= subject == null ? 5f * Mathf.Max(0f, 2.2f - (q - head).magnitude) : (q - head).magnitude < 1.2f ? 5f : 0f; var inside = ApartmentRoom.All.FirstOrDefault(o => o.Contains(head)); if (inside != null && inside.Contains(q)) s += 4f; if (s > best) { best = s; eyeAt = q; }
                }
                eyeSet = true; lost = 0; eyeTo = mid;
            }
            eyeTo = Vector3.Lerp(eyeTo, mid, 1f - Mathf.Exp(-4f / Fps)); eyeCam.transform.position = eyeAt; eyeCam.transform.LookAt(eyeTo); eyeCam.fieldOfView = lens;
        }

        // ------------------------------------------------------------------ helpers of the scenes
        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance; static MicroPranks N => MicroPranks.Instance; static Mischief M => Mischief.Instance; static MischiefLab.Pad a, b; static PlayerCat A, B;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static IEnumerator Begin(int day = 4, float clean = -1f, int seed = 7)
        {
            UnityEngine.Random.InitState(seedNow >= 0 ? seedNow : seed); CatsHouse.TestDay = day; R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); R.Join(b); R.Begin(); yield return null; yield return null; yield return null; A = R.cats[0]; B = R.cats[1]; back = 3.8f; face = 1.6f; lens = 52f;
            if (clean >= 0f) foreach (var z in RenovationZone.All) { z.DebugCompleteAll(); if (!z.IsFloor && clean < 1f) z.ApplySabotage(1f - clean, PestKind.Cat); } yield return null;
        }
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }
        static Vector3 Near(Vector3 of, float r, Vector3 prefer) { for (int i = 0; i < 12; i++) { Vector3 q = of + Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * 15f * i, 0f) * prefer.normalized * r; if (P.body.Sample(q, 0.12f, out var on) && Mathf.Abs(on.y - of.y) < 0.3f) return on; } return of; }
        static Vector3 InSight(float r) { for (int i = 0; i < 24; i++) { Vector3 q = P.transform.position + Quaternion.Euler(0f, i * 15f, 0f) * P.transform.forward * r; if (P.body.Sample(q, 0.3f, out var on) && Mathf.Abs(on.y - P.transform.position.y) < 0.3f && !Physics.Linecast(P.HeadPoint, on + Vector3.up * 0.25f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && P.body.PathLength(on) < r * 1.4f) return on; } return P.transform.position; }
        static IEnumerator Working() { if (R.Phase != CatsPhase.Playing) yield break; yield return Until(() => R.Phase != CatsPhase.Playing || P.State == PainterState.Work && P.work.Working, 14f); }
        static IEnumerator AtWall() { yield return Working(); for (int i = 0; i < 12 && P.work.OnFloor; i++) { yield return W(0.3f); yield return Working(); } }
        static IEnumerator Over(float max = 14f) { yield return Until(() => P.State != PainterState.Teased, max); }
        /// <summary>What has been done to him just before: the same call the pranks make themselves.</summary>
        static void Before(params Micro[] m) { foreach (var x in m) Say("   before " + x + " snapped " + N.Tease(x, B) + ", left " + N.Left + "/" + N.Full); }
        static void Wreck(PlayerCat c, bool far = true)
        {
            Vector3 best = Vector3.zero, n = Vector3.forward; float bd = -1f; foreach (var z in RenovationZone.All) { if (z.IsFloor || z.WorldBounds.min.y > 2f || z.Clean < 0.4f) continue; var p = Wreckage.Focus(z); Vector3 q = p.World(new Vector2(p.size.x * 0.5f, 0f)) + p.n * 0.3f; q.y = 0f; float d = (q - P.transform.position).magnitude; if (d > bd && !Physics.CheckSphere(q + Vector3.up * 0.3f, 0.2f, SfLayers.WorldMask & ~(1 << SfLayers.Pest))) { bd = d; best = q; n = p.n; } } Put(c, best, -n);
        }
        static void Claw(MischiefLab.Pad p, float t) { p.Next.pawHeld = true; p.Next.move = new Vector2(Mathf.Sin(t * 1.7f) > 0f ? 0.8f : -0.8f, 0.3f); if (Mathf.Repeat(t, 2.2f) < 1.5f / Fps && t > 1f) p.Next.jump = true; }
        static IEnumerator Hold(float s, Action<float> each) { int n = Mathf.CeilToInt(s * Fps); for (int i = 0; i < n; i++) { each(i / Fps); yield return null; } a.Next = b.Next = default; }
        static Vector3 LootSide(CatLoot c) { foreach (var d in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }) if (P.body.Sample(c.transform.position + d * 0.6f, 0.15f, out _)) return d * 0.6f; return Vector3.back * 0.6f; }
        static IEnumerator Mount() { for (int k = 0; k < 5 && !A.Riding; k++) { A.Teleport(P.body.Head.position + Vector3.up * 0.8f, P.transform.rotation); yield return Until(() => A.Riding, 0.8f); } }

        // ------------------------------------------------------------------ the scenes
        static IEnumerator Foot(string name, bool again)
        {
            yield return Until(() => P.Speed > 2f && P.State == PainterState.Work, 16f); Other = () => A.transform.position; int was = N.Count[(int)Micro.Underfoot]; bool ok = false;
            for (int k = 0; k < 25 && !ok; k++)
            {
                yield return Until(() => P.Speed > 2f && P.State == PainterState.Work, 12f); Put(A, Near(P.transform.position + P.transform.forward * 1.5f, 0.1f, Vector3.right), -P.transform.forward); Roll(name); Mark("in his way");
                for (int i = 0; i < 1.4f * Fps && P.State == PainterState.Work && !ok; i++) { yield return null; if (!(A.Paw.Toy is ToyLegs)) continue; if (again && N.Count[(int)Micro.Underfoot] == 0) { Before(Micro.Underfoot); was = N.Count[(int)Micro.Underfoot]; } a.Next.usePressed = true; yield return null; yield return null; ok = N.Count[(int)Micro.Underfoot] > was || P.State == PainterState.Teased && P.Act == Micro.Underfoot; } yield return W(0.3f); ok |= P.State == PainterState.Teased && P.Act == Micro.Underfoot; if (!ok) { Cut(); if (MS.TimeRemaining < 25f) MS.DebugSetTimeRemaining(60f); }
            }
            Mark("hit " + ok + " left " + N.Left); yield return W(1f); yield return Over(4f); yield return W(1f); Cut();
        }

        static IEnumerator Scene(string s)
        {
            switch (s)
            {
                case "calm":
                    yield return Begin(1); yield return Until(() => P.State == PainterState.Work && P.work.Working && !P.work.OnFloor && P.work.Zone != null && P.work.Zone.Clean < 0.6f, 30f); yield return W(0.4f); back = 4f; Roll("calm1"); Mark("works"); yield return W(5f); Cut();
                    for (int i = 0; i < 120 * Fps && P.State != PainterState.Admire; i++) { if (P.work.Zone != null && P.work.Zone.Clean < 0.95f) P.work.Zone.ApplyWork(1f / Fps, 3f); yield return null; } Say("   he " + P.State + " at " + P.transform.position);
                    { Vector3 q = Near(P.transform.position, 2.8f, -P.transform.forward); Put(A, q, P.transform.position - q); } Roll("calm2"); Mark("admires " + P.State); yield return Hold(5f, t => a.Next.move = Vector2.up * (t > 1.8f && t < 3.2f ? 0.4f : 0f)); Mark("still " + P.State); break;
                case "foot": yield return Begin(4); yield return Working(); yield return Foot("foot", false); break;
                case "foot2": yield return Begin(4, -1f, 19); yield return Working(); yield return Foot("foot2", true); break;
                case "lace":
                {
                    yield return Begin(4); bool can = false; for (int k = 0; k < 110 && !can && R.Phase == CatsPhase.Playing; k++)
                    {
                        if (MS.TimeRemaining < 25f) MS.DebugSetTimeRemaining(60f);
                        yield return Until(() => P.State == PainterState.Work && P.work.Working && P.Speed < 0.3f, 3f); yield return W(0.1f); if (P.State != PainterState.Work || !P.work.Working || P.work.OnFloor || P.work.Zone == null || P.work.Zone.Clean > 0.7f) { yield return W(0.4f); if (P.work.Zone != null && P.work.Zone.Clean > 0.7f) P.work.GiveUp(); continue; }
                        foreach (float turn in new[] { 0f, 40f, -40f, 75f, -75f }) { Vector3 q = Near(P.transform.position, 0.5f, Quaternion.Euler(0f, turn, 0f) * -P.transform.forward); Put(A, q, P.transform.position - q); yield return W(0.25f); if (A.Paw.Toy is ToyLaces) { can = true; break; } }
                    }
                    if (!can) { Say("   no laces offered, he " + P.State + " teasable " + P.Teasable + " toy " + (A.Paw.Toy != null ? A.Paw.Toy.name : "-")); break; } { Vector3 f = P.transform.position, u = A.transform.position - f, side = Vector3.Cross(Vector3.up, u).normalized; float right = Physics.Raycast(f + Vector3.up * 0.5f, side, 1.6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest)) ? -1f : 1f; Vector3 eye = f + side * right * 1.25f + u * 1.1f + Vector3.up * 0.5f; fix = () => (eye, f + u * 0.45f + Vector3.up * 0.22f, 48f); }
                    Roll("lace"); a.Next.usePressed = true; Mark("tug " + (A.Paw.Toy != null ? A.Paw.Toy.name : "-")); yield return W(1.6f); Mark("loose " + N.Laces.Loose); Cut(); yield return Until(() => P.State == PainterState.Work, 8f);
                    P.body.Teleport(V(-6.6f, 0f, -1.5f), Quaternion.LookRotation(Vector3.right)); Put(A, V(-4.4f, 0.02f, -1.5f), Vector3.right); Before(Micro.Underfoot); A.GuiltUntil = Time.time + 9f; fix = () => (V(Mathf.Min(P.transform.position.x + 4.4f, 6f), 0.75f, -1.35f), P.transform.position + V(0f, 0.75f, 0f), 50f); Roll("lace2");
                    for (int i = 0; i < 8 * Fps && P.State != PainterState.Teased; i++) { a.Next.move = P.State == PainterState.Chase || i > Fps ? Vector2.up : Vector2.zero; A.GuiltUntil = Time.time + 3f; yield return null; } a.Next = default; Mark("trips " + P.State + " left " + N.Left); yield return W(0.4f); Mark("left " + N.Left); yield return Over(3f); break;
                }
                case "slipper":
                {
                    yield return Begin(4); yield return AtWall(); Before(Micro.Underfoot, Micro.Laces); Vector3 q = InSight(3.4f); Put(A, q, P.transform.position - q); Other = () => A.transform.position; back = 4.2f; face = 0.4f; Roll("slipper"); yield return W(0.4f); if (!Slipper.Coming(A)) Slipper.Throw(P, P.HeadPoint + (A.transform.position - P.transform.position).normalized * 0.35f, A, CatsConfig.I.hurlSpeed); Mark("thrown");
                    for (int i = 0; i < 1.4f * Fps && P.State != PainterState.Teased; i++) { foreach (float at in new[] { 0.27f, 0.43f, 0.6f }) if (i == Mathf.RoundToInt(at * Fps)) a.Next.usePressed = true; yield return null; } Mark("back " + P.State + " left " + N.Left + " raging " + Mischief.Raging); yield return W(5f); break;
                }
                case "shred":
                    yield return Begin(4, 1f); Put(A, V(-9.35f, 0.02f, 0.6f), Vector3.left); Put(B, V(9.0f, 3.05f, 0.28f), Vector3.back); subject = () => A.transform.position; back = 2.6f; for (int i = 0; i < 3; i++) M.Landed(new[] { Trick.Glue, Trick.Bell, Trick.Loaf }[i], A); Roll("shred", "ABDH"); yield return Hold(6f, t => { Claw(a, t); Claw(b, t + 0.7f); }); Mark("bar " + MS.GlobalProgress); yield return W(0.5f); break;
                case "rescue":
                {
                    yield return Begin(2, 0.85f); var X = Revenge.Instance; Vector3 at = V(1.6f, 3.06f, -1.2f); P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); Put(A, at + Vector3.right * 1.3f, Vector3.right); Put(B, V(-3f, 3.06f, -1f), Vector3.right); X.Force = Vow.Film; A.GuiltUntil = Time.time + 9f; foreach (var z in RenovationZone.All) if (z.WorldBounds.max.y < 3.1f) z.DebugCompleteAll();
                    Other = () => A.transform.position; bool put = false, taped = false, held = false; float free = 0f, limit = Time.time + 24f; Vector3 c = CatsConfig.I.filmAt;
                    while (Time.time < limit)
                    {
                        if (tape == null && (A.Held || P.State == PainterState.Chase && (A.transform.position - P.transform.position).magnitude < 4.5f || P.State == PainterState.Windup || P.State == PainterState.Grab)) Roll("rescue", "ABD");
                        if (!held && A.Held) { held = true; Mark("caught"); } if (!taped && P.State == PainterState.Taping) { taped = true; Mark("taping"); fix = () => (V(3.0f, 4.6f, 0.3f), V(4.4f, 4.0f, -2f), 55f); }
                        if (!put && X.Closed) { put = true; Mark("closed"); Put(B, c + Vector3.forward * 1.5f, Vector3.back); fix = () => (c + V(1.5f, 1.05f, 1.5f), c + V(0f, 0.45f, 0f), 52f); } if (put && free == 0f) { float d = (B.transform.position - c).magnitude; b.Next.move = d > 0.62f ? Vector2.up : Vector2.zero; b.Next.pawHeld = d < 0.8f; a.Next.pawHeld = false; if (X.Prisoner == null) { free = Time.time; Mark("free"); a.Next = b.Next = default; } }
                        if (free > 0f && Time.time - free > 2.5f) break; yield return null;
                    }
                    break;
                }
                case "phone":
                {
                    yield return Begin(3, 0.9f); var ph = BigPranks.Instance.Phone; P.body.Teleport(V(-6.2f, 0f, 1.4f), Quaternion.identity); Put(A, V(ph.Point.x + 0.1f, 0f, ph.Point.z - 0.62f), Vector3.forward); Wreck(B); yield return W(0.3f); Roll("phone", "ABDH"); yield return W(0.4f); a.Next.usePressed = true; Mark("rings"); fix = () => (ph.Point + V(1.3f, 0.35f, -1.3f), ph.Point + V(-0.3f, 0.1f, -0.2f), 55f);
                    yield return Until(() => ph.Lifted, 12f); Mark("lifted, raging " + Mischief.Raging); Put(A, V(-3.2f, 0.02f, -1.5f), Vector3.right); fix = () => (V(-0.1f, 1.75f, -1.75f), P.body.Head.position - Vector3.up * 0.15f, 48f); float bar = MS.GlobalProgress; yield return Hold(6f, t => { Claw(b, t); a.Next.innocent = t < 3f; }); Mark("bar " + bar + " -> " + MS.GlobalProgress); break;
                }
                case "bell":
                {
                    yield return Begin(1, 0.8f); yield return AtWall(); Vector3 btn = M.Bell.Point; Put(A, V(btn.x, 0f, btn.z + 0.32f), Vector3.back); Wreck(B); for (int k = 0; k < 240 && !(P.State == PainterState.Work && P.HasRoller && P.work.Working && !P.work.OnFloor && P.work.Zone != null && P.work.Zone.Clean < 0.72f && P.StateTime > 0.3f && (P.transform.position - btn).magnitude > 4f); k++) { if (MS.TimeRemaining < 25f) MS.DebugSetTimeRemaining(60f); if (k % 12 == 11 && (P.work.OnFloor || P.work.Zone != null && P.work.Zone.Clean > 0.72f)) P.work.GiveUp(); yield return W(0.25f); } Say("   he " + P.State + " roller " + P.HasRoller + " far " + (P.transform.position - btn).magnitude.ToString("0.0")); Put(A, V(btn.x, 0f, btn.z + 0.32f), Vector3.back); Wreck(B); yield return W(0.12f); subject = () => A.transform.position; back = 2.4f; Roll("bell", "ABDH"); yield return W(0.15f); a.Next.usePressed = true; Mark("rings"); yield return Until(() => P.State == PainterState.Answer, 6f); Mark("he " + P.State); subject = null; back = 3.6f; eyeSet = false;
                    float t0 = Time.time; bool open = false; for (int i = 0; i < 16 * Fps && P.State == PainterState.Answer; i++) { Claw(b, Time.time - t0); if (!open && P.ActStep == 3) { open = true; eyeSet = false; Mark("opens, nobody"); } yield return null; } a.Next = b.Next = default; Mark("over"); yield return W(0.6f); break;
                }
                case "bucket":
                {
                    yield return Begin(3, 0.85f); var K = CatToy.All.OfType<ToyBucket>().First(x => x.galleryDrop && x.High); if (!P.body.Sample(V(K.dropTarget.x, 0f, K.dropTarget.z), 1.5f, out var on)) { Say("no floor"); break; } P.body.Teleport(on, Quaternion.identity); Put(A, K.transform.position + Vector3.back * 0.4f, Vector3.forward); Wreck(B); yield return null; back = 3f; Roll("bucket", "ABD"); for (int i = 0; i < 0.6f * Fps; i++) { if (i % 3 == 0) P.body.Teleport(on, Quaternion.identity); yield return null; } K.Use(A); Mark("falls"); for (int i = 0; i < 3 * Fps && P.CurrentGag != Gag.Bucket; i++) { if (i % 3 == 0) P.body.Teleport(on, Quaternion.identity); yield return null; } Mark("on his head " + (P.CurrentGag == Gag.Bucket)); yield return Hold(4.5f, t => Claw(b, t)); break;
                }
                case "toss":
                {
                    yield return Begin(3, 0.85f); var H = CatsHouse.Instance; yield return Until(() => H.Loot != null && H.Loot.State == CatLoot.Where.Floor, 14f); var c = H.Loot; Say("   loot " + c.State + " " + c.transform.position); Vector3 off = LootSide(c); Put(A, c.transform.position + off * 1.9f, -off); { Vector3 q = Near(c.transform.position + off, 2.1f, Quaternion.Euler(0f, 90f, 0f) * off); Put(B, q, c.transform.position + off - q); } subject = () => A.transform.position; Other = () => B.transform.position; back = 3.2f; Roll("toss", "ABDH"); for (int i = 0; i < 1.2f * Fps && (A.transform.position - c.transform.position).magnitude > 0.62f; i++) { a.Next.move = Vector2.up * 0.8f; yield return null; } a.Next = default; Put(A, c.transform.position + off, -off); yield return W(0.2f);
                    a.Next.usePressed = true; Mark("takes, offer " + A.Paw.Current); yield return W(0.8f); a.Next.usePressed = true; Mark("throws"); yield return W(1f); Mark("with " + (c.Holder != null ? c.Holder.slot.ToString() : "nobody")); yield return Hold(2.5f, t => b.Next.move = new Vector2(0.15f, 1f)); break;
                }
                case "attic":
                {
                    yield return Begin(3, 0.85f); var H = CatsHouse.Instance; for (int i = 0; i < 3; i++) H.House.Show((Thing)i, true); yield return Until(() => H.Loot != null && H.Loot.State == CatLoot.Where.Floor, 14f); var c = H.Loot; Vector3 off = LootSide(c); Put(A, c.transform.position + off, -off); yield return W(0.4f); a.Next.usePressed = true; yield return W(0.6f); Say("   has it " + (A.Paw.Loot == c)); Put(A, H.HomeAt + Vector3.back * 1.5f, Vector3.forward); Put(B, H.House.Seat(1), Vector3.back); fix = () => (H.House.Eye, H.House.Look, 46f); HouseLamps.Focus = H.House.transform.position + Vector3.up;
                    Roll("attic", "AD"); for (int i = 0; i < 4 * Fps && !H.Home; i++) { a.Next.move = Vector2.up; yield return null; } a.Next = default; Mark("home " + H.Home); yield return W(1f); H.House.Show(Thing.Bucket, true); Mark("bed"); Put(A, H.House.Seat(0), Vector3.back); yield return W(3.5f); break;
                }
                case "gloat":
                    yield return Begin(4); yield return AtWall(); P.BecomeVictim(Gag.Glue, A); yield return W(0.8f); for (int i = 0; i < 2; i++) { Vector3 q = Near(P.transform.position, 1.3f, P.transform.forward + P.transform.right * (i == 0 ? 0.6f : -0.6f)); Put(R.cats[i], q, P.transform.position - q); } Other = () => (A.transform.position + B.transform.position) * 0.5f; back = 3.9f; face = 1.4f;
                    Roll("gloat", "ABD"); yield return W(0.4f); a.Next.meow = b.Next.meow = true; Mark("dance"); yield return W(1.7f);  yield return W(3f); Mark("left " + N.Left + " he " + P.State); break;
                case "tea":
                    yield return Begin(4); yield return Working(); Put(A, Near(N.Tea.transform.position, 0.6f, Vector3.back), N.Tea.transform.position - A.transform.position); fix = () => (N.Tea.transform.position + V(0.8f, 0.7f, -1.1f), N.Tea.Point, 46f); yield return W(0.2f); Roll("tea1"); yield return W(0.4f); a.Next.usePressed = true; Mark("dips"); yield return W(1.6f); Mark("dipped " + N.Tea.Dipped); Cut(); fix = null; Put(A, V(-8.5f, 3.08f, 2.2f), Vector3.right);
                    yield return Until(() => P.State == PainterState.Teased && P.Act == Micro.Tea, 40f); yield return Until(() => P.MicroStep == 1, 12f); Before(Micro.Gloat); back = 3f; face = 2.4f; lens = 50f; Roll("tea2"); Mark("drinks"); yield return Until(() => P.MicroStep == 2, 6f); Mark("fountain left " + N.Left); yield return Over(5f); yield return W(0.4f); break;
                case "photo":
                    yield return Begin(4); yield return AtWall(); for (int i = 0; i < 70 * Fps && !(P.State == PainterState.Teased && P.Act == Micro.Photo); i++) { if (P.State == PainterState.Work && P.work.Zone != null && P.work.Working && P.work.Zone.Clean < 0.95f) P.work.Zone.ApplyWork(1f / Fps, 3f); yield return null; } Say("   he " + P.State + " " + P.Act); Before(Micro.Gloat, Micro.Tea); { Vector3 at = P.transform.position + P.transform.forward * 0.8f, side = Near(at, 1.2f, P.transform.right); Put(A, side, at - side); back = 2.6f; Other = () => A.transform.position; Roll("photo", "ADH"); yield return W(0.5f); for (int i = 0; i < 1.2f * Fps && (A.transform.position - at).magnitude > 0.2f; i++) { a.Next.move = Vector2.up * 0.7f; yield return null; } Put(A, Near(at, 0.1f, Vector3.right), P.transform.position - at); a.Next.innocent = true; A.GuiltUntil = 0f; Mark("in the picture"); yield return Until(() => P.MicroStep >= 1 || P.State != PainterState.Teased, 4f); Mark("flash"); yield return W(3.5f); Mark("left " + N.Left + " album " + N.Photo.Album.Count); a.Next = default; } break;
                case "box":
                {
                    yield return Begin(4); yield return Working(); var c = N.Carton; Put(A, Near(c.transform.position, 0.7f, c.transform.forward), c.transform.position - A.transform.position); yield return W(0.3f); a.Next.usePressed = true; yield return W(0.6f); Say("   in " + (c.In == A)); for (int k = 0; k < 40; k++) { yield return AtWall(); if (P.Teasable && P.work.Zone != null && P.work.Zone.Clean < 0.6f) break; if (P.work.Zone != null && P.work.Zone.Clean >= 0.6f) P.work.GiveUp(); yield return W(0.4f); } Other = () => A.transform.position; back = 4.2f; face = -0.4f; Vector3 q = Near(P.transform.position, 2.9f, -P.transform.forward + P.transform.right * 0.4f); A.Teleport(q, Quaternion.LookRotation(P.transform.position - q)); A.cam.Snap(); Roll("box"); Mark("sneaks"); yield return Hold(1.4f, t => a.Next.move = Vector2.up * 0.5f);
                    for (int k = 0; k < 2 && c.In == A; k++) { int seen = c.Noticed; for (int i = 0; i < 3 * Fps && P.State != PainterState.Teased; i++) { if ((P.transform.position - A.transform.position).magnitude > 3.2f) { q = Near(P.transform.position, 2.3f, -P.transform.forward); A.Teleport(q, Quaternion.LookRotation(P.transform.position - q)); } P.body.FaceTo(A.transform.position, 700f); yield return null; } Mark("looks " + P.State + " noticed " + seen + "->" + c.Noticed); yield return Over(6f); Mark("turns away"); yield return Hold(1.4f, t => a.Next.move = Vector2.up * 0.6f); } break;
                }
                case "wrap":
                {
                    yield return Begin(4); yield return Working(); Vector3 m = N.Wrap.Middle; Put(A, m + Vector3.right * 0.9f, Vector3.left); fix = () => (m + V(1.1f, 0.9f, -1.3f), m + Vector3.up * 0.1f, 52f); Roll("wrap1"); for (int i = 0; i < 8 * Fps && P.State != PainterState.Teased; i++) { int k = i / Mathf.RoundToInt(0.45f * Fps); if (i % Mathf.RoundToInt(0.45f * Fps) == 0) Put(A, m + V(k % 2 == 0 ? 0.65f : -0.65f, 0f, -0.4f + 0.13f * k), k % 2 == 0 ? Vector3.left : Vector3.right); a.Next.move = Vector2.up; yield return null; } a.Next = default; Mark("popped, he " + P.State); Cut(); Put(A, m + V(1.4f, 0f, 0f), Vector3.left); A.GuiltUntil = 0f; yield return Until(() => P.MicroStep == 1, 9f);
                    fix = null; back = 2.3f; face = 2f; Roll("wrap2"); Mark("he pops"); yield return Until(() => P.MicroStep == 2, 7f); Mark("caught himself, left " + N.Left); yield return Over(5f); break;
                }
                case "radio":
                {
                    yield return Begin(4); yield return Working(); yield return Until(() => P.Teasable && (P.transform.position - N.Radio.transform.position).magnitude > 2.5f, 12f); var q = N.Radio.transform; Put(A, Near(q.position, 0.7f, q.forward), q.position - A.transform.position); A.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(q.position - A.transform.position, Vector3.up)); fix = () => (q.position + q.forward * 1.7f + Vector3.up * 0.8f + Vector3.right * 0.5f, N.Radio.Point, 50f); yield return W(0.2f); Before(Micro.Carton, Micro.Wrap); Roll("radio1"); yield return W(0.4f); a.Next.usePressed = true; Mark("paw"); yield return W(1.4f); Put(A, V(-8.5f, 3.08f, 2.2f), Vector3.right); fix = null; back = 2.6f; face = 2f; Cut(); Roll("radio2"); yield return Until(() => P.MicroStep == 2 && P.State == PainterState.Teased, 9f); Mark("again?! left " + N.Left); yield return Over(5f); break;
                }
                case "ride":
                    yield return Begin(4, 0.8f); yield return AtWall(); { Vector3 q = Near(P.transform.position, 2f, P.transform.right - P.transform.forward); Put(B, q, P.transform.position - q); } yield return Mount(); Say("   riding " + A.Riding); Before(Micro.Carton, Micro.Wrap, Micro.Radio); back = 3.4f; face = 1.4f; Roll("ride", "ABDH"); Mark("riding, left " + N.Left + " raging " + Mischief.Raging); yield return Hold(6.5f, t => { a.Next.move = t < 0.8f ? new Vector2(1f, -0.4f) : t < 3.5f ? Vector2.up : new Vector2(0.9f, 0.5f); b.Next.pawHeld = true; b.Next.move = new Vector2(Mathf.Sin(t * 2f) * 0.6f, 0.2f); }); Mark("went, still " + A.Riding); yield return Until(() => !A.Riding, 4f); Mark("thrown"); yield return W(1.2f); break;
                case "ladder":
                {
                    yield return Begin(3, 0.85f); var l = BigPranks.Instance.Ladder; P.body.Teleport(V(5.4f, 0f, 1.4f), Quaternion.identity); MS.DebugSetTimeRemaining(MS.Duration - 13f); yield return Until(() => P.UpThere, 16f); yield return W(0.8f); for (int i = 0; i < 2; i++) Put(R.cats[i], l.Point + V(0.45f, -0.22f, i * 0.3f - 0.1f), Vector3.left); yield return W(0.4f); fix = () => (l.transform.position + V(-3.0f, 1.2f, 0.7f), l.transform.position + Vector3.up * 1.0f, 60f);
                    Roll("ladder", "ABD"); yield return W(0.3f); a.Next.useHeld = b.Next.useHeld = true; Mark("push"); yield return Until(() => l.Done, 16f); Mark("done"); a.Next = b.Next = default; yield return W(2f); break;
                }
                case "verdict":
                {
                    yield return Begin(3, 0.42f); var H = CatsHouse.Instance; for (int i = 0; i < 3; i++) H.House.Show((Thing)i, true); yield return AtWall(); Wreck(A); { Vector3 q = InSight(2.6f); Put(B, q, P.transform.position - q); } R.Headless = false; MS.DebugSetTimeRemaining(3f); Other = () => B.transform.position; Roll("verdict", "ADH"); yield return Until(() => R.Phase != CatsPhase.Playing, 6f); Mark("bell"); yield return Until(() => R.finale.Verdict, 25f); Mark("verdict won " + R.CatsWon + " " + R.FinalPercent); yield return Until(() => R.Phase != CatsPhase.Finale, 14f); Mark("then " + R.Phase); Cut(); R.Headless = true; break;
                }
                case "sulk":
                    yield return Begin(4, 0.35f); yield return AtWall(); foreach (var t in new[] { Trick.Glue, Trick.Bell, Trick.Loaf }) M.Landed(t, A); back = 3.4f; face = 1f; Roll("sulk"); yield return Until(() => P.State == PainterState.Breakdown && P.ActStep == 5, 14f); Mark("sits " + P.State + "/" + P.ActStep);
                    { Vector3 g = P.transform.position, n = Vector3.ProjectOnPlane(-P.transform.forward, Vector3.up).normalized, s1 = Vector3.Cross(Vector3.up, n); for (int i = 0; i < 2; i++) { Vector3 q = g; q = g + n * 1.35f + s1 * (i == 0 ? 0.62f : 0.02f); Put(R.cats[i], q, n); } Vector3 m = (A.transform.position + B.transform.position) * 0.5f, at = m + n * 0.2f + Vector3.up * 0.55f; float room = Physics.SphereCast(m + Vector3.up * 0.5f, 0.12f, n, out var hit, 2.3f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? hit.distance : 2.3f; room = Mathf.Min(room, 1.55f); fix = () => (m + n * room + Vector3.up * 0.5f, m - n * 0.7f + Vector3.up * 0.62f - s1 * 0.1f, 58f); Say("   room " + room); }
                    Mark("two angels"); yield return Hold(5f, t => { a.Next.innocent = b.Next.innocent = true; a.Next.look = b.Next.look = Vector2.zero; }); break;
                default: Say("no such scene " + s); break;
            }
        }
    }
}
