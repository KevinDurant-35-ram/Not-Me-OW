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
    /// The scenes of the angry painter on film and in numbers. Temp/Cats/mischief_args.txt: parts (loaf bell pink break stages glue repeat interrupt pace props), "film" writes Recordings/Stage1/*.mp4 and the log of every sound for Tools/Audio/lab_mix.py.
    /// The rules run as in the game: the cat is played through its input, nobody pushes the painter.
    /// </summary>
    [InitializeOnLoad]
    public static class MischiefLab
    {
        const string Job = "60sOfFun.MischiefLab", Dir = "Temp/Cats/", Film = "Recordings/Stage1/"; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly StringBuilder log = new StringBuilder(); static int errors, vsWas = -1; static bool enWas;
        static MischiefLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Mischief", priority = 129)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Mischief] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir); Directory.CreateDirectory(Film); File.Delete(Dir + "mischief_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(11);
            string part = File.Exists(Dir + "mischief_args.txt") ? File.ReadAllText(Dir + "mischief_args.txt") : ""; Action<IEnumerator, Action, float> go = part.Contains("fast") ? PlayModeRunner.RunFast : PlayModeRunner.Run;
            go(Run(), () => { Cut(); if (vsWas >= 0) QualitySettings.vSyncCount = vsWas; vsWas = -1; if (film) Loc.Use(enWas); CatsBus.Callout -= Spoken; AudioManager.OnClip = null; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "mischief_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "mischief_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "mischief_log.txt", log.ToString()); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        public class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => true; public string Key(CatAction a) => a == CatAction.Use ? "E" : a == CatAction.Innocent ? "C" : "ЛКМ";
            CatCommands now; int read = -1;
            /// <summary>A press lasts one frame for everybody who asks, like on a real device.</summary>
            public CatCommands Read() { if (read != Time.frameCount) { read = Time.frameCount; now = Next; Next.jump = Next.pawPressed = Next.usePressed = Next.meow = false; } return now; }
        }

        // ------------------------------------------------------------------ the camera and the tape
        static Camera eye; static RenderTexture rt; static Texture2D read; static System.Diagnostics.Process ff; static Stream pipe; static int frame, tick; static StringBuilder tape; static Vector3 eyeAt, eyeTo; static bool eyeSet, wide; const int Wd = 1280, Hg = 720; static byte[] buf; static bool film;
        static void Roll(string name)
        {
            if (eye == null)
            {
                eye = new GameObject("LabCam").AddComponent<Camera>(); eye.enabled = false; eye.nearClipPlane = 0.05f; eye.useOcclusionCulling = false; eye.fieldOfView = 46f; eye.GetUniversalAdditionalCameraData().renderPostProcessing = true; eye.cullingMask = CatsRound.Instance.cameras[0].GetComponent<Camera>().cullingMask | (1 << 5);
                rt = new RenderTexture(Wd, Hg, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; read = new Texture2D(Wd, Hg, TextureFormat.RGB24, false);
            }
            eyeSet = false; frame = tick = 0; tape = new StringBuilder(); AudioManager.OnClip = Heard; CatsBus.Callout -= Spoken; CatsBus.Callout += Spoken; if (!film) return;
            var i = new System.Diagnostics.ProcessStartInfo(File.ReadAllText("Tools/Shorts/ffmpeg.txt").Trim(), "-y -v error -f rawvideo -pix_fmt rgb24 -s " + Wd + "x" + Hg + " -r 30 -i - -vf vflip -c:v libx264 -preset veryfast -crf 19 -pix_fmt yuv420p \"" + Path.GetFullPath(Film + name + "_mute.mp4") + "\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
            ff = System.Diagnostics.Process.Start(i); pipe = ff.StandardInput.BaseStream; tapeName = name;
        }
        static string tapeName;
        static string N(float f) => f.ToString("0.###", Inv); static string N(Vector3 v) => N(v.x) + " " + N(v.y) + " " + N(v.z);
        static void Heard(AudioClip c, Vector3? at, float v, float p) { var path = AssetDatabase.GetAssetPath(c); if (path != "") tape.AppendLine("S\t" + frame + "\t" + path + "\t" + N(v) + "\t" + N(p) + "\t" + (at.HasValue ? N(at.Value) : "-")); }
        static void Cut() { if (pipe != null) { pipe.Flush(); pipe.Close(); ff.WaitForExit(60000); pipe = null; ff = null; File.WriteAllText(Film + tapeName + "_tape.tsv", tape.ToString()); } AudioManager.OnClip = null; }

        static int lost;
        /// <summary>From the side where both are seen; a new place when he has gone or something stands in between.</summary>
        static void Aim(Vector3 a, Vector3 b, float back, Vector3? away = null)
        {
            if ((a - b).magnitude > 3.5f) b = a; int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); bool Sees(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore); Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.7f, head = a + Vector3.up * 1.3f, low = b + Vector3.up * 0.25f;
            lost = eyeSet && ((eyeAt - mid).magnitude > back * 1.9f || !Sees(eyeAt, head)) ? lost + 1 : 0; if (lost > 8 || eyeSet && (eyeAt - head).magnitude < 1.5f) eyeSet = false;
            if (!eyeSet)
            {
                float best = -99f; for (int i = 0; i < 48; i++) for (int e = 0; e < 3; e++)
                {
                    Vector3 d = Quaternion.Euler(-12f - 14f * e, i * 7.5f, 0f) * Vector3.forward; float free = Physics.SphereCast(mid, 0.15f, d, out var h, back, mask, QueryTriggerInteraction.Ignore) ? h.distance : back; Vector3 q = mid + d * (free - 0.15f);
                    float s = Mathf.Min(free, back) - 0.25f * e + (Sees(q, head) ? 3f : 0f) + (Sees(q, low) ? 3f : 0f) + 1.6f * Vector3.Dot(new Vector3(d.x, 0f, d.z).normalized, Vector3.Cross(Vector3.up, P.transform.forward)) * (i % 2 == 0 ? 1f : 1f) + 0.8f * Vector3.Dot(d, P.transform.forward); s -= (q - head).magnitude < 1.9f ? 5f : 0f; var inside = ApartmentRoom.All.FirstOrDefault(o => o.Contains(head)); if (inside != null && inside.Contains(q)) s += 4f; if (s > best) { best = s; eyeAt = q; }
                }
                eyeSet = true; lost = 0; eyeTo = mid;
            }
            eyeTo = Vector3.Lerp(eyeTo, mid, 0.12f); eye.transform.position = eyeAt; eye.transform.LookAt(eyeTo);
        }
        // what is said is drawn over the head it belongs to, through the eye of this film; the players' halves stay out of the picture
        class Line { public UnityEngine.UI.Text t; public Vector3 at; public float born; } static readonly List<Line> lines = new List<Line>();
        static void Spoken(Vector3 p, string s, Color c) { if (eye == null || (p - eye.transform.position).magnitude > 9f) return; var hud = GameObject.Find("CatsCanvas"); if (hud == null) return; var t = CatsUi.Label(hud.transform, s, 40, c, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(900f, 60f), true); CatsUi.Rim(t, 3f); lines.Add(new Line { t = t, at = p, born = Time.time }); }
        static void Lines(Canvas hud)
        {
            for (int i = lines.Count - 1; i >= 0; i--) { var l = lines[i]; float a = Time.time - l.born; if (l.t == null || a > 1.7f) { if (l.t != null) Object.DestroyImmediate(l.t.gameObject); lines.RemoveAt(i); continue; } Vector3 v = eye.WorldToViewportPoint(l.at + Vector3.up * 0.12f * a); var r = ((RectTransform)hud.transform).rect; l.t.rectTransform.anchorMin = l.t.rectTransform.anchorMax = Vector2.zero; l.t.rectTransform.pivot = new Vector2(0.5f, 0.5f); l.t.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(v.x, 0.2f, 0.8f) * r.width, Mathf.Clamp(v.y, 0.1f, 0.74f) * r.height); }
            foreach (Transform c in hud.transform) if (c.name != "Top" && !lines.Any(l => l.t != null && l.t.transform == c) && c.gameObject.activeSelf) { off.Add(c.gameObject); c.gameObject.SetActive(false); }
        }
        static readonly List<GameObject> off = new List<GameObject>();
        static void Expose(string still = null)
        {
            var hud = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c => c.name == "CatsCanvas"); if (hud != null) { hud.renderMode = RenderMode.ScreenSpaceCamera; hud.worldCamera = eye; hud.planeDistance = 0.12f; Lines(hud); } HouseLamps.Focus = eyeTo; eye.nearClipPlane = 0.05f;
            eye.targetTexture = rt; eye.Render(); eye.targetTexture = null; var o = RenderTexture.active; RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, Wd, Hg), 0, 0); RenderTexture.active = o; if (hud != null) { hud.renderMode = RenderMode.ScreenSpaceOverlay; hud.worldCamera = null; } foreach (var g in off) if (g != null) g.SetActive(true); off.Clear();
            if (still != null) { File.WriteAllBytes(Dir + still + ".jpg", read.EncodeToJPG(88)); return; }
            var raw = read.GetRawTextureData<byte>(); buf ??= new byte[raw.Length]; raw.CopyTo(buf); pipe.Write(buf, 0, buf.Length);
            foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (s.clip != null && s.volume > 0.004f && (s.loop || s.ignoreListenerPause)) tape.AppendLine("L\t" + frame + "\t" + AssetDatabase.GetAssetPath(s.clip) + "\t" + N(s.volume) + "\t" + N(s.pitch) + "\t" + (s.spatialBlend > 0.5f ? N(s.transform.position) : "-") + "\t" + s.GetInstanceID());
            tape.AppendLine("E\t" + frame + "\t" + N(eye.transform.position) + "\t" + N(eye.transform.right) + "\t" + N(MatchStateController.Instance.TimeRemaining)); frame++;
        }

        // ------------------------------------------------------------------ helpers
        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static Mischief M => Mischief.Instance; static MatchStateController MS => MatchStateController.Instance;
        static Pad a, b; static PlayerCat A, B;
        static IEnumerator Begin(bool two, float clean = 0.75f)
        {
            R.inputs.Clear(); a = new Pad(); b = new Pad(); R.Join(a); if (two) R.Join(b); R.Begin(); yield return null; yield return null; A = R.cats[0]; B = two ? R.cats[1] : null;
            foreach (var z in RenovationZone.All) { z.DebugCompleteAll(); if (!z.IsFloor) z.ApplySabotage((1f - clean) / Mathf.Max(0.1f, 1f), PestKind.Cat); } yield return null;
        }
        static IEnumerator Until(Func<bool> f, float max, Action each = null) { for (int i = 0; i < max * 30f && !f(); i++) { each?.Invoke(); if (MS.TimeRemaining < 12f) MS.DebugSetTimeRemaining(40f); yield return null; } }
        /// <summary>His things lie ready at the wall he is going to.</summary>
        static bool Ready => P.State == PainterState.Work && P.HasRoller && M.SheetOut && P.StateTime > 0.7f;
        static bool Hanging => P.State == PainterState.Work && P.work.Working && P.work.Wall(out _, out _) && M.SheetOut && P.StateTime > 0.6f;
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }
        /// <summary>The other cat, far from him, at a wall that still has paper.</summary>
        static void Wrecker(bool on)
        {
            if (B == null) return; b.Next.pawHeld = on; if (!on) return; Vector3 from = P.transform.position; Vector3 best = Vector3.zero, n = Vector3.forward; float bd = 0f;
            foreach (var z in RenovationZone.All) { if (z.IsFloor || z.WorldBounds.min.y > 2f || z.Clean < 0.5f) continue; var p = Wreckage.Focus(z); Vector3 q = p.World(new Vector2(p.size.x * 0.5f, 0f)) + p.n * 0.3f; q.y = 0f; float d = (q - from).magnitude; if (d > bd && !Physics.CheckSphere(q + Vector3.up * 0.3f, 0.2f, SfLayers.WorldMask & ~(1 << SfLayers.Pest))) { bd = d; best = q; n = p.n; } }
            Put(B, best, -n);
        }

        /// <summary>How deep his palm is in the fur: the real skins of this frame, millimetres (+ above).</summary>
        static float PalmOver(PlayerCat c)
        {
            var hand = P.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.bones.Any(q => q != null && q.name == "Hand.R")); var fur = c.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First(); var m1 = new Mesh(); var m2 = new Mesh(); hand.BakeMesh(m1, true); fur.BakeMesh(m2, true);
            int iH = Array.FindIndex(hand.bones, q => q != null && q.name == "Hand.R"), iF = Array.FindIndex(hand.bones, q => q != null && q.name == "Fingers.R"); var w = hand.sharedMesh.boneWeights; var hv = m1.vertices; var cv = m2.vertices.Select(v => fur.transform.TransformPoint(v)).ToArray(); var back = fur.sharedMesh.boneWeights; int[] body = fur.bones.Select((q, i) => (q, i)).Where(x => x.q != null && (x.q.name.StartsWith("Spine") || x.q.name == "Hips" || x.q.name == "Chest")).Select(x => x.i).ToArray(); float gap = 9f;
            for (int i = 0; i < hv.Length; i += 2) { if (w[i].boneIndex0 != iH && w[i].boneIndex0 != iF) continue; Vector3 v = hand.transform.TransformPoint(hv[i]); float top = -9f; for (int k = 0; k < cv.Length; k++) if (Array.IndexOf(body, back[k].boneIndex0) >= 0 && Mathf.Abs(cv[k].x - v.x) < 0.022f && Mathf.Abs(cv[k].z - v.z) < 0.022f) top = Mathf.Max(top, cv[k].y); if (top > -8f) gap = Mathf.Min(gap, v.y - top); }
            Object.Destroy(m1); Object.Destroy(m2); return gap * 1000f;
        }

        static IEnumerator Play(string name, float seconds, Func<bool> end, Action each, Vector3 other, Vector3? away, params int[] stills)
        {
            Roll(name); int tail = 45; for (int i = 0; i < seconds * 30f; i++)
            {
                tick++; each?.Invoke(); if (MS.TimeRemaining < 8f) MS.DebugSetTimeRemaining(30f); yield return null; Aim(P.transform.position, other, wide ? 4.6f : 3.3f, away); if (film) Expose(); if (stills.Contains(i)) Expose(name + "_" + i); if (end != null && end() && --tail < 0) break;
            }
            Cut();
        }

        static bool did; static float paceFrom;
        /// <summary>How long a cat needs to get there at half its speed.</summary>
        static IEnumerator Walk(Trick t) { if (t == Trick.Loaf) paceFrom = Time.time; Vector3 to = t == Trick.Bell ? M.Bell.Point : P.transform.position; yield return new PlayModeRunner.WaitSeconds(Mathf.Min(5f, (to - A.transform.position).magnitude * 1.3f / (CatsConfig.I.runSpeed * 0.5f))); }

        /// <summary>One trick through the cat's own buttons.</summary>
        static IEnumerator Do1(Trick t, bool stay = false)
        {
            did = false; a.Next = default; var want = t == Trick.Loaf ? PainterState.Charmed : t == Trick.Bell ? PainterState.Answer : PainterState.Pinked;
            if (t == Trick.Bell) { yield return Until(() => M.Bell.CanUse(A), 4f); Put(A, M.Bell.Point + new Vector3(0f, -0.45f, 0.32f), Vector3.back); yield return null; yield return null; a.Next.usePressed = true; }
            else if (t == Trick.Loaf) { yield return Until(() => Ready, 14f); Put(A, M.SheetAt, Vector3.Cross(Vector3.up, P.transform.forward)); yield return null; a.Next.innocent = true; }
            else { yield return Until(() => P.State == PainterState.Work && M.CanReady, 22f); Vector3 off = M.CanAt - M.TrayAt; off.y = 0f; off.Normalize(); if (!P.body.Sample(M.CanAt + off * 0.32f, 0.2f, out _)) off = P.transform.forward * -1f; Put(A, M.CanAt + off * 0.32f, -off); yield return null; yield return null; a.Next.usePressed = true; }
            yield return Until(() => P.State == want, t == Trick.Pink ? 11f : 8f); did = P.State == want; if (t != Trick.Loaf) a.Next = default;
        }

        // ------------------------------------------------------------------ what is checked
        static IEnumerator Run()
        {
            string only = File.Exists(Dir + "mischief_args.txt") ? File.ReadAllText(Dir + "mischief_args.txt").Trim() : ""; bool Do(string part) => only.Contains(part); film = Do("film"); if (film) { enWas = Loc.En; Loc.Use(false); } vsWas = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var none = new RenderTexture(16, 16, 16); foreach (var c in R.cameras) c.GetComponent<Camera>().targetTexture = none; yield return new PlayModeRunner.WaitSeconds(0.4f); CatPaw.OneButton = false;
            Say("mischief " + Mischief.On + ", effects " + MischiefFx.All.Count());
            if (Do("stages"))
            {   // the same wall, the same eye, four tempers; from near and from across the room
                yield return Begin(true, 0.55f); var tricks = new[] { Trick.Glue, Trick.Bell, Trick.Loaf }; Put(A, new Vector3(-9f, 0f, -0.9f), Vector3.back); Put(B, new Vector3(-8f, 0f, -0.9f), Vector3.back);
                yield return Until(() => Hanging, 20f); var spotZ = P.work.Zone; AudioManager.OnClip = null; Roll("stage"); Cut(); Vector3 at = P.transform.position; Quaternion turn = P.transform.rotation;
                for (int s = 0; s < 4; s++)
                {
                    if (s > 0) M.Landed(tricks[s - 1], A); if (s < 3) { for (int i = 0; i < 75; i++) { if (i % 10 == 0) { P.body.Teleport(at, turn); if (spotZ.Clean > 0.7f) spotZ.ApplySabotage(0.3f, PestKind.Cat); } if (MS.TimeRemaining < 12f) MS.DebugSetTimeRemaining(40f); yield return null; } } else yield return Until(() => P.State == PainterState.Breakdown && P.ActStep == 5 && P.body.Clips.ClipTime > 1.2f, 9f);
                    foreach (var h in R.GetComponentsInChildren<Canvas>(true)) h.enabled = false; Vector3 f = P.transform.forward, r = P.transform.right, m = P.transform.position + Vector3.up * (s == 3 ? 0.8f : 1.15f); float best = -9f; Vector3 dir = r; foreach (var d in new[] { r, -r, (r - f).normalized, (-r - f).normalized, (r - f * 0.4f).normalized, (-r - f * 0.4f).normalized }) { float free = Physics.SphereCast(m, 0.12f, d, out var hit, 4.6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? hit.distance : 4.6f; free += Vector3.Dot(d, f) * 0.5f; if (free > best) { best = free; dir = d; } }
                    float room = Mathf.Min(best, 4.4f); foreach (var (d, n) in new[] { (Mathf.Min(1.9f, room), "near"), (room, "far") }) { eye.transform.position = m + dir * d + Vector3.up * 0.1f; eye.transform.LookAt(m); eyeTo = m; Expose("stage_" + n + "_" + s); }
                    Say("stage " + s + ": is " + M.Stage + ", mood " + P.body.Face.mood + ", clip " + P.body.Clips.Current + ", room " + room.ToString("0.0") + (s == 2 ? ", he at " + at.ToString("F2") + " crooked " + M.CrookedNow : ""));
                }
            }
            if (Do("props"))
            {   // every new thing beside a cat, by day and in the dark
                yield return Begin(false, 0.5f); yield return Until(() => P.State == PainterState.Work && M.CanReady, 25f); Roll("prop"); Cut(); P.Script(true); var kit = M.Kit; Vector3 at0 = new Vector3(-5.2f, 0f, -1.1f); var things = new List<GameObject>(); int k = 0;
                foreach (var g in new[] { kit.can, kit.lid, kit.hat, kit.roller, kit.rag }) { var o = Mischief.Spawn(g, null, "Show"); o.transform.SetPositionAndRotation(at0 + new Vector3(k++ * 0.5f, 0.02f, 0f), Quaternion.Euler(0f, 200f, 0f)); things.Add(o); } Put(A, at0 + new Vector3(-0.55f, 0f, 0f), Vector3.right + Vector3.back); yield return new PlayModeRunner.WaitSeconds(0.4f);
                foreach (bool dark in new[] { false, true })
                {
                    if (dark) { ApartmentLightingController.Instance.StartBlackout(20f); yield return new PlayModeRunner.WaitSeconds(1.2f); } Vector3 m = at0 + new Vector3(0.75f, 0.2f, 0f); eye.transform.position = m + new Vector3(0f, 0.75f, -1.15f); eye.transform.LookAt(m); eyeTo = m; Put(A, at0 + new Vector3(-0.55f, 0f, 0f), Vector3.right + Vector3.back); yield return null; Expose("prop_" + (dark ? 2 : 1));
                    Vector3 b0 = M.Bell.transform.position; Put(A, new Vector3(b0.x, 0f, b0.z + 0.3f), Vector3.back); yield return null; eye.transform.position = b0 + new Vector3(0.5f, 1.1f, 2.0f); eye.transform.LookAt(b0 + Vector3.up * 0.7f); eyeTo = b0; Expose("prop_" + (dark ? 4 : 3));
                }
                foreach (var o in things) Object.Destroy(o); P.Script(false);
            }
            if (Do("repeat"))
            {   // every trick five times, each time in a new shift and at another wall; and what the second and the third time of the same trick do
                foreach (var trick in new[] { Trick.Loaf, Trick.Bell, Trick.Pink }.Where(t => Do("repeat" + t)))
                {
                    int ok = 0; string where = ""; for (int n = 0; n < 5; n++) { UnityEngine.Random.InitState(200 + n * 17); yield return Begin(n % 2 == 0, 0.55f); yield return Until(() => Hanging, 15f); for (int skip = 0; skip < n; skip++) { P.work.GiveUp(); yield return Until(() => !Hanging, 3f); yield return Until(() => Hanging, 12f); } yield return Do1(trick); if (did) ok++; else Say("  miss " + trick + " " + n + ": " + P.State + " sheet " + M.SheetOut + " can " + M.CanReady + " offer " + A.Paw.Current + " innocent " + A.Innocent + " " + A.InnocentFor.ToString("0.0") + " clean " + M.CleanFor(A).ToString("0") + " guilt " + (A.GuiltUntil - Time.time).ToString("0") + " atwork " + M.AtWork(A.transform.position) + " beside " + P.Beside(A.transform.position, P.transform.position, out _) + " worked " + (Time.time - M.WorkedAt).ToString("0.0") + " cat " + A.transform.position.ToString("F1") + " sheet " + M.SheetAt.ToString("F1") + " he " + P.transform.position.ToString("F1")); where += P.transform.position.ToString("F1"); a.Next = b.Next = default; }
                    Say("repeat " + trick + ": " + ok + " of 5 at " + where);
                }
                if (Do("repeatThree")) yield return Begin(true, 0.5f); if (Do("repeatThree")) foreach (int time in new[] { 1, 2, 3 }) { yield return Until(() => P.State == PainterState.Work && P.HasRoller && (P.transform.position - M.Bell.Point).magnitude > 4f, 25f); int far = Mathf.RoundToInt(P.body.PathLength(new Vector3(-9f, 0f, -1.7f))); yield return Until(() => M.Bell.CanUse(A), 5f); int s = M.Stage; bool r0 = false; Put(A, M.Bell.Point + new Vector3(0f, -0.45f, 0.32f), Vector3.back); yield return null; a.Next.usePressed = true; float from = -1f, to = -1f; string clip = ""; for (int i = 0; i < 30 * 13 && !(to > 0f && !Mischief.Raging); i++) { r0 |= Mischief.Raging; if (P.State == PainterState.Answer) { if (from < 0f) from = Time.time; if (P.ActStep == 3) clip = P.body.Clips.Current; } else if (from > 0f && to < 0f) to = Time.time; yield return null; } Say("bell no " + time + ": came " + (from > 0f) + " " + clip + " " + (to - from).ToString("0.0") + " s from " + far + " m, window " + r0 + ", stage " + s + " -> " + M.Stage); }
            }
            if (Do("interrupt"))
            {   // every scene cut in the middle: a gag, a pause, the end of the shift, the friend's crime. Nobody may stay stuck, nothing may stay hanging
                foreach (var trick in new[] { Trick.Loaf, Trick.Bell, Trick.Pink, Trick.Glue }.Where(t => Do("interrupt" + t)))
                    foreach (string how in new[] { "gag", "pause", "end", "leave" })
                    {
                        if (trick == Trick.Glue && how == "leave") continue; UnityEngine.Random.InitState(40); yield return Begin(true, 0.55f); yield return Until(() => Hanging, 15f); if (trick == Trick.Glue) { foreach (var t in new[] { Trick.Glue, Trick.Bell, Trick.Loaf }) M.Landed(t, A); yield return Until(() => P.State == PainterState.Breakdown, 5f); } else yield return Do1(trick); yield return new PlayModeRunner.WaitSeconds(trick == Trick.Glue ? 3.2f : 1.6f); var was = P.State; int step = P.ActStep;
                        if (how == "gag") P.BecomeVictim(Gag.Bonk, B); else if (how == "leave") a.Next = default; else if (how == "pause") { MS.TogglePause(); for (int i = 0; i < 20; i++) yield return null; MS.TogglePause(); } else { MS.DebugSetTimeRemaining(0.05f); yield return new PlayModeRunner.WaitSeconds(1f); }
                        a.Next = how == "pause" ? a.Next : default; float left = how == "end" ? 1f : 14f; yield return Until(() => P.State == PainterState.Work, left); yield return new PlayModeRunner.WaitSeconds(how == "end" ? 0.5f : 1f);
                        bool hat = SfUtil.FindDeep(P.transform, "Painter_Hat").gameObject.activeSelf; var loose = new[] { "Rag", "HatCrumpled", "RollerPink" }.Where(n => { var g = GameObject.Find(n); return g != null && g.activeInHierarchy; }).ToArray(); bool free = A.Free || how == "end"; bool good = (how == "end" || !P.Acting) && hat && (loose.Length == 0 || P.Acting) && (how == "end" ? !Mischief.Raging && MischiefFx.QuadsNow == 0 : true);
                        Say("cut " + (trick == Trick.Glue ? "Breakdown" : trick.ToString()) + " by " + how + ": was " + was + "/" + step + ", now " + P.State + ", hat " + hat + ", loose [" + string.Join(",", loose) + "], cat free " + free + ", fx " + MischiefFx.QuadsNow + (good ? " ok" : " BAD"));
                    }
            }
            if (Do("pace"))
            {   // alone and in no hurry: three different pranks and the breakdown, by the clock of the shift
                yield return Begin(false, 0.5f); foreach (var z in RenovationZone.All) z.ResetForRound(true); float t0 = MS.TimeRemaining; float real = 0f; bool broke = false; foreach (var trick in new[] { Trick.Loaf, Trick.Bell, Trick.Pink }) { if (trick == Trick.Loaf) paceFrom = Time.time; else yield return Until(() => !P.Acting || trick == Trick.Pink, 20f); float go = Time.time; if (trick != Trick.Bell) yield return Until(() => Hanging && (trick != Trick.Pink || M.CanReady), 25f); float way = Mathf.Min(6f, ((trick == Trick.Bell ? M.Bell.Point : P.transform.position) - A.transform.position).magnitude * 1.3f / (CatsConfig.I.runSpeed * 0.6f)); if (Time.time - go < way) yield return new PlayModeRunner.WaitSeconds(way - (Time.time - go)); yield return Do1(trick, true); Say("pace: " + trick + " " + did + " at " + (Time.time - paceFrom).ToString("0.0") + " s, stage " + M.Stage); if (trick == Trick.Loaf) { yield return new PlayModeRunner.WaitSeconds(3f); } a.Next = default; }
                yield return Until(() => { if (P.State == PainterState.Breakdown) { if (!broke) Say("pace: breakdown starts at " + (Time.time - paceFrom).ToString("0.0") + " s"); broke = true; } return broke && P.State != PainterState.Breakdown; }, 25f); Say("pace: breakdown " + broke + " over at " + (Time.time - paceFrom).ToString("0.0") + " s");
            }
            if (Do("place"))
            {   // does he find room for his sheet and his can in every room?
                yield return Begin(true, 0.3f); int walls = 0, sheets = 0, cans = 0; Vector3 was = Vector3.zero; for (int i = 0; i < 30 * 35; i++) { MS.DebugSetTimeRemaining(30f); yield return null; if (P.State != PainterState.Work || !P.work.Working || !P.work.Wall(out _, out _) || P.StateTime < 0.1f || (P.transform.position - was).magnitude < 0.7f) continue; was = P.transform.position; yield return new PlayModeRunner.WaitSeconds(0.45f); walls++; if (M.SheetOut) sheets++; if (M.CanReady) cans++; Say("place: " + P.work.Zone?.zoneId + " at " + was.ToString("F1") + " sheet " + M.SheetOut + " can " + M.CanReady); }
                Say("place: walls " + walls + ", sheets " + sheets + ", cans " + cans);
            }
            if (Do("loaf"))
            {
                yield return Begin(true); yield return Until(() => Ready, 20f); Put(A, M.SheetAt, Vector3.Cross(Vector3.up, P.transform.forward)); a.Next.innocent = true; bool sent = false; float pet = 0f; var gaps = new List<float>(); int stage = M.Stage; float bar = MS.GlobalProgress; bool raged = false; int k = 0;
                yield return Play("loaf", 24f, () => P.State != PainterState.Charmed && pet > 0f, () => { if (Mischief.Raging && !sent) { sent = true; Wrecker(true); } b.Next.pawHeld = Mischief.Raging; raged |= Mischief.Raging; if (P.State == PainterState.Charmed && P.ActStep == 2) { pet += 1f / 30f; if (k++ % 4 == 0 && P.Touching == 1 && Mathf.Repeat(P.body.Clips.ClipTime * 30f, 20f) < 12f && pet > 0.4f) { gaps.Add(PalmOver(A)); if (gaps.Count < 8) Say("  palm " + P.body.Life.Probe + ", he to cat " + Vector3.Distance(P.transform.position, A.transform.position).ToString("0.00")); } } }, A.transform.position, P.transform.forward * -1f, 12, 30, 50, 70, 90, 120, 250);
                Say("loaf: pets " + pet.ToString("0.0") + " s, stage " + stage + " -> " + M.Stage + ", window " + raged + ", palm over fur mm " + (gaps.Count == 0 ? "none" : string.Join(" ", gaps.Select(g => g.ToString("0")))) + ", bar " + bar.ToString("0.00") + " -> " + MS.GlobalProgress.ToString("0.00") + ", state " + P.State); a.Next = b.Next = default;
            }
            if (Do("bell"))
            {
                yield return Begin(true); yield return Until(() => Hanging, 20f); Vector3 btn = M.Bell.Point; Put(A, new Vector3(btn.x, 0f, btn.z + 0.32f), Vector3.back); yield return new PlayModeRunner.WaitSeconds(0.3f); Say("bell: offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "") + ", he is " + (P.transform.position - btn).magnitude.ToString("0.0") + " m away"); wide = true;
                float at = -1f, open = -1f, done = -1f; bool pressed = false; yield return Play("bell", 26f, () => done > 0f, () => { if (!pressed && tick > 10) { pressed = true; a.Next.usePressed = true; } if (at < 0f && P.State == PainterState.Answer) { at = Time.time; Wrecker(true); } if (at > 0f && open < 0f && P.ActStep == 3) { open = Time.time; eyeSet = false; } if (at > 0f && done < 0f && P.State != PainterState.Answer) done = Time.time; }, new Vector3(btn.x - 0.5f, 0f, btn.z + 0.5f), Vector3.forward, 12, 40, 80, 112, 125, 135, 150, 165, 180, 190);
                Say("bell: heard " + (at > 0f) + ", way " + (open - at).ToString("0.0") + " s, held " + (done - at).ToString("0.0") + " s, stage " + M.Stage); a.Next = b.Next = default; wide = false;
            }
            if (Do("pink"))
            {
                yield return Begin(true, 0.3f); yield return Until(() => P.State == PainterState.Work && M.CanReady, 25f); Vector3 can = M.CanAt, off = (can - M.TrayAt).normalized; Put(A, can + off * 0.3f, -off); yield return new PlayModeRunner.WaitSeconds(0.3f); Say("pink: offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "")); bool pressed = false, sent = false; float at = -1f, done = -1f; float bar = 0f;
                yield return Play("pink", 28f, () => done > 0f, () => { if (!pressed && tick > 8) { pressed = true; a.Next.usePressed = true; } if (at < 0f && P.State == PainterState.Pinked) { at = Time.time; bar = MS.GlobalProgress; Put(A, can + off * 1.6f, -off); } if (Mischief.Raging && !sent) { sent = true; Wrecker(true); } b.Next.pawHeld = Mischief.Raging; if (at > 0f && done < 0f && P.State != PainterState.Pinked) done = Time.time; }, at > 0f ? P.transform.position : can, P.transform.forward * -1f, 14, 40, 60, 85, 100, 125, 150, 200, 300);
                Say("pink: started " + (at > 0f) + ", lasted " + (done - at).ToString("0.0") + " s, stage " + M.Stage + ", bar " + bar.ToString("0.00") + " -> " + MS.GlobalProgress.ToString("0.00")); a.Next = b.Next = default;
            }
            if (Do("seat"))
            {   // from the middle of every room: which wall does he choose to cry at?
                yield return Begin(true); foreach (var room in ApartmentRoom.All) { if (!P.body.Sample(room.transform.position, 1.2f, out var on)) { Say("seat " + room.id + ": no floor"); continue; } bool ok = Wreckage.SeatByWall(on, P.body, out var st, out var no); float wall = Physics.Raycast(st + Vector3.up * 0.8f, -no, out var h, 3f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? h.distance : -1f; Say("seat " + room.id + ": " + ok + " at " + st.ToString("F2") + " wall in front " + wall.ToString("0.00") + " " + Wreckage.SeatLog); }
            }
            if (Do("break"))
            {
                yield return Begin(true); yield return Until(() => Hanging, 20f); foreach (var t in new[] { Trick.Glue, Trick.Bell, Trick.Loaf }) { M.Landed(t, A); Say("  stage " + M.Stage); } Say("break: stage " + M.Stage + " due " + M.BreakDue); Wrecker(true); float at = -1f, done = -1f, head = 9f, slip = 0f; Vector3 last = Vector3.zero; bool strong = true, grabbed = false; float bar = MS.GlobalProgress; Vector3 look = P.transform.position;
                yield return Play("break", 26f, () => done > 0f, () => { b.Next.pawHeld = true; if (P.State == PainterState.Breakdown) { if (at < 0f) at = Time.time; strong &= Mischief.Raging; if (P.ActStep == 5) { P.work.Wall(out _, out _); { var beam = Physics.RaycastAll(P.body.Head.position, -P.TouchN, 2f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore); foreach (var q in beam) head = Mathf.Min(head, q.distance); } if (last != Vector3.zero) slip = Mathf.Max(slip, (P.transform.position - last).magnitude); last = P.transform.position; } } else if (at > 0f && done < 0f) done = Time.time; grabbed |= P.Carrying != null; look = P.transform.position; }, look, P.transform.forward * -1f, 8, 24, 32, 40, 60, 90, 120, 150, 230, 280);
                Say("break: lasted " + (done - at).ToString("0.0") + " s, claws strong all the time " + strong + ", grabbed " + grabbed + ", head to wall " + head.ToString("0.00") + " m, root moved " + slip.ToString("0.000") + ", stage " + M.Stage + ", hat on " + SfUtil.FindDeep(P.transform, "Painter_Hat").gameObject.activeSelf + ", bar " + bar.ToString("0.00") + " -> " + MS.GlobalProgress.ToString("0.00")); a.Next = b.Next = default;
            }
        }
    }
}
