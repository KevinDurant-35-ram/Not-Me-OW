using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The living layer between the painter's clip and his face: weight, breath, a chest that follows the eyes, a tool that touches what it paints,
    /// hands that really hold the cat, and the cat that really hangs in them. Picture only: never moves the painter, never decides anything.
    /// Two rules keep the pair together: the clip moves the hands, the hands' middle moves the cat, and only then the palms are put on its ribs (one IK, one direction, nothing to oscillate).
    /// Order: Animator, this, CatMotion, CharacterFace.
    /// </summary>
    [DefaultExecutionOrder(140)]
    public class PainterLife : MonoBehaviour
    {
        [Header("Weight")]
        public float pitchPerAccel = 0.42f;
        public float maxPitch = 13f, leanPerYaw = 0.05f, maxLean = 13f;
        [Header("Eyes, then chest")]
        public float chestShare = 0.34f;
        [Header("The cat in his hands")]
        [Tooltip("Half the distance between the palms: how thick a cat is.")]
        public float ribs = 0.088f;
        [Tooltip("Under the arm: from the left shoulder, in the axes of the chest (right, up, forward).")]
        public Vector3 underArm = new Vector3(-0.10f, -0.17f, 0.17f);
        public float swing = 1f;

        class Arm { public Transform clav, up, lo, hand, fingers, thumb; public Quaternion fix; public float side, w, reach; public Vector3 at, hint, tip, palm; public bool aim; }

        PainterBody body; PainterBrain brain;
        Transform hips, spine, chest, neck, head, belly;
        Transform[] trunk; Quaternion[] trunkRest;
        readonly Arm L = new Arm { side = -1f }, R = new Arm { side = 1f };
        Vector3 lastPos, lastVel, accel; float lastYaw, yawRate, pitch, pitchV, lean, effort, breathT, chestYaw; bool ready;

        // the cat
        PlayerCat cat; Transform catChest, catNeck; float held, under; Vector3 fromAt; Quaternion fromRot; Vector3 sag, sagV; float tiltX, tiltXv, tiltZ, tiltZv, jolt; Vector3 lastPivot, lastPivotV; Vector2 lastStick; bool fresh;
        /// <summary>0..1: how hard the cat in his hands objects. The player's stick and buttons feed it.</summary>
        public float Struggle { get; private set; }
        /// <summary>The cat's own clip for the way it is held.</summary>
        public string HeldClip => under > 0.5f ? "HeldArm" : "HeldFront";
        public float HeldSpeed => 1f + 2.4f * Struggle;

        float wallW, mopW, reachW, low; Quaternion toolRot; bool toolReady; float strokeV, lastHandY;

        public void Bind(PainterBody b)
        {
            body = b; brain = GetComponent<PainterBrain>();
            hips = Find("Hips"); spine = Find("Spine"); chest = Find("Chest"); neck = Find("Neck"); head = Find("Head"); belly = Find("Belly");
            Set(L, ".L"); Set(R, ".R");
            ready = hips != null && spine != null && chest != null && neck != null && head != null && L.hand != null && R.hand != null && L.fingers != null && R.fingers != null && L.thumb != null && R.thumb != null;
            if (!ready) { Debug.LogWarning("[Cats] PainterLife: unexpected skeleton on " + name); enabled = false; return; }
            trunk = new[] { hips, spine, chest, neck, L.clav, L.up, L.lo, L.hand, L.fingers, R.clav, R.up, R.lo, R.hand, R.fingers };
            trunkRest = System.Array.ConvertAll(trunk, t => t.localRotation);
            Settle();
        }

        Transform Find(string n) => SfUtil.FindDeep(transform, n);

        void Set(Arm a, string s)
        {
            a.clav = Find("Clavicle" + s); a.up = Find("UpArm" + s); a.lo = Find("LoArm" + s); a.hand = Find("Hand" + s); a.fingers = Find("Fingers" + s); a.thumb = Find("Thumb" + s);
            if (a.hand == null || a.fingers == null || a.thumb == null) return;
            a.reach = (a.lo.position - a.up.position).magnitude + (a.hand.position - a.lo.position).magnitude + 0.72f * (a.fingers.position - a.hand.position).magnitude;
            Vector3 f = (a.fingers.position - a.hand.position).normalized, t = (a.thumb.position - a.hand.position).normalized;
            Vector3 p = Vector3.Cross(f, t) * a.side;                                                  // out of the palm
            a.fix = Quaternion.Inverse(Quaternion.LookRotation(Quaternion.Inverse(a.hand.rotation) * f, Quaternion.Inverse(a.hand.rotation) * -p));
        }

        public void Settle() { lastPos = transform.position; lastYaw = transform.eulerAngles.y; lastVel = accel = Vector3.zero; yawRate = pitch = pitchV = lean = 0f; toolReady = false; fresh = true; }

        /// <summary>Everything below multiplies onto the animated pose, so start from rest: curves the importer dropped as constant never pile up.</summary>
        void Update() { if (ready) for (int i = 0; i < trunk.Length; i++) trunk[i].localRotation = trunkRest[i]; }

        static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        static void Spring(ref float x, ref float v, float goal, float stiff, float damp, float h) { v += ((goal - x) * stiff - v * damp) * h; x += v * h; }
        static void Turn(Transform t, float angle, Vector3 axis) => t.rotation = Quaternion.AngleAxis(angle, axis) * t.rotation;
        Vector3 Palm(Arm a) => Vector3.Lerp(a.hand.position, a.fingers.position, 0.72f);

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (!ready) return;
            if (dt > 0f) Sense(dt);
            Trunk();
            L.w = R.w = 0f; L.aim = R.aim = false;
            Cat(dt); if (cat == null) { Tool(dt); Reach(dt); Contact(dt); }
            Solve(L); Solve(R);
            if (cat == null) Aim(dt);
            if (brain != null && brain.Acting) brain.Hands(); if (brain != null) { brain.BigHands(); brain.MicroHands(); }
        }

        // ------------------------------------------------------------------ weight
        void Sense(float dt)
        {
            Vector3 p = transform.position, v = (p - lastPos) / dt; float yaw = transform.eulerAngles.y;
            if ((p - lastPos).sqrMagnitude > 1f) { Settle(); v = Vector3.zero; }
            lastPos = p; v.y = 0f;
            accel = Vector3.Lerp(accel, Vector3.ClampMagnitude((v - lastVel) / dt, 40f), Ease(16f, dt)); lastVel = v;
            yawRate = Mathf.Lerp(yawRate, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -600f, 600f), Ease(14f, dt)); lastYaw = yaw;
            float h = Mathf.Min(dt, 0.033f), speed = v.magnitude, fwd = Vector3.Dot(accel, transform.forward);
            bool calm = brain == null || (brain.State != PainterState.Gagged && brain.State != PainterState.Dive);
            Spring(ref pitch, ref pitchV, calm ? Mathf.Clamp(fwd * pitchPerAccel, -maxPitch, maxPitch) : 0f, 190f, 15f, h);
            lean = Mathf.Lerp(lean, calm ? Mathf.Clamp(-yawRate * leanPerYaw, -maxLean, maxLean) * Mathf.Clamp01(speed / 4f) : 0f, Ease(9f, dt));
            effort = Mathf.MoveTowards(effort, Mathf.Clamp01((speed - 3f) / 3f), dt * (speed > 4.6f ? 0.22f : 0.14f));
            breathT = Mathf.Repeat(breathT + dt * Mathf.Lerp(2.2f, 11f, effort), 2f * Mathf.PI);
        }

        void Trunk()
        {
            Vector3 up = Vector3.up, right = transform.right, fwd = transform.forward;
            Turn(spine, 0.6f * pitch, right); Turn(chest, 0.4f * pitch, right); Turn(neck, -0.6f * pitch, right);
            Turn(spine, 0.6f * lean, fwd); Turn(chest, 0.4f * lean, fwd); Turn(neck, -0.7f * lean, fwd);
            // his temper is in his back, so that it reads from behind: sways to his tune, hunches and digs his head in, or trembles all over
            if (Mischief.On && brain != null && !brain.Acting && brain.State != PainterState.Gagged && cat == null)
            {
                int s = Mischief.Instance.Stage; bool still = lastVel.magnitude < 0.6f; hunch = Mathf.MoveTowards(hunch, s == 1 ? 1f : s == 2 ? 0.45f : 0f, Time.deltaTime * 2.5f); tune = Mathf.MoveTowards(tune, s == 0 && still ? 1f : 0f, Time.deltaTime * 2f); shiver = Mathf.MoveTowards(shiver, s == 2 ? 1f : 0f, Time.deltaTime * 2f);
                Turn(spine, 9f * hunch, right); Turn(chest, 9f * hunch, right); Turn(neck, 7f * hunch, right); if (L.clav != null) Turn(L.clav, -13f * hunch - 6f * shiver, fwd); if (R.clav != null) Turn(R.clav, 13f * hunch + 6f * shiver, fwd);
                float beat = Mathf.Sin(Time.time * 5.7f) * tune; Turn(spine, 3.5f * beat, fwd); Turn(chest, 2.5f * beat, fwd); Turn(neck, -9f * beat, fwd);
                Turn(chest, 1.3f * shiver * Mathf.Sin(Time.time * 57f), up); Turn(neck, 2.2f * shiver * Mathf.Sin(Time.time * 49f), fwd);
            }
            // the eyes go first (CharacterFace), the chest comes after them
            float want = 0f; var f = body.Face;
            if (f.lookAt.HasValue && head != null) { Vector3 d = transform.InverseTransformDirection(f.lookAt.Value - head.position); want = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -80f, 80f) * chestShare * f.lookWeight; }
            chestYaw = Mathf.Lerp(chestYaw, want, Ease(5f, Time.deltaTime)); f.turned = chestYaw;
            Turn(spine, 0.45f * chestYaw, up); Turn(chest, 0.55f * chestYaw, up);
            // out of breath after a chase: the whole top of him heaves
            float b = Mathf.Sin(breathT) * (0.9f + 3.6f * effort) * (1f - Mathf.Clamp01(lastVel.magnitude / 1.5f));
            Turn(spine, -0.5f * b, right); Turn(chest, -b, right); Turn(neck, 1.3f * b, right);
            if (L.clav != null) Turn(L.clav, -1.1f * b * effort, fwd); if (R.clav != null) Turn(R.clav, 1.1f * b * effort, fwd);
        }

        // ------------------------------------------------------------------ the cat
        void Cat(float dt)
        {
            PlayerCat now = null; var s = body.CarrySocket;
            if (s != null) for (int i = 0; i < s.childCount && now == null; i++) { var c = s.GetChild(i).GetComponent<PlayerCat>(); if (c != null && c.Held) now = c; }
            if (now != cat)
            {
                cat = now; held = 0f; Struggle = 0f; fresh = true; sag = sagV = Vector3.zero; tiltX = tiltXv = tiltZ = tiltZv = 0f;
                if (cat != null) { catChest = SfUtil.FindDeep(cat.transform, "Chest"); catNeck = SfUtil.FindDeep(cat.transform, "Neck"); fromAt = cat.SeizedAt; fromRot = cat.SeizedRot; under = Under ? 1f : 0f; }
            }
            if (cat == null) return;
            held = Mathf.MoveTowards(held, 1f, dt / 0.17f); under = Mathf.MoveTowards(under, Under ? 1f : 0f, dt / 0.24f);
            float k = Mathf.SmoothStep(0f, 1f, held), u = Mathf.SmoothStep(0f, 1f, under), h = Mathf.Min(dt, 0.033f);

            // ---- the player still has the stick: kicks go into the cat, from there into the arms and the man
            var cmd = cat.Cmd; float kick = (cmd.move - lastStick).magnitude * 0.35f + (cmd.jump || cmd.pawPressed || cmd.usePressed || cmd.meow ? 0.55f : 0f); lastStick = cmd.move;
            Struggle = Mathf.Clamp01(Mathf.MoveTowards(Struggle, 0f, dt * 1.3f) + kick); if (kick > 0.3f) jolt = 1f;
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 3.5f);
            float t = Time.time, wild = Mathf.Max(Struggle, 0.12f + 0.25f * Mathf.Max(0f, Mathf.Sin(t * 1.7f)));

            // ---- where the hands of the clip are, the cat is
            Vector3 up = Vector3.up, right = transform.right, fwd = transform.forward;
            Vector3 front = (Palm(L) + Palm(R)) * 0.5f + fwd * 0.03f + chest.up * 0.01f;
            Vector3 side = L.up.position + right * underArm.x + chest.up * underArm.y + chest.forward * 0f + fwd * underArm.z;
            Vector3 pivot = Vector3.Lerp(front, side, u);
            if (brain != null && brain.StuffAt.HasValue) pivot = Vector3.Lerp(pivot, brain.StuffAt.Value, brain.StuffShare);

            // face to face (CatchScene looks through this cat's eyes): the gloves stay below, nothing may stand between the two faces
            low = Mathf.MoveTowards(low, brain != null && brain.State == PainterState.Scold ? 1f : 0f, dt * 6f); pivot -= up * (0.36f * Mathf.SmoothStep(0f, 1f, low)) + fwd * (0.05f * low);
            // no further away than his arms are long: short arms are the reason he makes this face
            Vector3 pull = Vector3.zero; foreach (var a in new[] { L, R }) { Vector3 to = pivot + right * (a.side * ribs) - a.up.position; float over = to.magnitude - (a.reach - 0.015f); if (over > 0f) pull -= to.normalized * over; }
            pivot += pull * (0.62f * (1f - u) * (1f - (brain != null && brain.StuffAt.HasValue ? brain.StuffShare : 0f)));
            // ---- soft arms: the weight arrives a moment after the step, the long body swings under the grip
            if (fresh) { lastPivot = pivot; lastPivotV = Vector3.zero; fresh = false; }
            if (dt > 0f)
            {
                Vector3 pv = Vector3.ClampMagnitude((pivot - lastPivot) / dt, 12f), pa = Vector3.ClampMagnitude((pv - lastPivotV) / dt, 60f); lastPivot = pivot; lastPivotV = Vector3.Lerp(lastPivotV, pv, Ease(20f, dt));
                sagV += (-sag * 260f - sagV * 17f - pa * 0.55f) * h; sag = Vector3.ClampMagnitude(sag + sagV * h, 0.09f);
                float ax = Vector3.Dot(accel, fwd) * 1.5f, az = Vector3.Dot(accel, right) * 1.5f - yawRate * 0.02f, soft = Mathf.Lerp(1f, 0.35f, u) * swing;
                Spring(ref tiltX, ref tiltXv, Mathf.Clamp(ax * soft, -38f, 38f) + wild * 13f * Mathf.Sin(t * 19f), 62f, 5f, h); Spring(ref tiltZ, ref tiltZv, Mathf.Clamp(az * soft, -34f, 34f) + wild * 20f * Mathf.Sin(t * 13f + 1f), 62f, 5f, h);
                tiltX = Mathf.Clamp(tiltX, -46f, 46f); tiltZ = Mathf.Clamp(tiltZ, -46f, 46f);
            }
            pivot += sag + (right * Mathf.Sin(t * 23f) + up * Mathf.Sin(t * 31f)) * (0.022f * Struggle) + (fwd * 0.05f + up * 0.03f) * (jolt * (1f - u));
            // the swing may not take the cat out of his hands again: a few small steps back to where both palms reach
            float firm = (1f - u) * (1f - (brain != null && brain.StuffAt.HasValue ? brain.StuffShare : 0f));
            for (int i = 0; i < 4 && firm > 0f; i++) foreach (var a in new[] { L, R }) { Vector3 to = pivot + right * (a.side * ribs) - a.up.position; float over = to.magnitude - (a.reach - 0.015f); if (over > 0f) pivot -= to.normalized * (over * 0.6f * firm); }

            Quaternion hang = Quaternion.LookRotation(-fwd, up), tuck = Quaternion.AngleAxis(-9f, up) * Quaternion.LookRotation(fwd, up) * Quaternion.Euler(-7f, 0f, -10f);
            Quaternion rot = Quaternion.AngleAxis(tiltZ, fwd) * Quaternion.AngleAxis(tiltX, right) * Quaternion.AngleAxis(wild * 16f * Mathf.Sin(t * 9f) * (1f - u), up) * Quaternion.Slerp(hang, tuck, u);
            var ct = cat.transform; ct.rotation = Quaternion.Slerp(fromRot, rot, k);
            Vector3 mid = Vector3.Lerp(catChest.position, catNeck.position, 0.35f), at = ct.position + pivot - mid;
            Vector3 hop = Vector3.Lerp(fromAt, at, k); hop.y += 0.12f * Mathf.Sin(Mathf.PI * k); ct.position = k >= 1f ? at : hop;

            // ---- and now the palms, on the real ribs of this frame
            mid = Vector3.Lerp(catChest.position, catNeck.position, 0.35f); Vector3 cr = ct.right, cu = up;
            float grab = Mathf.Clamp01(k * 1.6f);
            L.at = Vector3.Lerp(mid - right * ribs, mid - up * 0.075f + fwd * 0.03f, u); L.palm = Vector3.Slerp(right, up, u); L.tip = Vector3.Slerp((fwd + up * 0.25f).normalized, (right * 0.75f + fwd * 0.65f).normalized, u); L.hint = -up - right * 0.7f - fwd * (0.2f + 0.6f * u); L.w = grab; L.aim = true;
            if (u < 1f) { R.at = mid + right * ribs; R.palm = -right; R.tip = (fwd + up * 0.25f).normalized; R.hint = -up + right * 0.7f - fwd * 0.2f; R.w = grab * (1f - u); R.aim = true; }
            // he gives a little with every kick
            Turn(spine, -5f * jolt * (1f - 0.5f * u), right); Turn(chest, (4f * Mathf.Sin(t * 23f) * Struggle), up); Turn(neck, 3f * jolt, right);
        }

        bool Under { get { string c = body.Clips.Current; return c == "CarryArm" || c == "HoldArm"; } }

        // ------------------------------------------------------------------ the tool
        bool Painting => brain != null && (brain.State == PainterState.Work && brain.work.Working || brain.Rolling);

        void Tool(float dt)
        {
            bool wall = false; Vector3 wp = default, n = default;
            if (Painting && body.InHand == Cats.Tool.Roller) wall = brain.work.Wall(out wp, out n);
            wallW = Mathf.MoveTowards(wallW, wall ? 1f : 0f, dt * 5f); mopW = Mathf.MoveTowards(mopW, body.InHand == Cats.Tool.Mop && (Painting || body.Clips.Current == "Mop") ? 1f : 0f, dt * 6f);
            if (mopW > 0f)
            {   // the clip holds the mop far out to the right, where the other arm is too short for it: bring it in front of the belly
                float m = Mathf.SmoothStep(0f, 1f, mopW); R.at = Palm(R) - transform.right * 0.27f - transform.forward * 0.07f; R.hint = -Vector3.up + transform.right * 0.8f; R.w = m; R.aim = false;
            }
            if (!wall) return;
            float s = body.ToolScale(Cats.Tool.Roller), w = Mathf.SmoothStep(0f, 1f, wallW);
            // the roller has to touch: the hand goes as far towards the wall as the clip left it short
            Vector3 r = R.hand.position; float gap = Vector3.Dot(r - wp, n); Vector3 off = body.GripPoint - r; float need = 0.225f * s + Vector3.Dot(-off, -n) * 0f + 0.13f;
            float move = Mathf.Clamp(gap - need, -0.3f, 0.45f); R.at = Palm(R) - n * move; R.hint = -Vector3.up + transform.right * 0.8f; R.w = w; R.aim = false;
            if (move > 0.16f) { float bow = Mathf.Min(16f, (move - 0.16f) * 70f) * w; Turn(spine, bow, transform.right); Turn(neck, -0.7f * bow, transform.right); }
            // the other palm keeps the sheet where it is
            Vector3 l = Palm(L); l -= n * (Vector3.Dot(l - wp, n) - 0.045f); L.at = l; L.palm = -n; L.tip = (Vector3.up + transform.right * 0.35f).normalized; L.hint = -Vector3.up - transform.right * 0.8f; L.w = 0.95f * w; L.aim = true;
        }

        /// <summary>The last word belongs to the tool: how it stands in the fist, whatever the wrist of the clip says.</summary>
        void Aim(float dt)
        {
            var g = body.Grip; if (g == null || body.InHand == Cats.Tool.None) { toolReady = false; return; }
            Vector3 up = Vector3.up, fwd = transform.forward; Quaternion want;
            float y = transform.InverseTransformPoint(R.hand.position).y; strokeV = Mathf.Lerp(strokeV, dt > 0f ? (y - lastHandY) / dt : 0f, Ease(10f, dt)); lastHandY = y;
            if (body.InHand == Cats.Tool.Spray) want = Quaternion.LookRotation((brain != null && brain.Target != null ? brain.Target.Mid - g.position : fwd).normalized, up);
            else if (body.InHand == Cats.Tool.Mop)
            {
                float s = body.ToolScale(Cats.Tool.Mop); Vector3 tip = new Vector3(0f, -0.36f, 0.57f) * s;
                float a = body.Clips.Length > 0f ? body.Clips.ClipTime / body.Clips.Length * 2f * Mathf.PI : 0f, m = Mathf.SmoothStep(0f, 1f, mopW);
                Vector3 floor = transform.position + fwd * 0.92f - transform.right * (0.34f * Mathf.Cos(a - 0.35f)) + fwd * (0.07f * Mathf.Sin(2f * a)) + up * 0.03f, d = floor - g.position;
                // the far end of the mop on the floor, the handle in both hands
                Quaternion work = Quaternion.LookRotation(d.normalized, up) * Quaternion.Inverse(Quaternion.LookRotation(tip.normalized, up)), walk = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(-66f, 0f, 0f);
                want = Quaternion.Slerp(walk, work, m);
                if (m > 0f) { Quaternion rr = Blend(g.rotation, want, dt); L.at = OnHandle(g.position, rr, s); L.palm = rr * new Vector3(0f, -0.943f, -0.333f); L.tip = (transform.right * 0.8f + fwd * 0.5f).normalized; L.hint = -up - transform.right; L.w = m; L.aim = true; Solve(L); }
            }
            else
            {
                // a roller is carried low, forward and out to the side: his face stays free; on the wall the handle leans with the stroke
                float w = Mathf.SmoothStep(0f, 1f, wallW); Quaternion walk = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(40f + pitch * 0.8f, 0f, -36f + lean * 0.8f); want = walk;
                if (w > 0f && brain.work.Wall(out _, out var n)) want = Quaternion.Slerp(walk, Quaternion.LookRotation(-n, up) * Quaternion.Euler(Mathf.Clamp(strokeV * 13f, -20f, 20f), 0f, 0f), w);
            }
            if (Mischief.On && Mischief.Instance.Stage == 2 && brain != null && !brain.Acting) want = Quaternion.AngleAxis(3.2f * Mathf.Sin(Time.time * 61f), transform.forward) * Quaternion.AngleAxis(2.4f * Mathf.Sin(Time.time * 47f), transform.right) * want;       // boiling: the roller shakes in his fist
            g.rotation = Blend(g.rotation, want, dt);
        }

        /// <summary>Where the left palm takes the mop: as far down the handle as the arm reaches. The handle of Tool_Mop falls 0.35 per unit; 4 cm is half a glove.</summary>
        Vector3 OnHandle(Vector3 grip, Quaternion rot, float s)
        {
            Vector3 down = rot * new Vector3(0f, -0.333f, 0.943f), from = grip + rot * (new Vector3(0f, -0.01f, 0f) * s + new Vector3(0f, 0.943f, 0.333f) * 0.04f), arm = L.up.position - from;
            float near = Vector3.Dot(arm, down), side = arm.sqrMagnitude - near * near, far = 0.97f * L.reach; far = near + (side < far * far ? Mathf.Sqrt(far * far - side) : 0f);
            return from + down * Mathf.Clamp(far, 0.14f * s, 0.32f * s);
        }

        Quaternion Blend(Quaternion now, Quaternion want, float dt)
        {
            if (!toolReady) { toolRot = want; toolReady = true; toolFrame = Time.frameCount; }
            else if (toolFrame != Time.frameCount) { toolRot = Quaternion.Slerp(toolRot, want, Ease(22f, dt)); toolFrame = Time.frameCount; }
            return toolRot;
        }
        int toolFrame;

        // ------------------------------------------------------------------ hands that want the cat
        void Reach(float dt)
        {
            float want = 0f; PlayerCat t = brain != null ? brain.Target : null; var s = brain != null ? brain.State : PainterState.Scripted; Vector3 at = default;
            if (t != null && t.Free)
            {
                at = t.Mid; float d = Vector3.Distance(at, chest.position);
                if (s == PainterState.ReachUp) want = 0.85f;
                else if (s == PainterState.Chase && !body.Skidding) want = 0.75f * Mathf.Clamp01((2.5f - d) / 1.1f);
                else if (s == PainterState.Windup) want = Mathf.Clamp01((brain.StateTime - CatsConfig.I.grabWindup * 0.72f) / (CatsConfig.I.grabWindup * 0.28f)) * 0.8f;
            }
            reachW = Mathf.MoveTowards(reachW, want, dt * (want > reachW ? 5f : 7f)); if (reachW <= 0.001f || t == null) return;
            // both hands, but never at the same moment: first one snatches, then the other
            float beat = Mathf.Sin(Time.time * (s == PainterState.ReachUp ? 11f : 15f)); Vector3 right = transform.right;
            foreach (var a in new[] { L, R })
            {
                float grab = 0.5f + 0.5f * beat * a.side; Vector3 dir = at - a.up.position; float far = Mathf.Min(dir.magnitude, 0.60f + 0.03f * grab) - 0.12f * (1f - grab);
                a.at = a.up.position + dir.normalized * far + right * (a.side * 0.07f); a.palm = (-right * a.side + dir.normalized * 0.3f).normalized; a.tip = dir.normalized; a.hint = -Vector3.up + right * a.side; a.w = reachW * (0.55f + 0.45f * grab); a.aim = true;
            }
        }

        // ------------------------------------------------------------------ scenes: palms on a real back, on a real wall
        /// <summary>Between his palms, for a hat being crumpled and a rag.</summary>
        public Vector3 BetweenPalms => ready ? (Palm(L) + Palm(R)) * 0.5f : transform.position + Vector3.up;
        public Vector3 RightPalm => ready ? Palm(R) : transform.position + Vector3.up * 1.4f;
        float hunch, tune, shiver;
        float contact; int contactKind; Transform[] back; PlayerCat backOf; Vector3 stroke;
        static readonly string[] BackBones = { "Hips", "Spine1", "Spine2", "Chest", "Neck" };
        [Tooltip("From the spine bones to the palm of a glove lying on the fur, at the neck and at the tail.")]
        public Vector2 backHeight = new Vector2(0.075f, 0.108f);

        /// <summary>For the lab: where the right palm is, where it should be, and how far the shoulder is from there.</summary>
        public string Probe => "at " + Palm(R).ToString("F2") + " want " + R.at.ToString("F2") + " shoulder " + (R.at - R.up.position).magnitude.ToString("0.00") + " arm " + R.reach.ToString("0.00") + " w " + R.w.ToString("0.00");

        void Contact(float dt)
        {
            int kind = brain != null ? brain.Touching : 0; if (kind != 0) contactKind = kind; contact = Mathf.MoveTowards(contact, kind != 0 ? 1f : 0f, dt * 8f); if (contact <= 0f) return;
            if (contactKind == 1)
            {
                var c = brain.Partner; if (c == null) return; if (backOf != c) { backOf = c; back = System.Array.ConvertAll(BackBones, n => SfUtil.FindDeep(c.transform, n)); }
                float f = body.Clips.Length > 0f ? Mathf.Repeat(body.Clips.ClipTime * 30f, 20f) : 0f; Transform a = null, b = null; foreach (var x in back) if (x != null) { a ??= x; b = x; } if (a == null) return;
                // twelve frames along the back from head to tail, eight in the air on the way to the next one
                float k = f < 12f ? Mathf.SmoothStep(0f, 1f, f / 12f) : 1f - Mathf.SmoothStep(0f, 1f, (f - 12f) / 8f), air = f < 12f ? 0f : Mathf.Sin((f - 12f) / 8f * Mathf.PI) * 0.11f; Vector3 on = Vector3.Lerp(b.position, a.position, k); int n = 0; float best = 9f;
                for (int i = 0; i < back.Length; i++) if (back[i] != null) { float d = (back[i].position - on).sqrMagnitude; if (d < best) { best = d; n = i; } } on.y = Mathf.Lerp(on.y, back[n].position.y, 0.5f) + Mathf.Lerp(backHeight.x, backHeight.y, k) + air;
                R.at = on; R.palm = -Vector3.up; R.tip = Vector3.Slerp(transform.forward, -Vector3.up, 0.12f); R.hint = transform.right * 0.8f - transform.forward * 0.2f; R.w = contact * 0.96f; R.aim = true;
                // his arm is short: he bows as far as it takes, and keeps his eyes on the cat
                float bow = 0f; for (int i = 0; i < 4; i++) { float miss = (on - R.tip * 0.13f + Vector3.up * 0.04f - R.up.position).magnitude - (R.reach - 0.16f); if (miss <= 0f) break; float turn = Mathf.Min(miss * 75f, 14f) * contact; bow += turn; Turn(spine, turn * 0.6f, transform.right); Turn(chest, turn * 0.4f, transform.right); } Turn(neck, -0.55f * bow, transform.right); return;
            }
            if (contactKind == 4)
            {   // a receiver at his ear
                Vector3 r = transform.right, f = transform.forward; R.at = head.position + r * 0.255f + Vector3.up * 0.07f + f * 0.14f; R.palm = -r; R.tip = (Vector3.up + f * 0.35f).normalized; R.hint = -Vector3.up + r * 0.9f; R.w = contact; R.aim = true; Turn(neck, -7f * contact, f); return;
            }
            Vector3 nrm = brain.TouchN; if (nrm.sqrMagnitude < 0.5f) return;
            foreach (var h in new[] { L, R }) { Vector3 p = Palm(h); float gap = Vector3.Dot(p - brain.TouchAt, nrm), want = contactKind == 3 ? 0.05f : 0.04f; if (contactKind == 2 && gap > want + 0.12f) continue; h.at = p + nrm * (want - gap); h.hint = -Vector3.up + transform.right * (h.side * 0.8f); h.w = contact; h.aim = false; }
        }

        // ------------------------------------------------------------------ two bones and a wrist
        void Solve(Arm a)
        {
            if (a.w <= 0f) return;
            Quaternion up0 = a.up.rotation, lo0 = a.lo.rotation, ha0 = a.hand.rotation;
            // the palm goes to the point, so the wrist stops short of it
            Quaternion ha = a.aim ? Quaternion.LookRotation(a.tip, Vector3.ProjectOnPlane(-a.palm, a.tip).normalized) * a.fix : ha0;
            Vector3 toPalm = ha * (Quaternion.Inverse(ha0) * (Palm(a) - a.hand.position)), goal = a.at - toPalm;
            Vector3 s = a.up.position, e = a.lo.position, w = a.hand.position; float se = (e - s).magnitude, ew = (w - e).magnitude; Vector3 to = goal - s; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(se - ew) + 0.01f, (se + ew) * 0.998f); if (to.sqrMagnitude < 1e-6f) return;
            Vector3 dir = to.normalized, bend = Vector3.ProjectOnPlane(a.hint, dir).normalized; float c = Mathf.Clamp((se * se + d * d - ew * ew) / (2f * se * d), -1f, 1f);
            Vector3 elbow = s + dir * (se * c) + bend * (se * Mathf.Sqrt(1f - c * c)), wrist = s + dir * d;
            a.up.rotation = Quaternion.FromToRotation(e - s, elbow - s) * a.up.rotation;
            a.lo.rotation = Quaternion.FromToRotation(a.hand.position - a.lo.position, wrist - a.lo.position) * a.lo.rotation;
            Quaternion up1 = a.up.rotation, lo1 = a.lo.rotation;
            a.up.rotation = Quaternion.Slerp(up0, up1, a.w); a.lo.rotation = Quaternion.Slerp(lo0, lo1, a.w); a.hand.rotation = a.aim ? Quaternion.Slerp(a.lo.rotation * (Quaternion.Inverse(lo0) * ha0), ha, a.w) : Quaternion.Slerp(ha0, ha0, 1f);
        }

        /// <summary>For the lab: how far the left palm is from its place on the mop, how far that place is from the shoulder, how long the arm is.</summary>
        public Vector3 MopGrip => new Vector3((Palm(L) - L.at).magnitude, (L.at - L.up.position).magnitude, L.reach);

        /// <summary>For the lab: how far each palm is from the ribs it should be on.</summary>
        public float GripError => cat == null || catChest == null ? 0f : Mathf.Max((Palm(L) - L.at).magnitude, R.w > 0.5f ? (Palm(R) - R.at).magnitude : 0f);
    }
}
