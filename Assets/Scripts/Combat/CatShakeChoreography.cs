using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 Vertical Cartoon Shake (hold a pest, E / RMB):
    ///  1 SNATCH 0.14s  both hands hoist it dead-centre, 0.55m from the camera, FOV -5.
    ///  2 SHAKE 0.95s   4 UP-DOWN pumps, sine-snapped with whip reversals. Peak velocity = stretch Y x1.38 / XZ x0.82,
    ///                  reversals = squash Y x0.72 / XZ x1.22. The pest's head, tail, ears and legs lag 2-3 frames behind
    ///                  (spring whip fed by the hold anchor's acceleration). Camera punches on every reversal.
    /// Output: hold-anchor offset (sway-root space) + the pest's scale pose; the grab system drops it nauseous at the end.
    /// </summary>
    public class CatShakeChoreography
    {
        public const int Pumps = 4;
        public const float Amplitude = 0.13f;
        public static readonly Vector3 Stretch = new Vector3(0.82f, 1.38f, 0.82f);
        public static readonly Vector3 Squash = new Vector3(1.22f, 0.72f, 1.22f);
        static readonly Vector3 HoldRest = new Vector3(0.05f, -0.3f, 0.72f);
        static readonly Vector3 HoldCentre = new Vector3(0f, -0.1f, 0.55f);

        public float SnatchSeconds { get; private set; } = 0.14f;
        public float ShakeSeconds { get; private set; } = 0.95f;
        public float Duration => SnatchSeconds + ShakeSeconds;
        public float T { get; private set; } = -1f;
        public bool Active => T >= 0f;
        public bool Shaking => Active && T >= SnatchSeconds;

        public Vector3 AnchorPos { get; private set; } = HoldRest;
        public Vector3 AnchorEuler { get; private set; }
        public Vector3 PestScale { get; private set; } = Vector3.one;
        public Vector3 AnchorAccel { get; private set; }
        public int Reversals { get; private set; }
        public float MaxStretchY { get; private set; } = 1f;
        public float MinSquashY { get; private set; } = 1f;
        /// <summary>Called on each reversal with +1 (bottom) / -1 (top).</summary>
        public System.Action<int> OnReversal;

        Vector3 lastPos, lastVel;
        int lastSign;

        public void Play(float snatch, float shake)
        {
            SnatchSeconds = Mathf.Max(0.02f, snatch);
            ShakeSeconds = Mathf.Max(0.2f, shake);
            T = 0f; Reversals = 0; lastSign = 0;
            MaxStretchY = 1f; MinSquashY = 1f;
            lastPos = AnchorPos = HoldRest; lastVel = Vector3.zero;
        }

        public void Cancel() { T = -1f; AnchorPos = HoldRest; AnchorEuler = Vector3.zero; PestScale = Vector3.one; }

        public void Tick(float dt)
        {
            if (!Active || dt <= 0f) return;
            T += dt;
            Vector3 pos;
            Vector3 scale = Vector3.one;
            Vector3 euler = Vector3.zero;
            if (T < SnatchSeconds)
            {
                float k = Ease.OutBack(T / SnatchSeconds, 1.6f);
                pos = Vector3.LerpUnclamped(HoldRest, HoldCentre, k);
                scale = Vector3.LerpUnclamped(Vector3.one, Stretch, Ease.Pulse(T / SnatchSeconds, 0.5f) * 0.5f);
            }
            else
            {
                float u = Mathf.Clamp01((T - SnatchSeconds) / ShakeSeconds);
                float ph = u * Pumps * 2f * Mathf.PI;
                float s = Mathf.Sin(ph), c = Mathf.Cos(ph);
                // sine-snapped: lingers at the extremes, whips through the middle
                float snapped = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.55f);
                float env = Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.1f);
                pos = HoldCentre + new Vector3(0f, snapped * Amplitude * env, 0f);
                float speed01 = c * c;                        // 1 in the middle of a pump
                float rev01 = Mathf.Pow(Mathf.Abs(s), 3f);    // 1 at the reversals
                scale = Vector3.one + (Stretch - Vector3.one) * speed01 * env + (Squash - Vector3.one) * rev01 * env;
                euler = new Vector3(snapped * 7f * env, 0f, Mathf.Sin(ph * 0.5f) * 5f * env);
                int sign = s >= 0f ? 1 : -1;
                if (Mathf.Abs(s) > 0.92f && sign != lastSign) { lastSign = sign; Reversals++; OnReversal?.Invoke(-sign); }
            }
            Vector3 vel = (pos - lastPos) / dt;
            AnchorAccel = (vel - lastVel) / dt;
            lastVel = vel; lastPos = pos;
            AnchorPos = pos;
            AnchorEuler = euler;
            PestScale = scale;
            MaxStretchY = Mathf.Max(MaxStretchY, scale.y);
            MinSquashY = Mathf.Min(MinSquashY, scale.y);
            if (T >= Duration) { T = -1f; AnchorPos = HoldRest; AnchorEuler = Vector3.zero; PestScale = Vector3.one; }
        }

        public static CinematicCameraRig.Move CameraMove(float snatch, float shake)
        {
            float d = snatch + shake;
            return new CinematicCameraRig.Move("CatShake", d + 0.15f)
            {
                fov = Ease.Curve(0f, 0f, snatch, -5f, d, -4f, d + 0.15f, 0f),
                pitch = Ease.Curve(0f, 0f, snatch, -1.5f, d + 0.15f, 0f),
            };
        }
    }
}
