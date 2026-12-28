using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Acting for the cutscenes, the way the clips were filmed (Editor/Cats/ShortsActing): the bones are bent after the game has finished its frame, and put back before the next one.
    /// A pose is a line of text, degrees in the axes of the character: pitch, roll, yaw. Every channel is a spring, so a change of pose brings its own overshoot; ears, tail and head arrive later than the hips.
    /// </summary>
    public class StoryPuppet
    {
        struct Spr
        {
            public float x, v, goal;
            public float Step(float f, float z, float dt)
            {
                float w = 2f * Mathf.PI * Mathf.Max(0.05f, f), k1 = 2f * z / w, k2 = 1f / (w * w); const int n = 6; float h = dt / n;
                for (int i = 0; i < n; i++) { float s = Mathf.Max(k2, Mathf.Max(h * h / 2f + h * k1 / 2f, h * k1)); x += h * v; v += h * (goal - x - k1 * v) / s; }
                return x;
            }
            public void Snap() { x = goal; v = 0f; }
        }

        class Posture { public readonly Dictionary<string, Vector3> bone = new Dictionary<string, Vector3>(); public float lift; public Vector3 pos; }
        static readonly Dictionary<string, Posture> poses = new Dictionary<string, Posture>();
        static readonly Dictionary<string, string> Lib = new Dictionary<string, string>
        {
            // cats. FL FR BL BR = a leg (upper, lower, paw pitch; roll, yaw of the upper part); T = tail in five parts + roll; E = both ears
            ["sit"] = "FL 40 0 -2; FR 40 0 -2; BL -62 78 22; BR -62 78 22; T -62 -10 10 26 30 0; H -40; S 4; C 6; N 16; HD 12; pos 0 .04 0; lift -.035",
            ["tall"] = "@sit; H -46; C 0; N 6; HD 14; E 10; lift -.02; FL 46 0 -4; FR 46 0 -4",
            ["slump"] = "@sit; H -30; S 14; C 18; N 22; HD 24; E -26; lift -.05",
            ["wave"] = "@sit; FR -140 -30 -20 26 0; C 0 -8 0; N 8; HD 6 12 0; E 8",
            ["draw"] = "FL -60 10 10; FR -150 -20 -10 10 0; BL 44 18 4; BR 44 18 4; T -34 10 14 10 6 0; H -66; C 4; N 14; HD 0; pos 0 .03 0; E 8",
            ["draw2"] = "@draw; FR -128 -46 4 26 0; HD 8 6 0",
            ["up"] = "FL -60 10 10; FR -60 10 10; BL 44 18 4; BR 44 18 4; T -34 10 14 10 6 0; H -62; C 4; N 24; HD 16; pos 0 .03 0",
            ["cheer"] = "@up; FL -160 10 -10 -16 0; FR -160 10 -10 16 0; H -70; N 32; HD 24; lift .08; E 14",
            ["push"] = "@sit; FR -92 -8 -10 4 0; H -44; C 2; N 8; HD 10; E 8",
            ["push2"] = "@sit; FR -106 0 0 4 0; H -40; C 8; N 8; HD 12; E 10",
            ["claw"] = "@sit; FR -92 -30 -34 0 0; H -44; N 4; HD 2; E -10",
            // the painter. AL AR = arm, LL LR = leg (thigh, shin, foot)
            ["m_stand"] = "UpArm.L 0 62 0; UpArm.R 0 -62 0; LoArm.L 0 0 -22; LoArm.R 0 0 22; Fingers.L 0 30 0; Fingers.R 0 -30 0",
            ["m_hips"] = "UpArm.L 14 52 22; UpArm.R 14 -52 -22; LoArm.L 0 0 -100; LoArm.R 0 0 100; Fingers.L 0 60 0; Fingers.R 0 -60 0; S -10; C -4; N 8; HD 12; Belly -8",
            ["m_hold"] = "UpArm.L 0 20 -40; UpArm.R 0 -20 40; LoArm.L 0 0 -50; LoArm.R 0 0 50; S -6; C -4; N 2; HD 0; Belly -6",
            // a tool in the right hand hangs beside the leg; under a sheet everything stays close to the body
            ["m_proud"] = "@m_hips; UpArm.R 0 -66 0; LoArm.R 0 0 16; Fingers.R 0 -60 0",
            ["m_ghost"] = "@m_stand; UpArm.L 0 74 -12; UpArm.R 0 -74 12; LoArm.L 0 0 -30; LoArm.R 0 0 30",
            ["m_foot"] = "@m_stand; LL -82 88 -6; S -8; C -4; N 6; HD 6; UpArm.L 0 40 -14; UpArm.R 0 -40 14",
            ["m_stamp"] = "@m_stand; UpArm.R -30 40 60; LoArm.R 0 0 70; S -10; C -6; N 6; HD 8",
            ["m_slam"] = "@m_stand; UpArm.R 10 -14 74; LoArm.R 0 0 14; S 16; C 12; N -4; HD -8",
            ["m_sag"] = "@m_stand; S 14; C 14; N 14; HD 12; UpArm.L 0 70 6; UpArm.R 0 -70 -6; Belly 6",
            ["m_crouch"] = "@m_stand; LL -88 118 -30; LR -88 118 -30; S 26; C 16; N -6; HD 4; Belly 14; UpArm.L 0 30 -30; LoArm.L 0 0 -60",
            ["m_sit"] = "@m_stand; LL -86 26 -10; LR -86 26 -10; H -6; S 8; C 6; N 2; HD 0; UpArm.L 0 56 -18; UpArm.R 0 -56 18; LoArm.L 0 0 -46; LoArm.R 0 0 46; Belly 10",
            ["m_read"] = "@m_sit; N 12; HD 10",
            ["m_lie"] = "UpArm.L 0 66 0; UpArm.R 0 -66 0; LoArm.L 0 0 -60; LoArm.R 0 0 60; LL -6 10 0; LR -10 16 0; H -88; N 10",
        };

        static Posture Get(string name)
        {
            if (poses.TryGetValue(name, out var done)) return done; if (!Lib.TryGetValue(name, out var line)) line = name; var p = new Posture();
            foreach (var part in line.Split(';'))
            {
                var w = part.Trim().Split(' '); if (w[0].Length == 0) continue; float N(int i) => w.Length > i ? float.Parse(w[i], CultureInfo.InvariantCulture) : 0f; var v = new Vector3(N(1), N(2), N(3));
                if (w[0][0] == '@') { var b = Get(w[0].Substring(1)); foreach (var kv in b.bone) p.bone[kv.Key] = kv.Value; p.lift = b.lift; p.pos = b.pos; continue; }
                switch (w[0])
                {
                    case "H": p.bone["Hips"] = v; break; case "S": p.bone["Spine"] = v; break; case "C": p.bone["Chest"] = v; break; case "N": p.bone["Neck"] = v; break; case "HD": p.bone["Head"] = v; break;
                    case "E": p.bone["Ear.L"] = p.bone["Ear.R"] = new Vector3(v.x, 0f, 0f); break;
                    case "FL": case "FR": case "BL": case "BR": { string s = w[0][0] + "." + w[0][1]; p.bone["UpLeg" + s] = new Vector3(N(1), N(4), N(5)); p.bone["LoLeg" + s] = new Vector3(N(2), 0f, 0f); p.bone["Paw" + s] = new Vector3(N(3), 0f, 0f); break; }
                    case "LL": case "LR": { string q = "." + w[0][1]; p.bone["Thigh" + q] = new Vector3(N(1), 0f, 0f); p.bone["Shin" + q] = new Vector3(N(2), 0f, 0f); p.bone["Foot" + q] = new Vector3(N(3), 0f, 0f); break; }
                    case "T": { float sum = 0f, prev = 0f; var c = new float[5]; for (int i = 0; i < 5; i++) c[i] = sum += N(1 + i); for (int i = 0; i < 8; i++) { float u = Mathf.Clamp((i + 0.5f) / 8f * 5f - 0.5f, 0f, 4f); int k = Mathf.Min(3, (int)u); float a = Mathf.Lerp(c[k], c[k + 1], u - k); p.bone["Tail" + (i + 1)] = new Vector3(a - prev, N(6) * (i + 1) / 8f, 0f); prev = a; } break; }
                    case "lift": p.lift = v.x; break; case "pos": p.pos = new Vector3(-v.x, v.z, -v.y); break;
                    default: p.bone[w[0]] = v; break;
                }
            }
            return poses[name] = p;
        }

        public readonly Transform root, head; public readonly bool man;
        readonly Transform[] b; readonly int[] par; readonly Quaternion[] restL, restG, r0; readonly Vector3[] restP, p0, s0; readonly float[] loose; readonly bool[] bends;
        readonly Dictionary<string, int> id = new Dictionary<string, int>(); readonly Spr[] full, plus; readonly List<(int i, Vector3 a, Vector3 b)> soles = new List<(int, Vector3, Vector3)>();
        float f = 4f, z = 0.6f, pf = 4f, pz = 0.6f, seed, time; Spr weight, lift, px, py, pz_, yaw, pitch, squash, tilt, ikL, ikR; Vector3 lastL, lastR; bool saved;
        /// <summary>Where the head turns; where the hands or front paws go.</summary>
        public Vector3? look, reachL, reachR;
        /// <summary>Stands on the floor of its root. Off = the hips stay where the pose puts them.</summary>
        public bool ground = true;
        /// <summary>0..1: this eye is held open whatever the face does (one eye of a sleeping cat).</summary>
        public float peek;
        public float lookSpeed = 3.4f, reachSpeed = 5f;

        public StoryPuppet(Transform t, StoryKit.Rig rig, bool isMan, float sd)
        {
            root = t; man = isMan; seed = sd; var bind = new Dictionary<string, int>(); for (int i = 0; i < rig.bones.Length; i++) bind[rig.bones[i]] = i;
            var l = new List<Transform> { t }; foreach (var x in t.GetComponentsInChildren<Transform>(true)) if (x != t && Belongs(x, t, bind)) l.Add(x); b = l.ToArray(); int n = b.Length;
            par = new int[n]; restL = new Quaternion[n]; restG = new Quaternion[n]; r0 = new Quaternion[n]; restP = new Vector3[n]; p0 = new Vector3[n]; s0 = new Vector3[n]; loose = new float[n]; bends = new bool[n]; full = new Spr[n * 3]; plus = new Spr[n * 3];
            for (int i = 0; i < n; i++)
            {
                string q = b[i].name; if (!id.ContainsKey(q)) id[q] = i; par[i] = System.Array.IndexOf(b, b[i].parent); bool ok = bind.TryGetValue(q, out int k) && i > 0;
                restG[i] = i == 0 ? Quaternion.identity : ok ? rig.rot[k] : par[i] >= 0 ? restG[par[i]] * b[i].localRotation : Quaternion.identity; restP[i] = ok ? rig.pos[k] : Vector3.zero; restL[i] = par[i] >= 0 && ok ? Quaternion.Inverse(restG[par[i]]) * restG[i] : b[i].localRotation;
                loose[i] = q.StartsWith("Tail") ? 0.62f - 0.02f * (q[4] - '0') : q.StartsWith("Ear") ? 0.8f : q == "Head" ? 0.86f : q == "Belly" ? 0.7f : q == "Neck" ? 0.94f : 1f;
                bends[i] = ok && !(q.StartsWith("Blink") || q.StartsWith("Swirl") || q.StartsWith("Brow") || q.StartsWith("Lid") || q.StartsWith("Whisk") || q.StartsWith("Pupil") || q.StartsWith("Stache") || q == "Mouth" || q == "Hat" || q == "Root");
                if (ok && (q.StartsWith("Paw") || q.StartsWith("Foot"))) { var back = Quaternion.Inverse(restG[i]); soles.Add((i, back * (new Vector3(restP[i].x, 0f, restP[i].z - (man ? 0.07f : 0.02f)) - restP[i]), back * (new Vector3(restP[i].x, 0f, restP[i].z + (man ? 0.22f : 0.06f)) - restP[i]))); }
            }
            head = b[id["Head"]]; squash.goal = 1f; squash.Snap();
        }
        static bool Belongs(Transform x, Transform top, Dictionary<string, int> bind) { if (bind.ContainsKey(x.name)) return true; foreach (var c in x.GetComponentsInChildren<Transform>(true)) if (c != x && bind.ContainsKey(c.name)) return true; return false; }

        // ------------------------------------------------------------------ orders
        /// <summary>The whole body goes to this pose. "" = give the body back to the clip.</summary>
        public StoryPuppet To(string pose, float speed = 4f, float damp = 0.55f)
        {
            f = speed; z = damp; if (pose == "") { weight.goal = 0f; return this; } var p = Get(pose);
            for (int i = 0; i < b.Length; i++) Set(full, i, Bend(p, i)); lift.goal = p.lift; px.goal = p.pos.x; py.goal = p.pos.y; pz_.goal = p.pos.z; weight.goal = 1f; return this;
        }
        Vector3 Bend(Posture p, int i) { p.bone.TryGetValue(b[i].name, out var v); if (b[i].name == "Spine2" && p.bone.TryGetValue("Spine", out var sp)) v = sp * 0.5f; else if (b[i].name == "Spine" && id.ContainsKey("Spine2")) v *= 0.5f; return v; }
        static void Set(Spr[] s, int i, Vector3 v) { for (int k = 0; k < 3; k++) s[i * 3 + k].goal = v[k]; }
        /// <summary>A cut: be in the pose already.</summary>
        public StoryPuppet Cut(string pose) { To(pose); for (int i = 0; i < full.Length; i++) full[i].Snap(); lift.Snap(); px.Snap(); py.Snap(); pz_.Snap(); weight.Snap(); return this; }
        /// <summary>A bend on top of whatever the clip or the pose does. "" = none.</summary>
        public StoryPuppet Add(string pose, float speed = 4f, float damp = 0.5f) { pf = speed; pz = damp; var p = Get(pose == "" ? " " : pose); for (int i = 0; i < b.Length; i++) Set(plus, i, Bend(p, i)); return this; }
        public StoryPuppet Squash(float goal, bool now = false) { squash.goal = goal; if (now) squash.Snap(); return this; }
        /// <summary>Hit it: the spring does the rest.</summary>
        public StoryPuppet Kick(float v) { squash.v += v; return this; }
        public StoryPuppet Tilt(float deg) { tilt.goal = deg; return this; }
        public Transform Bone(string n) => b[id[n]];
        /// <summary>Everything off, at once.</summary>
        public void Reset()
        {
            weight = lift = px = py = pz_ = yaw = pitch = tilt = ikL = ikR = default; squash = default; squash.goal = 1f; squash.Snap(); System.Array.Clear(full, 0, full.Length); System.Array.Clear(plus, 0, plus.Length);
            look = reachL = reachR = null; ground = true; peek = 0f; lookSpeed = 3.4f; reachSpeed = 5f;
        }

        // ------------------------------------------------------------------ every frame
        public void Restore() { if (!saved) return; saved = false; for (int i = 1; i < b.Length; i++) if (b[i] != null) { b[i].localPosition = p0[i]; b[i].localRotation = r0[i]; b[i].localScale = s0[i]; } if (root != null) root.localScale = s0[0]; }
        static Quaternion Q(Vector3 e) => Quaternion.AngleAxis(e.x, Vector3.right) * Quaternion.AngleAxis(e.y, Vector3.forward) * Quaternion.AngleAxis(-e.z, Vector3.up);
        float N(float hz, float n) => Mathf.PerlinNoise(time * hz + seed * 7.3f, n) * 2f - 1f;

        public void Apply(float dt)
        {
            for (int i = 0; i < b.Length; i++) { p0[i] = b[i].localPosition; r0[i] = b[i].localRotation; s0[i] = b[i].localScale; } saved = true; time += dt; float w = Mathf.Clamp01(weight.Step(6f, 1f, dt));
            for (int i = 1; i < b.Length; i++)
            {
                float a = loose[i]; Vector3 e = default, x = default; for (int k = 0; k < 3; k++) { e[k] = full[i * 3 + k].Step(f * a, z * Mathf.Lerp(0.72f, 1f, (a - 0.45f) / 0.55f), dt); x[k] = plus[i * 3 + k].Step(pf * a, pz * a, dt); }
                if (!bends[i]) continue; x += Alive(b[i].name) * w;
                if (w > 0f) b[i].localRotation = Quaternion.Slerp(b[i].localRotation, restL[i] * Quaternion.Inverse(restG[i]) * Q(e) * restG[i], w);
                if (x.sqrMagnitude > 0.0001f) b[i].rotation = root.rotation * Q(x) * Quaternion.Inverse(root.rotation) * b[i].rotation;
            }
            var at = new Vector3(px.Step(f, z, dt), py.Step(f, z, dt), pz_.Step(f, z, dt)); lift.Step(f, z, dt); int hips = id["Hips"];
            if (w > 0f)
            {
                b[hips].position = Vector3.Lerp(b[hips].position, root.TransformPoint(restP[hips] + at), w);
                if (ground) { float low = 99f; foreach (var o in soles) low = Mathf.Min(low, Mathf.Min(b[o.i].TransformPoint(o.a).y, b[o.i].TransformPoint(o.b).y)); b[hips].position += Vector3.up * (root.position.y - low + lift.x * root.lossyScale.y) * w; }
            }
            if (look.HasValue) { var d = Quaternion.Inverse(root.rotation) * (look.Value - head.position); yaw.goal = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -80f, 80f) * 0.85f; pitch.goal = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -50f, 50f) * 0.8f; } else yaw.goal = pitch.goal = 0f;
            head.rotation = root.rotation * Quaternion.AngleAxis(yaw.Step(lookSpeed, 0.65f, dt), Vector3.up) * Quaternion.AngleAxis(pitch.Step(lookSpeed, 0.65f, dt), Vector3.right) * Quaternion.AngleAxis(tilt.Step(3f, 0.6f, dt), Vector3.forward) * Quaternion.Inverse(root.rotation) * head.rotation;
            Reach(".L", reachL, ref ikL, ref lastL, dt); Reach(".R", reachR, ref ikR, ref lastR, dt);
            if (man) { Apart(".L"); Apart(".R"); }
            if (peek > 0f && id.TryGetValue("Blink.R", out int eye)) b[eye].localScale *= Mathf.Max(0.001f, 1f - peek);
            float q = Mathf.Clamp(squash.Step(4.5f, 0.32f, dt), 0.3f, 2.2f); if (Mathf.Abs(q - 1f) > 0.002f) { float side = 1f / Mathf.Sqrt(q); root.localScale = Vector3.Scale(s0[0], new Vector3(side, q, side)); }
        }

        Vector3 Alive(string n)
        {
            float br = Mathf.Sin(time * 3.3f + seed * 2f);
            switch (n)
            {
                case "Chest": return new Vector3(-1.4f * br, 0.8f * N(0.5f, 1f), 0f); case "Belly": return new Vector3(-3f * br, 0f, 0f); case "Neck": return new Vector3(br + 1.4f * N(0.6f, 2f), 0f, 1.6f * N(0.45f, 3f)); case "Head": return new Vector3(1.6f * N(0.7f, 4f), 2.4f * N(0.5f, 5f), 0f);
                case "Ear.L": case "Ear.R": { float t = Mathf.Repeat(time * 0.41f + seed + (n == "Ear.L" ? 0f : 0.37f), 1f); return new Vector3(t < 0.07f ? -26f * Mathf.Sin(t / 0.07f * Mathf.PI) : 0f, 0f, 0f); }
                default: if (n.StartsWith("Tail")) { int i = n[4] - '0'; return new Vector3(0f, (1f + 0.9f * i) * Mathf.Sin(time * 2.3f + seed - i * 0.55f), 0f); } return Vector3.zero;
            }
        }

        // ------------------------------------------------------------------ his arms do not go through him
        struct Lump { public string bone; public Vector3 at, size; }
        /// <summary>Belly, chest and head as three eggs, measured on the model in its rest pose: bone, middle, half sizes in metres.</summary>
        static readonly Lump[] Lumps = { new Lump { bone = "Spine", at = new Vector3(0f, 0.66f, -0.01f), size = new Vector3(0.40f, 0.34f, 0.37f) }, new Lump { bone = "Chest", at = new Vector3(0f, 0.98f, 0f), size = new Vector3(0.32f, 0.27f, 0.33f) }, new Lump { bone = "Head", at = new Vector3(0f, 1.40f, -0.02f), size = new Vector3(0.30f, 0.29f, 0.31f) } };
        /// <summary>How far this point has to go to be this far outside of him.</summary>
        Vector3 Out(Vector3 q, float margin)
        {
            Vector3 best = Vector3.zero; foreach (var u in Lumps)
            {
                int i = id[u.bone]; var turn = b[i].rotation * Quaternion.Inverse(restG[i]); float k = root.lossyScale.y; Vector3 c = b[i].position + turn * (u.at - restP[i]) * k, r = (u.size + Vector3.one * margin) * k, d = Quaternion.Inverse(turn) * (q - c); var n = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z); float m = n.magnitude; if (m >= 1f) continue;
                if (m < 0.05f) { n = Vector3.forward; m = 1f; } Vector3 push = c + turn * Vector3.Scale(n / m, r) - q; if (push.sqrMagnitude > best.sqrMagnitude) best = push;
            }
            return best;
        }
        /// <summary>Forearm, palm and fingers are moved out of the belly, the chest and the head; the shoulder and the elbow follow.</summary>
        void Apart(string side)
        {
            Transform u = b[id["UpArm" + side]], l = b[id["LoArm" + side]], p = b[id["Hand" + side]], g = b[id["Fingers" + side]];
            Vector3 away = Vector3.ProjectOnPlane(u.position - b[id["Chest"]].position, root.up).normalized;
            for (int n = 0; n < 6; n++)
            {
                Vector3 h = p.position, dir = (g.position - h).normalized; float k = root.lossyScale.y; Vector3 a = Out(h, 0.075f), f = Out(h + dir * 0.17f * k, 0.07f), t = Out(h + dir * 0.32f * k, 0.045f), m = Out(Vector3.Lerp(l.position, h, 0.55f), 0.075f), e = Out(l.position, 0.05f); Vector3 move = a; if (f.sqrMagnitude > move.sqrMagnitude) move = f; if (t.sqrMagnitude > move.sqrMagnitude) move = t; if (m.sqrMagnitude > move.sqrMagnitude) move = m;
                if (move.sqrMagnitude < 1e-6f && e.sqrMagnitude < 1e-6f) return; Bend(u, l, p, h + move, l.position + e * 1.5f + move * 0.5f + (e.sqrMagnitude > 1e-6f ? away * (0.10f * (n + 1)) : Vector3.zero));        // an elbow in his side swings out
            }
        }
        static void Bend(Transform u, Transform l, Transform p, Vector3 goal, Vector3 elbow)
        {
            float A = (l.position - u.position).magnitude, B = (p.position - l.position).magnitude, d = Mathf.Clamp((goal - u.position).magnitude, Mathf.Abs(A - B) + 0.001f, A + B - 0.0005f); Vector3 dir = (goal - u.position).normalized, bend = Vector3.ProjectOnPlane(elbow - u.position, dir); if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            float cos = Mathf.Clamp((A * A + d * d - B * B) / (2f * A * d), -1f, 1f); Vector3 knee = u.position + dir * (A * cos) + bend.normalized * (A * Mathf.Sqrt(1f - cos * cos)); u.rotation = Quaternion.FromToRotation(l.position - u.position, knee - u.position) * u.rotation; l.rotation = Quaternion.FromToRotation(p.position - l.position, u.position + dir * d - l.position) * l.rotation;
        }

        /// <summary>A hand or a front paw goes to a point of the world; a little too far is reached by stretching.</summary>
        void Reach(string side, Vector3? to, ref Spr w, ref Vector3 last, float dt)
        {
            w.goal = to.HasValue ? 1f : 0f; if (to.HasValue) last = to.Value; float a = Mathf.Clamp(w.Step(reachSpeed, 0.8f, dt), 0f, 1.06f); if (a < 0.01f) return;
            Transform u = b[id[(man ? "UpArm" : "UpLegF") + side]], l = b[id[(man ? "LoArm" : "LoLegF") + side]], p = b[id[(man ? "Hand" : "PawF") + side]]; Vector3 goal = Vector3.LerpUnclamped(p.position, last, a); var pr = p.rotation;
            float A = (l.position - u.position).magnitude, B = (p.position - l.position).magnitude, d = (goal - u.position).magnitude, k = Mathf.Clamp((d / 0.985f - A) / B, 1f, 1.3f); if (k > 1f) { p.localPosition *= k; B *= k; } d = Mathf.Clamp(d, Mathf.Abs(A - B) + 0.001f, A + B - 0.0005f);
            Vector3 dir = (goal - u.position).normalized, bend = Vector3.ProjectOnPlane(l.position - Vector3.Lerp(u.position, p.position, 0.5f), dir); if (man) bend = Vector3.ProjectOnPlane((u.position - b[id["Chest"]].position).normalized + Vector3.down * 0.9f, dir); if (bend.sqrMagnitude < 1e-6f) bend = Vector3.down;
            float cos = Mathf.Clamp((A * A + d * d - B * B) / (2f * A * d), -1f, 1f); Vector3 knee = u.position + dir * (A * cos) + bend.normalized * (A * Mathf.Sqrt(1f - cos * cos));
            u.rotation = Quaternion.FromToRotation(l.position - u.position, knee - u.position) * u.rotation; l.rotation = Quaternion.FromToRotation(p.position - l.position, goal - l.position) * l.rotation; if (!man) p.rotation = Quaternion.Slerp(p.rotation, pr, 0.4f);
        }
    }
}
