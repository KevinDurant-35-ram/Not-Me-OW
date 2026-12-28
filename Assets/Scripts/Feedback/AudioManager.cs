using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v8 audio director: pooled 2D/3D one-shots driven by <see cref="SfxMix"/> profiles (bus, level, pitch scatter,
    /// anti machine-gun rate limit, 3D roll-off, priority), real recordings only (<see cref="SfxLibrary"/>), bus ducking
    /// (alerts / impacts / payoffs pull the renovation bed, ambient foley and music down for a beat), and the shift's
    /// clock rhythm: wind-up at the start, mechanical tick-tock that tightens through the last 15 seconds, the alarm bell
    /// at 00:00.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public int poolSize = 32;

        /// <summary>Trailer / replay recorder: every one-shot that is played (sfx, world position, volume, pitch).</summary>
        public static System.Action<Sfx, Vector3?, float, float> OnPlayed;
        /// <summary>A game mode may recast sounds: return true = handled, the library sound stays silent.</summary>
        public static System.Func<Sfx, Vector3?, float, float, bool> Intercept;
        /// <summary>For the labs: every one-shot exactly as it goes out (clip, place, volume, pitch).</summary>
        public static System.Action<AudioClip, Vector3?, float, float> OnClip;
        /// <summary>A game mode plays its own score: the built-in music bed fades out.</summary>
        public static bool ExternalMusic;
        /// <summary>Diagnostics for self-tests.</summary>
        public static int Played { get; private set; }
        public static int RateLimited { get; private set; }
        public static Sfx LastSfx { get; private set; }
        public float DuckDb => duckDb;

        AudioSource[] pool;
        float[] baseVol;
        SfxBus[] bus;
        int next;
        AudioSource musicA, musicB;
        MusicTrack currentTrack = MusicTrack.Pulse;
        bool musicStarted;
        float duckDb, duckHold;
        readonly float[] lastPlayed = new float[256];
        // clock rhythm
        float nextTickAt = -1f;
        bool tock, alarmRung;
        MatchPhase lastPhase;

        void Awake()
        {
            Instance = this;
            ProceduralSfxBank.WarmUp();
            pool = new AudioSource[poolSize];
            baseVol = new float[poolSize];
            bus = new SfxBus[poolSize];
            for (int i = 0; i < poolSize; i++) pool[i] = MakeSource("Sfx_" + i);
            musicA = MakeSource("MusicA"); musicA.loop = true; musicA.spatialBlend = 0f; musicA.priority = 0;
            musicB = MakeSource("MusicB"); musicB.loop = true; musicB.spatialBlend = 0f; musicB.priority = 0;
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -99f;
        }

        void OnEnable() { GameEventBus.Subscribe<RoundStartedEvent>(OnRoundStarted); }
        void OnDisable() { GameEventBus.Unsubscribe<RoundStartedEvent>(OnRoundStarted); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Played = 0; RateLimited = 0; Intercept = null; OnClip = null; ExternalMusic = false; }

        AudioSource MakeSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 1.2f;
            s.maxDistance = 24f;
            s.dopplerLevel = 0.5f;
            return s;
        }

        static float SfxVol => SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.sfxVolume : 0.8f;
        static float MusicVol => SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.musicVolume : 0.5f;
        float DuckGain => Mathf.Pow(10f, -duckDb / 20f);

        /// <summary>One-shot. position = 3D at that point, null = 2D (the Painter's own actions, UI).</summary>
        public static AudioSource Play(Sfx s, Vector3? position = null, float volume = 1f, float pitch = 1f) => Play(s, position, volume, pitch, false);

        /// <summary>force = ignore the anti machine-gun rate limit (scripted sequences, tests).</summary>
        public static AudioSource Play(Sfx s, Vector3? position, float volume, float pitch, bool force)
        {
            OnPlayed?.Invoke(s, position, volume, pitch);
            var am = Instance;
            if (am == null) return null;
            if (Intercept != null && Intercept(s, position, volume, pitch)) return null;
            var prof = SfxMix.Get(s);
            int key = (int)s & 255;
            float now = Time.unscaledTime;
            if (!force && prof.minInterval > 0f && now - am.lastPlayed[key] < prof.minInterval) { RateLimited++; return null; }
            am.lastPlayed[key] = now;
            LastSfx = s;
            return am.Emit(SfxLibrary.Pick(s), prof, position, volume, pitch);
        }

        /// <summary>Any clip through the same pool, mix and ducking as the library sounds.</summary>
        public static AudioSource PlayClip(AudioClip clip, in SfxProfile prof, Vector3? position, float volume = 1f, float pitch = 1f) =>
            Instance != null && clip != null ? Instance.Emit(clip, prof, position, volume, pitch) : null;

        AudioSource Emit(AudioClip clip, in SfxProfile prof, Vector3? position, float volume, float pitch)
        {
            var am = this;
            int i = am.next;
            // don't steal a high-priority voice that is still sounding if a free one exists
            for (int k = 0; k < am.pool.Length; k++)
            {
                int j = (am.next + k) % am.pool.Length;
                if (!am.pool[j].isPlaying) { i = j; break; }
            }
            am.next = (i + 1) % am.pool.Length;
            var src = am.pool[i];
            src.Stop();
            src.loop = false;
            src.clip = clip;
            float v = Mathf.Clamp01(volume * prof.gain * SfxVol);
            am.baseVol[i] = v;
            am.bus[i] = prof.bus;
            src.volume = v * (SfxMix.Duckable(prof.bus) ? am.DuckGain : 1f);
            src.pitch = pitch * (1f + Random.Range(-prof.pitchVar, prof.pitchVar));
            src.priority = prof.priority;
            OnClip?.Invoke(clip, position, src.volume, src.pitch);
            if (position.HasValue)
            {
                src.spatialBlend = 1f;
                src.transform.position = position.Value;
                src.minDistance = prof.minDist;
                src.maxDistance = prof.maxDist;
                src.spread = prof.spread;
            }
            else { src.spatialBlend = 0f; src.spread = 0f; }
            src.Play();
            if (prof.duckDb > 0f) am.Duck(prof.duckDb, prof.duckTime);
            Played++;
            return src;
        }

        /// <summary>Loops on a dedicated pooled voice until StopLoop. Caller keeps the handle.</summary>
        public static AudioSource PlayLoop(Sfx s, Vector3 position, float volume = 0.6f)
        {
            var src = Play(s, position, volume, 1f, true);
            if (src != null) { src.loop = true; src.pitch = 1f; }
            return src;
        }

        public static void StopLoop(AudioSource src)
        {
            if (src != null) { src.loop = false; src.Stop(); }
        }

        /// <summary>Pull Bed / Foley / Pest voices and the music down by db for a beat (takes the deepest request).</summary>
        public void Duck(float db, float seconds)
        {
            duckDb = Mathf.Max(duckDb, db);
            duckHold = Mathf.Max(duckHold, seconds);
        }

        void OnRoundStarted(RoundStartedEvent e)
        {
            // warm mechanical presence: the alarm clock gets wound, then a few ticks fade in under the shift sting
            Play(Sfx.ShiftStart, null, 1f, 1f, true);
            alarmRung = false;
            nextTickAt = -1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // ---- ducking envelope: hold, then release at ~18 dB/s
            if (duckHold > 0f) duckHold -= dt;
            else duckDb = Mathf.MoveTowards(duckDb, 0f, 18f * dt);
            float dg = DuckGain;
            for (int i = 0; i < pool.Length; i++)
                if (pool[i].isPlaying && SfxMix.Duckable(bus[i])) pool[i].volume = baseVol[i] * dg;

            var ms = MatchStateController.Instance;
            MusicTrack want = MusicTrack.Pulse;
            float vol = 0.35f;
            float pitch = 1f;
            if (ms != null)
            {
                switch (ms.Phase)
                {
                    case MatchPhase.Playing:
                        want = ms.TimeRemaining <= 15f ? MusicTrack.Alarm : MusicTrack.Pulse;
                        vol = ms.TimeRemaining <= 15f ? 0.4f : 0.5f;
                        pitch = ms.Round >= 3 ? 1.06f : 1f;
                        TickClock(ms.TimeRemaining);
                        break;
                    case MatchPhase.Paused: vol = 0.15f; break;
                    case MatchPhase.MainMenu: vol = 0.3f; pitch = 0.94f; break;
                    default: vol = 0.3f; break;
                }
                // 00:00 - the retro alarm bell
                if (lastPhase == MatchPhase.Playing && ms.Phase == MatchPhase.RoundResults && !alarmRung)
                {
                    alarmRung = true;
                    Play(Sfx.AlarmRing, null, 1f, 1f, true);
                }
                lastPhase = ms.Phase;
            }
            if (!musicStarted || want != currentTrack)
            {
                musicStarted = true;
                currentTrack = want;
                var t = musicA; musicA = musicB; musicB = t; // crossfade A <- new
                musicA.clip = ProceduralSfxBank.Get(want);
                musicA.volume = 0f;
                musicA.Play();
            }
            float target = ExternalMusic ? 0f : vol * MusicVol * Mathf.Lerp(1f, dg, 0.8f);
            musicA.volume = Mathf.MoveTowards(musicA.volume, target, dt * 1.5f);
            musicB.volume = Mathf.MoveTowards(musicB.volume, 0f, dt * 1.5f);
            if (musicB.volume <= 0f && musicB.isPlaying) musicB.Stop();
            musicA.pitch = Mathf.MoveTowards(musicA.pitch, pitch * (Time.timeScale < 0.9f && Time.timeScale > 0f ? 0.8f : 1f), dt);
        }

        /// <summary>
        /// Last 15 s: mechanical tick-tock once per second, louder and brighter as it goes; last 5 s doubles to a tight
        /// tick-tock every half second. Ticks are scheduled on the clock value so they never drift from the HUD.
        /// </summary>
        void TickClock(float remaining)
        {
            if (remaining > 15f || remaining <= 0f) { nextTickAt = -1f; return; }
            float interval = remaining > 5f ? 1f : 0.5f;
            if (nextTickAt < 0f) nextTickAt = Mathf.Floor(remaining / interval) * interval;
            if (remaining <= nextTickAt)
            {
                float urgency = 1f - remaining / 15f;                  // 0 -> 1
                tock = !tock;
                Play(Sfx.ClockTick, null, Mathf.Lerp(0.45f, 1f, urgency), (tock ? 0.94f : 1.04f) * Mathf.Lerp(1f, 1.08f, urgency), true);
                nextTickAt -= interval;
            }
        }
    }
}
