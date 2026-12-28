using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Every sound the game can play. Each one is a folder of real recordings in Assets/Resources/Sfx/&lt;name&gt;/
    /// (CC0 Foley curated and processed by Tools/Audio/sfx_forge.py - see Assets/Audio/SFX_LICENSES.md). New values go at the END.
    /// </summary>
    public enum Sfx
    {
        RollerSquelch, BazookaThump, VacuumHum, GlueSquelch, ChimeComplete, SprayPssht, LatchClank, TrapSnap, FuseDown, BreakerClunk,
        PotRattle, LidSlam, WasherSpin, FridgePop, FrostChime, ToiletFlush, Splash, ChandelierJingle, BootThwack, SlideWhistle,
        PigeonSquawk, CatYowl, MouseSqueak, Peck, PaintSplat, Whoosh, Pop, Stamp, CardFlip, UiClick, Tick, BannerDing, Scratch, Chew,
        Thud, Buzzer, Fanfare, SteamWhistle, Bubbles, Grab, Tape,
        HammerTonk, NailHome, NailPop, PuttySmear, WallpaperSlap, MopSlosh, Bonk, Honk, NetLaunch, NetSnag, LaserHum, Zap,
        Step, ProgressTick, ReadyPing, StageDone,
        UiHover, UiConfirm, UiBack,
        // v7 polish
        BootWindup, BootWhack, Boing, NauseaWarble, Hiccup, ShakeWarble, MalletSqueak, HornBlast, Sting,
        // v8 audio overhaul
        SprayClick, MalletSwing, HornPress, PanicBoing, ShakePump, CatHiss, CatPaws, PigeonCoo, WingFlap, MouseScurry,
        RaidAlert, ClockTick, AlarmRing, ShiftStart, RaidRepelled, SpeedBoost, UnlockLatch, WasherDing, FridgeHum, DoorSlam,
        Splat, StarTwinkle, BrushSweep, WasherDoor, ToiletLid,
        // v9 tone pass (mop-stick slap shot, linen closet, laundry basket)
        ClothRustle, ClosetSlam, ClosetThump, StickSlap, StickSwish
    }

    public enum MusicTrack { Pulse, Alarm }

    /// <summary>
    /// v8: only the in-match music bed is still generated here (AudioClip.Create at boot). Every SOUND EFFECT is a real
    /// recording served by <see cref="SfxLibrary"/>; the old synthesized effects were removed so they can never leak back.
    /// The Sfx helpers below are thin forwards kept for older call sites (trailer tools).
    /// </summary>
    public static class ProceduralSfxBank
    {
        const int SR = 44100;
        static readonly Dictionary<MusicTrack, AudioClip> music = new Dictionary<MusicTrack, AudioClip>();
        static uint seed = 22222;

        static float Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f; }
        static float Sin(float ph) => Mathf.Sin(ph * Mathf.PI * 2f);
        static float Env(float t, float a, float d) => t < 0f ? 0f : t < a ? t / Mathf.Max(a, 1e-4f) : Mathf.Exp(-(t - a) / Mathf.Max(d, 1e-4f));
        static float Tri(float ph) { ph -= Mathf.Floor(ph); return 4f * Mathf.Abs(ph - 0.5f) - 1f; }
        static float Sq(float ph) { ph -= Mathf.Floor(ph); return ph < 0.5f ? 1f : -1f; }

        sealed class Lp
        {
            float a, y;
            public Lp(float hz) { Set(hz); }
            public void Set(float hz) { a = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Clamp(hz, 10f, SR * 0.45f) / SR); }
            public float F(float x) { y += a * (x - y); return y; }
        }

        sealed class Band
        {
            readonly Lp hi1, hi2, lo;
            public Band(float loHz, float hiHz) { hi1 = new Lp(hiHz); hi2 = new Lp(hiHz); lo = new Lp(loHz); }
            public float N() { float x = hi2.F(hi1.F(Rnd())); return (x - lo.F(x)) * 2.2f; }
        }

        public static void WarmUp() { SfxLibrary.WarmUp(); Get(MusicTrack.Pulse); Get(MusicTrack.Alarm); }

        public static AudioClip Get(MusicTrack t)
        {
            if (music.TryGetValue(t, out var c) && c != null) return c;
            c = t == MusicTrack.Pulse ? BuildPulse() : BuildAlarm();
            music[t] = c;
            return c;
        }

        // ---- forwards (older call sites)
        public static AudioClip Pick(Sfx s) => SfxLibrary.Pick(s);
        public static AudioClip[] Recorded(Sfx s) => SfxLibrary.Clips(s);
        public static bool HasRecorded(Sfx s) => SfxLibrary.Has(s);
        public static float RecordedGain(Sfx s) => SfxMix.Get(s).gain;
        public static bool IsUi(Sfx s) => SfxMix.Get(s).bus == SfxBus.Ui;

        static AudioClip Make(string name, float dur, Func<float, float> gen, float cutoffHz = 0f, float peak = 0.8f, bool loop = false)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dur * SR));
            var data = new float[n];
            var f1 = cutoffHz > 0f ? new Lp(cutoffHz) : null; var f2 = cutoffHz > 0f ? new Lp(cutoffHz) : null;
            float max = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                float v = gen(i / (float)SR);
                if (f1 != null) v = f2.F(f1.F(v));
                data[i] = v;
                max = Mathf.Max(max, Mathf.Abs(v));
            }
            float g = peak / max;
            for (int i = 0; i < n; i++) data[i] *= g;
            var clip = AudioClip.Create("music_" + name, n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------------------------------------------------------------- music
        static AudioClip BuildPulse()
        {
            const float bpm = 128f; float beat = 60f / bpm; float dur = beat * 16f;
            float[] bass = { 130.81f, 130.81f, 155.56f, 174.61f, 196f, 196f, 174.61f, 155.56f }; // C minor pentatonic walk
            var hat = new Band(3000f, 7000f);
            return Make("music_pulse", dur, t =>
            {
                float b = t / beat; int bi = (int)b; float bt = (b - bi) * beat;
                float kick = Sin(bt * (110f - 280f * bt)) * Env(bt, 0.002f, 0.09f) * 0.9f;
                float off = t - (bi + 0.5f) * beat; float h = hat.N(); float hatV = off > 0 && off < beat * 0.5f ? h * Env(off, 0.001f, 0.015f) * 0.2f : 0f;
                float note = bass[(bi / 2) % bass.Length];
                float bassV = (Tri(t * note) * 0.6f + Sq(t * note) * 0.12f) * Env(bt, 0.005f, 0.18f) * 0.6f;
                int step = (int)(b * 2f) % 16; float st = (b * 2f - Mathf.Floor(b * 2f)) * beat * 0.5f;
                float lead = (step % 3 == 0) ? Sin(t * note * 4f) * Env(st, 0.003f, 0.06f) * 0.18f : 0f;
                return kick + hatV + bassV + lead;
            }, 4200f, 0.6f, true);
        }

        static AudioClip BuildAlarm()
        {
            const float bpm = 152f; float beat = 60f / bpm; float dur = beat * 8f;
            return Make("music_alarm", dur, t =>
            {
                float b = t / beat; int bi = (int)b; float bt = (b - bi) * beat;
                float kick = Sin(bt * (100f - 260f * bt)) * Env(bt, 0.002f, 0.08f);
                float tick = Sin(t * (bi % 2 == 0 ? 3000f : 2400f)) * Env(bt, 0.0005f, 0.01f) * 0.5f;
                float bellEnv = bi % 2 == 0 ? Env(bt, 0.002f, 0.12f) : 0f;
                float bell = (Sin(t * 1800f) + Sin(t * 2210f)) * (0.5f + 0.5f * Sq(t * 24f)) * bellEnv * 0.18f;
                float bass = Sq(t * 65.4f) * Env(bt, 0.005f, 0.15f) * 0.25f;
                return kick + tick + bell + bass;
            }, 4800f, 0.55f, true);
        }
    }
}
