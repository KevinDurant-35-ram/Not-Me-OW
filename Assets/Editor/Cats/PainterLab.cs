using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The painter on film: strips of every kind of work in the real flat, sole slip in the game, and how well the palms sit on the cat.
    /// Temp/Cats/painter_args.txt may name the parts (gaits work carry chase tricks); empty = all. Output: Temp/Cats/p_*.jpg, painter_log.txt, painter_done.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class PainterLab
    {
        const string Job = "60sOfFun.PainterLab", Dir = "Temp/Cats/";
        static readonly StringBuilder log = new StringBuilder(); static int errors;
        static PainterLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Painter Motion", priority = 115)]
        public static void Go()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Cats] stop Play Mode first"); return; }
            if (EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsAtticScenePath); }
            Directory.CreateDirectory(Dir); File.Delete(Dir + "painter_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f;
            float was = Time.fixedDeltaTime; Time.fixedDeltaTime = 1f / 60f;
            PlayModeRunner.Run(Run(), () =>
            {
                Time.fixedDeltaTime = was; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "painter_log.txt", log.ToString()); File.WriteAllText(Dir + "painter_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode();
            }, 1f / 60f);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 15) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => true; public string Key(CatAction a) => "";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }

        static IEnumerator Run()
        {
            string only = File.Exists(Dir + "painter_args.txt") ? File.ReadAllText(Dir + "painter_args.txt").Trim() : ""; bool Do(string part) => only == "" || only.Contains(part);
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; yield return new PlayModeRunner.WaitSeconds(0.4f);
            var a = new Pad(); var b = new Pad();
            if (only.Contains("solo"))
            {   // one player, one cat, the whole screen: twenty seconds of a real shift
                r.Join(a); r.Begin(); yield return null; yield return null; var S = r.cats[0]; int states = 0; var last = p.State; float least = 1f;
                for (int i = 0; i < 1200; i++) { a.Next.pawHeld = true; a.Next.move = new Vector2(Mathf.Sin(i * 0.013f), i % 240 < 90 ? 1f : 0f); if (i % 170 == 0) a.Next.jump = true; yield return null; if (p.State != last) { last = p.State; states++; } least = Mathf.Min(least, ms.GlobalProgress); if (i == 300 || i == 700 || i == 1100) { CatsLab.Shot("solo_" + i, 1920, 1080); } }
                log.AppendLine("solo: cats " + r.cats.Length + ", phase " + r.Phase + ", painter changed state " + states + " times, repair " + ms.GlobalProgress.ToString("0.00") + ", camera " + S.cam.cam.rect); yield break;
            }
            if (only.Contains("shift"))
            {   // one player from the first second to the results, played by the tearing bot
                r.Join(new CatBot(r.allCats[0], BotStyle.TearAndRun, 7)); r.Begin(); yield return null; yield return null; int n = 0, states = 0; float top = 0f; var last = p.State; bool late = false;
                for (; n < 9000 && r.Phase != CatsPhase.Results; n++) { yield return null; if (p.State != last) { last = p.State; states++; } if (r.Phase == CatsPhase.Playing) top = Mathf.Max(top, ms.GlobalProgress); if (n == 1500 || n == 3000) CatsLab.Shot("shift_" + n, 1920, 1080); if (!late && r.Phase == CatsPhase.Finale) { late = true; yield return new PlayModeRunner.WaitSeconds(1.2f); CatsLab.Shot("shift_finale", 1920, 1080); } }
                yield return new PlayModeRunner.WaitSeconds(1.6f); CatsLab.Shot("shift_results", 1920, 1080);
                log.AppendLine("solo shift: cats " + r.cats.Length + ", phase " + r.Phase + " after " + n + " frames, painter changed state " + states + " times, caught " + p.Catches + ", repair at most " + top.ToString("0.00") + ", end " + r.FinalPercent.ToString("0.00") + ", cats won " + r.CatsWon); yield break;
            }
            r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null; var A = r.cats[0]; var B = r.cats[1];
            var cam = new GameObject("PainterCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f; cam.allowHDR = true;
            var game = r.cameras[0].GetComponent<Camera>().GetUniversalAdditionalCameraData(); var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = game.antialiasing; data.antialiasingQuality = game.antialiasingQuality; data.volumeLayerMask = game.volumeLayerMask;
            var film = new List<Texture2D>(); Vector3 side = new Vector3(1f, 0.12f, 0.05f), q = new Vector3(0.8f, 0.18f, 1f), left = new Vector3(-1f, 0.15f, 0.55f), back = new Vector3(0.75f, 0.3f, -1f);
            void Shot(Vector3 dir, float far = 4.3f, float up = 0.9f, bool world = true)
            {
                const int w = 300, h = 320; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); Vector3 at = p.transform.position + Vector3.up * up; Vector3 d = default; float room = -1f, ask = far;
                int solid = ~((1 << SfLayers.Pest) | (1 << 2) | (1 << SfLayers.Viewmodel));
                foreach (var (mx, turn) in new[] { (1f, 0f), (-1f, 0f), (1f, 25f), (-1f, 25f), (1f, -25f), (-1f, -25f) })
                {
                    Vector3 l = Quaternion.Euler(0f, turn, 0f) * dir.normalized; l.x *= mx; Vector3 e = p.transform.TransformDirection(l); float clear = Physics.SphereCast(at, 0.12f, e, out var hit, ask, solid, QueryTriggerInteraction.Ignore) ? hit.distance - 0.1f : ask;
                    if (clear > room + 0.35f) { room = clear; d = e; }
                }
                far = Mathf.Max(1f, room);
                cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan2(1.08f, far) * Mathf.Rad2Deg, 24f, 80f); cam.transform.position = at + d * far; cam.transform.LookAt(at); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); film.Add(t);
            }
            void Save(string name)
            {
                if (film.Count == 0) return; int w = film[0].width, h = film[0].height; var t = new Texture2D(w * film.Count, h, TextureFormat.RGB24, false); for (int i = 0; i < film.Count; i++) { t.SetPixels(i * w, 0, w, h, film[i].GetPixels()); Object.DestroyImmediate(film[i]); }
                File.WriteAllBytes(Dir + "p_" + name + ".jpg", t.EncodeToJPG(88)); Object.DestroyImmediate(t); film.Clear();
            }
            void Fresh(float x, float z, float yaw)
            {
                foreach (var s in SandboxAppliance.All) s.ResetForRound(true); A.ResetForRound(true); B.ResetForRound(true); p.ResetForRound(true); a.Next = b.Next = default; ms.DebugSetTimeRemaining(55f);
                p.body.Teleport(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f)); p.body.Life.Settle(); A.Teleport(new Vector3(8.2f, 0.02f, -4f), Quaternion.identity); B.Teleport(new Vector3(9f, 0.02f, 4f), Quaternion.identity);
            }
            var feet = new[] { SfUtil.FindDeep(p.transform, "Foot.L"), SfUtil.FindDeep(p.transform, "Foot.R") }; var grab = typeof(PainterBrain).GetMethod("Catch", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var x in r.cameras) x.GetComponent<Camera>().enabled = false;

            if (only.Contains("curtain"))
            {   // the clock stands still, the cat is invisible: whatever differs is the curtain giving way
                p.Script(true); var C = r.cats[0]; foreach (var x in C.GetComponentsInChildren<Renderer>()) x.enabled = false; r.cats[1].Teleport(new Vector3(6f, 0.03f, -3.5f), Quaternion.identity); var eye = new GameObject("CurtainCam").AddComponent<Camera>(); eye.enabled = false; eye.nearClipPlane = 0.05f; eye.fieldOfView = 50f;
                foreach (var (name, rail, floor) in new[] { ("living", new Vector3(-6.07f, 2.55f, 4.495f), 0f), ("bedroom", new Vector3(-6.77f, 5.6f, 4.495f), 3.05f) })
                {
                    var pics = new Texture2D[2]; Vector3 look = new Vector3(rail.x, floor + 1.45f, rail.z); eye.transform.position = look + new Vector3(0.6f, 0.25f, -2.1f); eye.transform.LookAt(look); float was = Time.timeScale;
                    for (int k = 0; k < 2; k++)
                    {
                        if (k == 0) { C.Teleport(new Vector3(rail.x, floor + 0.03f, rail.z - 0.25f), Quaternion.identity); yield return new PlayModeRunner.WaitSeconds(0.8f); Time.timeScale = 0f; yield return null; } else yield return null; if (k == 0) Shader.SetGlobalVectorArray("_SF_Feet", new Vector4[4]);
                        var rt = RenderTexture.GetTemporary(600, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); eye.targetTexture = rt; eye.Render(); eye.targetTexture = null; var old = RenderTexture.active; RenderTexture.active = rt; pics[k] = new Texture2D(600, 700, TextureFormat.RGB24, false); pics[k].ReadPixels(new Rect(0, 0, 600, 700), 0, 0); pics[k].Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); film.Add(pics[k]);
                    }
                    Time.timeScale = was; Color32[] u = pics[0].GetPixels32(), v = pics[1].GetPixels32(); int diff = 0; for (int i = 0; i < u.Length; i++) if (Mathf.Abs(u[i].r - v[i].r) + Mathf.Abs(u[i].g - v[i].g) + Mathf.Abs(u[i].b - v[i].b) > 24) diff++;
                    log.AppendLine("curtain " + name + ": cat stands at " + C.transform.position.ToString("F2") + ", pixels moved " + diff + " of " + u.Length); Save("curtain_" + name); yield return null;
                }
                yield break;
            }
            if (Do("gaits"))
                foreach (var (name, speed, tool, style) in new[] { ("walk", 1.5f, Cats.Tool.None, "Hurry"), ("hurry", 4.3f, Cats.Tool.Roller, "Hurry"), ("stomp", 4.9f, Cats.Tool.None, "Stomp"), ("run", 5.8f, Cats.Tool.None, "Run") })
                {
                    Fresh(-4.5f, -1.45f, 90f); p.Script(true); p.body.Hold(tool); float best = 99f; var last = feet.Select(f => f.position).ToArray(); var goal = new Vector3(5.5f, 0f, -1.45f);
                    for (int i = 0; i < 78; i++)
                    {
                        p.body.MoveTo(goal, speed); p.body.Tick(Time.deltaTime); p.body.Locomotion(style); yield return null;
                        for (int k = 0; k < 2; k++) { Vector3 d = feet[k].position - last[k]; d.y = 0f; if (i > 30 && Time.deltaTime > 0f) best = Mathf.Min(best, d.magnitude / Time.deltaTime); last[k] = feet[k].position; }
                        if (i > 40 && i % 3 == 0 && film.Count < 10) Shot(side, 3.2f);
                    }
                    log.AppendLine(name + ": " + p.body.Clips.Current + " at " + p.body.Speed.ToString("0.00") + " m/s, slowest a foot gets " + best.ToString("0.00")); Save("g_" + name); p.Script(false);
                }
            if (Do("work"))
            {
                Fresh(-0.5f, 1.5f, 0f); int n = 0; for (; n < 500 && !(p.work.Working && !p.work.OnFloor); n++) yield return null;
                for (int i = 0; i < 80; i++) { yield return null; if (i % 8 == 0) Shot(back, 2.6f, 1.0f); } Save("w_wall"); log.AppendLine("wall after " + n + " frames, tool " + p.body.InHand + " zone " + (p.work.Zone != null ? p.work.Zone.zoneId : "-"));
                for (int i = 0; i < 80; i++) { yield return null; if (i % 8 == 0) Shot(side, 2.6f, 1.0f); } Save("w_wall_side");
                foreach (var z in RenovationZone.All) if (!z.IsFloor) z.DebugCompleteAll(); else z.ResetForRound(true); foreach (var z in RenovationZone.All) if (z.IsFloor && z.Clean > 0.9f) for (int i = 0; i < 20; i++) z.ApplySabotage(0.05f, PestKind.Cat);
                for (n = 0; n < 700 && !(p.work.Working && p.work.OnFloor); n++) yield return null; for (int i = 0; i < 80; i++) { yield return null; if (i % 8 == 0) Shot(q, 2.8f); } Save("w_mop"); log.AppendLine("floor after " + n + " frames, tool " + p.body.InHand);
            }
            if (Do("carry"))
                for (int k = 0; k < 2; k++)
                {
                    Fresh(-4.2f, -1.45f, 90f); typeof(PainterBrain).GetProperty("Catches").SetValue(p, k); if (SettingsManager.Instance != null) SettingsManager.Instance.catchScene = false;
                    A.Teleport(new Vector3(-3.3f, 0.02f, -1.45f), Quaternion.Euler(0f, 180f, 0f)); p.body.Hold(Cats.Tool.None); yield return null; string nm = k == 0 ? "front" : "under"; grab.Invoke(p, new object[] { A }); float worst = 0f, sum = 0f; int m = 0;
                    for (int i = 0; i < 30; i++) { yield return null; if (i % 3 == 0) Shot(side, 3f); } Save("c_" + nm + "_grab");
                    for (int i = 0; i < 200 && p.State == PainterState.Carry; i++)
                    {
                        if (i > 36) { a.Next.move = new Vector2(Mathf.Sin(i * 0.9f), Mathf.Cos(i * 0.7f)); if (i % 12 == 0) a.Next.jump = true; }
                        yield return null; float e = p.body.Life.GripError; worst = Mathf.Max(worst, e); sum += e; m++; if (i % 5 == 0 && film.Count < 14) Shot(k == 0 ? q : left, 3f);
                    }
                    Save("c_" + nm + "_carry"); log.AppendLine("carry " + nm + ": " + p.State + " clip " + p.body.Clips.Current + ", palms off the ribs mean " + (sum / Mathf.Max(1, m)).ToString("0.000") + " worst " + worst.ToString("0.000") + " over " + m + " frames");
                    for (int i = 0; i < 48; i++) { yield return null; if (i % 4 == 0) Shot(q, 2.6f); } Save("c_" + nm + "_stuff"); a.Next = default;
                }
            if (Do("chase"))
            {
                Fresh(-4.2f, -1.45f, 90f); A.Teleport(new Vector3(-2.4f, 0.02f, -1.45f), Quaternion.Euler(0f, 90f, 0f)); A.cam.Snap(); A.GuiltUntil = Time.time + 9f; for (int i = 0; i < 200 && p.State != PainterState.Chase; i++) yield return null;
                var st = p.State; string trail = st.ToString();
                for (int i = 0; i < 210; i++) { a.Next.move = new Vector2(0.25f * Mathf.Sin(i * 0.05f), i < 70 ? 0.8f : i < 110 ? 0f : 1f); yield return null; if (p.State != st) { st = p.State; trail += " " + i + ":" + st; } if (i % 9 == 0) Shot(q, 3.0f); if (film.Count == 12) Save("h_chase" + (i < 110 ? "1" : "2")); } Save("h_chase3"); log.AppendLine("chase " + trail); a.Next = default;
                // out of reach on something high: he stretches for it
                Fresh(-1.5f, -1.45f, 90f); A.Teleport(new Vector3(-0.7f, 1.05f, -1.45f), Quaternion.Euler(0f, -90f, 0f)); A.enabled = false; typeof(PainterBrain).GetProperty("Target").SetValue(p, A); typeof(PainterBrain).GetMethod("Go", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, new object[] { PainterState.ReachUp });
                for (int i = 0; i < 60; i++) { yield return null; if (i % 6 == 0) Shot(side, 3f, 1.1f); } Save("h_reach"); A.enabled = true; log.AppendLine("reach ended in " + p.State);
            }
            if (Do("close"))
            {
                Fresh(-1.5f, -1.45f, 90f); p.Script(true); p.body.Hold(Cats.Tool.None); p.body.Clips.Play("Hold", 0f, 1f, true); yield return new PlayModeRunner.WaitSeconds(0.3f);
                for (int i = 0; i < 3; i++) { p.transform.rotation = Quaternion.Euler(0f, 90f + i * 60f, 0f); yield return null; yield return null; Shot(side, 1.5f, 1.05f); } Save("z_close"); p.Script(false);
            }
            if (Do("tricks"))
            {
                foreach (var (clip, frames) in new[] { ("LookAround", 88), ("Suspicious", 48), ("Doubt", 72), ("Toss", 40), ("Miss", 52), ("DustOff", 48) }) { Fresh(0f, -1.45f, 60f); p.Script(true); p.body.Hold(Cats.Tool.None); p.body.Clips.Play(clip, 0.08f, 1f, true); for (int i = 0; i < frames; i++) { yield return null; if (i % (frames / 10) == 0 && film.Count < 10) Shot(q, 2.8f); } Save("t_" + clip.ToLower()); p.Script(false); }
            }
        }
    }
}
