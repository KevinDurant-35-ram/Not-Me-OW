using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Self-check of a built player: 60sOfFun_Cats.exe -smoke "folder". Joins two dummies, plays a short shift, saves frames and the frame rate, quits. Longer measurements: see CatsPerf.</summary>
    public class CatsSmoke : MonoBehaviour
    {
        class Dummy : ICatInput
        {
            public CatCommands Next;
            public string DeviceName => "Тест"; public bool Connected => true; public bool HasLook => false; public string Key(CatAction a) => "A";
            public CatCommands Read() { var n = Next; Next.pawPressed = Next.meow = false; return n; }
        }

        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-smoke");
            if (i < 0 || i + 1 >= args.Length) yield break;
            string dir = args[i + 1]; Directory.CreateDirectory(dir);
            int bad = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { bad++; File.AppendAllText(Path.Combine(dir, "errors.txt"), m + "\n" + s + "\n"); } };
            void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
            var r = CatsRound.Instance; r.Headless = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            yield return CatsWarmup.Before(null); yield return CatsWarmup.After(null);      // behind the loading screen in the real game
            if (CatsPerf.Has("-perf") || CatsPerf.Has("-ablate") || CatsPerf.Has("-roomshots"))
            {
                yield return CatsPerf.Has("-ablate") ? CatsPerf.Ablate(this, dir, () => bad) : CatsPerf.Has("-roomshots") ? CatsPerf.Rooms(dir, () => bad) : CatsPerf.Play(this, dir, () => bad);
                Application.Quit(); yield break;
            }
            var meter = new CatsPerf.Meter(); StartCoroutine(meter.Run());
            yield return new WaitForSecondsRealtime(2f); Shot("1_join"); yield return null;
            var a = new Dummy(); var b = new Dummy(); r.Join(a); r.Join(b); r.Begin();
            yield return new WaitForSecondsRealtime(0.5f);
            a.Next.move = new Vector2(0f, 1f); b.Next.move = new Vector2(0.7f, 0.7f); a.Next.pawHeld = b.Next.pawHeld = true;
            meter.Tag = "play"; meter.On = true; float t0 = Time.realtimeSinceStartup, worst = 0f; int f0 = Time.frameCount;
            while (Time.realtimeSinceStartup - t0 < 8f) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
            float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0); meter.On = false;
            Shot("2_play"); yield return null;
            r.fuse.Use(r.cats[0]); yield return new WaitForSecondsRealtime(1.2f); Shot("3_dark"); yield return null;
            r.painter.BecomeVictim(Gag.Slip, r.cats[0]); yield return new WaitForSecondsRealtime(0.7f); Shot("4_gag"); yield return null;
            MatchStateController.Instance.DebugSetTimeRemaining(0.2f);
            yield return new WaitForSecondsRealtime(6.5f); Shot("5_finale"); yield return null;
            float guard = 0f; while (r.Phase != CatsPhase.Results && guard < 15f) { guard += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(1f); Shot("6_results"); yield return new WaitForSecondsRealtime(0.5f);
            File.WriteAllText(Path.Combine(dir, "report.txt"), "phase=" + r.Phase + " fps=" + fps.ToString("0") + " worstFrameMs=" + (worst * 1000f).ToString("0") + " errors=" + bad + " screen=" + Screen.width + "x" + Screen.height + " gpu=" + SystemInfo.graphicsDeviceName + "\n" + CatsPerf.Head() + meter.Report(x => x == "play"));
            Application.Quit();
        }
    }
}
