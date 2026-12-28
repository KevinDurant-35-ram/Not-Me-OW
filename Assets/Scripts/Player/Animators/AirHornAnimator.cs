using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 air horn: ANTICIPATION 0.12s (whips up into the foreground-left, thumb cocks) -> BLAST 0.28s (thumb slams,
    /// 28 Hz jitter, bell scale pulse, camera FOV +7 + rumble; the blast itself is resolved by PainterGadgets through OnBlast)
    /// -> settle.
    /// </summary>
    public class AirHornAnimator
    {
        public const float Anticipation = 0.12f, Blast = 0.28f, Settle = 0.26f;
        public const float Duration = Anticipation + Blast + Settle;
        public const float JitterHz = 28f;

        public float T { get; private set; } = -1f;
        public bool Active => T >= 0f;
        public bool Blasting => Active && T >= Anticipation && T < Anticipation + Blast;
        public Vector3 HandPos, HandEuler, ItemScale = Vector3.one;
        public float Thumb;   // -1 cocked .. +1 slammed
        public int Blasts { get; private set; }

        System.Action onBlast;
        bool fired;
        CinematicCameraRig rig;

        public void Play(System.Action blast, CinematicCameraRig cameraRig)
        {
            T = 0f; fired = false; onBlast = blast; rig = cameraRig;
        }

        public void Cancel() { if (Active && !fired) { fired = true; onBlast?.Invoke(); } T = -1f; }

        public void Tick(float dt)
        {
            HandPos = HandEuler = Vector3.zero; ItemScale = Vector3.one; Thumb = 0f;
            if (!Active) return;
            T += dt;
            float t = T;
            float raise;
            if (t < Anticipation)
            {
                float k = Ease.OutBack(t / Anticipation, 2.4f);
                raise = k;
                Thumb = -Ease.OutCubic(t / Anticipation);
            }
            else if (t < Anticipation + Blast)
            {
                if (!fired)
                {
                    fired = true; Blasts++;
                    rig?.Kick(fov: 9.6f, pitch: 1.2f);   // spring peak ~ +7 deg
                    onBlast?.Invoke();
                }
                float k = (t - Anticipation) / Blast;
                raise = 1f;
                Thumb = 1f;
                float jitter = Mathf.Sin(t * JitterHz * 2f * Mathf.PI);
                float env = 1f - k * 0.5f;
                HandPos += new Vector3(jitter * 0.006f, Mathf.Cos(t * JitterHz * 2f * Mathf.PI * 0.93f) * 0.005f, 0f) * env;
                HandEuler += new Vector3(jitter * 2.2f, 0f, jitter * 1.6f) * env;
                ItemScale = Vector3.one * (1f + 0.16f * Ease.Pulse(Mathf.Clamp01(k * 2.5f), 0.25f) + 0.04f * Mathf.Abs(jitter));
            }
            else
            {
                float k = Mathf.Clamp01((t - Anticipation - Blast) / Settle);
                raise = 1f - Ease.InOutCubic(k) + Ease.Wobble(k, 1.5f, 4f) * 0.15f;
                Thumb = 1f - Ease.OutCubic(k);
            }
            HandPos += new Vector3(-0.04f * raise, 0.1f * raise, 0.07f * raise);
            HandEuler += new Vector3(-24f * raise, 10f * raise, 8f * raise);
            if (t >= Duration) T = -1f;
        }
    }
}
