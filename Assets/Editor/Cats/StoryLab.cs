using System;
using System.Collections;
using System.Globalization;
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
    /// The scenes of stage 5 as pictures. Temp/Cats/story_args.txt: scene names (intro note1..5 evening1..5 finale after revenge flow skip end), "en" for English, "two" for two players, "every=0.8" seconds between pictures, "only=3" one shot of the scene.
    /// Output: Temp/Cats/story/*.jpg and story_log.txt. The player's own story is not touched.
    /// </summary>
    [InitializeOnLoad]
    public static class StoryLab
    {
        const string Job = "60sOfFun.StoryLab", Dir = "Temp/Cats/", Pics = "Temp/Cats/story/"; static readonly StringBuilder log = new StringBuilder(); static int errors; static bool wasEn;
        static StoryLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Story", priority = 131)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Story] open the level in edit mode"); return; }
            Directory.CreateDirectory(Pics); File.Delete(Dir + "story_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7); wasEn = Loc.En; cues.Clear(); AudioManager.OnClip += OnClip; SixtyFun.Cats.Sound.CatsScore.SceneAsked += OnMusic;
            PlayModeRunner.Run(Run(), () => { CatsHouse.TestDay = -1; Loc.Use(wasEn); ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioManager.OnClip -= OnClip; SixtyFun.Cats.Sound.CatsScore.SceneAsked -= OnMusic; AudioListener.volume = 1f; File.WriteAllText(Dir + "story_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "story_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "story_log.txt", log.ToString()); }
        // ---- what is heard, for Tools/Audio/story_mix.py
        static readonly StringBuilder cues = new StringBuilder(); static float cueFrom; static string cueScene; static int polled; static string N(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);
        static void Cue(string kind, string file, float v, float p) { if (cueScene != null) cues.AppendLine(cueScene + "\t" + N(Time.time - cueFrom) + "\t" + kind + "\t" + file + "\t" + N(v) + "\t" + N(p)); }
        static void OnClip(AudioClip c, Vector3? at, float v, float p) { string f = AssetDatabase.GetAssetPath(c); if (f != "") Cue("clip", f, v, p); }
        static void OnMusic(string n, float v) { var s = SettingsManager.Instance; Cue("music", n == null ? "-" : "Assets/Resources/Music/" + n + ".ogg", v * (s != null ? s.masterVolume * s.musicVolume : 0.5f), 1f); }
        static void Poll() { if (cueScene == null || ++polled % 5 != 0) return; foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (s.name.StartsWith("Loop_") && s.clip != null) Cue("loop", AssetDatabase.GetAssetPath(s.clip), s.volume, 1f); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(6)));
        }
        static CatsRound R => CatsRound.Instance; static Story T => Story.Instance; static MatchStateController MS => MatchStateController.Instance; static MischiefLab.Pad a, b;
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s); static IEnumerator Until(Func<bool> f, float max) { float end = Time.time + max; while (Time.time < end && !f()) yield return null; }
        static void Join(bool two) { R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); if (two) R.Join(b); }
        static string State() => R.Phase + ", cats " + string.Join(" ", R.allCats.Select(c => c.name + (c.gameObject.activeSelf ? "" : "(off)") + " free " + c.Free + " " + c.transform.position.ToString("F1") + " scale " + c.transform.localScale.x.ToString("0.00"))) + ", he " + R.painter.State + " " + R.painter.transform.position.ToString("F1") + ", cameras " + string.Join(" ", Camera.allCameras.Select(c => c.name)) + ", props " + UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name.StartsWith("Story_"));

        static IEnumerator Run()
        {
            string args = File.Exists(Dir + "story_args.txt") ? File.ReadAllText(Dir + "story_args.txt").Trim() : "intro"; var words = args.Split(' '); bool two = words.Contains("two"); Loc.Use(words.Contains("en")); float every = 0.8f; string only = null; foreach (var w in words) { if (w.StartsWith("every=")) every = float.Parse(w.Substring(6), CultureInfo.InvariantCulture); if (w.StartsWith("only=")) only = w.Substring(5); }
            yield return W(0.4f); CatsHouse.TestDay = 0; Join(two); bool probe = words.Contains("probe"); if (probe) ClipProbe.Begin();
            foreach (var w in words)
            {
                if (w == "intro" || w.StartsWith("note") || w.StartsWith("evening") || w == "finale" || w == "after")
                {
                    bool done = false; T.Only = only; cueScene = w; cueFrom = Time.time; T.Tell(w, () => done = true); float t0 = Time.time, next = 0f; string was = ""; int n = 0; float cut = 0f;
                    for (int i = 0; i < 30 * 120 && !done; i++)
                    {
                        yield return null; Poll(); if (T.Now == "" || !T.Now.Contains("/")) continue; if (T.Now != was) { Cue("cut", "-", 0f, 1f); if (was != "") Say(was + " " + (Time.time - cut).ToString("0.00") + " s"); was = T.Now; cut = Time.time; next = 0.12f; n = 0; } bool mine = only == null || only.Contains(T.Now.Split('/')[1]);
                        if (mine && Time.time - cut >= next) { next += every; if (probe) ClipProbe.Sample(T.Now, Time.time - cut); CatsLab.Shot("story/" + w + "_" + T.Now.Split('/')[1] + "_" + n++, 960, 540); }
                    }
                    if (probe) File.WriteAllText(Dir + "clip_report.txt", ClipProbe.Report()); cueScene = null; File.WriteAllText(Dir + "story_cues.tsv", cues.ToString()); Say(w + " done " + done + " in " + (Time.time - t0).ToString("0.0") + " s; " + State());
                }
                if (w == "crew") foreach (bool en in new[] { false, true }) { Loc.Use(en); bool done = false; T.Only = "eight"; T.Tell("after", () => done = true); yield return Until(() => done, 20f); T.Only = null; if (T.CrewPhoto != null) File.WriteAllBytes("Assets/Resources/Story/crew_" + (en ? "en" : "ru") + ".jpg", T.CrewPhoto.EncodeToJPG(90)); Say("crew " + (en ? "en" : "ru") + " " + (T.CrewPhoto != null)); }
                if (w == "flow") yield return Flow(two); if (w == "skip") yield return Skip(); if (w == "fixes") yield return Fixes(); if (w == "off") yield return Off(); if (w == "revenge") yield return Revenge_(two); if (w == "hurry") yield return Revenge_(two, true); if (w == "end") yield return End_();
            }
        }

        /// <summary>As a player has it: the first start, the intro and the note cut short, a shift won, the evening, the next note. Then a lost shift: no note.</summary>
        static IEnumerator Flow(bool two)
        {
            Story.Forget(); CatsHouse.TestDay = 0; R.Headless = false; R.Begin(); Say("flow: first " + R.Phase); yield return Until(() => T.Now.StartsWith("intro/"), 5f); yield return W(1.5f); T.FakeHold = true; yield return W(1.2f); T.FakeHold = false; yield return Until(() => T.Now.StartsWith("note1/"), 5f); Say("  after skipping: " + T.Now); yield return Until(() => R.Phase == CatsPhase.Playing, 14f); yield return W(0.3f); Say("  then " + State()); CatsLab.Shot("story/flow_play"); CatsHouse.TestDay = 1; Story.Mark(Story.NoteBit + 1); R.Begin(); yield return Until(() => R.Phase == CatsPhase.Playing, 14f);        // the first shift has no bell until the roll is home: the second one shows the rest
            foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => T.Busy, 25f); yield return Until(() => T.Now.Contains("/"), 5f); Say("  after the bell: " + T.Now + ", owned " + CatsHouse.Instance.Owned(Thing.Hat)); yield return Until(() => R.Phase == CatsPhase.Results, 20f); yield return W(0.5f); CatsLab.Shot("story/flow_results"); Say("  results " + State());
            R.Begin(); yield return Until(() => T.Now.Contains("/"), 5f); Say("  next: " + T.Now); yield return Until(() => R.Phase == CatsPhase.Playing, 14f); foreach (var z in RenovationZone.All) z.DebugCompleteAll(); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => R.Phase == CatsPhase.Results, 25f); Say("  lost: " + R.Phase + " won " + R.CatsWon); R.Begin(); yield return null; Say("  again: " + R.Phase + " busy " + T.Busy); yield return Until(() => R.Phase == CatsPhase.Playing, 8f); R.Headless = true;
        }

        /// <summary>Skipping, once each way. After every case: the shift runs, the cats and the cameras are back, nothing hums, the mark and the reward came once.</summary>
        static IEnumerator Skip()
        {
            IEnumerator Hold(float s) { T.FakeHold = true; yield return W(s); T.FakeHold = false; } string Seen() => string.Join("", Enumerable.Range(0, 8).Select(i => Story.Saw(i) ? "1" : "0"));
            foreach (var how in new[] { "start", "middle", "last", "double", "before", "away", "evening" }) foreach (bool two in how == "start" || how == "evening" ? new[] { false, true } : new[] { how == "last" || how == "before" })
            {
                Story.Forget(); int day = how == "middle" ? 0 : 1; if (how == "evening") Story.Mark(Story.NoteBit + day); CatsHouse.TestDay = day; Join(two); int shift = R.Shift; R.Headless = false; float t0 = Time.time; string note = ""; if (how == "before") T.FakeHold = true; R.Begin();
                if (how != "evening") yield return Until(() => T.Now.Contains("/"), 6f);
                switch (how)
                {
                    case "start": yield return null; yield return null; yield return Hold(1f); break;
                    case "middle": yield return W(9f); yield return Hold(1f); yield return Until(() => T.Now.StartsWith("note"), 5f); note = "then " + T.Now; yield return W(1f); yield return Hold(1f); break;
                    case "last": yield return W(2.62f); yield return Hold(1.2f); break;
                    case "double": for (int i = 0; i < 2; i++) { yield return Hold(0.15f); yield return W(0.1f); } note = "after two taps still " + T.Now; yield return Hold(0.9f); yield return W(0.05f); yield return Hold(0.9f); break;
                    case "before": yield return W(1.5f); note = "held from before: still " + T.Now; T.FakeHold = false; yield return W(0.1f); yield return Hold(1f); break;
                    case "away": yield return W(0.8f); R.SendMessage("OnApplicationFocus", false, SendMessageOptions.DontRequireReceiver); MS.TogglePause(); Time.timeScale = 0f; for (int i = 0; i < 20; i++) yield return null; Time.timeScale = 1f; R.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver); note = "paused " + R.Paused + ", back at " + T.Now; if (R.Paused) MS.TogglePause(); break;
                    case "evening": yield return Until(() => R.Phase == CatsPhase.Playing, 9f); foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => T.Now.StartsWith("evening"), 25f); yield return W(1.2f); yield return Hold(1f); yield return Until(() => R.Phase == CatsPhase.Results, 8f); note = "day " + CatsHouse.Day + " (2), hat owned " + CatsHouse.Instance.Owned(Thing.Hat) + ", wins " + R.CatWins + ", at " + R.Phase; yield return W(1f); R.Begin(); break;
                }
                T.FakeHold = false; if (how == "evening") { yield return Until(() => T.Now.StartsWith("note"), 6f); yield return Hold(1f); } yield return Until(() => R.Phase == CatsPhase.Playing, 16f); yield return W(0.4f); Vector3 p0 = R.cats[0].transform.position, q0 = R.cats[R.cats.Length - 1].transform.position; float yaw = R.cats[0].cam.transform.eulerAngles.y; a.Next.move = b.Next.move = Vector2.up; a.Next.look = new Vector2(3f, 0f); yield return W(0.6f); a.Next = b.Next = default; yield return W(0.5f);
                string hum = string.Join(" ", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(x => x.isPlaying && x.volume > 0.01f && (x.name.StartsWith("Loop_") || x.clip != null && x.clip.name.StartsWith("skip_hold"))).Select(x => x.name)); int cams = Camera.allCameras.Length, props = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name.StartsWith("Story_"));
                bool ok = R.Phase == CatsPhase.Playing && !T.Busy && R.cats.All(c => c.Free) && (R.cats[0].transform.position - p0).magnitude > 0.4f && (!two || (R.cats[1].transform.position - q0).magnitude > 0.4f) && Mathf.Abs(Mathf.DeltaAngle(yaw, R.cats[0].cam.transform.eulerAngles.y)) > 5f && cams == (two ? 2 : 1) && props == 0 && hum == "" && R.Shift == shift + (how == "evening" ? 2 : 1) && R.painter.State != PainterState.Scripted && Time.timeScale == 1f;
                Say((ok ? "ok   " : "FAIL ") + how + (two ? " 2p" : " 1p") + ": " + R.Phase + " in " + (Time.time - t0).ToString("0.0") + " s, seen " + Seen() + ", shift +" + (R.Shift - shift) + ", cameras " + cams + ", props " + props + ", hums [" + hum + "], moved " + (R.cats[0].transform.position - p0).magnitude.ToString("0.0") + ", he " + R.painter.State + "; " + note); R.Headless = true; if (!ok) Say("     " + State());
            }
        }

        /// <summary>What the review found: the note after the lesson, an ending that was left, the skip of the revenge, no shake when it is switched off.</summary>
        static IEnumerator Fixes()
        {
            Join(false); Story.Forget(); Story.Mark(Story.IntroBit); CatsHouse.TestDay = 0; R.Headless = false; R.Begin(true); yield return Until(() => R.Phase == CatsPhase.Playing, 9f); Say("lesson runs " + R.Training); R.Begin(); yield return Until(() => T.Now.Contains("/"), 6f); Say("  after the lesson: " + T.Now); T.FakeHold = true; yield return W(1.1f); T.FakeHold = false; yield return Until(() => R.Phase == CatsPhase.Playing, 9f);
            CatsHouse.TestDay = 5; R.Begin(); yield return Until(() => T.Now.Contains("/"), 6f); Say("left before the end: " + T.Now); foreach (int i in new[] { 0, 1 }) { yield return W(0.6f); T.FakeHold = true; yield return W(1.1f); T.FakeHold = false; yield return W(0.8f); } yield return Until(() => T.Ending, 8f); yield return W(0.4f); Say("  last screen " + T.Ending + ", photo " + (T.CrewPhoto != null ? "taken" : "ready one")); CatsLab.Shot("story/end_skipped"); R.ToJoin(); yield return null; R.Headless = true;
        }

        /// <summary>The flag off: no scenes, the simple evening of stage 2. The asset gets its value back.</summary>
        static IEnumerator Off()
        {
            var c = CatsConfig.I; bool was = c.story; c.story = false; Join(false); Story.Forget(); CatsHouse.TestDay = 1; R.Headless = false; R.Begin(); Say("off: starts with " + R.Phase + ", busy " + T.Busy); yield return Until(() => R.Phase == CatsPhase.Playing, 9f); foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f);
            yield return Until(() => R.Phase == CatsPhase.Evening, 20f); Say("  then " + R.Phase + ", busy " + T.Busy); yield return Until(() => R.Phase == CatsPhase.Results, 14f); Say("  and " + R.Phase); c.story = was; R.Headless = true;
        }

        /// <summary>The fifth shift is won: count, evening, finale (skipped), last screen.</summary>
        static IEnumerator End_()
        {
            Story.Forget(); for (int i = 0; i < 8; i++) if (i != Story.EndBit) Story.Mark(i); CatsHouse.TestDay = 4; R.Headless = false; R.Begin(); yield return Until(() => R.Phase == CatsPhase.Playing, 8f); foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => T.Now.StartsWith("evening5/"), 25f); Say("end: " + T.Now);
            yield return Until(() => T.Now.StartsWith("finale/"), 12f); Say("  " + T.Now); yield return W(1f); T.FakeHold = true; yield return W(1.2f); T.FakeHold = false; yield return Until(() => T.Now.StartsWith("after/"), 6f); Say("  " + T.Now); yield return Until(() => T.Ending, 16f); yield return W(0.8f); CatsLab.Shot("story/end_screen"); Say("  last screen " + T.Ending + " " + State()); R.Headless = true;
            var first = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null; Say("  focus on " + (first != null ? first.name : "nothing")); R.Headless = false; first.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Until(() => R.Phase == CatsPhase.Playing, 14f); Say("  play again: day " + CatsHouse.Day + " " + State()); R.Headless = true;
        }

        static IEnumerator Revenge_(bool two, bool hold = false)
        {
            Story.Forget(); CatsHouse.TestDay = 2; R.Begin(); yield return null; yield return null; yield return null; var A = R.cats[0]; var P = R.painter; Vector3 at = new Vector3(1.6f, 3.06f, -1.2f); P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); A.Teleport(at + Vector3.right * 1.3f, Quaternion.LookRotation(Vector3.right)); A.cam.Snap(); if (two) R.cats[1].Teleport(new Vector3(-3f, 3.06f, -1f), Quaternion.identity); SixtyFun.Cats.Revenge.Instance.Force = Vow.Film; StoryRevenge.Force = true; A.GuiltUntil = Time.time + 9f;
            for (int i = 0; i < 500 && !A.Held; i++) { if (P.State == PainterState.Work) A.GuiltUntil = Time.time + 2f; if (i % 40 == 39 && P.State == PainterState.Work) { Say("  he looks the other way (" + P.senses.seen01[0].ToString("0.0") + "), turned back"); P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); } yield return null; } float t0 = Time.time, next = 0f; int n = 0; bool began = false; for (int i = 0; i < 30 * 40; i++) { yield return null; if (hold && P.State == PainterState.Taping) a.Next.pawHeld = P.StateTime > 0.3f; bool on = StoryRevenge.Of(A); if (on && !began) { began = true; t0 = Time.time; next = 0f; Say("revenge: begins"); } if (on && Time.time - t0 >= next) { next += 0.7f; CatsLab.Shot("story/revenge_" + n++.ToString("00"), 960, 540); } if (began && !on) break; }
            Say("  told in " + (Time.time - t0).ToString("0.0") + " s; free " + A.Free + ", film up " + SixtyFun.Cats.Revenge.Instance.Up + ", he " + P.State); yield return W(0.3f); CatsLab.Shot("story/revenge_zz_after", 960, 540); a.Next.move = Vector2.up; yield return W(0.4f); a.Next.pawHeld = true; float t1 = Time.time; yield return Until(() => SixtyFun.Cats.Revenge.Instance.Prisoner == null, 12f); a.Next = default; Say("  out after " + (Time.time - t1).ToString("0.0") + " s of claws, cat free " + A.Free);
        }
    }
}
