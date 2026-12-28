using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 rubber mallet: WIND-UP 0.16s (raised high, the head bends back, camera roll +3) -> BONK 0.05s smear chop
    /// (contact at 0.21s: 0.06s hit-stop, squeaky BONK, yellow burst - resolved by PainterGadgets through OnContact)
    /// -> elastic REBOUND 0.32s with two springy oscillations.
    /// </summary>
    public class MalletAnimator
    {
        public const float WindUp = 0.16f, Bonk = 0.05f, Rebound = 0.32f;
        public const float Duration = WindUp + Bonk + Rebound;
        public const float ContactTime = WindUp + Bonk;

        public float T { get; private set; } = -1f;
        public bool Active => T >= 0f;
        public bool Smearing => Active && T >= WindUp && T < WindUp + Bonk + 0.02f;
        public Vector3 HandPos, HandEuler, ItemEuler, ItemScale = Vector3.one;
        public int Swings { get; private set; }

        System.Action onContact;
        bool contacted;
        CinematicCameraRig rig;

        public void Play(System.Action contact, CinematicCameraRig cameraRig)
        {
            T = 0f; contacted = false; onContact = contact; rig = cameraRig; Swings++;
            rig?.Play(new CinematicCameraRig.Move("MalletWindUp", Duration)
            {
                roll = Ease.Curve(0f, 0f, WindUp, 3f, ContactTime, -1.5f, ContactTime + 0.12f, 0.4f, Duration, 0f),
                pitch = Ease.Curve(0f, 0f, WindUp, 1.2f, ContactTime, -2.2f, Duration, 0f),
            });
        }

        public void Cancel() { if (Active && !contacted) { contacted = true; onContact?.Invoke(); } T = -1f; }

        public void Tick(float dt)
        {
            HandPos = HandEuler = ItemEuler = Vector3.zero; ItemScale = Vector3.one;
            if (!Active) return;
            T += dt;
            float t = T;
            float swing; // -1 = wound up, +1 = struck
            float bend;  // head lag (deg)
            if (t < WindUp)
            {
                float k = Ease.OutCubic(t / WindUp);
                swing = -k;
                bend = -28f * k;
            }
            else if (t < ContactTime)
            {
                float k = (t - WindUp) / Bonk;
                swing = Mathf.LerpUnclamped(-1f, 1f, Ease.InCubic(k));
                bend = Mathf.Lerp(-28f, 18f, k);
                ItemScale = SpringSolver.VolumeY(1.25f);   // smear chop
            }
            else
            {
                float k = Mathf.Clamp01((t - ContactTime) / Rebound);
                if (!contacted) { contacted = true; onContact?.Invoke(); }
                // elastic rebound: 2 springy oscillations back to rest
                swing = (1f - Ease.InOutCubic(k)) * 0.9f + Ease.Wobble(k, 2f, 3.6f) * 0.35f;
                bend = 18f * Ease.Wobble(k, 2f, 3f);
                ItemScale = SpringSolver.VolumeY(1f - 0.12f * Ease.Wobble(Mathf.Clamp01(k * 1.5f), 1.5f, 4f));
            }
            float up = Mathf.Max(0f, -swing), down = Mathf.Max(0f, swing);
            HandPos = new Vector3(0.04f * up + 0.03f * down, 0.08f * up - 0.03f * down, -0.03f * up + 0.06f * down);
            HandEuler = new Vector3(-28f * up + 30f * down, 0f, -10f * up - 6f * down);
            ItemEuler = new Vector3(bend - 38f * up + 42f * down, 0f, 0f);   // the mallet arcs in the fist
            if (t >= Duration) T = -1f;
        }
    }
}
