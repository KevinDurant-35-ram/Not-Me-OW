using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// The picture before the game, while the shaders are made ready (and before a shift if that has to be done again), with a strip of wallpaper that a paw tears off as the work gets done. The strip only moves for finished work (CatsMenuFlow says how much),
    /// never goes back and is bare exactly when the shift is ready. One picture is in memory at a time and leaves with the screen.
    /// </summary>
    public class CatsLoading : MonoBehaviour
    {
        /// <summary>Pictures in Resources/Loading, made by "Shop - Ten Pictures" with 11, 12 and 13 in shop_args.txt.</summary>
        const int Arts = 3; const float Wide = 860f, High = 46f;
        static readonly string[] Hints = { "Ищи, чем занять маляра. Пока он занят, громи!", "Попался? Друг может тебя вытащить.", "Сделай невинный вид, и маляр засомневается." };
        static int next = -1, now; static ResourceRequest asked;
        /// <summary>Before the scene is asked for: Unity reads in order, and a scene that waits for its turn holds up everything behind it.</summary>
        public static void Ask() { if (next < 0) next = Random.Range(0, Arts); now = next; next = (next + 1) % Arts; asked = Resources.LoadAsync<Texture2D>("Loading/Load_" + (now + 1)); }
        static readonly Vector2 BC = new Vector2(0.5f, 0f), MC = new Vector2(0.5f, 0.5f), ML = new Vector2(0f, 0.5f);

        CanvasGroup group; RawImage art; AspectRatioFitter fit; RectTransform paper, tear, paw; Text say; ResourceRequest ask; Texture2D shownArt; float shown, goal, ahead, swipe;

        public static CatsLoading Make(Transform parent)
        {
            var root = CatsUi.Fill(parent, "Loading", Vector2.zero, Vector2.one); var l = root.gameObject.AddComponent<CatsLoading>(); l.Build(root); return l;
        }

        void Build(RectTransform root)
        {
            if (asked == null) Ask(); int n = now;
            group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            CatsUi.Img(CatsUi.Fill(root, "Back", Vector2.zero, Vector2.one), null, CatsUi.Charcoal);
            var a = CatsUi.Rect(root, "Art", MC, MC, Vector2.zero, Vector2.zero); art = a.gameObject.AddComponent<RawImage>(); art.raycastTarget = false; art.color = Color.clear;
            fit = a.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;      // covers a wide screen too, the edges go
            ask = asked; asked = null; Picture();

            var bar = CatsUi.Rect(root, "Strip", BC, BC, new Vector2(0f, 44f), new Vector2(Wide, High));
            var rim = CatsUi.Img(CatsUi.Fill(bar, "Rim", Vector2.zero, Vector2.one), null, CatsUi.Charcoal); rim.rectTransform.offsetMin = new Vector2(-4f, -4f); rim.rectTransform.offsetMax = new Vector2(4f, 4f);
            var raw = CatsUi.Img(CatsUi.Fill(bar, "Raw", Vector2.zero, Vector2.one), "ui_raw", Color.white); raw.type = Image.Type.Tiled; raw.pixelsPerUnitMultiplier = 1.5f;
            // the window moves and the paper in it stands still, so the pattern does not slide
            paper = CatsUi.Fill(bar, "Window", Vector2.zero, Vector2.one); paper.gameObject.AddComponent<RectMask2D>();
            var p = CatsUi.Img(CatsUi.Rect(paper, "Paper", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(Wide, High)), "ui_paper", Color.white); p.type = Image.Type.Tiled; p.pixelsPerUnitMultiplier = 1.5f;
            tear = CatsUi.Rect(bar, "Tear", ML, ML, Vector2.zero, new Vector2(16f, High)); CatsUi.Img(tear, "ui_tear", Color.white).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            paw = CatsUi.Rect(bar, "Paw", ML, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(66f, 132f)); CatsUi.Img(paw, "ui_catpaw", CatsUi.Amber);

            say = CatsUi.Label(bar, "", CatsUi.Body, CatsUi.Cream, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(Wide, High), true); CatsUi.Rim(say, 2f);
            string line = Loc.T(Hints[n % Hints.Length]); var note = CatsUi.Rect(root, "Hint", BC, BC, new Vector2(0f, 116f), new Vector2(700f, 58f)); CatsUi.Scrap(note);
            var t = CatsUi.Label(note, line, CatsUi.Body + 2, CatsUi.Charcoal, TextAnchor.MiddleCenter, MC, Vector2.zero, new Vector2(700f, 50f), true); note.sizeDelta = new Vector2(CatsUi.Width(t) + 64f, 58f);
            Place(); Wind();
        }

        // ------------------------------------------------------------------ sound: a toy is wound up, four claws click when it is ready
        AudioSource wind; float windVol; bool clicked; static float loud = 0.8f;
        /// <summary>On its own object, deaf to the listener's volume: the flat is muted while it is opened behind the picture, and the click must outlive the screen.</summary>
        void Wind()
        {
            var clip = Sound.CatsClips.Take("Load_Wind"); if (clip == null) return; var go = new GameObject("LoadingSound"); DontDestroyOnLoad(go); wind = go.AddComponent<AudioSource>();
            wind.playOnAwake = false; wind.loop = true; wind.clip = clip; wind.spatialBlend = 0f; wind.priority = 10; wind.ignoreListenerVolume = wind.ignoreListenerPause = true; wind.volume = 0f; wind.Play();
        }
        void Sing(float dt)
        {
            if (wind == null) return; var s = SettingsManager.Instance; if (s != null) loud = s.masterVolume * s.sfxVolume; bool done = goal >= 1f && Full;
            windVol = Mathf.MoveTowards(windVol, done ? 0f : 1f, dt * (done ? 12f : 3f)); wind.volume = done ? loud : windVol * loud; wind.pitch = 0.92f + 0.2f * shown;
            if (!done || clicked) return; clicked = true; wind.Stop(); wind.pitch = 1f; wind.volume = loud; var click = Sound.CatsClips.Take("Load_Done"); if (click != null) wind.PlayOneShot(click);
        }

        /// <summary>Done so far, 0..1, and where the piece of work that runs now will end: the strip creeps a little into it, but never past.</summary>
        public void Set(float done, float then) { goal = Mathf.Max(goal, Mathf.Clamp01(done)); ahead = Mathf.Max(goal, Mathf.Lerp(goal, Mathf.Clamp01(then), 0.5f)); }
        /// <summary>The picture is there and fully visible.</summary>
        public bool Ready => ask == null && group.alpha >= 0.999f;
        /// <summary>What is being done now, on the strip.</summary>
        public void Say(string line) { if (say != null && say.text != line) say.text = line; }
        public bool Full => shown >= 0.999f;

        public IEnumerator Show(bool on, float seconds)
        {
            float from = group.alpha, to = on ? 1f : 0f;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / seconds) { group.alpha = Mathf.Lerp(from, to, t); yield return null; }
            group.alpha = to;
        }

        void Picture()
        {
            if (ask == null || !ask.isDone) return; shownArt = ask.asset as Texture2D; ask = null;
            if (shownArt != null) { art.texture = shownArt; fit.aspectRatio = shownArt.width / (float)shownArt.height; art.color = Color.white; }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Picture();
            float was = shown; shown = shown < goal ? Mathf.Min(goal, shown + Mathf.Max(0.5f, (goal - shown) * 9f) * dt) : Mathf.Min(ahead, shown + 0.03f * dt);
            swipe = Mathf.MoveTowards(swipe, shown - was > 0.002f ? 1f : 0f, dt * 7f); Place(); Sing(dt);
        }

        void Place()
        {
            float x = Wide * shown; paper.anchorMin = new Vector2(shown, 0f); tear.anchoredPosition = new Vector2(x - 2f, 0f); CatsUi.Show(tear, shown < 0.995f);
            // hooks the edge from below, pulls, lets go
            float s = Mathf.Sin(Time.unscaledTime * 13f); paw.anchoredPosition = new Vector2(x + 4f, 20f + 9f * s * Mathf.Max(0.25f, swipe)); paw.localRotation = Quaternion.Euler(0f, 0f, -14f - 9f * s * swipe);
        }

        void OnDestroy() { if (wind != null) { wind.loop = false; if (!clicked) wind.Stop(); Destroy(wind.gameObject, 1.5f); } if (art != null) art.texture = null; if (shownArt != null) Resources.UnloadAsset(shownArt); }
    }
}
