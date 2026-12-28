using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 camera choreography layered on top of the Painter's look (never fights it: every channel is additive and
    /// returns to zero). Two sources:
    ///  - Moves: keyframed AnimationCurve shots (boot wind-up dip, strike flick, shake pumps) played on scaled time, so a
    ///    hit-stop freezes the camera pose exactly on the impact frame;
    ///  - Kicks: spring-damped impulses (FOV punch, dutch roll snap, pitch kickback) settled on unscaled time.
    /// Channels: position offset (m, head local), pitch (deg, + = nose up), roll (deg, + = tilt left / CCW), FOV (deg).
    /// Also provides the beat-locked walk bob (lowest point exactly on each footstep).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public class CinematicCameraRig : MonoBehaviour, IRoundResettable
    {
        public class Move
        {
            public string name;
            public float duration;
            public AnimationCurve posY, posZ, pitch, roll, fov;
            public float weight = 1f;
            public Move(string n, float d) { name = n; duration = d; }
        }

        class Running { public Move move; public float t; }

        public Vector3 PosOffset { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public float Fov { get; private set; }
        public int MovesPlayed { get; private set; }
        public string LastMove { get; private set; }
        /// <summary>Peak absolute FOV offset since the last ResetStats (tests).</summary>
        public float PeakFov { get; private set; }
        public float PeakRoll { get; private set; }
        public float PeakPitch { get; private set; }

        readonly List<Running> running = new List<Running>(4);
        float kPitch, kPitchV, kRoll, kRollV, kFov, kFovV, kPosY, kPosYV;
        float sustainedFov, sustainedFovTarget;

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            running.Clear();
            kPitch = kPitchV = kRoll = kRollV = kFov = kFovV = kPosY = kPosYV = 0f;
            sustainedFov = sustainedFovTarget = 0f;
            PosOffset = Vector3.zero; Pitch = Roll = Fov = 0f;
        }

        public void ResetStats() { PeakFov = PeakRoll = PeakPitch = 0f; MovesPlayed = 0; LastMove = null; }

        float Scale => SettingsManager.Instance != null && !SettingsManager.Instance.screenShake ? 0.35f : 1f;

        public void Play(Move m)
        {
            if (m == null) return;
            MovesPlayed++;
            LastMove = m.name;
            if (Playtest.Greybox) return;   // D3: no camera choreography
            running.Add(new Running { move = m, t = 0f });
        }

        public void Stop(string name) { running.RemoveAll(r => r.move.name == name); }

        /// <summary>Spring impulse in channel units (snaps out, overshoots a hair, settles in ~0.3s).</summary>
        public void Kick(float pitch = 0f, float roll = 0f, float fov = 0f, float posY = 0f)
        {
            if (Playtest.Greybox) return;
            float s = Scale;
            kPitchV += pitch * 26f * s;
            kRollV += roll * 26f * s;
            kFovV += fov * 24f * s;
            kPosYV += posY * 26f * s;
        }

        /// <summary>A held FOV offset (speed boost) that eases in and out.</summary>
        public void SetSustainedFov(float degrees) { sustainedFovTarget = degrees; }

        /// <summary>Beat-locked bob: u = progress through the current stride (0 = foot plant), side alternates per step.</summary>
        public static Vector2 BeatBob(float u, int step, float amp)
        {
            float lift = Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)));
            float y = -(1f - lift) * amp;                                 // lowest exactly on the plant
            float x = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) * amp * 0.45f * ((step & 1) == 0 ? 1f : -1f);
            return new Vector2(x, y);
        }

        static float Eval(AnimationCurve c, float t) => c != null ? c.Evaluate(t) : 0f;

        /// <summary>Advances moves (scaled dt) and kicks (unscaled dt). Driven by PainterController right before it poses the head.</summary>
        public void Tick(float dt, float udt)
        {
            float pY = 0f, pZ = 0f, pitch = 0f, roll = 0f, fov = 0f;
            for (int i = running.Count - 1; i >= 0; i--)
            {
                var r = running[i];
                r.t += dt;
                float t = Mathf.Min(r.t, r.move.duration);
                float w = r.move.weight;
                pY += Eval(r.move.posY, t) * w;
                pZ += Eval(r.move.posZ, t) * w;
                pitch += Eval(r.move.pitch, t) * w;
                roll += Eval(r.move.roll, t) * w;
                fov += Eval(r.move.fov, t) * w;
                if (r.t >= r.move.duration) running.RemoveAt(i);
            }
            SpringSolver.Step(ref kPitch, ref kPitchV, 0f, 3.4f, 0.42f, udt);
            SpringSolver.Step(ref kRoll, ref kRollV, 0f, 3.2f, 0.4f, udt);
            SpringSolver.Step(ref kFov, ref kFovV, 0f, 3.0f, 0.45f, udt);
            SpringSolver.Step(ref kPosY, ref kPosYV, 0f, 3.6f, 0.5f, udt);
            sustainedFov = SfUtil.Damp(sustainedFov, sustainedFovTarget, 6f, udt);

            float s = Scale;
            PosOffset = new Vector3(0f, pY * s + kPosY, pZ * s);
            Pitch = pitch * s + kPitch;
            Roll = roll * s + kRoll;
            Fov = fov * s + kFov + sustainedFov;
            PeakFov = Mathf.Max(PeakFov, Mathf.Abs(Fov - sustainedFov));
            PeakRoll = Mathf.Max(PeakRoll, Mathf.Abs(Roll));
            PeakPitch = Mathf.Max(PeakPitch, Mathf.Abs(Pitch));
        }
    }
}
