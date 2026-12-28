using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using SixtyFun.Cats.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// One shift in English through the players' own cameras: join screen, play, pause with a switch to Russian and back, results. Lists lines without a translation, errors and every paper sound that was heard.
    /// Pictures Temp/Cats/lang_*.jpg, report Temp/Cats/lang_report.txt. The language of the user is put back at the end.
    /// </summary>
    [InitializeOnLoad]
    public static class LangPaperLab
    {
        const string Job = "60sOfFun.LangLab", Tmp = "Temp/Cats/", Pref = "60sOfFun.lang"; static readonly StringBuilder log = new StringBuilder(); static int errors, had; static readonly Dictionary<string, int> heard = new Dictionary<string, int>();
        static LangPaperLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - English Shift", priority = 193)] public static void Go() => Launch("shift", SixtySecondsPrototypeBuilder.CatsAtticScenePath);
        [MenuItem("Tools/60s of Fun/Cats/Lab - English Menu", priority = 193)] public static void GoMenu() => Launch("menu", SixtySecondsPrototypeBuilder.CatsMenuScenePath);
        [MenuItem("Tools/60s of Fun/Cats/Lab - Paper Close Up", priority = 193)] public static void GoPaper() => Launch("paper", SixtySecondsPrototypeBuilder.CatsAtticScenePath);

        static void Launch(string job, string scene)
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty) { Debug.LogWarning("[Lang] stop Play Mode and save first"); return; }
            if (EditorSceneManager.GetActiveScene().path != scene) EditorSceneManager.OpenScene(scene);
            Directory.CreateDirectory(Tmp); File.Delete(Tmp + "lang_report.txt"); SessionState.SetString(Job, job); SessionState.SetInt(Job + ".had", PlayerPrefs.HasKey(Pref) ? PlayerPrefs.GetInt(Pref) : -1); PlayerPrefs.SetInt(Pref, 1); EditorApplication.EnterPlaymode();
        }

        class Actor : ICatInput
        {
            readonly CatBot bot; readonly ICatInput face; public Actor(PlayerCat c, BotStyle s, int seed, ICatInput f) { bot = new CatBot(c, s, seed); face = f; }
            public CatCommands Read() => bot.Read(); public string Key(CatAction a) => face.Key(a); public string DeviceName => face.DeviceName; public bool Connected => true; public bool HasLook => false;
        }
        /// <summary>Stands and holds the paw: the plainest scratching there is.</summary>
        class Holder : ICatInput
        {
            public CatCommands now; public CatCommands Read() => now; public string Key(CatAction a) => ""; public string DeviceName => ""; public bool Connected => true; public bool HasLook => false;
        }

        static void Heard(string set) => heard[set] = heard.TryGetValue(set, out var k) ? k + 1 : 1;

        static IEnumerator Shift()
        {
            var r = CatsRound.Instance; r.Headless = false; yield return new PlayModeRunner.WaitSeconds(0.4f); CatsLab.Shot("lang_00_join_empty");
            r.Join(new Actor(r.allCats[0], BotStyle.Cunning, 7, new KeyboardMouseInput())); r.Join(new Actor(r.allCats[1], BotStyle.TearAndRun, 84, new ArrowsInput())); yield return new PlayModeRunner.WaitSeconds(0.2f); CatsLab.Shot("lang_01_join"); r.Begin();
            for (int i = 0; i < 400 && r.Phase != CatsPhase.Playing; i++) { if (i == 60) CatsLab.Shot("lang_02_count"); yield return null; }
            var ms = MatchStateController.Instance; bool paused = false; float next = 1.5f; int n = 0; int scares = 0;
            while (r.Phase == CatsPhase.Playing)
            {
                yield return null;
                if (ms.Elapsed > next) { next += 2.4f; CatsLab.Shot("lang_1" + (n++).ToString("00")); }
                if (scares < 2 && r.cats.Any(c => CatchScene.Of(c) != null && CatchScene.Of(c).Roaring)) { scares++; yield return new PlayModeRunner.WaitSeconds(0.2f); CatsLab.Shot("lang_scare" + scares); yield return new PlayModeRunner.WaitSeconds(1f); }
                if (!paused && ms.Elapsed > 22f)
                {
                    paused = true; var keep = r.inputs.ToList(); r.inputs.Clear(); ms.TogglePause(); yield return new PlayModeRunner.WaitSeconds(0.6f); CatsLab.Shot("lang_p1_main"); CatsPause.Instance.Preview(2); yield return new PlayModeRunner.WaitSeconds(0.4f); CatsLab.Shot("lang_p2_settings");
                    Loc.Use(false); yield return new PlayModeRunner.WaitSeconds(0.2f); CatsLab.Shot("lang_p3_settings_ru"); CatsPause.Instance.Preview(0); yield return new PlayModeRunner.WaitSeconds(0.3f); CatsLab.Shot("lang_p4_main_ru");
                    Loc.Use(true); yield return new PlayModeRunner.WaitSeconds(0.2f); CatsPause.Instance.Preview(1); yield return new PlayModeRunner.WaitSeconds(0.3f); CatsLab.Shot("lang_p5_controls"); ms.TogglePause(); r.inputs.AddRange(keep); yield return null;
                }
            }
            for (int i = 0; i < 1500 && r.Phase != CatsPhase.Results; i++) { if (i % 150 == 149) CatsLab.Shot("lang_4" + i / 150); yield return null; }
            yield return new PlayModeRunner.WaitSeconds(1.5f); CatsLab.Shot("lang_5_results");
        }

        static IEnumerator Menu()
        {
            yield return new PlayModeRunner.WaitSeconds(1.5f); CatsLab.Shot("lang_m1"); var m = Object.FindAnyObjectByType<CatsMenu>(); var enter = typeof(CatsMenu).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var p in new[] { CatsMenu.Page.HowTo, CatsMenu.Page.Settings, CatsMenu.Page.Quit }) { enter.Invoke(m, new object[] { p }); yield return new PlayModeRunner.WaitSeconds(0.5f); CatsLab.Shot("lang_m_" + p); }
            enter.Invoke(m, new object[] { CatsMenu.Page.Settings }); yield return new PlayModeRunner.WaitSeconds(0.3f); var row = Object.FindObjectsByType<MenuLine>(FindObjectsSortMode.None).First(l => l.name.StartsWith("Язык")); ((UnityEngine.UI.Button)row.target).onClick.Invoke();
            yield return new PlayModeRunner.WaitSeconds(0.3f); CatsLab.Shot("lang_m_Settings_ru"); log.AppendLine("the row switched to Russian: " + !Loc.En);
        }

        /// <summary>One cat at the living room wall, camera from the side: rake, leap, slide, then a run along the wall.</summary>
        static IEnumerator Paper()
        {
            var r = CatsRound.Instance; r.Headless = true; var h = new Holder(); r.Join(h); r.Begin(); for (int i = 0; i < 400 && r.Phase != CatsPhase.Playing; i++) yield return null;
            var cat = r.cats[0]; var zone = Object.FindObjectsByType<RenovationZone>(FindObjectsSortMode.None).First(z => !z.IsFloor && z.room == RoomId.Living); zone.DebugCompleteAll(); r.painter.Script(true); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity);
            var t = zone.transform; Vector3 n = zone.Normal, u = Vector3.Cross(n, Vector3.up); Vector3 at = t.position + n * 0.35f - u * 0.4f; at.y = zone.WorldBounds.min.y + 0.05f; cat.Teleport(at, Quaternion.LookRotation(-n)); for (int i = 0; i < 20; i++) yield return null;
            var cam = new GameObject("Eye").AddComponent<Camera>(); cam.depth = 90f; cam.fieldOfView = 48f; HouseLamps.Focus = at; int k = 0; h.now.pawHeld = true; h.now.pawPressed = true;
            for (int i = 0; i < 430; i++) { if (i == 330) { zone.ResetForRound(true); zone.DebugCompleteAll(); Wreckage.Instance.ResetForRound(true); cat.Teleport(at - u * 1.6f, Quaternion.LookRotation(u)); } h.now.move = i > 332 ? Vector2.up : Vector2.zero; Aim(cam, cat, n, u); yield return null; h.now.pawPressed = false; if (i % 9 == 0) CatsLab.Shot("paper_" + (k++).ToString("00"), 960, 540); }
            var floor = Object.FindObjectsByType<RenovationZone>(FindObjectsSortMode.None).First(z => z.IsFloor && z.room == RoomId.Dining); floor.DebugCompleteAll(); Vector3 mid = floor.WorldBounds.center + new Vector3(2.2f, 0f, -1.2f); mid.y = floor.WorldBounds.max.y + 0.05f; h.now = default; cat.Teleport(mid, Quaternion.identity); for (int i = 0; i < 15; i++) yield return null;
            h.now.pawHeld = true; for (int i = 0; i < 80; i++) { Aim(cam, cat, Vector3.back, Vector3.right); yield return null; if (i % 16 == 15) CatsLab.Shot("paper_dig" + i / 16, 960, 540); }
            log.AppendLine("zone damage " + zone.Damage.ToString("0.00"));
        }
        static void Aim(Camera cam, PlayerCat cat, Vector3 n, Vector3 u) { Vector3 look = cat.transform.position + Vector3.up * 0.75f; cam.transform.position = look + n * 1.7f + u * 1.5f + Vector3.up * 0.35f; cam.transform.LookAt(look); }

        static void OnPlay(PlayModeStateChange s)
        {
            string job = SessionState.GetString(Job, ""); if (s != PlayModeStateChange.EnteredPlayMode || job == "") return;
            SessionState.SetString(Job, ""); log.Clear(); heard.Clear(); errors = 0; had = SessionState.GetInt(Job + ".had", -1); ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; AudioListener.volume = 0f; SixtyFun.Cats.Sound.CatsClips.Taken = Heard; Random.InitState(5);
            PlayModeRunner.Run(job == "menu" ? Menu() : job == "paper" ? Paper() : Shift(), () =>
            {
                HouseLamps.Focus = null; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; if (had < 0) PlayerPrefs.DeleteKey(Pref); else PlayerPrefs.SetInt(Pref, had); PlayerPrefs.Save();
                File.WriteAllText(Tmp + "lang_report.txt", "errors " + errors + "\n" + log + "heard: " + string.Join(", ", heard.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value))); EditorApplication.ExitPlaymode();
            });
        }
        static void OnLog(string m, string stack, LogType t)
        {
            if (m.StartsWith("[Loc]")) log.AppendLine(m);
            if ((t == LogType.Error || t == LogType.Exception || t == LogType.Assert) && !m.Contains("SuperProxy") && !m.Contains("NoSubscription")) { errors++; if (errors < 8) log.AppendLine("ERROR " + m + "\n" + stack); }
        }
    }
}
