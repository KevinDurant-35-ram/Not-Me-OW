using UnityEngine;

namespace SixtyFun.Cats.Sound
{
    /// <summary>
    /// Recasts the sounds of the cats mode without touching its code: every AudioManager.Play passes through
    /// <see cref="Recast"/>, which swaps generic library sounds for the ones that belong to this cat / this painter, and the
    /// states nobody plays a sound for (purring, panting, laughing) are voiced here.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class CatsFoley : MonoBehaviour
    {
        static readonly SfxProfile VoiceMix = new SfxProfile { bus = SfxBus.Pest, gain = 0.95f, pitchVar = 0.03f, minDist = 2f, maxDist = 26f, priority = 30, spread = 40f };
        static readonly SfxProfile Detail = new SfxProfile { bus = SfxBus.Foley, gain = 0.7f, pitchVar = 0.05f, minDist = 1.2f, maxDist = 14f, priority = 170, spread = 30f };
        static readonly SfxProfile Claws = new SfxProfile { bus = SfxBus.Pest, gain = 0.8f, pitchVar = 0.07f, minDist = 1.4f, maxDist = 20f, priority = 80, spread = 40f };
        static readonly SfxProfile Hit = new SfxProfile { bus = SfxBus.Combat, gain = 1f, pitchVar = 0.04f, minDist = 2f, maxDist = 28f, duckDb = 4f, duckTime = 0.25f, priority = 15, spread = 50f };
        static readonly SfxProfile Flat = new SfxProfile { bus = SfxBus.Ui, gain = 0.9f, pitchVar = 0f, priority = 20 };

        CatsRound round;
        PainterState seen;
        float nextVoice, nextPaper, nextJail;
        readonly AudioSource[] purr = new AudioSource[2];

        void Awake()
        {
            round = CatsRound.Instance != null ? CatsRound.Instance : FindAnyObjectByType<CatsRound>();
            for (int i = 0; i < 2; i++)
            {
                purr[i] = new GameObject("Purr" + i).AddComponent<AudioSource>();
                purr[i].transform.SetParent(transform, false);
                purr[i].playOnAwake = false; purr[i].loop = true; purr[i].spatialBlend = 1f; purr[i].minDistance = 1f; purr[i].maxDistance = 10f; purr[i].volume = 0f;
                purr[i].clip = CatsClips.Take("Cat_Purr"); purr[i].pitch = i == 0 ? 0.94f : 1.1f;
            }
        }

        void OnEnable() { inst = this; AudioManager.Intercept = Recast; if (round != null) round.PhaseChanged += OnPhase; }
        void OnDisable() { if (inst == this) inst = null; if (AudioManager.Intercept == Recast) AudioManager.Intercept = null; if (round != null) round.PhaseChanged -= OnPhase; }

        // ------------------------------------------------------------------ recasting
        /// <summary>true = handled here, the library sound stays silent.</summary>
        bool Recast(Sfx s, Vector3? at, float volume, float pitch)
        {
            if (round == null || round.painter == null) return false;
            Vector3 p = at ?? Vector3.zero;
            switch (s)
            {
                // the band already says it
                case Sfx.ShiftStart: case Sfx.ClockTick: case Sfx.RaidRepelled: return true;
                case Sfx.StageDone: CatsScore.Instance?.Cue("st_prank", 4); return true;
                case Sfx.Fanfare: case Sfx.Buzzer:
                    if (round.Phase != CatsPhase.Finale) return false;
                    CatsScore.Instance?.Verdict(s == Sfx.Fanfare);
                    return true;

                case Sfx.CatYowl:
                {
                    var c = At(p, 1.6f);
                    if (c == null) return false;
                    if (c.Jailed || volume < 0.5f) return Say("Cat_Jailed", p, 0.8f, c.slot == 0 ? 0.94f : 1.14f);
                    string who = c.slot == 0 ? "Ginger" : "Tuxedo";
                    return Say(who + (c.Held ? "_Yelp" : "_Meow"), p, volume);
                }
                case Sfx.Scratch: return At(p, 0.8f) != null && Play("Claw_Rip", Claws, p, 1f, pitch);
                case Sfx.Thud: if (volume < 0.35f && At(p, 0.5f) != null) Play("Collar_Bell", Detail, p, 0.8f, 1f); return false;

                // the painter
                case Sfx.ReadyPing: return Near(p) && Speak("Painter_Hm", 1f);
                case Sfx.Sting: if (!Near(p)) return false; CatsScore.Instance?.Cue("st_spotted", 4); Speak("Painter_Shout", 1f); return true;
                case Sfx.PigeonSquawk: return Speak("Painter_Grumble", 1f);             // shaking a fist at the vent
                case Sfx.UiConfirm: return at.HasValue && Near(p) && Speak("Painter_Sniff", 0.9f);   // pleased with his wall
                case Sfx.PotRattle: if (round.painter.CurrentGag != Gag.Bucket) return false; Play("Bucket_Rattle", Detail, p, 1f, 1f); Speak("Painter_InBucket", 1f); return true;
                case Sfx.Bonk: if (round.painter.CurrentGag == Gag.Bonk || !Near(p)) return false; return Play("Bucket_Clang", Hit, p, 1f, 1f);
                case Sfx.Step:
                    if (Near(p) && round.painter.Speed > 2.6f && Time.time > nextPaper) { nextPaper = Time.time + 0.5f; Play("Paper_Hat", Detail, round.painter.HeadPoint, 1f, 1f); }
                    return false;

                case Sfx.UnlockLatch: return round.Phase == CatsPhase.Finale && AudioManager.PlayClip(CatsClips.Take("Camera_Flash"), Flat, null) != null;
            }
            return false;
        }

        PlayerCat At(Vector3 p, float r)
        {
            PlayerCat best = null; float b = r * r;
            foreach (var c in round.allCats)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < b) { b = d; best = c; }
            }
            return best;
        }

        bool Near(Vector3 p) => (round.painter.transform.position - p).sqrMagnitude < 9f;
        static bool Play(string set, in SfxProfile prof, Vector3 p, float vol, float pitch) => AudioManager.PlayClip(CatsClips.Take(set), prof, p, vol, pitch) != null;
        static bool Say(string set, Vector3 p, float vol, float pitch = 1f) => Play(set, VoiceMix, p, vol, pitch);

        static CatsFoley inst;
        /// <summary>A line of the painter from outside, through the same one mouth. now: it cuts in, the scene waits for it.</summary>
        public static bool Voice(string set, float vol, bool now = false) { if (inst == null || inst.round == null || inst.round.painter == null) return false; if (now) inst.nextVoice = 0f; return inst.Speak(set, vol); }

        /// <summary>One mouth: a new line waits until the last one is nearly over.</summary>
        bool Speak(string set, float vol)
        {
            if (Time.time < nextVoice) return true;
            var clip = CatsClips.Take(set);
            if (clip == null || AudioManager.PlayClip(clip, VoiceMix, round.painter.HeadPoint, vol, 1f) == null) return false;
            nextVoice = Time.time + clip.length * 0.8f;
            return true;
        }

        // ------------------------------------------------------------------ what nobody plays a sound for
        void OnPhase(CatsPhase p)
        {
            if (p == CatsPhase.Finale) Invoke(nameof(Knock), 0.75f); else CancelInvoke(nameof(Knock));
        }
        void Knock() { AudioManager.PlayClip(CatsClips.Take("Door_Knock"), Flat, null, 0.8f, 1f); }

        void Update()
        {
            if (round == null || round.painter == null) return;
            var s = round.painter.State;
            if (s != seen) { seen = s; if (round.Phase == CatsPhase.Playing) Voices(s); }
            if (s == PainterState.Investigate && Time.time > nextVoice + 1.6f && round.Phase == CatsPhase.Playing) Speak("Painter_Grumble", 0.6f);
            if (s == PainterState.Chase && Time.time > nextVoice + 0.5f && round.Phase == CatsPhase.Playing) Speak("Painter_Huff", 0.75f);

            for (int i = 0; i < 2; i++)
            {
                var c = i < round.allCats.Length ? round.allCats[i] : null;
                bool on = c != null && c.gameObject.activeInHierarchy && !round.Paused
                          && (c.Innocent && c.InnocentFor > 0.5f || round.Phase == CatsPhase.Results && round.CatsWon);
                float want = on ? 0.75f * (SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.sfxVolume : 0.8f) : 0f;
                purr[i].volume = Mathf.MoveTowards(purr[i].volume, want, Time.unscaledDeltaTime * (on ? 1.2f : 4f));
                if (purr[i].volume > 0f && !purr[i].isPlaying && purr[i].clip != null) purr[i].Play();
                if (purr[i].volume <= 0f && purr[i].isPlaying) purr[i].Stop();
                if (c != null) purr[i].transform.position = c.transform.position;
            }
        }

        void Voices(PainterState s)
        {
            switch (s)
            {
                case PainterState.Carry: nextVoice = 0f; Speak("Painter_Laugh", 1f); break;
                case PainterState.Miss: Speak("Painter_Grumble", 1f); break;
                case PainterState.ReachUp: Speak("Painter_Huff", 0.8f); break;
                case PainterState.Doubt: Speak("Painter_Sigh", 1f); break;
                case PainterState.Tired: nextVoice = 0f; Speak("Painter_Huff", 1f); break;
                case PainterState.LookAround: Speak("Painter_Sniff", 0.9f); break;
                case PainterState.Gagged:
                    nextVoice = 0f;
                    Speak(round.painter.CurrentGag == Gag.Bucket ? "Painter_InBucket" : "Painter_Oof", 1f);
                    break;
            }
        }
    }
}
