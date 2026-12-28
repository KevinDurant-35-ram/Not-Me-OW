using System;
using System.Collections.Generic;

namespace SixtyFun.Cats
{
    // Числа эффектов лежат в fx_timeline.json. Этот же расчёт рисует превью (tools/engine.py), поэтому меняйте их вместе.
    [Serializable] public class FxLayer
    {
        public string s, mode = "boil", tint = "", space = "cam";
        public int f = 0, n = 1, tier = 0, back = 0;
        public float t0 = 0, gap = 0, every = 0, life = 0.6f, lifeStep = 0, size = 0.3f, to = 1, burst = 0, up = 0, g = 0, drag = 0, rot = 0, rr = 0, spin = 0, pop = 0.12f, @out = 0.12f, ring = 0;
        public float[] at, box, vel, sway;
        [NonSerialized] public int tex, grid, start, count, kind, tintKind; [NonSerialized] public bool floor, strip, splat, flips;
    }
    [Serializable] public class FxEffect { public string id, anchor, job, phases, sound; public int stage, loop; public float len; public FxLayer[] layers; }
    [Serializable] public class FxSprite { public string s; public int tex, grid, start, count; }
    [Serializable] public class FxTable { public int version; public FxSprite[] sprites; public FxEffect[] effects; }

    /// <summary>Одна наклейка в этот миг: метры и градусы относительно точки.</summary>
    public struct FxQuad { public int cell, tex, grid, tint; public float x, y, size, rot, ring; public bool floor, flips, back; }

    public static class FxEval
    {
        const float Boil = 8f, Twos = 12f; const double Tau = Math.PI * 2;
        static readonly float[] Zero = { 0f, 0f };
        static float H(int i, int k) { double v = Math.Sin(i * 12.9898 + k * 78.233) * 43758.5453; return (float)(v - Math.Floor(v)); }
        static float R(int i, int k) => H(i, k) * 2f - 1f;
        static float Pop(float t, float d) { if (d <= 0f || t >= d) return 1f; float x = t / d; return x < 0.62f ? 1.18f * x / 0.62f : 1.18f - 0.18f * (x - 0.62f) / 0.38f; }

        public static void Link(FxTable t)
        {
            var map = new Dictionary<string, FxSprite>(); foreach (var p in t.sprites) map[p.s] = p;
            foreach (var e in t.effects) foreach (var l in e.layers)
            {
                var p = map[l.s]; l.tex = p.tex; l.grid = p.grid; l.start = p.start; l.count = p.count;
                l.kind = l.mode == "play" ? 1 : l.mode == "pick" ? 2 : l.mode == "still" ? 3 : 0; l.tintKind = l.tint == "room" ? 1 : l.tint == "player" ? 2 : l.tint == "paint" ? 3 : 0;
                l.floor = l.space == "floor"; l.strip = l.s == "strip"; l.splat = l.s == "splat";
                l.flips = l.s == "ring" || l.s == "steam" || l.s == "dust" || l.s == "swish" || l.s == "speed" || l.s == "wind" || l.s == "tape" || l.s == "purr" || l.s == "talk";
                l.at = Two(l.at); l.box = Two(l.box); l.vel = Two(l.vel); l.sway = Two(l.sway);
            }
        }
        static float[] Two(float[] a) => a == null || a.Length < 2 ? Zero : a;

        /// <summary>Складывает наклейки эффекта в q, начиная с n; возвращает новое количество. Памяти не выделяет. fade: 1 живёт, 0 убран.</summary>
        public static int Fill(FxEffect e, float t, float window, int tier, int seed, float fade, FxQuad[] q, int n)
        {
            for (int pass = 1; pass >= 0; pass--)
            for (int li = 0; li < e.layers.Length; li++)
            {
                var L = e.layers[li]; if (L.back != pass || L.tier > tier) continue;
                float k = window > 0f ? window / e.len : 1f; int r0 = 0, r1 = 0;
                if (L.every > 0f) { r0 = Math.Max(0, (int)((t - L.t0 - L.life) / L.every)); r1 = (int)(Math.Max(0f, t - L.t0) / L.every); }
                for (int rp = r0; rp <= r1; rp++) for (int i = 0; i < L.n; i++)
                {
                    float a = t - L.t0 * k - rp * L.every - i * L.gap * k, life = (L.life + i * L.lifeStep) * k; if (a < 0f || a >= life) continue; if (n >= q.Length) return n;
                    int sd = seed * 17 + li * 31 + rp * 7 + i; float beat = (float)Math.Floor(a * Twos) / Twos;
                    double an = L.n > 1 ? (i + H(sd, 1) * 0.7) / L.n * Tau : H(sd, 1) * Tau; float cos = (float)Math.Cos(an), sin = (float)Math.Sin(an);
                    float vx = L.vel[0] + L.burst * cos * (0.6f + 0.4f * H(sd, 4)), vy = L.vel[1] + L.burst * (sin * (1f - L.up * 0.5f) + L.up * 0.75f) * (0.6f + 0.4f * H(sd, 5));
                    float d = L.drag > 0f ? (1f - (float)Math.Exp(-L.drag * a)) / L.drag : a;
                    float x = L.at[0] + R(sd, 2) * L.box[0] + vx * d, y = L.at[1] + R(sd, 3) * L.box[1] + vy * d - 0.5f * L.g * a * a / (1f + L.drag * a * 0.6f);
                    if (L.sway[0] != 0f) x += L.sway[0] * (float)Math.Sin((a * L.sway[1] + H(sd, 6)) * Tau);
                    float s = Pop(a, L.pop) * (1f + (L.to - 1f) * Math.Min(1f, a / life)), left = life - a; if (left < L.@out) s *= (float)Math.Pow(Math.Max(0f, left / L.@out), 0.7);
                    int f = L.f;
                    if (L.kind == 0) f += (int)(t * Boil) % Math.Max(1, L.count - L.f);
                    else if (L.kind == 1) f = L.strip ? ((int)(a * 14f) + (int)(H(sd, 7) * 8f)) % L.count : Math.Min(L.count - 1, (int)(a / life * L.count));
                    else if (L.kind == 2) f += (int)(H(sd, 8) * (L.splat ? 3 : L.count - L.f));
                    float rot = L.rot + R(sd, 9) * L.rr + L.spin * R(sd, 10) * beat;
                    if (L.ring > 0f) { rot = -i * 60f; f = left < 0.30f ? 1 : 0; }
                    q[n++] = new FxQuad { cell = L.start + Math.Min(f, L.count - 1), tex = L.tex, grid = L.grid, tint = L.tintKind, x = x, y = y, size = L.size * s * fade, rot = rot, ring = L.ring, floor = L.floor, flips = L.flips, back = L.back != 0 };
                }
            }
            return n;
        }
    }
}
