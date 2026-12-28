using System;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Procedural "cozy funk" score for the 30s trailer (120 BPM, light swing, F major): sneaky pizzicato intro, soft
    /// Rhodes off-beat stabs, round plucked bass, brushes + shaker, an airy whistle lead with glockenspiel sparkle,
    /// a riser into a warm pad + glock arpeggio on the logo, and a tiny pizz "button" ending. Everything is soft-edged
    /// (no buzzy saws, no bright noise), then gently low-passed and run through a small room reverb.
    /// Sync points (beats @ 0.5s): 8 = first raid (4.0s) · 52 = logo hit (26.0s) · 58 = button.
    /// </summary>
    public static class TrailerMusic
    {
        const double Beat = 0.5;          // 120 BPM
        const double Swing = 0.56;        // barely swung 8ths: bouncy, not cartoonish

        static float[] L, R;
        static int SR;
        static uint seed = 2463534242;
        static float Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / (float)0xFFFFFF * 2f - 1f; }
        static double T(double beat) { double f = Math.Floor(beat); double frac = beat - f; if (Math.Abs(frac - 0.5) < 1e-6) frac = Swing; return (f + frac) * Beat; }
        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        delegate float Voice(double t, double dur, float f);

        static void Add(Voice v, double start, double dur, float f, float gain, float pan, double tail = 0.3)
        {
            int s0 = (int)(start * SR), n = (int)((dur + tail) * SR);
            float gl = gain * Mathf.Sqrt(0.5f * (1f - pan)), gr = gain * Mathf.Sqrt(0.5f * (1f + pan));
            lp = 0f;
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k < 0 || k >= L.Length) continue;
                float x = v(i / (double)SR, dur, f);
                L[k] += x * gl; R[k] += x * gr;
            }
        }

        static float Gate(double t, double dur, double rel) => t < dur ? 1f : (float)Math.Max(0, 1 - (t - dur) / rel);
        static float Att(double t, double a) => (float)Math.Min(1, t / a);
        static float lp;                                   // per-note one-pole state for soft noise
        static float SoftNoise(float k) { lp += k * (Rnd() - lp); return lp; }

        // ---------------------------------------------------------------- instruments (all soft-edged)
        static float Whistle(double t, double dur, float f)
        {
            double vib = 1 + (t > 0.18 ? 0.0045 * Math.Sin(2 * Math.PI * 5.2 * t) * Math.Min(1, (t - 0.18) / 0.25) : 0);
            double glide = t < 0.035 ? Math.Pow(2, -20 * (1 - t / 0.035) / 1200.0) : 1;      // tiny lip-in, not a kazoo scoop
            double ph = 2 * Math.PI * f * vib * glide * t;
            float s = (float)(Math.Sin(ph) + 0.12 * Math.Sin(2 * ph) + 0.04 * Math.Sin(3 * ph));
            s += SoftNoise(0.08f) * 0.05f;                                                        // breath
            return s * Att(t, 0.03) * Gate(t, dur * 0.94, 0.09) * 0.30f;
        }

        static float Glock(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * f * t;
            return (float)(Math.Sin(ph) * Math.Exp(-t / 0.7) + 0.22 * Math.Sin(2.76 * ph) * Math.Exp(-t / 0.12)) * Att(t, 0.002) * 0.22f;
        }

        static float Pizz(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * f * t;
            return (float)((Math.Sin(ph) + 0.3 * Math.Sin(2 * ph) * Math.Exp(-t / 0.05)) * Math.Exp(-t / 0.16)) * Att(t, 0.003) * 0.42f;
        }

        static float Rhodes(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * f * t;
            double idx = 1.1 * Math.Exp(-t / 0.25);
            float tine = (float)Math.Sin(ph + idx * Math.Sin(ph));
            float bell = (float)(0.12 * Math.Sin(7 * ph) * Math.Exp(-t / 0.03));
            float trem = 1f + 0.08f * (float)Math.Sin(2 * Math.PI * 4.5 * t);
            return (tine + bell) * (float)Math.Exp(-t / 0.9) * Gate(t, dur, 0.12) * Att(t, 0.004) * trem * 0.16f;
        }

        static float Bass(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * f * t;
            float s = (float)(Math.Sin(ph) + 0.25 * Math.Sin(2 * ph) * Math.Exp(-t / 0.08) + 0.08 * Math.Sin(3 * ph) * Math.Exp(-t / 0.04));
            return s * (float)Math.Exp(-t / 0.42) * Gate(t, dur, 0.05) * Att(t, 0.006) * 0.55f;
        }

        static float Pad(double t, double dur, float f)
        {
            float s = 0f;
            foreach (double det in new[] { -0.004, 0.0, 0.0045 })
            {
                double ph = 2 * Math.PI * f * (1 + det) * t;
                for (int h = 1; h <= 5; h++) s += (float)(Math.Sin(h * ph) / (h * h));            // 1/h^2 = warm, not buzzy
            }
            float swell = (float)Math.Min(1, t / 0.12);
            return s * swell * Gate(t, dur, 1.2) * 0.07f;
        }

        static float Kick(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * (48 * t + 70 * 0.035 * (1 - Math.Exp(-t / 0.035)));
            return (float)(Math.Sin(ph) * Math.Exp(-t / 0.16)) * 0.75f;
        }

        static float Brush(double t, double dur, float f)                                          // soft snare / brush slap
        {
            float n = SoftNoise(0.35f);
            return (n * 1.3f * (float)Math.Exp(-t / 0.09) + (float)(Math.Sin(2 * Math.PI * 185 * t) * Math.Exp(-t / 0.05)) * 0.35f) * 0.33f;
        }

        static float Shaker(double t, double dur, float f)
        {
            float n = Rnd() - SoftNoise(0.5f) * 0.6f;                                               // band-ish, rounded
            float env = (float)(Math.Min(1, t / 0.012) * Math.Exp(-t / 0.045));
            return n * env * 0.05f;
        }

        static float Snap(double t, double dur, float f)                                           // finger snap for the intro
        {
            float n = SoftNoise(0.6f);
            return (n * (float)Math.Exp(-t / 0.02) + (float)(Math.Sin(2 * Math.PI * 1900 * t) * Math.Exp(-t / 0.012)) * 0.25f) * 0.35f;
        }

        static float Swell(double t, double dur, float f)                                          // reverse-cymbal riser (soft)
        {
            float n = SoftNoise(0.22f);
            double k = Math.Min(1, t / dur);
            return n * (float)(k * k * k) * Gate(t, dur, 0.02) * 0.55f;
        }

        static float Wash(double t, double dur, float f)                                           // soft cymbal wash on hits
        {
            float n = SoftNoise(0.3f);
            return n * (float)Math.Exp(-t / 1.1) * Att(t, 0.01) * 0.25f;
        }

        static float Tom(double t, double dur, float f)
        {
            double ph = 2 * Math.PI * f * t * (1 + 0.25 * Math.Exp(-t / 0.05));
            return (float)(Math.Sin(ph) * Math.Exp(-t / 0.3)) * 0.6f;
        }

        // ---------------------------------------------------------------- score
        static readonly int[][] Voicing =
        {
            new[] { 57, 60, 64, 67 },  // 0 Fmaj7(9-ish)  A C E G
            new[] { 57, 60, 62, 65 },  // 1 Dm7           A C D F
            new[] { 58, 62, 65, 67 },  // 2 Gm7           Bb D F G
            new[] { 58, 62, 64, 67 },  // 3 C9            Bb D E G
            new[] { 57, 60, 62, 65 },  // 4 Bbmaj7        A C D F (over Bb)
        };
        // bar -> chord, bass root
        static readonly int[,] Bars =
        {
            { 0, 41 }, { 3, 36 },                                       // intro
            { 0, 41 }, { 1, 38 }, { 2, 43 }, { 3, 36 },                 // A
            { 0, 41 }, { 1, 38 }, { 2, 43 }, { 3, 36 },                 // B
            { 4, 34 }, { 3, 36 },                                       // lift
            { 3, 36 },                                                  // build
            { 0, 41 }, { 0, 41 },                                       // hit | tail
        };

        static readonly double[,] Lead =
        {
            // A
            { 8, .5, 69 }, { 8.5, .5, 72 }, { 9, 1, 77 }, { 10, .5, 76 }, { 10.5, .5, 74 }, { 11, 1, 72 },
            { 12, .5, 69 }, { 12.5, .5, 72 }, { 13, 1, 74 }, { 14, 1.5, 72 }, { 15.5, .5, 69 },
            { 16, .5, 70 }, { 16.5, .5, 74 }, { 17, 1, 77 }, { 18, .5, 76 }, { 18.5, .5, 74 }, { 19, 1, 70 },
            { 20, 1, 72 }, { 21, .5, 74 }, { 21.5, .5, 76 }, { 22, 2, 79 },
            // B
            { 24, .5, 81 }, { 24.5, .5, 79 }, { 25, 1, 77 }, { 26, .5, 76 }, { 26.5, .5, 77 }, { 27, 1, 79 },
            { 28, .5, 77 }, { 28.5, .5, 74 }, { 29, 1, 72 }, { 30, 1.5, 74 }, { 31.5, .5, 72 },
            { 32, .5, 70 }, { 32.5, .5, 72 }, { 33, 1, 74 }, { 34, .5, 77 }, { 34.5, .5, 76 }, { 35, 1, 74 },
            { 36, 1, 72 }, { 37, .5, 70 }, { 37.5, .5, 67 }, { 38, 2, 64 },
            // lift
            { 40, .5, 74 }, { 40.5, .5, 77 }, { 41, 1, 81 }, { 42, 1, 79 }, { 43, 1, 77 },
            { 44, .5, 76 }, { 44.5, .5, 77 }, { 45, .5, 79 }, { 45.5, .5, 82 }, { 46, 2, 84 },
        };

        static readonly double[,] IntroPizz =
        {
            { 0, .5, 65 }, { 0.5, .5, 69 }, { 1, .5, 72 }, { 1.5, .5, 69 }, { 2, .5, 65 }, { 2.5, .5, 67 }, { 3, 1, 69 },
            { 4, .5, 64 }, { 4.5, .5, 67 }, { 5, .5, 70 }, { 5.5, .5, 67 }, { 6, .5, 64 }, { 6.5, .5, 62 }, { 7, .5, 60 }, { 7.5, .5, 55 },
        };

        public static void Render(float[] left, float[] right, int sampleRate)
        {
            L = left; R = right; SR = sampleRate; seed = 2463534242;
            int bars = Bars.GetLength(0);
            for (int bar = 0; bar < bars; bar++)
            {
                double b0 = bar * 4;
                int chord = Bars[bar, 0], root = Bars[bar, 1];
                bool intro = bar < 2, build = bar == 12, hit = bar == 13, tail = bar == 14;
                if (hit || tail) continue;

                // Rhodes: soft off-beat stabs (the "skank")
                float rg = intro ? 0.8f : build ? 0.7f : 1f;
                foreach (double off in new[] { 0.5, 1.5, 2.5, 3.5 })
                {
                    if (intro && (off == 0.5 || off == 2.5)) continue;
                    foreach (int n in Voicing[chord]) Add(Rhodes, T(b0 + off), 0.32, Hz(n), rg, -0.3f, 0.4);
                }

                // bass: bouncy root / octave / fifth / approach
                if (!intro && !build)
                {
                    Add(Bass, T(b0), 0.7, Hz(root), 1f, 0f);
                    Add(Bass, T(b0 + 1.5), 0.25, Hz(root + 12), 0.65f, 0f);
                    Add(Bass, T(b0 + 2), 0.6, Hz(root + 7), 0.9f, 0f);
                    int next = bar + 1 < bars ? Bars[bar + 1, 1] : root;
                    Add(Bass, T(b0 + 3.5), 0.3, Hz(next + (next > root ? -1 : 1)), 0.7f, 0f);
                }
                else if (build)
                {
                    for (int k = 0; k < 8; k++) Add(Bass, T(b0 + k * 0.5), 0.22, Hz(36 + (k % 2 == 0 ? 0 : 12)), 0.75f + k * 0.03f, 0f);
                }

                // drums
                for (int beat = 0; beat < 4; beat++)
                {
                    double bb = b0 + beat;
                    if (intro)
                    {
                        if (beat == 1 || beat == 3) Add(Snap, T(bb), 0.05, 0f, 0.8f, 0.3f, 0.1);
                        continue;
                    }
                    if (build)
                    {
                        Add(Kick, T(bb), 0.2, 0f, 0.6f + beat * 0.08f, 0f);
                        Add(Tom, T(bb + 0.5), 0.2, 98f + beat * 18f, 0.4f + beat * 0.08f, (beat - 1.5f) * 0.25f);
                        continue;
                    }
                    if (beat == 0 || (beat == 2 && bar % 2 == 0)) Add(Kick, T(bb), 0.2, 0f, 0.85f, 0f);
                    if (beat == 2 && bar % 2 == 1) { Add(Kick, T(bb), 0.2, 0f, 0.7f, 0f); Add(Kick, T(bb + 0.5), 0.2, 0f, 0.5f, 0f); }
                    if (beat == 1 || beat == 3) Add(Brush, T(bb), 0.12, 0f, 0.9f, 0.12f, 0.2);
                    for (int s = 0; s < 4; s++)
                        Add(Shaker, bb * Beat + s * Beat / 4, 0.05, 0f, s == 2 ? 1f : 0.55f, 0.4f, 0.08);
                }
            }

            // intro pizzicato (sneaky)
            for (int i = 0; i < IntroPizz.GetLength(0); i++) Add(Pizz, T(IntroPizz[i, 0]), IntroPizz[i, 1] * Beat, Hz((int)IntroPizz[i, 2]), 0.95f, 0.25f, 0.3);
            Add(Bass, T(0), 1.6, Hz(41), 0.6f, 0f); Add(Bass, T(4), 1.6, Hz(36), 0.6f, 0f);

            // first raid (beat 8 = 4.0s): soft riser in, kick + tom "boom-bom", pizz double-stop "uh-oh", wash
            Add(Swell, 6.5 * Beat, 1.5 * Beat, 0f, 0.7f, -0.2f, 0.02);
            Add(Kick, 8 * Beat, 0.2, 0f, 1f, 0f);
            Add(Tom, 8 * Beat, 0.3, 82f, 0.8f, 0f, 0.4);
            Add(Pizz, 8 * Beat, 0.25, Hz(72), 0.7f, -0.3f); Add(Pizz, 8 * Beat + 0.16, 0.25, Hz(66), 0.7f, 0.3f);
            Add(Wash, 8 * Beat, 0.1, 0f, 0.6f, 0.1f, 1.8);

            // lead: whistle, glock doubles phrase B + lift an octave up for sparkle
            for (int i = 0; i < Lead.GetLength(0); i++)
            {
                double b = Lead[i, 0]; int m = (int)Lead[i, 2];
                Add(Whistle, T(b), Lead[i, 1] * Beat, Hz(m), 1f, -0.05f, 0.15);
                if (b >= 24) Add(Glock, T(b), 0.2, Hz(m + 12), b >= 40 ? 0.75f : 0.5f, 0.35f, 0.9);
            }
            // build (beats 48-51): C9 arpeggio climbing on glock + pizz, soft riser into the hit
            int[] arp = { 60, 64, 67, 70, 72, 76, 79, 82 };
            for (int i = 0; i < arp.Length; i++)
            {
                Add(Glock, (48 + i * 0.5) * Beat, 0.2, Hz(arp[i] + 12), 0.5f + i * 0.05f, (i % 2 == 0 ? -0.3f : 0.3f), 0.8);
                Add(Pizz, (48 + i * 0.5) * Beat, 0.2, Hz(arp[i]), 0.6f + i * 0.03f, 0f, 0.3);
            }
            Add(Swell, 48 * Beat, 4 * Beat, 0f, 0.9f, 0f, 0.02);

            // the logo hit (beat 52 = 26.0s): warm pad + bass + kick + glock arpeggio + long whistle note
            double hitT = 52 * Beat;
            foreach (int n in new[] { 53, 57, 60, 64, 67, 72 }) Add(Pad, hitT, 3.2, Hz(n), 1f, (n % 3 - 1) * 0.3f, 1.8);
            Add(Bass, hitT, 2.5, Hz(29), 1f, 0f, 0.8); Add(Bass, hitT, 2.5, Hz(41), 0.6f, 0f, 0.8);
            Add(Kick, hitT, 0.2, 0f, 1f, 0f);
            Add(Wash, hitT, 0.1, 0f, 0.8f, 0f, 2.6);
            int[] sparkle = { 77, 81, 84, 88, 89, 93 };
            for (int i = 0; i < sparkle.Length; i++) Add(Glock, hitT + i * 0.09, 0.2, Hz(sparkle[i]), 0.7f, (i % 2 == 0 ? -0.4f : 0.4f), 1.2);
            Add(Whistle, hitT + 0.05, 2.6, Hz(77), 0.85f, 0f, 0.3);
            foreach (int n in Voicing[0]) Add(Rhodes, T(54.5), 0.5, Hz(n), 0.7f, -0.3f, 0.8);

            // button ending: pizz "plink ... plonk" + soft kick
            Add(Pizz, T(57.5), 0.2, Hz(72), 0.8f, 0.2f);
            Add(Pizz, T(58), 0.3, Hz(65), 1f, -0.1f); Add(Pizz, T(58), 0.3, Hz(77), 0.6f, 0.1f);
            Add(Bass, T(58), 0.4, Hz(41), 0.9f, 0f, 0.3); Add(Kick, T(58), 0.2, 0f, 0.7f, 0f);
            Add(Glock, T(58), 0.2, Hz(89), 0.4f, 0.3f, 1.2);

            Master();
        }

        // gentle 9 kHz low-pass, small Schroeder room, peak-normalise
        static void Master()
        {
            int n = L.Length;
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * 9000f / SR);
            float yl = 0, yr = 0;
            for (int i = 0; i < n; i++) { yl += a * (L[i] - yl); yr += a * (R[i] - yr); L[i] = yl; R[i] = yr; }

            float[] wl = Room(L, 0), wr = Room(R, 23);
            float peak = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                L[i] = L[i] * 0.86f + wl[i] * 0.2f;
                R[i] = R[i] * 0.86f + wr[i] * 0.2f;
                peak = Mathf.Max(peak, Mathf.Abs(L[i]), Mathf.Abs(R[i]));
            }
            float g = 0.72f / peak;
            for (int i = 0; i < n; i++) { L[i] *= g; R[i] *= g; }
        }

        static float[] Room(float[] x, int spread)
        {
            int n = x.Length;
            var y = new float[n];
            double sc = SR / 44100.0;
            foreach (int d0 in new[] { 1116, 1188, 1277, 1356 })
            {
                int d = (int)(d0 * sc) + spread;
                var buf = new float[d]; int p = 0; float store = 0f;
                for (int i = 0; i < n; i++)
                {
                    float o = buf[p];
                    store = o * 0.7f + store * 0.3f;                                                // damping
                    buf[p] = x[i] * 0.25f + store * 0.76f;
                    y[i] += o;
                    if (++p >= d) p = 0;
                }
            }
            foreach (int d0 in new[] { 556, 441 })
            {
                int d = (int)(d0 * sc) + spread;
                var buf = new float[d]; int p = 0;
                for (int i = 0; i < n; i++)
                {
                    float b = buf[p];
                    float o = -y[i] + b;
                    buf[p] = y[i] + b * 0.5f;
                    y[i] = o;
                    if (++p >= d) p = 0;
                }
            }
            return y;
        }
    }
}
