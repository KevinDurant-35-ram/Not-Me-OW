using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using SixtyFun.Cats.Coach;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The guided first shift, played by somebody who does what the cards say. Temp/Cats/guide_args.txt: solo duo early (steals at once) later (hints of shift 4), en. Output: Temp/Cats/guide_log.txt, guide/*.jpg. The player's story and hints are put back.
    /// </summary>
    [InitializeOnLoad]
    public static class GuideLab
    {
        const string Job = "60sOfFun.GuideLab", Dir = "Temp/Cats/"; static readonly StringBuilder log = new StringBuilder(); static int errors; static string[] keys; static int[] had; static bool wasEn;
        static GuideLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Guide", priority = 131)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Guide] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir + "guide"); File.Delete(Dir + "guide_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; wasEn = Loc.En; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7);
            keys = Enum.GetNames(typeof(CatsCoach.Topic)).Select(t => "60sOfFun.coach." + t).ToArray(); had = keys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : -1).ToArray(); foreach (var k in keys) PlayerPrefs.DeleteKey(k);
            PlayModeRunner.Run(Run(), () => { for (int i = 0; i < keys.Length; i++) if (had[i] < 0) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetInt(keys[i], had[i]); PlayerPrefs.Save(); Loc.Use(wasEn); CatsHouse.TestDay = -1; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "guide_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "guide_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "guide_log.txt", log.ToString()); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("Token refresh") || m.Contains("connection.state") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }

        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static CatsHouse H => CatsHouse.Instance; static MatchStateController MS => MatchStateController.Instance; static MischiefLab.Pad[] pad;
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * 30f && !f(); i++) yield return null; }
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }
        static IEnumerator Begin(int day, bool two, bool taught) { CatsHouse.TestDay = day; CatsGuide.Taught = taught; R.Headless = false; R.inputs.Clear(); pad = new[] { new MischiefLab.Pad(), new MischiefLab.Pad() }; R.Join(pad[0]); if (two) R.Join(pad[1]); R.Begin(); yield return Until(() => R.Phase == CatsPhase.Playing, 9f); }
        static void AtWall(PlayerCat c, int slot) { var z = CatsCoach.NearestWall(c, 0.2f); if (z == null) return; if (!c.Paw.Scratching && z.DistanceTo(c.transform.position + Vector3.up * 0.28f) > 0.55f) { Vector3 w = CatsCoach.WallPoint(c, z) + z.Normal * 0.35f + Vector3.Cross(Vector3.up, z.Normal) * (R.cats.Length > 1 ? slot * 0.8f - 0.4f : 0f); w.y = c.transform.position.y; Put(c, w, -z.Normal); } pad[slot].Next.pawHeld = true; }

        static IEnumerator Run()
        {
            string args = File.Exists(Dir + "guide_args.txt") ? File.ReadAllText(Dir + "guide_args.txt") : "solo"; Loc.Use(args.Contains("en")); for (int i = 0; i < 8; i++) Story.Mark(i); yield return W(0.4f); CatPaw.OneButton = false; var G = CatsGuide.Instance;
            foreach (var what in new[] { "solo", "duo", "early" }) if (args.Contains(what))
            {
                bool two = what == "duo", early = what == "early"; yield return Begin(0, two, false); float t0 = Time.time, beatAt = t0; var was = CatsGuide.Beat.Off; string line = ""; int n = 0; bool shot = false; float press = 0f, haul = 0f; Say(what + ": guide " + CatsGuide.Busy + ", held " + CatsHouse.Held + ", calls " + CatsHouse.Calls);
                while (Time.time - t0 < 110f && R.Phase == CatsPhase.Playing)
                {
                    if (G.Now != was) { if (was != CatsGuide.Beat.Off) line += was + " " + (Time.time - beatAt).ToString("0.0") + "  "; was = G.Now; beatAt = Time.time; shot = false; if (was == CatsGuide.Beat.Off) break; }
                    float age = Time.time - beatAt; if (!shot && age > 0.9f) { shot = true; CatsLab.Shot("guide/" + what + "_" + n++ + "_" + was); }
                    for (int i = 0; i < R.cats.Length; i++)
                    {
                        var c = R.cats[i]; pad[i].Next.pawHeld = false; pad[i].Next.move = Vector2.zero; if (!c.Free || age < 1.6f && !early) continue; bool tap = Time.time > press;
                        bool thief = !H.Home && H.Loot != null && (early && was != CatsGuide.Beat.Prank || (was == CatsGuide.Beat.Theft || was == CatsGuide.Beat.Window && two && i == 1)) && i == R.cats.Length - 1;
                        if (thief && c.Paw.Loot != null) { if (haul == 0f) { haul = Time.time; CatsLab.Shot("guide/" + what + "_" + n++ + "_haul"); Put(c, H.HomeAt + Vector3.back * 0.75f, Vector3.forward); } pad[i].Next.move = Vector2.up; continue; }
                        if (thief && H.Loot.State == CatLoot.Where.Floor && (early || CatsHouse.Calls)) { if (!tap) continue; press = Time.time + 0.6f; if (c.Paw.Toy is LootToy) { CatsLab.Shot("guide/" + what + "_" + n++ + "_grab"); pad[i].Next.usePressed = true; } else { Vector3 at = H.Loot.transform.position; foreach (var d in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }) if (P.body.Sample(at + d * 0.6f, 0.15f, out _)) { Put(c, at + d * 0.6f, -d); break; } } continue; }
                        if (was == CatsGuide.Beat.Prank && i == 0 && P.State != PainterState.Answer) { var bell = Mischief.Instance.Bell; if (!tap) continue; press = Time.time + 0.6f; if (c.Paw.Toy == bell) pad[i].Next.usePressed = true; else Put(c, new Vector3(bell.Point.x, 0f, bell.Point.z) + bell.transform.forward * 0.42f, -bell.transform.forward); continue; }
                        AtWall(c, i);
                    }
                    yield return null;
                }
                Say("  " + line + "all " + (Time.time - t0).ToString("0.0") + " s; home " + H.Home + ", clock " + MS.TimeRemaining.ToString("0") + ", repair " + (MS.GlobalProgress * 100f).ToString("0") + "%, caught " + P.Catches + ", taught " + CatsGuide.Taught + ", now " + G.Now); foreach (var p in pad) p.Next = default; yield return W(1.2f); CatsLab.Shot("guide/" + what + "_" + n + "_after");
            }
            if (args.Contains("later"))
            {   // a player who stands about in shift 4: which pranks are suggested, one after another
                yield return Begin(3, false, true); string seen = ""; var A = R.cats[0]; float t0 = Time.time; string last = ""; int n = 0; Put(A, new Vector3(-6f, 0.02f, 0.6f), Vector3.right);
                while (Time.time - t0 < 42f && R.Phase == CatsPhase.Playing)
                {
                    foreach (var z in RenovationZone.All) if (Time.frameCount % 60 == 0) z.ResetForRound(true); string now = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Where(x => x.transform.parent != null && x.GetComponentInParent<RectTransform>() != null && Path_(x.transform).Contains("Card")).Select(x => x.text).FirstOrDefault(x => x.Length > 4) ?? "";
                    if (now != last) { last = now; if (now != "") { seen += "\n    " + (Time.time - t0).ToString("0.0") + " " + now + " (he " + P.State + ")"; CatsLab.Shot("guide/later_" + n++); } } if (Time.time - t0 > 14f && Time.time - t0 < 14.05f) { Mischief.Instance.Landed(Trick.Bell, A); } if (Time.time - t0 > 24f && Time.time - t0 < 24.05f) { Mischief.Instance.Landed(Trick.Bell, A); } yield return null;
                }
                Say("later:" + seen);
            }
            R.Headless = true;
        }
        static string Path_(Transform t) { string s = ""; for (; t != null; t = t.parent) s += t.name + "/"; return s; }
    }
}
