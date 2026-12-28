using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum PestAnimMode { Idle, Run, Attack, Fly, Struggle, Spin, Dizzy, Shiver, Wiggle, Frozen, Taunt, Leap }
    /// <summary>v8 face rig expressions (Mouth_* variants, brows, pupils). Tone rule: humiliation, not pain.</summary>
    public enum PestExpression { Neutral, Smug, Alarmed, Offended, Dizzy }

    /// <summary>
    /// Procedural character animation over the v2 pivot rigs. Layers:
    ///  - gait per species (diagonal cat trot with paw lift, mouse scurry, pigeon walk with the signature head pump)
    ///  - spring-driven secondary motion (body lean from acceleration, lagging 3-segment tails, floppy ears,
    ///    feather-tip whip on wings, squash &amp; stretch impulses)
    ///  - personality: blinking eyelids, head look-at toward the Painter, ear twitches, mode poses
    ///    (scratch, peck, gnaw, struggle, cartoon spin, dizzy stars, wet shiver, stuck tug, taunt, leap stretch)
    ///  - blackout eye glow via per-material-index MaterialPropertyBlocks.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PestProceduralAnimator : MonoBehaviour
    {
        struct Spring
        {
            public float x, v;
            public float Step(float target, float freq, float damp, float dt)
            {
                float w = 2f * Mathf.PI * freq;
                float a = w * w * (target - x) - 2f * damp * w * v;
                v += a * dt;
                x += v * dt;
                return x;
            }
        }

        class Bone
        {
            public Transform t;
            public Vector3 restPos, restScale;
            public Quaternion restRot;
            public Bone(Transform tr) { t = tr; restPos = tr.localPosition; restRot = tr.localRotation; restScale = tr.localScale; }
            public void Pose(Vector3 euler, Vector3 posOffset)
            {
                float blend = 1f - Mathf.Exp(-32f * Time.deltaTime);
                t.localRotation = Quaternion.Slerp(t.localRotation, restRot * Quaternion.Euler(euler), blend);
                t.localPosition = Vector3.Lerp(t.localPosition, restPos + posOffset, blend);
            }
        }

        public PestAnimMode Mode { get; private set; }
        /// <summary>v7 choreography inputs (re-applied every frame by whoever owns the pest right now).</summary>
        public Vector3 ExtraBodyEuler, ExtraHeadEuler;
        /// <summary>World-space acceleration of whatever is moving the pest (vertical shake): drives 2-3 frame whip lag.</summary>
        public Vector3 ExternalAccel;
        /// <summary>Volume squash pose for the body (1,1,1 = rest).</summary>
        public Vector3 BodyScale = Vector3.one;
        /// <summary>v9 (T4): 0..1 half-lidded smirk (taunts, coming back from a time-out).</summary>
        public float Smug;
        public float PancakeRemaining => pancakeT;
        public float WhipLag => whipY.x;
        public Vector3 CurrentBodyScale => body != null ? body.t.localScale : Vector3.one;
        float pancakeT;
        Spring whipY, whipX, popSquash;
        public bool EyeGlow { get; private set; }
        /// <summary>v8: expression currently shown by the face rig (derived from Mode / Smug unless forced).</summary>
        public PestExpression Expression { get; private set; }
        public bool HasFaceRig => mouths.Count > 0;
        PestExpression forcedExpr; float forcedT;
        readonly Dictionary<PestExpression, Renderer[]> mouths = new Dictionary<PestExpression, Renderer[]>();
        Bone browL, browR, pupilL, pupilR;
        Transform spiralL, spiralR;
        Renderer[] pupilRenders, spiralRenders;
        float browRaise;
        Spring browLift, browTilt;

        PestKind kind;
        Bone body, head, tail0, tail1, tail2, birdTail, legFL, legFR, legBL, legBR, legL, legR, wingL, wingR, tipL, tipR, earL, earR;
        Transform lidL, lidR, stars;
        Renderer[] lidRenders;
        float speed01, phase, blinkTimer = 2f, blinkT = -1f, twitchTimer = 1.5f, twitchT = -1f, earTwitchSide;
        Spring leanX, leanZ, squash, tailYaw0, tailYaw1, tailYaw2, tailPitch, earFlop, tipFlap, headYaw, headPitch;
        Vector3 lastPos, vel;
        readonly List<(Renderer r, int index)> eyes = new List<(Renderer, int)>();
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            var ai = GetComponent<PestBaseAI>();
            kind = ai != null ? ai.kind : PestKind.Cat;
            Bone B(string n) { var t = SfUtil.FindDeep(transform, n); return t != null ? new Bone(t) : null; }
            body = B("Body"); head = B("Head_Pivot");
            tail0 = B("Tail_Pivot"); tail1 = B("Tail_Mid_Pivot"); tail2 = B("Tail_Tip_Pivot");
            legFL = B("Leg_FL_Pivot"); legFR = B("Leg_FR_Pivot"); legBL = B("Leg_BL_Pivot"); legBR = B("Leg_BR_Pivot");
            legL = B("Leg_L_Pivot"); legR = B("Leg_R_Pivot");
            wingL = B("Wing_L_Pivot"); wingR = B("Wing_R_Pivot"); tipL = B("Wing_L_Tip_Pivot"); tipR = B("Wing_R_Tip_Pivot");
            earL = B("Ear_L_Pivot"); earR = B("Ear_R_Pivot");
            if (kind == PestKind.Bird) { birdTail = tail0; tail0 = null; }
            lidL = SfUtil.FindDeep(transform, "Eyelid_L_Pivot");
            lidR = SfUtil.FindDeep(transform, "Eyelid_R_Pivot");
            var lr = new List<Renderer>();
            if (lidL) lr.AddRange(lidL.GetComponentsInChildren<Renderer>(true));
            if (lidR) lr.AddRange(lidR.GetComponentsInChildren<Renderer>(true));
            lidRenders = lr.ToArray();
            SetLids(0f);
            mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("__eye")) eyes.Add((r, i));
            }
            BuildStars();
            BuildFaceRig(B);
            lastPos = transform.position;
            blinkTimer = Random.Range(1f, 4f);
        }

        void BuildStars()
        {
            stars = new GameObject("DizzyStars").transform;
            stars.SetParent(head != null ? head.t : transform, false);
            float h = kind == PestKind.Cat ? 0.36f : kind == PestKind.Bird ? 0.22f : 0.16f;
            stars.localPosition = new Vector3(0, h, 0.05f);
            var sh = Shader.Find("SixtyFun/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(sh) { name = "StarGold" };
            mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f));
            mat.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.2f) * 0.8f);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(stars, false);
                float a = i * 120f * Mathf.Deg2Rad;
                float r = kind == PestKind.Mouse ? 0.07f : 0.12f;
                s.transform.localPosition = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
                s.transform.localScale = new Vector3(1f, 0.35f, 1f) * (kind == PestKind.Mouse ? 0.03f : 0.05f);
                s.GetComponent<Renderer>().sharedMaterial = mat;
                s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            stars.gameObject.SetActive(false);
        }

        public void SetMode(PestAnimMode m, float speed) { Mode = m; speed01 = Mathf.Clamp(speed, 0f, 1.5f); }

        /// <summary>v8: show an expression for a while regardless of the mode (e.g. Offended after a dunk).</summary>
        public void ForceExpression(PestExpression e, float seconds) { forcedExpr = e; forcedT = seconds; }

        void BuildFaceRig(System.Func<string, Bone> B)
        {
            var mp = SfUtil.FindDeep(transform, "Mouth_Pivot");
            if (mp != null)
                foreach (PestExpression e in System.Enum.GetValues(typeof(PestExpression)))
                {
                    var m = SfUtil.FindDeep(transform, "Mouth_" + e);
                    if (m != null) mouths[e] = m.GetComponentsInChildren<Renderer>(true);
                }
            browL = B("Brow_L_Pivot"); browR = B("Brow_R_Pivot");
            pupilL = B("Pupil_L_Pivot"); pupilR = B("Pupil_R_Pivot");
            spiralL = SfUtil.FindDeep(transform, "Pupil_Spiral_L"); spiralR = SfUtil.FindDeep(transform, "Pupil_Spiral_R");
            var pr = new List<Renderer>(); var sr = new List<Renderer>();
            if (pupilL != null) pr.AddRange(pupilL.t.GetComponentsInChildren<Renderer>(true));
            if (pupilR != null) pr.AddRange(pupilR.t.GetComponentsInChildren<Renderer>(true));
            if (spiralL) sr.AddRange(spiralL.GetComponentsInChildren<Renderer>(true));
            if (spiralR) sr.AddRange(spiralR.GetComponentsInChildren<Renderer>(true));
            pupilRenders = pr.ToArray(); spiralRenders = sr.ToArray();
            if (browL != null && pupilL != null) browRaise = Vector3.Distance(browL.restPos, pupilL.restPos) * 0.35f;
            Expression = (PestExpression)(-1);
            ApplyExpression(PestExpression.Neutral);
        }

        PestExpression ExpressionFor()
        {
            if (forcedT > 0f) return forcedExpr;
            switch (Mode)
            {
                case PestAnimMode.Dizzy: return PestExpression.Dizzy;
                case PestAnimMode.Struggle: case PestAnimMode.Spin: case PestAnimMode.Leap: case PestAnimMode.Frozen: return PestExpression.Alarmed;
                case PestAnimMode.Shiver: case PestAnimMode.Wiggle: return PestExpression.Offended;
                case PestAnimMode.Taunt: case PestAnimMode.Attack: return PestExpression.Smug;
            }
            return Smug > 0.3f ? PestExpression.Smug : PestExpression.Neutral;
        }

        void ApplyExpression(PestExpression e)
        {
            if (e == Expression || mouths.Count == 0) { Expression = e; return; }
            Expression = e;
            foreach (var kv in mouths)
                foreach (var r in kv.Value) if (r != null) r.enabled = kv.Key == e || (kv.Key == PestExpression.Neutral && !mouths.ContainsKey(e));
            bool dz = e == PestExpression.Dizzy && spiralRenders.Length > 0;
            foreach (var r in pupilRenders) if (r != null) r.enabled = !dz;
            foreach (var r in spiralRenders) if (r != null) r.enabled = dz;
        }

        void UpdateFace(float dt, float t)
        {
            if (mouths.Count == 0) return;
            if (forcedT > 0f) forcedT -= dt;
            var e = ExpressionFor();
            ApplyExpression(e);
            // brows: lift (in local units of the head) + tilt (deg, inner end down = angry/offended)
            float lift = 0f, tilt = 0f, tiltL = 0f;
            switch (e)
            {
                case PestExpression.Smug: tiltL = 18f; lift = 0.2f; break;               // one cocked brow
                case PestExpression.Alarmed: lift = 1f; tilt = -8f; break;
                case PestExpression.Offended: lift = -0.35f; tilt = 22f; break;
                case PestExpression.Dizzy: tilt = Mathf.Sin(t * 6f) * 18f; lift = 0.3f; break;
            }
            browLift.Step(lift, 4f, 0.55f, dt);
            browTilt.Step(tilt, 4f, 0.55f, dt);
            Vector3 up = Vector3.up * (browLift.x * browRaise);
            browL?.Pose(new Vector3(0f, 0f, -browTilt.x - tiltL), up + (tiltL > 0f ? Vector3.up * browRaise * 0.6f : Vector3.zero));
            browR?.Pose(new Vector3(0f, 0f, browTilt.x), up);
            // pupils: shrink when alarmed, spin the spirals when dizzy
            float ps = e == PestExpression.Alarmed ? 0.72f : 1f;
            if (pupilL != null) pupilL.t.localScale = Vector3.Lerp(pupilL.t.localScale, pupilL.restScale * ps, 1f - Mathf.Exp(-dt * 14f));
            if (pupilR != null) pupilR.t.localScale = Vector3.Lerp(pupilR.t.localScale, pupilR.restScale * ps, 1f - Mathf.Exp(-dt * 14f));
            if (e == PestExpression.Dizzy)
            {
                if (spiralL) spiralL.Rotate(Vector3.forward, -540f * dt, Space.Self);
                if (spiralR) spiralR.Rotate(Vector3.forward, 540f * dt, Space.Self);
            }
        }

        /// <summary>Mallet: flattened (Y x0.30, XZ x1.50) for a beat, then pops back up with an elastic boing.</summary>
        public void Pancake(float seconds) { if (!Playtest.Greybox) pancakeT = seconds; }

        /// <summary>Squash (&lt;1) / stretch (&gt;1) impulse, e.g. landing, grab, leap.</summary>
        public void Kick(float amount) { if (!Playtest.Greybox) squash.v += (amount - 1f) * 14f; }

        public void SetEyeGlow(bool on)
        {
            EyeGlow = on;
            Color c = kind == PestKind.Cat ? new Color(0.85f, 1f, 0.25f) : kind == PestKind.Bird ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.3f, 0.8f);
            foreach (var (r, i) in eyes)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb, i);
                mpb.SetColor(EmissionId, on ? c * 4f : Color.black);
                r.SetPropertyBlock(mpb, i);
            }
        }

        void SetLids(float closed)
        {
            bool show = closed > 0.04f;
            foreach (var r in lidRenders) if (r != null && r.enabled != show) r.enabled = show;
            float s = Mathf.Lerp(0.05f, 1f, closed);
            if (lidL) lidL.localScale = new Vector3(1f, s, 1f);
            if (lidR) lidR.localScale = new Vector3(1f, s, 1f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            float t = Time.time;

            // ---- motion sensing (world velocity -> local lean)
            Vector3 p = transform.position;
            Vector3 delta = p - lastPos;
            Vector3 previous = vel;
            Vector3 measured = delta.sqrMagnitude > 1f ? Vector3.zero : delta / Time.deltaTime;
            vel = Vector3.Lerp(vel, measured, 1f - Mathf.Exp(-16f * dt));
            Vector3 accel = (vel - previous) / dt;
            lastPos = p;
            Vector3 localAcc = transform.InverseTransformDirection(accel);
            bool grounded = Mode == PestAnimMode.Run || Mode == PestAnimMode.Idle || Mode == PestAnimMode.Attack || Mode == PestAnimMode.Taunt;
            leanX.Step(grounded ? Mathf.Clamp(-localAcc.z * 0.8f, -14f, 14f) : 0f, 2.2f, 0.45f, dt);
            leanZ.Step(grounded ? Mathf.Clamp(localAcc.x * 0.8f, -14f, 14f) : 0f, 2.2f, 0.45f, dt);
            squash.Step(1f, 3.2f, 0.35f, dt);
            // whip lag: springs chase the external acceleration so head / tail / ears / legs trail 2-3 frames behind
            float ay = Mathf.Clamp(-ExternalAccel.y * 0.35f, -70f, 70f), ax = Mathf.Clamp(ExternalAccel.x * 0.2f, -40f, 40f);
            whipY.Step(ay, 4.2f, 0.22f, dt);
            whipX.Step(ax, 4.2f, 0.25f, dt);
            ExternalAccel = Vector3.zero;
            if (pancakeT > 0f) { pancakeT -= dt; if (pancakeT <= 0f) { popSquash.v += 9f; JuiceVfxPool.Play(Vfx.Stars, transform.position + Vector3.up * 0.3f, Quaternion.identity, null, 0.5f); } }
            popSquash.Step(0f, 3.4f, 0.22f, dt);

            // ---- per-mode targets
            float legSwing = 0f, legBias = 0f, legLift = 0f, legSplay = 0f;
            Vector3 bodyRot = Vector3.zero, bodyOff = Vector3.zero, headRot = Vector3.zero, headOff = Vector3.zero;
            float tailWag = 0f, tailUp = 0f, tailWhip = 0f, wingFlap = 0f, wingFold = 1f, earBack = 0f, lidTarget = 0f, lookWeight = 0f;
            float stride = kind == PestKind.Mouse ? 1.7f : kind == PestKind.Bird ? 1.3f : 1f;

            switch (Mode)
            {
                case PestAnimMode.Idle:
                    phase += dt * 2f;
                    bodyOff.y = Mathf.Sin(phase) * 0.003f;
                    bodyRot.x = Mathf.Sin(phase) * 1.2f;
                    tailWag = Mathf.Sin(t * 1.3f) * 22f; tailUp = 18f;
                    lookWeight = 1f;
                    break;
                case PestAnimMode.Run:
                    phase += dt * (7f + 11f * speed01) * stride;
                    legSwing = 34f * Mathf.Clamp01(speed01 + 0.25f);
                    legLift = kind == PestKind.Mouse ? 0.008f : 0.025f;
                    bodyOff.y = Mathf.Abs(Mathf.Sin(phase)) * (kind == PestKind.Mouse ? 0.01f : 0.02f) * Mathf.Clamp01(speed01 + 0.3f);
                    bodyRot.x = Mathf.Cos(phase * 2f) * 3f - 4f * speed01;
                    bodyRot.z = kind == PestKind.Bird ? Mathf.Sin(phase) * 8f : 0f;
                    headRot.x = -Mathf.Cos(phase * 2f) * 4f;
                    if (kind == PestKind.Bird) headOff.z = (0.0075f + 0.0175f * Mathf.Sin(phase * 2f));
                    tailWag = Mathf.Sin(phase * 0.5f) * 18f; tailUp = kind == PestKind.Cat ? 35f : 10f;
                    tailWhip = Mathf.Sin(phase) * 10f;
                    earBack = 25f * speed01;
                    break;
                case PestAnimMode.Attack:
                    phase += dt * 20f;
                    if (kind == PestKind.Cat)
                    {
                        bodyRot.x = -24f; bodyOff.y = 0.05f;
                        legBias = -75f; legSwing = 40f;
                        headRot.x = 12f + Mathf.Sin(phase * 0.5f) * 6f;
                        tailWag = Mathf.Sin(t * 10f) * 40f; tailUp = 50f; earBack = 35f;
                    }
                    else if (kind == PestKind.Bird)
                    {
                        float peck = Mathf.Max(0f, Mathf.Sin(phase * 0.9f));
                        headRot.x = 15f + peck * 45f; headOff.z = peck * 0.04f;
                        bodyRot.x = 10f + peck * 10f;
                        wingFlap = Mathf.Sin(phase * 0.5f) * 20f; wingFold = 0.6f;
                    }
                    else
                    {
                        headRot.x = 18f + Mathf.Sin(phase * 1.6f) * 14f;
                        bodyOff.y = Mathf.Abs(Mathf.Sin(phase * 1.6f)) * 0.004f;
                        tailWag = Mathf.Sin(t * 15f) * 35f; earBack = -10f + Mathf.Sin(phase) * 10f;
                    }
                    lidTarget = 0.25f;
                    break;
                case PestAnimMode.Fly:
                    phase += dt * 13f * Mathf.Max(0.75f, speed01);
                    wingFlap = Mathf.Sin(phase) * 58f; wingFold = 0f;
                    bodyOff.y = -Mathf.Sin(phase) * 0.012f;
                    bodyRot.x = -4f + Mathf.Cos(phase) * 3f;
                    headRot.x = -6f;
                    legBias = 40f;
                    tailUp = -8f;
                    break;
                case PestAnimMode.Struggle:
                    phase += dt * 17f;
                    legSwing = 60f; legBias = -15f; legSplay = 18f;
                    wingFlap = Mathf.Sin(phase * 1.4f) * 75f; wingFold = 0f;
                    headRot.y = Mathf.Sin(phase * 0.6f) * 40f; headRot.z = Mathf.Cos(phase * 0.85f) * 22f;
                    bodyRot.z = Mathf.Sin(phase * 0.45f) * 22f; bodyRot.y = Mathf.Cos(phase * 0.3f) * 15f;
                    tailWag = Mathf.Sin(phase * 0.9f) * 60f; tailWhip = Mathf.Sin(phase * 1.7f) * 30f;
                    earBack = 60f; lidTarget = 0.55f;
                    break;
                case PestAnimMode.Spin:
                    legBias = -50f; legSplay = 35f; wingFlap = 80f; wingFold = 0f;
                    tailUp = -40f; headRot.x = -25f; earBack = 70f; lidTarget = 1f;
                    break;
                case PestAnimMode.Dizzy:
                    headRot.y = Mathf.Sin(t * 4f) * 22f; headRot.z = Mathf.Cos(t * 4f) * 24f;
                    bodyRot.z = Mathf.Sin(t * 2f) * 9f; bodyRot.x = Mathf.Cos(t * 2f) * 5f;
                    legBias = 8f; legSplay = 12f; wingFold = 0.4f; wingFlap = 18f;
                    tailUp = -25f; tailWag = Mathf.Sin(t * 2f) * 15f; earBack = 40f; lidTarget = 0.6f;
                    break;
                case PestAnimMode.Shiver:
                    bodyOff = new Vector3(Mathf.Sin(t * 63f), 0, Mathf.Cos(t * 57f)) * 0.005f;
                    bodyOff.y = -0.02f;
                    headRot.x = 18f; tailUp = -30f; earBack = 55f; lidTarget = 0.5f; wingFold = 1f;
                    break;
                case PestAnimMode.Wiggle:
                    phase += dt * 14f;
                    bodyRot.z = Mathf.Sin(phase) * 13f; bodyRot.x = Mathf.Sin(phase * 0.5f) * 8f;
                    bodyOff.z = Mathf.Sin(phase * 0.5f) * 0.02f;
                    legSwing = 40f; headRot.y = Mathf.Sin(phase * 0.4f) * 35f;
                    tailWag = Mathf.Sin(phase * 0.8f) * 50f; wingFlap = Mathf.Sin(phase * 1.3f) * 45f; wingFold = 0f;
                    earBack = 40f; lidTarget = 0.3f;
                    break;
                case PestAnimMode.Taunt:
                    phase += dt * 6f;
                    if (kind == PestKind.Mouse) { bodyRot.x = -38f; bodyOff.y = 0.02f; legBias = -60f; legSwing = 25f; headRot.x = 8f; }
                    else if (kind == PestKind.Bird) { headOff.z = 0.004f + 0.016f * Mathf.Sin(phase * 2f); bodyRot.z = Mathf.Sin(phase) * 6f; }
                    else { headRot.z = Mathf.Sin(phase * 0.5f) * 14f; tailWag = Mathf.Sin(t * 4f) * 30f; tailUp = 55f; }
                    lookWeight = 1f;
                    break;
                case PestAnimMode.Leap:
                    legBias = 0f; legSplay = 0f; tailUp = -20f; headRot.x = -12f; earBack = 45f;
                    break;
                case PestAnimMode.Frozen:
                    legSplay = 22f; earBack = 20f; lidTarget = 0.15f;
                    break;
            }

            // ---- look-at the camera (the Painter)
            float yawT = 0f, pitchT = 0f;
            if (lookWeight > 0f && head != null && Camera.main != null)
            {
                Vector3 local = transform.InverseTransformPoint(Camera.main.transform.position) - (head.restPos + (body != null ? body.restPos : Vector3.zero));
                yawT = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -55f, 55f) * lookWeight;
                pitchT = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 20f) * lookWeight;
                if (Mathf.Abs(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg) > 120f) { yawT = 0f; pitchT = 0f; }
            }
            headYaw.Step(yawT, 1.6f, 0.7f, dt);
            headPitch.Step(pitchT, 1.6f, 0.7f, dt);

            // ---- blink & twitch
            blinkTimer -= dt;
            if (blinkTimer <= 0f && blinkT < 0f) { blinkT = 0f; blinkTimer = Random.Range(1.8f, 4.5f); }
            float blink = 0f;
            if (blinkT >= 0f) { blinkT += dt; blink = Mathf.Sin(Mathf.Clamp01(blinkT / 0.16f) * Mathf.PI); if (blinkT > 0.16f) blinkT = -1f; }
            UpdateFace(dt, t);
            float exprLid = Expression == PestExpression.Smug ? 0.5f : Expression == PestExpression.Offended ? 0.4f : 0f;
            SetLids(Mathf.Max(Mathf.Max(Mathf.Max(lidTarget, Smug * 0.5f), exprLid), blink));
            twitchTimer -= dt;
            if (twitchTimer <= 0f) { twitchTimer = Random.Range(1.2f, 3.5f); twitchT = 0f; earTwitchSide = Random.value < 0.5f ? -1f : 1f; }
            float twitch = 0f;
            if (twitchT >= 0f) { twitchT += dt; twitch = Mathf.Sin(Mathf.Clamp01(twitchT / 0.18f) * Mathf.PI) * 25f; if (twitchT > 0.18f) twitchT = -1f; }

            // ---- secondary springs
            float yawVel = Vector3.Dot(transform.right, vel) * 18f;
            tailYaw0.Step(tailWag - yawVel, 2.4f, 0.4f, dt);
            tailYaw1.Step(tailYaw0.x * 0.9f + tailWhip, 2.0f, 0.35f, dt);
            tailYaw2.Step(tailYaw1.x * 0.9f + tailWhip * 0.6f, 1.8f, 0.3f, dt);
            tailPitch.Step(-tailUp, 1.8f, 0.5f, dt);
            earFlop.Step(earBack + leanX.x * 1.5f, 3f, 0.3f, dt);
            tipFlap.Step(wingFlap, 3.5f, 0.35f, dt);

            // ---- apply
            float s = Mathf.Clamp(squash.x + popSquash.x * 0.35f, 0.6f, 1.5f);
            float wy = whipY.x, wx = whipX.x;
            if (body != null)
            {
                body.Pose(bodyRot + new Vector3(leanX.x, 0f, leanZ.x) + ExtraBodyEuler, bodyOff);
                Vector3 sq = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
                if (pancakeT > 0f) sq = new Vector3(1.5f, 0.3f, 1.5f);
                body.t.localScale = Vector3.Scale(body.restScale, Vector3.Scale(sq, BodyScale));
            }
            head?.Pose(headRot + new Vector3(headPitch.x, headYaw.x, 0f) + new Vector3(-leanX.x * 0.6f, 0, 0) + ExtraHeadEuler + new Vector3(wy * 0.6f, 0f, wx * 0.5f), headOff);
            tail0?.Pose(new Vector3(tailPitch.x + wy * 0.8f, tailYaw0.x + wx, 0f), Vector3.zero);
            tail1?.Pose(new Vector3(tailPitch.x * 0.5f + wy * 1.1f, tailYaw1.x + wx * 1.2f, 0f), Vector3.zero);
            tail2?.Pose(new Vector3(tailPitch.x * 0.3f + wy * 1.4f, tailYaw2.x + wx * 1.4f, 0f), Vector3.zero);
            legBias += wy * 0.7f; legSplay += Mathf.Abs(wy) * 0.4f;
            earFlop.x += wy * 0.9f;
            birdTail?.Pose(new Vector3(-tailUp * 0.5f + leanX.x, Mathf.Sin(t * 2f) * 4f, 0f), Vector3.zero);

            float ph = phase;
            void Leg(Bone b, float offset, float side)
            {
                if (b == null) return;
                float sw = Mathf.Sin(ph + offset);
                float lift = Mathf.Max(0f, Mathf.Cos(ph + offset)) * legLift;
                b.Pose(new Vector3(legBias + sw * legSwing, 0f, side * legSplay), new Vector3(0f, lift, 0f));
            }
            Leg(legFL, 0f, -1f); Leg(legBR, 0f, 1f); Leg(legFR, Mathf.PI, 1f); Leg(legBL, Mathf.PI, -1f);
            Leg(legL, 0f, -1f); Leg(legR, Mathf.PI, 1f);

            float fold = wingFold * 10f;
            wingL?.Pose(new Vector3(0f, -fold, -wingFlap), Vector3.zero);
            wingR?.Pose(new Vector3(0f, fold, wingFlap), Vector3.zero);
            float tipLag = (tipFlap.x - wingFlap) * 0.6f;
            tipL?.Pose(new Vector3(0f, -fold * 0.5f, -tipLag), Vector3.zero);
            tipR?.Pose(new Vector3(0f, fold * 0.5f, tipLag), Vector3.zero);

            earL?.Pose(new Vector3(-earFlop.x, 0f, earFlop.x * 0.4f + (earTwitchSide < 0 ? twitch : 0f)), Vector3.zero);
            earR?.Pose(new Vector3(-earFlop.x, 0f, -earFlop.x * 0.4f - (earTwitchSide > 0 ? twitch : 0f)), Vector3.zero);

            bool dizzy = Mode == PestAnimMode.Dizzy;
            if (stars != null)
            {
                if (stars.gameObject.activeSelf != dizzy) stars.gameObject.SetActive(dizzy);
                if (dizzy) stars.Rotate(Vector3.up, 360f * dt, Space.Self);
            }
        }
    }
}
