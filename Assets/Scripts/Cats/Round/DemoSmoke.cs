using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats.Menu;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Self-check of a built demo: "Not Me-Ow.exe" -demosmoke "folder" [-passes 2] [-players 2] [-lang en]. Goes from the menu through the intro, five shifts, the evenings and the finale to the last screen, presses "again" and starts over.
    /// The first pass watches every scene and takes pictures, the others skip; the second one also loses a shift and wins one without the theft. The story lives in memory (Playtest.Automation), the player's own is not touched.
    /// </summary>
    public class DemoSmoke : MonoBehaviour
    {
        class Dummy : ICatInput
        {
            public CatCommands Next; int frame = -1; CatCommands now;
            public string DeviceName => "Тест"; public bool Connected => true; public bool HasLook => false; public string Key(CatAction a) => a == CatAction.Paw ? "ЛКМ" : a == CatAction.Use ? "E" : a == CatAction.Meow ? "Q" : "C";
            public CatCommands Read() { if (frame != Time.frameCount) { frame = Time.frameCount; now = Next; Next.confirm = Next.usePressed = Next.pawPressed = false; } return now; }
        }

        string dir; int bad; bool failed; static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { string d = Arg("-demosmoke"); if (d == null || Application.isEditor) return; var go = new GameObject("DemoSmoke"); DontDestroyOnLoad(go); go.AddComponent<DemoSmoke>().dir = d; }

        void Log(string s) => File.AppendAllText(Path.Combine(dir, "report.txt"), Time.realtimeSinceStartup.ToString("0.0").PadLeft(7) + "  " + s + "\n");
        void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
        static CatsRound R => CatsRound.Instance; static MatchStateController MS => MatchStateController.Instance; static object S(float t) => new WaitForSecondsRealtime(t);
        readonly Dummy[] d = { new Dummy(), new Dummy() }; int pass = 1, pics; string mark = ""; float markAt, worst; int slow; bool working;
        void Update() { if (R == null || R.Phase != CatsPhase.Playing || MS.Phase != MatchPhase.Playing) return; float ms = Time.unscaledDeltaTime * 1000f; worst = Mathf.Max(worst, ms); if (ms > 33f) slow++; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); File.Delete(Path.Combine(dir, "report.txt")); Playtest.Automation = true; Playtest.LogToDisk = false; CatsHouse.TestDay = 0; Story.Forget();
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { bad++; if (bad < 30) Log("ERROR " + m + "\n" + st); } };
            int passes = int.TryParse(Arg("-passes"), out var n) ? n : 1; bool duo = Arg("-players") == "2"; bool en = Loc.En; if (Arg("-lang") != null) Loc.Use(Arg("-lang") == "en");
            while (CatsMenuFlow.Busy) yield return null; yield return S(1.5f); Shot("menu"); Log("menu, " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName + ", " + (Loc.En ? "en" : "ru") + ", players " + (duo ? 2 : 1)); yield return null; yield return null;
            CatsMenuFlow.ToFlat(d[0], 0f); while (R == null || R.inputs.Count == 0) yield return null; while (CatsMenuFlow.Busy) yield return null; if (duo && R.inputs.Count < 2) R.Join(d[1]); yield return S(0.3f); Log("join, inputs " + R.inputs.Count); R.Begin();

            float t0 = Time.realtimeSinceStartup; bool lost = false;
            while (pass <= passes && !failed)
            {
                yield return null; var s = Story.Instance; string now = R.Phase + " " + s.Now + " day " + (CatsHouse.Day + 1) + (s.Ending ? " last screen" : "");
                if (now != mark) { mark = now; markAt = Time.realtimeSinceStartup; Log("pass " + pass + "  " + now); if (pass == 1 && R.Phase == CatsPhase.Story) StartCoroutine(Later(0.9f, now)); }
                if (Time.realtimeSinceStartup - markAt > 90f) { failed = true; Log("FAIL stuck: " + now + ", clock " + MS.TimeRemaining.ToString("0") + ", he " + R.painter.State); Shot("stuck"); break; }
                s.FakeHold = pass > 1 && R.Phase == CatsPhase.Story && !s.Ending && Time.realtimeSinceStartup - markAt > 0.7f;
                if (s.Ending)
                {
                    yield return S(2f); Shot("last_" + pass); yield return S(0.5f); Log("ok    pass " + pass + " in " + (Time.realtimeSinceStartup - t0).ToString("0") + " s, stars " + CatsHouse.Instance.StarCount + ", errors " + bad); pass++; t0 = Time.realtimeSinceStartup; lost = false; if (pass > passes) break;
                    var e = EventSystem.current; ExecuteEvents.Execute(e.currentSelectedGameObject, new BaseEventData(e), ExecuteEvents.submitHandler); yield return S(0.5f); if (s.Ending) { failed = true; Log("FAIL the button did not answer"); }
                }
                else if (R.Phase == CatsPhase.Results && R.PhaseTime > 1.2f) { Shot("results_" + pass + "_" + pics++); yield return S(0.3f); d[0].Next.confirm = true; yield return S(0.5f); }
                else if (R.Phase == CatsPhase.Playing && !working)
                {
                    working = true; int day = CatsHouse.Day; bool lose = pass == 2 && day == 2 && !lost; lost |= lose; yield return Shift(day, lose, pass == 2 && day == 3); working = false;
                }
            }
            Log((failed ? "FAIL" : "ok") + "  errors=" + bad); if (Arg("-lang") != null) Loc.Use(en); PlayerPrefs.Save(); yield return S(0.5f); Application.Quit();
        }
        IEnumerator Later(float t, string name) { yield return S(t); Shot("s" + (pics++).ToString("000") + "_" + name.Replace('/', '-').Replace(' ', '_')); }

        static IEnumerator Until(Func<bool> f, float max) { for (float t = 0f; t < max && !f(); t += Time.deltaTime) yield return null; }
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look)); c.cam.Snap(); }

        /// <summary>One shift, shortened: the thing to the attic with the cat's own buttons, a look at the music, then the bell.</summary>
        IEnumerator Shift(int day, bool lose, bool honest)
        {
            var h = CatsHouse.Instance; var A = R.cats[0]; var P = R.painter; bool go() => R.Phase == CatsPhase.Playing; var frames = new List<float>(); yield return S(1f);
            for (float t = 0f; t < 4f && go(); t += Time.unscaledDeltaTime) { frames.Add(Time.unscaledDeltaTime * 1000f); yield return null; } frames.Sort(); Log("      frame ms: mean " + frames.Average().ToString("0.0") + " p95 " + frames[(int)(frames.Count * 0.95f)].ToString("0.0")); if (pass == 1) Shot("shift_" + (day + 1));
            if (pass == 1 && day == 3) yield return Music(A, P);
            if (!lose && !honest)
            {
                if (h.Kind == Thing.Hat || h.Kind == Thing.Roller) foreach (var t in new[] { Trick.Glue, Trick.Bell, Trick.Loaf }) Mischief.Instance.Landed(t, A);
                yield return Until(() => !go() || h.Loot.State == CatLoot.Where.Floor && A.Free, 30f);
                for (int k = 0; k < 6 && go() && !h.Home; k++)
                {
                    if (A.Paw.Loot != h.Loot) { Vector3 at = h.Loot.transform.position; foreach (var off in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }) if (P.body.Sample(at + off * 0.6f, 0.15f, out _)) { Put(A, at + off * 0.6f, -off); break; } yield return S(0.4f); d[0].Next.usePressed = true; yield return S(0.8f); }
                    if (A.Paw.Loot != h.Loot) continue; Put(A, h.HomeAt + Vector3.back * 0.75f, Vector3.forward); yield return null; for (float t = 0f; t < 3f && !h.Home && go(); t += Time.deltaTime) { d[0].Next.move = Vector2.up; yield return null; } d[0].Next.move = Vector2.zero;
                }
                Log("      " + h.Kind + " home " + h.Home + ", he " + P.State); if (!h.Home) { failed = true; Log("FAIL the theft did not work"); } if (pass == 1) Shot("home_" + (day + 1)); yield return S(1.5f);
            }
            if (!go()) yield break; foreach (var z in RenovationZone.All) if (lose) z.DebugCompleteAll(); else z.ResetForRound(true); MS.DebugSetTimeRemaining(3f); yield return Until(() => !go(), 20f); Log("      worst frame of the shift " + worst.ToString("0") + " ms, over 33 ms: " + slow); worst = 0f; slow = 0; Log("      bell: cats won " + R.CatsWon + (R.CatsWon == lose ? "  FAIL" : "")); if (R.CatsWon == lose) failed = true;
        }

        IEnumerator Music(PlayerCat A, PainterBrain P)
        {
            var sc = CatsScore.Instance; void Line(string n) => Log("      music " + n + ": he " + P.State + ", stage " + Mischief.Instance.Stage + ", bed " + sc.Level(0).ToString("0.00") + " tune " + sc.Level(1).ToString("0.00") + " hunt " + sc.Level(2).ToString("0.00") + " chase " + sc.Level(3).ToString("0.00"));
            Put(A, new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right); bool calm() => P.Alert == 0 && P.State == PainterState.Work; yield return Until(calm, 10f); yield return S(1.2f); Line("calm");
            foreach (var t in new[] { Trick.Bell, Trick.Loaf }) { Mischief.Instance.Landed(t, A, false); yield return Until(calm, 10f); yield return S(1.2f); Line("after " + t); }
            Mischief.Instance.Landed(Trick.Pink, A, false); yield return Until(() => P.State == PainterState.Breakdown, 15f); yield return S(2f); Line("breakdown"); yield return Until(calm, 20f);
        }
    }
}
