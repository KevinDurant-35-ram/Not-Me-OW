using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 renovation strokes (hold LMB): rhythmic paint swipes instead of a sine bob.
    ///  Roller: vertical W-strokes - eased reversals, wrist arcs with the stroke direction, the Roller_Cylinder_Pivot spins
    ///          with stroke speed, and a springy press-in bounce on every contact reversal (+ a little paint splatter).
    ///  Brush:  horizontal sweeps with a wrist flick at each end.
    /// </summary>
    public class RenovationToolAnimator
    {
        public Vector3 HandPos, HandEuler;
        public float SpinDegPerSec;
        public int Strokes { get; private set; }
        /// <summary>Called at each stroke reversal (spawn splatter at the wall).</summary>
        public System.Action OnStroke;

        float phase, press, pressV, weight, weightV, lastDir;

        public void Tick(float dt, bool painting, bool brush)
        {
            HandPos = HandEuler = Vector3.zero; SpinDegPerSec = 0f;
            SpringSolver.Step(ref weight, ref weightV, painting ? 1f : 0f, 4f, 0.7f, dt);
            SpringSolver.Step(ref press, ref pressV, 0f, 7f, 0.25f, dt);
            if (weight < 0.002f && !painting) { phase = 0f; return; }
            float hz = brush ? 1.6f : 2.1f;
            if (painting) phase += dt * hz;
            float u = phase - Mathf.Floor(phase);                 // 0..1 per full stroke (down + up)
            // eased stroke: dwell a hair at the reversals, fast in the middle
            float s = Mathf.Sin(u * 2f * Mathf.PI);
            float stroke = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.7f);
            float vel = Mathf.Cos(u * 2f * Mathf.PI);
            float dir = Mathf.Sign(vel);
            if (painting && dir != lastDir && lastDir != 0f)
            {
                Strokes++;
                pressV += 1.6f;                                    // press-in contact bounce
                OnStroke?.Invoke();
            }
            lastDir = dir;
            float w = weight;
            if (!brush)
            {
                HandPos = new Vector3(-0.05f + stroke * 0.012f, 0.04f + stroke * 0.075f, 0.1f + press * 0.03f) * w;
                HandEuler = new Vector3(-vel * 9f + press * -6f, 0f, stroke * 7f + vel * 5f) * w;
                SpinDegPerSec = vel * 900f * w;
            }
            else
            {
                HandPos = new Vector3(-0.06f + stroke * 0.085f, 0.06f + Mathf.Abs(vel) * 0.01f, 0.1f + press * 0.025f) * w;
                HandEuler = new Vector3(press * -5f, -vel * 6f, stroke * 16f + vel * 10f) * w;
            }
        }
    }
}
