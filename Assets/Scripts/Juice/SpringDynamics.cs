using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Second-order spring-damper dynamics (v7 "juice core"). Every piece of secondary motion in the game (boot wobble,
    /// whip lag on cat ears/tails, bottle slosh, mallet rebound, camera settle) runs through these instead of linear lerps.
    ///  f    natural frequency (Hz): how fast it responds
    ///  zeta damping: 0 = rings forever, &lt;1 = overshoots and wobbles, 1 = critical, &gt;1 = sluggish
    ///  r    initial response: 0 = eases in, 1 = immediate, &gt;1 = overshoots the start, &lt;0 = anticipates (winds up first)
    /// Semi-implicit integration with a stability clamp so big hit-stop frames never explode.
    /// </summary>
    [System.Serializable]
    public struct SecondOrder1
    {
        public float y, yd;
        float xp, k1, k2, k3;
        bool init;

        public SecondOrder1(float f, float zeta, float r, float x0)
        {
            y = x0; yd = 0f; xp = x0; k1 = k2 = k3 = 0f; init = false;
            SetParams(f, zeta, r);
        }

        public void SetParams(float f, float zeta, float r)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.01f, f);
            k1 = zeta / (Mathf.PI * Mathf.Max(0.01f, f));
            k2 = 1f / (w * w);
            k3 = r * zeta / w;
            init = true;
        }

        public void Reset(float x) { y = x; yd = 0f; xp = x; }

        public float Update(float dt, float x)
        {
            if (!init) SetParams(3f, 0.5f, 0f);
            if (dt <= 0f) return y;
            float xd = (x - xp) / dt;
            xp = x;
            float k2s = Mathf.Max(k2, Mathf.Max(dt * dt / 2f + dt * k1 / 2f, dt * k1)); // stays stable for any dt
            y += dt * yd;
            yd += dt * (x + k3 * xd - y - k1 * yd) / k2s;
            return y;
        }

        /// <summary>Kick the velocity (impulse in units/s).</summary>
        public void Impulse(float v) { yd += v; }
    }

    [System.Serializable]
    public struct SecondOrder3
    {
        public Vector3 y, yd;
        Vector3 xp;
        float k1, k2, k3;
        bool init;

        public SecondOrder3(float f, float zeta, float r, Vector3 x0)
        {
            y = x0; yd = Vector3.zero; xp = x0; k1 = k2 = k3 = 0f; init = false;
            SetParams(f, zeta, r);
        }

        public void SetParams(float f, float zeta, float r)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.01f, f);
            k1 = zeta / (Mathf.PI * Mathf.Max(0.01f, f));
            k2 = 1f / (w * w);
            k3 = r * zeta / w;
            init = true;
        }

        public void Reset(Vector3 x) { y = x; yd = Vector3.zero; xp = x; }

        public Vector3 Update(float dt, Vector3 x)
        {
            if (!init) SetParams(3f, 0.5f, 0f);
            if (dt <= 0f) return y;
            Vector3 xd = (x - xp) / dt;
            xp = x;
            float k2s = Mathf.Max(k2, Mathf.Max(dt * dt / 2f + dt * k1 / 2f, dt * k1));
            y += dt * yd;
            yd += dt * (x + k3 * xd - y - k1 * yd) / k2s;
            return y;
        }

        public void Impulse(Vector3 v) { yd += v; }
    }

    /// <summary>Stateless helpers: damped springs on refs, volume-preserving squash and the comic easing set.</summary>
    public static class SpringSolver
    {
        /// <summary>Damped harmonic step on (x, v) toward target (freq Hz, zeta damping ratio).</summary>
        public static float Step(ref float x, ref float v, float target, float freq, float zeta, float dt)
        {
            float w = 2f * Mathf.PI * freq;
            float steps = Mathf.Ceil(dt / 0.008f);   // sub-step: stiff springs stay stable on slow frames
            float h = dt / Mathf.Max(1f, steps);
            for (int i = 0; i < steps; i++)
            {
                v += (w * w * (target - x) - 2f * zeta * w * v) * h;
                x += v * h;
            }
            return x;
        }

        public static Vector3 Step(ref Vector3 x, ref Vector3 v, Vector3 target, float freq, float zeta, float dt)
        {
            float w = 2f * Mathf.PI * freq;
            float steps = Mathf.Ceil(dt / 0.008f);
            float h = dt / Mathf.Max(1f, steps);
            for (int i = 0; i < steps; i++)
            {
                v += (w * w * (target - x) - 2f * zeta * w * v) * h;
                x += v * h;
            }
            return x;
        }

        /// <summary>Volume-preserving scale: stretch s along local Y, 1/sqrt(s) on X and Z.</summary>
        public static Vector3 VolumeY(float s)
        {
            s = Mathf.Max(0.05f, s);
            float side = 1f / Mathf.Sqrt(s);
            return new Vector3(side, s, side);
        }

        /// <summary>Volume-preserving scale along local Z (motion direction smears).</summary>
        public static Vector3 VolumeZ(float s)
        {
            s = Mathf.Max(0.05f, s);
            float side = 1f / Mathf.Sqrt(s);
            return new Vector3(side, side, s);
        }

        /// <summary>Explicit squash/stretch pair (e.g. Y 1.38, XZ 0.82) blended from rest by k (0..1).</summary>
        public static Vector3 Blend(Vector3 pose, float k) => Vector3.LerpUnclamped(Vector3.one, pose, k);
    }

    /// <summary>Comic easing curves (no linear in-betweens anywhere in choreography).</summary>
    public static class Ease
    {
        public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float OutCubic(float t) { t = Mathf.Clamp01(t) - 1f; return t * t * t + 1f; }
        public static float InOutCubic(float t) { t = Mathf.Clamp01(t); return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; }
        public static float OutQuint(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 5f); }
        public static float InBack(float t, float s = 1.70158f) { t = Mathf.Clamp01(t); return t * t * ((s + 1f) * t - s); }
        public static float OutBack(float t, float s = 1.70158f) { t = Mathf.Clamp01(t) - 1f; return t * t * ((s + 1f) * t + s) + 1f; }
        /// <summary>Elastic settle: overshoots and rings out (n oscillations).</summary>
        public static float OutElastic(float t, float oscillations = 2f, float decay = 6f)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return 1f - Mathf.Exp(-decay * t) * Mathf.Cos(t * oscillations * 2f * Mathf.PI);
        }
        /// <summary>0 -> 1 -> 0 bell with a fast attack (impact pulses).</summary>
        public static float Pulse(float t, float attack = 0.2f)
        {
            t = Mathf.Clamp01(t);
            return t < attack ? OutCubic(t / attack) : 1f - InOutCubic((t - attack) / (1f - attack));
        }
        /// <summary>Damped sine wobble, starts at 0, amplitude 1, rings out over t 0..1.</summary>
        public static float Wobble(float t, float oscillations = 2f, float decay = 5f)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Exp(-decay * t) * Mathf.Sin(t * oscillations * 2f * Mathf.PI);
        }
        /// <summary>Normalised time inside a [start, start+len] window.</summary>
        public static float Window(float t, float start, float len) => len <= 0f ? (t >= start ? 1f : 0f) : Mathf.Clamp01((t - start) / len);

        /// <summary>Keyframed AnimationCurve from (time, value) pairs with auto-smoothed tangents.</summary>
        public static AnimationCurve Curve(params float[] tv)
        {
            var keys = new Keyframe[tv.Length / 2];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
            var c = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) c.SmoothTangents(i, 0f);
            return c;
        }
    }
}
