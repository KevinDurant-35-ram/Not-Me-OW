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
    /// Scouting for the gameplay trailer: what the players' own screen really shows. Split screen, HUD, painter: all the game's. Nothing is saved, the game's code is not touched.
    /// Temp/Cats/scout_args.txt: parts (shift3 shift4 ladder ride rescue toss). Output: Temp/Cats/scout/*.jpg, Temp/Cats/scout_log.txt.
    /// In "shift" the bots play a whole shift by themselves; in the others only the way to the place is shortened, then the cat's own buttons are pressed.
    /// </summary>
    [InitializeOnLoad]
    public static class GameplayScout
    {
        const string Job = "60sOfFun.GameplayScout", Dir = "Temp/Cats/", LangPref = "60sOfFun.lang"; static readonly StringBuilder log = new StringBuilder(); static int errors, langWas;
        static GameplayScout() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Gameplay Scout", priority = 191)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Scout] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir + "scout"); File.Delete(Dir + "scout_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7);
            langWas = PlayerPrefs.HasKey(LangPref) ? PlayerPrefs.GetInt(LangPref) : -1; Loc.Use(true);
            CatsBus.Did += OnDid; Mischief.Opened += OnOpened;
            PlayModeRunner.Run(Run(), () =>
            {
                CatsBus.Did -= OnDid; Mischief.Opened -= OnOpened; CatsHouse.TestDay = -1; if (langWas < 0) PlayerPrefs.DeleteKey(LangPref); else PlayerPrefs.SetInt(LangPref, langWas); PlayerPrefs.Save();
                ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "scout_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "scout_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode();
            }, 1f / 30f);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }

        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance; static MischiefLab.Pad a, b; static PlayerCat A, B;
        static float since; static string Clock => (Time.time - since).ToString("00.0") + "s " + (MS.GlobalProgress * 100f).ToString("00") + "% ";
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "scout_log.txt", log.ToString()); }
        static void OnDid(Feat f, PlayerCat c, float n) { if (f != Feat.Damage) Say(Clock + "  " + f + " by " + (c != null ? c.slot.ToString() : "-")); }
        static void OnOpened(Trick t) => Say(Clock + "  WINDOW " + t);
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * 30f && !f(); i++) yield return null; }
        static void Shot(string name) => CatsLab.Shot("scout/" + name, 1280, 720);
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }

        static IEnumerator Begin(int day)
        {
            CatsHouse.TestDay = day; R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); R.Join(b); R.Begin(); yield return null; yield return null; yield return null; A = R.cats[0]; B = R.cats[1]; since = Time.time;
        }
        static IEnumerator Working() { yield return Until(() => P.State == PainterState.Work && P.work.Working, 14f); }

        static IEnumerator Shift(int day, int seed)
        {
            string n = "shift" + (day + 1); CatsHouse.TestDay = day; R.inputs.Clear(); UnityEngine.Random.InitState(seed); R.Join(new CatBot(R.allCats[0], BotStyle.Cunning, seed)); R.Join(new CatBot(R.allCats[1], BotStyle.Cunning, seed + 77)); R.Begin(); yield return null; yield return null; since = Time.time;
            Say("== " + n); int i = 0; float next = 0.5f; var st = P.State;
            while (MS.Phase == MatchPhase.Playing)
            {
                if (P.State != st) { st = P.State; Say(Clock + "-> " + st); }
                if (Time.time - since > next) { next += 1.25f; Shot(n + "_" + (i++).ToString("000")); }
                yield return null;
            }
            Say("END " + (R.FinalPercent * 100f).ToString("0") + "% catsWon " + R.CatsWon + " catches " + P.Catches);
        }

        static IEnumerator Run()
        {
            string only = File.Exists(Dir + "scout_args.txt") ? File.ReadAllText(Dir + "scout_args.txt") : ""; bool Do(string x) => only.Contains(x); yield return W(0.4f); CatPaw.OneButton = false;
            if (Do("ladder"))
            {
                yield return Begin(3); Say("== ladder, two cats"); var l = BigPranks.Instance.Ladder; P.body.Teleport(new Vector3(5.4f, 0f, 1.4f), Quaternion.identity); MS.DebugSetTimeRemaining(MS.Duration - 13f); yield return Until(() => P.UpThere, 16f); yield return W(0.8f);
                for (int i = 0; i < 2; i++) Put(R.cats[i], l.Point + new Vector3(0.45f, -0.22f, i * 0.3f - 0.1f), Vector3.left); yield return W(0.4f); a.Next.useHeld = b.Next.useHeld = true;
                for (int i = 0; i < 8 && !l.Done; i++) { yield return W(0.9f); Shot("ladder_" + i); } a.Next = b.Next = default; yield return W(0.6f); Shot("ladder_end");
            }
            if (Do("ride"))
            {
                yield return Begin(4); Say("== ride, the friend tears"); yield return Working(); while (P.work.OnFloor) { yield return W(0.3f); yield return Working(); }
                Vector3 beside = P.transform.position - P.transform.forward * 1.6f + P.transform.right * 1.2f; if (P.body.Sample(beside, 0.4f, out var on)) Put(B, on, P.transform.position - on);
                for (int k = 0; k < 4 && !A.Riding; k++) { A.Teleport(P.body.Head.position + Vector3.up * 0.8f, P.transform.rotation); yield return Until(() => A.Riding, 0.8f); } Say("riding " + A.Riding);
                b.Next.pawHeld = true; for (int i = 0; i < 9; i++) { a.Next.move = i < 5 ? Vector2.up : Vector2.right; yield return W(0.7f); Shot("ride_" + i); } a.Next = b.Next = default;
            }
            if (Do("rescue"))
            {
                yield return Begin(2); Say("== taped in, the friend tears"); var V = Revenge.Instance; Vector3 at = new Vector3(1.6f, 3.06f, -1.2f); P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); Put(A, at + Vector3.right * 1.3f, Vector3.right); Put(B, new Vector3(-3f, 3.06f, -1f), Vector3.right); V.Force = Vow.Film; A.GuiltUntil = Time.time + 9f;
                foreach (var z in RenovationZone.All) if (z.WorldBounds.max.y < 3.1f) z.DebugCompleteAll(); bool put = false; int i = 0; float next = 0f, limit = Time.time + 26f, free = 0f;
                while (Time.time < limit) { if (!put && V.Closed) { put = true; Put(B, CatsConfig.I.filmAt + Vector3.forward * 0.55f, Vector3.back); b.Next.pawHeld = true; } if (put && V.Prisoner == null && free == 0f) { free = Time.time; Say("free"); b.Next = default; } if (free > 0f && Time.time - free > 1.6f) break; if (Time.time > next) { next = Time.time + 0.9f; Shot("rescue_" + (i++).ToString("00")); } yield return null; }
            }
            if (Do("toss"))
            {
                yield return Begin(3); Say("== the bucket from cat to cat"); var H = CatsHouse.Instance; yield return Until(() => H.Loot != null && H.Loot.State == CatLoot.Where.Floor, 14f); var c = H.Loot; Vector3 off = Vector3.zero; foreach (var d in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }) if (off == Vector3.zero && P.body.Sample(c.transform.position + d * 0.6f, 0.15f, out _)) off = d * 0.6f;
                Put(A, c.transform.position + off, -off); Put(B, c.transform.position + off + new Vector3(-3f, 0f, 0f), Vector3.right); yield return W(0.4f); Say("offer " + A.Paw.Current); a.Next.usePressed = true; yield return W(0.7f); Shot("toss_0"); a.Next.usePressed = true; for (int i = 1; i < 6; i++) { yield return W(0.14f); Shot("toss_" + i); }
                yield return W(0.5f); Shot("toss_6"); Say("now with " + (c.Holder != null ? c.Holder.slot.ToString() : "nobody"));
            }
            if (Do("shift4")) yield return Shift(3, 21);
            if (Do("shift3")) yield return Shift(2, 34);
        }
    }
}
