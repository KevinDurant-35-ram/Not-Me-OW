using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats.Sound
{
    /// <summary>
    /// Sounds of the demo stages: pranks, the painter's anger, revenge, the attic, cutscenes. Recordings: Resources/SfxCats, made by Tools/Audio/demo_sfx.py.
    /// Play("Set", where) for one shot; Loop("Set", owner, volume) every frame while it lasts: it fades out by itself when nobody calls. A set without files stays silent.
    /// The painter's voice does not go through here: CatsFoley.Say keeps it to one line at a time.
    /// </summary>
    public class DemoSound : MonoBehaviour
    {
        static readonly SfxProfile Quiet = new SfxProfile { bus = SfxBus.Foley, gain = 0.7f, pitchVar = 0.06f, minDist = 1.2f, maxDist = 14f, priority = 160, spread = 30f };
        static readonly SfxProfile Prank = new SfxProfile { bus = SfxBus.Pest, gain = 0.85f, pitchVar = 0.05f, minDist = 1.6f, maxDist = 24f, priority = 70, spread = 45f };
        static readonly SfxProfile Exact = new SfxProfile { bus = SfxBus.Pest, gain = 0.9f, pitchVar = 0f, minDist = 2f, maxDist = 26f, priority = 60, spread = 45f };       // tuned or cut to the frames: no random pitch
        static readonly SfxProfile Big = new SfxProfile { bus = SfxBus.Combat, gain = 1f, pitchVar = 0.03f, minDist = 2f, maxDist = 28f, duckDb = 3f, duckTime = 0.3f, priority = 25, spread = 60f };
        static readonly SfxProfile Call = new SfxProfile { bus = SfxBus.Combat, gain = 1f, pitchVar = 0f, minDist = 4f, maxDist = 40f, duckDb = 4f, duckTime = 0.5f, priority = 15, spread = 80f };  // heard from any room
        static readonly SfxProfile Flat = new SfxProfile { bus = SfxBus.Ui, gain = 0.9f, pitchVar = 0f, priority = 20 };

        static readonly HashSet<string> quiet = new HashSet<string> { "Shoo_Swish", "Fur_Pat", "Loaf_Down", "Peep_Cover", "Pink_Drip", "Roller_Shake", "Wall_Stroke", "Drag_Roll", "Drag_Metal", "Drag_Lamp", "Attic_Step", "Cat_Sniff", "Chalk", "Sock_Step", "Paw_Wet", "Edge_Creep", "Cord_Stretch", "Paper_Grab", "Ladder_Squeak", "Ginger_Bell", "Bordo_Thud", "Paper_Slide", "Paint_Drip" };
        static readonly HashSet<string> exact = new HashSet<string> { "Paint_Roll", "Rag_Scrub", "Hat_Crumple", "Steam_Ears", "Tape_Pull", "Elastic_Stretch", "Rag_Floor", "Fan_Start", "Fan_Stop", "Mom_Mumble", "Hang_Up", "Trophy_Glow", "Claw_Click", "Painter_Inhale", "Skip_Hold" };
        static readonly HashSet<string> big = new HashSet<string> { "Door_Rush", "Can_Push", "Claw_Heavy", "Hat_Throw", "Film_Rip", "Elastic_Snap", "Drop_Break", "Paper_Face", "Ladder_Bump", "Door_Burst", "Box_Crush", "Bucket_Set", "Rip_Big", "Title_Hit", "Stamp" };
        static readonly HashSet<string> call = new HashSet<string> { "Bell_Ring", "Bell_Tired", "Phone_Ring" };
        static readonly HashSet<string> flat = new HashSet<string> { "Rage_Open", "Rage_Close", "Loot_Ours", "Reset_Ask", "Load_Done", "Skip_Hold", "Skip_Done", "Page_Turn", "Panel_In" };

        static SfxProfile Of(string set) => flat.Contains(set) ? Flat : call.Contains(set) ? Call : big.Contains(set) ? Big : exact.Contains(set) ? Exact : quiet.Contains(set) ? Quiet : Prank;

        /// <summary>One shot. at = null plays it without a place (screen, cutscene).</summary>
        public static AudioSource Play(string set, Vector3? at = null, float volume = 1f, float pitch = 1f)
        {
            var clip = CatsClips.Take(set);
            return clip == null ? null : AudioManager.PlayClip(clip, Of(set), at, volume, pitch);
        }

        /// <summary>A given take, for sets that go in order (Claw_Click, Sock_On, Trophy_Glow by item). Files are named set_00, set_01 ...</summary>
        public static AudioSource PlayTake(string set, int take, Vector3? at = null, float volume = 1f)
        {
            var clip = Resources.Load<AudioClip>("SfxCats/" + set + "/" + set.ToLowerInvariant() + "_" + take.ToString("00"));
            return clip == null ? null : AudioManager.PlayClip(clip, Of(set), at, volume, 1f);
        }

        // ------------------------------------------------------------------ loops
        class Held { public AudioSource src; public float want, pitch, until; }
        static DemoSound inst;
        readonly Dictionary<string, Held> held = new Dictionary<string, Held>();
        readonly List<Held> all = new List<Held>();

        void Awake() { inst = this; }
        void OnDestroy() { if (inst == this) inst = null; }

        static float Vol => SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.sfxVolume : 0.8f;

        /// <summary>Call every frame while it should sound: Boil_Loop, Attic_Air, Fan_Loop, Wheels_Roll, Cut_Morning, Purr_Duo, Load_Wind.</summary>
        public static void Loop(string set, Vector3? at, float volume = 1f, float pitch = 1f)
        {
            if (inst == null) return;
            if (!inst.held.TryGetValue(set, out var h))
            {
                var clip = CatsClips.Take(set); if (clip == null) return;
                var s = new GameObject("Loop_" + set).AddComponent<AudioSource>(); s.transform.SetParent(inst.transform, false);
                s.playOnAwake = false; s.loop = true; s.clip = clip; s.spatialBlend = at.HasValue ? 1f : 0f; s.minDistance = 1.5f; s.maxDistance = 20f; s.spread = 50f; s.dopplerLevel = 0f; s.priority = 90; s.volume = 0f;
                h = new Held { src = s, pitch = pitch }; inst.held[set] = h; inst.all.Add(h);
            }
            h.until = Time.unscaledTime + 0.12f; h.want = volume; h.pitch = pitch;
            if (at.HasValue) h.src.transform.position = at.Value;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i]; bool on = Time.unscaledTime < h.until; float to = on ? h.want * Vol : 0f;
                h.src.volume = Mathf.MoveTowards(h.src.volume, to, dt * (on ? 4f : 3f)); h.src.pitch = Mathf.MoveTowards(h.src.pitch, h.pitch, dt * 1.5f);
                if (h.src.volume > 0f && !h.src.isPlaying) h.src.Play(); else if (h.src.volume <= 0f && !on && h.src.isPlaying) h.src.Stop();
            }
        }
    }
}
