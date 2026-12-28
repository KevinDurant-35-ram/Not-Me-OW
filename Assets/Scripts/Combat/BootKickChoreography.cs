using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v9 tone pass (T3): the F-key move is a MOP-STICK SLAP SHOT, hockey style - no foot ever touches an animal.
    /// (Code names keep "Boot" so saves, tests and the upgrade tree stay stable; everything on screen is the stick.)
    /// Keyframed, eased (no linear in-betweens), same beats as v7:
    ///  1 WIND-UP 0.22s    camera dips -0.08m, nose down 4, roll -3.5, FOV -4; the hands drop to the grip below the frame,
    ///                     the stick swings up and back over the right shoulder (blade high), trembling with tension.
    ///  2 STRIKE 0.06s     the blade whips down and across lower centre with a x1.28 smear + white streak; camera FOV +10,
    ///                     pitch flick +6, roll snap +2.5. Contact (and the 0.07s hit-stop) lands at 0.25s.
    ///  3 FOLLOW 0.38s     the blade sails up-left past the target, elastic wobble, then drops out of frame.
    /// Output is the stick pivot (top of the grip) pose in viewmodel sway-root space; the shaft hangs along the pivot's -Y,
    /// the blade toes along +Z. The camera shot is a CinematicCameraRig.Move.
    /// </summary>
    public class BootKickChoreography
    {
        public const float WindUp = 0.22f, Strike = 0.06f, Follow = 0.38f;
        public const float Duration = WindUp + Strike + Follow;
        public const float ContactTime = WindUp + Strike * 0.5f;
        public const string MoveName = "SlapShot";

        public enum Phase { Idle, WindUp, Strike, Follow }

        public float T { get; private set; } = -1f;
        public bool Active => T >= 0f;
        public Phase Current => !Active ? Phase.Idle : T < WindUp ? Phase.WindUp : T < WindUp + Strike ? Phase.Strike : Phase.Follow;
        public bool Streaking => Active && T >= WindUp - 0.01f && T < WindUp + Strike + 0.08f;

        // ---- outputs (sway-root space; names kept from the boot era)
        public Vector3 BootPos, BootEuler, BootScale = Vector3.one;
        public Vector3 HandLOffset, HandROffset, HandLEuler, HandREuler;
        public bool BootVisible;

        // grip positions and shaft directions (grip -> blade)
        static readonly Vector3 GripRest = new Vector3(0.3f, -0.95f, 0.18f), DirRest = new Vector3(0.3f, -0.8f, 0.5f);
        static readonly Vector3 GripCocked = new Vector3(0.3f, -0.36f, 0.24f), DirCocked = new Vector3(0.6f, 0.72f, -0.2f);
        static readonly Vector3 GripThrough = new Vector3(0.12f, -0.44f, 0.34f), DirThrough = new Vector3(-0.32f, -0.3f, 0.9f);
        static readonly Vector3 GripHigh = new Vector3(-0.04f, -0.36f, 0.34f), DirHigh = new Vector3(-0.85f, 0.4f, 0.35f);
        static readonly Vector3 GripGone = new Vector3(-0.12f, -0.95f, 0.25f), DirGone = new Vector3(-0.6f, -0.6f, 0.5f);
        static readonly Vector3 ToeHint = new Vector3(-1f, 0f, 0.15f);   // the blade toe points along the swing (to the left)

        float wobble, wobbleV;
        bool wobbleKicked;

        static Quaternion Aim(Vector3 dir)
        {
            dir.Normalize();
            Vector3 toe = Vector3.ProjectOnPlane(ToeHint, dir);
            if (toe.sqrMagnitude < 1e-4f) toe = Vector3.ProjectOnPlane(Vector3.forward, dir);
            return Quaternion.LookRotation(toe.normalized, -dir);   // local -Y = shaft, local +Z = toe
        }

        public void Play() { T = 0f; wobble = 0f; wobbleV = 0f; wobbleKicked = false; }
        /// <summary>Start mid-move (e.g. right at the strike for a slap out of the hands).</summary>
        public void PlayAt(float t) { Play(); T = Mathf.Clamp(t, 0f, Duration - 0.01f); }
        public void Cancel() { T = -1f; BootVisible = false; }

        /// <summary>Advance (scaled dt: hit-stop freezes the pose on the impact frame).</summary>
        public void Tick(float dt)
        {
            if (!Active) { BootVisible = false; HandLOffset = HandROffset = HandLEuler = HandREuler = Vector3.zero; return; }
            T += dt;
            float t = T;
            BootVisible = t < Duration;
            Vector3 pos;
            Quaternion rot;
            float smear = 1f, grip;
            if (t < WindUp)
            {
                float k = Ease.OutBack(t / WindUp, 1.2f);
                pos = Vector3.LerpUnclamped(GripRest, GripCocked, k);
                rot = Quaternion.SlerpUnclamped(Aim(DirRest), Aim(DirCocked), Ease.InOutCubic(t / WindUp));
                float tension = Mathf.Clamp01((t - 0.1f) / 0.12f);
                pos += new Vector3(Mathf.Sin(t * 233f), Mathf.Sin(t * 191f + 1f), 0f) * 0.004f * tension;   // trembling
                grip = Ease.InOutCubic(t / WindUp);
            }
            else if (t < WindUp + Strike)
            {
                float k = (t - WindUp) / Strike;
                float e = Ease.InCubic(k) * 0.6f + k * 0.4f;
                pos = Vector3.LerpUnclamped(GripCocked, GripThrough, e);
                rot = Quaternion.SlerpUnclamped(Aim(DirCocked), Aim(DirThrough), e);
                smear = 1.28f;
                grip = 1f;
            }
            else
            {
                float k = (t - WindUp - Strike) / Follow;
                if (!wobbleKicked) { wobbleKicked = true; wobbleV = 260f; }
                float o = Ease.OutBack(Mathf.Clamp01(k / 0.35f), 2.2f);
                float g = Ease.InCubic(Mathf.Clamp01((k - 0.45f) / 0.55f));
                pos = Vector3.LerpUnclamped(Vector3.LerpUnclamped(GripThrough, GripHigh, o), GripGone, g);
                rot = Quaternion.SlerpUnclamped(Quaternion.SlerpUnclamped(Aim(DirThrough), Aim(DirHigh), o), Aim(DirGone), g);
                smear = Mathf.Lerp(1.12f, 1f, Mathf.Clamp01(k / 0.2f));
                grip = 1f - Ease.InCubic(Mathf.Clamp01((k - 0.55f) / 0.45f));
            }
            SpringSolver.Step(ref wobble, ref wobbleV, 0f, 6f, 0.18f, dt);   // elastic shaft wobble after the overshoot
            BootPos = pos;
            BootEuler = (rot * Quaternion.Euler(wobble * 0.08f, 0f, wobble * 0.04f)).eulerAngles;
            BootScale = SpringSolver.VolumeZ(smear);
            // both gloves drop to the grip just below the frame
            HandLOffset = new Vector3(0.1f, -0.2f, 0.04f) * grip;
            HandROffset = new Vector3(0.03f, -0.18f, 0.03f) * grip;
            HandLEuler = new Vector3(-18f, 0f, -12f) * grip;
            HandREuler = new Vector3(-18f, 0f, 8f) * grip;
            if (t >= Duration) { T = -1f; BootVisible = false; }
        }

        /// <summary>The camera shot that rides along (pitch + = nose up, roll + = tilt left).</summary>
        public static CinematicCameraRig.Move CameraMove()
        {
            float a = WindUp, b = WindUp + Strike, d = Duration;
            return new CinematicCameraRig.Move(MoveName, d)
            {
                posY = Ease.Curve(0f, 0f, a, -0.08f, b, 0.012f, b + 0.14f, -0.01f, d, 0f),
                pitch = Ease.Curve(0f, 0f, a, -4f, b, 6f, b + 0.16f, -1f, d, 0f),
                roll = Ease.Curve(0f, 0f, a, -3.5f, b, 2.5f, b + 0.12f, -0.8f, d, 0f),
                fov = Ease.Curve(0f, 0f, a, -4f, b, 10f, b + 0.18f, 2f, d, 0f),
            };
        }
    }
}
