using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Automation for the Cats mode: a filmed shift with bots, staged shots of single gags, and the strategy comparison.
    /// Output: Temp/Cats/*.jpg, Temp/Cats/log.txt, Docs/Playtest/Cats_Bots_Results.md
    /// </summary>
    [InitializeOnLoad]
    public static class CatsLab
    {
        const string Job = "60sOfFun.CatsLab";
        const string Dir = "Temp/Cats/";
        static readonly StringBuilder log = new StringBuilder();
        static int errors;

        static CatsLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Filmed Shift", priority = 110)] public static void Film() => Launch("film");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Staged Shots", priority = 111)] public static void Stage() => Launch("stage");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Bots (10 shifts each)", priority = 112)] public static void Bots() => Launch("bots10");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Bots (10, cats only)", priority = 112)] public static void BotsCats() { SessionState.SetBool(Job + ".noSolo", true); Launch("bots10"); }
        [MenuItem("Tools/60s of Fun/Cats/Lab - Bots (3 shifts each)", priority = 113)] public static void BotsQuick() => Launch("bots3");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Bots (5 shifts each)", priority = 113)] public static void BotsFive() => Launch("bots5");

        [MenuItem("Tools/60s of Fun/Cats/Lab - Input Flow", priority = 114)] public static void Flow() => Launch("flow");

        [MenuItem("Tools/60s of Fun/Cats/Lab - Cat Motion", priority = 115)] public static void Motion() => Launch("motion");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Finale", priority = 116)] public static void Finale() => Launch("finale");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Menu Stage", priority = 117)] public static void MenuStageCheck() => Launch("menu", SixtySecondsPrototypeBuilder.CatsMenuScenePath);

        static void Launch(string job, string scene = SixtySecondsPrototypeBuilder.CatsAtticScenePath)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Cats] stop Play Mode first"); return; }
            if (EditorSceneManager.GetActiveScene().path != scene) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(scene); }
            SessionState.SetString(Job, job);
            Directory.CreateDirectory(Dir); File.Delete(Dir + "done.txt");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            string job = SessionState.GetString(Job, "");
            if (s != PlayModeStateChange.EnteredPlayMode || job == "") return;
            SessionState.SetString(Job, "");
            log.Clear(); errors = 0;
            Application.logMessageReceived += OnLog;
            if (job != "menu") CatsRound.Instance.Headless = job != "flow";
            var run = job == "film" ? FilmRun() : job == "stage" ? StageRun() : job == "flow" ? FlowRun() : job == "motion" ? MotionRun() : job == "finale" ? FinaleRun() : job == "menu" ? MenuRun() : BotRun(int.Parse(job.Substring(4)));
            if (job == "flow") { Live(run, () => Done(job)); return; }
            if (job.StartsWith("bots")) { PlayModeRunner.RunFast(run, () => Done(job), 0.033f); return; }
            PlayModeRunner.Run(run, () => Done(job), job.StartsWith("bots") ? 0.033f : job == "motion" ? 1f / 60f : 1f / 30f);
        }

        /// <summary>Same routines at normal speed: device input is only delivered while the editor is not paused.</summary>
        static void Live(IEnumerator routine, System.Action done)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(routine); float until = 0f; int frame = -1; Playtest.Automation = true;
            void Tick()
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
                if (Time.frameCount == frame || Time.realtimeSinceStartup < until) { EditorApplication.QueuePlayerLoopUpdate(); return; }
                frame = Time.frameCount;
                var top = stack.Peek(); bool more;
                try { more = top.MoveNext(); } catch (System.Exception e) { Debug.LogException(e); more = false; }
                if (!more) { stack.Pop(); if (stack.Count == 0) { EditorApplication.update -= Tick; Playtest.Automation = false; done(); } return; }
                if (top.Current is IEnumerator n) stack.Push(n);
                else if (top.Current is PlayModeRunner.WaitSeconds w) until = Time.realtimeSinceStartup + w.s;
            }
            EditorApplication.update += Tick;
        }

        static void Done(string job)
        {
            {
                Application.logMessageReceived -= OnLog;
                File.WriteAllText(Dir + "log.txt", log.ToString());
                File.WriteAllText(Dir + "done.txt", job + " errors=" + errors);
                Time.timeScale = 1f;
                EditorApplication.ExitPlaymode();
            }
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log) return;
            if (m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 25) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(4)));
        }

        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);

        // ------------------------------------------------------------------ camera
        /// <summary>A camera that draws into a texture takes MSAA from the texture, not from the pipeline asset: pictures must ask for what the game uses.</summary>
        public static int Samples => Mathf.Max(1, UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset != null ? UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.msaaSampleCount : 1);

        public static void Shot(string file, int w = 1600, int h = 900)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, Samples); var ui = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            foreach (var c in Camera.allCameras.OrderBy(c => c.depth)) { if (!c.enabled || c.targetTexture != null) continue; c.targetTexture = rt; c.Render(); c.targetTexture = null; }
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.name == "CatsCanvas" || c.name == "StoryCanvas" || c.name == "MenuCanvas" || c.name == "PauseCanvas").ToList();
            var t = Read(rt);
            if (canvases.Count > 0)
            {
                var go = new GameObject("UiCam"); var cam = go.AddComponent<Camera>(); go.transform.position = new Vector3(0f, -500f, 0f);
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.farClipPlane = 10f; cam.targetTexture = ui;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f; } Canvas.ForceUpdateCanvases();
                cam.Render();
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
                cam.targetTexture = null; Object.DestroyImmediate(go);
                var u = Read(ui); var a = t.GetPixels(); var b = u.GetPixels();
                for (int i = 0; i < a.Length; i++) { float k = b[i].a; a[i] = new Color(b[i].r + a[i].r * (1f - k), b[i].g + a[i].g * (1f - k), b[i].b + a[i].b * (1f - k)); }
                t.SetPixels(a); t.Apply(); Object.DestroyImmediate(u);
            }
            File.WriteAllBytes(Dir + file + ".jpg", t.EncodeToJPG(88)); Object.DestroyImmediate(t);
            RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(ui);
        }

        static Texture2D Read(RenderTexture rt)
        {
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            RenderTexture.active = old; return t;
        }

        // ------------------------------------------------------------------ jobs
        static void Join(BotStyle a, BotStyle b, int seed)
        {
            var r = CatsRound.Instance; r.Join(new CatBot(r.allCats[0], a, seed)); r.Join(new CatBot(r.allCats[1], b, seed + 77)); r.Begin();
        }

        static void Trace()
        {
            CatsBus.Did += (f, c, n) => { if (f != Feat.Damage) log.AppendLine(Stamp() + f + " " + (c != null ? c.slot.ToString() : "-")); };
        }
        static string Stamp() { var m = MatchStateController.Instance; return (60f - m.TimeRemaining).ToString("00.0") + "s " + (m.GlobalProgress * 100f).ToString("00") + "% " + CatsRound.Instance.painter.State + " | "; }

        static IEnumerator FilmRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; Trace();
            yield return W(1f); Shot("f00_join");
            Join(BotStyle.Cunning, BotStyle.Cunning, 5);
            yield return null; yield return null;
            PainterState st = PainterState.Scripted; int shot = 1; float next = 2f, worstJail = 0f; var jailed = new float[2];
            while (ms.Phase == MatchPhase.Playing)
            {
                if (r.painter.State != st) { st = r.painter.State; log.AppendLine(Stamp() + "-> " + (r.painter.Target != null ? "target " + r.painter.Target.slot : "") + (r.painter.work.Zone != null ? " " + r.painter.work.Zone.zoneId : "")); }
                for (int i = 0; i < 2; i++) { if (r.cats[i].Jailed || r.cats[i].Held) { jailed[i] += Time.deltaTime; worstJail = Mathf.Max(worstJail, jailed[i]); } else jailed[i] = 0f; }
                if (60f - ms.TimeRemaining > next) { next += 4f; Shot("f" + (shot++).ToString("00") + "_play"); }
                yield return null;
            }
            log.AppendLine("END " + (r.FinalPercent * 100f).ToString("0") + "% catsWon=" + r.CatsWon + " worstCaptivity=" + worstJail.ToString("0.0") + "s catches=" + r.painter.Catches + " busy=" + r.painter.BusySeconds.ToString("0"));
            for (int i = 0; i < 4; i++) { yield return W(1.9f); Shot("f" + (shot++).ToString("00") + "_finale"); }
            float guard = 0f; while (r.Phase != CatsPhase.Results && guard < 25f) { guard += 0.033f; yield return null; }
            yield return W(0.8f); Shot("f99_results"); log.AppendLine("phase " + r.Phase);
            r.Begin(); yield return W(1f); log.AppendLine("restart " + ms.Phase + " progress " + ms.GlobalProgress.ToString("0.00"));
        }

        /// <summary>A free spot on the floor beside a point; the cat stands there facing it.</summary>
        static bool Beside(Vector3 point, float far, out Vector3 at, Vector3? prefer = null)
        {
            int block = SfLayers.WorldMask & ~(1 << SfLayers.Pest); at = point; float floor = point.y > 2.8f ? 3.05f : 0f;
            Vector3 first = prefer ?? Vector3.forward; first.y = 0f; first.Normalize();
            for (int i = 0; i < 16; i++)
            {
                Vector3 q = point + Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 22.5f, 0f) * first * far; q.y = floor;
                if (Physics.CheckCapsule(q + Vector3.up * 0.2f, q + Vector3.up * 0.3f, 0.16f, block, QueryTriggerInteraction.Ignore) || !Physics.Raycast(q + Vector3.up * 0.2f, Vector3.down, 0.4f, block, QueryTriggerInteraction.Ignore)) continue;
                at = q + Vector3.up * 0.03f; return true;
            }
            return false;
        }

        static Quaternion Facing(Vector3 from, Vector3 to) { Vector3 d = to - from; d.y = 0f; return Quaternion.LookRotation(d); }

        class Puppet : ICatInput
        {
            public CatCommands Next; public bool KeepPaw;
            public string DeviceName => "Геймпад"; public bool Connected => true; public bool HasLook => true;
            public string Key(CatAction a) => a == CatAction.Paw ? "X" : a == CatAction.Jump ? "A" : a == CatAction.Meow ? "B" : a == CatAction.Innocent ? "LT" : "Start";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; Next.look = Vector2.zero; return n; }
        }

        static IEnumerator StageRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; Trace();
            yield return W(0.5f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); yield return W(0.6f); Shot("s00_join"); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1];
            foreach (var z in RenovationZone.All) if (!z.IsFloor) z.DebugCompleteAll();
            void Put(PlayerCat c, float x, float z, float yaw) { c.Teleport(new Vector3(x, 0.02f, z), Quaternion.Euler(0f, yaw, 0f)); c.cam.Snap(); }
            void Man(float x, float z, float yaw) { foreach (var x1 in SandboxAppliance.All) x1.ResetForRound(true); if (A.Held || A.Jailed) A.ResetForRound(true); if (B.Held || B.Jailed) B.ResetForRound(true); p.ResetForRound(true); p.body.Teleport(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f)); }
            // wall run + standing scratch
            Man(6.1f, 2.2f, 0f); Put(A, -2.6f, 4.35f, 90f); Put(B, -9.6f, 2f, -90f);
            a.Next.move = Vector2.up; a.Next.pawHeld = true; b.Next.pawHeld = true;
            yield return W(0.5f); Shot("s01_scratch"); a.Next = b.Next = default; yield return W(0.2f);
            // innocent + doubt
            ms.DebugSetTimeRemaining(50f); Man(0.5f, -1.5f, -90f); Put(A, -1.6f, -1.3f, 90f); Put(B, -4.4f, -1.2f, 90f); a.Next.innocent = true; yield return W(0.8f);
            CatsBus.Hear(new Vector3(-1.4f, 0f, -1.5f), 9f, Noise.Scratch, B); yield return W(0.45f); Shot("s02_suspicious"); yield return W(1.9f); Shot("s03_doubt"); a.Next = default;
            // steal + carry
            Man(-0.5f, 3.6f, 0f); Put(A, -0.5f, 2.3f, 0f); Put(B, 1.4f, 2.3f, -90f); foreach (var z in RenovationZone.All) if (!z.IsFloor) z.ResetForRound(true); for (int i = 0; i < 700 && !RollerLoot.Instance.CanSteal(A); i++) { if (i % 12 == 0 && p.RollerExposed && Beside(p.transform.position, 0.95f, out var behind, -p.transform.forward)) A.Teleport(behind, Facing(behind, p.transform.position)); yield return null; } a.Next.pawPressed = a.Next.pawHeld = true; yield return W(0.5f); a.Next.pawHeld = false; Shot("s04_stolen");
            a.Next.move = new Vector2(0.6f, -0.6f); yield return W(0.5f); Shot("s05_loot"); a.Next = default; yield return W(0.4f); a.Next.pawPressed = true; yield return W(0.45f); Shot("s06_pass"); yield return W(0.4f);
            // chase, windup, carry
            RollerLoot.Instance.ResetForRound(true); A.GuiltUntil = B.GuiltUntil = 0f; Man(-0.5f, -1.5f, 90f); Put(A, 1.6f, -1.5f, -90f); Put(B, -4.6f, -1.3f, 90f); A.GuiltUntil = Time.time + 9f; yield return W(0.75f); Shot("s07_chase");
            for (int i = 0; i < 90 && p.State != PainterState.Windup; i++) yield return null; yield return W(0.3f); Shot("s08_windup");
            for (int i = 0; i < 120 && p.State != PainterState.Carry; i++) yield return null; yield return W(0.45f); Shot("s09_carry");
            for (int i = 0; i < 500 && !A.Jailed; i++) yield return null; yield return W(0.5f); Shot("s10_jail"); if (A.Jailed) { var q0 = SfUtil.RendererBounds(A.gameObject); log.AppendLine("bounds " + q0 + " dunk " + A.CurrentAppliance.DunkPoint + " scale " + A.transform.lossyScale + " off " + A.GetComponentInChildren<SkinnedMeshRenderer>().forceRenderingOff + A.GetComponentInChildren<SkinnedMeshRenderer>().enabled); }
            log.AppendLine("jail " + (A.CurrentAppliance != null ? A.CurrentAppliance.name : "none"));
            foreach (var ap in SandboxAppliance.All.ToArray())
            {
                if (ap is ChandelierFan) continue;
                p.ResetForRound(true); A.ResetForRound(true); B.ResetForRound(true); foreach (var x in SandboxAppliance.All) x.ResetForRound(true); ms.DebugSetTimeRemaining(45f);
                Vector3 q = ap is Doorstep ? ap.DunkPoint + ap.transform.forward * 1.1f : ap.transform.position + ap.transform.forward * 1f; q.y = ap.transform.position.y > 2f ? 3.08f : 0.03f; B.Teleport(q, Facing(q, ap.DunkPoint)); B.cam.Snap();
                ap.Accept(A, false); yield return W(0.2f); b.Next.pawHeld = true; yield return W(0.9f); Shot("s11_" + ap.name); yield return W(2.2f); log.AppendLine(ap.name + " rescued free=" + A.Free + " cat " + SfUtil.RendererBounds(A.gameObject).center); b.Next = default;
            }
            // gags
            foreach (var g in new[] { Gag.Glue, Gag.Slip, Gag.Bonk })
            {
                ms.DebugSetTimeRemaining(45f); Man(0f, -1.5f, -90f); Put(A, -2.2f, -1.2f, 90f); Put(B, 2.4f, -1.5f, -90f); yield return W(0.2f); p.BecomeVictim(g, A); yield return W(g == Gag.Glue ? 0.5f : 0.22f); Shot("s12_" + g + "_a"); yield return W(0.7f); Shot("s12_" + g + "_b"); yield return W(2.2f);
            }
            // bucket from the gallery
            var drop = CatToy.All.OfType<ToyBucket>().First(x => x.galleryDrop); Man(drop.dropTarget.x, drop.dropTarget.z, 0f); A.Teleport(new Vector3(drop.Point.x, 3.08f, drop.Point.z - 0.7f), Quaternion.identity); A.cam.Snap(); Put(B, 1.6f, 3.2f, -130f);
            yield return W(0.25f); Shot("s13_bucket_a"); p.body.Teleport(drop.dropTarget, Quaternion.identity); p.enabled = false; a.Next.pawPressed = true; for (int i = 0; i < 120 && p.CurrentGag != Gag.Bucket; i++) yield return null; p.enabled = true; yield return W(0.5f); Shot("s13_bucket_b"); log.AppendLine("bucket gag " + p.CurrentGag); yield return W(4.5f);
            // blackout, from the floor under the fuse box
            var fb = CatToy.All.OfType<ToyFuse>().First(); Man(1.5f, -1.5f, 90f); Beside(fb.Point, 0.62f, out var fuseSpot, fb.transform.forward); A.Teleport(fuseSpot, Facing(fuseSpot, fb.Point)); A.cam.Snap(); Put(B, -1f, -1.2f, 90f); yield return W(0.2f); a.Next.pawPressed = true; yield return W(1.2f); Shot("s14_blackout"); yield return W(2f); Shot("s15_fumble");
            ApartmentLightingController.Instance.EndBlackout(false);
            // out of reach: spray
            Vector3 perch = Vector3.zero, below = Vector3.zero; int solid = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            for (float x = 3.5f; x < 9f && perch == Vector3.zero; x += 0.25f)
                for (float z = 0f; z < 4.6f && perch == Vector3.zero; z += 0.25f)
                    if (Physics.Raycast(new Vector3(x, 1.9f, z), Vector3.down, out var top, 1.2f, solid, QueryTriggerInteraction.Ignore) && top.point.y > 0.8f && top.point.y < 1.3f && top.normal.y > 0.95f && !Physics.CheckCapsule(top.point + Vector3.up * 0.2f, top.point + Vector3.up * 0.35f, 0.17f, solid, QueryTriggerInteraction.Ignore) && Beside(new Vector3(x, 0f, z), 0.9f, out below)) perch = top.point;
            log.AppendLine("perch " + perch + ", painter at " + below); Man(below.x, below.z, 0f); A.Teleport(perch + Vector3.up * 0.03f, Facing(perch, below)); A.cam.Snap(); Put(B, 2f, -1.5f, 90f); yield return W(0.3f); CatsBus.Hear(A.transform.position, 9f, Noise.Knock, A);
            for (int i = 0; i < 160; i++) { if (p.State == PainterState.ReachUp || p.State == PainterState.Spray) break; yield return null; } yield return W(0.4f); Shot("s16_height"); yield return W(0.35f); Shot("s16_height2"); yield return W(0.6f); log.AppendLine("height state " + p.State);
            r.Pranks.On(r.Pranks.items[0].feat, 99f); yield return W(0.5f); Shot("s17_prank");
            ms.DebugSetTimeRemaining(12f); yield return W(0.4f); Shot("s18_rush");
        }

        /// <summary>The last seconds of a shift and both endings of the cats.</summary>
        static IEnumerator FinaleRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; yield return W(0.4f);
            foreach (bool win in new[] { true, false })
            {
                r.inputs.Clear(); Join(BotStyle.Tear, BotStyle.Tear, 3); yield return null; yield return null;
                foreach (var z in RenovationZone.All) if (!win) z.DebugCompleteAll();
                ms.DebugSetTimeRemaining(0.6f); float guard = 0f; int shot = 0;
                while (r.Phase != CatsPhase.Results && guard < 25f) { guard += 0.033f; if ((int)(guard / 2f) >= shot) Shot("e_" + (win ? "win" : "lose") + shot++); yield return null; }
                log.AppendLine("finale: cats won " + r.CatsWon + ", phase " + r.Phase + ", cats play " + r.cats[0].Clips.Current + " / " + r.cats[1].Clips.Current);
            }
        }

        /// <summary>The menu stage for a while, with one meow.</summary>
        static IEnumerator MenuRun()
        {
            var stage = Object.FindAnyObjectByType<SixtyFun.Cats.Menu.MenuStage>(); var seen = new HashSet<string>(); var cats = Object.FindObjectsByType<SixtyFun.Cats.Menu.MenuActor>(FindObjectsSortMode.None);
            for (int i = 0; i < 1500; i++) { foreach (var c in cats) if (seen.Add(c.name + ":" + c.Clips.Current)) log.AppendLine("menu " + c.name + " " + c.Clips.Current); if (i == 1100) stage.Meow(); if (i % 250 == 100) Shot("n_" + i, 800, 450); yield return null; }
        }

        // ------------------------------------------------------------------ cat motion
        /// <summary>Film strips of one cat, how much planted paws slide in the game, and the painter timings that depend on clip length.</summary>
        static IEnumerator MotionRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; AudioListener.volume = 0f;
            yield return W(0.4f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1]; p.Script(true); p.body.Teleport(new Vector3(6.1f, 0f, 2.2f), Quaternion.identity);
            B.Teleport(new Vector3(6.8f, 0.02f, 3f), Quaternion.identity);
            var cam = new GameObject("StripCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 26f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 6f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.85f, 0.84f, 0.8f);
            var paws = new[] { "PawB.L", "PawF.L", "PawB.R", "PawF.R" }.Select(n => SfUtil.FindDeep(A.transform, n)).ToArray();

            void Put(float x, float z, float yaw) { A.Teleport(new Vector3(x, 0.02f, z), Quaternion.Euler(0f, yaw, 0f)); A.cam.Snap(); }
            Texture2D Frame(Vector3 dir, bool world)
            {
                const int w = 300, h = 250; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
                cam.cullingMask = world ? ~0 : 1 << SfLayers.Pest; Vector3 at = A.transform.position + Vector3.up * 0.26f;
                cam.transform.position = at + A.transform.TransformDirection(dir.normalized) * 2.3f; cam.transform.LookAt(at);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; var t = Read(rt); RenderTexture.ReleaseTemporary(rt); return t;
            }
            void Save(string file, List<Texture2D> fs)
            {
                if (fs.Count == 0) return; int w = fs[0].width, h = fs[0].height; var t = new Texture2D(w * fs.Count, h, TextureFormat.RGB24, false);
                for (int i = 0; i < fs.Count; i++) { t.SetPixels(i * w, 0, w, h, fs[i].GetPixels()); Object.DestroyImmediate(fs[i]); }
                File.WriteAllBytes(Dir + file + ".jpg", t.EncodeToJPG(90)); Object.DestroyImmediate(t); fs.Clear();
            }
            var film = new List<Texture2D>(); var side = new Vector3(-1f, 0.12f, 0.05f); var back = new Vector3(-0.35f, 0.45f, -1f);
            IEnumerator Film(string name, int frames, int every, Vector3 dir, bool world = false)
            {
                for (int i = 0; i < frames; i++) { yield return null; if (i % every == 0) film.Add(Frame(dir, world)); }
                Save(name, film);
            }
            string only = SessionState.GetString(Job + ".only", ""); SessionState.EraseString(Job + ".only"); bool Do(string part) => only == "" || only.Contains(part);
            // ---- gaits: the slowest a paw gets while down, against the speed of the cat
            foreach (var (name, stick) in new[] { ("walk", 0.09f), ("trot", 0.3f), ("gallop", 1f) })
            {
                if (!Do("gaits")) break;
                ms.DebugSetTimeRemaining(55f); Put(-4f, -1.4f, 90f); a.Next.move = new Vector2(0f, stick); yield return W(0.25f);
                var last = paws.Select(x => x.position).ToArray(); var slide = new List<float>(); var low = new float[4]; var best = Enumerable.Repeat(99f, 4).ToArray(); int n = name == "gallop" ? 40 : 60; Vector3 from = A.transform.position;
                for (int i = 0; i < n; i++)
                {
                    yield return null;
                    for (int k = 0; k < 4; k++) { Vector3 d = paws[k].position - last[k]; d.y = 0f; if (Time.deltaTime > 0.001f) best[k] = Mathf.Min(best[k], d.magnitude / Time.deltaTime); last[k] = paws[k].position; }
                    if (i % 3 == 0 && film.Count < 8) film.Add(Frame(side, false));
                }
                float v = A.Velocity.magnitude; log.AppendLine(name + ": " + A.Clips.Current + " at " + v.ToString("0.00") + " m/s, moved " + Vector3.Distance(from, A.transform.position).ToString("0.00") + ", planted paw speed " + string.Join(" ", best.Select(x => x.ToString("0.00"))));
                Save("m_" + name, film); a.Next = default; yield return W(0.3f);
            }
            // ---- turning on the spot of a run, jumping, landing on the run, standing jump, stopping, idle
            if (Do("turn")) {
            Put(-9f, 2f, 90f); a.Next.move = Vector2.up; yield return W(0.2f); a.Next.move = new Vector2(1f, 0.05f);
            var headT = SfUtil.FindDeep(A.transform, "Head"); var tipT = SfUtil.FindDeep(A.transform, "Tail8");
            for (int i = 0; i < 24; i++)
            {
                float yaw0 = A.transform.eulerAngles.y; yield return null;
                if (i % 3 == 0) { film.Add(Frame(new Vector3(0f, 1f, -0.35f), false)); log.AppendLine("turn " + (Mathf.DeltaAngle(yaw0, A.transform.eulerAngles.y) * 60f).ToString("0") + " deg/s: head x " + A.transform.InverseTransformPoint(headT.position).x.ToString("0.000") + " facing " + Mathf.DeltaAngle(0f, (Quaternion.Inverse(A.transform.rotation) * headT.rotation).eulerAngles.y).ToString("0") + ", tail tip x " + A.transform.InverseTransformPoint(tipT.position).x.ToString("0.000")); }
            }
            Save("m_turn", film);
            a.Next = default; yield return W(0.3f); }
            if (Do("jump")) {
            Put(-4f, -1.4f, 90f); a.Next.move = Vector2.up; yield return W(0.3f); a.Next.jump = true; float y0 = A.transform.position.y; float top = 0f, air = 0f; bool left = false;
            for (int i = 0; i < 60; i++) { yield return null; if (i == 0) log.AppendLine("jump: airborne on the first frame " + !A.Grounded + ", rose " + (A.transform.position.y - y0).ToString("0.000")); top = Mathf.Max(top, A.transform.position.y - y0); if (!A.Grounded) { left = true; air += Time.deltaTime; } if (i % 5 == 0) film.Add(Frame(side, false)); if (left && A.Grounded && film.Count > 10) break; }
            log.AppendLine("running jump: height " + top.ToString("0.00") + " air " + air.ToString("0.00") + "s, speed after " + A.Velocity.magnitude.ToString("0.0") + " " + A.Clips.Current); Save("m_jump_run", film);
            a.Next = default; yield return W(0.4f); a.Next.jump = true; yield return Film("m_jump_stand", 66, 6, side);
            yield return Film("m_idle", 60, 10, back);
            a.Next.move = Vector2.up; yield return W(0.12f); a.Next.pawHeld = true; yield return W(0.1f); a.Next = default; yield return W(0.2f);
            }
            // ---- every mechanic: a strip, seconds from the button to the event, and how close the paw got to the real point
            if (new[] { "toys", "voice", "claws", "loot", "trouble" }.Any(Do)) {
            ms.DebugSetTimeRemaining(55f); var L = SfUtil.FindDeep(A.transform, "PawF.L"); var R = SfUtil.FindDeep(A.transform, "PawF.R");
            IEnumerator Strip(string name, int n, int every, Vector3 dir, System.Func<bool> done = null, Vector3? point = null)
            {
                film.Clear(); float t0 = Time.time, at = -1f, gap = 9f; string clip = "";
                for (int i = 0; i < n; i++)
                {
                    yield return null;
                    if (point.HasValue && Time.time - t0 < 0.25f) gap = Mathf.Min(gap, Mathf.Min(Vector3.Distance(L.position, point.Value), Vector3.Distance(R.position, point.Value)));
                    if (i == 2) clip = A.Clips.Current;
                    if (at < 0f && done != null && done()) at = Time.time - t0;
                    if (i % every == 0) film.Add(Frame(dir, false));
                }
                Save("a_" + name, film); log.AppendLine("act " + name + ": " + clip + (done != null ? ", event after " + at.ToString("0.000") + " s" : "") + (point.HasValue ? ", paw within " + gap.ToString("0.000") + " m of height " + (point.Value.y - A.transform.position.y).ToString("0.00") : ""));
            }
            var q3 = new Vector3(-1f, 0.35f, -0.55f);
            if (Do("toys")) {
                // one of each kind, tapped; and once with the button kept down
                foreach (var (toy, hold) in CatToy.All.Where(x => !(x is ToyVent v0 && v0.exit == null) && !(x is ToyBucket b0 && b0.galleryDrop)).GroupBy(x => x.GetType()).Select(g => (g.First(), false)).Concat(CatToy.All.Where(x => x is ToyVent v1 && v1.exit != null).Select(x => (x, true))).ToArray())
                {
                    A.ResetForRound(true); toy.ResetForRound(true); yield return null;
                    Vector3 pt = toy.Point, dir = toy is ToyFuse || toy is ToyDoor || toy is ToyVent ? toy.transform.forward : toy is ToyFrontDoor f0 ? f0.GetComponent<SwingingFrontDoor>().insidePoint.position - pt : new Vector3(0.6f, 0f, -0.8f); dir.y = 0f; dir.Normalize();
                    if (!Beside(pt, 0.62f, out var from, dir)) { log.AppendLine("no room beside " + toy.name); continue; }
                    A.Teleport(from, Facing(from, pt)); A.cam.Snap(); yield return W(0.4f);
                    if (A.Paw.Toy != toy) { log.AppendLine("act " + toy.name + ": not offered, but " + A.Paw.Current + " " + A.Paw.Toy); continue; }
                    a.Next.pawPressed = true; a.Next.pawHeld = hold;
                    yield return Strip(toy.name + (hold ? "_held" : ""), toy is ToyVent ? 80 : 44, 4, q3, () => !toy.CanUse(A), pt);
                    a.Next = default; yield return W(toy is ToyVent ? 1.2f : 0.3f);
                    if (ApartmentLightingController.Instance != null) ApartmentLightingController.Instance.EndBlackout(false);
                }
                A.ResetForRound(true); var high = CatToy.All.OfType<ToyBucket>().First(x => x.galleryDrop); high.ResetForRound(true); p.body.Teleport(high.dropTarget, Quaternion.identity);
                A.Teleport(new Vector3(high.Point.x, 3.08f, high.Point.z - 0.62f), Quaternion.identity); yield return W(0.4f); log.AppendLine("ledge offer " + A.Paw.Toy); a.Next.pawPressed = true; yield return Strip("ledge", 44, 4, q3, () => !high.CanUse(A), high.Point); a.Next = default;
                p.body.Teleport(new Vector3(6.1f, 0f, 2.2f), Quaternion.identity); yield return W(0.3f);
            }
            if (Do("voice")) { A.ResetForRound(true);
            // the end of the action over running legs; a meow on the run; shaking on the run
            Put(-4f, -1.4f, 90f); yield return W(0.2f); var glue = CatToy.All.First(x => x is ToyGlue); glue.ResetForRound(true);
            a.Next.move = new Vector2(0f, 1f); yield return W(0.4f); a.Next.meow = true; yield return Strip("meow_run", 30, 3, side); a.Next = default; yield return W(1.6f);
            a.Next.meow = true; yield return Strip("meow_stand", 44, 4, side);
            Put(-4f, -1.4f, 90f); A.Zoom(); a.Next.move = new Vector2(0f, 1f); yield return W(0.4f); yield return Strip("zoomies", 16, 2, side); a.Next.move = new Vector2(1f, 0f); yield return Strip("drift", 16, 2, new Vector3(-0.2f, 1f, -0.6f)); a.Next = default; yield return W(0.3f);
            // swat and run: the front half finishes the swipe over the legs
            A.ResetForRound(true); Beside(glue.Point, 0.6f, out var gs, new Vector3(0.6f, 0f, 0.8f)); A.Teleport(gs, Facing(gs, glue.Point)); yield return W(0.3f); a.Next.pawPressed = true; a.Next.move = new Vector2(1f, 0f); yield return Strip("swipe_and_run", 40, 4, side); a.Next = default; }
            // claws
            if (Do("claws")) {
            ms.DebugSetTimeRemaining(50f);
            foreach (var z in RenovationZone.All) z.DebugCompleteAll();
            Put(-1f, 4.35f, 0f); yield return W(0.2f); a.Next.pawHeld = true; yield return W(0.3f); log.AppendLine("claw offer " + A.Paw.Current + " normal " + A.Paw.WallNormal); yield return Strip("wall_stand", 48, 4, new Vector3(-1f, 0.15f, -0.25f));
            a.Next = default; yield return W(0.2f);
            // a wall with 2.4 m of free floor along it, once on each side of the cat
            int block = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            foreach (bool onRight in new[] { true, false })
            {
                bool found = false;
                foreach (var z in RenovationZone.All)
                {
                    if (z.IsFloor || found) continue;
                    Vector3 go = Vector3.Cross(Vector3.up, z.Normal) * (onRight ? 1f : -1f), at = z.WorldBounds.center + z.Normal * 0.32f; at.y = 0.05f;
                    for (float s0 = -2.5f; s0 < 0.2f && !found; s0 += 0.4f)
                    {
                        Vector3 from = at + go * s0;
                        if (Physics.CheckCapsule(from + Vector3.up * 0.2f, from + Vector3.up * 0.3f, 0.16f, block, QueryTriggerInteraction.Ignore) || Physics.CapsuleCast(from + Vector3.up * 0.2f, from + Vector3.up * 0.3f, 0.16f, go, 2.4f, block, QueryTriggerInteraction.Ignore)) continue;
                        if (z.DistanceTo(from + go * 1.2f + Vector3.up * 0.28f) > 0.4f) continue;
                        found = true; A.Teleport(from, Quaternion.LookRotation(go)); A.cam.Snap(); yield return null;
                        a.Next.move = Vector2.up; yield return W(0.12f); a.Next.pawHeld = true; yield return W(0.1f);
                        var near = SfUtil.FindDeep(A.transform, onRight ? "PawF.R" : "PawF.L"); float best = 9f, worst = -9f; string clip = "";
                        for (int i = 0; i < 14; i++) { yield return null; if (A.Paw.Scratching && A.Clips.Current.StartsWith("ScratchRun")) { clip = A.Clips.Current; float gap = Vector3.Dot(near.position - z.GetComponent<Collider>().ClosestPoint(near.position), z.Normal); best = Mathf.Min(best, gap); worst = Mathf.Max(worst, gap); } if (i % 2 == 0) film.Add(Frame(new Vector3(-0.1f, 0.5f, -1f), true)); }
                        log.AppendLine("wall run, wall on the " + (onRight ? "right" : "left") + ": " + clip + " at " + A.Velocity.magnitude.ToString("0.0") + " m/s, paw to wall " + best.ToString("0.000") + ".." + worst.ToString("0.000") + " m"); Save("a_wall_run_" + (onRight ? "right" : "left"), film); a.Next = default; yield return W(0.3f);
                    }
                }
                if (!found) log.AppendLine("no free wall");
            }
            var fz = RenovationZone.All.First(z => z.IsFloor); Vector3 fc = fz.WorldBounds.center; log.AppendLine("floor zone " + fz.zoneId + " at " + fc);
            A.Teleport(new Vector3(fc.x, fz.WorldBounds.max.y + 0.03f, fc.z), Quaternion.identity); yield return W(0.3f); a.Next.pawHeld = true; yield return W(0.2f); yield return Strip("floor", 16, 2, side); a.Next = default; yield return W(0.2f);
            // a toy standing on a floor that can be clawed: does a held button still hit it?
            foreach (var toy in CatToy.All.ToArray())
            {
                if (!(toy is ToyBucket || toy is ToyVent || toy is ToyGlue) || (toy is ToyVent v2 && v2.exit == null) || (toy is ToyBucket b2 && b2.galleryDrop)) continue; foreach (var z in RenovationZone.All) z.DebugCompleteAll(); A.ResetForRound(true); toy.ResetForRound(true);
                if (!Beside(toy.Point, 0.6f, out var spot, toy is ToyVent ? toy.transform.forward : new Vector3(0.6f, 0f, 0.8f))) { log.AppendLine("no room beside " + toy.name); continue; } A.Teleport(spot, Facing(spot, toy.Point)); yield return W(0.3f); if (A.Paw.Toy != toy) continue;
                foreach (int frames in toy is ToyVent ? new[] { 6 } : new[] { 30 }) { toy.ResetForRound(true); A.Teleport(spot, Facing(spot, toy.Point)); yield return W(0.3f); if (A.Paw.Toy != toy) { log.AppendLine(toy.name + " not ready"); continue; } a.Next.pawPressed = a.Next.pawHeld = true; bool clawed = false; for (int i = 0; i < frames; i++) { yield return null; clawed |= A.Paw.Scratching; } a.Next.pawHeld = false; yield return W(0.3f); log.AppendLine((clawed ? "[clawed after] " : "") + "button down " + frames + " frames on " + toy.name + ": hit " + !toy.CanUse(A) + ", clip " + A.Clips.Current); yield return W(1.3f); }
            } }
            // roller: thrown by one, caught by the other
            if (Do("loot")) { foreach (var z in RenovationZone.All) if (!z.IsFloor) z.DebugCompleteAll();
            A.ResetForRound(true); B.ResetForRound(true); p.Script(false); p.ResetForRound(true); p.body.Teleport(new Vector3(-0.5f, 0f, 3.6f), Quaternion.identity); Put(-0.5f, 2.3f, 0f); B.Teleport(new Vector3(1.6f, 0.02f, 1.8f), Quaternion.Euler(0f, -90f, 0f)); yield return W(0.3f);
            foreach (var z in RenovationZone.All) if (!z.IsFloor) z.ResetForRound(true);
            for (int i = 0; i < 700 && !RollerLoot.Instance.CanSteal(A); i++) { if (i % 12 == 0 && p.RollerExposed && Beside(p.transform.position, 0.95f, out var behind, -p.transform.forward)) A.Teleport(behind, Facing(behind, p.transform.position)); yield return null; } if (!RollerLoot.Instance.CanSteal(A)) log.AppendLine("no steal: painter " + p.State + " at " + p.transform.position + " cat " + A.transform.position); B.Teleport(A.transform.position - A.transform.forward * 1.6f, A.transform.rotation);
            log.AppendLine("roller offer " + A.Paw.Current); a.Next.pawPressed = true; yield return Strip("steal", 40, 4, side, () => A.Paw.Loot != null); p.Script(true);
            a.Next.move = new Vector2(0f, -0.5f); yield return Strip("carry", 32, 4, q3); a.Next = default; if (Beside(A.transform.position, 2.2f, out var mate, A.transform.forward)) B.Teleport(mate, Facing(mate, A.transform.position)); yield return W(0.3f); a.Next.pawPressed = true; yield return Strip("throw", 28, 3, side, () => A.Paw.Loot == null);
            log.AppendLine("caught by friend " + (B.Paw.Loot != null)); if (B.Paw.Loot != null) { b.Next.pawPressed = true; for (int i = 0; i < 60 && A.Paw.Loot == null; i++) yield return null; yield return Strip("catch", 32, 3, side); }
            RollerLoot.Instance.ResetForRound(true); }
            // hands, drum, flight, friend
            if (Do("trouble")) { p.Script(true);
            A.ResetForRound(true); B.ResetForRound(true); ms.DebugSetTimeRemaining(50f); p.body.Teleport(new Vector3(-1f, 0f, -1.5f), Quaternion.identity);
            Put(-3f, -1.5f, 90f); A.Soak(A.transform.position + A.transform.forward); yield return Strip("soaked", 80, 7, side);
            Put(-1f, -1f, 90f); A.Seize(p.body.transform); yield return Strip("held", 110, 10, q3); A.Fly(new Vector3(-2f, 0.6f, -1.5f), new Vector3(-2f, 3f, 0f)); yield return W(1f);
            var wash = SandboxAppliance.All.First(x => x is WashingMachine); wash.Accept(A, false); yield return Strip("drum", 36, 4, side); wash.Accept(A, false); A.ResetForRound(true); wash.ResetForRound(true);
            wash.Accept(B, false); wash.KeepFor(9f); Vector3 stand = wash.transform.position + wash.transform.forward * 0.95f; A.Teleport(new Vector3(stand.x, 0.03f, stand.z), Quaternion.LookRotation(-wash.transform.forward)); yield return W(0.3f);
            a.Next.pawHeld = true; yield return Strip("rescue", 110, 10, side, () => wash.Occupant == null); a.Next = default; }
            }
            // ---- alive: innocent acts with and without the stare, habits, how fast a button ends them
            if (Do("life")) { p.Script(true);
            for (int who = 0; who < 2; who++)
            {
                var c = r.cats[who]; var pup = who == 0 ? a : b; var seen = new List<string>(); ms.DebugSetTimeRemaining(55f);
                Texture2D Shot() { var keep = A; A = c; var t = Frame(new Vector3(-0.7f, 0.3f, 1f), false); A = keep; return t; }
                p.body.Teleport(new Vector3(6.1f, 0f, 2.2f), Quaternion.identity); c.ResetForRound(true); c.Teleport(new Vector3(-3f, 0.02f, -1.5f), Quaternion.Euler(0f, 90f, 0f)); yield return W(0.3f);
                for (int n = 0; n < 5; n++) { pup.Next.innocent = true; yield return W(1.3f); seen.Add(c.Clips.Current); film.Add(Shot()); pup.Next = default; yield return W(0.15f); }
                p.body.Teleport(new Vector3(-0.6f, 0f, -1.5f), Quaternion.Euler(0f, -90f, 0f)); pup.Next.innocent = true;
                for (int i = 0; i < 54; i++) { yield return W(0.1f); p.senses.seen01[who] = 1f; if (i % 18 == 17) { film.Add(Shot()); seen.Add("stare " + c.Life.Stare01.ToString("0.0") + " " + c.Clips.Current); } }
                pup.Next = default; Save("l_innocent" + who, film); log.AppendLine("innocent " + c.name + ": " + string.Join(", ", seen)); seen.Clear();
                p.body.Teleport(new Vector3(6.1f, 0f, 2.2f), Quaternion.identity); ms.DebugSetTimeRemaining(55f); string last = "";
                for (int i = 0; i < 140; i++) { yield return W(0.25f); if (c.Clips.Current != last) { last = c.Clips.Current; seen.Add(last); } if (i % 12 == 11) film.Add(Shot()); }
                Save("l_idle" + who, film); log.AppendLine("habits " + c.name + ": " + string.Join(", ", seen));
                for (int i = 0; i < 60 && c.Clips.Current == "Idle"; i++) yield return W(0.25f);
                last = c.Clips.Current; float t0 = Time.time; pup.Next.move = Vector2.up; int f = 0; while (c.Clips.Current == last && f < 60) { f++; yield return null; } log.AppendLine("button during " + last + ": " + c.Clips.Current + " after " + f + " frames"); yield return W(0.2f); pup.Next = default; yield return W(0.4f);
            } }
            if (!Do("painter")) yield break;
            // ---- painter: durations that gameplay hangs on
            ms.DebugSetTimeRemaining(50f); p.Script(false); p.ResetForRound(true); p.body.Teleport(new Vector3(-1f, 0f, -1.5f), Quaternion.Euler(0f, 90f, 0f));
            var spent = new Dictionary<PainterState, float>(); PainterState st = p.State; float since = Time.time; bool dodge = true; Put(0.9f, -1.5f, 90f); A.GuiltUntil = Time.time + 20f;
            for (int i = 0; i < 900 && !spent.ContainsKey(PainterState.Stuff); i++)
            {
                yield return null; A.GuiltUntil = Time.time + 5f;
                if (p.State == st) continue;
                spent[st] = Time.time - since; log.AppendLine("painter " + st + " lasted " + spent[st].ToString("0.000")); st = p.State; since = Time.time;
                if (st == PainterState.Windup && dodge) { dodge = false; Vector3 q = p.transform.position + p.transform.forward * -2.2f; Put(q.x, q.z, 0f); }
            }
        }

        /// <summary>The real input path: devices join, pause, unplug, finish, restart.</summary>
        static IEnumerator FlowRun()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance;
            var set = InputSystem.settings; var oldBg = set.backgroundBehavior; var oldEd = set.editorInputBehaviorInPlayMode;
            set.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; set.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var kb = InputSystem.AddDevice<Keyboard>("TestKeyboard"); var ms2 = InputSystem.AddDevice<Mouse>("TestMouse"); var pad = InputSystem.AddDevice<Gamepad>("TestPad");
            void Check(string n, bool ok) { log.AppendLine((ok ? "ok   " : "FAIL ") + n); if (!ok) errors++; }
            IEnumerator Keys(params Key[] k) { kb.MakeCurrent(); InputSystem.QueueStateEvent(kb, new KeyboardState(k)); yield return null; yield return null; }
            IEnumerator Pad(GamepadState s) { InputSystem.QueueStateEvent(pad, s); yield return null; yield return null; }
            yield return W(0.5f); ms2.MakeCurrent();
            yield return Keys(Key.Space); yield return Keys(); Check("keyboard joins as player 1", r.inputs.Count == 1);
            yield return Pad(new GamepadState(GamepadButton.South)); yield return Pad(new GamepadState()); Check("gamepad joins as player 2", r.inputs.Count == 2 && r.inputs[1] is GamepadInput);
            yield return W(1f); Shot("w0_join"); yield return Keys(Key.Space); yield return Keys(); Check("countdown", r.Phase == CatsPhase.Countdown);
            yield return W(2f); Shot("w1_count");
            for (int i = 0; i < 400 && r.Phase != CatsPhase.Playing; i++) yield return null; Check("playing", r.Phase == CatsPhase.Playing && ms.IsPlaying);
            Vector3 a0 = r.cats[0].transform.position, b0 = r.cats[1].transform.position;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W)); InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) }); yield return W(0.6f);
            float da = Vector3.Distance(a0, r.cats[0].transform.position), db = Vector3.Distance(b0, r.cats[1].transform.position);
            log.AppendLine("moved " + da.ToString("0.00") + " / " + db.ToString("0.00")); Check("both cats run", da > 0.6f && db > 0.6f);
            yield return Keys(); yield return Pad(new GamepadState());
            float y = r.cats[0].transform.position.y; yield return Keys(Key.Space); yield return Keys(); yield return W(0.25f); Check("jump", r.cats[0].transform.position.y > y + 0.3f);
            float t0 = ms.TimeRemaining; yield return Keys(Key.Escape); yield return Keys(); Check("pause", r.Paused); yield return W(0.5f); Shot("w2_pause"); Check("clock stands", Mathf.Abs(ms.TimeRemaining - t0) < 0.2f);
            yield return Keys(Key.Escape); yield return Keys(); Check("resume", !r.Paused);
            InputSystem.RemoveDevice(pad); yield return null; yield return null; yield return null; Check("unplugged gamepad pauses", r.Paused && r.PauseReason != null);
            InputSystem.AddDevice(pad); yield return null; yield return Keys(Key.Space); yield return Keys(); Check("plugged back, resume", !r.Paused);
            ms.DebugSetTimeRemaining(0.3f); for (int i = 0; i < 1500 && r.Phase != CatsPhase.Results; i++) yield return null; Check("finale to results", r.Phase == CatsPhase.Results);
            yield return W(1.6f); Shot("w3_results"); yield return Pad(new GamepadState(GamepadButton.South)); yield return Pad(new GamepadState());
            for (int i = 0; i < 400 && r.Phase != CatsPhase.Playing; i++) yield return null; Check("another shift", r.Phase == CatsPhase.Playing && r.Shift == 2 && ms.TimeRemaining > 58f && r.cats[0].Free && r.cats[1].Free);
            set.backgroundBehavior = oldBg; set.editorInputBehaviorInPlayMode = oldEd;
            InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(ms2); InputSystem.RemoveDevice(pad);
        }

        class Row { public string name; public List<float> pct = new List<float>(); public int wins, caught, rescued, gags; public float busy, jail, dmg; }

        static int homes;
        static IEnumerator BotRun(int n)
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var rows = new List<Row>(); AudioListener.volume = 0f;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.cullingMask = 0;
            yield return W(0.5f); int vs = QualitySettings.vSyncCount, cap = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var eyes = r.cameras.Select(q => q.GetComponent<Camera>()).ToArray(); CatPaw.OneButton = false; var none = new RenderTexture(16, 16, 16); foreach (var e in eyes) e.targetTexture = none;
            bool micro = CatsConfig.I.micro; if (SessionState.GetBool(Job + ".noMicro", false)) CatsConfig.I.micro = false;                  // the same shifts without stage 8; put back below
            foreach (var (name, a, b) in new[] { ("Маляр один", BotStyle.Idle, BotStyle.Idle), ("Оба только дерут", BotStyle.Tear, BotStyle.Tear), ("Дерут и убегают", BotStyle.TearAndRun, BotStyle.TearAndRun), ("Только когти и C", BotStyle.ClawsAndEyes, BotStyle.ClawsAndEyes), ("Хитрая пара", BotStyle.Cunning, BotStyle.Cunning) }.Where(x => { string only = SessionState.GetString(Job + ".only", ""); return only == "" || only.Contains(x.Item1); }))
            {
                if (a == BotStyle.Idle && SessionState.GetBool(Job + ".noSolo", false)) { SessionState.SetBool(Job + ".noSolo", false); continue; }
                if (n < 5 && (a == BotStyle.Idle || a == BotStyle.TearAndRun)) continue;      // quick look: the two that matter
                var row = new Row { name = name }; rows.Add(row); int tricks = 0, broke = 0;
                for (int k = 0; k < n; k++)
                {
                    CatsHouse.TestDay = SessionState.GetInt(Job + ".day", -1); r.inputs.Clear(); Random.InitState(1000 + k * 13); Join(a, b, 100 + k * 7); if (k == 0) homes = 0;
                    if (a == BotStyle.Idle) { yield return null; yield return null; foreach (var c in r.cats) c.Teleport(new Vector3(-1.6f - c.slot, 0.02f, -3.2f), Quaternion.identity); }
                    yield return null; yield return null;
                    while (ms.Phase == MatchPhase.Playing) yield return W(0.4f); if (Mischief.On) { foreach (Trick t in System.Enum.GetValues(typeof(Trick))) tricks += Mischief.Instance.Seen(t); if (Mischief.Instance.Broke || r.painter.Spent[(int)PainterState.Breakdown] > 0f) broke++; }
                    if (CatsHouse.On && CatsHouse.Instance.Home) homes++; row.dmg += r.tally[0].damage + r.tally[1].damage; row.jail += r.tally[0].jail + r.tally[1].jail;
                    log.AppendLine("  " + (r.FinalPercent * 100f).ToString("0") + "%: walk " + r.painter.WalkSeconds.ToString("0.0") + " " + string.Join(" ", r.painter.Spent.Select((v, q) => ((PainterState)q, v)).Where(x => x.v > 0.8f).OrderByDescending(x => x.v).Select(x => x.Item1 + " " + x.v.ToString("0.0"))));
                    row.pct.Add(r.FinalPercent * 100f); if (MicroPranks.On) log.AppendLine("    teases " + string.Join(" ", MicroPranks.Instance.Count.Select((v, q) => ((Micro)q, v)).Where(x => x.v > 0).Select(x => x.Item1 + " " + x.v)) + ", rope burst " + MicroPranks.Instance.Bursts + ", seconds " + string.Join(" ", r.painter.TeaseSpent.Select((v, q) => ((Micro)q, v)).Where(x => x.v > 0f).Select(x => x.Item1 + " " + x.v.ToString("0.0")))); if (r.CatsWon) row.wins++; row.busy += r.painter.BusySeconds; row.caught += r.painter.Catches; row.rescued += r.tally[0].rescued + r.tally[1].rescued; row.gags += r.tally[0].gags + r.tally[1].gags;
                }
                log.AppendLine(name + ": " + string.Join(" ", row.pct.Select(x => x.ToString("0"))) + " wins " + row.wins + "/" + n + " damage " + (row.dmg / n).ToString("0") + " busy " + (row.busy / n).ToString("0") + " caught " + (row.caught / (float)n).ToString("0.0") + " gags " + (row.gags / (float)n).ToString("0.0") + " tricks " + (tricks / (float)n).ToString("0.0") + " breakdowns " + broke + "/" + n + " stolen " + homes + "/" + n);
                File.WriteAllText(Dir + "log.txt", log.ToString());
            }
            CatsConfig.I.micro = micro; QualitySettings.vSyncCount = vs; Application.targetFrameRate = cap; foreach (var e in eyes) e.targetTexture = null; none.Release();
            var sb = new StringBuilder("# Боты-коты\n\n" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " · " + n + " смен на стратегию. Боты сравнивают стратегии, а не измеряют веселье.\n\n| Стратегия | Победы котов | Медиана ремонта | Мин–макс | Поимок за смену | Плен, с на кота | Спасений | Розыгрышей маляра | Маляр не работал, с |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
            foreach (var w in rows) { var s = w.pct.OrderBy(x => x).ToList(); sb.AppendLine("| " + w.name + " | " + w.wins + " из " + n + " | " + s[s.Count / 2].ToString("0") + "% | " + s[0].ToString("0") + "–" + s[s.Count - 1].ToString("0") + "% | " + (w.caught / (float)n).ToString("0.0") + " | " + (w.jail / n / 2f).ToString("0.0") + " | " + (w.rescued / (float)n).ToString("0.0") + " | " + (w.gags / (float)n).ToString("0.0") + " | " + (w.busy / n).ToString("0") + " |"); }
            Directory.CreateDirectory("Docs/Playtest"); File.WriteAllText("Docs/Playtest/Cats_Bots_Results.md", sb.ToString());
        }
    }
}
