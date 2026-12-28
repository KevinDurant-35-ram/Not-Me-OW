using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats.Sound
{
    /// <summary>Recordings of the cats mode: Resources/SfxCats/&lt;name&gt;/ (several takes each, never the same one twice in a
    /// row) and the score in Resources/Music/. Built by Tools/Audio/cats_sfx.py and Tools/Audio/score/score.py.</summary>
    public static class CatsClips
    {
        static readonly Dictionary<string, AudioClip[]> sets = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, int> last = new Dictionary<string, int>();
        static readonly Dictionary<string, AudioClip> music = new Dictionary<string, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { sets.Clear(); last.Clear(); music.Clear(); all = null; Taken = null; }

        /// <summary>For the labs: which family has just been asked for a take.</summary>
        public static System.Action<string> Taken;

        public static AudioClip Take(string set)
        {
            if (!sets.TryGetValue(set, out var a)) sets[set] = a = Resources.LoadAll<AudioClip>("SfxCats/" + set);
            if (a.Length == 0) return null;
            int prev = last.TryGetValue(set, out var p) ? p : -1, i = Random.Range(0, a.Length);
            if (i == prev) i = (i + 1) % a.Length;
            last[set] = i; Taken?.Invoke(set);
            return a[i];
        }

        /// <summary>Reads every recording at once, so that the first scratch does not wait for the disk. The takes stay grouped by Take.</summary>
        public static void Preload() { if (all == null) all = Resources.LoadAll<AudioClip>("SfxCats"); }
        static AudioClip[] all;

        public static AudioClip Music(string name)
        {
            if (!music.TryGetValue(name, out var c)) music[name] = c = Resources.Load<AudioClip>("Music/" + name);
            return c;
        }
    }
}
