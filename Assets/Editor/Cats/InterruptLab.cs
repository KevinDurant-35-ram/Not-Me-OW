using System;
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
    /// Every big prank cut in the middle: once by the pause, once by the bell. Temp/Cats/interrupt_args.txt: film socks elastic stare phone fan ladder, pause bell. Output: Temp/Cats/interrupt_log.txt.
    /// After the bell the next shift is compared with a clean one. The player's own story is not touched.
    /// </summary>
    [InitializeOnLoad]
    public static class InterruptLab
    {
        const string Job = "60sOfFun.InterruptLab", Dir = "Temp/Cats/"; static readonly StringBuilder log = new StringBuilder(); static int errors;
        static InterruptLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Interrupt", priority = 131)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Interrupt] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir); File.Delete(Dir + "interrupt_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7);
            PlayModeRunner.Run(Run(), () => { Time.timeScale = 1f; CatsHouse.TestDay = -1; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "interrupt_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "interrupt_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "interrupt_log.txt", log.ToString()); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }

        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance; static BigPranks B => BigPranks.Instance; static MischiefLab.Pad a, b; static PlayerCat A;
        static IEnumerator Begin(int day, bool two) { CatsHouse.TestDay = day; R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); if (two) R.Join(b); R.Begin(); yield return null; yield return null; yield return null; A = R.cats[0]; }
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * 30f && !f(); i++) yield return null; }
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }

        /// <summary>What must be the same at the start of every shift.</summary>
        static List<string> Facts()
        {
            var l = RollerLoot.Instance; var cord = B.Phone.GetComponent<LineRenderer>(); var V = Revenge.Instance;
            return new List<string> {
                "he " + P.State, "roller " + P.HasRoller, "gag " + P.CurrentGag, "carries " + (P.Carrying != null), "cat free " + A.Free, "held " + A.Held, "jailed " + A.Jailed, "socks " + Revenge.Socked(A), "film " + V.Up + "/" + V.Closed + "/" + (V.Prisoner != null),
                "phone up " + B.Phone.Lifted + " cord " + cord.enabled, "fan runs " + B.Fan.Running, "ladder moves " + B.Ladder.Moving + " done " + B.Ladder.Done + " share " + B.Ladder.Share.ToString("0.00"), "tied " + (l != null && l.Tied) + " hook " + (ElasticHook.Used != null),
                "vases moved " + CatToy.All.OfType<StareDrop>().Count(x => x.Share > 0f), "raging " + Mischief.Raging, "time " + Time.timeScale,
                "loops " + string.Join(",", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(x => x.loop && x.isPlaying && x.volume > 0.001f && x.clip != null).Select(x => x.clip.name).Distinct().OrderBy(x => x)) };
        }

        static bool reached;
        /// <summary>Brings the prank to its middle with the cat's own buttons.</summary>
        static IEnumerator Start(string what)
        {
            reached = false; float cap = Time.time + 40f;
            if (what == "film" || what == "socks")
            {
                bool f = what == "film"; yield return Begin(2, false); Vector3 at = f ? new Vector3(1.6f, 3.06f, -1.2f) : new Vector3(-1f, 0.02f, -1.4f); if (f) foreach (var z in RenovationZone.All) if (z.WorldBounds.max.y < 3.1f) z.DebugCompleteAll();
                P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); Put(A, at + Vector3.right * 1.3f, Vector3.right); Revenge.Instance.Force = f ? Vow.Film : Vow.Socks; var want = f ? PainterState.Taping : PainterState.Socking; bool caught = false;
                while (Time.time < cap && !(P.State == want && P.StateTime > 1f)) { caught |= A.Held; if (!caught && P.State == PainterState.Work) A.GuiltUntil = Time.time + 2f; yield return null; } reached = P.State == want;
            }
            else if (what == "phone")
            {
                yield return Begin(3, false); var ph = B.Phone; P.body.Teleport(new Vector3(-6.2f, 0f, 1.4f), Quaternion.identity); Put(A, new Vector3(ph.Point.x + 0.1f, 0f, ph.Point.z - 0.62f), Vector3.forward); yield return W(0.4f); a.Next.usePressed = true; yield return Until(() => ph.Lifted, 16f); Put(A, new Vector3(-3.2f, 0.02f, -1.5f), Vector3.right); yield return W(1f); reached = ph.Lifted;
            }
            else if (what == "fan")
            {
                yield return Begin(3, false); var f = B.Fan; P.body.Teleport(new Vector3(-0.6f, 0f, 1.9f), Quaternion.identity); Put(A, f.transform.position + new Vector3(-0.35f, 0f, 0.55f), new Vector3(0.35f, 0f, -0.55f)); yield return W(0.4f); a.Next.usePressed = true; yield return Until(() => A.Paw.Toy is ToyFan q && q.CanUse(A) && q.Verb.StartsWith("Включить"), 3f); a.Next.usePressed = true; yield return Until(() => P.State == PainterState.Papers, 6f); yield return W(1.2f); reached = P.State == PainterState.Papers;
            }
            else if (what == "ladder")
            {
                yield return Begin(3, false); var l = B.Ladder; P.body.Teleport(new Vector3(5.4f, 0f, 1.4f), Quaternion.identity); MS.DebugSetTimeRemaining(MS.Duration - 13f); yield return Until(() => P.UpThere, 16f); yield return W(0.8f); Put(A, l.Point + new Vector3(0.45f, -0.22f, -0.1f), Vector3.left); yield return W(0.4f); a.Next.useHeld = true; yield return Until(() => l.Share > 0.15f, 8f); reached = P.State == PainterState.Riding || l.Moving;
            }
            else if (what == "stare")
            {
                yield return Begin(3, false); var s = CatToy.All.OfType<StareDrop>().First(x => x.name.Contains("Dining_Vase")); P.body.Teleport(new Vector3(-0.6f, 0f, 1.9f), Quaternion.identity); Put(A, s.transform.position + new Vector3(0.05f, 0.05f, 0.35f), Vector3.back); yield return W(0.35f); A.cam.Snap(); a.Next.useHeld = a.Next.usePressed = true; yield return Until(() => s.Share > 0.35f, 5f); reached = P.State == PainterState.Plea;
            }
            else if (what == "elastic")
            {
                yield return Begin(3, false); var L = RollerLoot.Instance; Vector4 hk = CatsConfig.I.elasticAt[0]; var hook = CatToy.All.OfType<ElasticHook>().First(x => (x.transform.position - (Vector3)hk).magnitude < 0.05f); Vector3 floor = hook.Lies; P.body.Teleport(floor + hook.transform.forward * 0.9f + Vector3.right * 2.5f, Quaternion.identity); L.DropAt(floor); Put(A, floor + hook.transform.forward * 0.15f, -hook.transform.forward); L.Pick(A); P.RollerStolen(A); yield return W(0.4f); a.Next.usePressed = true; yield return W(0.5f); Put(A, new Vector3(-8.5f, 0.03f, 2.2f), Vector3.right); A.GuiltUntil = 0f;
                while (Time.time < cap && !(P.State == PainterState.Tug && P.StateTime > 0.5f)) { if (P.State == PainterState.Chase) A.GuiltUntil = 0f; yield return null; } reached = P.State == PainterState.Tug;
            }
        }

        static readonly List<string> seen = new List<string>(); static float seenFrom;
        static void Trace(PainterState was) { string s = P.State.ToString(); if (seen.Count == 0 || seen[seen.Count - 1].Split('@')[0] != s) seen.Add(s + "@" + (Time.time - seenFrom).ToString("0.0")); }

        /// <summary>Stage 6: the four stems on every step of his temper, while he looks for a cat, chases and cries.</summary>
        static IEnumerator Music()
        {
            for (int i = 0; i < 8; i++) Story.Mark(i); R.Headless = false; yield return Begin(3, false); var sc = SixtyFun.Cats.Sound.CatsScore.Instance; yield return Until(() => R.Phase == CatsPhase.Playing, 12f); Put(A, new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right); yield return W(1.5f);
            void Line(string n) => Say("music " + n + ": he " + P.State + " alert " + P.Alert + " stage " + Mischief.Instance.Stage + "  bed " + sc.Level(0).ToString("0.00") + " tune " + sc.Level(1).ToString("0.00") + " hunt " + sc.Level(2).ToString("0.00") + " chase " + sc.Level(3).ToString("0.00"));
            Line("calm"); foreach (var t in new[] { Trick.Bell, Trick.Loaf }) { Mischief.Instance.Landed(t, A, false); yield return Until(() => P.Alert == 0 && P.State == PainterState.Work, 9f); yield return W(1.2f); Line("after " + t); }
            Vector3 at = P.transform.position; Put(A, at + P.transform.forward * 1.6f, -P.transform.forward); for (int i = 0; i < 90 && P.Alert < 2; i++) { A.GuiltUntil = Time.time + 2f; yield return null; } yield return W(0.5f); Line("chase"); A.GuiltUntil = 0f; Put(A, new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right);
            yield return Until(() => P.Alert == 0 && P.State == PainterState.Work, 25f); Mischief.Instance.Landed(Trick.Pink, A, false); yield return Until(() => P.State == PainterState.Breakdown, 25f); yield return W(2f); Line("breakdown"); R.Headless = true;
        }

        static IEnumerator Run()
        {
            string args = File.Exists(Dir + "interrupt_args.txt") ? File.ReadAllText(Dir + "interrupt_args.txt") : ""; yield return W(0.4f); CatPaw.OneButton = false;
            var clean = new Dictionary<int, List<string>>(); foreach (int d in new[] { 2, 3 }) { yield return Begin(d, false); yield return W(1.2f); clean[d] = Facts(); Say("clean shift " + (d + 1) + ": " + string.Join("; ", clean[d])); }
            if (args.Contains("music")) yield return Music();
            foreach (var what in new[] { "film", "socks", "elastic", "stare", "phone", "fan", "ladder" }) if (args.Contains(what))
            {
                int day = what == "film" || what == "socks" ? 2 : 3;
                if (args.Contains("pause"))
                {
                    yield return Start(what); var was = P.State; float t = P.StateTime, clock = MS.TimeRemaining; Vector3 at = P.transform.position, cat = A.transform.position; MS.TogglePause(); yield return W(1.5f); bool still = P.State == was && Mathf.Abs(P.StateTime - t) < 0.06f && Mathf.Abs(MS.TimeRemaining - clock) < 0.06f && (P.transform.position - at).magnitude < 0.02f && (A.transform.position - cat).magnitude < 0.02f; bool paused = R.Paused; MS.TogglePause();
                    a.Next.useHeld = false; yield return W(0.1f); a.Next = default; float t0 = Time.time; seen.Clear(); seenFrom = t0; bool home = false; while (Time.time - t0 < 45f && !(home = P.State == PainterState.Work && A.Free)) { Trace(P.State); yield return null; }
                    Say((reached && paused && still && P.State == PainterState.Work && A.Free ? "ok   " : "LOOK ") + what + " / pause: in the middle " + reached + " (" + was + "), stood still " + still + ", back to work after " + (Time.time - t0).ToString("0.0") + " s, way " + string.Join(" ", seen) + ", now " + string.Join("; ", Facts()));
                }
                if (args.Contains("bell"))
                {
                    yield return Start(what); var was = P.State; foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => R.Phase != CatsPhase.Playing, 5f); var ph = R.Phase; yield return W(1f); string mid = string.Join("; ", Facts()); a.Next = default;
                    yield return Begin(day, false); yield return W(1.2f); var now = Facts(); var diff = now.Except(clean[day]).ToList();
                    Say((reached && ph == CatsPhase.Finale && diff.Count == 0 ? "ok   " : "LOOK ") + what + " / bell: in the middle " + reached + " (" + was + "), phase " + ph + ", next shift differs: " + (diff.Count == 0 ? "nothing" : string.Join("; ", diff)) + "\n       after the bell: " + mid);
                }
            }
        }
    }
}
