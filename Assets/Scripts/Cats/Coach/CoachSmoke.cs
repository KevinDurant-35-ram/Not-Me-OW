using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SixtyFun.Cats.Coach
{
    /// <summary>Self-check of a built player: 60sOfFun_Cats.exe -coachsmoke "folder". Two dummies play the practice shift, then idle in a real one to see a hint.</summary>
    public class CoachSmoke : MonoBehaviour
    {
        public static string Folder { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-coachsmoke"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; } }

        class Dummy : ICatInput
        {
            public CatCommands Next; int frame = -1; CatCommands now;
            public string DeviceName => "Тест"; public bool Connected => true; public bool HasLook => false; public string Key(CatAction a) => a == CatAction.Paw ? "ЛКМ" : a == CatAction.Use ? "E" : a == CatAction.Meow ? "Q" : "C";
            public CatCommands Read() { if (frame != Time.frameCount) { frame = Time.frameCount; now = Next; Next.pawPressed = Next.usePressed = Next.meow = false; } return now; }      // the round reads it too
        }

        IEnumerator Start()
        {
            string dir = Folder; Directory.CreateDirectory(dir); int bad = 0; string log = "";
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { bad++; File.AppendAllText(Path.Combine(dir, "errors.txt"), m + "\n" + s + "\n"); } };
            void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
            var r = CatsRound.Instance; bool seen = CatsLesson.Seen; r.Headless = true;      // nobody else may join
            Playtest.Automation = true; CatsHouse.TestDay = 0; for (int i = 0; i < 8; i++) Story.Mark(i);      // the scenes have their own check (DemoSmoke); all of this stays in memory
            yield return new WaitForSecondsRealtime(2f);
            var d = new[] { new Dummy(), new Dummy() }; bool solo = Array.IndexOf(Environment.GetCommandLineArgs(), "-solo") >= 0;
            r.Join(d[0]); if (!solo) r.Join(d[1]);
            Shot("0_join"); yield return null; r.Headless = false; r.Begin(true);
            CatsLesson.GiveUp = 14f; float diary = 0f;
            string was = ""; float since = 0f, start = Time.realtimeSinceStartup, press = 0f; bool shot = false, placed = false;
            while (r.Training && Time.realtimeSinceStartup - start < 100f)
            {
                string now = CatsLesson.Current; float t = Time.realtimeSinceStartup;
                if (now != was) { if (was != "") log += was + " " + (t - since).ToString("0.0") + " s\n"; was = now; since = t; shot = false; }
                float age = t - since;
                if (t > diary) { diary = t + 1f; var c0 = r.cats[0]; File.AppendAllText(Path.Combine(dir, "diary.txt"), now + " " + age.ToString("0") + " cat " + c0.transform.position + " offer " + c0.Paw.Current + " wall " + (CatsLesson.Wall(c0) != null ? CatsLesson.Wall(c0).zoneId + " " + CatsLesson.Wall(c0).transform.lossyScale.x.ToString("0.0") + " m" : "-") + " painter " + r.painter.State + " " + r.painter.transform.position + "\n"); }
                if (!shot && age > (now == "end" ? 0.5f : 1.3f)) { shot = true; Shot("step_" + now); }
                foreach (var c in r.cats)
                {
                    var i = d[c.slot]; i.Next.pawHeld = i.Next.useHeld = i.Next.innocent = false; if (age < 1.5f || !c.Free) continue;
                    bool tap = t > press;
                    switch (now)
                    {
                        case "run": case "tear": var z = CatsLesson.Wall(c); if (!placed && z != null) { if (c.slot == r.cats.Length - 1) placed = true; Vector3 w = CatsCoach.WallPoint(c, z) + z.Normal * 0.35f + Vector3.Cross(Vector3.up, z.Normal) * (c.slot * 0.8f - 0.4f); w.y = c.transform.position.y; c.Teleport(w, Quaternion.LookRotation(-z.Normal)); } i.Next.pawHeld = now == "tear"; break;
                        case "bluff": i.Next.innocent = true; break;
                        case "trap":
                            var g = FindAnyObjectByType<ToyGlue>(); if (c.slot != 0 || !tap) break; press = t + 1.4f;
                            if (g.CanUse(c)) { if (c.Paw.Toy == g) i.Next.usePressed = true; else { c.Teleport(g.transform.position + new Vector3(0.6f, 0.05f, 0.5f), Quaternion.LookRotation(new Vector3(-1f, 0f, -1f))); press = t + 0.4f; } } else i.Next.meow = true;
                            break;
                        case "rescue": var a = r.cats[1].CurrentAppliance; if (c.slot != 0 || a == null) break; if (c.Paw.Current != CatPaw.Offer.Rescue && tap) { press = t + 0.5f; c.Teleport(a.transform.position + a.transform.forward * 0.95f + Vector3.up * 0.05f, Quaternion.LookRotation(-a.transform.forward)); } i.Next.pawHeld = c.Paw.Current == CatPaw.Offer.Rescue; break;
                        case "steal": if (c.slot != 0 || !tap || !r.painter.RollerExposed) break; press = t + 0.4f; if (c.Paw.Current == CatPaw.Offer.Steal) i.Next.usePressed = true; else c.Teleport(r.painter.transform.position - r.painter.transform.forward * 0.9f + Vector3.up * 0.05f, r.painter.transform.rotation); break;
                    }
                }
                yield return null;
            }
            log += (r.Training ? "FAIL lesson did not end" : log == "" ? "FAIL there was no lesson, phase " + r.Phase : "ok lesson " + (Time.realtimeSinceStartup - start).ToString("0") + " s") + "\n";
            foreach (var x in d) x.Next = default;
            yield return new WaitForSecondsRealtime(CatsRound.CountdownSeconds + 5.6f); Shot("9_hint"); log += "phase " + r.Phase + "\n"; yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            CatsLesson.Seen = seen; CatsCoach.Forget(); PlayerPrefs.Save();
            File.WriteAllText(Path.Combine(dir, "report.txt"), log + "errors=" + bad + "\n");
            Application.Quit();
        }
    }
}
