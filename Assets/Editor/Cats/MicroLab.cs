using System;
using System.Collections;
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
    /// The thirteen teases one after another, played with the cat's own buttons. Temp/Cats/micro_args.txt: parts (look word foot scratch lace slipper gloat tea sneeze radio box wrap ride photo burst stop). Output: Temp/Cats/micro_log.txt, m_*.jpg.
    /// Only the way to the place is shortened.
    /// </summary>
    [InitializeOnLoad]
    public static class MicroLab
    {
        const string Job = "60sOfFun.MicroLab", Dir = "Temp/Cats/"; static readonly StringBuilder log = new StringBuilder(); static int errors;
        static MicroLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Micro", priority = 131)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Micro] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir); File.Delete(Dir + "micro_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7);
            PlayModeRunner.Run(Run(), () => { CatsHouse.TestDay = -1; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "micro_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "micro_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "micro_log.txt", log.ToString()); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }

        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance; static MicroPranks N => MicroPranks.Instance; static MischiefLab.Pad a, b; static PlayerCat A;
        static IEnumerator Begin(bool two = false, int day = 4) { CatsHouse.TestDay = day; R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); if (two) R.Join(b); R.Begin(); yield return null; yield return null; yield return null; A = R.cats[0]; if (BigPranks.Instance != null) BigPranks.Instance.Ladder.ResetForRound(true); }
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * 30f && !f(); i++) yield return null; }
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }
        static void Eye(string name, Vector3 eye, Vector3 at, float fov = 48f)
        {
            var c = R.finale.cam; bool was = c.enabled; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; float f = c.fieldOfView; c.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); c.fieldOfView = fov; var rt = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            c.targetTexture = rt; c.Render(); c.targetTexture = null; var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(960, 540, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = o; File.WriteAllBytes(Dir + name + ".jpg", t.EncodeToJPG(88)); UnityEngine.Object.DestroyImmediate(t); RenderTexture.ReleaseTemporary(rt);
            c.transform.SetPositionAndRotation(p, q); c.fieldOfView = f; c.enabled = was;
        }
        /// <summary>From the side where nothing stands in the way.</summary>
        static void Man(string name, float dist = 2.6f, float up = 1.35f, float look = 0.8f, float turn = 35f)
        {
            Vector3 at = P.transform.position + Vector3.up * look, best = at + Vector3.up; float far = 0f; foreach (float s in new[] { turn, -turn, turn + 35f, -turn - 35f, turn + 80f, -turn - 80f, 180f }) { Vector3 d = Quaternion.Euler(0f, s, 0f) * P.transform.forward * dist + Vector3.up * (up - look); float len = d.magnitude, free = Physics.SphereCast(at, 0.12f, d.normalized, out var h, len, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? h.distance : len; if (free > far + 0.25f) { far = free; best = at + d.normalized * (free - 0.05f); } } Eye("m_" + name, best, at, 52f);
        }
        static string Offer(PlayerCat c) => c.Paw.Current + " " + (c.Paw.Toy != null ? c.Paw.Toy.Verb : "-"); static string Hint(PlayerCat c) { string s = N.Hint(c, out var k, out _); return s == null ? "-" : s + " [" + k + "]"; }
        static void Result(string part, Micro m, float since) => Say(part + ": count " + N.Count[(int)m] + ", threads " + N.Left + "/" + N.Full + ", series " + N.Chain + ", kept him " + (Time.time - since).ToString("0.0") + " s, now " + P.State + ", cat free " + A.Free);
        static IEnumerator Working() { yield return Until(() => P.State == PainterState.Work && P.work.Working, 14f); }
        static IEnumerator Over(float max = 14f) { yield return Until(() => P.State != PainterState.Teased, max); }
        static Vector3 Free(Vector3 of, float r, Vector3 prefer) { for (int i = 0; i < 12; i++) { Vector3 q = of + Quaternion.Euler(0f, (i % 2 == 0 ? 1 : -1) * 15f * i, 0f) * prefer.normalized * r; if (P.body.Sample(q, 0.12f, out var on) && Mathf.Abs(on.y - of.y) < 0.3f) return on; } return of; }

        /// <summary>A place he can see from where he stands, about so far away.</summary>
        static Vector3 InSight(float r) { Vector3 best = P.transform.position; for (int i = 0; i < 24; i++) { Vector3 q = P.transform.position + Quaternion.Euler(0f, i * 15f, 0f) * P.transform.forward * r; if (P.body.Sample(q, 0.3f, out var on) && Mathf.Abs(on.y - P.transform.position.y) < 0.3f && !Physics.Linecast(P.HeadPoint, on + Vector3.up * 0.25f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && P.body.PathLength(on) < r * 1.4f) return on; } return best; }

        static IEnumerator Run()
        {
            string only = File.Exists(Dir + "micro_args.txt") ? File.ReadAllText(Dir + "micro_args.txt") : ""; bool Do(string x) => only.Contains(x) || only.Contains("all"); yield return W(0.4f); CatPaw.OneButton = false; float t0;
            if (Do("look"))
            {
                yield return Begin(); Say("on " + MicroPranks.On + ", open " + string.Join(" ", ((Micro[])Enum.GetValues(typeof(Micro))).Where(MicroPranks.Open))); foreach (var (n, t) in new (string, Transform)[] { ("tea", N.Tea.transform), ("radio", N.Radio.transform), ("box", N.Carton.transform), ("wrap", N.Wrap.transform) }) { Say("  " + n + " at " + t.position.ToString("F2") + " he can come " + P.body.PathLength(t.position).ToString("0.0")); Eye("m_look_" + n, t.position + new Vector3(1.1f, 1.1f, -1.5f), t.position + Vector3.up * 0.2f, 55f); }
                N.Wrap.Pop(N.Wrap.Middle, 0.5f); yield return W(0.5f); CatsLab.Shot("m_hud");
            }
            if (Do("word"))
            {
                yield return Begin(); yield return Working(); Put(A, Free(P.transform.position, 1.7f, P.transform.forward + P.transform.right), P.transform.position - A.transform.position); yield return W(0.2f); CatsBus.Say(P.HeadPoint + Vector3.up * 0.7f, "…", Color.white); yield return null; Say("word: hint " + Hint(A)); a.Next.meow = true; yield return null; yield return null; t0 = Time.time; yield return W(0.5f); Man("word1");
                for (int i = 0; i < 3 && P.Arguing; i++) { yield return Until(() => P.YourTurn(A), 2f); yield return Until(() => P.MicroStep >= 3 || Time.time - t0 > 0.05f + 1.25f * (i + 1), 4f); Say("  step " + P.MicroStep + " hint " + Hint(A)); a.Next.meow = true; yield return null; yield return null; if (i == 1) { yield return W(0.4f); CatsLab.Shot("m_word_hud"); } } yield return W(0.9f); Man("word2"); yield return Over(); Result("word", Micro.LastWord, t0);
            }
            if (Do("foot"))
            {
                yield return Begin(); for (int k = 0; k < 6 && P.State != PainterState.Teased; k++)
                {
                    yield return Until(() => P.Speed > 2f && P.State == PainterState.Work, 16f); Put(A, Free(P.transform.position + P.transform.forward * 1.5f, 0.1f, Vector3.right), -P.transform.forward); for (int i = 0; i < 40 && P.State == PainterState.Work; i++) { yield return null; if (!(A.Paw.Toy is ToyLegs)) continue; Say("foot: offer " + Offer(A) + " speed " + P.Speed.ToString("0.0")); a.Next.usePressed = true; yield return null; yield return null; }
                    yield return W(0.4f);
                }
                t0 = Time.time; yield return W(0.3f); Man("foot1"); yield return W(0.25f); Man("foot2"); yield return Over(); Result("foot", Micro.Underfoot, t0);
            }
            if (Do("scratch"))
            {
                yield return Begin(false, 1); yield return Working(); var z = P.work.Zone; while (P.work.OnFloor) { yield return W(0.5f); yield return Working(); z = P.work.Zone; } Vector3 at = default, nn = default; at = Vector3.zero; for (int i = 0; i < 3500 && !(P.State == PainterState.Admire && at != Vector3.zero); i++) { if (P.State == PainterState.Work && P.work.Working && P.work.OnFloor) at = Vector3.zero; if (P.work.Wall(out var q, out var n)) { at = q; nn = n; } if (P.work.Zone != null && P.work.Zone.Clean < 0.95f) P.work.Zone.ApplyWork(1f / 30f, 3f); yield return null; } at.y = P.transform.position.y; Vector3 side = Vector3.Cross(Vector3.up, nn);
                Put(A, Free(at + nn * 0.35f, 0.5f, side), -nn); t0 = Time.time; yield return null; yield return null; Say("scratch: he " + P.State + " hint " + Hint(A)); a.Next.pawHeld = true; yield return Until(() => P.State == PainterState.Teased, 1.9f); a.Next = default; Say("  he " + P.State + " after " + (Time.time - t0).ToString("0.0")); yield return W(0.75f); Man("scratch1", 2.2f); yield return W(0.8f); Man("scratch2", 2.2f); yield return Over(); Result("scratch", Micro.Scratch, t0);
            }
            if (Do("lace"))
            {
                yield return Begin(); yield return Working(); Put(A, Free(P.transform.position, 0.5f, -P.transform.forward), P.transform.forward); yield return W(0.15f); Say("lace: offer " + Offer(A)); a.Next.usePressed = true; yield return null; yield return null; yield return W(0.5f); Say("  loose " + N.Laces.Loose); Man("lace1", 1.6f, 0.7f, 0.2f, 150f);
                Vector3 far = InSight(3f); P.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(far - P.transform.position, Vector3.up)); Put(A, far, far - P.transform.position); A.GuiltUntil = Time.time + 9f; t0 = Time.time; for (int i = 0; i < 240 && P.State != PainterState.Teased; i++) { a.Next.move = Vector2.up; A.GuiltUntil = Time.time + 3f; yield return null; } a.Next = default; Say("  he " + P.State + " after " + (Time.time - t0).ToString("0.0")); yield return W(0.2f); Man("lace2"); yield return W(0.7f); Man("lace3"); yield return Over(); Result("lace", Micro.Laces, t0);
            }
            if (Do("slipper"))
            {
                yield return Begin(); yield return Working(); Vector3 far = InSight(3.4f); Put(A, far, P.transform.position - far); yield return null; Slipper.Throw(P, P.HeadPoint + (A.transform.position - P.transform.position).normalized * 0.35f, A, CatsConfig.I.hurlSpeed); t0 = Time.time; bool hinted = false; for (int i = 0; i < 40 && P.State != PainterState.Teased; i++) { if (Slipper.Coming(A) && !hinted) { hinted = true; Say("slipper: hint " + Hint(A)); } if (i == 8 || i == 13 || i == 18) a.Next.usePressed = true; yield return null; if (i == 10) Eye("m_slipper1", A.transform.position + Vector3.up * 0.9f + (A.transform.position - P.transform.position).normalized * 1.3f + A.transform.right * 0.6f, P.HeadPoint - Vector3.up * 0.4f, 60f); } a.Next = default;
                yield return W(0.12f); Man("slipper2"); yield return W(0.7f); Man("slipper3"); yield return Over(); Result("slipper", Micro.Slipper, t0);
            }
            if (Do("gloat"))
            {
                yield return Begin(true); yield return Working(); P.BecomeVictim(Gag.Glue, A); yield return W(0.8f); for (int i = 0; i < 2; i++) Put(R.cats[i], Free(P.transform.position, 1.3f, P.transform.forward + P.transform.right * (i == 0 ? 0.6f : -0.6f)), Vector3.forward); yield return W(0.2f); Say("gloat: hint " + Hint(A) + " he " + P.State); a.Next.meow = b.Next.meow = true; yield return null; yield return null; t0 = Time.time; yield return W(0.6f); Vector3 m = (R.cats[0].Mid + R.cats[1].Mid) * 0.5f; Eye("m_gloat1", P.HeadPoint + P.transform.forward * -0.6f + Vector3.up * 0.5f + P.transform.right * 0.7f, m, 60f); CatsLab.Shot("m_gloat_hud"); yield return W(0.5f); Eye("m_gloat2", m + (m - P.transform.position).normalized * 1.8f + Vector3.up * 0.9f, P.transform.position + Vector3.up * 0.6f, 60f); yield return W(2.6f); Result("gloat", Micro.Gloat, t0);
            }
            if (Do("tea"))
            {
                yield return Begin(); yield return Working(); Put(A, Free(N.Tea.transform.position, 0.6f, Vector3.back), Vector3.forward); yield return W(0.3f); Say("tea: offer " + Offer(A)); a.Next.usePressed = true; yield return null; yield return null; yield return W(0.3f); Eye("m_tea1", N.Tea.transform.position + new Vector3(0.8f, 0.8f, -1.1f), N.Tea.Point, 50f); yield return W(0.5f); Say("  dipped " + N.Tea.Dipped); Put(A, new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right); yield return Until(() => P.State == PainterState.Teased && P.Act == Micro.Tea, 40f); t0 = Time.time; yield return Until(() => P.MicroStep == 1, 12f); yield return W(1.0f); Man("tea2", 1.9f, 1.5f, 1.1f); yield return W(0.75f); Man("tea3", 1.9f, 1.5f, 1.1f); yield return Until(() => P.MicroStep == 2, 3f); yield return W(0.17f); Man("tea4", 2.2f, 1.4f, 1f, 70f); yield return Over(); Result("tea", Micro.Tea, t0);
            }
            if (Do("sneeze"))
            {
                yield return Begin(); yield return Working(); P.BecomeVictim(Gag.Bonk, A); yield return Until(() => P.NoseDown(A), 3f); Put(A, Free(P.transform.position, 0.75f, P.transform.forward), -P.transform.forward); yield return W(0.12f); Say("sneeze: offer " + Offer(A) + " nose " + (P.body.Head.position.y - A.transform.position.y).ToString("0.00")); a.Next.usePressed = true; yield return null; yield return null; t0 = Time.time; yield return W(0.22f); Man("sneeze1", 1.8f, 0.9f, 0.5f, 70f); yield return Until(() => P.State == PainterState.Teased, 1f); yield return W(0.8f); Man("sneeze2"); yield return W(0.3f); Man("sneeze3", 2.8f, 1.3f, 0.8f, 75f); yield return Over(); Result("sneeze", Micro.Sneeze, t0);
            }
            if (Do("radio"))
            {
                yield return Begin(); yield return Working(); for (int k = 0; k < 3; k++)
                {
                    yield return Until(() => P.Teasable && (P.transform.position - N.Radio.transform.position).magnitude > 2.5f, 12f); Put(A, Free(N.Radio.transform.position, 0.7f, N.Radio.transform.forward), N.Radio.transform.position - A.transform.position); A.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(N.Radio.transform.position - A.transform.position, Vector3.up)); yield return W(0.3f); Say("radio " + k + ": offer " + Offer(A)); a.Next.usePressed = true; yield return null; yield return null; yield return Until(() => N.Radio.Remix, 1f); t0 = Time.time; yield return W(0.35f); if (k == 0) Eye("m_radio1", N.Radio.transform.position + N.Radio.transform.forward * 1.7f + Vector3.up * 0.9f + Vector3.right * 0.5f, N.Radio.Point, 55f); Put(A, new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right); yield return Until(() => P.MicroStep == 2 && P.State == PainterState.Teased, 9f); if (k == 2) { yield return W(0.15f); Man("radio2"); } yield return Over(); Result("radio " + k, Micro.Radio, t0);
                }
                Say("  dead " + N.Radio.Dead);
            }
            if (Do("box"))
            {
                yield return Begin(); yield return Working(); var c = N.Carton; Put(A, Free(c.transform.position, 0.7f, c.transform.forward), c.transform.position - A.transform.position); yield return W(0.3f); Say("box: offer " + Offer(A)); a.Next.usePressed = true; yield return null; yield return null; yield return W(0.5f); Say("  in " + (c.In == A) + " hint " + Hint(A)); a.Next.move = Vector2.up; yield return W(0.7f); CatsLab.Shot("m_box_hud"); a.Next = default; t0 = Time.time;
                for (int k = 0; k < 6 && c.In == A && c.Noticed < 3; k++) { yield return Until(() => P.Teasable, 12f); A.Teleport(P.transform.position - P.transform.forward * 2.4f + P.transform.right * (k % 2 * 2 - 1) * 1.1f, P.transform.rotation); yield return W(0.4f); P.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(A.transform.position - P.transform.position, Vector3.up)); for (int i = 0; i < 40 && P.State != PainterState.Teased; i++) { P.body.FaceTo(A.transform.position, 900f); yield return null; } Say("  look " + (k + 1) + ": he " + P.State + " noticed " + c.Noticed); yield return W(0.5f); if (c.Noticed == 1) Man("box1", 2.6f, 1.4f, 0.8f, 150f); yield return Until(() => P.State != PainterState.Teased || c.In == null, 9f); if (c.Noticed == 3) { yield return null; yield return W(0.12f); Man("box2"); } } Result("box", Micro.Carton, t0);
            }
            if (Do("wrap"))
            {
                yield return Begin(); yield return Working(); Vector3 m = N.Wrap.Middle; Put(A, m + Vector3.right * 0.65f, Vector3.left); t0 = Time.time; for (int i = 0; i < 260 && P.State != PainterState.Teased; i++) { float s = Mathf.Sin(i * 0.12f); if (i % 24 == 0) Put(A, m + new Vector3((i / 24) % 2 == 0 ? 0.65f : -0.65f, 0f, -0.4f + 0.13f * (i / 24)), (i / 24) % 2 == 0 ? Vector3.left : Vector3.right); a.Next.move = Vector2.up; yield return null; } a.Next = default; Say("wrap: popped " + N.Wrap.Popped + " after " + (Time.time - t0).ToString("0.0") + " s, he " + P.State); Eye("m_wrap1", m + new Vector3(0.9f, 1.0f, -1.2f), m, 55f); Put(A, m + new Vector3(1.4f, 0f, 0f), Vector3.left); A.GuiltUntil = 0f; t0 = Time.time; yield return Until(() => P.MicroStep == 1, 9f); yield return W(1.8f); Man("wrap2", 2.1f, 1.1f, 0.5f); yield return Until(() => P.MicroStep == 2, 6f); yield return W(0.55f); Man("wrap3"); yield return Over(); Result("wrap", Micro.Wrap, t0);
            }
            if (Do("ride"))
            {
                yield return Begin(); yield return Working(); while (P.work.OnFloor) { yield return W(0.3f); yield return Working(); } Say("ride: head " + (P.body.Head.position.y - P.transform.position.y).ToString("0.00")); t0 = Time.time; for (int k = 0; k < 4 && !A.Riding; k++) { A.Teleport(P.body.Head.position + Vector3.up * 0.8f, P.transform.rotation); yield return Until(() => A.Riding, 0.8f); } Say("  riding " + A.Riding + " he " + P.State); yield return W(0.4f); Man("ride1", 2.3f, 1.6f, 1.2f); yield return W(0.5f);
                float d0 = R.tally[0].damage; Vector3 p0 = P.transform.position; a.Next.move = Vector2.up; yield return W(1.0f); Man("ride2", 2.6f, 1.6f, 1.1f); CatsLab.Shot("m_ride_hud"); yield return W(1.8f); a.Next.move = Vector2.right; yield return W(2.2f); Say("  hint " + Hint(A) + " went " + (P.transform.position - p0).magnitude.ToString("0.0") + " m, ruined " + (R.tally[0].damage - d0).ToString("0.0")); Man("ride3", 2.6f, 1.6f, 1.1f); a.Next = default; yield return Until(() => !A.Riding, 4f); Say("  bumps " + P.Bumps + ", thrown at " + (Time.time - t0).ToString("0.0")); yield return W(0.15f); Man("ride4", 2.8f, 1.6f, 1.1f); yield return Over(); Result("ride", Micro.Rider, t0); yield return W(1f); Say("  cat at " + A.transform.position.ToString("F2") + " free " + A.Free);
            }
            if (Do("photo")) foreach (bool cute in new[] { false, true })
            {
                yield return Begin(); yield return Working(); for (int i = 0; i < 2200 && !(P.State == PainterState.Teased && P.Act == Micro.Photo); i++) { if (P.State == PainterState.Work && P.work.Zone != null && P.work.Working && P.work.Zone.Clean < 0.95f) P.work.Zone.ApplyWork(1f / 30f, 3f); yield return null; } t0 = Time.time; Say("photo: he " + P.State + " " + P.Act); yield return W(0.9f); Vector3 at = P.transform.position + P.transform.forward * 0.8f; Put(A, Free(at, 0.1f, Vector3.right), P.transform.position - at); a.Next.innocent = cute; A.GuiltUntil = 0f; yield return W(0.8f); if (!cute) Man("photo1", 2.2f, 1.5f, 1f, 60f); yield return Until(() => P.MicroStep >= 1 || P.State != PainterState.Teased, 3f); yield return W(2.2f); Say("  album " + N.Photo.Album.Count); CatsLab.Shot(cute ? "m_photo_cute" : "m_photo_hud"); yield return Over(); a.Next = default; Result("photo", Micro.Photo, t0);
            }
            if (Do("burst"))
            {
                yield return Begin(); yield return Working(); foreach (var m in new[] { Micro.Underfoot, Micro.Tea, Micro.Radio }) { int n = N.Tease(m, A); Say("burst: " + m + " snapped " + n + " left " + N.Left + "/" + N.Full + " raging " + Mischief.Raging + " stage " + Mischief.Instance.Stage); yield return W(0.12f); CatsLab.Shot("m_burst_" + m); yield return W(0.5f); } Say("  same again " + N.Tease(Micro.Radio, A)); yield return W(1.2f); CatsLab.Shot("m_burst_after");
            }
            if (Do("stop")) foreach (var how in new[] { "clock", "gag", "reset" })
            {   // cut in the middle of the two scenes that borrow most
                yield return Begin(); yield return Working(); for (int k = 0; k < 4 && !A.Riding; k++) { A.Teleport(P.body.Head.position + Vector3.up * 0.8f, P.transform.rotation); yield return Until(() => A.Riding, 0.8f); } yield return W(0.6f); bool rode = A.Riding; if (how == "clock") MS.DebugSetTimeRemaining(0.05f); else if (how == "gag") P.BecomeVictim(Gag.Glue, A); else R.Begin(); yield return W(0.9f); Say("stop ride by " + how + ": rode " + rode + ", still " + A.Riding + ", cat " + A.State + " free " + A.Free + ", he " + P.State);
                yield return Begin(); yield return Working(); Put(A, Free(N.Carton.transform.position, 0.7f, Vector3.back), Vector3.forward); yield return W(0.2f); N.Carton.Use(A); yield return W(0.4f); bool was = A.Boxed; if (how == "clock") MS.DebugSetTimeRemaining(0.05f); else if (how == "gag") A.Soak(P.transform.position); else R.Begin(); yield return W(0.9f); Say("stop box by " + how + ": was " + was + ", still " + A.Boxed + ", seen " + A.GetComponentsInChildren<Renderer>().Any(q => q.enabled) + " free " + A.Free);
            }
        }
    }
}
