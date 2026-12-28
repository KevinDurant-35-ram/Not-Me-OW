using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v8 sound library: every Sfx is a folder of real, processed recordings in Resources/Sfx/&lt;Sfx&gt;/ (CC0 BigSoundBank
    /// Foley + Kenney, curated by Tools/Audio/sfx_forge.py into one consistent studio level). No synthesis fallback:
    /// a missing folder plays silence and is listed in <see cref="Missing"/> (self-tests fail on it).
    /// Variant picking avoids repeating the same take twice in a row (and the last two when there are 4+ takes).
    /// </summary>
    public static class SfxLibrary
    {
        static readonly Dictionary<Sfx, AudioClip[]> clips = new Dictionary<Sfx, AudioClip[]>();
        static readonly Dictionary<Sfx, int> last1 = new Dictionary<Sfx, int>(), last2 = new Dictionary<Sfx, int>();
        static readonly HashSet<Sfx> missing = new HashSet<Sfx>();
        static AudioClip silence;

        public static IReadOnlyCollection<Sfx> Missing => missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { clips.Clear(); last1.Clear(); last2.Clear(); missing.Clear(); }

        public static AudioClip[] Clips(Sfx s)
        {
            if (clips.TryGetValue(s, out var a) && a != null) return a;
            a = Resources.LoadAll<AudioClip>("Sfx/" + s) ?? new AudioClip[0];
            Array.Sort(a, (x, y) => string.CompareOrdinal(x.name, y.name));
            clips[s] = a;
            if (a.Length == 0) missing.Add(s);
            return a;
        }

        public static bool Has(Sfx s) => Clips(s).Length > 0;

        public static void WarmUp()
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
                foreach (var c in Clips(s))
                    if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
        }

        static AudioClip Silence
        {
            get
            {
                if (silence == null) { silence = AudioClip.Create("sfx_missing", 441, 1, 44100, false); silence.SetData(new float[441], 0); }
                return silence;
            }
        }

        /// <summary>The take to play now (never the previous one; with 4+ takes never one of the last two).</summary>
        public static AudioClip Pick(Sfx s)
        {
            var r = Clips(s);
            if (r.Length == 0) return Silence;
            if (r.Length == 1) return r[0];
            int p1 = last1.TryGetValue(s, out var a) ? a : -1, p2 = last2.TryGetValue(s, out var b) ? b : -1;
            int i = 0;
            for (int tries = 0; tries < 8; tries++)
            {
                i = UnityEngine.Random.Range(0, r.Length);
                if (i != p1 && (r.Length < 4 || i != p2)) break;
            }
            last2[s] = p1; last1[s] = i;
            return r[i];
        }

        /// <summary>A specific take (layered sequences, tests).</summary>
        public static AudioClip Take(Sfx s, int index)
        {
            var r = Clips(s);
            return r.Length == 0 ? Silence : r[Mathf.Abs(index) % r.Length];
        }

        /// <summary>Every enum value without recordings (self-test: must be empty).</summary>
        public static List<Sfx> Audit()
        {
            var l = new List<Sfx>();
            foreach (Sfx s in Enum.GetValues(typeof(Sfx))) if (!Has(s)) l.Add(s);
            return l;
        }
    }
}
