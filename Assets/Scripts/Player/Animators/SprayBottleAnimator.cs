using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 spray bottle: snappy lift, Trigger_Pivot squeeze with a recoil snap, wrist tilt, and a sloshing spring on the
    /// bottle body (the water keeps moving after the hand stops). Additive left-hand layer for PainterViewmodelRig.
    /// </summary>
    public class SprayBottleAnimator
    {
        public const float Duration = 0.34f;
        public float T { get; private set; } = -1f;
        public bool Active => T >= 0f;

        public Vector3 HandPos, HandEuler, ItemEuler;
        public float Trigger;
        public int Squeezes { get; private set; }

        Vector3 slosh, sloshV, lastHand, lastHandV;

        public void Play()
        {
            T = 0f;
            Squeezes++;
            sloshV += new Vector3(-140f, 0f, 90f);
        }

        /// <summary>handWorldDelta: how far the hand moved this frame (drives the slosh).</summary>
        public void Tick(float dt, Vector3 handLocalPos)
        {
            if (dt <= 0f) return;
            Vector3 v = (handLocalPos - lastHand) / dt;
            Vector3 a = (v - lastHandV) / dt;
            lastHand = handLocalPos; lastHandV = v;
            // slosh: the water lags the hand (spring on the bottle body)
            Vector3 drive = new Vector3(Mathf.Clamp(a.z * 0.6f, -60f, 60f), 0f, Mathf.Clamp(-a.x * 0.8f, -60f, 60f));
            SpringSolver.Step(ref slosh, ref sloshV, drive * 0.05f, 3.2f, 0.16f, dt);
            ItemEuler = new Vector3(slosh.x, 0f, slosh.z) * 0.35f;

            HandPos = Vector3.zero; HandEuler = Vector3.zero; Trigger = 0f;
            if (!Active) return;
            T += dt;
            float t = T;
            float lift = Ease.OutBack(Ease.Window(t, 0f, 0.07f), 2f) * (1f - Ease.InOutCubic(Ease.Window(t, 0.16f, 0.18f)));
            float squeeze = Ease.OutCubic(Ease.Window(t, 0.03f, 0.04f)) * (1f - Ease.InCubic(Ease.Window(t, 0.12f, 0.08f)));
            float recoil = Ease.Pulse(Ease.Window(t, 0.07f, 0.12f), 0.15f);
            HandPos = new Vector3(0.01f, 0.03f * lift + 0.012f * recoil, 0.09f * lift - 0.035f * recoil);
            HandEuler = new Vector3(-12f * lift + 9f * recoil, 0f, -6f * lift);
            Trigger = squeeze;
            if (t >= Duration) T = -1f;
        }
    }
}
