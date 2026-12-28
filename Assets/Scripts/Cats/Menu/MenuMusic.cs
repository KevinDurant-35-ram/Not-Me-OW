using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// The menu tune plays through the scene change: one AudioSource is handed from the menu to CatsScore and back, so there is
    /// no gap and no restart.
    /// </summary>
    public static class MenuMusic
    {
        public const string Track = "menu";
        const float Level = 0.8f;                       // the same as on the join screen
        static AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => source = null;

        public static bool Playing => source != null && source.isPlaying;
        public static float Time => source != null ? source.time : 0f;

        /// <summary>Called by the menu every frame: starts the tune if nobody brought it along, follows the volume sliders.</summary>
        public static void Tick(float dt)
        {
            AudioManager.ExternalMusic = true;
            if (source == null)
            {
                source = new GameObject("MenuMusic").AddComponent<AudioSource>();
                source.playOnAwake = false; source.loop = true; source.spatialBlend = 0f; source.priority = 0; source.ignoreListenerPause = true; source.volume = 0f;
                source.clip = CatsClips.Music(Track); source.Play();
                Object.DontDestroyOnLoad(source.gameObject);
            }
            var s = SettingsManager.Instance; float v = s != null ? s.masterVolume * s.musicVolume : 0.5f;
            source.volume = Mathf.MoveTowards(source.volume, v * Level, dt * 0.9f);
        }

        public static AudioSource Take() { var s = source; source = null; return s; }

        public static void Give(AudioSource s)
        {
            if (source != null) Object.Destroy(source.gameObject);
            source = s; s.transform.SetParent(null); Object.DontDestroyOnLoad(s.gameObject);
        }
    }
}
