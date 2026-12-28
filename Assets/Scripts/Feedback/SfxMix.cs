using UnityEngine;

namespace SixtyFun
{
    /// <summary>Mix buses (v8). Bed + Foley + music get ducked under Alerts / Combat hits / Payoffs.</summary>
    public enum SfxBus { Ui, Bed, Foley, Pest, Combat, Payoff, Alert }

    public struct SfxProfile
    {
        public SfxBus bus;
        public float gain;          // linear, on top of the per-category loudness the library was mastered to
        public float pitchVar;      // +- random pitch (fraction)
        public float minInterval;   // anti machine-gun: the same Sfx can't retrigger faster than this (s)
        public float minDist, maxDist;
        public float duckDb;        // > 0: this sound ducks Bed / Foley / music by this many dB for duckTime
        public float duckTime;
        public int priority;        // AudioSource priority (0 = most important)
        public float spread;        // 3D spread (deg): wide = "big" sounds that fill the room
    }

    /// <summary>
    /// v8 "vintage cartoon Foley" mix sheet: one line per sound. Readability first - raid tells, the boot impact, horn
    /// blasts and dunk payoffs cut through and duck the renovation bed; repeated actions (strokes, steps, ticks, sprays)
    /// get rate limits and natural pitch scatter so they never machine-gun. Pests and appliances are fully 3D with a
    /// logarithmic roll-off so you can hear WHERE a raid is happening.
    /// </summary>
    public static class SfxMix
    {
        static SfxProfile P(SfxBus bus, float gain = 1f, float pitchVar = 0.04f, float minInterval = 0f, float minDist = 1.2f, float maxDist = 24f,
                            float duckDb = 0f, float duckTime = 0f, int priority = 128, float spread = 30f)
            => new SfxProfile { bus = bus, gain = gain, pitchVar = pitchVar, minInterval = minInterval, minDist = minDist, maxDist = maxDist,
                                duckDb = duckDb, duckTime = duckTime, priority = priority, spread = spread };

        public static SfxProfile Get(Sfx s)
        {
            switch (s)
            {
                // ---------------------------------------------------------------- UI (2D, quiet, tight pitch)
                case Sfx.UiHover: return P(SfxBus.Ui, 0.35f, 0.02f, 0.05f);
                case Sfx.UiClick: return P(SfxBus.Ui, 0.55f, 0.02f, 0.04f);
                case Sfx.UiConfirm: return P(SfxBus.Ui, 0.6f, 0.0f, 0.08f);
                case Sfx.UiBack: return P(SfxBus.Ui, 0.5f, 0.02f, 0.06f);
                case Sfx.CardFlip: return P(SfxBus.Ui, 0.55f, 0.05f, 0.06f);
                case Sfx.Tick: return P(SfxBus.Ui, 0.5f, 0.01f, 0.05f);
                case Sfx.BannerDing: return P(SfxBus.Ui, 0.4f, 0.0f, 0.4f);
                case Sfx.ReadyPing: return P(SfxBus.Ui, 0.45f, 0.02f, 0.3f);
                case Sfx.ProgressTick: return P(SfxBus.Ui, 0.3f, 0.0f, 0.09f);
                case Sfx.Stamp: return P(SfxBus.Ui, 0.85f, 0.03f, 0.1f, duckDb: 3f, duckTime: 0.2f);
                case Sfx.UnlockLatch: return P(SfxBus.Ui, 0.8f, 0.02f, 0.2f);

                // ---------------------------------------------------------------- renovation bed (player tools)
                case Sfx.RollerSquelch: return P(SfxBus.Bed, 0.6f, 0.06f, 0.12f, priority: 160);
                case Sfx.BrushSweep: return P(SfxBus.Bed, 0.55f, 0.06f, 0.12f, priority: 160);
                case Sfx.WallpaperSlap: return P(SfxBus.Bed, 0.8f, 0.05f, 0.1f);
                case Sfx.PuttySmear: return P(SfxBus.Bed, 0.6f, 0.06f, 0.14f, priority: 160);
                case Sfx.MopSlosh: return P(SfxBus.Bed, 0.6f, 0.06f, 0.16f, priority: 160);
                case Sfx.HammerTonk: return P(SfxBus.Bed, 0.75f, 0.03f, 0.05f);
                case Sfx.NailHome: return P(SfxBus.Bed, 0.85f, 0.03f, 0.05f);
                case Sfx.NailPop: return P(SfxBus.Bed, 0.7f, 0.05f, 0.05f);
                case Sfx.Step: return P(SfxBus.Bed, 0.45f, 0.07f, 0.12f, priority: 200);
                case Sfx.StageDone: return P(SfxBus.Payoff, 0.65f, 0.0f, 0.25f);
                case Sfx.ChimeComplete: return P(SfxBus.Payoff, 0.8f, 0.0f, 0.3f, duckDb: 3f, duckTime: 0.4f, priority: 40);

                // ---------------------------------------------------------------- hero kit / combat
                case Sfx.SprayClick: return P(SfxBus.Combat, 0.55f, 0.04f, 0.05f);
                case Sfx.SprayPssht: return P(SfxBus.Combat, 0.75f, 0.07f, 0.08f);
                case Sfx.StickSlap: return P(SfxBus.Combat, 1f, 0.03f, 0.05f, duckDb: 6f, duckTime: 0.35f, priority: 10, spread: 60f);
                case Sfx.StickSwish: return P(SfxBus.Combat, 0.75f, 0.03f, 0.2f, priority: 30);
                case Sfx.ClosetSlam: return P(SfxBus.Foley, 0.9f, 0.05f, 0.1f, 1.4f, 24f, priority: 40);
                case Sfx.ClosetThump: return P(SfxBus.Foley, 0.85f, 0.07f, 0.06f, priority: 60);
                case Sfx.BootWindup: return P(SfxBus.Combat, 0.75f, 0.03f, 0.2f, priority: 30);
                case Sfx.BootWhack: return P(SfxBus.Combat, 1f, 0.03f, 0.05f, duckDb: 6f, duckTime: 0.35f, priority: 10, spread: 60f);
                case Sfx.BootThwack: return P(SfxBus.Combat, 1f, 0.04f, 0.05f, duckDb: 5f, duckTime: 0.3f, priority: 15);
                case Sfx.Boing: return P(SfxBus.Combat, 0.75f, 0.06f, 0.06f, priority: 30);
                case Sfx.PanicBoing: return P(SfxBus.Combat, 0.65f, 0.1f, 0.03f, priority: 40);
                case Sfx.Whoosh: return P(SfxBus.Combat, 0.6f, 0.08f, 0.05f);
                case Sfx.MalletSwing: return P(SfxBus.Combat, 0.6f, 0.06f, 0.1f);
                case Sfx.Bonk: return P(SfxBus.Combat, 1f, 0.05f, 0.05f, duckDb: 4f, duckTime: 0.25f, priority: 20);
                case Sfx.MalletSqueak: return P(SfxBus.Combat, 0.7f, 0.08f, 0.05f);
                case Sfx.HornPress: return P(SfxBus.Combat, 0.6f, 0.02f, 0.1f);
                case Sfx.HornBlast: case Sfx.Honk: return P(SfxBus.Combat, 1f, 0.015f, 0.3f, duckDb: 7f, duckTime: 0.6f, priority: 5, spread: 90f);
                case Sfx.ShakePump: return P(SfxBus.Combat, 0.55f, 0.08f, 0.06f);
                case Sfx.ShakeWarble: return P(SfxBus.Pest, 0.9f, 0.04f, 0.4f, priority: 25);
                case Sfx.NauseaWarble: return P(SfxBus.Pest, 0.6f, 0.05f, 0.8f, maxDist: 16f);
                case Sfx.Hiccup: return P(SfxBus.Pest, 0.7f, 0.08f, 0.3f, maxDist: 14f);
                case Sfx.StarTwinkle: return P(SfxBus.Pest, 0.4f, 0.06f, 0.5f, maxDist: 12f);
                case Sfx.Grab: return P(SfxBus.Combat, 0.7f, 0.06f, 0.1f);
                case Sfx.Thud: return P(SfxBus.Foley, 0.85f, 0.07f, 0.06f, priority: 60);
                case Sfx.Splat: return P(SfxBus.Combat, 0.9f, 0.06f, 0.06f, duckDb: 3f, duckTime: 0.2f, priority: 30);
                case Sfx.SlideWhistle: return P(SfxBus.Combat, 0.7f, 0.03f, 0.2f);
                case Sfx.Sting: return P(SfxBus.Payoff, 0.75f, 0.0f, 0.4f, duckDb: 5f, duckTime: 0.8f, priority: 10);
                case Sfx.SpeedBoost: return P(SfxBus.Payoff, 0.7f, 0.02f, 0.4f, duckDb: 3f, duckTime: 0.4f, priority: 30);
                case Sfx.RaidRepelled: return P(SfxBus.Payoff, 0.85f, 0.0f, 0.4f, duckDb: 4f, duckTime: 0.6f, priority: 15);
                case Sfx.PaintSplat: return P(SfxBus.Foley, 0.8f, 0.07f, 0.06f);
                case Sfx.Splash: return P(SfxBus.Foley, 0.85f, 0.06f, 0.08f);

                // ---------------------------------------------------------------- pests (3D voices & foley)
                case Sfx.CatYowl: return P(SfxBus.Pest, 0.9f, 0.06f, 0.25f, 1.6f, 26f, priority: 50);
                case Sfx.CatHiss: return P(SfxBus.Pest, 0.9f, 0.05f, 0.3f, 1.6f, 22f, priority: 50);
                case Sfx.CatPaws: return P(SfxBus.Pest, 0.35f, 0.08f, 0.1f, 1f, 12f, priority: 200);
                case Sfx.Scratch: return P(SfxBus.Pest, 0.75f, 0.06f, 0.3f, 1.4f, 20f, priority: 90);
                case Sfx.PigeonSquawk: return P(SfxBus.Pest, 0.85f, 0.06f, 0.25f, 1.6f, 26f, priority: 50);
                case Sfx.PigeonCoo: return P(SfxBus.Pest, 0.7f, 0.05f, 0.6f, 1.4f, 20f, priority: 90);
                case Sfx.WingFlap: return P(SfxBus.Pest, 0.6f, 0.08f, 0.25f, 1.2f, 18f, priority: 120);
                case Sfx.Peck: return P(SfxBus.Pest, 0.65f, 0.08f, 0.1f, 1.2f, 16f, priority: 120);
                case Sfx.MouseSqueak: return P(SfxBus.Pest, 0.8f, 0.08f, 0.2f, 1.2f, 22f, priority: 60);
                case Sfx.MouseScurry: return P(SfxBus.Pest, 0.4f, 0.1f, 0.12f, 1f, 12f, priority: 200);
                case Sfx.Chew: return P(SfxBus.Pest, 0.7f, 0.06f, 0.3f, 1.2f, 18f, priority: 90);
                case Sfx.RaidAlert: return P(SfxBus.Alert, 0.75f, 0.0f, 0.3f, 3f, 40f, duckDb: 5f, duckTime: 0.7f, priority: 2);

                // ---------------------------------------------------------------- appliances & props (3D)
                case Sfx.LidSlam: return P(SfxBus.Foley, 0.9f, 0.05f, 0.1f, 1.4f, 24f, priority: 40);
                case Sfx.PotRattle: return P(SfxBus.Foley, 0.6f, 0.06f, 0.3f, 1.2f, 18f);
                case Sfx.SteamWhistle: return P(SfxBus.Foley, 0.5f, 0.04f, 1f, 1.4f, 20f);
                case Sfx.Bubbles: return P(SfxBus.Foley, 0.6f, 0.06f, 0.4f, 1.2f, 16f);
                case Sfx.WasherSpin: return P(SfxBus.Foley, 0.65f, 0.0f, 0f, 1.5f, 20f, spread: 60f);
                case Sfx.WasherDing: return P(SfxBus.Payoff, 0.8f, 0.0f, 0.3f, 2f, 30f, priority: 30);
                case Sfx.FridgePop: return P(SfxBus.Foley, 0.9f, 0.04f, 0.1f, 1.4f, 22f, priority: 40);
                case Sfx.FridgeHum: return P(SfxBus.Foley, 0.45f, 0.0f, 0f, 1f, 10f);
                case Sfx.FrostChime: return P(SfxBus.Foley, 0.7f, 0.05f, 0.15f, 1.2f, 18f);
                case Sfx.ToiletFlush: return P(SfxBus.Foley, 0.8f, 0.03f, 0.5f, 1.5f, 22f, priority: 50);
                case Sfx.ChandelierJingle: return P(SfxBus.Foley, 0.75f, 0.05f, 0.3f, 1.5f, 22f);
                case Sfx.LatchClank: return P(SfxBus.Foley, 0.8f, 0.05f, 0.1f);
                case Sfx.TrapSnap: return P(SfxBus.Foley, 1f, 0.04f, 0.05f, priority: 40);
                case Sfx.BreakerClunk: return P(SfxBus.Foley, 0.9f, 0.03f, 0.2f);
                case Sfx.FuseDown: return P(SfxBus.Alert, 0.9f, 0.0f, 1f, duckDb: 6f, duckTime: 0.8f, priority: 10);
                case Sfx.Tape: return P(SfxBus.Foley, 0.75f, 0.05f, 0.2f);
                case Sfx.GlueSquelch: return P(SfxBus.Foley, 0.75f, 0.08f, 0.12f);
                case Sfx.Pop: return P(SfxBus.Foley, 0.6f, 0.1f, 0.05f);
                case Sfx.DoorSlam: return P(SfxBus.Foley, 0.9f, 0.04f, 0.2f, 1.5f, 26f, priority: 40);

                // ---------------------------------------------------------------- match rhythm
                case Sfx.ClockTick: return P(SfxBus.Alert, 0.55f, 0.0f, 0.2f, priority: 20);
                case Sfx.AlarmRing: return P(SfxBus.Alert, 0.9f, 0.0f, 1f, duckDb: 8f, duckTime: 1.2f, priority: 0);
                case Sfx.ShiftStart: return P(SfxBus.Payoff, 0.8f, 0.0f, 1f, duckDb: 4f, duckTime: 0.8f, priority: 5);
                case Sfx.Fanfare: return P(SfxBus.Payoff, 0.85f, 0.0f, 0.5f, duckDb: 6f, duckTime: 1.5f, priority: 5);
                case Sfx.Buzzer: return P(SfxBus.Payoff, 0.85f, 0.0f, 0.5f, duckDb: 6f, duckTime: 1.5f, priority: 5);

                // ---------------------------------------------------------------- retired / legacy cards (still real recordings)
                case Sfx.BazookaThump: return P(SfxBus.Combat, 0.9f, 0.05f, 0.1f);
                case Sfx.VacuumHum: return P(SfxBus.Combat, 0.55f, 0.0f, 0f);
                case Sfx.NetLaunch: return P(SfxBus.Combat, 0.8f, 0.05f, 0.1f);
                case Sfx.NetSnag: return P(SfxBus.Combat, 0.7f, 0.06f, 0.1f);
                case Sfx.LaserHum: return P(SfxBus.Combat, 0.35f, 0.0f, 0f);
                case Sfx.Zap: return P(SfxBus.Combat, 0.6f, 0.05f, 0.1f);
                default: return P(SfxBus.Foley);
            }
        }

        /// <summary>Buses that get ducked under important beats.</summary>
        public static bool Duckable(SfxBus b) => b == SfxBus.Bed || b == SfxBus.Foley || b == SfxBus.Pest;
    }
}
