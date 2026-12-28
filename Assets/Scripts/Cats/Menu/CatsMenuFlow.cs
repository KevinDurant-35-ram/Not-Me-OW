using System;
using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>Menu to flat and back: one charcoal roller stroke covers the screen while the other scene loads. On the way into the flat there is work to do, so a picture with a strip of progress (CatsLoading) stands behind the stroke. Lives through the load.</summary>
    public class CatsMenuFlow : MonoBehaviour
    {
        public const string MenuScene = "60sOfFun_Cats_Menu", FlatScene = "60sOfFun_Cats_RetroFlat_A";
        const float SweepIn = 0.28f, SweepOut = 0.32f;
        const int Rows = 9;

        /// <summary>The curtain still covers the screen: nobody may read a press as an answer to the next screen.</summary>
        public static bool Busy { get; private set; }
        /// <summary>Whoever pressed "Play" joins first.</summary>
        public static ICatInput First;
        static bool skip;

        RectTransform[] rows;
        // where the strip stands after each stage, from measured seconds of a first start: what can be done before the scene, reading it, waking it up (one long frame, Unity cannot cut it), the rest
        const float Before = 0.08f, Read = 0.14f, Wake = 0.65f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Busy = false; First = null; skip = false; booted = false; }
        static bool booted;
        /// <summary>The first menu after the start of the game: shaders first. The editor and the web do without, a browser would load the flat twice.</summary>
        public static bool NeedsBoot => !booted && !Smoke && !Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer && !CatsPerf.Has("-nowarm");

        /// <summary>Start of the game: the flat is opened behind the picture, everything a shift can show is drawn once, and then the menu comes. After that a shift needs only the short stroke.</summary>
        public static void Boot()
        {
            booted = Busy = true; var go = new GameObject("CatsBoot"); DontDestroyOnLoad(go); var f = go.AddComponent<CatsMenuFlow>(); f.Build(); f.StartCoroutine(f.RunBoot());
        }

        IEnumerator RunBoot()
        {
            // where the strip stands after each stage, from measured seconds
            const float Code = 0.2f, Read = 0.3f, Wake = 0.48f, Draw = 0.92f; float t0 = Time.realtimeSinceStartup; var calm = Application.backgroundLoadingPriority; Application.backgroundLoadingPriority = ThreadPriority.High;
            foreach (var r in rows) r.anchorMax = new Vector2(1f, r.anchorMax.y);
            CatsLoading.Ask(); var wait = CatsLoading.Make(transform); wait.Say(Loc.T("Открываем квартиру")); wait.Set(0f, 0.05f); StartCoroutine(wait.Show(true, 0.15f)); while (!wait.Ready && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            yield return CatsWarmup.Before((done, then) => wait.Set(done * Code, then * Code)); float t1 = Time.realtimeSinceStartup;
            var op = SceneManager.LoadSceneAsync(FlatScene); op.allowSceneActivation = false; while (op.progress < 0.9f) { wait.Set(Mathf.Lerp(Code, Read, op.progress / 0.9f), Read); yield return null; }
            wait.Set(Read, Wake); yield return null; float loud = AudioListener.volume; AudioListener.volume = 0f;                    // nobody should hear a flat being torn down
            CatsPerf.Slice(true); op.allowSceneActivation = true; while (!op.isDone) yield return null; yield return null; yield return null; CatsPerf.Slice(false); float t2 = Time.realtimeSinceStartup;
            yield return CatsWarmup.After((done, then) => wait.Set(Mathf.Lerp(Wake, Draw, done), Mathf.Lerp(Wake, Draw, then)), wait.Say, true); float t3 = Time.realtimeSinceStartup; wait.Say(Loc.T("Готово!"));
            if (CatsScore.Instance != null) CatsScore.Instance.HandOverMenuLoop();
            wait.Set(Draw, 1f); op = SceneManager.LoadSceneAsync(MenuScene); while (!op.isDone) yield return null; yield return null; yield return null;
            wait.Set(1f, 1f); while (!wait.Full) yield return null; Application.backgroundLoadingPriority = calm;
            float end = Time.realtimeSinceStartup; Debug.Log("[Cats] boot s: picture and code " + (t1 - t0).ToString("0.00") + " flat " + (t2 - t1).ToString("0.00") + " shaders " + (t3 - t2).ToString("0.00") + " menu " + (end - t3).ToString("0.00") + " all " + (end - t0).ToString("0.00") + ", since the process started " + end.ToString("0.00"));
            foreach (var r in rows) r.gameObject.SetActive(false); AudioListener.volume = loud; yield return wait.Show(false, 0.2f); Busy = false; Destroy(gameObject);
        }

        public static bool Smoke => Array.IndexOf(Environment.GetCommandLineArgs(), "-smoke") >= 0 || Coach.CoachSmoke.Folder != null;

        public static void ToFlat(ICatInput first, float lead) { First = first; Go(FlatScene, lead); }
        public static void ToMenu() { First = null; Go(MenuScene, 0f); }
        public static void Skip() => skip = true;

        static void Go(string scene, float lead)
        {
            if (Busy) return;
            if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError("[Cats] scene is not in the build list: " + scene); return; }
            Busy = true; skip = false;
            var go = new GameObject("CatsCurtain"); DontDestroyOnLoad(go);
            var f = go.AddComponent<CatsMenuFlow>(); f.Build(); f.StartCoroutine(f.Run(scene, lead));
        }

        void Build()
        {
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600f, 900f); s.matchWidthOrHeight = 0.5f;
            rows = new RectTransform[Rows];
            for (int i = 0; i < Rows; i++)
            {
                rows[i] = CatsUi.Fill(transform, "Stroke" + i, new Vector2(0f, i / (float)Rows), new Vector2(0f, (i + 1f) / Rows));
                rows[i].offsetMin = new Vector2(0f, -1f); rows[i].offsetMax = new Vector2(0f, 1f);
                rows[i].gameObject.AddComponent<Image>().color = CatsUi.Charcoal;
            }
        }

        /// <summary>k 0..1 of the way; the rows are not level, like the edge of a roller stroke.</summary>
        static float Edge(float k, int row)
        {
            float lag = 0.16f * Mathf.Abs(Mathf.Sin(row * 2.4f + 0.7f));
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.16f - lag));
        }

        static float Dt => Mathf.Min(Time.unscaledDeltaTime, 0.05f);           // the frame after a load is long

        /// <summary>Runs while the menu still says goodbye.</summary>
        IEnumerator Prepare(Action<float> at, Action end) { yield return CatsWarmup.Before((done, then) => at(done)); end(); }

        IEnumerator Run(string scene, float lead)
        {
            bool work = scene == FlatScene && !CatsWarmup.Ready;                   // the graphics level was changed, or there was no boot: the picture and the strip come back
            if (work) CatsLoading.Ask();
            float ready = 0f; bool prepared = !work; if (!prepared) StartCoroutine(Prepare(x => ready = x, () => prepared = true));
            var op = SceneManager.LoadSceneAsync(scene); op.allowSceneActivation = false;
            for (float t = 0f; t < lead && !skip; t += Dt) yield return null;
            for (float t = 0f; t < 1f; t += Dt / (skip ? 0.1f : SweepIn))
            {
                for (int i = 0; i < Rows; i++) rows[i].anchorMax = new Vector2(Edge(t, i), rows[i].anchorMax.y);
                yield return null;
            }
            for (int i = 0; i < Rows; i++) rows[i].anchorMax = new Vector2(1f, rows[i].anchorMax.y);
            yield return null;
            float t0 = Time.realtimeSinceStartup, tRead = t0, tWake = t0; CatsLoading wait = null; var calm = Application.backgroundLoadingPriority;
            if (work)
            {
                Application.backgroundLoadingPriority = ThreadPriority.High; wait = CatsLoading.Make(transform); wait.Set(0f, Before); StartCoroutine(wait.Show(true, 0.15f));
                while (!prepared) { wait.Set(ready * Before, Before); yield return null; }
            }
            while (op.progress < 0.9f) { if (wait != null) wait.Set(Mathf.Lerp(Before, Read, op.progress / 0.9f), Read); yield return null; }
            if (wait != null) { wait.Set(Read, Wake); while (!wait.Ready && Time.realtimeSinceStartup - t0 < 1.5f) yield return null; yield return null; tRead = Time.realtimeSinceStartup; }       // the long frame must find the picture on the screen
            if (CatsScore.Instance != null) CatsScore.Instance.HandOverMenuLoop();
            CatsPerf.Slice(true); op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null; yield return null;
            if (wait != null)
            {
                CatsPerf.Slice(false); Application.backgroundLoadingPriority = calm; tWake = Time.realtimeSinceStartup; wait.Set(Wake, Wake + 0.05f);
                yield return CatsWarmup.After((done, then) => wait.Set(Mathf.Lerp(Wake, 1f, done), Mathf.Lerp(Wake, 1f, then)), wait.Say); wait.Say("");
                wait.Set(1f, 1f); while (!wait.Full) yield return null;
                float end = Time.realtimeSinceStartup; Debug.Log("[Cats] loading s: read " + (tRead - t0).ToString("0.00") + " wake " + (tWake - tRead).ToString("0.00") + " warm-up " + (end - tWake).ToString("0.00") + " all " + (end - t0).ToString("0.00"));
                yield return wait.Show(false, 0.1f); Destroy(wait.gameObject);
            }
            Busy = false;
            for (float t = 0f; t < 1f; t += Dt / SweepOut)
            {
                for (int i = 0; i < Rows; i++) rows[i].anchorMin = new Vector2(Edge(t, i), rows[i].anchorMin.y);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
