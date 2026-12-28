using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The living layer between the clip and the face: the body bends into turns, rocks with acceleration, sinks on landing, breathes,
    /// follows steps, and the paws stay where the clip planted them (leg IK). Visual only: never moves the cat itself.
    /// Order: Animator, this, CharacterFace.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class CatMotion : MonoBehaviour
    {
        [Header("Turning")]
        public float bendPerYaw = 0.085f;        // degrees of spine per degree/second
        public float maxBend = 60f;
        public float leanPerYaw = 0.045f, maxLean = 22f;
        [Header("Weight")]
        public float pitchPerAccel = 0.22f;
        public float landDip = 0.24f;            // how much of the fall speed goes into the knees
        public float loose = 1f;                 // above 1 the body swings on after a turn (set by CatLife)
        [Header("Rest")]
        public float breath = 1.1f;

        class Leg { public Transform up, lo, paw; public Quaternion upRest, loRest, pawRest, rot; public Vector3 at; public float step; }

        PlayerCat cat;
        Transform hips, spine, spine2, chest, neck, head;
        Transform[] trunk; Quaternion[] trunkRest; Vector3 hipsPos;
        readonly Transform[] tail = new Transform[8];
        readonly Leg[] legs = new Leg[4];        // back left, front left, back right, front right: same order as CharacterAnimator.PawDown
        Vector3 lastPos; float lastYaw, lastSpeed, yawRate, accel, speed;
        float bend, bendV, hipBend, tailBend, tipBend, lean, pitch, pitchV, dip, dipV, slope, rise, breathT, effort, carry;
        bool ready;

        // contact with the world: a paw (or the whole body) goes to the real point, the body leans or hops after it
        Vector3 touchAt; float touchT = 9f, touchIn = 0.1f; CatTouch touch;
        Vector3 wallAt, wallN, wallShift; float wallW; bool wallNow, wallRun;
        readonly Vector3[] pawWas = new Vector3[4]; readonly float[] off = new float[4];
        float sway, swayV;
        // ---- impacts: the picture is thrown about on springs, the cat in the world is not
        Transform root; Vector3 kick, kickV, strain, gripL, gripR; float squash, squashV, stretch, climb, climbTo, climbRate = 20f, gripW, gripNow; TrailRenderer[] slash; float slashUntil;
        /// <summary>How high the picture hangs on the wall.</summary>
        public float Height => climb;
        public void Kick(Vector3 v) => kickV = Vector3.ClampMagnitude(kickV + v, 4.5f);
        /// <summary>Above zero = tall and thin, below = short and wide.</summary>
        public void Squash(float v) => squashV = Mathf.Clamp(squashV + v, -6f, 6f);
        public void Climb(float height, float rate) { climbTo = height; climbRate = rate; }
        public void Strain(Vector3 offset) => strain = offset;
        /// <summary>Both front paws hold on to these points.</summary>
        public void Grip(Vector3 left, Vector3 right, float weight) { gripW = weight; if (weight > 0f) { gripL = left; gripR = right; } }
        public Vector3 Paw(bool left) => ready ? legs[left ? 1 : 3].paw.position : transform.position + Vector3.up * 0.4f;

        static Material slashMat;
        /// <summary>White claw streaks behind the front paws for so long.</summary>
        public void Slash(float seconds)
        {
            if (!ready) return;
            if (slash == null)
            {
                if (slashMat == null) { slashMat = EmergentMessSystem.MakeTransparentUnlit("ClawSlash"); slashMat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.86f, 0.72f)); }
                slash = new TrailRenderer[2];
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject("Slash") { layer = gameObject.layer }; go.transform.SetParent(legs[1 + i * 2].paw, false);
                    var r = slash[i] = go.AddComponent<TrailRenderer>(); r.sharedMaterial = slashMat; r.time = 0.13f; r.minVertexDistance = 0.02f; r.widthCurve = new AnimationCurve(new Keyframe(0f, 0.075f), new Keyframe(1f, 0f)); r.numCapVertices = 2; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.emitting = false;
                }
            }
            slashUntil = Time.time + seconds; foreach (var r in slash) if (!r.emitting) { r.Clear(); r.emitting = true; }
        }
        const float Arm = 0.17f, Pad = 0.045f, Hold = 0.07f, Back = 0.26f;
        /// <summary>Degrees the head rolls under the weight of the roller.</summary>
        public float Sway => sway * carry;

        void Awake()
        {
            cat = GetComponent<PlayerCat>();
            hips = Find("Hips"); spine = Find("Spine"); spine2 = Find("Spine2"); chest = Find("Chest"); neck = Find("Neck"); head = Find("Head");
            for (int i = 0; i < tail.Length; i++) tail[i] = Find("Tail" + (i + 1));
            string[] names = { "B.L", "F.L", "B.R", "F.R" };
            root = hips != null ? hips.parent : null;
            ready = hips != null && spine != null && spine2 != null && chest != null && neck != null && head != null;
            for (int i = 0; i < 4; i++)
            {
                var l = legs[i] = new Leg { up = Find("UpLeg" + names[i]), lo = Find("LoLeg" + names[i]), paw = Find("Paw" + names[i]) };
                if (l.up == null || l.lo == null || l.paw == null) { ready = false; continue; }
                l.upRest = l.up.localRotation; l.loRest = l.lo.localRotation; l.pawRest = l.paw.localRotation;
            }
            if (!ready) { Debug.LogWarning("[Cats] CatMotion: unexpected skeleton on " + name); enabled = false; return; }
            trunk = new[] { hips, spine, spine2, chest, neck };
            trunkRest = System.Array.ConvertAll(trunk, t => t.localRotation); hipsPos = hips.localPosition;
            Settle();
        }

        Transform Find(string n) => SfUtil.FindDeep(transform, n);

        /// <summary>Forget all momentum: after a teleport.</summary>
        void Settle()
        {
            lastPos = transform.position; lastYaw = transform.eulerAngles.y;
            yawRate = accel = lastSpeed = speed = 0f;
        }

        /// <summary>Touched the floor with this downward speed (m/s): the knees take it.</summary>
        public void Land(float fallSpeed)
        {
            dipV -= fallSpeed * landDip;
            pitchV += fallSpeed * 14f;
        }

        /// <summary>Be at this point after so many seconds, then let go. The cat itself does not move, only its picture.</summary>
        public void Touch(Vector3 at, float seconds, CatTouch with)
        {
            touch = with; touchAt = at; touchIn = Mathf.Max(0.02f, seconds); touchT = with == CatTouch.None ? 9f : 0f;
        }

        /// <summary>Call every frame while clawing: standing, both front paws rake the wall; running, the one next to it.</summary>
        public void Wall(Vector3 at, Vector3 normal, bool running) { wallAt = at; wallN = normal; wallRun = running; wallNow = true; }

        /// <summary>Everything below multiplies onto the animated pose, so start from rest: curves the importer dropped as constant never pile up.</summary>
        void Update()
        {
            for (int i = 0; i < trunk.Length; i++) trunk[i].localRotation = trunkRest[i];
            hips.localPosition = hipsPos;
            for (int i = 0; i < 4; i++) { var l = legs[i]; l.up.localRotation = l.upRest; l.lo.localRotation = l.loRest; l.paw.localRotation = l.pawRest; }
        }

        static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        static void Spring(ref float x, ref float v, float goal, float stiff, float damp, float h) { v += ((goal - x) * stiff - v * damp) * h; x += v * h; }
        static void Turn(Transform t, float angle, Vector3 axis) => t.rotation = Quaternion.AngleAxis(angle, axis) * t.rotation;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            bool own = cat == null || (cat.Free && !cat.Tumbling) || cat.Scripted;       // in hands, in a drum or tumbling the clip has it all
            bool ground = own && (cat == null || cat.Grounded || cat.Scripted);
            if (dt > 0f) { Sense(dt, own, ground); Impacts(dt, own, ground); }

            Vector3 up = Vector3.up, right = transform.right;
            // ---- the bend: chest leads, hips lag, the tail finishes the line
            Turn(hips, -0.45f * hipBend, up);
            Turn(spine, 0.28f * bend, up); Turn(spine2, 0.34f * bend, up); Turn(chest, 0.34f * bend, up); Turn(neck, 0.2f * bend, up);
            for (int i = 0; i < tail.Length; i++) if (tail[i] != null) Turn(tail[i], -0.09f * Mathf.Lerp(tailBend, tipBend, i / 7f), up);
            // ---- breathing, and the roller held high
            float b = Mathf.Sin(breathT) * (breath + effort * 1.6f) * (1f - Mathf.Clamp01(speed / 0.6f)) * (ground ? 1f : 0f);
            Turn(spine2, -b, right); Turn(chest, -0.6f * b, right); Turn(neck, 1.2f * b - 18f * carry, right); Turn(head, -10f * carry, right);
            if (carry > 0.01f) { Turn(neck, 0.5f * Sway, up); Turn(head, Sway, transform.forward); }

            // ---- lean, lunge or hop so that the paws can get there
            float hit = touchT < touchIn ? Mathf.SmoothStep(0f, 1f, touchT / touchIn) : 1f - Mathf.SmoothStep(0f, 1f, (touchT - touchIn - Hold) / Back);
            Contact(dt, hit);

            // ---- body weight, with the paws left where the clip put them
            for (int i = 0; i < 4; i++) { legs[i].at = legs[i].paw.position + up * legs[i].step; legs[i].rot = legs[i].paw.rotation; }
            bool paws = Paws(dt, hit);
            if (!paws && Mathf.Abs(dip) + Mathf.Abs(rise) < 0.0005f && Mathf.Abs(pitch) + Mathf.Abs(slope) + Mathf.Abs(lean) < 0.1f) return;
            hips.position += up * (Mathf.Clamp(dip, -0.085f, 0.02f) + rise);
            Turn(hips, pitch - slope, right);
            Turn(hips, lean, transform.forward);
            Turn(neck, -0.6f * (pitch - slope), right);                                   // the head stays level
            for (int i = 0; i < 4; i++) Reach(legs[i]);
        }

        /// <summary>Moves the whole picture towards the thing being touched, never the cat.</summary>
        void Contact(float dt, float hit)
        {
            Vector3 shoulder = (legs[1].up.position + legs[3].up.position) * 0.5f, move = Vector3.zero;
            if (hit > 0f)
            {
                Vector3 to = touchAt - shoulder; float keep = Arm;
                if (touch == CatTouch.Body) { to.y = 0f; keep = 0.14f; }
                Vector3 need = to.magnitude > keep ? to.normalized * (to.magnitude - keep) : Vector3.zero;
                float y = Mathf.Clamp(need.y, 0f, 0.95f); need.y = 0f;
                move = (Vector3.ClampMagnitude(need, 0.42f) + Vector3.up * y) * hit;
            }
            Vector3 goal = Vector3.zero;
            if (wallNow)
            {
                Vector3 from = wallRun ? legs[WallLeg].up.position : shoulder;
                float d = Vector3.Dot(from - wallAt, wallN) - (wallRun ? 0.12f : 0.15f);
                goal = -wallN * Mathf.Clamp(d, -0.1f, wallRun ? 0.24f : 0.36f);
            }
            wallShift = Vector3.Lerp(wallShift, goal, Ease(14f, dt));
            hips.position += move + wallShift + kick + strain * gripFade + up_ * climb;
            Room(dt);
        }

        static SphereCollider ball; static readonly Collider[] near = new Collider[12]; Vector3 room;
        /// <summary>The picture leaps, leans and swings while the cat stays where it is: where its head or chest would end up inside a cupboard, a shelf or a wall, the whole picture is moved out.</summary>
        void Room(float dt)
        {
            if (cat == null || !cat.Free) { room = Vector3.zero; return; }
            if (ball == null) { var g = new GameObject("CatRoomProbe") { layer = 2, hideFlags = HideFlags.HideInHierarchy }; g.transform.position = Vector3.down * 500f; ball = g.AddComponent<SphereCollider>(); ball.isTrigger = true; ball.radius = 0.085f; }
            Vector3 push = Vector3.zero; int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            for (int pass = 0; pass < 2; pass++)
                foreach (var bone in new[] { head, chest })
                {
                    Vector3 at = bone.position + push; int n = Physics.OverlapSphereNonAlloc(at, ball.radius, near, mask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) if (Physics.ComputePenetration(ball, at, Quaternion.identity, near[i], near[i].transform.position, near[i].transform.rotation, out var dir, out float deep)) { push += dir * deep; at += dir * deep; }
                }
            push = Vector3.ClampMagnitude(push, 0.45f); if (push.y < 0f && climb < -push.y) push.y = -Mathf.Max(0f, climb);              // never into the floor
            room = Vector3.Lerp(room, push, Ease(push.sqrMagnitude > room.sqrMagnitude ? 45f : 12f, dt)); hips.position += room;
        }

        int WallLeg => Vector3.Dot(transform.right, -wallN) > 0f ? 3 : 1;

        /// <summary>Aims the front paws. True when the legs have to be solved.</summary>
        bool Paws(float dt, float hit)
        {
            wallW = Mathf.MoveTowards(wallW, wallNow ? 1f : 0f, dt * 9f);
            bool any = false; gripNow = Mathf.MoveTowards(gripNow, gripW, dt * 14f);
            for (int i = 1; i < 4; i += 2)
            {
                var l = legs[i];
                if (gripNow > 0f) { l.at = Vector3.Lerp(l.at, i == 1 ? gripL : gripR, gripNow); any = true; if (gripNow > 0.5f) continue; }
                // while the clip pulls the paw down (or back, on the run) the claws are in; on the way up they are out
                Vector3 local = transform.InverseTransformPoint(l.paw.position), v = dt > 0f ? (local - pawWas[i]) / dt : Vector3.zero; pawWas[i] = local;
                off[i] = Mathf.Lerp(off[i], (wallRun ? v.z : v.y) > 0.25f ? 0.06f : 0f, Ease(26f, dt));
                if (wallW > 0f && (!wallRun || i == WallLeg))
                {
                    l.at -= wallN * ((Vector3.Dot(l.at - wallAt, wallN) - Pad - off[i]) * wallW); any = true;
                }
                if (hit > 0f && (touch == CatTouch.BothPaws || (touch == CatTouch.RightPaw && i == 3)))
                {
                    Vector3 goal = touchAt - (touchAt - l.up.position).normalized * Pad;
                    if (touch == CatTouch.BothPaws) goal += transform.right * (i == 3 ? 0.055f : -0.055f);
                    l.at = Vector3.Lerp(l.at, goal, hit); any = true;
                }
            }
            wallNow = false;
            return any;
        }

        static readonly Vector3 up_ = Vector3.up; float gripFade = 1f;
        void Impacts(float dt, bool own, bool ground)
        {
            if (!own) { kick = kickV = strain = Vector3.zero; squash = squashV = stretch = 0f; climb = climbTo = 0f; gripW = gripNow = 0f; }
            float h = Mathf.Min(dt, 0.033f);
            kickV += (-kick * 420f - kickV * 24f) * h; kick += kickV * h;
            // in the air the body follows its speed: long on the way up and down, round at the top
            float vy = own && !ground && cat != null ? cat.FallSpeed : 0f; stretch = Mathf.Lerp(stretch, Mathf.Clamp(Mathf.Abs(vy) * 0.03f - 0.05f, -0.05f, 0.17f) * (own && !ground ? 1f : 0f), Ease(18f, dt));
            Spring(ref squash, ref squashV, 0f, 380f, 17f, h); squash = Mathf.Clamp(squash, -0.26f, 0.24f);
            climb = Mathf.Lerp(climb, climbTo, Ease(climbRate, dt)); if (climbTo == 0f && Mathf.Abs(climb) < 0.002f) climb = 0f;
            float s = squash + stretch; if (root != null) root.localScale = new Vector3(1f - s * 0.55f, 1f + s, 1f - s * 0.55f);
            if (slash != null && Time.time > slashUntil && slash[0].emitting) foreach (var r in slash) r.emitting = false;
        }

        void Sense(float dt, bool own, bool ground)
        {
            Vector3 p = transform.position, step = p - lastPos; float yaw = transform.eulerAngles.y;
            if (step.sqrMagnitude > 1f) { Settle(); step = Vector3.zero; }
            lastPos = p; step.y = 0f;
            float turn = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -900f, 900f); lastYaw = yaw;
            yawRate = Mathf.Lerp(yawRate, own ? turn : 0f, Ease(20f, dt));
            speed = cat != null && !cat.Scripted ? cat.Velocity.magnitude : step.magnitude / dt;
            float h = Mathf.Min(dt, 0.033f);
            accel = Mathf.Lerp(accel, ground ? Mathf.Clamp((speed - lastSpeed) / dt, -60f, 60f) : 0f, Ease(14f, dt)); lastSpeed = speed;

            Spring(ref bend, ref bendV, Mathf.Clamp(yawRate * bendPerYaw, -maxBend, maxBend) * (ground ? 1f : 0.6f), 400f, 27f / loose, h);
            hipBend = Mathf.Lerp(hipBend, bend, Ease(18f, dt));
            tailBend = Mathf.Lerp(tailBend, bend, Ease(11f, dt)); tipBend = Mathf.Lerp(tipBend, tailBend, Ease(9f, dt));
            lean = Mathf.Lerp(lean, ground ? Mathf.Clamp(-yawRate * leanPerYaw, -maxLean, maxLean) * Mathf.Clamp01(speed / 5f) : 0f, Ease(12f, dt));
            Spring(ref pitch, ref pitchV, Mathf.Clamp(-accel * pitchPerAccel, -11f, 9f), 260f, 22f / loose, h);
            pitch = Mathf.Clamp(pitch, -16f, 16f);
            Spring(ref dip, ref dipV, 0f, 240f, 20f, h);
            if (!own) { dip = dipV = pitch = pitchV = lean = 0f; }
            else if (!ground) { dip = Mathf.MoveTowards(dip, 0f, dt); dipV = 0f; }

            effort = Mathf.MoveTowards(effort, Mathf.Clamp01(speed / 6f), dt * (speed > 1f ? 0.5f : 0.22f));
            breathT = Mathf.Repeat(breathT + dt * Mathf.Lerp(3f, 13f, effort), 2f * Mathf.PI);
            carry = Mathf.MoveTowards(carry, own && cat != null && cat.Paw != null && cat.Paw.Loot != null ? 1f : 0f, dt * 8f);
            // the roller is heavy: it swings out of turns and rocks with every step
            float rock = speed > 0.3f && cat != null ? 9f * Mathf.Sin(cat.Clips.Phase * 2f * Mathf.PI) * Mathf.Clamp01(speed / 3f) : 2.5f * Mathf.Sin(breathT * 0.5f);
            Spring(ref sway, ref swayV, carry > 0f ? Mathf.Clamp(yawRate * 0.05f, -20f, 20f) + rock : 0f, 150f, 10f, h);
            touchT = own ? touchT + dt : 9f;
            Steps(dt, ground);
        }

        /// <summary>One ray per paw while standing or in a slow gait: stairs, rug edges, sloped boards.</summary>
        void Steps(float dt, bool ground)
        {
            bool feel = ground && cat != null && !cat.Scripted && cat.Clips.Stepping && speed < 2.6f;
            float y = transform.position.y, k = Ease(18f, dt), sum = 0f;
            for (int i = 0; i < 4; i++)
            {
                float goal = 0f;
                if (feel)
                {
                    Vector3 from = legs[i].paw.position; from.y = y + 0.22f;
                    if (Physics.Raycast(from, Vector3.down, out var hit, 0.38f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
                        goal = Mathf.Clamp(hit.point.y - y, -0.16f, 0.16f);
                }
                legs[i].step = Mathf.Lerp(legs[i].step, goal, k); sum += Mathf.Abs(legs[i].step);
            }
            if (sum < 0.0004f) { for (int i = 0; i < 4; i++) legs[i].step = 0f; }
            float back = (legs[0].step + legs[2].step) * 0.5f, front = (legs[1].step + legs[3].step) * 0.5f;
            rise = back; slope = Mathf.Atan2(front - back, 0.24f) * Mathf.Rad2Deg;
        }

        /// <summary>Two-bone IK that keeps the knee on the side the clip bent it to.</summary>
        static void Reach(Leg l)
        {
            Vector3 a = l.up.position, b = l.lo.position, c = l.paw.position;
            if ((c - l.at).sqrMagnitude > 1e-7f)
            {
                float ab = (b - a).magnitude, bc = (c - b).magnitude, d = Mathf.Clamp((l.at - a).magnitude, Mathf.Abs(ab - bc) + 0.005f, (ab + bc) * 0.995f);
                Vector3 n = Vector3.Cross(c - a, b - a);
                if (n.sqrMagnitude > 1e-9f)
                {
                    n.Normalize();
                    float hip0 = Vector3.Angle(c - a, b - a), knee0 = Vector3.Angle(a - b, c - b);
                    float hip1 = Mathf.Acos(Mathf.Clamp((ab * ab + d * d - bc * bc) / (2f * ab * d), -1f, 1f)) * Mathf.Rad2Deg;
                    float knee1 = Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - d * d) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg;
                    Turn(l.up, hip1 - hip0, n); Turn(l.lo, knee1 - knee0, n);
                }
                l.up.rotation = Quaternion.FromToRotation(l.paw.position - a, l.at - a) * l.up.rotation;
            }
            l.paw.rotation = l.rot;
        }
    }
}
