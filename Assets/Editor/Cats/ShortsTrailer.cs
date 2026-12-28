using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public static partial class ShortsStudio
    {
        /// <summary>
        /// Trailer D: 43 seconds, upright, 18 scenes d01..d18. The game's own characters in front of a film wall that stands in the living room and can lose its paper by the metre.
        /// One scene = one order: bash Tools/TrailerD/film.sh d05 (0.3334 = draft, 1 = final with nine exposures), or the menu "Trailer D - Film" with Temp/TD/args.txt = "d05,d13 0.3334".
        /// Time in every scene is the time of the whole trailer; half a second of air is filmed on both sides. Plan: Trailer_D/task.md.txt, log: Recordings/Trailers/review.md.
        /// Nothing here depends on the shape of hat, moustache or overall: only on bones, on Head, Hand and Mouth, and on "Painter_Hat".
        /// </summary>
        static class TD
        {
            const string Key = "60sOfFun.TrailerD", Dir = "Temp/TD/", Raw = "Recordings/Trailers/", Art = "Tools/TrailerD/";
            const float Edge = 0.5f;

            // ================================================================== the machine
            [InitializeOnLoadMethod]
            static void Hook()
            {
                EditorApplication.playModeStateChanged += OnPlayD; double next = 0;
                EditorApplication.update += () =>
                {
                    if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + 0.5;
                    if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Dir + "go.txt")) return;
                    string go = File.ReadAllText(Dir + "go.txt").Trim(); File.Delete(Dir + "go.txt"); File.WriteAllText(Dir + "args.txt", go); FilmD();
                };
            }
            [MenuItem("Tools/60s of Fun/Cats/Trailer D - Film (Temp-TD-args)", priority = 191)]
            static void FilmD()
            {
                if (EditorApplication.isPlaying) return; Directory.CreateDirectory(Dir); Directory.CreateDirectory(Raw); File.Delete(Dir + "done.txt"); File.Delete(Dir + "log.txt");
                if (EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath)
                {
                    if (EditorSceneManager.GetActiveScene().isDirty) { File.WriteAllText(Dir + "done.txt", "another scene is open with unsaved changes"); return; }
                    EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsAtticScenePath);
                }
                SessionState.SetString(Key, File.ReadAllText(Dir + "args.txt").Trim()); EditorApplication.EnterPlaymode();
            }
            static void OnPlayD(PlayModeStateChange s)
            {
                string order = SessionState.GetString(Key, ""); if (order == "" || s != PlayModeStateChange.EnteredPlayMode) return; SessionState.SetString(Key, "");
                if (order.StartsWith("live")) { Live(); return; } Begin(order, () => { File.WriteAllText(Dir + "done.txt", "all done"); EditorApplication.ExitPlaymode(); });
            }

            // ---- "live": the editor stays in Play Mode and takes scenes compiled outside (Tools/TrailerD/hot.sh): seconds instead of two reloads of the whole project
            static Type hot;
            static void Live()
            {
                EditorApplication.isPaused = true; double next = 0; File.WriteAllText(Dir + "live.txt", "ready"); void Poll()
                {
                    if (!EditorApplication.isPlaying) { EditorApplication.update -= Poll; File.Delete(Dir + "live.txt"); return; } if (EditorApplication.timeSinceStartup < next || PlayModeRunner.Running) return; next = EditorApplication.timeSinceStartup + 0.2; if (!File.Exists(Dir + "hot.txt")) return;
                    string order = File.ReadAllText(Dir + "hot.txt").Trim(); File.Delete(Dir + "hot.txt"); const System.Reflection.BindingFlags st = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                    if (order == "exit") { EditorApplication.ExitPlaymode(); return; }
                    try { hot?.GetMethod("Strike", st).Invoke(null, null); hot = System.Reflection.Assembly.Load(File.ReadAllBytes(Dir + "Hot.dll")).GetType("SixtyFun.EditorTools.ShortsStudio+TD"); hot.GetMethod("Begin", st).Invoke(null, new object[] { order, (Action)(() => { EditorApplication.isPaused = true; File.WriteAllText(Dir + "done.txt", "all done"); }) }); }
                    catch (Exception e) { File.WriteAllText(Dir + "log.txt", e.ToString()); File.WriteAllText(Dir + "done.txt", "failed"); }
                }
                EditorApplication.update += Poll;
            }

            /// <summary>Order = "d05,d13 0.3334". All scenes are filmed in one Play Mode, the set is built anew for each.</summary>
            static void Begin(string order, Action done)
            {
                var a = order.Split(' '); var jobs = a[0].Split(','); scale = a.Length > 1 ? float.Parse(a[1], Inv) : 0.3334f; every = 1; Directory.CreateDirectory(Raw); File.Delete(Dir + "log.txt"); EditorApplication.isPaused = true;
                V2 = false; Fps = 30f; wide = false; W0 = 1080; H0 = 1920; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; AudioManager.OnPlayed += OnSfx; AudioListener.volume = 0f; CatsRound.Instance.Headless = true;
                langWas = PlayerPrefs.HasKey(LangPref) ? PlayerPrefs.GetInt(LangPref) : -1; Loc.Use(true); fixedWas = Time.fixedDeltaTime; Time.fixedDeltaTime = 1f / Fps; poses.Clear(); bool microWas = CatsConfig.I.micro; CatsConfig.I.micro = false;          // the little pranks of stage 8 stay out of the picture; in memory only, given back below
                PlayModeRunner.Run(Day_(jobs), () =>
                {
                    if (langWas < 0) PlayerPrefs.DeleteKey(LangPref); else PlayerPrefs.SetInt(LangPref, langWas); PlayerPrefs.Save(); CatsConfig.I.micro = microWas; Time.fixedDeltaTime = fixedWas; HouseLamps.Focus = null; Time.timeScale = 1f; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioManager.OnPlayed -= OnSfx; AudioListener.volume = 1f; done();
                }, 1f / Fps);
            }
            static IEnumerator Day_(string[] jobs) { foreach (var j in jobs) { job = j; log.Clear(); marks.Clear(); errors = 0; frame = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); UnityEngine.Random.InitState(7); yield return Set_(); rolling = false; CloseLenses(); File.WriteAllText(Raw + Name + "_marks.tsv", marks.ToString()); File.AppendAllText(Dir + "log.txt", job + " errors=" + errors + " frames=" + frame + " seconds=" + clock.Elapsed.TotalSeconds.ToString("0") + "\n" + log); if (j != jobs[jobs.Length - 1]) Strike(); } }
            static string Name => job.Substring(0, 3).ToUpper() + "_" + (job.Length > 3 ? job.Substring(3).ToUpper() : "A") + (scale > 0.9f ? "" : "_draft");
            /// <summary>Everything the last scene built goes away; the actors stay.</summary>
            static void Strike()
            {
                if (P != null) { foreach (var p in new[] { pA, pB, pP }) p?.Reset(); P.HatVisible(true); ShadowOnly(false); } foreach (var k in marks2) if (k.t != null) Object.DestroyImmediate(k.t.gameObject); foreach (var g in props) if (g != null) Object.DestroyImmediate(g); props.Clear(); marks2.Clear(); bits.Clear(); mine.Clear(); logo.Clear(); bolts.Clear(); motes.Clear(); wet[0] = wet[1] = null; punchAt = bumpAt = -9f; foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); if (cam != null) Object.DestroyImmediate(cam.gameObject); if (vol != null) Object.DestroyImmediate(vol.gameObject); fill = null; mean = null; tp1 = null; index[0] = index[1] = null; track.Clear(); wall = null; moOn = false;
            }

            static IEnumerator Set_()
            {
                R = CatsRound.Instance; P = R.painter; bool first = GameObject.Find("TD_Ready") == null;
                if (first) { yield return new PlayModeRunner.WaitSeconds(0.4f); R.Join(new Pad()); R.Join(new Pad()); R.Begin(); yield return null; yield return null; P.Script(true); }
                A = R.cats[0]; B = R.cats[1]; cam = new GameObject("FilmCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.03f; cam.farClipPlane = 60f; cam.allowHDR = true; cam.useOcclusionCulling = false; var game = R.cameras[0].GetComponent<Camera>().GetUniversalAdditionalCameraData(); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; d.volumeLayerMask = game.volumeLayerMask;
                foreach (var c in R.cameras) c.GetComponent<Camera>().enabled = false;
                vol = new GameObject("FilmVolume").AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 500f; for (int i = 0; i < 32; i++) if ((d.volumeLayerMask & (1 << i)) != 0) { vol.gameObject.layer = i; break; }
                vol.profile = ScriptableObject.CreateInstance<VolumeProfile>(); dof = vol.profile.Add<DepthOfField>(true); dof.mode.value = DepthOfFieldMode.Off; grade = vol.profile.Add<ColorAdjustments>(false); vig = vol.profile.Add<Vignette>(false);
                Cast(); Cast2(); Dye(B, new Color(1.42f, 1.18f, 1.20f), new Color(0.022f, 0.002f, 0.006f)); if (first) { HideHelpers(); Fresh(); new GameObject("TD_Ready"); } Away(A); Away(B); ManAway(); Stage(); yield return first ? new PlayModeRunner.WaitSeconds(1.5f) : new PlayModeRunner.WaitSeconds(0.3f);
                lips = new DrawnMouth(pP); lips.Off(); pP.Bone("Mouth").localScale = Vector3.one; Patch(); Look_();
                switch (job.Substring(0, 3)) { case "d00": yield return D00(); break; case "d01": yield return D01(); break; case "d05": yield return D05(); break; case "d13": yield return D13(); break; case "d14": yield return D1415(false); break; case "d15": yield return D1415(true); break; case "d18": yield return D1819(false); break; case "d19": yield return D1819(true); break; case "d02": yield return D02(); break; case "d03": yield return D03(); break; case "d04": yield return D04(); break; case "d06": yield return D06(); break; case "d07": yield return D07(); break; case "d08": yield return D08(); break; case "d09": yield return D09(); break; case "d10": yield return D10(); break; case "d11": yield return D11(); break; case "d12": yield return D12(); break; case "d16": yield return D16(); break; case "d17": yield return D17(); break; case "dxx": yield return Dxx(); break; default: log.AppendLine("no scene " + job); break; }
            }
            /// <summary>The second cat is wine red, not black: for the camera only.</summary>
static void Dye(PlayerCat c, Color k, Color glow) { var q = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Characters/M_Characters.mat").GetColor("_BaseColor"); foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in r.materials) if (m.HasProperty("_BaseColor")) { m.SetColor("_BaseColor", new Color(q.r * k.r, q.g * k.g, q.b * k.b, q.a)); m.SetColor("_EmissionColor", glow); } }

            /// <summary>Film from..to (seconds of the trailer) and half a second on each side. act: orders before the game's frame. after: props that hang on the finished pose. eye: the camera.</summary>
            static IEnumerator Roll(float from, float to, Action<float> act, Action<float> after, Action<float> eye, float edge = Edge, float early = -1f)
            {
                int w = Mathf.RoundToInt((Wide_ ? 1920 : 1080) * scale / 2f) * 2, h = Mathf.RoundToInt((Wide_ ? 1080 : 1920) * scale / 2f) * 2;
                if (lenses.Count == 0)
                {
                    var l = new Lens { id = 'D', w = w, h = h }; l.rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = Mathf.Max(4, CatsLab.Samples) }; l.read = new Texture2D(w, h, TextureFormat.RGB24, false);
                    var i = new System.Diagnostics.ProcessStartInfo(File.ReadAllText("Tools/Shorts/ffmpeg.txt").Trim(), "-y -v error -f rawvideo -pix_fmt rgb24 -s " + w + "x" + h + " -r 30 -i - -vf vflip -c:v libx264 -preset " + (scale > 0.9f ? "slow -crf 14" : "veryfast -crf 17") + " -pix_fmt yuv420p -color_range tv \"" + Path.GetFullPath(Raw + Name + ".mp4") + "\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
                    l.ff = System.Diagnostics.Process.Start(i); l.pipe = l.ff.StandardInput.BaseStream; lenses.Add(l);
                }
                rolling = true; foreach (var k in marks2) if (k.t != null) Object.DestroyImmediate(k.t.gameObject); marks2.Clear(); f0 = early >= 0f ? early : from - edge; int n = Mathf.RoundToInt((to + edge - f0) * Fps);        // early = the scene is played from here, but not filmed before from - edge
                for (int i = 0; i < n; i++)
                {
                    float t = now = f0 + i / Fps; if (i % 60 == 0) MatchStateController.Instance.DebugSetTimeRemaining(50f); bool shoot = t > from - edge - 0.5f / Fps; if (i == 0) eye(t); act?.Invoke(t); yield return null; Act(); if (noBrow) foreach (var q in new[] { "Brow.L", "Brow.R" }) pA.Bone(q).localScale = Vector3.zero; after?.Invoke(t); StepMouth(); wall?.Step(1f / Fps); eye(t); StepInk(); StepBolts(); Track(i == 0); if (shoot) Expose(lenses[0], shutter && scale > 0.9f); HouseLamps.Focus ??= St.W(0f, 0.4f, 1.5f); Rest(); frame++;
                }
                rolling = false;
            }
            static float f0;
            static void Cue(string s, float t) => marks.AppendLine(frame + "\t" + t.ToString("0.000", Inv) + "\t" + s);
            /// <summary>True on the one frame nearest to this moment.</summary>
            static bool On(float t, float when) => Mathf.Abs(t - when) < 0.5f / Fps - 0.0002f || Mathf.Abs(t - when + 0.5f / Fps) < 0.0002f;

            // ================================================================== the film wall
            /// <summary>Origin = the foot of the film wall, looking into the room. side = right on the screen, near = towards the camera. A point (x, y, z) of previz_tracks.json is T(x, y, z).</summary>
            static readonly Set St = new Set(-9.05f, 0f, 2.40f, 90f);
            static Vector3 T(float x, float y, float z) => St.W(-x, z, y);
            const float Hw = 2.35f, Half = 2.40f, Tile = Hw * 1024f / 1560f * 1.06f;
            static GameObject set; static Material mPaper, mBack, mBrick, mCream, mGreen; static Film wall;
            static Material Matt(Color c, Texture tex = null) { var m = Toon(c, tex); m.SetShaderPassEnabled("SRPDefaultUnlit", false); m.SetFloat("_SpecStrength", 0f); m.SetFloat("_RimStrength", 0f); return m; }
            static Texture2D Own(string f) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(File.ReadAllBytes(Art + f)); t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 8; return t; }
            static readonly List<Renderer> hidden = new List<Renderer>(); static void Hide_(Renderer r) { r.enabled = false; hidden.Add(r); }
            static void Stage()
            {
                bool far = job.StartsWith("d12") || job.StartsWith("d09");
                Lit(Living); Fill(0.55f); Lamps(); var box = new Bounds(V(-6.4f, 1.42f, 2.4f), V(5.5f, 2.80f, 4.86f));
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (!r.enabled || !box.Contains(b.center) || (b.size.x > 3.4f && b.size.z > 3.4f) || b.size.x > 5.2f || b.size.z > 4.6f || r.GetComponentInParent<PlayerCat>() != null || r.GetComponentInParent<PainterBrain>() != null) continue; if (far && b.center.x > -5.6f) continue; Hide_(r); } foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.bounds.max.y < 0.20f && r.bounds.min.y > -0.05f && box.Contains(r.bounds.center + Vector3.up * 0.1f)) { log.AppendLine("floor " + r.name + " " + r.bounds); if (!r.name.StartsWith("Skin") && !r.name.Contains("Floor") && !(far && r.bounds.center.x > -5.6f)) Hide_(r); }
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("SM_") && r.bounds.center.x < -8.3f && r.bounds.center.y < 2.8f && r.bounds.center.z > -0.1f) Hide_(r);
                foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (box.Contains(ps.transform.position) && !ps.transform.root.name.StartsWith("VFX_") && !ps.name.StartsWith("VFX_") && (ps.transform.parent == null || !ps.transform.parent.name.StartsWith("VFX_"))) ps.gameObject.SetActive(false);          // not the pool of dust and puffs: the scenes play it
                set = new GameObject("FilmWall"); set.transform.SetPositionAndRotation(St.at, Quaternion.Euler(0f, St.yaw, 0f)); props.Add(set);
                mPaper = Matt(new Color(2.05f, 2.05f, 1.95f), Look("T_Living_Fresh")); mBack = Matt(new Color(0.98f, 0.95f, 0.90f), Own("back.png")); mBrick = Matt(new Color(1.0f, 0.98f, 0.96f), Own("brick.png")); mCream = Toon(new Color(0.90f, 0.85f, 0.74f)); mGreen = Matt(new Color(0.20f, 0.38f, 0.34f));
                Prim(PrimitiveType.Quad, set.transform, V(0f, 2.55f, -0.62f), V(4.8f, 0.9f, 1f), Matt(new Color(0.20f, 0.15f, 0.17f)), Quaternion.Euler(0f, 180f, 0f)); var q = Prim(PrimitiveType.Quad, set.transform, V(0f, Hw * 0.5f, 0f), V(Half * 2f, Hw, 1f), mBrick, Quaternion.Euler(0f, 180f, 0f)); mBrick.SetTextureScale("_BaseMap", new Vector2(Half * 2f / 5.2f, Hw / 2.6f));
                Prim(PrimitiveType.Cube, set.transform, V(0f, Hw * 0.5f, -0.08f), V(Half * 2f, Hw, 0.15f), Toon(new Color(0.33f, 0.22f, 0.20f)));
                Prim(PrimitiveType.Cube, set.transform, V(0f, Hw + 0.030f, -0.03f), V(Half * 2f, 0.075f, 0.24f), mCream); Prim(PrimitiveType.Cube, set.transform, V(0f, Hw - 0.018f, 0.012f), V(Half * 2f, 0.036f, 0.05f), mCream);
                if (Wide_)          // the room has no wall on the right: the tall picture never saw it
                {
                    var up = Matt(new Color(1.15f, 1.15f, 1.12f), Look("T_Living_Fresh")); up.SetTextureScale("_BaseMap", new Vector2(4.9f / Tile, 1f)); Prim(PrimitiveType.Quad, set.transform, V(-Half, Hw * 0.5f, 2.45f), V(4.9f, Hw, 1f), up, Quaternion.Euler(0f, -90f, 0f)); Prim(PrimitiveType.Cube, set.transform, V(-Half - 0.06f, Hw * 0.5f, 2.45f), V(0.10f, Hw, 4.9f), Toon(new Color(0.33f, 0.22f, 0.20f)));
                    Prim(PrimitiveType.Cube, set.transform, V(-Half, 0.46f, 2.45f), V(0.05f, 0.92f, 4.9f), Matt(new Color(0.10f, 0.22f, 0.33f))); Prim(PrimitiveType.Cube, set.transform, V(-Half, 0.93f, 2.45f), V(0.09f, 0.045f, 4.9f), Matt(new Color(0.30f, 0.45f, 0.58f))); Prim(PrimitiveType.Cube, set.transform, V(-Half, 0.06f, 2.45f), V(0.08f, 0.12f, 4.9f), Matt(new Color(0.30f, 0.45f, 0.58f))); Prim(PrimitiveType.Cube, set.transform, V(-Half, Hw + 0.03f, 2.45f), V(0.24f, 0.075f, 4.9f), mCream); Prim(PrimitiveType.Cube, set.transform, V(-Half - 0.02f, Hw + 0.76f, 2.1f), V(0.16f, 1.4f, 6.0f), Matt(new Color(0.20f, 0.15f, 0.17f)));
                }
                Prim(PrimitiveType.Cube, set.transform, V(0f, 0.060f, 0.010f), V(Half * 2f, 0.12f, 0.030f), mCream); Prim(PrimitiveType.Cube, set.transform, V(0f, 0.122f, 0.008f), V(Half * 2f, 0.018f, 0.042f), mCream);
            }
            /// <summary>The set has its own light: a warm key from the upper left with soft shadows, a cool one from the right without. The lamps of the room are off.</summary>
            static Light key, cool;
            static void Lamps()
            {
                foreach (var h in Object.FindObjectsByType<HouseLamps>(FindObjectsSortMode.None)) h.enabled = false; var room = new Bounds(V(-6.7f, 1.4f, 2.4f), V(7.4f, 3.4f, 5.6f)); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.intensity = 0f; else if (l != fill && room.Contains(l.transform.position)) l.enabled = false;
                key = Lamp_("Key", St.W(-1.7f, 2.66f, 4.7f), St.W(0.1f, 0.95f, 0.2f), 78f, 14f, new Color(1f, 0.89f, 0.74f), true); cool = Lamp_("Cool", St.W(2.0f, 2.1f, 4.4f), St.W(-0.2f, 1.0f, 0.4f), 115f, 4.2f, new Color(0.80f, 0.87f, 1f), false);
            }
            static Light Lamp_(string n, Vector3 at, Vector3 to, float angle, float power, Color c, bool shadow) { var l = Group(n, at).AddComponent<Light>(); l.transform.rotation = Quaternion.LookRotation(to - at); l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.42f; l.range = 14f; l.intensity = power; l.color = c; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.72f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.3f; return l; }
            static readonly List<GameObject> logo = new List<GameObject>();
            /// <summary>The name of the game, painted on the bricks under the paper.</summary>
            static void Logo(float up = 1.66f, float width = 1.86f)
            {
                foreach (var (f, w, h, y) in new[] { ("logo_not.png", 498f, 291f, 0.30f), ("logo_meow.png", 942f, 427f, -0.21f) }) { float k = width / 942f; var tex = Own(f); tex.wrapMode = TextureWrapMode.Clamp; var m = Matt(new Color(1.12f, 1.10f, 1.06f), tex); var g = Prim(PrimitiveType.Quad, set.transform, V(0f, up + y * width / 1.86f, 0.0022f), V(w * k, h * k, 1f), Paint(tex), Quaternion.Euler(0f, 180f, 0f)); logo.Add(g); }
            }
            static Material Paint(Texture2D tex) { var m = Flat(tex, new Color(1.12f, 1.09f, 1.05f)); m.renderQueue = 2460; return m; }

            static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 311.7f) * 43758.547f, 1f);
            static float Rough(float y, float seed) { float a = 0f, amp = 1f, fr = 7f; for (int i = 0; i < 3; i++) { float q = y * fr + seed * 13.7f, k = Mathf.Floor(q); a += amp * (Mathf.Lerp(Hash(k + seed), Hash(k + 1f + seed), q - k) - 0.5f); amp *= 0.55f; fr *= 2.7f; } return a; }

            /// <summary>A grid of points seen from both sides: pattern on the face, cream on the back.</summary>
            class Sheet
            {
                public readonly int nu, nv; public readonly Vector3[] p; public readonly Vector2[] uv; readonly Vector3[] v, n; readonly Vector2[] u2; readonly Mesh m; public readonly GameObject g;
                public Sheet(string name, int nu, int nv, Transform parent, Material face, Material back)
                {
                    this.nu = nu; this.nv = nv; int c = (nu + 1) * (nv + 1); p = new Vector3[c]; uv = new Vector2[c]; v = new Vector3[c * 2]; n = new Vector3[c * 2]; u2 = new Vector2[c * 2]; m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.MarkDynamic(); var a = new List<int>(); var b = new List<int>();
                    for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int k = j * (nu + 1) + i, w = nu + 1; a.AddRange(new[] { k, k + w, k + 1, k + 1, k + w, k + w + 1 }); b.AddRange(new[] { c + k, c + k + 1, c + k + w, c + k + 1, c + k + w + 1, c + k + w }); }
                    m.vertices = v; m.subMeshCount = 2; m.SetTriangles(a, 0); m.SetTriangles(b, 1); g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { face, back }; if (parent != null) g.transform.SetParent(parent, false); props.Add(g);
                }
                public void Push()
                {
                    int w = nu + 1, c = p.Length; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { int k = j * w + i; Vector3 du = p[j * w + Mathf.Min(nu, i + 1)] - p[j * w + Mathf.Max(0, i - 1)], dv = p[Mathf.Min(nv, j + 1) * w + i] - p[Mathf.Max(0, j - 1) * w + i]; var q = Vector3.Cross(dv, du).normalized; if (q == Vector3.zero) q = Vector3.forward; v[k] = v[c + k] = p[k]; n[k] = q; n[c + k] = -q; u2[k] = u2[c + k] = uv[k]; }
                    m.vertices = v; m.normals = n; m.uv = u2; m.RecalculateBounds();
                }
            }

            /// <summary>Wallpaper in strips. top[i] = how high strip i still sticks to the wall; what came off hangs over the fold, cream side out, and piles up on the floor.</summary>
            class Film
            {
                public readonly float[] x, top, was, keep, swing, vs, wind; public readonly bool[] gone; readonly Sheet[] s; readonly Sheet[] rim; public float time; const int A_ = 34, F_ = 8, H_ = 34;
                public Film(params float[] edges)
                {
                    x = edges; int n = edges.Length - 1; top = Enumerable.Repeat(Hw, n).ToArray(); was = Enumerable.Repeat(Hw, n).ToArray(); keep = Enumerable.Repeat(9f, n).ToArray(); swing = new float[n]; vs = new float[n]; wind = new float[n]; gone = new bool[n]; s = new Sheet[n]; rim = new Sheet[n + 1];
                    for (int i = 0; i < n; i++) s[i] = new Sheet("Strip" + i, 10, A_ + F_ + H_, set.transform, mPaper, mBack); for (int i = 0; i <= n; i++) rim[i] = new Sheet("Rim" + i, 1, 60, set.transform, mBack, mBack); Step(0f);
                }
                public float Side(int i, float y) => x[i] + (i == 0 || i == x.Length - 1 ? 0f : 0.052f * Rough(y, i * 3.1f + 1f));
                public int At(float side) { for (int i = 0; i < top.Length; i++) if (side < x[i + 1]) return i; return top.Length - 1; }
                /// <summary>Peel strip i down to this height.</summary>
                public void Peel(int i, float y) => top[i] = Mathf.Min(top[i], Mathf.Max(0.02f, y));
                public void Snap() { for (int i = 0; i < top.Length; i++) { was[i] = top[i]; swing[i] = vs[i] = 0f; } }
                public void Step(float dt)
                {
                    time += dt; for (int i = 0; i < top.Length; i++)
                    {
                        float vel = dt > 0f ? (was[i] - top[i]) / dt : 0f; was[i] = top[i]; for (int k = 0; k < 4 && dt > 0f; k++) { float h = dt / 4f; vs[i] += (-(swing[i] - Mathf.Min(0.34f, vel * 0.13f) - wind[i]) * 90f - vs[i] * 9f) * h; swing[i] += vs[i] * h; }
                        Build(i);
                    }
                    for (int i = 0; i < rim.Length; i++)
                    {
                        float a = i == 0 ? Hw : top[i - 1], b = i == top.Length ? Hw : top[i]; if (i > 0 && gone[i - 1]) a = 0.02f; if (i < top.Length && gone[i]) b = 0.02f; bool show = Mathf.Abs(a - b) > 0.02f && i > 0 && i < top.Length; rim[i].g.SetActive(show); if (!show) continue; float lo = Mathf.Min(a, b), hi = Mathf.Max(a, b), dir = a < b ? -1f : 1f; var r = rim[i];
                        for (int j = 0; j <= r.nv; j++) { float y = Mathf.Lerp(lo, hi, j / (float)r.nv), e = Side(i, y), w = 0.012f + 0.045f * Mathf.Abs(Rough(y * 1.7f, i * 5.3f + 9f)); r.p[j * 2] = V(-(e - 0.004f), y, 0.004f); r.p[j * 2 + 1] = V(-(e + 0.004f), y, 0.004f); if (dir < 0f) r.p[j * 2].x = -(e - w); else r.p[j * 2 + 1].x = -(e + w); r.uv[j * 2] = new Vector2(0f, y); r.uv[j * 2 + 1] = new Vector2(0.05f, y); }
                        r.Push();
                    }
                }
                void Build(int i)
                {
                    var q = s[i]; q.g.SetActive(!gone[i]); if (gone[i]) return; float p = top[i], free = Mathf.Min(Hw - p, keep[i]), r = 0.034f + 0.014f * Mathf.Sin(i * 2.1f), sw = swing[i];
                    for (int j = 0; j <= q.nv; j++) for (int c = 0; c <= q.nu; c++)
                    {
                        float u = c / (float)q.nu, jag = free < 0.03f ? 0f : Mathf.Min(free * 0.5f, 0.03f + 0.085f * Mathf.Abs(Rough(u * 0.9f, i * 7.7f + 2f))), L = Mathf.Max(0f, free - jag), arc = Mathf.PI * r, a = j <= A_ ? 0f : j <= A_ + F_ ? Mathf.Min(L, arc) * (j - A_) / F_ : L <= arc ? L : Mathf.Lerp(arc, L, (j - A_ - F_) / (float)H_);
                        float mat = j <= A_ ? p * j / A_ : p + a, sx = Mathf.LerpUnclamped(Side(i, mat) - (a > 0f || p < Hw ? 0.0015f : 0.007f), Side(i + 1, mat) + (a > 0f || p < Hw ? 0.0015f : 0.007f), u), y, z;
                        if (a <= 0f) { y = mat; z = 0.0065f; }
                        else if (a < arc) { float k = a / r; y = p + r * Mathf.Sin(k); z = 0.0065f + r * (1f - Mathf.Cos(k)); }
                        else
                        {
                            float d = a - arc, side = (u - 0.5f) * 2f; float bow = sw * d * (1.15f - 0.35f * d) + (0.010f + 0.05f * Mathf.Abs(sw)) * Mathf.Sin(d * 8.5f - time * 9f + i) * Mathf.Min(1f, d * 4f) + 0.012f * Mathf.Sin(u * 9f + i * 2f + d * 2f) * Mathf.Min(1f, d * 5f) + 0.03f * side * side * Mathf.Min(1f, d * 2f);
                            float fall = Mathf.Sqrt(Mathf.Max(0f, 1f - sw * sw)); y = p - d * fall; z = 0.0065f + 2f * r + bow; sx += 0.014f * Mathf.Sin(d * 5f + time * 2.3f + i) * Mathf.Min(1f, d * 2f);
                            if (y < 0.022f) { float e = 0.022f - y; float fold = 0.50f; z += Mathf.Min(e, 0.10f) * 0.6f + fold * e * (0.85f + 0.3f * Hash(i * 3.3f)); y = 0.022f + 0.052f * Mathf.Abs(Mathf.Sin(e * (9f + 2f * Hash(i))) * Mathf.Exp(-e * 0.12f)) + 0.018f * Mathf.Abs(Mathf.Sin(u * 7f + e * 5f + i)); sx += 0.05f * Mathf.Sin(e * 4f + i * 1.7f) * Mathf.Min(1f, e * 2f); }
                        }
                        int id = j * (q.nu + 1) + c; q.p[id] = V(-sx, y, z); q.uv[id] = new Vector2(sx / Tile + 0.07f, mat / Hw);
                    }
                    q.Push();
                }
                /// <summary>Where the fold of the strip is, in the world.</summary>
                public Vector3 Fold(int i, float u = 0.5f, float near = 0.05f) => St.W(Mathf.Lerp(x[i], x[i + 1], u), top[i], near);
            }

            /// <summary>Seen from the side the drawn brows stand off the cat's head like little horns: such shots go without them.</summary>
            static bool noBrow; static void Brows(bool on) { noBrow = !on; if (on) foreach (var q in new[] { "Brow.L", "Brow.R" }) pA.Bone(q).localScale = Vector3.one; }
            /// <summary>He is there, but only his shadow is filmed.</summary>
            static void ShadowOnly(bool on) { foreach (var r in P.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; }

            // ================================================================== characters: repairs and little helpers
            /// <summary>The black triangles on the overall are not holes: a few faces reach past the edge of their island in T_Characters.png, into the unpainted black. The film uses a copy where the paint goes on past the edge (Tools/TrailerD/fix_skin.py).</summary>
            static void Patch()
            {
                // when he lifts his chin there is nothing between head and collar: a neck, seen only there
                { Transform h = pP.Bone("Head"), c = pP.Bone("Chest"); if (h.Find("FilmNeck") == null && c.Find("FilmNeck") == null) { var m = Toon(new Color(0.98f, 0.66f, 0.48f)); m.SetFloat("_Hero", 1f); m.SetShaderPassEnabled("SRPDefaultUnlit", false); var g = Prim(PrimitiveType.Sphere, null, h.position + Vector3.down * 0.03f, V(0.34f, 0.26f, 0.30f), m); g.name = "FilmNeck"; g.transform.SetParent(c, true); log.AppendLine("neck at " + (h.position - c.position)); } }
                if (!File.Exists(Art + "skin.png")) return; var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); tex.LoadImage(File.ReadAllBytes(Art + "skin.png")); tex.anisoLevel = 8; tex.name = "FilmSkin";
                foreach (var who in new[] { A.transform, B.transform, P.transform }) foreach (var r in who.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.materials) if (m.HasProperty("_BaseMap") && r.name.EndsWith("_Body")) { bool he = r.transform.IsChildOf(P.transform); m.SetTexture("_BaseMap", he ? Own_(tex) : tex); if (he) m.SetFloat("_Cull", 0f); }
            }
            /// <summary>All three share one picture, and a few faces of the painter lie over a cat's patch of it: maroon and orange specks on his shirt. He gets a copy where those spots take the colour of the faces around them.</summary>
            static Texture2D own_; static Texture2D Own_(Texture2D src)
            {
                if (own_ != null) return own_; int W = src.width, H = src.height; var px = src.GetPixels32(); var cat = new bool[W * H]; int fixedFaces = 0;
                void Fill(Vector2 a, Vector2 b, Vector2 c, float grow, Action<int> on) { a.Scale(V(W, H, 0f)); b.Scale(V(W, H, 0f)); c.Scale(V(W, H, 0f)); float ar = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (ar < 0f) { var q = b; b = c; c = q; ar = -ar; } if (ar < 1e-4f) return; float E(Vector2 p, Vector2 q, float x, float y) => ((q.x - p.x) * (y - p.y) - (q.y - p.y) * (x - p.x)) / Mathf.Max(1e-4f, (q - p).magnitude); int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - grow), x1 = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + grow), y0 = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - grow), y1 = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + grow); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (E(a, b, x + 0.5f, y + 0.5f) >= -grow && E(b, c, x + 0.5f, y + 0.5f) >= -grow && E(c, a, x + 0.5f, y + 0.5f) >= -grow) on(((y % H + H) % H) * W + (x % W + W) % W); }
                foreach (var who in new[] { A.transform, B.transform }) foreach (var r in who.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.EndsWith("_Body")) { var uv = r.sharedMesh.uv; var t = r.sharedMesh.triangles; for (int i = 0; i < t.Length; i += 3) Fill(uv[t[i]], uv[t[i + 1]], uv[t[i + 2]], 1.5f, k => cat[k] = true); }
                var body = P.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Painter_Body").sharedMesh; var u = body.uv; var tr = body.triangles; var v = body.vertices; int n = tr.Length / 3; var col = new Vector3[n]; var near = new Dictionary<Vector3Int, List<int>>(); Vector3Int Key(int q) => Vector3Int.RoundToInt(v[q] * 5000f);
                for (int i = 0; i < n; i++) { Vector2 c = (u[tr[i * 3]] + u[tr[i * 3 + 1]] + u[tr[i * 3 + 2]]) / 3f; var p = px[Mathf.Clamp((int)(c.y * H), 0, H - 1) * W + Mathf.Clamp((int)(c.x * W), 0, W - 1)]; col[i] = V(p.r, p.g, p.b) / 255f; for (int q = 0; q < 3; q++) { var k = Key(tr[i * 3 + q]); if (!near.TryGetValue(k, out var l)) near[k] = l = new List<int>(); l.Add(i); } }
                var outp = (Color32[])px.Clone(); for (int i = 0; i < n; i++) { var ns = new HashSet<int>(); for (int q = 0; q < 3; q++) foreach (int o in near[Key(tr[i * 3 + q])]) if (o != i) ns.Add(o); if (ns.Count < 3) continue; Vector3 best = ns.Select(o => col[o]).OrderBy(c => ns.Sum(o => (col[o] - c).magnitude)).First(); if (ns.Count(o => (col[o] - best).magnitude < 0.25f) < ns.Count * 0.5f) continue; bool hit = false; Color32 paint = new Color(best.x, best.y, best.z); Fill(u[tr[i * 3]], u[tr[i * 3 + 1]], u[tr[i * 3 + 2]], 1.2f, k => { if (!cat[k]) return; var p = px[k]; if ((V(p.r, p.g, p.b) / 255f - best).magnitude > 0.28f) { outp[k] = paint; hit = true; } }); if (hit) fixedFaces++; }
                // the hidden parts under his clothes are maroon and look out of every fold: they take the colour of what they grow out of, skin or shirt
                bool Hidden(Color32 p) => p.r > 25 && p.r < 190 && p.g < 80 && p.r > p.g * 1.25f && p.b >= p.g * 0.95f; int lined = 0; var bad = col.Select(c => Hidden(new Color(c.x, c.y, c.z))).ToArray(); for (int round = 0; round < 40 && bad.Any(b => b); round++) { var next = new List<(int, Vector3)>(); for (int i = 0; i < n; i++) if (bad[i]) { var ok = new List<Vector3>(); for (int q = 0; q < 3; q++) foreach (int o in near[Key(tr[i * 3 + q])]) if (!bad[o]) ok.Add(col[o]); if (ok.Count > 0) next.Add((i, ok.OrderBy(c => ok.Sum(o => (o - c).magnitude)).First())); } if (next.Count == 0) break; foreach (var (i, c) in next) { col[i] = c; bad[i] = false; } } for (int i = 0; i < n; i++) { Color32 paint = bad[i] ? new Color32(240, 226, 188, 255) : (Color32)new Color(col[i].x, col[i].y, col[i].z); Fill(u[tr[i * 3]], u[tr[i * 3 + 1]], u[tr[i * 3 + 2]], 1.2f, k => { if (Hidden(px[k])) { outp[k] = paint; lined++; } }); } log.AppendLine("hidden pixels " + lined);
                own_ = new Texture2D(W, H, TextureFormat.RGBA32, true); own_.SetPixels32(outp); own_.Apply(); own_.anisoLevel = 8; own_.name = "FilmSkinPainter"; log.AppendLine($"skin: {fixedFaces} faces of {n} repaired"); File.WriteAllBytes("Temp/TD/skin_painter.png", own_.EncodeToPNG()); return own_;
            }
            /// <summary>A forefinger that cannot be taken for another one: it grows at the thumb's edge of the glove, and the thumb stands off. Fist and thumb are the glove's own.</summary>
            static readonly GameObject[] index = new GameObject[2];
            static void Index(char side, bool on)
            {
                int k = side == 'L' ? 0 : 1; pP.Hand(side, on ? "thumb" : "fist"); if (!on) { if (index[k] != null) index[k].SetActive(false); return; } if (index[k] != null) { index[k].SetActive(true); return; }
                Transform h = pP.Bone("Hand." + side), f = pP.Bone("Fingers." + side), t = pP.Bone("Thumb." + side); Vector3 a = h.InverseTransformPoint(f.position), b = h.InverseTransformPoint(t.position), ax = a.normalized, sd = (b - ax * Vector3.Dot(b, ax)).normalized; float u = 1f / h.lossyScale.x; var g = index[k] = new GameObject("Forefinger"); props.Add(g); g.transform.SetParent(h, false); g.transform.localPosition = a + sd * 0.088f * u - ax * 0.012f * u; g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (ax + sd * 0.30f).normalized); g.transform.localScale = Vector3.one * u;
                var m = Toon(new Color(0.36f, 0.80f, 0.53f)); m.SetFloat("_Hero", 1f); Form(Finger(), g.transform, Vector3.zero, Vector3.one, m);
            }
            /// <summary>One piece: a soft tube with a round tip, slightly thicker at the root.</summary>
            static Mesh Finger() { const int N = 18, M = 14; const float L = 0.185f; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= M; j++) { float q = j / (float)M, y = L * q, rr = q < 0.8f ? Mathf.Lerp(0.040f, 0.034f, q / 0.8f) : 0.034f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((q - 0.8f) / 0.2f, 2f))); for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; v.Add(new Vector3(rr * Mathf.Cos(a), y, rr * Mathf.Sin(a))); if (i < N && j < M) { int k = j * (N + 1) + i; t.AddRange(new[] { k, k + N + 1, k + 1, k + 1, k + N + 1, k + N + 2 }); } } } var m = new Mesh { vertices = v.ToArray(), triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }

            // the painter's drawn mouth, eased from shape to shape: width, opening, curve
            static Vector3 mo = V(0.06f, 0.012f, 0f), moTo = V(0.06f, 0.012f, 0f); static float moTeeth, moSpeed = 0.4f; static bool moOn;
            static void Lips3(float w, float open, float curve, float teeth = 0f, float speed = 0.4f) { moTo = V(w, open, curve); moTeeth = teeth; moSpeed = speed; moOn = true; }
            static void StepMouth() { if (!moOn) return; mo = Vector3.Lerp(mo, moTo, moSpeed); lips.Set(mo.x, mo.y, mo.z, 0f, moTeeth, 0f, mo.y > 0.04f ? 0.45f : 0f); }

            static void Look_() { Day(); grade.active = vig.active = true; grade.saturation.Override(13f); grade.contrast.Override(11f); grade.postExposure.Override(0.22f); vig.color.Override(new Color(0.05f, 0.02f, 0.06f)); vig.intensity.Override(0.24f); }

            // ================================================================== tools of the director
            /// <summary>Value at t between keys (time, value, time, value...), eased on both ends.</summary>
            static float K(float t, params float[] k) { if (t <= k[0]) return k[1]; for (int i = 2; i < k.Length; i += 2) if (t < k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k[i - 2], k[i], t))); return k[k.Length - 1]; }
            /// <summary>From a to b, faster and faster.</summary>
            static float Fall(float t, float a, float b, float p = 1.8f) => Mathf.Pow(Mathf.Clamp01(Mathf.InverseLerp(a, b, t)), p);
            /// <summary>A living hand holds the camera: a few tenths of a degree.</summary>
            static void Hand_(float t, float deg) { cam.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t * 1.1f, 3f) - 0.5f) * 2f * deg, (Mathf.PerlinNoise(7f, t * 0.9f) - 0.5f) * 2f * deg, (Mathf.PerlinNoise(t * 0.8f, 11f) - 0.5f) * deg); }
            static float bumpAt = -9f, bumpBy; static void Bump(float t, float deg) { bumpAt = t; bumpBy = deg; }
            /// <summary>The camera shudders after a hit and settles in a third of a second.</summary>
            static void Shudder(float t) { float a = t - bumpAt; if (a < 0f || a > 0.6f) return; float k = bumpBy * Mathf.Exp(-a * 9f); cam.transform.rotation *= Quaternion.Euler(k * Mathf.Sin(a * 62f + 0.6f), k * 0.5f * Mathf.Sin(a * 47f), k * 0.35f * Mathf.Sin(a * 53f)); }
            /// <summary>"d05w" = the same play for a lying screen. The camera stands where it stood; the picture takes a part of the tall one: how much of its height, and where the middle of that part is (0 = top).</summary>
            static bool Wide_ => job.EndsWith("w"); static float now;
            static readonly Dictionary<string, (float part, float mid)> Lying = new Dictionary<string, (float, float)> { ["d01"] = (0.80f, 0.50f), ["d02"] = (0.86f, 0.52f), ["d03"] = (0.84f, 0.53f), ["d04"] = (0.76f, 0.57f), ["d05"] = (0.76f, 0.57f), ["d06"] = (0.96f, 0.50f), ["d07"] = (0.94f, 0.56f), ["d08"] = (1.12f, 0.45f), ["d09"] = (0.86f, 0.50f), ["d10"] = (1f, 0.5f), ["d11"] = (0.90f, 0.55f), ["d12"] = (0.82f, 0.58f), ["d13"] = (0.62f, 0.58f), ["d14"] = (0.86f, 0.57f), ["d15"] = (1.08f, 0.47f), ["d16"] = (0.92f, 0.5f), ["d17"] = (0.88f, 0.5f), ["d18"] = (0.90f, 0.52f), ["d19"] = (0.86f, 0.54f) };
            static void Eye(Vector3 from, Vector3 at, float fov, float roll = 0f)
            {
                ShortsStudio.Eye(from, at, fov, roll); if (!Wide_ || !Lying.TryGetValue(job.Substring(0, 3), out var p)) return; if (job.StartsWith("d03") && now < 5.3985f) p = (0.74f, 0.46f); if (job[1] == '1' && job[2] > '7') p = (K(now, 39.1f, 0.90f, 40.3f, 0.76f), K(now, 39.1f, 0.52f, 40.3f, 0.575f)); float h = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); cam.fieldOfView = 2f * Mathf.Atan(h * p.part) * Mathf.Rad2Deg; cam.transform.rotation *= Quaternion.Euler(Mathf.Atan((p.mid - 0.5f) * 2f * h) * Mathf.Rad2Deg, 0f, 0f);
            }
            static void Lens(float t, float x, float y, float z, float tx, float ty, float tz, float fov, float shake = 0f) { Eye(T(x, y, z), T(tx, ty, tz), Punched(t, fov)); if (shake > 0f) Hand_(t, shake); Shudder(t); Focus(0f); }

            const string Cling = "@up; BL 30 40 -14 -26 0; BR 38 30 -10 26 0; H -66; C 0; N 12; HD 10; E -8; T -34 14 12 10 6 0";
            /// <summary>The cat hangs on the film wall: both paws in the paper at this height, belly to the wall.</summary>
            static void Hang(PlayerCat c, Puppet p, float side, float pawY, float t, float walk = 0f, float near = 0.25f)
            {
                p.ground = false; Move(c, St, side, near, 180f, pawY - 0.60f); float w = walk * 0.035f * Mathf.Sin(t * 19f); p.reachL = St.W(side - 0.115f, pawY + w, 0.055f); p.reachR = St.W(side + 0.115f, pawY - w + 0.02f, 0.055f); p.Now("ik.L", 1f).Now("ik.R", 1f);
            }
            static void Unhang(Puppet p) { p.ground = true; p.reachL = p.reachR = null; p.Now("ik.L", 0f).Now("ik.R", 0f); }
            static readonly Color Leaf = new Color(0.20f, 0.42f, 0.38f), Milk = new Color(0.95f, 0.89f, 0.76f);
            /// <summary>Scraps fly from a point of the wall.</summary>
            static void Chips(Vector3 at, int n, float power, float size = 0.045f) { int s = frame; Scraps(n, i => at + 0.05f * V(Hash(i + s) - 0.5f, Hash(i * 2f + s) - 0.5f, 0f), i => St.W(0f, 0f, 1f) * 0f + (St.W((Hash(i * 3f + s) - 0.5f) * 2.2f, 0.2f + 1.6f * Hash(i * 5f + s), 0.4f + 1.3f * Hash(i * 7f + s)) - St.at) * power, i => (i + s) % 5 < 2 ? Milk : Leaf, size); foreach (var b in bits.Skip(bits.Count - n)) b.t.GetComponent<Renderer>().sharedMaterial.SetShaderPassEnabled("SRPDefaultUnlit", false); }
            /// <summary>Four claws open the paper from one point downward: bricks in four cuts, a cream torn edge round each, and a curl of paper that rides before every claw.</summary>
            class Claws
            {
                readonly float x, top; readonly Sheet[] rim = new Sheet[4], cut = new Sheet[4], curl = new Sheet[4]; float low;
                public Claws(float x, float top) { this.x = x; this.top = low = top; for (int q = 0; q < 4; q++) { rim[q] = new Sheet("Rim_" + q, 2, 30, set.transform, mBack, mBack); cut[q] = new Sheet("Cut_" + q, 2, 30, set.transform, mBrick, mBrick); curl[q] = new Sheet("Curl_" + q, 2, 14, set.transform, mBack, mPaper); } Close(); }
                public float X(int q) => x + (q - 1.5f) * 0.062f;
                public void Close() { foreach (var a in new[] { rim, cut, curl }) foreach (var q in a) q.g.SetActive(false); }
                public void Open(float y, float t)
                {
                    low = Mathf.Min(low, y); if (top - low < 0.012f) { Close(); return; }
                    for (int q = 0; q < 4; q++)
                    {
                        float a = top + 0.035f * Mathf.Sin(q * 1.9f + 0.6f), b = low + (q == 0 || q == 3 ? 0.035f : 0f), len = Mathf.Max(0.01f, a - b); rim[q].g.SetActive(true); cut[q].g.SetActive(true); curl[q].g.SetActive(true);
                        for (int j = 0; j <= 30; j++) { float k = j / 30f, h = a - len * k, w = 0.0205f * Mathf.Sqrt(Mathf.Clamp01(k * 7f)) * Mathf.Lerp(1f, 0.75f, k), c = X(q) + 0.018f * Mathf.Sin((a - h) * 5f); for (int i = 0; i <= 2; i++) { float e = (i - 1f), rough = 0.004f * Rough(h * 6f, q * 3f + i * 5f), s0 = c + e * (w + 0.009f + 2f * Mathf.Abs(rough)), s1 = c + e * (w + rough); rim[q].p[j * 3 + i] = V(-s0, h + (j == 0 ? 0.01f : j == 30 ? -0.008f : 0f), 0.0085f); rim[q].uv[j * 3 + i] = new Vector2(i * 0.1f, h); cut[q].p[j * 3 + i] = V(-s1, h, 0.0100f); cut[q].uv[j * 3 + i] = new Vector2(s1 / (Half * 2f) + 0.5f, h / Hw); } }
                        float roll = Mathf.Min(0.16f, len * 0.5f), cx = X(q) + 0.018f * Mathf.Sin((a - b) * 5f); for (int j = 0; j <= 14; j++) { float g = j / 14f * roll, ang = g * 24f, rr = 0.026f - 0.05f * g; for (int i = 0; i <= 2; i++) { curl[q].p[j * 3 + i] = V(-(cx + (i - 1f) * 0.017f + 0.10f * g * (q - 1.5f)), b - rr * Mathf.Sin(ang) - 0.25f * g, 0.011f + rr * (1f - Mathf.Cos(ang)) + 0.25f * g); curl[q].uv[j * 3 + i] = new Vector2(i * 0.02f + 0.2f, g); } }
                        rim[q].Push(); cut[q].Push(); curl[q].Push();
                    }
                }
            }
            /// <summary>Old scraps lie on the floor.</summary>
            static void Litter(int n, float near0, float near1, float wide = 1.7f) { Scraps(n, i => St.W((Hash(i * 3.7f) - 0.5f) * 2f * wide, 0.012f, Mathf.Lerp(near0, near1, Hash(i * 5.1f))), i => Vector3.zero, i => i % 5 < 2 ? Milk : Leaf, 0.06f); foreach (var b in bits) { b.t.position = b.p; b.t.rotation = Quaternion.Euler(0f, b.phase * 57f, 0f); } }

            /// <summary>A torn piece of the wallpaper with one daisy, face up in its own space (x right, z away), slightly curled.</summary>
            static Sheet Piece(float w, float d, float curl = 0.03f, float seed = 1f)
            {
                var q = new Sheet("Piece", 12, 9, null, mPaper, mBack); for (int j = 0; j <= 9; j++) for (int i = 0; i <= 12; i++)
                {
                    float a = i / 12f * 2f - 1f, b = j / 9f * 2f - 1f, ex = 1f + (Mathf.Abs(a) > 0.99f ? 0.14f * Rough(b * 0.5f, seed + a) : 0f), ez = 1f + (Mathf.Abs(b) > 0.99f ? 0.18f * Rough(a * 0.5f, seed + 4f + b) : 0f); int k = j * 13 + i;
                    q.p[k] = V(a * w * 0.5f * ex, curl * (a * a * 0.9f + b * b * 0.5f + 0.25f * Mathf.Sin(a * 4f + b * 3f)), b * d * 0.5f * ez); q.uv[k] = new Vector2(0.185f + a * 0.085f, 0.745f + b * 0.085f * 1024f / 1560f * d / w);
                } q.Push(); return q;
            }

            // ================================================================== juice: speed lines, claw sparks, drops of paint, motes, a punch of the lens. Everything else is the game's own (JuiceVfxPool) or ink (Tools/Shorts/fx)
            class Bolt { public Transform t; public Vector3 p, v; public float born, life, w, len, g; public bool drop; public Material m; public Color c; public Vector3? lie; }
            static readonly List<Bolt> bolts = new List<Bolt>(); static Mesh spike;
            static Mesh Spike() { if (spike != null) return spike; spike = new Mesh { vertices = new[] { V(0f, 0f, 0.5f), V(-0.5f, 0f, 0.12f), V(0.5f, 0f, 0.12f), V(0f, 0f, -0.5f) }, triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 }, normals = Enumerable.Repeat(Vector3.up, 4).ToArray() }; return spike; }
            /// <summary>One tapered line of light from p along v. g = gravity, len = seconds of its own way that it covers.</summary>
            static void Line_(Vector3 p, Vector3 v, float w, float len, float life, Color c, float g = 0f) { var m = Flat(null, c); m.SetFloat("_Cull", 0f); m.renderQueue = 3150; var o = Form(Spike(), null, p, V(w, 1f, 0.01f), m); o.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; bolts.Add(new Bolt { t = o.transform, p = p, v = v, born = FilmT, life = life, w = w, len = len, g = g, m = m, c = c }); }
            /// <summary>Claws on plaster: short hot sparks, down and to the sides.</summary>
            static void Sparks(Vector3 at, int n, float power = 1f) { int s = frame; for (int i = 0; i < n; i++) { var d = St.W((Hash(i + s) - 0.5f) * 2.4f, 0.4f + 1.5f * Hash(i * 3f + s), 0.5f + 0.9f * Hash(i * 5f + s)) - St.at; Line_(at, d * 1.5f * power, 0.013f, 0.045f, 0.22f + 0.14f * Hash(i * 7f), i % 3 == 0 ? new Color(1.6f, 1.35f, 0.75f, 1f) : new Color(1.6f, 0.85f, 0.25f, 1f), 7f); } }
            /// <summary>Speed lines that stay behind something quick: dir = where it runs.</summary>
            static void Dash(Vector3 at, Vector3 dir, int n, float spread, float len = 0.45f, float a = 0.75f) { int s = frame; dir.Normalize(); var up = cam.transform.up; var side = Vector3.Cross(dir, cam.transform.forward).normalized; for (int i = 0; i < n; i++) { float q = (i + 0.5f) / n * 2f - 1f; var o = side * q * spread + up * 0f - dir * (0.12f + 0.25f * Hash(i * 3f + s)); Line_(at + o, dir * 1.2f, 0.010f + 0.012f * Hash(i + s), len / 1.2f * (0.6f + 0.6f * Hash(i * 5f + s)), 0.17f + 0.08f * Hash(i * 2f + s), new Color(1f, 0.98f, 0.92f, a)); } }
            /// <summary>Lines around a point, as when something hits: they fly outwards from a ring.</summary>
            static void Ring_(Vector3 at, int n, float r, float speed, Color c, float w = 0.022f) { for (int i = 0; i < n; i++) { float a = (i + 0.3f * Hash(i + frame)) * Mathf.PI * 2f / n; var d = cam.transform.right * Mathf.Cos(a) + cam.transform.up * Mathf.Sin(a); Line_(at + d * r - cam.transform.forward * 0.06f, d * speed, w, 0.09f, 0.20f + 0.07f * Hash(i * 3f), c); } }
            static Mesh ball; static Material[] wet = new Material[2];
            /// <summary>Drops of paint: round, stretched along their way, and flat where they land.</summary>
            static void Drops(Vector3 at, int n, float power, bool pink, float size = 0.022f, float upward = 1.4f) { int s = frame; int k = pink ? 1 : 0; if (wet[k] == null) { wet[k] = Toon(pink ? Pink : Mint); wet[k].SetShaderPassEnabled("SRPDefaultUnlit", false); } for (int i = 0; i < n; i++) { var o = Prim(PrimitiveType.Sphere, null, at, Vector3.one * size, wet[k]); var d = St.W((Hash(i + s) - 0.5f) * 1.6f, upward * (0.4f + 0.8f * Hash(i * 3f + s)), (Hash(i * 5f + s) - 0.25f) * 1.3f) - St.at; bolts.Add(new Bolt { t = o.transform, p = at, v = d * power, born = FilmT, life = 9f, w = size * (0.6f + 0.9f * Hash(i * 7f + s)), len = 0.030f, g = 9.8f, drop = true }); } }
            static readonly Color Pink = new Color(1.0f, 0.23f, 0.52f), Mint = new Color(0.36f, 0.80f, 0.62f);
            static void StepBolts()
            {
                float dt = 1f / Fps; for (int i = bolts.Count - 1; i >= 0; i--)
                {
                    var b = bolts[i]; float a = FilmT - b.born; if (b.t == null || a >= b.life) { if (b.t != null) Object.DestroyImmediate(b.t.gameObject); bolts.RemoveAt(i); continue; } if (b.lie.HasValue) continue;
                    b.v += Vector3.down * b.g * dt; b.p += b.v * dt; float l = Mathf.Max(0.004f, b.v.magnitude * b.len); if (b.drop) { if (b.p.y < 0.012f) { b.lie = b.p; b.t.position = new Vector3(b.p.x, 0.006f, b.p.z); b.t.rotation = Quaternion.identity; b.t.localScale = new Vector3(b.w * 2.3f, 0.006f, b.w * 2.0f); continue; } b.t.position = b.p; b.t.rotation = Quaternion.LookRotation(b.v); b.t.localScale = new Vector3(b.w, b.w, b.w + l); continue; }
                    float k = a / b.life; b.t.position = b.p; var fw = b.v.sqrMagnitude > 1e-5f ? b.v.normalized : Vector3.up; b.t.rotation = Quaternion.LookRotation(fw, Vector3.Cross(fw, Vector3.Cross(cam.transform.position - b.p, fw))); b.t.localScale = new Vector3(b.w * (1f - k * 0.7f), 1f, l * (1f - k * 0.4f)); var c = b.c; c.a *= 1f - k * k; b.m.SetColor("_BaseColor", c);
                }
            }
            /// <summary>Slow dust in the light of the lamp, for the quiet scenes.</summary>
            static void Motes(int n) { var m = Flat(null, new Color(1f, 0.93f, 0.78f, 0.42f)); for (int i = 0; i < n; i++) { var g = Prim(PrimitiveType.Sphere, null, Vector3.zero, Vector3.one * (0.006f + 0.007f * Hash(i * 3.3f)), m); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; motes.Add((g.transform, i)); } StepMotes(0f); }
            static readonly List<(Transform t, int i)> motes = new List<(Transform, int)>();
            static void StepMotes(float t) { foreach (var (m, i) in motes) if (m != null) m.position = St.W((Hash(i * 1.7f) - 0.5f) * 2.6f + 0.10f * Mathf.Sin(t * 0.6f + i), Mathf.Repeat(Hash(i * 2.9f) * 2.2f + t * (0.03f + 0.03f * Hash(i)), 2.2f), 0.3f + 2.9f * Hash(i * 4.1f) + 0.08f * Mathf.Cos(t * 0.5f + i * 2f)); }
            /// <summary>The lens jumps at a hit and comes back: by = share of the picture.</summary>
            static float punchAt = -9f, punchBy; static void Punch(float t, float by) { punchAt = t; punchBy = by; }
            static float Punched(float t, float fov) { float a = t - punchAt; return a < 0f || a > 0.7f ? fov : fov * (1f - punchBy * Mathf.Exp(-a * 8f) * Mathf.Cos(a * 16f)); }
            /// <summary>The red of anger on his face: the game's own shader does it.</summary>
            static void Flush(float k) { foreach (var r in P.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.materials) if (m.HasProperty("_Flush")) { m.SetFloat("_Flush", k); m.SetVector("_FlushAt", pP.head.position + Vector3.up * 0.12f); } }
            /// <summary>Dust the way the film draws it: small round clouds that roll outward along the floor. (The game's own dust turns into grey smudges this close.)</summary>
            static void Dust(Vector3 at, float k) { int n = Mathf.Clamp(Mathf.RoundToInt(1f + 2f * k), 1, 4); for (int i = 0; i < n; i++) { float h = Hash(at.x * 3.7f + at.z * 5.3f + frame + i * 7.1f), g = Hash(h * 91f + i), a = n == 1 ? h * 2f - 1f : (i + h) / n * 2f - 1f; Puffs(at + cam.transform.right * a * 0.12f + Vector3.up * (0.01f + 0.10f * g) + cam.transform.forward * (g - 0.5f) * 0.12f, cam.transform.right * a * (0.6f + 0.5f * k) + Vector3.up * (0.02f + 0.22f * g), 1, (0.05f + 0.07f * Mathf.Min(1.2f, k)) * (0.5f + 0.9f * h)); } }
            static void Puffs(Vector3 at, Vector3 dir, int n, float size = 0.14f) { for (int i = 0; i < n; i++) { var d = dir * (0.7f + 0.6f * Hash(i + frame)) + Vector3.up * 0.25f * Hash(i * 3f + frame); Ink("puff", () => at, size * (0.7f + 0.6f * Hash(i * 5f + frame)), 0.38f + 0.12f * Hash(i * 2f), d, 50f * (i % 2 * 2 - 1)); } }
            /// <summary>Little stars of pride around something.</summary>
            static void Shine(Vector3 at, int n, float r, float size = 0.12f) { for (int i = 0; i < n; i++) { float a = i * 2.4f + frame; var o = cam.transform.right * Mathf.Cos(a) * r * (0.6f + 0.5f * Hash(i + frame)) + cam.transform.up * Mathf.Sin(a) * r * (0.5f + 0.5f * Hash(i * 3f + frame)); Ink("shine", () => at + o, size * (0.7f + 0.6f * Hash(i * 7f + frame)), 0.45f + 0.2f * Hash(i), default, 30f); } }

            // ================================================================== d01  "This man wants to finish ONE wall."
            static IEnumerator D01()
            {
                wall = new Film(-2.4f, -1.55f, -0.86f, -0.20f, 0.45f, 1.05f, 1.7f, 2.4f); const int S1 = 2; const float cs = -0.53f, mx = 0.33f; Litter(16, 0.2f, 1.0f, 1.2f);
                PutMan(St, mx, 1.55f); pP.Cut("m_stand"); pP.Feel("proud", 6f, 0.5f, true); Put(A, St, cs, 0.3f, 180f, 1.4f); pA.Cut(Cling); pA.Feel("neutral", 6f, 0.5f, true); Lips3(0.085f, 0.016f, 0.62f, 0f, 1f); float top = 2.10f; wall.Peel(S1, 2.12f); wall.Snap(); yield return Settle(10, t => Hang(A, pA, cs, top, t));
                Vector3 chest = St.W(0.42f, 0f, 1.55f);
                yield return Roll(0f, 2.95f, t =>
                {
                    // the cat: slips, holds, slips, and at last falls with everything
                    if (t < 2.10f) { top = K(t, -0.5f, 2.16f, -0.1f, 2.10f, 0.10f, 1.98f, 0.36f, 1.92f, 0.56f, 1.70f, 0.90f, 1.62f, 1.12f, 1.38f, 1.62f, 1.33f, 1.82f, 1.26f); if (t > 1.84f) top = 1.26f - 0.82f * Fall(t, 1.84f, 2.10f); Hang(A, pA, cs, top, t, t < 1.15f ? 1f : 0.2f); wall.Peel(S1, top + 0.015f); }
                    if (Tick(t, -0.45f, 1.15f, 0.13f, out int c)) { Chips(wall.Fold(S1, 0.35f + 0.3f * (c % 2)), 3, 0.7f); if (c % 3 == 0) Cue("scratch", t); Sparks(St.W(cs + (c % 2 == 0 ? 0.11f : -0.11f), top, 0.06f), 3); } if (t > 1.84f && t < 2.10f && Tick(t, 1.84f, 2.10f, 0.034f, out int c2)) { Sparks(St.W(cs + (c2 % 2 == 0 ? 0.11f : -0.11f), top, 0.06f), 3, 1.2f); Dash(A.Mid + Vector3.up * 0.2f, Vector3.down, 2, 0.12f, 0.5f); } if (On(t, 1.84f)) Cue("falls", t);
                    if (On(t, 1.20f)) { pA.look = cam.transform.position; pA.Add("N 0 0 34; C 0 0 12; HD 0 0 14", 5f, 0.6f); pA.Feel("empty"); } if (On(t, 1.70f)) { pA.look = null; pA.Add("E -30", 7f, 0.5f); pA.Feel("panic"); }
                    if (On(t, 2.10f)) { Cue("slap", t); Unhang(pA); Move(A, St, cs, 0.62f, 0f, 0.02f); pA.Add(""); pA.Cut("slump"); pA.Now("squash", 0.62f); pA.Go("squash", 1f, 4.5f, 0.35f); pA.Feel("neutral", 6f, 0.5f, true); pA.look = cam.transform.position; Dust(St.W(cs, 0.05f, 0.7f), 0.8f); Chips(St.W(cs, 0.3f, 0.5f), 20, 1.3f); Bump(t, 1.3f); Punch(t, 0.05f); Ring_(St.W(cs, 0.22f, 0.8f), 12, 0.28f, 1.7f, new Color(1f, 0.97f, 0.88f, 0.9f)); }
                    if (On(t, 2.24f)) { pA.To("tall", 6f, 0.5f); pA.Go("pupil", 0.74f).Go("size", 1.12f); } if (On(t, 2.47f)) { pA.look = P.HeadPoint; } if (On(t, 2.80f)) { pA.look = cam.transform.position; pA.Go("open", 1f); }
                    // the man: dusts his hands, nods, one finger, and the finger stays up when the smile goes
                    if (On(t, -0.5f)) { pP.look = cam.transform.position; pP.To("S -5; C -7; N 2; HD 4; Belly -10; UpArm.L 0 44 -10; UpArm.R 0 -44 10; LoArm.L 0 0 -70; LoArm.R 0 0 70", 5f, 0.5f); pP.Hand('L', "stop").Hand('R', "stop"); }
                    if (t < 1.30f) { float w = Mathf.Sin(t * 13.5f), gap = 0.052f + 0.085f * Mathf.Pow(Mathf.Abs(w), 1.5f); pP.reachL = St.W(mx + gap, 0.80f + 0.075f * w, 1.55f + 0.47f); pP.reachR = St.W(mx - gap, 0.80f - 0.075f * w, 1.55f + 0.47f); pP.palmL = (V(0.10f, 0.92f, 0.36f), V(1f, 0f, 0f)); pP.palmR = (V(-0.10f, 0.92f, 0.36f), V(-1f, 0f, 0f)); if (Tick(t, -0.45f, 1.25f, 0.2325f, out int h)) { pP.Go("sway", h % 2 == 0 ? 0.9f : -0.9f, 2.6f, 0.6f); pP.Go("tilt", h % 2 == 0 ? 5f : -7f, 2.8f, 0.6f); if (h % 2 == 0) Cue("clap", t); } }
                    if (On(t, 1.00f)) pP.Add("HD -7; N -4", 6f, 0.6f); if (On(t, 1.13f)) { pP.Add("HD 13; N 7; S 3", 6f, 0.5f); } if (On(t, 1.33f)) pP.Add("", 5f, 0.6f);
                    if (On(t, 1.30f)) { pP.reachL = null; pP.palmL = pP.palmR = null; pP.reachR = null; pP.To("S 7; C 5; HD 2; Belly 4; UpArm.L 14 52 22; LoArm.L 0 0 -100; UpArm.R 0 -50 22; LoArm.R 0 0 60", 5f, 0.6f); pP.Hand('L', "fist"); Index('R', true); }
                    if (On(t, 1.60f)) { pP.To("S -8; C -9; N 3; HD 5; Belly -14; UpArm.L 14 52 22; LoArm.L 0 0 -100; UpArm.R 0 -34 34; LoArm.R 0 36 84", 7.5f, 0.42f, -0.5f); pP.Feel("happy"); pP.Kick("squash", 3f); Cue("ONE", 1.78f); Shine(pP.head.position + St.W(-0.42f, 0.25f, 0.2f) - St.at, 5, 0.22f, 0.13f); Punch(t, 0.045f); Lips3(0.10f, 0.050f, 0.62f, 0.55f); }
                    if (t > 1.60f) { float k = Out3(1.60f, 1.78f, t); pP.reachR = P.transform.position + P.transform.rotation * Vector3.Lerp(V(0.34f, 0.85f, 0.36f), V(0.46f + 0.09f * S(2.35f, 2.75f, t), 1.31f, 0.30f), k); pP.palmR = (V(0.30f, 1f, 0.05f), V(-0.75f, 0.1f, 0.75f)); }
                    if (On(t, 2.10f)) { pP.Kick("squash", -5f); pP.Kick("hop", 0.55f); pP.Go("tilt", 0f, 7f, 0.6f); pP.Go("sway", 0f, 5f, 0.7f); } if (On(t, 2.17f)) { pP.still = true; pP.life = 0.15f; pP.Feel("empty", 9f, 0.7f); pP.Go("open", 1f, 9f, 0.6f).Go("brow", 0.7f, 9f, 0.6f); Lips3(0.085f, 0.030f, 0.45f, 0.8f, 0.5f); }
                    if (On(t, 2.44f)) { Cue("eyes", t); Ink("sweat", () => pP.head.position + cam.transform.right * 0.23f + Vector3.up * 0.16f - cam.transform.forward * 0.2f, 0.12f, 0.6f, Vector3.down * 0.3f, 0f, -10f); pP.Go("lx", 1f, 9f, 0.8f).Go("ly", -0.45f, 9f, 0.8f); Lips3(0.060f, 0.014f, 0.0f, 0f, 0.3f); } if (On(t, 2.68f)) { pP.life = 0.5f; pP.Add("HD 4 0 -34; N 2 0 -14; C 0 0 -8", 2.0f, 0.75f); pP.Feel("suspect", 5f, 0.6f); pP.Go("brow", -0.1f); }
                }, t => Flutter(1.0f), t =>
                {
                    float a = K(t, 0f, 0f, 1.5f, 0.55f, 2.10f, 0.62f, 2.60f, 1f), up = K(t, 0f, 1.30f, 2.0f, 1.25f, 2.7f, 1.12f); Lens(t, Mathf.Lerp(-0.80f, -0.06f, a), 3.98f + 0.16f * a, up, Mathf.Lerp(-0.16f, -0.10f, a), 1.15f - 0.35f * a, up + 0.04f, 41.5f + 2f * a, 0.35f);
                });
            }

            // ================================================================== d05  "You take it down."
            static IEnumerator D05()
            {
                wall = new Film(-2.4f, -1.6f, -0.95f, -0.33f, 0.33f, 0.95f, 1.6f, 2.4f); wall.keep[3] = 1.55f; const int S1 = 3; Away(A); pA.ground = false; pA.Cut(Cling); pA.Feel("panic", 6f, 0.5f, true); yield return Settle(4); const float drop = 10.17f, hit = 10.30f, go = 10.56f, floor = 10.86f; float paw = 2.16f;
                // the paper lies over him: a hump with a will of its own
                var hump = new Sheet("Hump", 30, 24, null, mBack, mPaper); hump.g.SetActive(false); Spr h = default, wob = default; float hx = 0f;
                yield return Roll(10.0f, 11.2f, t =>
                {
                    if (t < drop) Move(A, St, 0f, 0.27f, 180f, 6f);
                    else if (t < hit - 0.001f) { float k = Mathf.Pow(Mathf.InverseLerp(drop, hit, t), 1.5f); Move(A, St, 0f, Mathf.Lerp(0.42f, 0.27f, k), 180f, Mathf.Lerp(2.75f, 1.60f, k)); pA.reachL = St.W(-0.30f, A.transform.position.y + 0.55f, 0.30f); pA.reachR = St.W(0.30f, A.transform.position.y + 0.55f, 0.30f); pA.Now("ik.L", 1f).Now("ik.R", 1f); pA.Now("squash", 1.25f); }
                    else if (t < floor) { paw = t < go ? K(t, hit, 2.16f, hit + 0.05f, 2.10f, 10.44f, 2.10f, 10.48f, 2.065f) : 2.065f - 1.72f * Fall(t, go, floor, 1.55f); Hang(A, pA, 0f, paw, t); if (t > 10.43f) wall.Peel(S1, paw + 0.03f); }
                    if (t >= drop && t < hit + 0.02f) Dash(A.Mid + Vector3.up * 0.25f, Vector3.down, 4, 0.18f, 0.9f, 0.85f); if (On(t, 10.10f)) Chips(St.W(0.05f, 2.75f, 0.30f), 3, 0.25f, 0.03f);
                    if (On(t, hit)) { Cue("splat", t); Punch(t, 0.05f); Ring_(St.W(0f, 1.95f, 0.30f), 14, 0.34f, 2.4f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.028f); Burst("star", St.W(0f, 2.05f, 0.35f), 5, 0.11f, 1.3f, 0.5f); pA.Now("squash", 0.62f); pA.Go("squash", 1f, 5f, 0.32f); Bump(t, 1.3f); Dust(St.W(0f, 1.95f, 0.12f), 0.7f); Chips(St.W(0f, 2.15f, 0.08f), 8, 0.8f); wall.vs[S1] += 0f; }
                    if (On(t, hit + 0.06f)) { pA.look = cam.transform.position; pA.Add("N 0 0 44; C 0 0 16; HD 0 0 18; S 0 0 6", 7f, 0.55f); pA.still = true; pA.Go("ear.L", -24f).Go("ear.R", -24f); }
                    if (On(t, 10.48f)) { Cue("slip", t); pA.Kick("squash", 1.6f); } if (On(t, go)) { Cue("rip", t); pA.Feel("empty", 8f, 0.7f); pA.Go("open", 0.9f); } if (Tick(t, go, floor, 0.045f, out int c)) { Chips(St.W(c % 2 == 0 ? 0.24f : -0.24f, paw + 0.05f, 0.06f), 4, 0.9f); Sparks(St.W(0.115f, paw, 0.06f), 3, 1.1f); Sparks(St.W(-0.115f, paw, 0.06f), 3, 1.1f); Dash(A.Mid + Vector3.up * 0.3f, Vector3.down, 2, 0.14f, 0.5f, 0.5f); }
                    if (On(t, floor)) { Cue("flop", t); Unhang(pA); pA.Add(""); pA.look = null; pA.Cut("@duck; T 0 0 0 0 0 0; H -4; FL -60 110 -40; FR -60 110 -40; BL -96 136 -40; BR -96 136 -40; lift -.03"); hump.g.SetActive(true); h.x = 0.12f; h.v = 2.2f; Dust(St.W(0f, 0.05f, 0.6f), 1.0f); Chips(St.W(0f, 0.25f, 0.5f), 12, 0.9f); Bump(t, 0.7f); }
                    if (t >= floor) { hx = t < 11.21f ? 0f : 5.2f * Mathf.Pow(t - 11.21f, 1.5f) * 2.2f - 0.05f * Mathf.Sin(Mathf.Clamp01((t - 11.21f) / 0.10f) * Mathf.PI); Move(A, St, hx - 0.10f, 0.46f, 250f, -0.06f); }
                    if (On(t, 11.00f)) { Cue("tail", t); Ring_(St.W(0.13f, 0.52f, 0.5f), 8, 0.10f, 1.0f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.016f); pA.To("@duck; T 84 4 2 0 0 0; H -4; FL -60 110 -40; FR -60 110 -40; BL -96 136 -40; BR -96 136 -40; lift -.03", 9f, 0.30f); pA.Go("puff", 1.7f, 9f, 0.35f); wob.v += 6f; } if (On(t, 11.10f)) pA.Go("tFlick", 0.6f); if (On(t, 11.19f)) { Cue("dash", t); Dust(St.W(-0.2f, 0.04f, 0.6f), 1.0f); Dust(St.W(0.1f, 0.04f, 0.7f), 0.8f); } if (t > 11.22f) Dash(St.W(hx, 0.22f, 0.7f), St.W(1f, 0f, 0f) - St.at, 4, 0.16f, 0.6f);
                }, t =>
                {
                    Flutter(1.0f); if (!hump.g.activeSelf) return; Tail_(hx + 0.13f + wob.x, t); float dt = 1f / Fps; h.goal = h.was = 0.335f; h.Step(5.2f, 0.32f, 0f, dt); wob.goal = 0.10f * Mathf.Sin(t * 26f) * Mathf.Clamp01((11.0f - t) * 9f); wob.Step(7f, 0.35f, 0f, dt); float run = Mathf.Clamp01((t - 11.21f) * 5f);
                    for (int j = 0; j <= hump.nv; j++) for (int i = 0; i <= hump.nu; i++)
                    {
                        float a = i / (float)hump.nu * 2f - 1f, b = j / (float)hump.nv * 2f - 1f, r = Mathf.Sqrt(a * a * 1.05f + b * b * 1.15f), an = Mathf.Atan2(b, a), e = Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)) > 0.99f ? 0.10f * Rough(an, 3f) : 0f; float hill = Mathf.Pow(Mathf.Clamp01(1f - r * r * 1.35f), 0.8f), fold = 0.040f * Mathf.Abs(Mathf.Sin(an * 4.5f + 0.7f)) * Mathf.Clamp01(r * 1.6f) * Mathf.Clamp01(1.5f - r);
                        float y = 0.045f + h.x * hill + fold + 0.012f * Mathf.Sin(a * 9f + b * 7f), x = a * (0.52f + e) + hill * (wob.x - run * 0.10f) - run * 0.16f * (1f - hill) * (1f + a), z = 0.50f + b * (0.42f + e); hump.p[j * (hump.nu + 1) + i] = St.W(hx + x, y, z); hump.uv[j * (hump.nu + 1) + i] = new Vector2(0.20f + a * 0.19f, 0.62f + b * 0.11f);
                    } hump.Push();
                }, t => Lens(t, 1.0f, 3.85f, 1.25f, -0.16f, 0.1f, 1.2f, 51.3f));
            }

            /// <summary>Only his tail is seen: it stands up through the paper like a pipe, looks round and shivers.</summary>
            static void Tail_(float x, float t)
            {
                foreach (var n in new[] { "Head", "Bell", "UpLegF.L", "UpLegF.R", "UpLegB.L", "UpLegB.R", "Spine" }) pA.Bone(n).localScale = Vector3.one * 0.001f; var a = pA.Bone("Tail1"); float up = Mathf.Clamp01((t - 10.98f) / 0.09f), over = 1f + 0.22f * Mathf.Exp(-(t - 11.05f) * 12f) * Mathf.Sin((t - 11.0f) * 40f) * up, look = 0.34f * Mathf.Sin((t - 11.06f) * 24f) * Mathf.Clamp01((t - 11.06f) * 14f), run = Mathf.Clamp01((t - 11.21f) * 6f);
                a.localScale = new Vector3(1.20f, 1.75f * over, 1.20f); for (int i = 1; i <= 7; i++) { var q = pA.Bone("Tail" + i); Vector3 dir = pA.Bone("Tail" + (i + 1)).position - q.position, want = St.W((look - run * 0.9f) * i / 5f + 0.04f * i * i / 7f, 1f, 0.06f) - St.at; q.rotation = Quaternion.FromToRotation(dir, want) * q.rotation; } A.transform.position += St.W(x, Mathf.Lerp(-0.45f, 0.22f, up), 0.47f) - a.position;
            }

            // ================================================================== the wrecked wall of d13, d14, d15
            static void Ruin()
            {
                wall = new Film(-2.4f, -1.62f, -0.98f, -0.52f, -0.05f, 0.42f, 0.86f, 1.36f, 1.9f, 2.4f); float[] t = { 1.7f, 1.30f, 0.62f, 0f, 0f, 0.34f, 0.95f, 1.42f, 1.1f }, k = { 0.6f, 1.25f, 0.95f, 0f, 0f, 0.8f, 1.05f, 0.9f, 1.2f };
                for (int i = 0; i < t.Length; i++) { if (t[i] <= 0f) wall.gone[i] = true; else { wall.Peel(i, t[i]); wall.keep[i] = k[i]; } } wall.Snap(); Litter(46, 0.35f, 2.9f, 1.3f);
                for (int i = 0; i < 9; i++) { var q = Piece(0.34f + 0.3f * Hash(i * 1.9f), 0.26f + 0.2f * Hash(i * 2.7f), 0.05f + 0.05f * Hash(i), i); q.g.transform.SetPositionAndRotation(St.W(-1.0f + 0.25f * i + 0.1f * Hash(i * 9f), 0.025f, 0.35f + 0.75f * Hash(i * 4.4f)), Quaternion.Euler(i % 3 == 0 ? 180f : 0f, 360f * Hash(i * 7.7f), 0f)); if (i % 3 == 0) q.g.transform.position += Vector3.up * 0.07f; }
            }
            static Vector3 Crown(Puppet p, float up = 0.175f) => p.head.position + p.head.rotation * Vector3.zero + Vector3.up * up * p.root.lossyScale.y;

            // ================================================================== d13  "you did nothing."
            static IEnumerator D13()
            {
                Ruin(); Put(A, St, -0.25f, 1.9f); Put(B, St, 0.25f, 1.9f); pA.Cut("@tall; T -62 -10 10 20 24 62"); pB.Cut("@tall; T -62 -10 10 20 24 -62"); Both(p => { p.Feel("neutral", 6f, 0.5f, true); p.Now("open", 1.02f).Now("pupil", 0.70f).Now("size", 1.14f); p.still = true; p.life = 0.22f; }); yield return Settle(12); var hat = Piece(0.34f, 0.22f, 0.030f, 2f); Motes(40); PutMan(St, -2.4f, 3.3f); pP.Cut("@m_hips; S 10; C 6"); pP.Feel("neutral", 6f, 0.5f, true); ShadowOnly(true); const float land = 24.35f; Spr tip = default; Vector3 lens = T(0f, 4.7f, 0.55f);
                yield return Roll(23.1f, 24.95f, t =>
                {
                    { float c = K(t, 23.35f, -2.5f, 24.15f, -0.98f); P.transform.position = St.W(c, 0f, 3.35f); } if (On(t, 22.6f)) Both(p => { p.look = lens; p.Add("HD 11; N 3"); }); if (t > 23.2f && Tick(t, 23.2f, 25.6f, 0.55f, out int i)) { pA.Go("tCurl", i % 2 == 0 ? 26f : -18f, 2.4f, 0.7f); pB.Go("tCurl", i % 2 == 0 ? -20f : 24f, 2.2f, 0.7f); }
                    if (On(t, land)) { Cue("pat", t); pB.Kick("squash", -1.6f); pB.Go("ear.L", -38f, 8f, 0.4f).Go("ear.R", -38f, 8f, 0.4f); tip.v = 260f; } if (On(t, 24.55f)) { Both(p => p.Go("open", 0.02f, 9f, 0.9f)); Cue("blink", t); } if (On(t, 24.65f)) Both(p => p.Go("open", 1.02f, 8f, 0.7f));
                    if (On(t, 24.80f)) { Cue("glance", t); pA.Go("lx", 0.95f, 8f, 0.8f).Go("ly", 0.28f, 8f, 0.8f); } if (On(t, 24.93f)) pA.Add("HD 11 0 -5; N 3", 3f, 0.7f); if (On(t, 25.25f)) pA.Go("lx", 0f, 8f, 0.8f).Go("ly", 0f, 8f, 0.8f);
                }, t =>
                {
                    StepMotes(t); Vector3 c = Crown(pB, 0.186f) + St.W(0f, 0f, 0.02f) - St.at; tip.goal = tip.was = 0f; float w = tip.Step(3.2f, 0.28f, 0f, 1f / Fps); var tr = hat.g.transform; var face = Quaternion.Euler(0f, St.yaw + 180f, 0f);
                    if (t < land) { float k = Mathf.InverseLerp(23.55f, land, t), a = (1f - k) * 9.2f, sw = Mathf.Sin(a) * 0.20f * Mathf.Clamp01((1f - k) * 2.2f); tr.position = c + St.W(sw, 1.55f * (1f - k) - 0.05f * Mathf.Cos(a * 2f) * (1f - k), 0.02f) - St.at; tr.rotation = face * Quaternion.Euler(-34f * (1f - k) - 26f, 24f * (1f - k), -Mathf.Cos(a) * 26f * Mathf.Clamp01((1f - k) * 3f)); }
                    else { tr.position = c; tr.rotation = face * Quaternion.Euler(-26f, 0f, 5f + w * 0.5f); }
                }, t => Lens(t, 0f, 4.7f, 0.55f, 0f, 1.6f, 0.52f, 39f));
            }

            // ================================================================== d14 "He grabs whichever cat looks guilty."  d15 "So make sure it's your friend."   one take, two orders
            const string LegsLoom = "LL -38 54 -16; LR -34 50 -16", ArmHip = "UpArm.L 14 46 22; LoArm.L 0 0 -96; Fingers.L 0 60 0";
            static IEnumerator D1415(bool second)
            {
                Ruin(); const float mn = 1.02f; PutMan(St, 0f, mn); Put(A, St, -0.29f, 1.95f); Put(B, St, 0.29f, 1.95f); Both(p => { p.Cut("tall"); p.Feel("neutral", 6f, 0.5f, true); p.Now("open", 1.02f).Now("pupil", 0.70f).Now("size", 1.14f); p.life = 0.3f; p.still = true; }); Vector3 lens = T(0f, 4.3f, 0.45f); Both(p => p.look = lens);
                pP.Cut("@m_stand; S -4; HD -4"); pP.Feel("suspect", 6f, 0.5f, true); pP.Now("brow", 0f).Now("brow.R", 0.3f); Lips3(0.055f, 0.010f, -0.35f, 0f, 1f); pP.Hand('L', "fist"); yield return Settle(6); Index('R', true); yield return Settle(6);
                const string Mid = "H 26; S 22; C 9; N -20; HD -26; " + LegsLoom + "; " + ArmHip + "; UpArm.R -10 -30 50; LoArm.R 0 0 60", ToA = "H 26 -5 -4; S 24 -9 -8; C 10 -9 -12; N -22; HD -30; " + LegsLoom + "; " + ArmHip + "; UpArm.R -10 -30 50; LoArm.R 0 0 60", ToB = "H 26 5 4; S 24 9 8; C 10 9 12; N -22; HD -30; " + LegsLoom + "; " + ArmHip + "; UpArm.R -10 -30 50; LoArm.R 0 0 60";
                const string AwayA = "@tall; H -44 -24 0; S 0 -12 0; C 4 -14 0; N 10 6 0; HD 16 12 0; lift -.03", AwayB = "@tall; H -44 24 0; S 0 12 0; C 4 14 0; N 10 -6 0; HD 16 -12 0; lift -.03";
                Vector3 pt = V(-0.02f, 0.75f, 1.75f), ptTo = pt, dir = V(0.2f, -0.2f, 1f), dirTo = dir; bool aim = false, held = false; var clue = Piece(0.40f, 0.27f, 0.022f, 5f); Vector3 cp = V(0.10f, 0.03f, 2.25f); float cy = 8f; Vector3 hand = default; Vector3 grab0 = default;
                yield return Roll(second ? 27.5f : 25.0f, second ? 29.45f : 27.45f, t =>
                {
                    // ---- d14: down with a jerk; eyes, head, nose, finger
                    if (On(t, 25.0f)) pP.To("S -9; C -7; HD -6; UpArm.L 0 40 -6; UpArm.R 0 -40 6; LoArm.L 0 0 -50; LoArm.R 0 0 50", 7f, 0.6f); if (On(t, 25.09f)) { Cue("loom", t); pP.To(Mid, 6.5f, 0.42f); pP.look = lens; } if (On(t, 25.16f)) { Punch(t, 0.07f); Dust(St.W(-0.35f, 0.05f, 1.4f), 1.0f); Dust(St.W(0.35f, 0.05f, 1.4f), 1.0f); Ring_(pP.head.position, 16, 0.42f, 2.4f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.03f); } if (On(t, 25.20f)) { Bump(t, 1.5f); Both(p => { p.Kick("squash", -5f); p.Go("ear.L", -26f, 8f, 0.4f).Go("ear.R", -26f, 8f, 0.4f).Go("pupil", 0.42f, 8f, 0.5f).Go("size", 1.24f, 8f, 0.4f); }); }
                    if (On(t, 25.36f)) { pP.look = St.W(-0.55f, 0.98f, 2.35f); aim = true; ptTo = V(-0.11f, 0.54f, 1.83f); dirTo = V(1f, -0.12f, 0.55f); } if (On(t, 25.44f)) { pP.To(ToA, 6f, 0.48f); } if (On(t, 25.50f)) { Cue("this", t); pA.To(AwayA, 7f, 0.45f); pA.Tail("pipe"); pB.Go("lx", -0.8f, 6f, 0.8f); }
                    if (On(t, 25.95f)) { pP.look = St.W(0.55f, 0.98f, 2.35f); pB.Go("lx", 0f, 9f, 0.8f); } if (On(t, 26.02f)) { pP.To(ToB, 6f, 0.48f); ptTo = V(0.11f, 0.54f, 1.83f); dirTo = V(-1f, -0.12f, 0.55f); } if (On(t, 26.10f)) { Cue("that", t); pB.To(AwayB, 7f, 0.45f); pB.Tail("pipe"); } if (On(t, 26.16f)) { pA.To("tall", 3.4f, 0.6f); pA.Go("lx", 0.8f, 6f, 0.8f); }
                    if (On(t, 26.42f)) { pP.look = St.W(-0.55f, 0.98f, 2.35f); pA.Go("lx", 0f, 9f, 0.8f); } if (On(t, 26.47f)) { pP.To(ToA, 7f, 0.5f); ptTo = V(-0.11f, 0.54f, 1.83f); dirTo = V(1f, -0.12f, 0.55f); pA.To(AwayA, 8f, 0.45f); Cue("this2", t); } if (On(t, 26.55f)) pB.To("tall", 3.4f, 0.6f);
                    Flush(0.85f * S(26.5f, 26.9f, t) * (1f - S(27.5f, 27.9f, t))); if (On(t, 26.68f)) { Punch(t, 0.05f); Ink("vein", () => pP.head.position + cam.transform.right * 0.19f + Vector3.up * 0.20f - cam.transform.forward * 0.18f, 0.15f, 0.75f); Cue("guilty", t); pP.look = lens; pP.To(Mid.Replace("S 22", "S 27").Replace("HD -22", "HD -27"), 5f, 0.5f); pP.Feel("angry", 7f, 0.5f); pP.Go("brow", -0.12f).Go("open", 0.42f).Go("low", 0.30f); Lips3(0.060f, 0.020f, -0.5f, 1f); aim = false; pP.reachR = null; pP.palmR = null; Index('R', false); pP.To(Mid.Replace("S 22", "S 27").Replace("HD -26", "HD -30").Replace("UpArm.R -10 -30 50; LoArm.R 0 0 60", "UpArm.R 14 -46 -22; LoArm.R 0 0 96; Fingers.R 0 -60 0"), 5f, 0.5f); pA.To("tall", 4f, 0.6f); }
                    if (Tick(t, 26.72f, 27.35f, 0.16f, out int st)) foreach (float sd in new[] { -1f, 1f }) { float q = sd; Ink("puff", () => pP.head.position + cam.transform.right * 0.21f * q + Vector3.up * 0.13f, 0.21f, 0.46f, cam.transform.right * 0.75f * q + Vector3.up * 0.28f, 40f * q); }
                    if (Tick(t, 26.80f, 27.4f, 0.20f, out int d)) pP.Go("lx", d % 2 == 0 ? -0.55f : 0.55f, 9f, 0.8f); if (On(t, 27.00f)) { Cue("sink", t); Both(p => { p.To("@slump; N 2; HD 2; E -34", 2.2f, 0.9f); p.Go("squash", 0.80f, 2.2f, 0.9f).Go("open", 0.92f).Go("ly", 0.35f); }); }
                    // ---- d15: he thinks, she works. Bordo never looks at the paw
                    if (On(t, 27.45f)) { aim = false; pP.reachR = null; pP.palmR = null; Index('R', false); pP.Hand('R', "relax"); pP.Feel("suspect", 5f, 0.6f); pP.Go("brow", 0.1f).Go("lx", 0f); pP.look = St.W(0.9f, 2.1f, 2.4f); pP.To("H 12; S 12; C 5; N -4; HD -8 0 0; LL -20 30 -10; LR -18 28 -10; " + ArmHip + "; UpArm.R 0 -40 40; LoArm.R 0 40 110", 4.5f, 0.6f); Lips3(0.045f, 0.012f, -0.1f); Both(p => { p.To("tall", 4f, 0.6f); p.Go("squash", 1f).Go("open", 1f).Go("ly", 0f).Go("ear.L", 0f).Go("ear.R", 0f).Go("pupil", 0.62f).Go("size", 1.12f); p.Tail(""); }); }
                    if (t > 27.55f && t < 28.44f) { float r = 0.018f * Mathf.Sin(t * 16f); pP.reachR = pP.head.position + P.transform.rotation * V(0.13f + r, -0.34f, 0.40f); pP.palmR = (V(-0.6f, 0.75f, 0.1f), V(0f, 0f, -1f)); }
                    float shove = 0f; foreach (float s0 in new[] { 27.80f, 27.95f, 28.10f }) shove += Out3(s0, s0 + 0.085f, t); cp = V(Mathf.Lerp(0.155f, -0.135f, shove / 3f), 0.03f, 2.235f + 0.012f * shove); cy = 8f - 7f * shove + 4f * Mathf.Sin(shove * 3f); foreach (float s0 in new[] { 27.80f, 27.95f, 28.10f }) if (On(t, s0)) { Cue("shove", t); Dash(St.W(cp.x + 0.1f, 0.10f, cp.z + 0.08f), St.W(-1f, 0f, 0f) - St.at, 3, 0.07f, 0.35f, 0.6f); pB.Kick("squash", 1.2f); pB.Go("tilt", 5f, 8f, 0.5f); } else if (On(t, s0 + 0.09f)) pB.Go("tilt", 0f, 5f, 0.6f);
                    if (t > 27.58f && t < 28.21f) { float back = 0f; foreach (float s0 in new[] { 27.80f, 27.95f, 28.10f }) if (t > s0 - 0.055f && t < s0) back = 0.045f * Mathf.Sin((t - s0 + 0.055f) / 0.055f * Mathf.PI); Vector3 g = t < 27.76f ? V(Mathf.Lerp(0.26f, cp.x + 0.155f, Out3(27.58f, 27.74f, t)), 0.080f + 0.05f * Mathf.Abs(Mathf.Sin(t * 30f)) * Mathf.Clamp01((27.72f - t) * 12f), Mathf.Lerp(2.06f, 2.19f, Out3(27.58f, 27.74f, t))) : V(cp.x + 0.155f + back, 0.080f - back * 0.3f, 2.195f + 0.012f * shove); pB.reachR = St.W(g.x, g.y, g.z); if (On(t, 27.60f)) { pB.Add("S 8; C 8 -7 0; HD -13 6 0", 5f, 0.6f); pB.still = true; } }
                    if (On(t, 28.21f)) { pB.reachR = null; pB.Add("", 7f, 0.6f); pB.Go("lx", 0f).Go("ly", 0.15f); }
                    if (On(t, 28.30f)) { pA.look = St.W(cp.x, 0.02f, cp.z); pA.life = 0.6f; } if (On(t, 28.34f)) { Ink("what", () => pA.head.position + Vector3.up * 0.26f, 0.15f, 0.35f); Cue("sees", t); pA.To("@tall; H -40; C 10; N 26; HD 34", 6f, 0.5f); pA.Go("pupil", 0.42f); }
                    if (On(t, 28.42f)) { pP.look = St.W(-0.35f, 0.75f, 2.5f); } if (On(t, 28.47f)) { pP.reachR = null; pP.palmR = null; pP.To("H 20; S 18; C 7 -4 -8; N -12; HD -18; " + LegsLoom + "; " + ArmHip + "; UpArm.R 0 10 60; LoArm.R 0 20 60", 7f, 0.5f); pP.Feel("angry", 8f, 0.5f); pP.Go("brow", -0.12f); Lips3(0.065f, 0.030f, -0.5f, 1f); }
                    if (On(t, 28.53f)) { Ink("bang", () => pA.head.position + Vector3.up * 0.28f, 0.17f, 0.22f); pA.look = P.HeadPoint; pA.To("shock", 8f, 0.45f); pA.Feel("panic", 9f, 0.5f); pA.Go("pupil", 0.34f, 9f, 0.5f).Go("ly", -0.35f); } if (On(t, 28.56f)) { pP.Hand('R', "open"); grab0 = St.W(-0.36f, 1.30f, 1.62f); }
                    Vector3 scruff = St.W(-0.29f, 0.47f, 1.90f); if (t >= 28.56f && t < 28.70f) { pP.reachR = Vector3.Lerp(grab0, scruff, Fall(t, 28.60f, 28.68f, 1.5f)); pP.Now("ik.R", 1f); pP.palmR = (V(-0.1f, -0.6f, 0.8f), V(0f, -0.8f, -0.6f)); }
                    if (On(t, 28.70f)) { Cue("grab", t); Punch(t, 0.07f); Ring_(St.W(-0.29f, 0.35f, 2.05f), 12, 0.20f, 2.2f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.024f); held = true; pP.Hand('R', "fist"); pA.Cut("H -78; S 4; C 4; N 8; HD 16; E -40; FL 16 30 40 -10 0; FR 16 30 40 10 0; BL 60 20 20 -8 0; BR 52 26 20 8 0; T -60 -10 -10 0 0 0"); pA.ground = false; pA.look = lens; Dust(St.W(-0.29f, 0.06f, 1.95f), 1.0f); Chips(St.W(-0.29f, 0.12f, 2.0f), 14, 1.0f); Bump(t, 1.2f); }
                    if (On(t, 28.73f)) { pP.To("H 4; S 6; C 2 0 -4; N -4; HD -6; LL -34 52 -18; LR -32 50 -18; " + ArmHip + "; UpArm.R 0 60 20; LoArm.R 0 10 20", 7f, 0.45f); pP.look = lens; }
                    if (held && t < 28.86f) Dash(A.Mid, Vector3.up, 4, 0.13f, 0.8f, 0.8f); if (held) { float k = Out3(28.70f, 28.90f, t); hand = Vector3.Lerp(scruff, St.W(-0.42f, 2.05f, 1.30f), k) + Vector3.up * 0.02f * Mathf.Sin(t * 22f) * k; pP.reachR = hand; pP.palmR = (V(0f, 1f, 0.2f), V(0f, 0f, 1f)); }
                    if (On(t, 28.80f)) { pB.Kick("squash", -2f); pB.Go("ear.R", -22f, 8f, 0.4f); } if (On(t, 28.95f)) { pB.Go("lx", -0.9f, 8f, 0.8f).Go("ly", 0.5f, 8f, 0.8f); } if (On(t, 29.12f)) { pB.Go("lx", 0f, 8f, 0.8f).Go("ly", 0.1f, 8f, 0.8f).Go("ear.R", 0f); } if (On(t, 29.23f)) { Cue("slowblink", t); pB.Go("open", 0.03f, 3.2f, 1f); } if (On(t, 29.42f)) { pB.Feel("smug", 4f, 0.6f); pB.Go("size", 1.12f); }
                    if (aim) { pt = Vector3.Lerp(pt, ptTo, 0.38f); dir = Vector3.Slerp(dir, dirTo, 0.38f); float jab = 0.012f * Mathf.Sin(t * 26f); pP.reachR = St.W(pt.x + dir.x * 0.30f, pt.y - dir.y * 0.22f + jab, pt.z - dir.z * 0.16f); pP.palmR = (dir.normalized, V(0f, -1f, 0.2f)); }
                }, t =>
                {
                    Flutter(0.9f); clue.g.transform.SetPositionAndRotation(St.W(cp.x, cp.y, cp.z), Quaternion.Euler(0f, St.yaw + 180f + cy, 0f) * Quaternion.Euler(-16f, 0f, 0f)); clue.g.transform.position += Vector3.up * 0.030f;
                    if (held) { var h = pP.Bone("Hand.R").position; var ne = pA.Bone("Neck").position; A.transform.position += h + Vector3.down * 0.10f + (St.W(0.02f, 0f, 0.17f) - St.at) - ne + Vector3.up * 2.6f * Mathf.Max(0f, t - 28.84f) * Mathf.Max(0f, t - 28.84f) * 22f; if (t > 29.0f) A.transform.position += Vector3.up * 5f; }
                }, t =>
                {
                    float c = K(t, 27.42f, 0f, 27.62f, 1f), d = K(t, 28.72f, 0f, 29.3f, 1f); if (c <= 0f) Lens(t, 0f, 4.35f - 0.08f * (t - 25f), 0.42f, 0f, 1.5f, 0.99f, 42.7f, 0.3f); else Lens(t, -0.09f * d, Mathf.Lerp(4.15f, 4.05f, c) - 0.31f * d, Mathf.Lerp(0.42f, 0.52f, c) - 0.01f * d, -0.14f * d, Mathf.Lerp(1.5f, 1.75f, c), Mathf.Lerp(0.99f, 0.69f, c) + 0.045f * d, Mathf.Lerp(42.7f, 41.5f, c) + 1.4f * d, 0.3f);
                }, Edge, second ? 24.8f : -1f);
            }

            // ================================================================== d18  "Not Me-Ow. Two cats. One painter. ZERO finished walls."
            /// <summary>The heap under which he disappears: first a ghost of a standing man, then a hill of paper.</summary>
            class Heap
            {
                readonly Sheet s = new Sheet("Heap", 72, 30, null, mPaper, mPaper); readonly List<(Sheet q, float x, float z, float turn, float seed)> rags = new List<(Sheet, float, float, float, float)>(); public Spr melt; public const float X = 0f, Z = 1.25f, Top = 0.44f;
                public Heap(int n) { for (int i = 0; i < n; i++) { float a = i * 2.399f, r = 0.96f * Mathf.Sqrt((i + 0.4f) / n); rags.Add((new Sheet("Rag" + i, 9, 11, null, i % 5 < 3 ? mBack : mPaper, i % 5 < 3 ? mPaper : mBack), r * 1.08f * Mathf.Cos(a), r * 0.66f * Mathf.Sin(a), a * 1.7f, i * 1.3f)); } Show(false); }
                public void Show(bool on) { s.g.SetActive(on); foreach (var r in rags) r.q.g.SetActive(on); }
                static float Crease(float x, float z) => Mathf.Abs(Mathf.PerlinNoise(x * 3.1f + 5f, z * 3.1f + 9f) - 0.5f) * 0.22f + Mathf.Abs(Mathf.PerlinNoise(x * 7f + 1f, z * 7f + 3f) - 0.5f) * 0.09f;
                /// <summary>Height of the hill (without the ghost) at this place.</summary>
                public static float Hill(float x, float z) { float r2 = (x * x) / (1.13f * 1.13f) + (z * z) / (0.72f * 0.72f); return r2 >= 1f ? 0f : Top * Mathf.Pow(1f - r2, 0.62f) - Crease(x, z) * 0.7f * (1f - r2) + 0.015f; }
                public void Step(float dt, float t)
                {
                    melt.Step(3.4f, 0.42f, 0f, dt); float m = melt.x; for (int j = 0; j <= s.nv; j++) for (int i = 0; i <= s.nu; i++)
                    {
                        float v = j / (float)s.nv, a = i / (float)s.nu * Mathf.PI * 2f; float gr = K(v, 0f, 0.01f, 0.08f, 0.17f, 0.16f, 0.25f, 0.24f, 0.265f, 0.34f, 0.225f, 0.46f, 0.40f, 0.72f, 0.46f, 1f, 0.50f) * (1f + 0.13f * Mathf.Sin(a * 9f + 1f) * Mathf.Max(0f, v - 0.35f)), gy = (v < 0.34f ? Mathf.Lerp(1.96f, 1.36f, Mathf.Pow(v / 0.34f, 2.1f)) : Mathf.Lerp(1.36f, 0f, Mathf.Pow((v - 0.34f) / 0.66f, 1.15f)));
                        float hr = v * (1f + 0.05f * Mathf.Sin(a * 5f + 1f) + 0.03f * Mathf.Sin(a * 13f)), hx = hr * 1.13f * Mathf.Cos(a), hz = hr * 0.72f * Mathf.Sin(a), hy = v > 0.985f ? 0.005f : Mathf.Max(0.012f, Hill(hx * 0.985f, hz * 0.985f)); float x = Mathf.LerpUnclamped(gr * 1.25f * Mathf.Cos(a), hx, m), z = Mathf.LerpUnclamped(gr * Mathf.Sin(a), hz, m), y = Mathf.Max(0.004f, Mathf.LerpUnclamped(gy, hy, m)); int k = j * (s.nu + 1) + i; s.p[k] = St.W(X + x, y, Z + z); s.uv[k] = new Vector2(0.5f + hx * 0.33f, 0.40f + hz * 0.24f);
                    } s.Push(); float show = Mathf.Clamp01((m - 0.35f) / 0.5f);
                    foreach (var (q, cx, cz, turn, seed) in rags) { float c = Mathf.Cos(turn), sn = Mathf.Sin(turn); for (int j = 0; j <= q.nv; j++) for (int i = 0; i <= q.nu; i++) { float a = i / (float)q.nu * 2f - 1f, b = j / (float)q.nv * 2f - 1f, w = 0.20f * (1f + 0.22f * Rough(b * 0.45f, seed)), d = 0.29f * (1f + 0.18f * Rough(a * 0.45f, seed + 3f)), lx = a * w, lz = b * d, x = cx + (lx * c - lz * sn) * show, z = cz + (lx * sn + lz * c) * show, e = Mathf.Max(a * a, b * b); float y = Mathf.Max(0.012f, Hill(x, z)) + 0.014f + 0.05f * Mathf.Pow(e, 4f) * (0.4f + Hash(seed)) + 0.014f * Mathf.Sin(a * 5f + seed) * Mathf.Sin(b * 4f); y = Mathf.Lerp(0.02f, y, Mathf.Min(1.2f, m)); int k = j * (q.nu + 1) + i; q.p[k] = St.W(X + x, y, Z + z); q.uv[k] = new Vector2(0.2f + seed + a * 0.13f, 0.45f + b * 0.12f); } q.Push(); q.g.SetActive(show > 0.05f && s.g.activeSelf); }
                }
            }
            /// <summary>His hat without him: baked from the model he wears today.</summary>
            static GameObject LooseHat()
            {
                var r = P.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Painter_Hat"); var m = new Mesh(); r.BakeMesh(m, true); var c = m.bounds.center; m.vertices = m.vertices.Select(v => v - c).ToArray(); m.RecalculateBounds(); var g = new GameObject("LooseHat"); props.Add(g); var i = new GameObject("Hat"); i.transform.SetParent(g.transform, false); i.transform.rotation = r.transform.rotation; i.transform.localScale = r.transform.lossyScale; i.AddComponent<MeshFilter>().sharedMesh = m; i.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials; g.transform.position = r.transform.TransformPoint(c); return g;
            }

            /// <summary>The poster of d19: unrolls from the ceiling, swings, and at the end falls forward over the man. The same words are painted on the bricks behind it. words = false: only the logo, for other languages.</summary>
            class Poster
            {
                const float W = 1.88f, H = 1.36f, Top = 2.275f; readonly Sheet s; public readonly GameObject wall; public Spr sway; bool drape;
                public Poster(bool words)
                {
                    var tex = Own(words ? "poster.png" : "poster_nowords.png"); tex.wrapMode = TextureWrapMode.Clamp; s = new Sheet("Poster", 26, 64, set.transform, Matt(new Color(1.32f, 1.30f, 1.24f), tex), mBack); s.g.SetActive(false); var p = Own(words ? "wall.png" : "wall_nowords.png"); p.wrapMode = TextureWrapMode.Clamp; wall = Prim(PrimitiveType.Quad, set.transform, V(0f, Top - H * 0.5f, 0.0022f), V(W, H, 1f), Paint(p), Quaternion.Euler(0f, 180f, 0f)); wall.SetActive(false);
                    for (int j = 0; j <= s.nv; j++) for (int i = 0; i <= s.nu; i++) s.uv[j * (s.nu + 1) + i] = new Vector2(i / (float)s.nu, j / (float)s.nv);
                }
                public void Show(bool on) => s.g.SetActive(on);
                public void Step(float dt, float t)
                {
                    if (!s.g.activeSelf || drape) return; sway.goal = sway.was = 0f; float sw = sway.Step(2.6f, 0.16f, 0f, dt) * 0.10f, un = H * Fall(t, 43.12f, 43.50f, 1.5f), fall = t < 47.0f ? 0f : Fall(t, 47.0f, 47.27f, 1.7f);
                    for (int j = 0; j <= s.nv; j++) for (int i = 0; i <= s.nu; i++)
                    {
                        float u = i / (float)s.nu, x = (u - 0.5f) * W, d = H * (1f - j / (float)s.nv), y, z;                    // d = metres from the top edge
                        if (fall > 0f)
                        {
                            // the top edge is torn down by the cats and rolls over forward: a wave with its foot on the wall
                            float up = H - d, k = fall, bend = 2.75f * k, L = H * (1f + 0.35f * k); y = Top - H - 0.42f * k; z = 0.012f + 0.10f * k; int n = Mathf.Max(1, Mathf.RoundToInt(up / H * 24f)); float ds = up / H * L / n; for (int q = 0; q < n; q++) { float th = bend * Mathf.Pow((q + 0.5f) / 24f, 1.1f) + 0.12f * k * Mathf.Sin(u * 6f + q * 0.4f); y += Mathf.Cos(th) * ds; z += Mathf.Sin(th) * ds; } x *= 1f + 0.10f * k * up / H;
                        }
                        else if (d <= un || un >= H) { y = Top - d; z = 0.012f + Mathf.Max(0f, sw + 0.02f * Mathf.Abs(sw) * Mathf.Sin(u * 7f)) * (d / H) * (d / H) + 0.004f * Mathf.Sin(u * 9f) * d; }
                        else { float R = 0.040f + 0.050f * (1f - un / H), a = (d - un) / R; float r2 = R * (1f - 0.035f * a); y = Top - un - r2 * Mathf.Sin(a); z = 0.012f + R - r2 * Mathf.Cos(a); }
                        s.p[j * (s.nu + 1) + i] = V(-x, y, Mathf.Max(0.010f, z));
                    } s.Push();
                }
                /// <summary>Lies on the heap, cream side up, with a head under it.</summary>
                public void Drape(float bump)
                {
                    drape = true; for (int j = 0; j <= s.nv; j++) for (int i = 0; i <= s.nu; i++)
                    {
                        float u = i / (float)s.nu * 2f - 1f, d = 1f - j / (float)s.nv * 2f; float x = 0.36f + u * 0.62f + 0.05f * Mathf.Sin(d * 5f), z = d * -0.44f + 0.04f + 0.05f * Mathf.Sin(u * 4f), e = Mathf.Max(u * u, d * d), h2 = (x - 0.54f) * (x - 0.54f) + (z - 0.08f) * (z - 0.08f); float y = Mathf.Max(0.015f, Heap.Hill(x, z)) + 0.030f + bump * Mathf.Exp(-h2 * 16f) + 0.018f * Mathf.Abs(Mathf.Sin(u * 5f + d * 3f)) + 0.045f * Mathf.Pow(e, 5f);
                        var w = St.W(x, y, Heap.Z + z); s.p[j * (s.nu + 1) + i] = set.transform.InverseTransformPoint(w);
                    } s.Push();
                }
            }
            static readonly Quaternion HatRest = Quaternion.AngleAxis(-16f, Quaternion.Euler(0f, 90f, 0f) * Vector3.forward) * Quaternion.AngleAxis(12f, Quaternion.Euler(0f, 90f, 0f) * Vector3.right);
            static IEnumerator D1819(bool second)
            {
                wall = new Film(-2.4f, -1.72f, -1.24f, -0.68f, -0.22f, 0.22f, 0.68f, 1.24f, 1.72f, 2.4f); Logo(1.62f, 1.90f); const float cs = 0.95f, zero = 38.95f, bury = 39.76f; for (int i = 0; i < 9; i++) wall.keep[i] = 1.5f;
                PutMan(St, 0f, 1.25f); pP.Cut("@m_stand; S -3"); pP.Feel("happy", 6f, 0.5f, true); Lips3(0.09f, 0.03f, 0.62f, 0.4f, 1f); Put(A, St, -cs, -0.33f, 0f, 1.3f); Put(B, St, cs, -0.33f, 0f, 1.3f); Both(p => { p.ground = false; p.Cut("tall"); p.Feel("neutral", 6f, 0.5f, true); }); var heap = new Heap(17); var hatG = LooseHat(); hatG.SetActive(false); yield return Settle(12); Vector3 lens = T(0f, 4.7f, 1.2f), hv = default, hw = default, finger = default; bool buried = false, armUp = false, hatDown = false;
                var wave = new Sheet("Wave", 16, 44, set.transform, mPaper, mBack); wave.g.SetActive(false); var last = Piece(0.20f, 0.15f, 0.02f, 7f); last.g.SetActive(false);
                float[] start = { 39.20f, 39.10f, 0f, 39.16f, 39.30f, 39.16f, 0f, 39.10f, 39.20f }; Vector3 aGo = default, bGo = default;
                var post = new Poster(job.IndexOf('n') < 0); bool popped = false, draped = false; Spr bump = default;
                yield return Roll(second ? 42.6f : 34.5f, second ? 48.4f : 42.6f, t =>
                {

                    // ---- done!
                    if (On(t, 34.0f)) { pP.look = lens; pP.To("S 5; C 4; HD -2; UpArm.L 0 44 -44; UpArm.R 0 -44 44; LoArm.L 0 0 -88; LoArm.R 0 0 88; LL -10 16 -6; LR -10 16 -6", 6f, 0.6f); pP.Hand('L', "open").Hand('R', "open"); }
                    if (On(t, 34.40f)) { pP.Go("squash", 0.90f, 7f, 0.7f); } if (On(t, 34.50f)) { Cue("tada", t); Punch(t, 0.05f); Shine(St.W(0f, 1.5f, 1.0f), 12, 0.95f, 0.19f); JuiceVfxPool.Play(Vfx.Confetti, St.W(-0.8f, 1.9f, 1.0f), Quaternion.identity, null, 0.9f); JuiceVfxPool.Play(Vfx.Confetti, St.W(0.8f, 1.9f, 1.0f), Quaternion.identity, null, 0.9f); Ring_(St.W(0f, 1.3f, 1.4f), 18, 0.62f, 2.2f, new Color(1f, 0.90f, 0.55f, 0.9f), 0.03f); pP.To("S -9; C -9; N 3; HD 6; Belly -14; UpArm.L 0 -22 -16; UpArm.R 0 22 16; LoArm.L 0 -40 -14; LoArm.R 0 40 14", 6.5f, 0.38f, -0.3f); pP.Go("squash", 1f, 5f, 0.35f).Kick("squash", 4f).Kick("hop", 0.9f); Lips3(0.115f, 0.062f, 0.62f, 0.55f); }
                    if (Tick(t, 34.82f, 35.5f, 0.34f, out int j)) { pP.Go("tilt", j % 2 == 0 ? 7f : -7f, 3f, 0.55f); pP.Go("sway", j % 2 == 0 ? 0.6f : -0.6f, 3f, 0.55f); pP.Kick("squash", 1.4f); }
                    if (On(t, 35.55f)) { Cue("doubt", t); pP.still = true; pP.Go("tilt", 0f, 6f, 0.7f).Go("sway", 0f); Lips3(0.105f, 0.030f, 0.35f, 0.9f, 0.3f); pP.Go("open", 0.95f).Go("low", 0f).Go("pupil", 0.42f).Go("brow", 0.6f); } if (On(t, 35.62f)) Ink("sweat", () => pP.head.position + cam.transform.right * 0.24f + Vector3.up * 0.20f - cam.transform.forward * 0.2f, 0.16f, 0.8f, Vector3.down * 0.30f, 0f, -10f);
                    if (On(t, 35.74f)) pP.Go("lx", -0.95f, 9f, 0.8f); if (On(t, 35.98f)) { pP.Go("lx", 0.95f, 9f, 0.8f); pP.Add("UpArm.L 0 22 0; UpArm.R 0 -22 0", 2f, 0.8f); } if (On(t, 36.25f)) { pP.still = false; pP.Go("lx", 0f, 7f, 0.8f); pP.Go("open", 0.8f); Lips3(0.09f, 0.022f, 0.5f, 0.3f, 0.3f); } if (On(t, 36.45f)) { pP.Add("UpArm.L 0 52 0; UpArm.R 0 -52 0; S 6; HD -4", 2.6f, 0.75f); }
                    // ---- ears, eyes, a glance, gone; and over the top
                    float up = K(t, 36.14f, 1.30f, 36.26f, 1.89f, 36.42f, 1.89f, 36.54f, 2.095f, 36.84f, 2.095f, 36.94f, 1.86f); if (t < 36.97f) { Move(A, St, -cs, -0.30f, 0f, up); Move(B, St, cs, -0.30f, 0f, Mathf.Max(1.3f, K(t, 36.20f, 1.30f, 36.32f, 1.89f, 36.48f, 1.89f, 36.60f, 2.095f, 36.86f, 2.095f, 36.96f, 1.86f))); }
                    if (On(t, 36.16f)) { Cue("ears", t); Both(p => p.look = lens); } if (On(t, 36.54f)) { pA.look = P.HeadPoint; pB.look = P.HeadPoint; } if (On(t, 36.68f)) { pA.look = pB.head.position; pB.look = pA.head.position; Both(p => p.Feel("smug")); }
                    foreach (var (c, p, s0, at) in new[] { (A, pA, -cs, 36.97f), (B, pB, cs, 37.04f) })
                    {
                        float hit = at + 0.20f; if (On(t, at)) { p.To(Cling, 9f, 0.6f); p.look = null; p.Feel("panic", 9f, 0.6f); p.Kick("squash", 4f); } if (t >= at && t < hit) { Dash(c.Mid, Vector3.down, 2, 0.12f, 0.4f, 0.6f); float k = Mathf.InverseLerp(at, hit, t); Move(c, St, s0, Mathf.Lerp(-0.30f, 0.27f, S(0.25f, 0.85f, k)), 180f * S(0.1f, 0.6f, k), 1.86f + 1.95f * k * (1f - k) - 0.26f * k * k); }
                        if (On(t, hit)) { Cue("thump", t); p.Now("squash", 0.66f); p.Go("squash", 1f, 5f, 0.32f); Bump(t, 1.0f); Punch(t, 0.03f); Ring_(St.W(s0, 2.05f, 0.3f), 11, 0.24f, 1.9f, new Color(1f, 0.97f, 0.88f, 0.9f)); Dust(St.W(s0, 2.1f, 0.12f), 0.6f); Chips(St.W(s0, 2.2f, 0.06f), 7, 0.7f); pP.Kick("hop", 0.6f); pP.Kick("squash", -2.5f); } if (On(t, hit + 0.10f)) { p.look = lens; float g = s0 < 0f ? -1f : 1f; p.Add("N 0 0 " + (g * 46f).ToString(Inv) + "; C 0 0 " + (g * 16f).ToString(Inv) + "; HD 0 0 " + (g * 16f).ToString(Inv), 6f, 0.55f); p.still = true; p.Feel("neutral", 6f, 0.6f); }
                        if (t >= hit && t < zero) Hang(c, p, s0, K(t, hit, 2.20f, hit + 0.06f, 2.14f, hit + 0.16f, 2.16f), t);
                    }
                    if (On(t, 37.17f)) { pP.Add("", 8f, 0.5f); pP.To("@m_stand; S -4; N -2; UpArm.L 0 44 -10; UpArm.R 0 -44 10", 8f, 0.45f); pP.still = true; pP.life = 0.2f; pP.Feel("panic", 9f, 0.45f); pP.Go("brow", 0.7f).Go("size", 1.22f); Lips3(0.05f, 0.012f, -0.1f, 0f, 0.7f); }
                    // ---- he knows without looking. Please
                    if (On(t, 37.70f)) { pP.Go("ly", 0.8f, 7f, 0.8f).Go("lx", -0.6f, 7f, 0.8f); } if (On(t, 37.92f)) pP.Go("lx", 0.6f, 7f, 0.8f); if (On(t, 38.02f)) { Cue("please", t); pP.life = 0.7f; pP.To("S 7; C 5; N 2; HD -3; LL -16 26 -10; LR -16 26 -10; UpArm.L 0 40 -40; UpArm.R 0 -40 40; LoArm.L 0 -40 -80; LoArm.R 0 40 80", 5f, 0.55f); pP.Feel("hope", 5f, 0.6f); pP.Go("brow", 0.25f).Go("ly", 0.35f); }
                    if (On(t, 38.14f)) pP.Go("lx", 0f, 6f, 0.8f); if (t > 38.04f && t < zero + 0.05f) { float c = K(t, 38.04f, 0f, 38.20f, 1f), join = K(t, 38.48f, 0f, 38.62f, 1f), sh = 0.022f * Mathf.Sin(t * 24f) * join; Vector3 o = P.transform.position; var r = P.transform.rotation; pP.reachL = o + r * V(-Mathf.Lerp(0.30f, 0.050f, join), 0.80f + sh, 0.50f); pP.reachR = o + r * V(Mathf.Lerp(0.30f, 0.050f, join), 0.80f + sh, 0.50f); pP.palmL = (V(0.1f * join, 1f, 0f), Vector3.Lerp(V(0f, 0f, 1f), V(1f, 0f, 0f), join)); pP.palmR = (V(-0.1f * join, 1f, 0f), Vector3.Lerp(V(0f, 0f, 1f), V(-1f, 0f, 0f), join)); if (Tick(t, 38.2f, zero, 0.17f, out int m)) { Lips3(0.050f, m % 2 == 0 ? 0.034f : 0.010f, -0.25f, 0f, 0.6f); pP.Go("tilt", m % 2 == 0 ? 7f : -3f, 4f, 0.6f); } }
                    // ---- ZERO
                    if (On(t, zero - 0.10f)) Both(p => { p.look = null; p.Add("E -20", 8f, 0.6f); p.Feel("manic"); }); if (On(t, zero)) { Cue("ZERO", t); Punch(t, 0.07f); pP.reachL = pP.reachR = null; pP.palmL = pP.palmR = null; pP.still = true; pP.look = lens; pP.Feel("panic", 9f, 0.4f); pP.Go("brow", 0.7f).Go("size", 1.25f).Go("ly", 0f).Go("lx", 0f).Go("tilt", 0f); pP.To("S -2; C -2; HD 2; LL -22 36 -14; LR -22 36 -14; UpArm.L 0 -10 -46; UpArm.R 0 10 46; LoArm.L 0 -90 -40; LoArm.R 0 90 40", 8f, 0.42f); Lips3(0.075f, 0.105f, -0.2f, 0f, 0.6f); Bump(t, 0.8f); pP.shiver = 1.2f; }
                    if (t > zero + 0.06f && !buried) { pP.reachL = pP.head.position + P.transform.rotation * V(-0.27f, 0.20f, 0.10f); pP.reachR = pP.head.position + P.transform.rotation * V(0.27f, 0.20f, 0.10f); pP.palmL = (V(0.3f, 0.95f, -0.1f), V(1f, 0f, 0f)); pP.palmR = (V(-0.3f, 0.95f, -0.1f), V(-1f, 0f, 0f)); }
                    if (t >= zero) foreach (var (c, p, s0, i, end) in new[] { (A, pA, -cs, 2, 39.50f), (B, pB, cs, 6, 39.44f) })
                    {
                        if (t < end) { float y = 2.16f - 1.70f * Fall(t, zero, end, 1.55f); Hang(c, p, s0, y, t, 0.5f); wall.Peel(i, y + 0.03f); if (Tick(t, zero, end, 0.034f, out int n2)) { Sparks(St.W(s0 + (n2 % 2 - 0.5f) * 0.23f, y, 0.06f), 4, 1.2f); Dash(c.Mid + Vector3.up * 0.3f, Vector3.down, 1, 0.10f, 0.5f, 0.5f); } if (Tick(t, zero, end, 0.05f, out int n)) Chips(St.W(s0 + (n % 2 - 0.5f) * 0.4f, y, 0.08f), 3, 0.9f); } else if (On(t, end)) { Unhang(p); p.Add(""); p.Cut("crouch"); p.still = false; Move(c, St, s0 * 1.06f, 0.75f, s0 < 0f ? 30f : -30f, 0.02f); p.Now("squash", 0.7f).Go("squash", 1f, 5f, 0.4f); p.look = P.HeadPoint; }
                    }
                    for (int i = 0; i < 9; i++) if (start[i] > 0f && (i < 3 || i > 5) && t >= start[i]) wall.Peel(i, 2.35f - 2.32f * Fall(t, start[i], start[i] + 0.42f, 1.6f)); if (Tick(t, 39.1f, 39.7f, 0.07f, out int e)) Chips(St.W((Hash(e) - 0.5f) * 2.2f, 1.9f - 1.2f * Mathf.InverseLerp(39.1f, 39.7f, t), 0.15f), 6, 1.1f, 0.055f);
                    if (On(t, 39.33f)) { wall.gone[3] = wall.gone[4] = wall.gone[5] = true; wave.g.SetActive(true); Cue("wave", t); }
                    if (On(t, 39.62f)) pP.look = P.HeadPoint + Vector3.up * 1.4f + St.W(0f, 0f, 0.4f) - St.at;
                    if (On(t, bury)) { Cue("buried", t); buried = true; wave.g.SetActive(false); heap.Show(true); heap.melt = default; heap.melt.goal = heap.melt.was = 0f; Bump(t, 2.2f); Punch(t, 0.09f); Ring_(St.W(0f, 0.9f, 1.9f), 22, 0.60f, 3.4f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.034f); for (int i = 0; i < 5; i++) Dust(St.W(-0.8f + 0.4f * i, 0.15f, 1.6f), 1.3f); Chips(St.W(0f, 1.6f, 1.3f), 46, 1.7f, 0.06f); hatG.SetActive(true); P.HatVisible(false); hatG.transform.position = St.W(0.05f, 1.95f, 1.35f); hv = St.W(0.62f, 3.6f, 0.35f) - St.at; hw = V(140f, 60f, 320f); pP.reachL = pP.reachR = null; pP.palmL = pP.palmR = null; pP.shiver = 0f; ManAway(); lips.Off(); moOn = false; }
                    if (On(t, bury + 0.17f)) heap.melt.goal = heap.melt.was = 1f; if (On(t, bury + 0.34f)) { Cue("sigh", t); Bump(t, 1.2f); for (int i = 0; i < 6; i++) Dust(St.W(-1.1f + 0.44f * i, 0.05f, 2.0f), 1.5f); JuiceVfxPool.Play(Vfx.Shockwave, St.W(0f, 0.05f, 1.4f), Quaternion.LookRotation(Vector3.up), null, 1f); Both(p => p.Kick("hop", 0.7f)); }
                    // ---- the hill has a queen
                    if (On(t, 40.05f)) { pB.To("crouch", 6f, 0.5f); pA.To("crouch", 6f, 0.5f); aGo = A.transform.position; bGo = B.transform.position; } const float bj = 40.22f, bl = 40.46f, aj = 40.30f, al = 40.52f; Vector3 crown = St.W(0.02f, Heap.Hill(0.02f, 0f) - 0.005f, Heap.Z), foot = St.W(-0.50f, 0.02f, 2.10f);
                    if (t >= bj && t < bl) { float k = Mathf.InverseLerp(bj, bl, t); B.transform.position = Vector3.Lerp(bGo, crown, k) + Vector3.up * 1.7f * k * (1f - k); B.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(St.yaw - 80f, St.yaw + 150f, k), 0f); } if (On(t, bj)) { pB.To("cheer", 8f, 0.6f); pB.Kick("squash", 4f); pB.ground = false; } if (On(t, bl)) { Cue("throne", t); Shine(St.W(0.02f, 0.85f, 1.3f), 6, 0.34f, 0.12f); pB.ground = true; pB.Cut("sit"); pB.Now("squash", 0.7f).Go("squash", 1f, 5f, 0.35f); pB.look = null; pB.Feel("smug"); heap.melt.v += 1.6f; } if (t >= bl && t < 46.13f) B.transform.SetPositionAndRotation(crown, Quaternion.Euler(0f, St.yaw + 150f * (1f - S(40.98f, 41.14f, t)) - 4f * S(40.98f, 41.14f, t), 0f));
                    if (t >= aj && t < al) { float k = Mathf.InverseLerp(aj, al, t); A.transform.position = Vector3.Lerp(aGo, foot, k) + Vector3.up * 0.55f * k * (1f - k); A.transform.rotation = Quaternion.Euler(0f, St.yaw + Mathf.Lerp(30f, -24f, k), 0f); } if (On(t, aj)) pA.To("crouch", 8f, 0.6f); if (On(t, al)) { pA.To("sit", 7f, 0.45f); pA.Kick("squash", -3f); pA.Feel("neutral"); pA.look = St.W(-0.42f, 0.9f, 1.4f); }
                    // ---- one. One wall
                    if (On(t, 40.82f)) { heap.melt.v -= 1.2f; Chips(St.W(-0.44f, 0.36f, 1.42f), 5, 0.6f); } if (On(t, 40.86f)) { Cue("finger", t); Ring_(St.W(-0.44f, 0.75f, 1.5f), 9, 0.16f, 1.3f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.016f); armUp = true; pP.Reset(); pP.Cut("UpArm.R 0 80 0; LoArm.R 0 6 0"); Index('R', true); }
                    if (armUp) { float k = Mathf.Clamp01((t - 40.86f) / 0.14f), y = 0.87f * (1f - Mathf.Pow(1f - k, 2.4f)) + 0.05f * Mathf.Sin(Mathf.Min(1f, (t - 40.86f) / 0.4f) * Mathf.PI) - 0.08f * S(42.05f, 42.3f, t) - 1.0f * S(43.02f, 43.22f, t), wag = 0.060f * Mathf.Sin((t - 41f) * 9.5f) * S(41.2f, 41.4f, t) * (1f - S(41.7f, 41.85f, t)); Man(0f, 0f, St.yaw, "Idle", Mood.Calm, Tool.None, -5f); P.transform.position = St.W(-0.44f + 0.27f, -0.88f, 1.34f); finger = St.W(-0.44f + wag, y - 0.08f, 1.40f); pP.reachR = finger; pP.Now("ik.R", 1f); pP.palmR = (V(0.28f - wag * 7f, 1f, 0f), V(-0.72f, 0.1f, 0.75f)); }
                    // ---- meow
                    if (On(t, 40.96f)) { pB.look = lens; pB.Feel("neutral"); } if (On(t, 41.05f)) { Cue("meow", t); Ring_(St.W(0.02f, 0.80f, 1.45f), 10, 0.18f, 1.2f, new Color(1f, 0.75f, 0.85f, 0.9f), 0.016f); pB.To("@tall; H -40; HD 26; N 8", 6f, 0.45f); pB.Go("mouth", 0.95f, 7f, 0.5f).Go("open", 0.62f, 7f, 0.6f); pB.Kick("squash", 2f); } if (On(t, 41.55f)) { pB.Go("mouth", 0f, 6f, 0.8f).Go("open", 0.92f, 5f, 0.6f); } if (On(t, 41.68f)) { pB.Feel("smug", 3f, 0.7f); pB.Tail("hook"); } if (On(t, 41.5f)) pA.look = lens; if (On(t, 41.92f)) { pA.look = St.W(-0.44f, 0.95f, 1.4f); }

                    // ==== d19  "Wishlist it on Steam... before he finishes one."  The same take goes on.
                    if (t > 42.55f) D19();
                    void D19()
                    {
                        const float P1 = 46.02f, P2 = 46.14f, rip = 47.0f, hit = 47.27f; const float hs = 0.96f; Vector3 up = St.W(0f, 2.1f, 0.2f);
                        if (On(t, 42.62f)) { pA.look = pB.head.position; pA.Feel("neutral"); } if (On(t, 42.66f)) { pB.look = pA.head.position; pB.Feel("smug"); } if (On(t, 42.85f)) { pA.look = up; pB.look = up; Both(p => p.Feel("neutral")); } if (On(t, 43.0f)) Cue("arm_down", t);
                        if (On(t, 43.26f)) { armUp = false; Index('R', false); pP.Reset(); ManAway(); last.g.transform.position = St.W(-0.40f, 0.47f, 1.55f); }
                        if (On(t, 43.12f)) { Cue("unroll", t); post.Show(true); Chips(St.W(-0.5f, 2.3f, 0.1f), 5, 0.5f); Chips(St.W(0.5f, 2.3f, 0.1f), 5, 0.5f); }
                        if (On(t, 43.50f)) { Cue("snap", t); Bump(t, 1.2f); Punch(t, 0.05f); Shine(St.W(0f, 1.6f, 0.3f), 12, 1.05f, 0.17f); foreach (float sx in new[] { -0.8f, 0f, 0.8f }) Dust(St.W(sx, 0.95f, 0.2f), 0.7f); foreach (var g in logo) g.SetActive(false); post.wall.SetActive(true); post.sway.v = 5f; Both(p => { p.Kick("squash", -3.5f); p.Go("ear.L", -30f, 9f, 0.4f).Go("ear.R", -30f, 9f, 0.4f).Go("pupil", 0.36f, 8f, 0.5f); }); } if (On(t, 43.85f)) Both(p => { p.Go("ear.L", 0f, 4f).Go("ear.R", 0f, 4f).Go("pupil", 0.62f, 4f); p.look = lens; });
                        // the head comes up under its own hat
                        if (On(t, 43.96f)) { heap.melt.v -= 1.3f; pP.Reset(); pP.Cut("UpArm.L 0 78 0; UpArm.R 0 -78 0; LoArm.L 0 0 -8; LoArm.R 0 0 8"); pP.Feel("empty", 6f, 0.5f, true); pP.Now("open", 0.30f); pP.ground = false; Lips3(0.05f, 0.012f, -0.2f, 0f, 1f); pP.look = lens; }
                        if (On(t, 44.0f)) { Cue("head", t); popped = true; hatG.SetActive(false); P.HatVisible(true); Chips(St.W(0.52f, 0.45f, 1.5f), 10, 0.8f); Dust(St.W(0.52f, 0.40f, 1.6f), 0.5f); pP.Kick("squash", 3f); pB.look = pP.head.position; pA.look = pP.head.position; }
                        if (popped && t < hit) { float y = -0.80f - 0.60f * (1f - Out3(44.0f, 44.14f, t)) + 0.05f * Mathf.Sin(Mathf.Clamp01((t - 44.05f) / 0.3f) * Mathf.PI), turn = 12f * (S(44.32f, 44.52f, t) - S(45.18f, 45.36f, t)); P.transform.SetPositionAndRotation(St.W(0.55f, y - 0.35f * S(hit - 0.09f, hit, t), 1.32f), Quaternion.Euler(0f, St.yaw + turn, 0f)); }
                        if (On(t, 44.14f)) { pP.Go("open", 0.95f, 8f, 0.5f); } if (On(t, 44.22f)) { pP.Go("lx", -0.95f, 8f, 0.8f).Go("ly", 0.3f); } if (On(t, 44.32f)) { pP.Go("lx", 0f, 6f, 0.8f).Go("ly", 0f); pP.look = St.W(-1.6f, 1.55f, 0.35f); pP.Feel("panic", 6f, 0.5f); pP.Go("brow", 0.2f); Lips3(0.045f, 0.060f, 0f); } if (On(t, 44.62f)) { Cue("reads", t); pP.Feel("tender", 4f, 0.6f); pP.Go("brow", 0.25f); Lips3(0.08f, 0.030f, 0.5f, 0.4f, 0.2f); } if (Tick(t, 44.7f, 45.15f, 0.16f, out int rd)) pP.Add(rd % 2 == 0 ? "HD 0 0 9" : "HD 5 0 -7", 4f, 0.7f);
                        if (On(t, 45.18f)) { pP.Add(""); pP.look = lens; } if (On(t, 45.30f)) { Cue("proud", t); Shine(pP.head.position + St.W(0f, 0.05f, 0.3f) - St.at, 7, 0.42f, 0.13f); for (int i = 0; i < 3; i++) { int q = i; Ink("heart", () => pP.head.position + Vector3.up * 0.40f + cam.transform.right * 0.15f * (q - 1), 0.12f, 0.8f, Vector3.up * (0.5f + 0.15f * q)); } pP.Feel("happy", 7f, 0.45f); Lips3(0.115f, 0.062f, 0.62f, 0.55f); pP.Kick("hop", 0.7f); pP.Kick("squash", 3f); } if (Tick(t, 45.45f, 46.2f, 0.26f, out int nd)) pP.Go("tilt", nd % 2 == 0 ? 8f : -8f, 3.4f, 0.55f);
                        // the cats have the same thought, slowly
                        if (On(t, 45.38f)) { Cue("same_thought", t); pA.look = pB.head.position; pB.look = pA.head.position; Both(p => { p.how2(1.7f, 0.9f); p.Feel("neutral", 4f, 0.6f); p.Go("open", 0.72f, 4f, 0.7f); }); } if (On(t, 45.72f)) { Both(p => p.Feel("smug", 4f, 0.6f)); pB.Tail("flick"); } if (On(t, 45.88f)) { pA.To("crouch", 8f, 0.5f); pA.how2(3.4f, 0.62f); } if (On(t, 46.0f)) { pB.To("crouch", 8f, 0.5f); pB.how2(3.4f, 0.62f); }
                        foreach (var (c, p, s0, at, from) in new[] { (A, pA, -hs, P1, foot), (B, pB, hs, P2, crown) })
                        {
                            float th = at + 0.21f; if (On(t, at)) { Cue("leap", t); p.ground = false; p.To(Cling, 9f, 0.6f); p.look = null; p.Kick("squash", 4f); p.Tail(""); Chips(from + Vector3.up * 0.05f, 5, 0.6f); if (p == pB) heap.melt.v -= 1.0f; } if (t >= at && t < th) { float k = Mathf.InverseLerp(at, th, t); Vector3 to = St.W(s0, 1.56f, 0.27f); c.transform.SetPositionAndRotation(Vector3.Lerp(from, to, k) + Vector3.up * 0.9f * k * (1f - k), Quaternion.Euler(0f, St.yaw + (s0 < 0f ? 1f : -1f) * -180f * S(0f, 0.7f, k), 0f)); }
                            if (On(t, th)) { Cue("thump", t); Ring_(St.W(s0, 2.05f, 0.3f), 11, 0.24f, 1.9f, new Color(1f, 0.97f, 0.88f, 0.9f)); p.Now("squash", 0.66f); p.Go("squash", 1f, 5f, 0.32f); Bump(t, 1.0f); Dust(St.W(s0, 2.1f, 0.12f), 0.5f); post.sway.v += 2.2f; pP.Kick("squash", -2f); } if (t >= th && t < rip) Hang(c, p, s0, K(t, th, 2.20f, th + 0.06f, 2.13f, th + 0.16f, 2.16f), t); if (On(t, 46.46f)) { p.look = P.HeadPoint; float g = s0 < 0f ? 1f : -1f; p.Add("N 0 0 " + (-g * 40f).ToString(Inv) + "; C 0 0 " + (-g * 14f).ToString(Inv) + "; HD 0 0 " + (-g * 10f).ToString(Inv), 6f, 0.6f); p.still = true; }
                        }
                        if (On(t, 46.40f)) { Cue("uh_oh", t); pP.still = true; pP.Go("tilt", 0f); Lips3(0.105f, 0.030f, 0.30f, 0.9f, 0.25f); pP.Go("open", 0.98f).Go("low", 0f).Go("pupil", 0.36f).Go("brow", 0.6f); } if (On(t, 46.56f)) pP.Go("lx", -0.95f, 9f, 0.8f); if (On(t, 46.74f)) { pP.Go("lx", 0.95f, 9f, 0.8f); Lips3(0.07f, 0.014f, -0.15f, 0f, 0.3f); } if (On(t, 46.90f)) { pP.Go("lx", 0f, 9f, 0.8f); }
                        // and down it comes
                        if (On(t, rip - 0.06f)) Both(p => { p.look = null; p.Add("E -20", 9f, 0.6f); }); if (On(t, rip)) { Cue("rip2", t); Punch(t, 0.05f); Bump(t, 1.0f); pP.Feel("panic", 9f, 0.4f); pP.Go("brow", 0.7f).Go("size", 1.25f); Lips3(0.075f, 0.10f, -0.2f, 0f, 0.7f); }
                        foreach (var (c, p, s0) in new[] { (A, pA, -hs), (B, pB, hs) })
                        {
                            Vector3 seat = St.W(s0 * 0.58f, 0.02f, 2.08f), low = St.W(s0, 0.02f, 0.55f); if (t >= rip && t < hit) { float y = 2.16f - 1.66f * Fall(t, rip, hit, 1.6f); Hang(c, p, s0, y, t, 0.4f); if (Tick(t, rip, hit, 0.034f, out int n2)) Sparks(St.W(s0, y, 0.06f), 4, 1.2f); if (Tick(t, rip, hit, 0.045f, out int n)) Chips(St.W(s0 * 0.95f, y, 0.08f), 3, 0.9f); }
                            if (On(t, hit)) { Unhang(p); p.Add(""); p.To("crouch", 9f, 0.6f); p.still = false; } float a0 = hit + 0.02f, a1 = hit + 0.23f; if (t >= hit && t < a1) { float k = Mathf.InverseLerp(a0, a1, t); c.transform.SetPositionAndRotation(Vector3.Lerp(low, seat, k) + Vector3.up * 0.9f * k * (1f - k), Quaternion.Euler(0f, St.yaw + (s0 < 0f ? 20f : -20f) * (1f - k), 0f)); } if (On(t, a1)) { Cue("sit", t); c.transform.SetPositionAndRotation(seat, Quaternion.Euler(0f, St.yaw + (s0 < 0f ? -6f : 6f), 0f)); p.To("@sit; HD 14; N 14", 8f, 0.45f); p.Now("squash", 0.72f).Go("squash", 1f, 5f, 0.35f); p.Feel("neutral", 8f, 0.6f); p.look = lens; }
                        }
                        if (On(t, hit)) { Cue("buried2", t); pP.Reset(); ManAway(); lips.Off(); moOn = false; popped = false; draped = true; bump.x = 0.30f; Bump(t, 1.9f); Punch(t, 0.06f); Ring_(St.W(0.4f, 0.65f, 1.9f), 16, 0.45f, 2.8f, new Color(1f, 0.97f, 0.88f, 0.9f), 0.03f); P.HatVisible(false); hatG.SetActive(true); hatDown = true; hatG.transform.SetPositionAndRotation(St.W(0.54f, 1.0f, 1.36f), HatRest); for (int i = 0; i < 4; i++) Dust(St.W(-0.2f + 0.3f * i, 0.25f, 1.9f), 0.9f); Chips(St.W(0.4f, 0.7f, 1.4f), 26, 1.3f, 0.055f); heap.melt.v -= 2.0f; }
                        if (On(t, 47.62f)) { Cue("sigh2", t); Dust(St.W(0.5f, 0.42f, 1.7f), 0.5f); } if (On(t, 47.85f)) { Cue("blink2", t); Both(p => p.Go("open", 0.02f, 9f, 0.9f)); } if (On(t, 47.97f)) Both(p => p.Go("open", 0.95f, 7f, 0.7f)); if (On(t, 48.12f)) { pB.Feel("smug", 4f, 0.7f); pA.Go("tilt", 7f, 3f, 0.6f); Both(p => p.Tail("hook")); }
                    }
                }, t =>
                {
                    float dt = 1f / Fps; Flutter(t > 40f ? 1.9f : 1.0f); if (wave.g.activeSelf)
                    {
                        float k = Mathf.InverseLerp(39.33f, bury, t), bend = 3.75f * Mathf.Pow(k, 2.0f), L = Mathf.Lerp(2.33f, 3.35f, S(0.15f, 0.9f, k)); for (int i = 0; i <= wave.nu; i++) { float u = i / (float)wave.nu, y = 0.02f + 0.0f * k, z = 0.008f + 0.05f * k, rag = 0.10f * Mathf.Abs(Rough(u * 0.9f, 4f)) * Mathf.Clamp01(k * 8f), ds = (L - rag) / wave.nv; for (int j = 0; j <= wave.nv; j++) { float s = j / (float)wave.nv, th = bend * Mathf.Pow(s, 1.25f) + 0.18f * k * Mathf.Sin(u * 5f + s * 6f - t * 14f); wave.p[j * (wave.nu + 1) + i] = V(-(Mathf.Lerp(-0.69f, 0.69f, u) * (1f + 0.45f * k * s) + 0.02f * Rough(s * 2f, i == 0 ? 2f : 5f) * (i == 0 || i == wave.nu ? 1f : 0f)), y, z); wave.uv[j * (wave.nu + 1) + i] = new Vector2(Mathf.Lerp(-0.69f, 0.69f, u) / Tile + 0.07f, s); y += Mathf.Cos(th) * ds; z += Mathf.Sin(th) * ds; } } wave.Push();
                    }
                    if (buried) heap.Step(dt, t); post.Step(dt, t);
                    if (draped) { bump.goal = bump.was = t > 47.6f ? 0.05f : 0.17f; bump.Step(4.4f, 0.34f, 0f, dt); post.Drape(bump.x); float hy = Heap.Hill(0.54f, 0.08f) + bump.x + 0.10f, fall = Mathf.Clamp01((t - 47.27f) / 0.20f); hatG.transform.position = St.W(0.54f, hy + 0.55f * (1f - fall * fall), Heap.Z + 0.08f); hatG.transform.rotation = Quaternion.AngleAxis(30f * (1f - fall), Vector3.right) * HatRest; if (On(t, 47.47f)) { Cue("hat2", t); bump.v -= 0.8f; } }
                    if (hatG.activeSelf && !hatDown) { hv += Vector3.down * 9.8f * dt; hatG.transform.position += hv * dt; hatG.transform.rotation = Quaternion.Euler(hw * dt) * hatG.transform.rotation; var rest = St.W(0.56f, Heap.Hill(0.56f, 0.30f) + 0.11f, Heap.Z + 0.30f); if (hv.y < 0f && hatG.transform.position.y < rest.y) { hatDown = true; Cue("hat", t); hatG.transform.position = rest; hatG.transform.rotation = HatRest; Dust(rest, 0.5f); heap.melt.v += 0.8f; } }
                    if (armUp) { pP.head.localScale = Vector3.one * 0.001f; }
                    if (t > 40.9f && t < 43.02f) { last.g.SetActive(true); Vector3 tipAt = pP.Bone("Hand.R").position + Vector3.up * 0.25f; float k = Mathf.InverseLerp(40.9f, 42.0f, t), a = (1f - k) * 11f; last.g.transform.position = tipAt + St.W(0.24f * Mathf.Sin(a) * (1f - k), 1.7f * (1f - k), 0f) - St.at; last.g.transform.rotation = Quaternion.Euler(0f, St.yaw + 180f, 0f) * Quaternion.Euler(-24f, 0f, 24f * Mathf.Cos(a) * (1f - k) + 6f); }
                }, t =>
                {
                    float y = K(t, 34.5f, 4.55f, 36f, 4.75f, zero, 4.85f, zero + 0.35f, 5.34f, 40.8f, 5.20f, 42.6f, 4.80f, 42.95f, 4.82f, 43.5f, 5.22f, 46.8f, 4.98f, 47.05f, 4.98f, 47.25f, 5.24f, 48.6f, 5.02f), z = K(t, 34.5f, 1.16f, 36f, 1.27f, zero, 1.27f, zero + 0.4f, 1.20f, 40.2f, 1.13f, 42.6f, 1.08f, 42.95f, 1.08f, 43.5f, 1.25f), tz = K(t, 34.5f, 1.24f, 36f, 1.38f, zero, 1.37f, zero + 0.4f, 1.25f, 40.2f, 1.12f, 42.6f, 1.06f, 42.95f, 1.06f, 43.5f, 1.24f), f = K(t, 34.5f, 46.5f, 36f, 48.9f, 39.4f, 48.9f, 40.6f, 46.4f); Lens(t, 0f, y, z, 0f, 0.6f, tz, f, 0.12f);
                }, Edge, second ? 34.0f : -1f);
            }

            // ================================================================== props of the second round
            static Material Metal => Toon(new Color(0.72f, 0.74f, 0.78f));
            /// <summary>An open can of paint, origin on the floor.</summary>
            static GameObject Can(bool pink, float r = 0.150f, float h = 0.27f)
            {
                var g = Group("Can"); Prim(PrimitiveType.Cylinder, g.transform, V(0f, h * 0.5f, 0f), V(r * 2f, h * 0.5f, r * 2f), Metal); Prim(PrimitiveType.Cylinder, g.transform, V(0f, h * 0.47f, 0f), V(r * 2.04f, h * 0.30f, r * 2.04f), Toon(pink ? Pink : Mint)); Form(Ring(r, 0.010f), g.transform, V(0f, h, 0f), Vector3.one, Metal); Form(Ring(r, 0.007f), g.transform, V(0f, h * 0.13f, 0f), Vector3.one, Metal);
                var wetM = Toon(pink ? Pink * 1.05f : Mint * 1.05f); wetM.SetShaderPassEnabled("SRPDefaultUnlit", false); var top = Prim(PrimitiveType.Cylinder, g.transform, V(0f, h + 0.001f, 0f), V(r * 1.90f, 0.003f, r * 1.90f), wetM); top.name = "Wet"; for (int i = 0; i < 3; i++) { float a = 2.4f + i * 0.55f, l = 0.05f + 0.035f * i % 0.07f; Prim(PrimitiveType.Capsule, g.transform, V(r * 1.02f * Mathf.Cos(a), h - l * 0.5f, r * 1.02f * Mathf.Sin(a)), V(0.026f, l, 0.018f), wetM); }
                var paper = Prim(PrimitiveType.Sphere, g.transform, V(0f, h * 0.47f, r * 0.995f), V(0.12f, 0.10f, 0.02f), Toon(Milk)); paper.GetComponent<Renderer>().sharedMaterial.SetShaderPassEnabled("SRPDefaultUnlit", false); return g;
            }
            /// <summary>A paint roller: origin = the end of the handle, the sleeve is at the far end of the local y axis, 0.42 m away, and lies along x.</summary>
            class Roller { public readonly GameObject g; readonly Material skin; readonly Transform sleeve; public Roller(bool pink) { g = Group("FilmRoller"); var steel = Metal; Prim(PrimitiveType.Capsule, g.transform, V(0f, 0.05f, 0f), V(0.040f, 0.075f, 0.040f), Toon(new Color(0.93f, 0.62f, 0.20f))); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 0.20f, 0f), V(0.013f, 0.085f, 0.013f), steel); Prim(PrimitiveType.Cylinder, g.transform, V(0.065f, 0.285f, 0f), V(0.013f, 0.066f, 0.013f), steel, Quaternion.Euler(0f, 0f, 90f)); Prim(PrimitiveType.Cylinder, g.transform, V(0.130f, 0.350f, 0f), V(0.013f, 0.066f, 0.013f), steel); Prim(PrimitiveType.Cylinder, g.transform, V(0.02f, 0.415f, 0f), V(0.013f, 0.115f, 0.013f), steel, Quaternion.Euler(0f, 0f, 90f)); skin = Toon(pink ? Pink : Mint); sleeve = Prim(PrimitiveType.Cylinder, g.transform, V(-0.01f, 0.415f, 0f), V(0.088f, 0.108f, 0.088f), skin, Quaternion.Euler(0f, 0f, 90f)).transform; }
                public void Dye(bool pink) => skin.SetColor("_BaseColor", pink ? Pink : Mint); public void Turn(float a) => sleeve.localRotation = Quaternion.Euler(a, 0f, 90f);
                /// <summary>From this hand to that place.</summary>
                public void Aim(Vector3 hand, Vector3 head, Vector3 face) { g.transform.position = hand; g.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(face, head - hand), head - hand); }
                public Vector3 Head => g.transform.TransformPoint(V(0f, 0.415f, 0f)); }
            /// <summary>His brush for the paste.</summary>
            static GameObject Brush() { var g = Group("Brush"); Prim(PrimitiveType.Capsule, g.transform, V(0f, 0.02f, 0f), V(0.030f, 0.085f, 0.030f), Toon(new Color(0.93f, 0.62f, 0.20f))); Prim(PrimitiveType.Cube, g.transform, V(0f, 0.125f, 0f), V(0.11f, 0.045f, 0.035f), Metal); Prim(PrimitiveType.Cube, g.transform, V(0f, 0.185f, 0f), V(0.105f, 0.085f, 0.030f), Toon(Milk)); return g; }
            const string Reads = "S 3; C 4; HD 6; UpArm.L -8 44 -52; UpArm.R -8 -44 52; LoArm.L 0 0 -62; LoArm.R 0 0 62", SitCat = "@sit; HD 14; N 14";

            // ================================================================== d02  "The house came with cats."
            static IEnumerator D02()
            {
                wall = new Film(-2.4f, 2.4f); PutMan(St, 0f, 1.15f); pP.Cut(Reads); pP.Hand('L', "stop").Hand('R', "stop"); pP.Feel("neutral", 6f, 0.5f, true); pP.Now("brow", 0.25f); Lips3(0.055f, 0.010f, 0.15f, 0f, 1f); Put(A, St, -0.23f, 1.98f); Put(B, St, 0.23f, 1.98f); Both(p => { p.Cut(SitCat); p.Feel("bored", 6f, 0.5f, true); p.still = true; }); Vector3 low = T(0f, 3.7f, 0.42f); pA.look = pB.head.position + Vector3.up * 0.9f; pB.look = pA.head.position + Vector3.up * 0.9f;
                var deed = new Sheet("Contract", 6, 14, null, Matt(new Color(1.10f, 1.08f, 1.03f), Own("contract.png")), mBack); yield return Settle(8); float drop = 0f, curl = 0f;
                yield return Roll(3.0f, 4.95f, t =>
                {
                    // his eyes run along the lines, row by row
                    if (t < 3.47f) { float row = Mathf.Repeat((t - 2.5f) / 0.155f, 1f); pP.Now("lx", Mathf.Lerp(-0.75f, 0.75f, row)).Now("ly", -0.45f - 0.30f * Mathf.Clamp01(t - 2.7f)); if (Tick(t, 2.5f, 3.47f, 0.155f, out int r)) { Lips3(0.045f + 0.012f * (r % 2), 0.010f + 0.018f * (r % 3) * 0.6f, 0.05f, 0f, 0.7f); pP.Go("tilt", r % 2 == 0 ? 3f : -3f, 4f, 0.7f); } }
                    if (On(t, 3.48f)) { Cue("huh", t); pP.Feel("panic", 8f, 0.5f); pP.Go("brow", 0.7f).Go("pupil", 0.34f).Go("size", 1.15f).Go("lx", 0f).Go("ly", -0.2f); pP.Kick("hop", 0.35f); Lips3(0.040f, 0.050f, 0f, 0f, 0.6f); Ink("what", () => pP.head.position + cam.transform.right * 0.27f + Vector3.up * 0.30f - cam.transform.forward * 0.25f, 0.20f, 0.55f, Vector3.up * 0.15f, 0f, -10f); }
                    if (On(t, 3.60f)) { pP.Add("HD 24; N 8; S 4", 7f, 0.6f); pP.Go("ly", -0.9f); }
                    if (On(t, 3.90f)) { Cue("cats", t); Both(p => { p.how2(9f, 0.55f); p.look = low; p.Feel("neutral", 9f, 0.5f); p.Go("pupil", 0.72f).Go("size", 1.16f).Go("open", 1.02f); p.Kick("squash", 1.6f); }); Bump(t, 0.6f); Punch(t, 0.05f); }
                    if (On(t, 4.25f)) { Cue("blink", t); Both(p => p.Go("open", 0.02f, 9f, 0.9f)); } if (On(t, 4.36f)) Both(p => p.Go("open", 1.02f, 8f, 0.7f)); if (On(t, 4.50f)) { Cue("tails", t); pA.To("@sit; HD 14; N 14; T -62 -10 10 20 24 70", 5f, 0.5f); pB.To("@sit; HD 14; N 14; T -62 -10 10 20 24 70", 5f, 0.5f); Both(p => p.Feel("smug", 4f, 0.6f)); }
                    if (On(t, 4.82f)) Both(p => { p.To("crouch", 9f, 0.6f); p.Kick("squash", -3f); }); if (On(t, 4.95f)) { Cue("dash", t); Both(p => { p.To("", 9f, 1f); p.look = null; }); Dust(St.W(-0.25f, 0.05f, 2f), 0.8f); Dust(St.W(0.25f, 0.05f, 2f), 0.8f); }
                    if (t >= 4.95f) { float k = (t - 4.95f) / 0.35f; Trot(A, St.W(-0.23f, 0.02f, 1.98f), St.W(-2.2f, 0.02f, 1.7f), Mathf.Min(0.99f, k * k * 0.5f + k * 0.5f), 7f, "Run"); Trot(B, St.W(0.23f, 0.02f, 1.98f), St.W(2.2f, 0.02f, 1.7f), Mathf.Min(0.99f, k * k * 0.5f + k * 0.5f), 7f, "Run"); if (k < 0.7f) { Dash(A.Mid, St.W(-1f, 0f, 0f) - St.at, 4, 0.13f); Dash(B.Mid, St.W(1f, 0f, 0f) - St.at, 4, 0.13f); } }
                    drop = K(t, 3.42f, 0f, 3.55f, -0.03f, 3.74f, 0.20f); curl = 0.02f * Mathf.Sin(t * 9f); var o = P.transform.position; var q = P.transform.rotation; float cy = 1.02f - drop; pP.reachL = o + q * V(-0.255f, cy - 0.12f, 0.47f); pP.reachR = o + q * V(0.255f, cy - 0.12f, 0.47f); pP.Now("ik.L", 1f).Now("ik.R", 1f); pP.palmL = (V(0.22f, 0.95f, 0.10f), V(0.95f, -0.2f, 0.1f)); pP.palmR = (V(-0.22f, 0.95f, 0.10f), V(-0.95f, -0.2f, 0.1f));
                }, t =>
                {
                    var o = P.transform.position; var q = P.transform.rotation * Quaternion.Euler(16f, 0f, 1.5f * Mathf.Sin(t * 5f)); Vector3 c = o + P.transform.rotation * V(0f, 1.10f - drop, 0.52f); for (int j = 0; j <= 14; j++) for (int i = 0; i <= 6; i++) { float a = i / 6f * 2f - 1f, b = j / 14f * 2f - 1f; deed.p[j * 7 + i] = c + q * V(-a * 0.19f, b * 0.265f, 0.025f * a * a + curl * b * b + (b < -0.8f ? 0.03f * (b + 0.8f) : 0f)); deed.uv[j * 7 + i] = new Vector2(i / 6f, j / 14f); } deed.Push(); Flutter(1f);
                }, t =>
                {
                    float d = t < 3.66f ? 0f : 1f + 0.075f * Mathf.Exp(-(t - 3.86f) * 11f) * Mathf.Sin((t - 3.86f) * 38f); if (t >= 3.66f && t < 3.86f) d = Fall(t, 3.66f, 3.86f, 1.9f); Lens(t, 0.06f * (1f - d), Mathf.Lerp(3.22f, 3.72f, d), Mathf.LerpUnclamped(1.36f, 0.42f, d), 0f, Mathf.Lerp(1.0f, 1.4f, d), Mathf.LerpUnclamped(1.36f, 0.44f, d), 39f, 0.3f);
                });
            }

            // ================================================================== d03  "In Not Me-Ow, you and a friend ARE the cats."
            static IEnumerator D03()
            {
                wall = new Film(-2.4f, -1.30f, -0.28f, 0.30f, 1.32f, 2.4f); foreach (int i in new[] { 0, 1, 2, 3, 4 }) wall.keep[i] = i == 2 ? 0.6f : 0.85f; Logo(1.60f, 1.80f); Both(p => p.Feel("manic", 6f, 0.5f, true)); Both(p => { p.ground = false; p.Cut(Cling); }); Away(A); Away(B); Vector3 lens = T(0f, 5.0f, 0.8f); var claws = new Claws(-0.50f, 2.02f); const float SA = -0.72f, SB = 0.73f, Cut_ = 5.40f; Brows(false); float FoldAt(float paw) => paw > 0.95f ? paw + 0.02f : Mathf.Lerp(0.03f, 0.97f, Mathf.InverseLerp(0.68f, 0.95f, paw)); yield return Settle(4, t => { Hang(A, pA, SA, 1.95f, t); Hang(B, pB, SB, 6f, t); }); float pa = 1.95f, pb = 2.10f;
                yield return Roll(5.0f, 8.65f, t =>
                {
                    // 1. close: one grin into the lens, then four claws go in and open the wall
                    if (t < Cut_)
                    {
                        Hang(A, pA, SA, 1.95f, t); float up = K(t, 4.5f, 1.97f, 4.80f, 2.13f, 5.06f, 2.17f), y = t < 5.06f ? up : t < 5.10f ? Mathf.Lerp(2.17f, 2.00f, (t - 5.06f) / 0.04f) : 2.00f - 0.56f * Fall(t, 5.10f, 5.33f, 1.25f), near = t < 5.06f ? K(t, 4.5f, 0.055f, 4.80f, 0.24f, 5.06f, 0.27f) : Mathf.Lerp(0.27f, 0.055f, Mathf.Clamp01((t - 5.06f) / 0.04f)); pA.reachR = St.W(-0.50f, y, near); claws.Open(t < 5.10f ? 2.02f : y, t);
                        if (On(t, 4.6f)) { pA.look = cam.transform.position; pA.Add("N 6 0 -26; C 0 0 -10; HD 10 0 -14", 6f, 0.6f); } if (On(t, 5.04f)) { pA.look = St.W(-0.50f, 1.8f, 0f); pA.Add("N 6 0 -20; C 0 0 -8; HD 12 0 -8", 9f, 0.5f); }
                        if (On(t, 5.10f)) { Cue("slash", t); Bump(t, 1.5f); Punch(t, 0.05f); pA.Kick("squash", 3f); Ring_(St.W(-0.50f, 2.0f, 0.08f), 10, 0.08f, 1.3f, new Color(1f, 0.95f, 0.8f, 1f), 0.016f); Chips(St.W(-0.50f, 1.98f, 0.06f), 10, 0.9f, 0.05f); }
                        if (Tick(t, 5.10f, 5.34f, 0.034f, out int c)) { for (int q = 0; q < 4; q++) Sparks(St.W(claws.X(q), y, 0.05f), 1, 0.8f); Chips(St.W(-0.50f + 0.05f * (c % 3 - 1), y, 0.07f), 2, 0.75f, 0.026f + 0.02f * (c % 3)); }
                    }
                    // 2. wide: each of them rides a whole breadth of paper down to the floor
                    if (On(t, Cut_)) { Brows(true); claws.Close(); Both(p => p.Add("")); pA.look = null; pA.Feel("happy", 8f, 0.5f, true); Cue("ride", t); }
                    if (t >= Cut_ && t < 5.80f) { pa = 2.10f - 1.42f * Fall(t, 5.42f, 5.79f, 1.35f); Hang(A, pA, SA + 0.03f * Mathf.Sin(t * 40f), pa, t, 1.2f); wall.Peel(1, FoldAt(pa)); }
                    if (t >= Cut_ && t < 5.50f) { float k = Mathf.InverseLerp(Cut_ - 0.03f, 5.50f, t); Hang(B, pB, SB, Mathf.Lerp(3.0f, 2.14f, k), t, 0f, Mathf.Lerp(0.45f, 0.25f, k)); Dash(B.Mid + Vector3.up * 0.2f, Vector3.down, 3, 0.16f, 0.8f); }
                    if (On(t, 5.50f)) { Cue("splat", t); pB.Now("squash", 0.7f).Go("squash", 1f, 6f, 0.35f); Bump(t, 0.9f); Ring_(St.W(SB, 2.05f, 0.25f), 11, 0.28f, 2.0f, new Color(1f, 0.95f, 0.8f, 0.9f)); }
                    if (t >= 5.50f && t < 5.92f) { pb = 2.14f - 1.46f * Fall(t, 5.53f, 5.91f, 1.35f); Hang(B, pB, SB - 0.03f * Mathf.Sin(t * 40f), pb, t, 1.2f); wall.Peel(3, FoldAt(pb)); }
                    if (Tick(t, Cut_, 5.90f, 0.034f, out int d))
                    {
                        if (t < 5.79f) { Chips(St.W(SA + (d % 2 == 0 ? 0.40f : -0.40f), pa + 0.05f, 0.08f), 3, 0.95f, d % 3 == 0 ? 0.10f : 0.05f); Sparks(St.W(SA + 0.115f, pa, 0.06f), 2, 1.1f); Sparks(St.W(SA - 0.115f, pa, 0.06f), 2, 1.1f); Dash(A.Mid + Vector3.up * 0.3f, Vector3.down, 2, 0.16f, 0.6f); }
                        if (t > 5.53f) { Chips(St.W(SB + (d % 2 == 0 ? 0.40f : -0.40f), pb + 0.05f, 0.08f), 3, 0.95f, d % 3 == 0 ? 0.10f : 0.05f); Sparks(St.W(SB + 0.115f, pb, 0.06f), 2, 1.1f); Sparks(St.W(SB - 0.115f, pb, 0.06f), 2, 1.1f); Dash(B.Mid + Vector3.up * 0.3f, Vector3.down, 2, 0.16f, 0.6f); }
                    }
                    if (On(t, 5.80f)) { Cue("land", t); Bump(t, 1.1f); Dust(St.W(SA, 0.05f, 0.5f), 1.1f); Chips(St.W(SA, 0.25f, 0.4f), 10, 1.2f, 0.07f); pA.Now("squash", 0.62f).Go("squash", 1.15f, 8f, 0.4f); } if (On(t, 5.92f)) { Cue("land", t); Bump(t, 1.1f); Dust(St.W(SB, 0.05f, 0.5f), 1.1f); Chips(St.W(SB, 0.25f, 0.4f), 10, 1.2f, 0.07f); pB.Now("squash", 0.62f).Go("squash", 1.15f, 8f, 0.4f); }
                    if (t >= 5.72f) wall.Peel(1, 1.05f - 1.03f * Fall(t, 5.72f, 5.88f, 1.3f)); if (t >= 5.84f) wall.Peel(3, 1.05f - 1.03f * Fall(t, 5.84f, 6.0f, 1.3f)); wall.Peel(0, t < 5.84f ? 2.35f : 2.35f - 2.32f * Fall(t, 5.84f, 6.16f, 1.6f)); wall.Peel(4, t < 5.94f ? 2.35f : 2.35f - 2.32f * Fall(t, 5.94f, 6.24f, 1.6f));
                    // 3. the last breadth hangs in the middle: both jump on it, and there is the name
                    void Leap(PlayerCat c, Puppet p, float from, float to, float a, float b) { if (t < a || t >= b) return; float k = Mathf.InverseLerp(a, b, t), arc = Mathf.Sin(k * Mathf.PI) * 0.16f; Hang(c, p, Mathf.Lerp(from, to, k), Mathf.Lerp(0.68f, 1.46f, Mathf.Sqrt(k)) + arc, t, 0f, 0.25f + 0.9f * arc); Dash(c.Mid, Vector3.up, 2, 0.12f, 0.5f); }
                    Leap(A, pA, SA, -0.16f, 5.86f, 6.03f); Leap(B, pB, SB, 0.17f, 5.95f, 6.06f); float mid = 1.46f - 0.78f * Fall(t, 6.08f, 6.20f, 1.4f); if (t >= 6.03f && t < 6.20f) Hang(A, pA, -0.16f, mid, t); if (t >= 6.06f && t < 6.20f) Hang(B, pB, 0.17f, mid + 0.02f, t); if (On(t, 6.06f)) { Cue("grab", t); Bump(t, 0.6f); }
                    if (t >= 6.07f) wall.Peel(2, 2.35f - 2.32f * Fall(t, 6.07f, 6.21f, 1.5f)); if (On(t, 6.09f)) Cue("yank", t); if (Tick(t, 6.07f, 6.22f, 0.034f, out int e)) Chips(St.W(e % 2 == 0 ? 0.26f : -0.26f, wall.top[2] + 0.05f, 0.08f), 3, 0.9f, e % 2 == 0 ? 0.10f : 0.05f);
                    if (On(t, 6.20f)) { Both(p => { Unhang(p); p.Add(""); p.Cut("@duck"); p.Now("squash", 0.65f).Go("squash", 1f, 6f, 0.35f); p.look = St.W(0f, 1.7f, 0.1f); }); Put(A, St, -0.32f, 0.62f, 180f); Put(B, St, 0.34f, 0.62f, 180f); Dust(St.W(0f, 0.05f, 0.6f), 1.3f); Chips(St.W(0f, 0.25f, 0.4f), 12, 0.8f, 0.07f); }
                    if (On(t, 6.20f)) { Cue("title", t); Punch(t, 0.06f); Bump(t, 1.1f); Ring_(St.W(0f, 1.6f, 0.2f), 16, 0.95f, 2.2f, new Color(1f, 0.95f, 0.80f, 0.9f), 0.03f); Shine(St.W(0f, 1.65f, 0.25f), 9, 1.0f, 0.17f); }
                    // you: the ginger one slides in and sits; a friend: the wine red one
                    if (t >= 6.27f && t < 6.44f) { float k = Mathf.InverseLerp(6.27f, 6.44f, t); Move(A, St, Mathf.Lerp(-0.32f, -0.25f, k), Mathf.Lerp(0.62f, 1.15f, k), Mathf.Lerp(180f, 0f, k), 0.02f + 0.26f * Mathf.Sin(k * Mathf.PI)); if (k > 0.4f) pA.look = lens; } if (On(t, 6.44f)) { Cue("sit_you", t); Put(A, St, -0.25f, 1.15f); pA.To(SitCat, 8f, 0.45f); pA.Now("squash", 0.75f).Go("squash", 1f, 5f, 0.35f); pA.look = lens; Dust(St.W(-0.35f, 0.04f, 1.2f), 0.7f); Ring_(St.W(-0.25f, 0.25f, 1.25f), 9, 0.26f, 1.3f, new Color(1f, 0.80f, 0.35f, 0.95f)); }
                    if (On(t, 6.52f)) pB.look = pA.head.position; if (t >= 6.66f && t < 6.84f) { float k = Mathf.InverseLerp(6.66f, 6.84f, t); Move(B, St, Mathf.Lerp(0.34f, 0.25f, k), Mathf.Lerp(0.62f, 1.15f, k), Mathf.Lerp(-180f, 0f, k), 0.02f + 0.26f * Mathf.Sin(k * Mathf.PI)); if (k > 0.4f) pB.look = lens; } if (On(t, 6.84f)) { Cue("sit_friend", t); Put(B, St, 0.25f, 1.15f); pB.To(SitCat, 8f, 0.45f); pB.Now("squash", 0.75f).Go("squash", 1f, 5f, 0.35f); pB.look = lens; Dust(St.W(0.35f, 0.04f, 1.2f), 0.7f); Ring_(St.W(0.25f, 0.25f, 1.25f), 9, 0.26f, 1.3f, new Color(1f, 0.45f, 0.62f, 0.95f)); }
                    // ARE: one look, and a paw against a paw
                    if (t >= 7.24f) { float s = K(t, 7.24f, 0.25f, 7.36f, 0.185f); Move(A, St, -s, 1.15f, -22f * S(7.3f, 7.5f, t) * (1f - S(8.2f, 8.4f, t))); Move(B, St, s, 1.15f, 22f * S(7.3f, 7.5f, t) * (1f - S(8.2f, 8.4f, t))); if (On(t, 7.26f)) Both(p => p.Kick("hop", 0.5f)); }
                    if (On(t, 7.40f)) { pA.look = pB.head.position; pB.look = pA.head.position; Both(p => p.Feel("smug")); } if (On(t, 7.62f)) { pA.To("@sit; FL -120 -40 -10 -34 0; HD 12; N 10; C -5; S -4", 7f, 0.5f); pB.To("@sit; FR -120 -40 -10 34 0; HD 12; N 10; C -5; S -4", 7f, 0.5f); }
                    if (t >= 7.76f && t < 8.16f) { float k = Fall(t, 7.76f, 7.85f, 1.3f), b = t > 7.85f ? 0.035f * Mathf.Exp(-(t - 7.85f) * 9f) * Mathf.Abs(Mathf.Sin((t - 7.85f) * 26f)) : 0f; pA.reachL = Vector3.Lerp(St.W(-0.16f, 0.62f, 1.28f), St.W(-0.022f - b, 0.50f, 1.33f), k); pB.reachR = Vector3.Lerp(St.W(0.16f, 0.62f, 1.28f), St.W(0.022f + b, 0.50f, 1.33f), k); pA.Now("ik.L", 1f); pB.Now("ik.R", 1f); }
                    if (On(t, 7.85f)) { Cue("highfive", t); Punch(t, 0.09f); Bump(t, 0.9f); Vector3 h = St.W(0f, 0.52f, 1.40f); Ink("star", () => h, 0.30f, 0.26f); Ring_(h, 14, 0.12f, 2.4f, new Color(1f, 0.92f, 0.55f, 1f), 0.026f); Burst("star", h, 6, 0.11f, 1.5f, 0.55f); Both(p => { p.Kick("squash", 3f); p.Go("ear.L", -30f, 9f, 0.35f).Go("ear.R", -30f, 9f, 0.35f); p.Feel("happy", 8f, 0.45f); }); } if (On(t, 7.98f)) Both(p => p.Go("ear.L", 0f, 6f, 0.4f).Go("ear.R", 0f, 6f, 0.4f));
                    if (On(t, 8.16f)) { pA.reachL = null; pB.reachR = null; Both(p => p.To(SitCat, 6f, 0.5f)); } if (On(t, 8.28f)) { Cue("lens", t); Both(p => { p.look = lens; p.Feel("smug", 5f, 0.6f); p.Tail("hook"); }); }
                }, t => Flutter(t > 6.15f ? 3.0f : 1.1f), t =>
                {
                    if (t < Cut_ - 0.001f) { float k = S(4.9f, 5.4f, t); Eye(St.W(-0.02f - 0.10f * k, 1.84f - 0.06f * k, 1.78f - 0.18f * k), St.W(-0.64f, 1.80f - 0.08f * k, 0.08f), Punched(t, 41f)); Hand_(t, 0.5f); Shudder(t); Focus(0f); return; }
                    float a = K(t, 6.2f, 0f, 7.35f, 0.72f, 8.65f, 1f), o = S(Cut_, 6.10f, t); Lens(t, 0f, Mathf.Lerp(Mathf.Lerp(4.95f, 5.25f, o), 4.25f, a), Mathf.Lerp(1.20f, 0.94f, a), 0f, Mathf.Lerp(0f, 0.4f, a), Mathf.Lerp(1.20f, 0.92f, a), 43f, 0.25f);
                });
            }

            // ================================================================== d04  "He puts it up."
            static IEnumerator D04()
            {
                wall = new Film(-2.4f, -1.6f, -0.95f, -0.33f, 0.33f, 0.95f, 1.6f, 2.4f); wall.gone[3] = true; var fresh = new Sheet("Fresh", 12, 60, set.transform, mPaper, mBack); const float X0 = 0.40f, N0 = 0.74f; PutMan(St, X0, N0, 180f); pP.Cut("@m_stand; S -4"); pP.Feel("proud", 6f, 0.5f, true); Lips3(0.09f, 0.020f, 0.62f, 0f, 1f); yield return Settle(8); float s = 2.1f; Vector3 cheek = T(1.0f, 3.6f, 1.45f);
                const string High = "S -6; C -6; N -2; HD -4; UpArm.L -64 0 -62; UpArm.R -64 0 62; LoArm.L 0 0 -14; LoArm.R 0 0 14", Down = "H 16; S 16; C 8; N -10; HD -14; LL -62 88 -26; LR -62 88 -26; UpArm.L 14 0 -66; UpArm.R 14 0 66; LoArm.L 0 0 -23; LoArm.R 0 0 23; Belly 10";
                yield return Roll(8.75f, 9.95f, t =>
                {
                    s = t < 8.88f ? 1.98f : t < 9.50f ? Mathf.Lerp(1.98f, 0.10f, S(8.88f, 9.50f, t)) : 0.03f; if (On(t, 8.3f)) { pP.To(High, 6f, 0.6f); pP.look = cheek; } if (On(t, 8.75f)) { Cue("slap", t); Bump(t, 1.0f); Punch(t, 0.04f); Dust(St.W(0f, 2.1f, 0.12f), 0.7f); Ring_(St.W(0.05f, 2.0f, 0.15f), 10, 0.20f, 1.6f, new Color(1f, 0.98f, 0.9f, 0.9f)); pP.Kick("squash", 2f); } if (On(t, 8.90f)) { Cue("smooth", t); pP.To(Down, 1.9f, 0.85f); }
                    if (t < 9.86f) { float wob = 0.05f * Mathf.Sin(t * 20f) * (t > 8.9f && t < 9.5f ? 1f : 0f), pat = 0f; foreach (float p0 in new[] { 9.55f, 9.70f }) if (t > p0 - 0.07f && t < p0) pat = 0.13f * Mathf.Sin((t - p0 + 0.07f) / 0.07f * Mathf.PI); float hy = t < 8.75f ? 2.0f : t < 9.5f ? Mathf.Max(0.55f, Mathf.Lerp(1.98f, 0.10f, S(8.88f, 9.50f, t)) + 0.01f) : 0.55f; float back = t < 8.75f ? 0.22f * (1f - Fall(t, 8.62f, 8.75f, 2f)) : pat; pP.reachL = St.W(-0.13f + wob, hy, (t < 9.5f ? 0.20f : 0.075f) + back); pP.reachR = St.W(0.19f + wob, hy, (t < 9.5f ? 0.20f : 0.075f) + back); pP.Now("ik.L", 1f).Now("ik.R", 1f); pP.palmL = (V(0.1f, 1f, 0.05f), V(0f, 0f, 1f)); pP.palmR = (V(-0.1f, 1f, 0.05f), V(0f, 0f, 1f)); }
                    foreach (float p0 in new[] { 9.55f, 9.70f }) if (On(t, p0)) { Cue("pat", t); Bump(t, 0.5f); pP.Kick("squash", -1.8f); Dust(St.W(0.05f, 0.55f, 0.12f), 0.45f); Ring_(St.W(0.02f, 0.62f, 0.16f), 8, 0.14f, 1.2f, new Color(1f, 0.98f, 0.9f, 0.8f), 0.016f); } if (Tick(t, 8.95f, 9.8f, 0.13f, out int w)) { { pP.Go("sway", w % 2 == 0 ? 0.35f : -0.35f, 5f, 0.45f); pP.Add(w % 2 == 0 ? "H 0 5 7; Belly 0 6 0" : "H 0 -5 -7; Belly 0 -6 0", 6f, 0.45f); } } if (On(t, 9.52f)) Shine(St.W(0f, 1.4f, 0.12f), 6, 0.6f, 0.15f);
                    if (On(t, 9.84f)) { Cue("leaves", t); pP.reachL = pP.reachR = null; pP.palmL = pP.palmR = null; pP.To("", 9f, 1f); pP.look = null; pP.Feel("happy"); } if (t >= 9.86f) { float k = (t - 9.86f) / 0.55f; P.transform.SetPositionAndRotation(St.W(X0 + 1.7f * k, 0f, N0 + 0.25f * k), Quaternion.Euler(0f, St.yaw + 180f + 90f * S(0f, 0.25f, k), 0f)); P.body.Clips.Gait("Walk", 2.6f, 0.1f); }
                }, t =>
                {
                    float un = Hw - s; for (int j = 0; j <= 60; j++) for (int i = 0; i <= 12; i++) { float u = i / 12f, mat = Hw * j / 60f, d = Hw - mat, y = mat, z = 0.0066f; if (d > un && s > 0.04f) { float R = 0.050f + 0.055f * Mathf.Clamp01(s / 2.1f), a = (d - un) / R, r2 = R * (1f - 0.028f * a); y = s - r2 * Mathf.Sin(a); z = 0.0066f + R - r2 * Mathf.Cos(a); } float x = Mathf.Lerp(wall.Side(3, mat) - 0.004f, wall.Side(4, mat) + 0.004f, u); fresh.p[j * 13 + i] = V(-x, y, z); fresh.uv[j * 13 + i] = new Vector2(x / Tile + 0.07f, mat / Hw); } fresh.Push(); Flutter(1f);
                }, t => Lens(t, 1.0f, 3.85f, 1.25f, -0.16f, 0.1f, 1.2f, 51.3f));
            }

            // ================================================================== d06  "Ring the doorbell..."
            static GameObject Doorbell()
            {
                var b = Object.FindObjectsByType<ToyBell>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); GameObject g; if (b == null) { log.AppendLine("no bell in the house"); return Group("NoBell"); } bool on = b.gameObject.activeSelf; g = Object.Instantiate(b.gameObject); foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m); foreach (var x in g.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(x); foreach (var x in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(x); g.SetActive(true); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.gameObject.SetActive(true); log.AppendLine("bell part " + r.name + " " + r.bounds.center + r.bounds.size); } props.Add(g); return g;
            }
            static void DoorSet(float at) { var g = Group("Door", St.W(at, 0f, 0.0f), St.yaw); var red = Toon(new Color(0.66f, 0.16f, 0.13f)); var dark = Toon(new Color(0.50f, 0.10f, 0.09f)); Prim(PrimitiveType.Cube, g.transform, V(0f, 1.02f, 0.02f), V(0.86f, 2.04f, 0.04f), red); foreach (float y in new[] { 0.55f, 1.45f }) Prim(PrimitiveType.Cube, g.transform, V(0f, y, 0.042f), V(0.58f, 0.66f, 0.016f), dark); foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, g.transform, V(0.485f * s, 1.05f, 0.035f), V(0.11f, 2.10f, 0.07f), mCream); Prim(PrimitiveType.Cube, g.transform, V(0f, 2.10f, 0.035f), V(1.10f, 0.11f, 0.08f), mCream); Prim(PrimitiveType.Sphere, g.transform, V(0.33f, 1.0f, 0.08f), Vector3.one * 0.075f, Toon(Gold)); }
            static IEnumerator D06()
            {
                Brows(false); wall = new Film(-2.4f, 2.4f); DoorSet(0.86f); var bell = Doorbell(); bell.transform.SetPositionAndRotation(St.W(0f, 0f, 0.02f), Quaternion.Euler(0f, St.yaw, 0f)); Transform F(string n) => bell.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.EndsWith("_" + n)); var button = F("Button"); var hammer = F("Hammer"); var cl = F("Cup_L"); var cr = F("Cup_R"); Vector3 b0 = button ? button.localPosition : default, l0 = cl ? cl.localPosition : default, r0 = cr ? cr.localPosition : default; Vector3 but = button ? button.GetComponentInChildren<Renderer>() != null ? button.GetComponentInChildren<Renderer>().bounds.center : button.position : St.W(0f, 0.47f, 0.05f), top = cl ? (cl.position + cr.position) * 0.5f : St.W(0f, 1.2f, 0.08f); log.AppendLine("button " + but + " cups " + top + " st " + St.at);
                var rag = Piece(0.55f, 0.42f, 0.10f, 6f); if (Wide_) rag.g.SetActive(false); Vector3 rp = default, rv = default; pA.To(""); pA.Feel("smug", 6f, 0.5f, true); Away(A); yield return Settle(4); Vector3 stop = St.W(0.03f, 0.02f, 0.40f); const float press = 11.70f;
                yield return Roll(11.25f, 12.45f, t =>
                {
                    if (t < 11.43f) { float k = Mathf.InverseLerp(11.05f, 11.43f, t); Trot(A, St.W(1.35f, 0.02f, 0.62f), stop, Mathf.Min(0.99f, 1f - Mathf.Pow(1f - k, 1.7f)), 7f, "Run"); if (On(t, 11.25f)) Cue("run", t); if (k < 0.85f && t > 11.05f) Dash(A.Mid, St.W(-1f, 0f, 0f) - St.at, 2, 0.12f); } if (On(t, 11.33f)) { Cue("skid", t); Dust(St.W(0.25f, 0.03f, 0.5f), 0.9f); Dust(St.W(0.12f, 0.03f, 0.5f), 0.7f); }
                    if (On(t, 11.42f)) { pA.To("@crouch; H 8; FL -40 84 -40; FR -40 84 -40; BL -70 110 -40; BR -70 110 -40", 9f, 0.5f); pA.look = but; pA.Go("squash", 0.82f, 8f, 0.6f); } if (t >= 11.42f && t < 11.60f) Move(A, St, 0.03f, 0.40f, Mathf.Lerp(96f, 172f, S(11.42f, 11.56f, t)));
                    if (On(t, 11.58f)) { Cue("stretch", t); pA.To("@up; N 16; HD 6; E 8", 7f, 0.45f); pA.Go("squash", 1.14f, 7f, 0.4f); pA.Kick("squash", 3f); } if (t >= 11.60f) Move(A, St, 0.03f, 0.36f, 172f); if (t >= 11.60f) { float k = Fall(t, 11.60f, press, 1.6f); pA.reachL = Vector3.Lerp(St.W(-0.12f, 0.35f, 0.30f), but + (St.W(0f, 0f, 0.045f) - St.at), k); pA.Now("ik.L", 1f); pA.reachR = St.W(0.17f, 0.42f, 0.055f); pA.Now("ik.R", 1f); }
                    if (On(t, press)) { Cue("press", t); pA.Go("squash", 1f, 6f, 0.35f); Punch(t, 0.05f); Ring_(but + St.W(0f, 0f, 0.08f) - St.at, 10, 0.08f, 1.2f, new Color(1f, 0.85f, 0.4f, 1f), 0.016f); } if (On(t, 11.76f)) { pA.look = cam.transform.position; pA.Feel("happy"); }
                    if (On(t, 11.92f)) { Cue("ring", t); Bump(t, 1.2f); Punch(t, 0.07f); Dust(top + Vector3.up * 0.16f + (St.W(0f, 0f, -0.05f) - St.at), 0.28f); Chips(top, 8, 0.7f, 0.03f); } if (Tick(t, 11.92f, 12.6f, 0.12f, out int w)) { Ring_(top + (St.W(0f, 0f, 0.1f) - St.at), 12, 0.20f + 0.03f * (w % 2), 1.5f, new Color(1f, 0.86f, 0.42f, 0.9f), 0.016f); if (w % 2 == 1) Ink("note", () => top, 0.13f, 0.6f, V(0f, 0.7f, 0f) + cam.transform.right * (w % 4 == 1 ? 0.6f : -0.6f)); }
                }, t =>
                {
                    if (t < 11.20f) { rp = A.Mid + Vector3.up * 0.12f; rv = St.W(1.1f, 1.7f, 0.9f) - St.at; } else { rv += Vector3.down * 2.6f / Fps; rv *= 0.96f; rp += rv / Fps; } if (rp.y < 0.03f) rp.y = 0.03f; rag.g.transform.position = rp; rag.g.transform.rotation = Quaternion.Euler(t * 260f, t * 180f, t * 90f); Flutter(1f);
                    float k = t < 11.92f ? 0f : Mathf.Max(0.45f, 1f - (t - 11.92f) * 0.8f), pr = Mathf.Clamp01((t - press + 0.03f) / 0.04f) * (1f - Mathf.Clamp01((t - 12.0f) / 0.1f)); if (button) button.localPosition = b0 - Vector3.forward * 0.014f * pr; if (hammer) hammer.localRotation = Quaternion.Euler(0f, 0f, 16f * k * Mathf.Sin(t * 95f)); Vector3 j = V(Mathf.Sin(t * 143f), Mathf.Sin(t * 171f), 0f) * 0.010f * k; if (cl) cl.localPosition = l0 + j; if (cr) cr.localPosition = r0 - j;
                }, t => { float a = t < 11.75f ? 0f : 1f + 0.05f * Mathf.Exp(-(t - 11.93f) * 9f) * Mathf.Sin((t - 11.93f) * 34f) * (t > 11.93f ? 1f : 0f); if (t >= 11.75f && t < 11.93f) a = S(11.75f, 11.93f, t); var e0 = T(0.78f, 1.80f, 0.46f); var e1 = top + (St.W(-0.34f, -0.10f, 1.15f) - St.at); var l0_ = Vector3.Lerp(T(-0.12f, 0.29f, 0.38f), T(0f, 0.2f, 0.44f), S(11.3f, 11.6f, t)); Eye(Vector3.LerpUnclamped(e0, e1, a), Vector3.LerpUnclamped(l0_, top + Vector3.up * 0.04f, a), Punched(t, 42f)); Hand_(t, 0.3f); Shudder(t); Focus(0f); });
            }

            // ================================================================== d07  "nobody's there."
            static IEnumerator D07()
            {
                wall = new Film(-2.4f, 2.4f); const float F0 = 1.42f; var hall = Matt(new Color(1.55f, 1.50f, 1.42f), Look("T_Hall_Fresh")); void Side(float a, float b, float y0, float y1) { var m = new Material(hall); m.SetTextureScale("_BaseMap", new Vector2((b - a) / 1.7f, (y1 - y0) / 2.6f)); m.SetTextureOffset("_BaseMap", new Vector2(a / 1.7f, y0 / 2.6f)); m.SetShaderPassEnabled("SRPDefaultUnlit", false); Prim(PrimitiveType.Cube, set.transform, V(-(a + b) * 0.5f, (y0 + y1) * 0.5f, F0 - 0.06f), V(b - a, y1 - y0, 0.12f), m); }
                Side(-2.4f, -0.62f, 0f, 2.8f); Side(0.62f, 2.4f, 0f, 2.8f); Side(-0.62f, 0.62f, 2.16f, 2.8f); foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, set.transform, V(0.65f * s, 1.08f, F0), V(0.12f, 2.16f, 0.20f), mCream); Prim(PrimitiveType.Cube, set.transform, V(0f, 2.20f, F0), V(1.46f, 0.13f, 0.22f), mCream); foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, set.transform, V(1.55f * s, 0.06f, F0 + 0.01f), V(1.70f, 0.12f, 0.03f), mCream);
                var hinge = Group("Hinge", St.W(-0.59f, 0f, F0 - 0.05f), St.yaw); var red = Toon(new Color(0.66f, 0.16f, 0.13f)); Prim(PrimitiveType.Cube, hinge.transform, V(-0.59f, 1.07f, 0f), V(1.17f, 2.13f, 0.05f), red); foreach (float y in new[] { 0.55f, 1.50f }) Prim(PrimitiveType.Cube, hinge.transform, V(-0.59f, y, 0.028f), V(0.80f, 0.70f, 0.02f), Toon(new Color(0.50f, 0.10f, 0.09f))); Prim(PrimitiveType.Sphere, hinge.transform, V(-1.06f, 1.0f, 0.06f), Vector3.one * 0.085f, Toon(Gold));
                PutMan(St, 0.02f, 0.92f); const string Hello = "S -6; C -7; N 2; HD 4; Belly -12; UpArm.L 0 4 -8; UpArm.R 0 -4 8; LoArm.L 0 -58 -20; LoArm.R 0 58 20"; pP.Cut(Hello); pP.Feel("happy", 6f, 0.5f, true); Lips3(0.115f, 0.062f, 0.62f, 0.55f, 1f); pP.Hand('L', "open").Hand('R', "open"); Away(A); pA.Cut(SitCat); pA.Feel("neutral", 6f, 0.5f, true); pA.Now("pupil", 0.74f).Now("size", 1.14f); pA.still = true; yield return Settle(8); Vector3 low = T(0f, 3.7f, 0.46f);
                yield return Roll(12.5f, 13.7f, t =>
                {
                    float o = Fall(t, 12.40f, 12.53f, 1.6f), bounce = t > 12.53f ? 9f * Mathf.Exp(-(t - 12.53f) * 9f) * Mathf.Cos((t - 12.53f) * 30f) : 0f; hinge.transform.rotation = Quaternion.Euler(0f, St.yaw - 104f * o + bounce, 0f); if (On(t, 12.5f)) { Cue("burst", t); Bump(t, 1.3f); Punch(t, 0.07f); pP.Kick("hop", 0.8f); pP.Kick("squash", 3f); pP.look = T(0.1f, 4.4f, 1.5f); Dust(St.W(-0.6f, 0.05f, 1.6f), 0.8f); Dust(St.W(0.6f, 0.05f, 1.6f), 0.6f); Shine(pP.head.position + St.W(0f, 0f, 0.4f) - St.at, 7, 0.5f, 0.15f); Dash(St.W(-0.2f, 1.2f, 1.6f), St.W(-1f, 0f, 0f) - St.at, 6, 0.7f, 0.7f, 0.6f); }
                    if (On(t, 12.70f)) { Cue("left", t); pP.how2(6f, 0.55f); pP.look = St.W(-2.6f, 1.35f, 2.4f); pP.Add("C 0 0 -8; S 0 0 -6", 6f, 0.5f); Dash(pP.head.position + St.W(0f, 0f, 0.3f) - St.at, St.W(-1f, 0f, 0f) - St.at, 3, 0.18f, 0.35f, 0.5f); } if (On(t, 12.84f)) pP.still = true; if (On(t, 13.25f)) pP.still = false; if (On(t, 12.88f)) Lips3(0.105f, 0.030f, 0.45f, 0.6f, 0.25f); if (On(t, 12.99f)) { Cue("right", t); pP.look = St.W(2.6f, 1.35f, 2.4f); pP.Add("C 0 0 8; S 0 0 6", 6f, 0.5f); pP.Feel("suspect", 5f, 0.6f); pP.Go("brow", 0.2f); Dash(pP.head.position + St.W(0f, 0f, 0.3f) - St.at, St.W(1f, 0f, 0f) - St.at, 3, 0.18f, 0.35f, 0.5f); }
                    if (On(t, 13.14f)) { pP.look = T(0.1f, 4.4f, 1.35f); pP.Add("", 5f, 0.7f); Lips3(0.07f, 0.012f, 0.0f, 0f, 0.3f); } if (On(t, 13.23f)) { Cue("slump", t); pP.To("S 9; C 8; N 3; HD 6; Belly 8; UpArm.L 0 60 -6; UpArm.R 0 -60 6; LoArm.L 0 0 -12; LoArm.R 0 0 12", 4.5f, 0.5f); pP.Feel("hurt", 4f, 0.6f); pP.Go("brow", 0.2f); Lips3(0.06f, 0.012f, -0.4f); pP.Hand('L', "relax").Hand('R', "relax"); }
                    if (On(t, 13.30f)) { Put(A, St, 0.0f, 2.14f); pA.look = low; } if (On(t, 13.44f)) { Cue("cat", t); Bump(t, 0.5f); pA.Kick("squash", 1.4f); } if (On(t, 13.55f)) pA.Go("open", 0.02f, 9f, 0.9f); if (On(t, 13.66f)) { pA.Go("open", 0.9f, 7f, 0.7f); pA.Go("tilt", 8f, 4f, 0.5f); }
                }, t => Flutter(1f), t => { float d = t < 13.28f ? 0f : t < 13.44f ? S(13.24f, 13.46f, t) : 1f + 0.05f * Mathf.Exp(-(t - 13.44f) * 11f) * Mathf.Sin((t - 13.44f) * 36f); Lens(t, Mathf.Lerp(0.10f, 0f, d), Mathf.Lerp(4.35f, 4.12f, d), Mathf.LerpUnclamped(1.42f, 0.62f, d), 0f, Mathf.Lerp(1.5f, 1.9f, d), Mathf.LerpUnclamped(1.36f, 0.80f, d), 42f, 0.3f); });
            }

            // ================================================================== d08  "Swap his paint..."
            static IEnumerator D08()
            {
                Brows(false); wall = new Film(-2.4f, 2.4f); var mint = Can(false); var rose = Can(true); var rol = new Roller(false); PutMan(St, 0.15f, 1.02f); pP.Cut("@m_stand; S -4; " + ArmHip); pP.Feel("happy", 6f, 0.5f, true); Lips3(0.08f, 0.02f, 0.6f, 0f, 1f); pP.Hand('R', "fist").Hand('L', "fist"); const float M0 = -0.02f, Zc = 1.90f; Put(A, St, -1.6f, Zc, -90f); pA.Cut("crouch"); pA.Feel("smug", 6f, 0.5f, true); yield return Settle(6); float push = 0f; Vector3 head = default, headV = default; bool dipped = false;
                yield return Roll(13.75f, 14.95f, t =>
                {
                    // the paw tries the can first, as one tries hot soup
                    push = t < 14.08f ? 0.025f * Mathf.Clamp01((t - 13.92f) / 0.03f) : 0.025f + 0.36f * (0.55f * Out3(14.08f, 14.20f, t) + 0.45f * Out3(14.24f, 14.40f, t)); float px = M0 - 0.36f + push, ax = t < 14.44f ? px - 0.50f : px - 0.50f - 2.4f * Mathf.Pow(t - 14.44f, 1.2f) * 2.2f; Move(A, St, Mathf.Lerp(-1.35f, ax, Out3(13.45f, 13.80f, t)), Zc, -90f); rose.transform.position = St.W(px, 0f, Zc); float slide = Mathf.Max(0f, push - 0.05f); mint.transform.SetPositionAndRotation(St.W(M0 + slide * 2.9f + (t > 14.40f ? (t - 14.40f) * 2.2f : 0f), 0f, Zc), Quaternion.Euler(0f, St.yaw, 0f) * Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 40f) * (push > 0.03f && t < 14.5f ? 1f : 0f)));
                    if (t > 13.82f && t < 14.43f) { float touch = t < 13.91f ? Mathf.Lerp(0.14f, 0f, S(13.82f, 13.91f, t)) : t < 14.05f ? 0.09f * Mathf.Sin((t - 13.91f) / 0.14f * Mathf.PI) : 0f; pA.reachR = St.W(px - 0.155f - touch, 0.17f, Zc + 0.05f); pA.Now("ik.R", 1f); if (t > 14.05f) { pA.reachL = St.W(px - 0.155f, 0.13f, Zc - 0.05f); pA.Now("ik.L", 1f); } } if (On(t, 13.91f)) { Cue("tap", t); pA.Go("ear.L", -18f).Go("ear.R", -18f); pA.look = pP.head.position; } if (On(t, 14.02f)) { pA.look = rose.transform.position; pA.Feel("manic"); }
                    if (On(t, 14.06f)) pA.Go("squash", 0.84f, 9f, 0.6f); foreach (float s0 in new[] { 14.09f, 14.25f }) if (On(t, s0)) { Cue("push", t); pA.Go("squash", 1.10f, 8f, 0.4f); Dust(St.W(px - 0.1f, 0.03f, Zc + 0.15f), 0.5f); Dash(St.W(px - 0.1f, 0.18f, Zc + 0.17f), St.W(1f, 0f, 0f) - St.at, 4, 0.11f, 0.4f); Bump(t, 0.3f); Drops(St.W(px, 0.28f, Zc), 4, 0.8f, true, 0.018f); }
                    if (On(t, 14.42f)) { Cue("swapped", t); pA.reachL = pA.reachR = null; pA.Now("ik.L", 0f).Now("ik.R", 0f); pA.To("crouch", 9f, 0.6f); Dash(A.Mid, St.W(-1f, 0f, 0f) - St.at, 4, 0.12f); }
                    // he never looks: the roller comes down out of the sky
                    float rx = M0 + 0.025f, up = t < 14.42f ? 0.95f : t < 14.60f ? Mathf.Lerp(0.95f, 0.265f, Fall(t, 14.42f, 14.60f, 1.4f)) : t < 14.76f ? 0.255f + 0.03f * Mathf.Sin((t - 14.6f) * 40f) : Mathf.Lerp(0.26f, 1.02f, S(14.76f, 15.15f, t)); head = St.W(rx + 0.02f - 0.42f * S(14.8f, 15.15f, t), up, Zc); Vector3 hand = head + (St.W(0.16f, 0.36f, -0.12f) - St.at); pP.reachR = hand; pP.Now("ik.R", 1f); pP.palmR = (V(0.1f, -0.8f, 0.5f), V(0.8f, 0f, 0.3f)); if (On(t, 14.40f)) pP.To("H 14; S 16; C 6 0 -6; N -4; HD -10; LL -30 44 -14; LR -26 40 -14; " + ArmHip, 5f, 0.6f);
                    if (On(t, 14.60f)) { Cue("dip", t); dipped = true; rol.Dye(true); Drops(St.W(rx, 0.29f, Zc), 22, 1.25f, true, 0.026f, 1.9f); JuiceVfxPool.Play(Vfx.PaintSplat, St.W(rx, 0.30f, Zc), Quaternion.LookRotation(Vector3.up), Pink, 0.8f); Bump(t, 0.6f); Punch(t, 0.05f); pP.Kick("squash", -1.2f); } if (t > 14.80f && Tick(t, 14.80f, 15.4f, 0.066f, out int dr)) Drops(head + Vector3.down * 0.05f, 2, 0.10f, true, 0.020f, 0.2f);
                }, t => { Flutter(1f); var hand = pP.Bone("Hand.R").position; rol.Aim(head + (hand - head).normalized * 0.415f, head, St.W(0f, 0f, 1f) - St.at); rol.Turn(t * 200f); },
                t => { float a = S(14.74f, 15.05f, t); Lens(t, Mathf.Lerp(0.56f, 0.10f, S(14.1f, 14.7f, t)), Mathf.Lerp(4.45f, 3.75f, S(14.1f, 14.7f, t)), 0.52f + 0.30f * a, Mathf.Lerp(0.42f, -0.04f, S(14.1f, 14.7f, t)), 1.85f, 0.36f + 0.42f * a, 41f, 0.3f); });
            }

            // ================================================================== d09  "oh no. It's PINK."
            static IEnumerator D09()
            {
                wall = new Film(-2.4f, 2.4f); var rol = new Roller(true); const float N0 = 0.96f, Xs = 0.24f; PutMan(St, 0f, N0, 180f); pP.Cut("@m_stand; S -4"); pP.Feel("proud", 6f, 0.5f, true); Lips3(0.05f, 0.03f, 0.2f, 0f, 1f); pP.Hand('R', "fist"); var stripe = new Sheet("Stripe", 10, 40, set.transform, Matt(new Color(1f, 1f, 1f), null), mBack); stripe.g.GetComponent<MeshRenderer>().sharedMaterials[0].SetColor("_BaseColor", Pink); yield return Settle(8); float hi = 1.05f, lo = 1.05f, y = 1.05f; bool loose = false; Vector3 rp = default, rv = default; float spin = 0f; Vector3 lensAt = default;
                yield return Roll(15.0f, 17.2f, t =>
                {
                    // two sure strokes, a third that begins to wonder
                    y = t < 15.80f ? 1.25f - 0.42f * Mathf.Cos((t - 14.5f) / 0.37f * Mathf.PI) * (t < 15.55f ? 1f : 1f - 0.5f * S(15.55f, 15.8f, t)) : 1.12f; hi = Mathf.Max(hi, y + 0.02f); lo = Mathf.Min(lo, y); if (!loose) { Vector3 h = St.W(Xs, y, 0.30f); pP.reachR = Vector3.Lerp(h, St.W(Xs + 0.06f, 1.02f, 0.44f), S(16.0f, 16.2f, t)); pP.Now("ik.R", 1f); pP.palmR = (V(0f, 0.5f, 0.9f), V(-0.9f, 0f, 0.2f)); }
                    if (Tick(t, 14.5f, 15.8f, 0.37f, out int st)) { Cue("stroke", t); pP.Go("sway", st % 2 == 0 ? 0.9f : -0.9f, 4f, 0.5f); pP.Kick("squash", st % 2 == 0 ? 1.8f : -1.8f); pP.Add(st % 2 == 0 ? "S -5; HD -5 0 -20" : "S 5; HD 3 0 -20", 4f, 0.6f); } if (Tick(t, 14.6f, 15.7f, 0.10f, out int d)) Drops(St.W(Xs, y, 0.10f), 1, 0.5f, true, 0.014f, 0.6f); if (Tick(t, 14.7f, 15.7f, 0.28f, out int nt)) { Lips3(0.045f, nt % 2 == 0 ? 0.035f : 0.018f, 0.2f, 0f, 0.6f); Ink("note", () => pP.head.position + Vector3.up * 0.25f + cam.transform.right * 0.12f, 0.13f, 0.7f, V(0f, 0.5f, 0f) + cam.transform.right * (nt % 2 == 0 ? 0.3f : -0.3f)); }
                    if (On(t, 15.80f)) { Cue("slows", t); pP.still = true; pP.Add("HD 0 0 -20", 4f, 0.7f); pP.Go("sway", 0f); pP.Feel("neutral", 5f, 0.6f); Lips3(0.05f, 0.012f, 0f, 0f, 0.3f); } if (On(t, 16.06f)) { pP.look = St.W(Xs, 1.0f, 0.36f); pP.Feel("empty"); pP.Go("brow", 0.6f); }
                    if (On(t, 16.36f)) { pP.look = St.W(Xs - 0.1f, 1.45f, 0.0f); } if (On(t, 16.42f)) { Cue("PINK", t); pP.life = 0.1f; pP.To("S -9; C -7; N 2; HD -2; LL -12 16 -4; LR 6 10 -4; UpArm.L 0 10 -30; LoArm.L 0 -40 -50; Belly -14", 9f, 0.42f); pP.Hand('L', "open"); pP.Feel("panic", 9f, 0.4f); pP.Go("brow", 0.7f).Go("size", 1.42f).Go("pupil", 0.16f); Lips3(0.075f, 0.120f, -0.15f, 0f, 0.7f); pP.Kick("hop", 0.8f); Bump(t, 1.4f); Punch(t, 0.05f); Ring_(pP.head.position, 18, 0.42f, 2.8f, new Color(1f, 0.72f, 0.86f, 1f), 0.03f); }
                    if (On(t, 16.82f)) { Cue("slump", t); pP.life = 0.6f; pP.To("H 4; S 14; C 12; N 6; HD 8; Belly 14; UpArm.L 0 66 -4; UpArm.R 0 -66 4; LoArm.L 0 0 -8; LoArm.R 0 0 8; LL -10 14 -4; LR -10 14 -4", 4.2f, 0.5f); pP.Feel("hurt", 4f, 0.6f); Lips3(0.06f, 0.012f, -0.5f, 0f, 0.3f); pP.Hand('L', "relax").Hand('R', "relax"); }
                    if (On(t, 16.88f)) { Cue("drop", t); loose = true; rp = rol.Head; rv = St.W(1.3f, -0.6f, 0.3f) - St.at; pP.reachR = null; pP.palmR = null; Drops(rp, 8, 0.8f, true); }
                }, t =>
                {
                    var tip = Vector3.Lerp(St.W(Xs, y, 0.055f), St.W(Xs, 1.02f + 0.30f, 0.24f), S(16.0f, 16.2f, t)); if (!loose) { var h = pP.Bone("Hand.R").position; rol.Aim(tip + (h - tip).normalized * 0.415f, tip, St.W(1f, 0f, 0f) - St.at); rol.Turn(y * 900f); } else { float a = t - 16.88f; if (a < 0.10f) { rv += Vector3.down * 9.8f / Fps; rp += rv / Fps; } else { float k = Mathf.InverseLerp(0.10f, 0.33f, a); rp = Vector3.Lerp(rp, cam.transform.position + cam.transform.forward * 0.34f, k * k * 0.55f); } spin += 34f; rol.g.transform.rotation = Quaternion.LookRotation(cam.transform.right, cam.transform.up) * Quaternion.Euler(spin, 0f, 90f); rol.g.transform.position += rp - rol.Head; if (Tick(t, 16.9f, 17.3f, 0.05f, out int q)) Drops(rp, 2, 0.6f, true); }
                    float run = Mathf.Max(0f, t - 15.2f) * 0.10f; for (int j = 0; j <= 40; j++) for (int i = 0; i <= 10; i++) { float u = i / 10f, v = j / 40f, dripw = Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 9.4f + 0.6f)), 6f), yy = Mathf.Lerp(lo - 0.02f - run * dripw * 1.6f, hi + 0.012f * Rough(u * 2f, 3f), v), x = Xs + (u - 0.5f) * 0.235f + 0.006f * Rough(yy * 2f, i == 0 ? 1f : 2f) * (i == 0 || i == 10 ? 1f : 0f); stripe.p[j * 11 + i] = V(-x, yy, 0.0085f + (v < 0.1f ? 0.004f * dripw : 0f)); stripe.uv[j * 11 + i] = new Vector2(u, v); } stripe.Push(); Flutter(1f);
                }, t => { float k = S(16.36f, 16.52f, t), c = S(15f, 16.3f, t); Lens(t, -Mathf.Lerp(2.36f, 1.86f, k), Mathf.Lerp(1.22f - 0.05f * c, 1.02f, k), Mathf.Lerp(1.34f, 1.40f, k), 0f, Mathf.Lerp(0.66f, 0.80f, k), Mathf.Lerp(1.18f, 1.36f, k), Mathf.Lerp(56f, 66f, k), 0.35f); });
            }

            // ================================================================== d10  "Lie down on his wallpaper..."
            const string LoafCat = "FL 64 -165 85; FR 64 -165 85; BL -80 150 -70; BR -80 150 -70; T -80 -3 -3 1 2 40; H 0; N -5; HD -2";
            static Sheet FloorSheet(float w, float d) { var q = new Sheet("FloorPaper", 44, 20, null, mPaper, mBack); q.g.name = "FloorPaper"; return q; }
            static void LayPaper(Sheet q, float cx, float cz, float w, float d, Vector2 dent, float push, float t, float wave) { for (int j = 0; j <= q.nv; j++) for (int i = 0; i <= q.nu; i++) { float a = i / (float)q.nu, b = j / (float)q.nv, x = cx + (a - 0.5f) * w, z = cz + (0.5f - b) * d, r = new Vector2(x - dent.x, z - dent.y).magnitude, edge = Mathf.Abs(a - 0.5f) * 2f, y = 0.030f + 0.10f * Mathf.Pow(Mathf.Max(0f, edge - 0.90f) / 0.10f, 2f) * 0.5f + 0.006f * Mathf.Sin(a * 14f + b * 5f) + wave * 0.055f * Mathf.Max(0f, Mathf.Sin(r * 13f - t * 26f)) * Mathf.Exp(-r * 2.2f) + push * 0.030f * Mathf.Exp(-Mathf.Pow((r - 0.24f) / 0.07f, 2f)); q.p[j * (q.nu + 1) + i] = St.W(x, y, z); q.uv[j * (q.nu + 1) + i] = new Vector2(0.09f + a * w / Tile, 0.20f + b * d / Hw); } q.Push(); }
            static IEnumerator D10()
            {
                Brows(false); wall = new Film(-2.4f, 2.4f); var paper = FloorSheet(2.0f, 0.86f); var brush = Brush(); PutMan(St, 0.10f, 1.05f); const string Bend = "H 24; S 20; C 6; N -20; HD -28; LL -48 70 -22; LR -42 64 -22; UpArm.L 14 46 22; LoArm.L 0 0 -96; UpArm.R -30 -30 40; LoArm.R 0 0 60; Belly 8"; pP.Cut(Bend); pP.Feel("happy", 6f, 0.5f, true); Lips3(0.07f, 0.015f, 0.5f, 0f, 1f); pP.Hand('L', "fist").Hand('R', "fist"); pA.To(""); pA.Feel("smug", 6f, 0.5f, true); Away(A); yield return Settle(8); const float Cx = -0.10f, Cz = 2.16f, plop = 18.35f; float yaw = 90f; Vector3 lens = T(0f, 4.3f, 0.45f); float wv = 0f; Vector3 tip = default;
                yield return Roll(17.25f, 18.95f, t =>
                {
                    if (t < 17.74f) { float k = Mathf.InverseLerp(17.0f, 17.74f, t); Trot(A, St.W(1.35f, 0.03f, Cz), St.W(Cx, 0.03f, Cz), k * 0.99f, 1.9f, "Walk"); yaw = 90f; if (On(t, 17.3f)) { Cue("walks_in", t); } if (Tick(t, 17.25f, 17.74f, 0.17f, out int s)) Cue("step", t); }
                    else if (t < 18.18f) { float k = S(17.74f, 18.18f, t); yaw = 90f + 360f * k; A.transform.SetPositionAndRotation(St.W(Cx - 0.07f * Mathf.Sin(k * Mathf.PI * 2f), 0.03f, Cz + 0.05f * Mathf.Cos(k * Mathf.PI * 2f) - 0.05f), Quaternion.Euler(0f, St.yaw + yaw, 0f)); A.Clips.Gait("Walk", 1.7f); if (On(t, 17.76f)) Cue("circle", t); }
                    else A.transform.SetPositionAndRotation(St.W(Cx, 0.045f, Cz), Quaternion.Euler(0f, St.yaw + 90f - 58f * S(18.2f, 18.34f, t), 0f)); if (On(t, 18.18f)) { pA.To("stand", 6f, 0.6f); pA.look = pP.head.position; pA.Feel("neutral"); } if (On(t, 18.29f)) pA.Kick("hop", 0.9f);
                    if (On(t, plop)) { Cue("plop", t); pA.To(LoafCat, 9f, 0.45f); pA.Now("squash", 0.62f).Go("squash", 1f, 4.5f, 0.30f); wv = 1f; Bump(t, 0.7f); Punch(t, 0.05f); Dust(St.W(Cx - 0.25f, 0.03f, Cz + 0.1f), 0.8f); Dust(St.W(Cx + 0.25f, 0.03f, Cz + 0.1f), 0.8f); Ring_(St.W(Cx, 0.12f, Cz + 0.2f), 12, 0.30f, 1.3f, new Color(1f, 0.96f, 0.85f, 0.9f)); pA.Tail(""); pP.Feel("panic", 8f, 0.5f); pP.Go("brow", 0.7f); Lips3(0.045f, 0.05f, -0.1f, 0f, 0.6f); pP.Kick("hop", 0.4f); }
                    if (On(t, 18.52f)) { pA.look = lens; pA.Feel("smug", 5f, 0.6f); } if (On(t, 18.62f)) { Cue("squint", t); pA.Go("open", 0.42f, 3.5f, 0.9f).Go("low", 0.30f, 3.5f, 0.9f).Go("tilt", 6f, 3f, 0.6f); Shine(pA.head.position + Vector3.up * 0.18f, 4, 0.22f, 0.10f); } if (On(t, 18.35f)) Brows(true); if (On(t, 18.55f)) { pP.Feel("hurt", 4f, 0.6f); pP.Go("brow", 0.4f).Go("ly", -0.75f).Go("lx", 0.25f); } if (On(t, 16.8f)) { pP.look = T(0.1f, 4.4f, 0.75f); pP.Go("ly", -0.7f); } if (On(t, 17.55f)) pP.Go("lx", -0.6f); if (On(t, 17.75f)) pP.Go("lx", 0.2f);
                    wv *= 0.90f; float sw = t < 17.9f ? 0.16f * Mathf.Sin(t * 8f) : 0f; tip = St.W(-0.36f + sw, t < 17.6f ? 0.10f : 0.10f + 0.34f * S(17.6f, 17.85f, t), 1.92f); pP.reachR = tip + (St.W(-0.04f, 0.27f, -0.14f) - St.at); pP.Now("ik.R", 1f); pP.palmR = (V(0f, -0.9f, 0.4f), V(0.9f, 0f, 0f)); if (On(t, 18.70f)) { Cue("drip", t); Drops(tip, 2, 0.05f, false, 0.028f, 0.1f); }
                }, t => { LayPaper(paper, -0.02f, 2.14f, 2.0f, 0.86f, new Vector2(Cx, Cz), t > plop ? 1f : 0f, t, wv); var h = pP.Bone("Hand.R").position; brush.transform.position = h; brush.transform.rotation = Quaternion.FromToRotation(Vector3.up, tip - h) * Quaternion.Euler(0f, St.yaw, 0f); Flutter(1f); },
                t => { float k = S(17.25f, 18.4f, t); Lens(t, Mathf.Lerp(-0.36f, 0.10f, k), Mathf.Lerp(4.42f, 4.02f, K(t, 17.25f, 0f, 18.95f, 1f)), 0.46f, Mathf.Lerp(-0.08f, 0.02f, k), 2.0f, 0.66f, 43f, 0.35f); });
            }

            // ================================================================== d11  "and he legally has to pet you."
            static IEnumerator D11()
            {
                wall = new Film(-2.4f, -1.43f, -0.77f, 2.4f); var paper = FloorSheet(2.0f, 0.86f); const float Cx = 0.0f, Cz = 2.24f, bx = -1.10f; const int S1 = 1; PutMan(St, 0.10f, 1.45f); const string Stand = "H 6; S 8; C 2; N -8; HD -12; LL -24 34 -10; LR -20 30 -10; " + ArmHip; pP.Cut(Stand); pP.Feel("angry", 6f, 0.5f, true); pP.Now("brow", 0.05f); Lips3(0.055f, 0.014f, -0.4f, 0f, 1f); Put(A, St, Cx, Cz, -62f, 0.045f); pA.Cut(LoafCat); pA.Feel("smug", 6f, 0.5f, true); Put(B, St, bx, 0.3f, 180f, 1f); pB.Cut(Cling); pB.Feel("happy", 6f, 0.5f, true); float top = 1.95f; wall.Peel(S1, top); wall.Snap(); yield return Settle(10, t => Hang(B, pB, bx, top, t)); Vector3 back0 = default, back1 = default; float stroke = -1f; bool petting = false; LayPaper(paper, -0.02f, 2.18f, 2.0f, 0.86f, new Vector2(Cx, Cz), 1f, 0f, 0f);
                yield return Roll(19.0f, 21.25f, t =>
                {
                    if (On(t, 18.5f)) { pP.look = T(0.35f, 5.2f, 1.0f); pP.Go("ly", -0.75f).Go("lx", -0.1f); pA.look = T(0f, 4.6f, 0.6f); }
                    // the rip behind his back keeps time with the strokes
                    float step = 0f; foreach (float b0 in new[] { 19.12f, 19.50f, 19.92f, 20.52f, 20.94f, 21.36f }) { step += Out3(b0, b0 + 0.20f, t); if (On(t, b0)) { Cue("rip_soft", t); Chips(St.W(bx, top, 0.08f), 4, 0.7f); Sparks(St.W(bx, top, 0.06f), 3, 0.7f); } } top = 1.95f - 0.20f * step; Hang(B, pB, bx, top, t, 0.4f); wall.Peel(S1, top + 0.02f); if (On(t, 20.1f)) { pB.look = T(0.4f, 5f, 1f); pB.Add("N 0 0 -36; HD 0 0 -20; C 0 0 -10", 5f, 0.6f); pB.Feel("smug"); } if (On(t, 20.48f)) { pB.look = null; pB.Add(""); }
                    // shoo, shoo... and the hand forgets why it came
                    if (t < 19.95f) { float w = 0f; foreach (float s0 in new[] { 19.10f, 19.30f }) w += Mathf.Sin(Mathf.Clamp01((t - s0 + 0.06f) / 0.18f) * Mathf.PI * 2f); float fr = S(19.46f, 19.54f, t); pP.reachR = St.W(-0.16f - 0.15f * w * (1f - fr), 0.86f + 0.05f * w, 2.02f); pP.Now("ik.R", Mathf.Clamp01((t - 18.6f) * 5f)); pP.palmR = (V(0.35f + 0.5f * w * (1f - fr), -0.55f, 0.75f), V(0f, -0.8f, -0.5f)); if (On(t, 19.10f) || On(t, 19.30f)) { Cue("shoo", t); Dash(St.W(-0.16f, 0.72f, 2.15f), St.W(-1f, 0f, 0f) - St.at, 4, 0.10f, 0.35f, 0.6f); pP.Kick("squash", -1.2f); } } if (On(t, 18.7f)) pP.Hand('R', "open");
                    if (On(t, 19.50f)) { Cue("freeze", t); pP.still = true; pP.Feel("empty", 7f, 0.6f); pP.Go("brow", 0.5f); Lips3(0.045f, 0.018f, 0f, 0f, 0.4f); pA.look = pP.head.position; pA.Feel("hope", 5f, 0.6f); } if (On(t, 19.76f)) { Cue("melts", t); pP.still = false; pP.Feel("tender", 3.5f, 0.6f); pP.Go("brow", 0.45f); Lips3(0.085f, 0.022f, 0.55f, 0f, 0.15f); pP.Go("tilt", 9f, 2.5f, 0.6f); for (int i = 0; i < 3; i++) { int q = i; Ink("heart", () => pP.head.position + Vector3.up * 0.32f + cam.transform.right * (0.16f * (q - 1)), 0.13f, 0.9f, V(0f, 0.55f + 0.15f * q, 0f) + cam.transform.right * 0.25f * (q - 1)); } }
                    if (On(t, 19.96f)) { pP.Go("ly", -0.7f); Cue("sits", t); pP.To("H 18; S 18; C 8; N -22; HD -30; LL -92 126 -38; LR -86 120 -38; UpArm.L 14 46 22; LoArm.L 0 0 -96; Belly 12", 3.4f, 0.55f); pP.Hand('R', "stop"); } if (On(t, 20.30f)) petting = true; if (On(t, 20.44f)) pA.look = T(0f, 4.6f, 0.7f);
                    // the palm lies on the fur: the way of the hand is measured on the cat itself, every frame
                    if (petting) { float a = Mathf.Repeat((t - 20.40f) / 0.42f, 1f); stroke = t < 20.40f ? 0f : a < 0.72f ? S(0f, 0.72f, a) : 1f - S(0.72f, 1f, a); float lift = t < 20.40f ? 0.10f * (1f - S(20.30f, 20.40f, t)) : a < 0.72f ? 0f : 0.075f * Mathf.Sin((a - 0.72f) / 0.28f * Mathf.PI); pP.reachR = Vector3.Lerp(back0, back1, stroke) + Vector3.up * lift; pP.Now("ik.R", 1f); var along = P.transform.InverseTransformDirection((back1 - back0).normalized); pP.palmR = (V(0.35f, -0.12f, 0.92f), V(0f, -1f, 0f)); if (Tick(t, 20.40f, 21.8f, 0.42f, out int s)) { Cue("pet", t); pA.Kick("squash", -1.8f); pA.Feel("happy", 5f, 0.5f); pA.Go("open", 0.10f, 5f, 0.8f); pA.Tail(s % 2 == 0 ? "hook" : "pipe"); Ink("heart", () => pA.head.position + Vector3.up * 0.20f, 0.14f, 0.8f, V(0f, 0.7f, 0f) + cam.transform.right * (s % 2 == 0 ? 0.3f : -0.3f)); } }
                }, t => { Vector3 up = Vector3.up; var n = pA.Bone("Neck").position; var h = pA.Bone("Hips").position; back0 = n + up * 0.115f + (h - n) * 0.32f + (St.W(-0.02f, 0f, -0.17f) - St.at); back1 = h + up * 0.120f - (h - n) * 0.05f + (St.W(-0.02f, 0f, -0.17f) - St.at); Flutter(1f); },
                t => { float k = S(19.9f, 21.25f, t); Lens(t, Mathf.Lerp(0.36f, 0.26f, k), Mathf.Lerp(5.30f, 5.00f, k), Mathf.Lerp(1.22f, 0.98f, k), Mathf.Lerp(0.34f, 0.24f, k), 1.0f, Mathf.Lerp(1.02f, 0.90f, k), Mathf.Lerp(44f, 42f, k), 0.3f); });
            }

            // ================================================================== d12  "And when he turns around..."
            static IEnumerator D12()
            {
                wall = new Film(-2.4f, 2.4f); const float px = -0.17f, pn = 2.95f; PutMan(St, px, pn); const string Squat = "H 30; S 30; C 14; N -8; HD 0; LL -84 118 -34; LR -78 112 -34; UpArm.L -40 30 -60; LoArm.L 0 0 -20; UpArm.R -40 -30 60; LoArm.R 0 0 20; Belly 12"; pP.Cut(Squat); pP.Feel("tender", 6f, 0.5f, true); Lips3(0.08f, 0.02f, 0.5f, 0f, 1f); Put(A, St, px - 0.05f, pn + 0.78f, 80f); pA.Cut(LoafCat); Put(B, St, 0.27f, 1.38f, 172f); pB.Cut("@sit; HD 6; N 10"); pB.Feel("manic", 6f, 0.5f, true); var bite = new Sheet("Bite", 8, 26, null, mBack, mPaper); Litter(14, 0.6f, 2.4f, 1.1f); yield return Settle(8); float ang = 0f; const float freeze = 22.08f; Vector3 lens = St.W(0.05f, 0.52f, 0.12f);
                yield return Roll(21.3f, 23.0f, t =>
                {
                    if (t < freeze) { if (Tick(t, 20.8f, freeze, 0.13f, out int s)) { pB.Add(s % 2 == 0 ? "S 4 0 0; N 4 8 14; HD -4 9 13; C 3 0 5" : "S -5 0 0; N -4 -8 -14; HD 3 -9 -13; C -3 0 -5", 9f, 0.42f); if (s % 2 == 0) { Cue("tug", t); Chips(pB.head.position + Vector3.down * 0.05f, 4, 0.7f); } pB.Kick("squash", s % 2 == 0 ? -1.6f : 1.6f); } if (On(t, 21.5f)) { Cue("pull", t); pB.To("@sit; H -30; S -12; C -12; HD -4; N 0", 5f, 0.5f); } if (Tick(t, 21.0f, freeze, 0.42f, out int p0)) pP.Go("sway", p0 % 2 == 0 ? 0.7f : -0.7f, 3f, 0.6f); }
                    if (On(t, 21.94f)) { Cue("ears", t); pP.Kick("hop", 0.35f); pP.still = true; Ink("bang", () => pP.head.position + Vector3.up * 0.34f + cam.transform.right * 0.15f, 0.22f, 0.4f); }
                    if (On(t, freeze)) { Cue("caught", t); pB.To(SitCat, 9f, 0.5f); pB.Add("", 9f, 0.6f); pB.life = 0.1f; pB.still = true; pB.look = lens; pB.Feel("panic", 9f, 0.45f); pB.Go("pupil", 0.30f).Go("size", 1.30f).Go("ear.L", -34f, 9f, 0.4f).Go("ear.R", -34f, 9f, 0.4f); pB.Tail("pipe"); Ink("sweat", () => pB.head.position + cam.transform.right * 0.16f + Vector3.up * 0.16f - cam.transform.forward * 0.1f, 0.10f, 0.7f, Vector3.down * 0.25f, 0f, -12f); } if (On(t, 22.50f)) pB.Go("lx", -0.6f, 6f, 0.8f); if (On(t, 22.72f)) pB.Go("lx", 0.0f, 6f, 0.8f);
                    // hat, head, shoulder: slow as a door in a bad film
                    if (On(t, 22.16f)) { Cue("turns", t); pP.how2(1.6f, 0.9f); pP.look = lens; pP.Feel("suspect", 3f, 0.7f); pP.Go("brow", 0f); Lips3(0.055f, 0.012f, -0.35f, 0f, 0.2f); } ang = 158f * S(22.26f, 22.92f, t); P.transform.rotation = Quaternion.Euler(0f, St.yaw + ang, 0f); if (On(t, 22.40f)) pP.To("H 10; S 14; C 4; N 2; HD 0; LL -40 62 -22; LR -34 54 -20; UpArm.L 14 50 10; UpArm.R 14 -50 -10; LoArm.L 0 0 -50; LoArm.R 0 0 50", 2.0f, 0.8f); if (On(t, 22.75f)) Cue("music_stop", t);
                }, t =>
                {
                    Vector3 m = pB.Bone("Mouth").position + B.transform.forward * 0.03f + Vector3.down * 0.02f, side = B.transform.right; float shake = t < freeze ? 1f : Mathf.Exp(-(t - freeze) * 7f); for (int j = 0; j <= 26; j++) for (int i = 0; i <= 8; i++) { float u = i / 8f * 2f - 1f, v = 1f - j / 26f, w = Mathf.Lerp(0.055f, 0.100f, Mathf.Min(1f, v * 2.4f)); Vector3 c = m + Vector3.down * v * 0.18f + B.transform.forward * (0.10f * v * v + 0.03f * Mathf.Sin(v * 7f - t * 24f) * shake * v) + side * 0.06f * Mathf.Sin(v * 5f - t * 30f) * shake * v; bite.p[j * 9 + i] = c + side * u * w * (1f + 0.10f * Rough(v * 1.4f, i == 0 ? 1f : 7f) * (i == 0 || i == 8 ? 1f : 0f)) + B.transform.forward * 0.03f * u * u; if (bite.p[j * 9 + i].y < 0.015f) bite.p[j * 9 + i].y = 0.015f; bite.uv[j * 9 + i] = new Vector2(0.185f - u * 0.075f, 0.745f + (0.5f - v) * 0.16f); } bite.Push(); Flutter(1f);
                }, t => { Vector3 e = St.W(0.05f, 0.56f + 0.06f * S(22.1f, 23f, t), 0.14f); Eye(e, St.W(0.0f, 0.64f + 0.16f * S(22.2f, 22.95f, t), 2.1f), Punched(t, 60f)); Hand_(t, 0.35f); Shudder(t); float f = Mathf.Lerp(1.25f, 2.45f, S(21.95f, 22.45f, t)); Focus(f, 4.5f, 34f); });
                Focus(0f);
            }

            // ================================================================== d16  "Push him far enough..."
            static IEnumerator D16()
            {
                Ruin(); PutMan(St, 0f, 1.5f); const string Fists = "S 6; C 6; N 2; HD -2; UpArm.L 14 58 -10; UpArm.R 14 -58 10; LoArm.L 0 0 -34; LoArm.R 0 0 34; Belly 6"; pP.Cut(Fists); pP.Feel("angry", 6f, 0.5f, true); pP.Now("brow", 0f); Lips3(0.06f, 0.012f, -0.5f, 0f, 1f); pP.Hand('L', "fist").Hand('R', "fist"); Vector3 lens = T(0f, 4.4f, 1.3f); var hatG = LooseHat(); hatG.SetActive(false); yield return Settle(8); float red = 0.15f; Vector3 hv = default; bool flew = false;
                yield return Roll(29.5f, 30.95f, t =>
                {
                    if (On(t, 29.0f)) pP.look = lens; if (On(t, 29.40f)) pP.To(Fists + "; LR -52 74 -20", 9f, 0.55f); if (On(t, 29.52f)) { Cue("stomp", t); pP.To(Fists + "; H 4; LL -8 12 -4; LR -8 12 -4", 11f, 0.5f); Bump(t, 1.8f); Punch(t, 0.06f); pP.Kick("squash", -5f); Dust(St.W(-0.2f, 0.04f, 1.75f), 1.3f); Dust(St.W(0.1f, 0.04f, 1.75f), 1.0f); Ring_(St.W(-0.12f, 0.10f, 1.8f), 12, 0.22f, 2.0f, new Color(1f, 0.92f, 0.8f, 0.95f), 0.026f); Chips(St.W(-0.1f, 0.05f, 1.9f), 12, 0.9f); red = 0.35f; } if (Tick(t, 29.55f, 29.98f, 0.13f, out int g)) { Lips3(0.06f, g % 2 == 0 ? 0.030f : 0.010f, -0.5f, 1f, 0.7f); pP.Go("tilt", g % 2 == 0 ? 6f : -6f, 5f, 0.6f); }
                    if (On(t, 30.0f)) { Cue("boil", t); red = 0.75f; Bump(t, 1.4f); Punch(t, 0.08f); pP.To("S -2; C 2; N 4; HD 0; UpArm.L 0 26 -10; UpArm.R 0 -26 10; LoArm.L 0 0 -84; LoArm.R 0 0 84; Belly -4", 9f, 0.45f); pP.Go("brow", 0.1f).Go("size", 1.2f).Go("pupil", 0.22f); pP.shiver = 2.4f; Lips3(0.075f, 0.040f, -0.55f, 1f, 0.7f); Ink("vein", () => pP.head.position + cam.transform.right * 0.20f + Vector3.up * 0.18f - cam.transform.forward * 0.18f, 0.17f, 0.95f); } if (t > 30.0f && t < 30.5f) { red = Mathf.MoveTowards(red, 1f, 0.03f); if (Tick(t, 30.02f, 30.5f, 0.066f, out int s)) foreach (float sd in new[] { -1f, 1f }) Puffs(pP.head.position + cam.transform.right * 0.24f * sd + Vector3.up * 0.10f, cam.transform.right * 1.5f * sd + Vector3.up * 0.4f, 1, 0.19f); }
                    if (On(t, 30.5f)) { Cue("freeze", t); pP.shiver = 0f; pP.life = 0f; pP.still = true; pP.To("S -5; C -5; N 0; HD 2; UpArm.L 0 40 0; UpArm.R 0 -40 0; LoArm.L 0 0 -20; LoArm.R 0 0 20; Belly -14", 12f, 0.6f); pP.Hand('L', "open").Hand('R', "open"); pP.Feel("panic", 12f, 0.5f); pP.Go("brow", 0.8f).Go("size", 1.5f).Go("pupil", 0.12f); Lips3(0.030f, 0.024f, 0f, 0f, 0.9f); Punch(t, 0.10f); Bump(t, 0.7f); }
                    if (On(t, 30.66f)) { Cue("hat_pops", t); flew = true; var r = P.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Painter_Hat"); hatG.SetActive(true); hatG.transform.position = r.bounds.center; P.HatVisible(false); hv = V(0f, 3.3f, 0f); pP.Kick("squash", -4f); foreach (float sd in new[] { -1f, 0f, 1f }) Puffs(pP.head.position + Vector3.up * 0.38f, Vector3.up * 1.6f + cam.transform.right * sd * 0.9f, 2, 0.22f); Ring_(pP.head.position + Vector3.up * 0.40f, 14, 0.18f, 2.4f, new Color(1f, 1f, 1f, 0.95f), 0.022f); Bump(t, 1.2f); Punch(t, 0.05f); }
                }, t => { Flush(red); Flutter(1.2f); if (flew) { hv += Vector3.down * 7.5f / Fps; hatG.transform.position += hv / Fps; hatG.transform.rotation = Quaternion.Euler(-160f / Fps, 60f / Fps, 90f / Fps) * hatG.transform.rotation; } },
                t => { if (t < 29.98f) Lens(t, 0f, 4.35f - 0.4f * (t - 29.5f), 1.12f, 0f, 1.3f, 1.10f, 43f, 0.3f); else if (t < 30.48f) Lens(t, 0.12f, 3.65f - 0.35f * (t - 30f), 1.30f, 0f, 1.3f, 1.34f, 38f, 0.5f); else Lens(t, -0.05f, 3.05f, 1.50f, 0f, 1.4f, 1.55f, 38f); });
                Flush(0f); pP.shiver = 0f;
            }

            // ================================================================== d17  "and he'll sit down, and tell the wall about it."
            const float SitDown = 0.325f;
            static IEnumerator D17()
            {
                wall = new Film(-2.4f, -1.55f, -0.98f, -0.34f, 0.34f, 0.96f, 1.5f, 2.4f); float[] tp = { 1.6f, 0.95f, 0f, 2.35f, 0f, 1.0f, 1.45f }; for (int i = 0; i < 7; i++) { if (tp[i] <= 0f) wall.gone[i] = true; else if (tp[i] < 2.3f) { wall.Peel(i, tp[i]); wall.keep[i] = 0.9f; } } wall.Snap(); Litter(40, 0.5f, 2.6f, 1.3f); Motes(46); key.intensity *= 0.86f; cool.intensity *= 1.25f; grade.colorFilter.Override(new Color(0.96f, 0.97f, 1.04f)); P.HatVisible(false); var hatG = LooseHat(); hatG.transform.position = St.W(-0.12f, 0.13f, 1.95f); hatG.transform.rotation = HatRest;
                const float N0 = 0.70f; PutMan(St, 0f, N0, 180f); const string Droop = "S 8; C 8; N 6; HD 10; UpArm.L 0 60 -8; UpArm.R 0 -60 8; LoArm.L 0 0 -16; LoArm.R 0 0 16", Low = "H 0; S 22; C 12; N 4; HD 4; LL -92 14 -42; LR -92 14 -42; Belly 14; UpArm.L -40 16 -70; UpArm.R -30 -30 70; LoArm.L 0 0 -40; LoArm.R 0 0 40"; pP.Cut(Droop); pP.Feel("hurt", 6f, 0.5f, true); pP.Now("brow", 0.3f); Lips3(0.05f, 0.012f, -0.4f, 0f, 1f); pP.Hand('L', "stop"); Both(p => { p.To(""); p.Feel("neutral", 6f, 0.5f, true); }); Away(A); Away(B); yield return Settle(8); Vector3 seatA = St.W(-0.66f, 0.02f, 0.80f), seatB = St.W(0.52f, 0.02f, 1.10f); Vector3 spine = default;
                yield return Roll(31.0f, 34.4f, t =>
                {
                    if (On(t, 30.7f)) { pP.Add("HD 0 0 30; N 0 0 12", 3f, 0.8f); } if (On(t, 31.02f)) { Cue("sigh", t); pP.Add("S -5; C -7; HD -4 0 30; N 0 0 12", 4f, 0.7f); } if (On(t, 31.26f)) { pP.Add("HD 0 0 26; N 0 0 10", 3f, 0.7f); pP.To(Low, 2.5f, 0.62f); } if (On(t, 31.46f)) { Cue("sit", t); pP.Kick("squash", -3.5f); Dust(St.W(-0.2f, 0.04f, 0.9f), 0.8f); Dust(St.W(0.25f, 0.04f, 0.9f), 0.7f); Bump(t, 0.6f); }
                    // one hand flat on the last piece of paper, one finger tells the wall
                    if (t > 31.5f) { float a = Mathf.Clamp01((t - 31.5f) * 4f); pP.reachL = St.W(-0.24f, 0.86f, 0.075f); pP.palmL = (V(0.15f, 1f, 0f), V(0f, 0f, 1f)); pP.Now("ik.L", a); } if (On(t, 31.75f)) pP.Add("HD -4 0 48; N 0 0 20; C 0 0 6", 2.6f, 0.7f); if (On(t, 32.0f)) Index('R', true); if (t > 32.0f) { float a = t - 32.2f, amp = S(32.2f, 32.4f, t); pP.reachR = St.W(0.20f + 0.055f * Mathf.Cos(a * 7.5f) * amp, 0.72f + 0.055f * Mathf.Sin(a * 7.5f) * amp, 0.22f); pP.palmR = (V(-0.25f, 0.45f, 0.85f), V(-0.2f, -0.6f, 0.5f)); pP.Now("ik.R", Mathf.Clamp01((t - 32.0f) * 6f)); }
                    if (Tick(t, 32.28f, 33.75f, 0.12f, out int w)) { Lips3(0.040f + 0.012f * (w % 3), 0.012f + 0.022f * ((w * 7) % 3) * 0.5f, -0.2f, 0f, 0.6f); if (w % 3 == 0) pP.Go("tilt", w % 2 == 0 ? 5f : -3f, 2.5f, 0.7f); if (w % 4 == 0) Cue("mumble", t); } if (On(t, 32.60f)) { Cue("tear", t); Ink("sweat", () => pP.head.position + cam.transform.right * -0.02f + Vector3.down * 0.02f - cam.transform.forward * 0.26f, 0.09f, 0.9f, Vector3.down * 0.35f); }
                    // they come, both, and say nothing
                    if (t > 32.15f && t < 32.92f) { float k = Mathf.InverseLerp(32.15f, 32.92f, t); Trot(A, St.W(-1.9f, 0.02f, 1.15f), seatA, Mathf.Min(0.99f, S(0f, 1f, k * 0.5f + 0.5f * k)), 1.9f, "Walk"); } if (On(t, 32.92f)) { Cue("cat1", t); A.transform.SetPositionAndRotation(seatA, Quaternion.Euler(0f, St.yaw + 196f, 0f)); pA.To(SitCat, 6f, 0.55f); pA.look = pP.head.position; pA.Feel("guilt", 4f, 0.7f); }
                    if (t > 32.42f && t < 33.20f) { float k = Mathf.InverseLerp(32.42f, 33.20f, t); Trot(B, St.W(1.9f, 0.02f, 1.35f), seatB, Mathf.Min(0.99f, k), 1.9f, "Walk"); } if (On(t, 33.20f)) { Cue("cat2", t); B.transform.SetPositionAndRotation(seatB, Quaternion.Euler(0f, St.yaw + 160f, 0f)); pB.To(SitCat, 6f, 0.55f); pB.look = pP.head.position; pB.Feel("guilt", 4f, 0.7f); }
                    if (t > 33.38f) { float a = S(33.38f, 33.54f, t), pat = t > 33.7f ? 0.030f * Mathf.Max(0f, Mathf.Sin((t - 33.7f) * 15f)) * (t < 34.12f ? 1f : 0f) : 0f; pB.reachL = Vector3.Lerp(St.W(0.36f, 0.55f, 1.12f), spine + (St.W(0.03f, 0f, 0.03f + pat) - St.at), a); pB.Now("ik.L", Mathf.Clamp01((t - 33.38f) * 9f)); pB.Now("ik.L", a); if (On(t, 33.40f)) pB.Add("S -8; C -6 -8 0; HD 6 6 0", 4f, 0.6f); } if (On(t, 33.52f)) { Cue("paw_on_back", t); pP.Kick("squash", 0.8f); pP.still = true; Lips3(0.045f, 0.012f, -0.35f, 0f, 0.3f); } if (On(t, 33.72f) || On(t, 33.92f)) Cue("pat", t);
                    if (On(t, 33.88f)) { Cue("sob", t); pP.still = false; pP.Add("S 6; C 6; HD 4 0 26; N 0 0 10", 9f, 0.4f); pP.Kick("squash", 2f); } if (On(t, 34.0f)) pP.Add("HD 0 0 26; N 0 0 10", 5f, 0.5f); if (On(t, 34.02f)) { pA.look = St.W(-0.75f, 0.6f, 0f); pA.Feel("smug", 5f, 0.6f); } if (t > 34.08f) { float a = Out3(34.08f, 34.20f, t), d = 0.10f * S(34.30f, 34.80f, t); pA.reachL = Vector3.Lerp(St.W(-0.72f, 0.25f, 0.5f), St.W(-0.76f, 0.60f - d, 0.40f), a); pA.Now("ik.L", a); if (On(t, 34.20f)) { Cue("hook", t); Chips(St.W(-1.0f, 0.62f, 0.12f), 3, 0.4f); } }
                }, t => { float down = S(31.26f, 31.50f, t); if (down > 0f) pP.ground = false; P.transform.position = St.W(0f, Mathf.Lerp(0f, -SitDown, down), N0); spine = pP.Bone("Chest").position + (St.W(0.10f, 0.02f, 0.235f) - St.at); StepMotes(t); Flutter(0.9f); },
                t => { Lens(t, K(t, 31f, 1.92f, 32.2f, 1.78f, 34.3f, 0.30f), K(t, 31f, 1.42f, 32.2f, 1.72f, 34.3f, 4.85f), K(t, 31f, 1.18f, 31.7f, 0.90f, 34.3f, 1.10f), 0f, K(t, 31f, 0.52f, 34.3f, 0.35f), K(t, 31.2f, 1.18f, 31.65f, 0.72f, 34.3f, 0.80f), 44f, 0.35f); });
                grade.colorFilter.Override(Color.white); motes.Clear();
            }

            static IEnumerator Dxx()
            {
                PutMan(St, 0f, 1.6f); pP.Cut("m_stand"); pP.life = 0f; yield return Settle(6); var body = P.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Painter_Body"); var lin = P.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Painter_Body_Lining"); var mat = body.material;
                for (int n = 0; n < 4; n++) { lin.enabled = n == 0; mat.SetShaderPassEnabled("SRPDefaultUnlit", n != 2); if (n == 3) { mat.SetTexture("_BaseMap", null); mat.SetShaderPassEnabled("SRPDefaultUnlit", false); } yield return Roll(0f, 0.1f, null, null, t => Eye(St.W(0f, 0.95f, 3.2f), St.W(0f, 0.95f, 1.6f), 36f), 0f); }
            }

            // ================================================================== d00: one pose, one lens of the storyboard, on the real models
            static IEnumerator D00()
            {
                Look_(); wall = new Film(-2.4f, -1.55f, -0.95f, -0.33f, 0.33f, 0.95f, 1.55f, 2.4f); Logo();
                foreach (var r in P.GetComponentsInChildren<Renderer>(true)) log.AppendLine("man " + r.name + " " + r.GetType().Name + " " + r.enabled + r.gameObject.activeInHierarchy + r.bounds); foreach (var r in A.GetComponentsInChildren<Renderer>(true)) log.AppendLine("cat " + r.name + " " + r.bounds.size); log.AppendLine(string.Join(" ", pP.Bones.Select(x => x.name))); log.AppendLine(string.Join(" ", pA.Bones.Select(x => x.name)));
                PutMan(St, 0f, 1.25f); pP.Cut("UpArm.L 0 4 0; UpArm.R 0 -4 0"); pP.Feel("happy", 6f, 0.5f, true); Put(A, St, -1.04f, 0.3f, 180f, 1.70f); Put(B, St, 1.04f, 0.3f, 180f, 1.70f); Both(p => { p.ground = false; p.Cut("up"); }); yield return Settle(20);
                yield return Roll(0f, 0.2f, t => { if (On(t, 0f)) { pP.look = cam.transform.position; Lips3(0.10f, 0.05f, 0.5f, 0.5f); } }, null, t => Eye(T(0f, 4.63f, 1.17f), T(0f, 0.6f, 1.26f), 46.9f), 0f);
                wall.Peel(1, 1.3f); wall.Peel(2, 0.4f); wall.Peel(3, 0.03f); wall.Peel(5, 0.8f); wall.Snap();
                yield return Roll(0f, 0.2f, t => { }, null, t => Eye(T(0f, 4.63f, 1.17f), T(0f, 0.6f, 1.26f), 46.9f), 0f);
                ManAway(); Put(A, St, -0.25f, 1.9f); Put(B, St, 0.25f, 1.9f); Both(p => { p.Reset(); p.Cut("sit"); p.Feel("neutral", 6f, 0.5f, true); }); yield return Settle(8);
                yield return Roll(0f, 0.2f, t => { pA.look = pB.look = cam.transform.position; }, null, t => Eye(T(0f, 4.7f, 0.55f), T(0f, 1.6f, 0.52f), 39f), 0f);
                Away(A); Away(B); PutMan(St, 0f, 1.6f); int n = 0; foreach (var f in new[] { "neutral", "proud", "happy", "hope", "panic", "suspect", "angry", "guilt" })
                {
                    pP.Reset(); pP.Cut(new[] { "m_stand", "m_hips", "m_shock", "m_up", "m_lean", "m_tiptoe", "m_stomp", "m_shield" }[n]); pP.Feel(f, 6f, 0.5f, true); pP.Hand('L', "point").Hand('R', n % 2 == 0 ? "open" : "fist"); pP.look = St.W(0f, 1.3f, 4f); Lips3(0.06f + 0.008f * n, 0.01f + 0.012f * n, 0.6f - 0.18f * n, n % 2, 1f); n++; yield return Settle(6);
                    yield return Roll(0f, 0.2f, null, null, t => Eye(St.W(0.2f, 1.35f, 4.1f), St.W(0f, 1.15f, 1.6f), 44f), 0f);
                }
            }
        }
    }
}
