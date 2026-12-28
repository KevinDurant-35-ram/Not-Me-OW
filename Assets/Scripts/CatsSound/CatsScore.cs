using UnityEngine;

namespace SixtyFun.Cats.Sound
{
    /// <summary>
    /// The band. The shift lasts 60 s and so does the piece (128 BPM x 32 bars), so the music is locked to the round clock:
    /// its last eight bars begin at "15 seconds left" and the final chord lands on the alarm bell.
    /// Four stems play together all the time and are only faded: bed (always), tune (the cats have the flat to themselves),
    /// hunt (he is looking), chase (he is running). Short cues (stings) answer the gags on top, the band steps back for them.
    /// Attaches itself to any scene that has a CatsRound; nothing in the scene or the mode refers to it.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class CatsScore : MonoBehaviour
    {
        const int Bed = 0, Tune = 1, Hunt = 2, Chase = 3;
        static readonly string[] Names = { "shift_bed", "shift_tune", "shift_hunt", "shift_chase" };
        const float Piece = 60f, LastLap = 15f;

        public static CatsScore Instance { get; private set; }
        readonly AudioSource[] stem = new AudioSource[4];
        readonly AudioLowPassFilter[] dark = new AudioLowPassFilter[4];
        readonly float[] level = new float[4];
        readonly AudioSource[] cue = new AudioSource[3];
        readonly int[] cueRank = new int[3];
        AudioSource loopA, loopB;
        float loopVol, dip, dipHold, cutoff = 22000f, finaleAt = -1f;
        bool running, frozen;
        CatsRound round;

        static float Vol => SettingsManager.Instance != null ? SettingsManager.Instance.masterVolume * SettingsManager.Instance.musicVolume : 0.5f;

        void Awake()
        {
            Instance = this;
            round = CatsRound.Instance != null ? CatsRound.Instance : FindAnyObjectByType<CatsRound>();
            for (int i = 0; i < 4; i++)
            {
                stem[i] = Make(Names[i], 0);
                stem[i].clip = CatsClips.Music(Names[i]);
                dark[i] = stem[i].gameObject.AddComponent<AudioLowPassFilter>();
                dark[i].cutoffFrequency = 22000f; dark[i].enabled = false;
            }
            loopA = Make("LoopA", 0); loopB = Make("LoopB", 0);
            for (int i = 0; i < cue.Length; i++) cue[i] = Make("Cue" + i, 8);
        }

        AudioSource Make(string n, int priority)
        {
            var s = new GameObject(n).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false; s.spatialBlend = 0f; s.priority = priority; s.ignoreListenerPause = true; s.volume = 0f;
            return s;
        }

        void OnEnable()
        {
            AudioManager.ExternalMusic = true;
            if (round != null) round.PhaseChanged += OnPhase;
            CatsBus.Did += OnDid;
            if (round != null) OnPhase(round.Phase);
        }

        void OnDisable()
        {
            AudioManager.ExternalMusic = false;
            if (round != null) round.PhaseChanged -= OnPhase;
            CatsBus.Did -= OnDid;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ what plays in which phase
        void OnPhase(CatsPhase p)
        {
            finaleAt = -1f;
            switch (p)
            {
                case CatsPhase.Join: StopStems(); Loop("menu", 0.8f); break;
                case CatsPhase.Countdown: StopStems(); Loop(null, 0f); Cue("st_countdown", 9); break;
                case CatsPhase.Playing: StartStems(); break;
                case CatsPhase.Finale:
                    if (running) Cue("st_button", 9);
                    StopStems();
                    finaleAt = Time.time + 1.5f;                // after the bell
                    break;
                case CatsPhase.Evening: Loop(null, 0f); break;
                case CatsPhase.Results: Loop("results", 0.7f); break;
                case CatsPhase.Story: StopStems(); break;                    // the scenes ask for their music themselves
            }
        }

        /// <summary>The verdict stamp: the march stops dead, the band comments.</summary>
        public void Verdict(bool catsWon)
        {
            finaleAt = -1f;
            Loop(null, 0f);
            loopB.Stop();
            Cue(catsWon ? "st_win" : "st_lose", 9);
        }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            switch (f)
            {
                case Feat.Caught: Cue("st_caught", 5); break;
                case Feat.Framed: Cue("st_framed", 4); break;
                case Feat.Rescued: Cue("st_rescued", 5); break;
                case Feat.Blackout: Cue("st_lights", 6); break;
                case Feat.Glued: Cue("st_glued", 5); break;
                case Feat.Slipped: Cue("st_slipped", 5); break;
                case Feat.Bucketed: Cue("st_bucketed", 6); break;
                case Feat.Bonked: Cue("st_bonked", 5); break;
                case Feat.Stole: Cue("st_stole", 3); break;
                case Feat.Housed: Cue("st_loot", 5); break;
                case Feat.Broke: Cue("st_snap", 6); break;
                case Feat.Passed: Cue("st_passed", 2); break;
                case Feat.Fooled: Cue("st_fooled", 3); break;
                case Feat.Escaped: Cue("st_escaped", 2); break;
            }
        }

        /// <summary>One-shot on top of the band. A cue gives way only to one that matters at least as much.</summary>
        public void Cue(string name, int rank)
        {
            var clip = CatsClips.Music(name);
            if (clip == null || round == null || round.Headless) return;
            int free = -1;
            for (int i = 0; i < cue.Length; i++)
            {
                if (!cue[i].isPlaying) { free = i; continue; }
                if (cue[i].time < 0.9f && cueRank[i] > rank) return;          // something bigger has just been said
                if (cue[i].time < 0.9f) cue[i].Stop();                        // two cues never start on top of each other
            }
            if (free < 0) for (int i = 0; i < cue.Length; i++) if (!cue[i].isPlaying) free = i;
            if (free < 0) free = 0;
            cue[free].clip = clip; cue[free].volume = Vol; cue[free].Play();
            cueRank[free] = rank;
            dip = Mathf.Max(dip, rank >= 5 ? 0.62f : 0.35f);
            dipHold = Mathf.Max(dipHold, Mathf.Min(1.1f, clip.length * 0.5f));
        }

        /// <summary>Music of a cutscene; null = silence.</summary>
        public void Scene(string name, float vol) { SceneAsked?.Invoke(name, vol); Loop(name, vol); }
        /// <summary>For the labs.</summary>
        public static System.Action<string, float> SceneAsked;

        void Loop(string name, float vol)
        {
            var clip = name != null ? CatsClips.Music(name) : null;
            if (clip != null && loopA.clip == clip && loopA.isPlaying) { loopVol = vol; return; }
            if (name == Menu.MenuMusic.Track && Menu.MenuMusic.Playing)          // the main menu is already playing it: carry on
            {
                Destroy(loopA.gameObject); loopA = Menu.MenuMusic.Take(); loopA.transform.SetParent(transform, false); loopVol = vol;
                return;
            }
            var t = loopA; loopA = loopB; loopB = t;                           // B fades out
            loopVol = vol;
            loopA.Stop(); loopA.clip = clip; loopA.loop = true; loopA.volume = 0f;
            if (clip != null && round != null && !round.Headless) loopA.Play();
        }

        /// <summary>Back to the main menu: the tune goes along.</summary>
        public void HandOverMenuLoop()
        {
            if (!loopA.isPlaying || loopA.clip != CatsClips.Music(Menu.MenuMusic.Track)) return;
            Menu.MenuMusic.Give(loopA); loopA = Make("LoopA", 0);
        }

        // ------------------------------------------------------------------ the shift
        void StartStems()
        {
            Loop(null, 0f);
            if (round.Headless) return;
            double at = AudioSettings.dspTime + 0.04;
            for (int i = 0; i < 4; i++)
            {
                level[i] = i <= Tune ? 1f : 0f;
                stem[i].Stop();
                if (stem[i].clip == null) continue;
                stem[i].loop = false; stem[i].timeSamples = 0; stem[i].pitch = 1f; stem[i].volume = level[i] * Vol;
                stem[i].PlayScheduled(at);
            }
            running = true; frozen = false; cutoff = 22000f;
        }

        void StopStems() { running = false; frozen = false; foreach (var s in stem) s.Stop(); }

        /// <summary>Where the piece should be. 60 s shifts map one to one; longer ones repeat the first 45 s and still end on time.</summary>
        static float Want(MatchStateController ms)
        {
            if (ms.TimeRemaining <= LastLap) return Piece - ms.TimeRemaining;
            return Mathf.Repeat(ms.Elapsed, Piece - LastLap);
        }

        void Update()
        {
            var ms = MatchStateController.Instance;
            if (round == null || ms == null) return;
            float dt = Time.unscaledDeltaTime, v = Vol;

            if (finaleAt > 0f && Time.time >= finaleAt && round.Phase == CatsPhase.Finale) { finaleAt = -1f; Loop("inspector", 0.9f); }

            if (dipHold > 0f) dipHold -= dt; else dip = Mathf.MoveTowards(dip, 0f, dt * 1.6f);
            loopA.volume = Mathf.MoveTowards(loopA.volume, loopVol * v * (1f - 0.5f * dip), dt * 0.9f);
            loopB.volume = Mathf.MoveTowards(loopB.volume, 0f, dt * 1.4f);
            if (loopB.volume <= 0f && loopB.isPlaying) loopB.Stop();
            if (!running) return;

            if (round.Paused != frozen)
            {
                frozen = round.Paused;
                foreach (var s in stem) if (frozen) s.Pause(); else s.UnPause();
                foreach (var s in cue) if (frozen) s.Pause(); else s.UnPause();
            }
            if (frozen) return;

            FollowClock(ms);
            Mix(dt, v);
        }

        /// <summary>Freeze frames stop the round clock but not the band: lean the tempo to meet again (see below), jump only if lost.</summary>
        void FollowClock(MatchStateController ms)
        {
            var lead = stem[Bed];
            if (lead.clip == null || !lead.isPlaying) return;
            if (round.Training || CatsHouse.Held)                                // no clock to follow: the first 24 bars go round and round
            {
                if (lead.time >= Piece - LastLap) { int back = (int)((Piece - LastLap) * lead.clip.frequency); foreach (var s in stem) if (s.clip != null) s.timeSamples = Mathf.Max(0, s.timeSamples - back); }
                return;
            }
            float want = Want(ms), have = lead.time, err = want - have;
            if (Mathf.Abs(err) > 0.6f)
            {
                int at = Mathf.Clamp((int)(want * lead.clip.frequency), 0, lead.clip.samples - 1);
                foreach (var s in stem) if (s.clip != null) s.timeSamples = at;
                return;
            }
            // small drift: lean by up to 1.2 % (inaudible); a freeze-frame burst: up to 2.5 % until it is back under 0.15 s
            float lean = Mathf.Abs(err) > 0.15f ? 0.025f : 0.012f;
            float pitch = 1f + (Mathf.Abs(err) < 0.02f ? 0f : Mathf.Clamp(err * 0.12f, -lean, lean));
            foreach (var s in stem) s.pitch = pitch;
            for (int i = 1; i < 4; i++)                                        // stems that slipped apart meet again while unheard
                if (stem[i].isPlaying && level[i] < 0.02f && Mathf.Abs(stem[i].timeSamples - lead.timeSamples) > 960) stem[i].timeSamples = lead.timeSamples;
        }

        float hush;                                                             // the band lowers its voice while he cries
        void Mix(float dt, float v)
        {
            var p = round.painter;
            bool chase = p.Alert == 2, hunt = p.Alert == 1, gag = p.State == PainterState.Gagged;
            bool march = p.State == PainterState.Carry || p.State == PainterState.Stuff || p.State == PainterState.FetchRoller || p.State == PainterState.ToFuse;
            bool night = ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout;
            float fury = CatsConfig.I.angerMusic && Mischief.On && p.State != PainterState.Breakdown ? CatsConfig.I.angerHunt[Mathf.Clamp(Mischief.Instance.Stage, 0, CatsConfig.I.angerHunt.Length - 1)] : 0f;      // his temper under the tune
            Aim(Bed, gag ? 0.7f : 1f, dt);
            Aim(Tune, chase ? 0.35f : hunt || march ? 0.3f : gag ? 0.45f : night ? 0.55f : 1f - 0.35f * fury, dt);
            Aim(Hunt, hunt || march ? 1f : chase ? 0.45f : Mathf.Max(night ? 0.8f : 0f, fury), dt);
            Aim(Chase, chase ? 1f : 0f, dt);

            bool sobs = p.State == PainterState.Breakdown; hush = Mathf.MoveTowards(hush, sobs ? 1f : 0f, dt * (sobs ? 3f : 0.55f));
            cutoff = Mathf.Exp(Mathf.MoveTowards(Mathf.Log(cutoff), Mathf.Log(night || sobs ? 1400f : 22000f), dt * 5f));
            bool filter = cutoff < 20000f;
            for (int i = 0; i < 4; i++)
            {
                dark[i].enabled = filter; dark[i].cutoffFrequency = cutoff;
                stem[i].volume = level[i] * v * (1f - dip) * (1f - 0.5f * hush);
            }
        }

        /// <summary>For the labs: bed, tune, hunt, chase.</summary>
        public float Level(int i) => level[i];

        /// <summary>In fast (danger is news), out slowly (relief takes a bar).</summary>
        void Aim(int i, float to, float dt) => level[i] = Mathf.MoveTowards(level[i], to, dt * (to > level[i] ? 5f : 0.9f));
    }
}
