using UnityEngine;

namespace SixtyFun.Cats.Sound
{
    /// <summary>
    /// Everything wallpaper can say. One tear is three sounds in a row: claws catch, the strip creaks under load, it gives way; how much paper came off decides how long the last one is.
    /// Running along a wall is one steady peel that follows the speed of the cat, not a row of shots. Bare plaster answers differently, so the ear knows when to move on.
    /// Recordings: Resources/SfxCats, made by Tools/Audio/cats_sfx.py.
    /// </summary>
    public class PaperSound : MonoBehaviour
    {
        static readonly SfxProfile Claws = new SfxProfile { bus = SfxBus.Pest, gain = 0.8f, pitchVar = 0.07f, minDist = 1.4f, maxDist = 20f, priority = 80, spread = 40f };
        static readonly SfxProfile Tear = new SfxProfile { bus = SfxBus.Pest, gain = 0.85f, pitchVar = 0.05f, minDist = 1.6f, maxDist = 24f, priority = 70, spread = 60f };
        static readonly SfxProfile Sheet = new SfxProfile { bus = SfxBus.Combat, gain = 0.95f, pitchVar = 0.04f, minDist = 2f, maxDist = 28f, duckDb = 2f, duckTime = 0.3f, priority = 40, spread = 90f };
        static readonly SfxProfile Small = new SfxProfile { bus = SfxBus.Foley, gain = 0.6f, pitchVar = 0.12f, minDist = 1f, maxDist = 12f, priority = 180, spread = 20f };

        static PaperSound inst;
        class Loop { public AudioSource src; public float want, pitch, until; }
        readonly Loop[] unzip = new Loop[2]; readonly AudioSource[] slide = new AudioSource[2]; readonly AudioClip[] slideClip = new AudioClip[2];
        float nextLand, nextStep;

        void Awake()
        {
            inst = this;
            for (int i = 0; i < 2; i++)
            {
                var s = new GameObject("Unzip" + i).AddComponent<AudioSource>(); s.transform.SetParent(transform, false);
                s.playOnAwake = false; s.loop = true; s.spatialBlend = 1f; s.minDistance = 1.6f; s.maxDistance = 22f; s.spread = 50f; s.dopplerLevel = 0f; s.priority = 60; s.volume = 0f; s.clip = CatsClips.Take("Paper_Unzip");
                unzip[i] = new Loop { src = s, pitch = 1f };
            }
        }
        void OnDestroy() { if (inst == this) inst = null; }

        static float Vol => SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.sfxVolume : 0.8f;
        static AudioSource Play(string set, in SfxProfile p, Vector3 at, float vol, float pitch) => AudioManager.PlayClip(CatsClips.Take(set), p, at, vol, pitch);
        /// <summary>The ginger cat tears quick and high, Bordo slow and low.</summary>
        static float Own(PlayerCat c) => c == null || c.slot == 0 ? 1.08f : 0.93f;

        // ------------------------------------------------------------------ one tear
        /// <summary>The claws are in.</summary>
        public static void Hook(PlayerCat c, Vector3 at, float vol = 0.7f) => Play("Claw_Hook", Claws, at, vol, Own(c));
        /// <summary>The cat hangs on the strip and it has not given way yet. load 0..1 = how much is at stake.</summary>
        public static void Strain(PlayerCat c, Vector3 at, float load) => Play("Paper_Strain", Claws, at, 0.35f + 0.4f * load, Own(c) * (0.92f + 0.22f * load));
        /// <summary>It gives way. cells = how many 20 cm squares came off at once.</summary>
        public static void Rip(PlayerCat c, Vector3 at, RipSize size, int cells, float pitch, float vol)
        {
            float own = Own(c) * pitch; Play("Claw_Rip", Claws, at, vol * 1.1f, own);                       // the attack: always there, always at once
            if (size == RipSize.Wall) { Play("Paper_TearLong", Tear, at, 1f, own * 0.85f); Play("Sheet_Peel", Sheet, at, 1f, 0.9f); }
            else if (size == RipSize.Strip) { Play("Paper_TearLong", Tear, at, 0.85f, own); Play("Sheet_Flop", Tear, at, 0.45f, 1.25f); }
            else if (cells >= 4) Play("Paper_Tear", Tear, at, vol * Mathf.Lerp(0.45f, 0.95f, (cells - 4) / 10f), own * Mathf.Lerp(1.12f, 0.95f, (cells - 4) / 10f));
        }
        /// <summary>Nothing left to tear here.</summary>
        public static void Plaster(PlayerCat c, Vector3 at, float vol) => Play("Claw_Plaster", Claws, at, vol, Own(c));
        public static void Dig(PlayerCat c, Vector3 at, float pitch, float vol) { Play("Claw_Dig", Claws, at, vol * 1.1f, Own(c) * pitch); }

        // ------------------------------------------------------------------ long moves
        /// <summary>Call every frame of a run along the wall. paper = there is still something to unzip.</summary>
        public static void Unzip(PlayerCat c, Vector3 at, float speed, float run, bool paper)
        {
            if (inst == null || c.slot > 1) return; var l = inst.unzip[c.slot];
            l.until = Time.time + 0.09f; l.want = paper ? Mathf.Clamp01(0.3f + speed * 0.09f) * 0.8f : 0f; l.pitch = Own(c) * (0.82f + Mathf.Min(0.3f, speed * 0.035f) + Mathf.Min(0.22f, run * 0.02f)); l.src.transform.position = at;     // the longer the ribbon the higher it sings
        }

        public static void Slide(PlayerCat c, Vector3 at)
        {
            if (inst == null || c.slot > 1) return; var clip = CatsClips.Take("Claw_Slide"); inst.slideClip[c.slot] = clip; inst.slide[c.slot] = AudioManager.PlayClip(clip, Tear, at, 0.9f, Own(c));
        }
        /// <summary>He let go halfway down: the scrape must not go on without him.</summary>
        public static void SlideOff(PlayerCat c)
        {
            if (inst == null || c.slot > 1) return; var s = inst.slide[c.slot]; if (s != null && s.isPlaying && s.clip == inst.slideClip[c.slot]) s.Stop(); inst.slide[c.slot] = null;
        }

        // ------------------------------------------------------------------ paper on its own
        /// <summary>A whole sheet folds off the wall. row = how many in a row.</summary>
        public static void SheetOff(Vector3 at, int row) => Play("Sheet_Peel", Sheet, at, 1f, 0.92f + 0.06f * row);
        public static void Landed(Vector3 at, bool big)
        {
            if (big) { Play("Sheet_Flop", Sheet, at, 0.7f, 1f); return; }
            if (inst == null || Time.time < inst.nextLand) return; inst.nextLand = Time.time + 0.06f; Play("Scrap_Land", Small, at, 0.8f, 1f);
        }
        /// <summary>A cat runs through what lies on the floor.</summary>
        public static void Kicked(Vector3 at, float speed)
        {
            if (inst == null || Time.time < inst.nextStep) return; inst.nextStep = Time.time + 0.11f; Play("Paper_Step", Small, at, Mathf.Clamp01(0.4f + speed * 0.1f), 1f);
        }
        /// <summary>A long ribbon tears off under its own weight.</summary>
        public static void Snap(Vector3 at) => Play("Paper_Tear", Tear, at, 0.55f, 1.2f);

        void Update()
        {
            foreach (var l in unzip)
            {
                bool on = Time.time < l.until && Time.timeScale > 0f; float to = on ? l.want * Vol : 0f, dt = Time.unscaledDeltaTime;
                l.src.volume = Mathf.MoveTowards(l.src.volume, to, dt * (on ? 9f : 7f)); l.src.pitch = Mathf.MoveTowards(l.src.pitch, l.pitch, dt * 2.5f);
                if (l.src.volume > 0f && !l.src.isPlaying && l.src.clip != null) { l.src.time = Random.value * l.src.clip.length * 0.9f; l.src.Play(); } else if (l.src.volume <= 0f && l.src.isPlaying) l.src.Stop();
            }
        }
    }
}
