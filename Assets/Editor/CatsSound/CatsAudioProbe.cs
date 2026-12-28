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
    /// Live check of the cats-mode audio: two bots play one real-time shift with the music on, and every half second the
    /// probe writes down what the band is doing (stem positions against the round clock, stem levels, cues) next to what
    /// the game is doing (phase, painter alert, blackout), plus every recast sound and every exception.
    /// Menu: Tools/60s of Fun/Cats/Audio Probe (one shift).  Command line: -executeMethod SixtyFun.EditorTools.CatsAudioProbe.RunAndQuit
    /// Report: Temp/CatsAudio/report.txt
    /// </summary>
    [InitializeOnLoad]
    public static class CatsAudioProbe
    {
        const string Flag = "CatsAudioProbe.run", QuitFlag = "CatsAudioProbe.quit", Dir = "Temp/CatsAudio/";
        static readonly StringBuilder log = new StringBuilder();
        static readonly Dictionary<string, int> recast = new Dictionary<string, int>();
        static int errors;
        static float started, pauseAt = -1f;
        static double lastSample;
        static bool paused, pauseChecked, joined, menuHeard;
        static float worstErr, maxStemSpread;
        static readonly List<SixtyFun.Cats.ICatInput> held = new List<SixtyFun.Cats.ICatInput>();
        static readonly HashSet<string> cuesHeard = new HashSet<string>();
        static readonly HashSet<string> loopsHeard = new HashSet<string>();
        static readonly Dictionary<string, float> loudest = new Dictionary<string, float>();

        static CatsAudioProbe() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Audio Probe (one shift)", priority = 130)]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[CatsAudio] stop Play Mode first"); return; }
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsAtticScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunAndQuit() { SessionState.SetBool(QuitFlag, true); Run(); }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            log.Clear(); recast.Clear(); cuesHeard.Clear(); loopsHeard.Clear(); loudest.Clear();
            errors = 0; joined = menuHeard = paused = pauseChecked = false; worstErr = maxStemSpread = 0f; pauseAt = -1f;
            started = Time.realtimeSinceStartup; lastSample = 0;
            Application.logMessageReceived += OnLog;
            var old = AudioManager.Intercept;
            log.AppendLine("intercept installed: " + (old != null) + ", external music: " + AudioManager.ExternalMusic);
            if (old != null)
                AudioManager.Intercept = (sfx, at, v, p) =>
                {
                    bool h = old(sfx, at, v, p);
                    if (h) { string k = sfx.ToString(); recast[k] = recast.TryGetValue(k, out var n) ? n + 1 : 1; }
                    return h;
                };
            EditorApplication.update += Tick;
        }

        static void OnLog(string msg, string trace, LogType t)
        {
            if (t != LogType.Exception && t != LogType.Error) return;
            if (msg.Contains("SuperProxy") || msg.Contains("NoSubscription")) return;
            errors++;
            log.AppendLine("ERROR " + msg + "\n" + trace);
        }

        static AudioSource Src(string name)
        {
            var go = GameObject.Find("CatsSound");
            if (go == null) return null;
            var t = go.transform.Find(name);
            return t != null ? t.GetComponent<AudioSource>() : null;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
            EditorApplication.QueuePlayerLoopUpdate();                  // keep the game running when the editor has no focus
            var r = CatsRound.Instance; var ms = MatchStateController.Instance;
            float now = Time.realtimeSinceStartup - started;
            if (r == null || ms == null) return;

            // watch every cue and loop that starts
            var root = GameObject.Find("CatsSound");
            if (root != null)
                foreach (var a in root.GetComponentsInChildren<AudioSource>())
                    if (a.isPlaying && a.clip != null)
                    {
                        if (a.name.StartsWith("Cue")) cuesHeard.Add(a.clip.name);
                        if (a.name.StartsWith("Loop") && a.volume > 0.01f) loopsHeard.Add(a.clip.name);
                        if (a.clip.name.StartsWith("shift_")) loudest[a.clip.name] = Mathf.Max(loudest.TryGetValue(a.clip.name, out var v) ? v : 0f, a.volume);
                    }

            if (!joined && now > 2.5f)
            {
                var menu = Src("LoopA") ?? Src("LoopB");
                menuHeard = loopsHeard.Contains("menu");
                log.AppendLine("join screen: menu loop " + (menuHeard ? "playing" : "NOT playing"));
                joined = true;
                r.Join(new CatBot(r.allCats[0], BotStyle.Cunning, 7)); r.Join(new CatBot(r.allCats[1], BotStyle.Cunning, 84)); r.Begin();
                log.AppendLine("t      phase     clock  music  err    bed  tune hunt chase  alert painter        night");
            }

            // bots keep pressing buttons, and in the pause menu those mean "restart" / "quit": the pause gets no inputs
            if (ms.Phase == MatchPhase.Playing && pauseAt < 0f && ms.Elapsed > 20f) { pauseAt = now; held.Clear(); held.AddRange(r.inputs); r.inputs.Clear(); ms.TogglePause(); }
            if (pauseAt > 0f && !pauseChecked && now > pauseAt + 0.8f)
            {
                var bed = Src("shift_bed");
                float t0 = bed != null ? bed.time : -1f;
                pauseChecked = true;
                EditorApplication.delayCall += () =>
                {
                    float t1 = bed != null ? bed.time : -1f;
                    log.AppendLine("pause: band " + (Mathf.Abs(t1 - t0) < 0.01f ? "holds" : "KEEPS PLAYING") + " (" + t0.ToString("0.000") + " -> " + t1.ToString("0.000") + ")");
                    if (MatchStateController.Instance != null && MatchStateController.Instance.Phase == MatchPhase.Paused) MatchStateController.Instance.TogglePause();
                    if (CatsRound.Instance != null) { CatsRound.Instance.inputs.AddRange(held); held.Clear(); }
                };
            }

            if (now - lastSample >= 0.5)
            {
                lastSample = now;
                var bed = Src("shift_bed");
                string Lv(string n) { var a = Src(n); return a != null && a.isPlaying ? a.volume.ToString("0.00") : "  - "; }
                float clock = ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Paused ? ms.Elapsed : -1f;
                if (ms.Phase == MatchPhase.Paused) return;
                float music = bed != null && bed.isPlaying ? bed.time : -1f;
                float err = clock >= 0f && music >= 0f ? clock - music : 0f;
                if (ms.Phase == MatchPhase.Playing && ms.TimeRemaining > 0.3f && music >= 0f && ms.Elapsed > 1f) worstErr = Mathf.Max(worstErr, Mathf.Abs(err));
                if (bed != null && bed.isPlaying)
                    foreach (var n in new[] { "shift_tune", "shift_hunt", "shift_chase" })
                    {
                        var a = Src(n);
                        if (a != null && a.isPlaying) maxStemSpread = Mathf.Max(maxStemSpread, Mathf.Abs(a.timeSamples - bed.timeSamples) / 48f);
                    }
                bool night = ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout;
                log.AppendLine(string.Format("{0,5:0.0}  {1,-9} {2,6:0.00} {3,6:0.00} {4,6:+0.00;-0.00} {5} {6} {7} {8}   {9}     {10,-14} {11}",
                    now, r.Phase, clock, music, err, Lv("shift_bed"), Lv("shift_tune"), Lv("shift_hunt"), Lv("shift_chase"), r.painter.Alert, r.painter.State, night ? "dark" : ""));
            }

            if (r.Phase == CatsPhase.Results && r.PhaseTime > 3f || now > 120f) Finish(r);
        }

        static void Finish(CatsRound r)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            var sum = new StringBuilder();
            sum.AppendLine("# Cats audio probe " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sum.AppendLine("result: " + (r.Phase == CatsPhase.Results ? "shift finished, cats " + (r.CatsWon ? "won" : "lost") + " at " + (r.FinalPercent * 100f).ToString("0") + "%" : "TIMED OUT in " + r.Phase));
            sum.AppendLine("errors: " + errors);
            sum.AppendLine("menu loop on the join screen: " + menuHeard);
            sum.AppendLine("loops heard: " + string.Join(", ", loopsHeard.OrderBy(x => x)));
            sum.AppendLine("cues heard: " + string.Join(", ", cuesHeard.OrderBy(x => x)));
            sum.AppendLine("loudest stem levels: " + string.Join(", ", loudest.OrderBy(x => x.Key).Select(x => x.Key + " " + x.Value.ToString("0.00"))));
            sum.AppendLine("worst music-vs-clock error while playing: " + worstErr.ToString("0.000") + " s");
            sum.AppendLine("worst stem spread: " + maxStemSpread.ToString("0.0") + " ms");
            sum.AppendLine("recast sounds: " + string.Join(", ", recast.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value)));
            sum.AppendLine();
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "report.txt", sum.ToString() + log);
            File.WriteAllText(Dir + "done.txt", "errors=" + errors);
            Debug.Log("[CatsAudio] probe done: " + Path.GetFullPath(Dir + "report.txt"));
            EditorApplication.ExitPlaymode();
            if (SessionState.GetBool(QuitFlag, false))
            {
                SessionState.SetBool(QuitFlag, false);
                EditorApplication.delayCall += () => EditorApplication.delayCall += () => EditorApplication.Exit(errors == 0 ? 0 : 1);
            }
        }
    }
}
