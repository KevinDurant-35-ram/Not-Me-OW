using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Acting for the clips. A Puppet bends the bones after the game has finished its frame and before the film camera renders, then puts everything back,
    /// so nothing of this reaches the game. A pose is a line of text in the language of Tools/Blender/characters/posekit.py (degrees, character axes:
    /// pitch, roll, yaw). Every channel is a second-order spring, so each change of pose brings its own anticipation, overshoot and settling;
    /// ears, tail and head are looser than the hips and arrive later.
    /// </summary>
    public static partial class ShortsStudio
    {
        /// <summary>f = speed (Hz), z = damping (1 = no overshoot), r = first reaction (negative = winds up the other way first).</summary>
        struct Spr
        {
            public float x, v, goal, was;
            public float Step(float f, float z, float r, float dt)
            {
                float w = 2f * Mathf.PI * Mathf.Max(0.05f, f), k1 = 2f * z / w, k2 = 1f / (w * w), k3 = r * z / w; int n = 8; float h = dt / n, xd = (goal - was) / dt; was = goal;
                for (int i = 0; i < n; i++) { float s2 = Mathf.Max(k2, Mathf.Max(h * h / 2f + h * k1 / 2f, h * k1)); x += h * v; v += h * (goal + k3 * xd - x - k1 * v) / s2; }
                return x;
            }
            public void Snap() { x = was = goal; v = 0f; }
        }

        class Posture { public readonly Dictionary<string, Vector3> bone = new Dictionary<string, Vector3>(); public float lift; public Vector3 pos; }
        static readonly Dictionary<string, Posture> poses = new Dictionary<string, Posture>();

        static readonly Dictionary<string, string> Lib = new Dictionary<string, string>
        {
            // ---- cats. FL FR BL BR = one leg (upper, lower, paw pitch; optional roll, yaw of the upper part); T = tail in five parts + roll; E = both ears
            ["stand"] = "T 10 6 4 0 0 0",
            ["sit"] = "FL 40 0 -2; FR 40 0 -2; BL -62 78 22; BR -62 78 22; T -62 -10 10 26 30 0; H -40; S 4; C 6; N 16; HD 12; pos 0 .04 0; lift -.035",
            ["tall"] = "@sit; H -46; C 0; N 6; HD 14; E 10; lift -.02; FL 46 0 -4; FR 46 0 -4",
            ["slump"] = "@sit; H -30; S 14; C 18; N 22; HD 24; E -26; lift -.05",
            ["shock"] = "@sit; H -52; S -6; C -6; N 20; HD 24; E -36; FL 28 26 10 -14; FR 28 26 10 14; T -30 20 24 10 0 0; lift -.01",
            ["duck"] = "FL -50 96 -30; FR -50 96 -30; BL -84 130 -40; BR -84 130 -40; T -80 -4 0 6 8 0; E -58; C 6; N 26; HD 6; H 2; lift -.02",
            ["crouch"] = "FL -30 62 -30; FR -30 62 -30; BL -44 70 -24; BR -44 70 -24; T -40 -10 0 10 14 0; E -18; H 2; N -4",
            ["wiggle"] = "@crouch; H 16; C -10; N -12; HD -6; T -10 20 14 10 10 0; E 14",
            ["heart"] = "@sit; FR -50 -94 -14 -24; C -6; N 16; HD 14 12 0; E 4",
            ["sweep"] = "@sit; FR -84 -10 -20 34 0; C 0 -4 -12; N 6; HD 4 -8 -10; E 6",
            ["present"] = "@sit; FL -84 -12 -24 -34 0; FR -84 -12 -24 34 0; H -48; C -6; N 6; HD 6 0 0; E 8",
            ["shrug"] = "@sit; FL -40 -70 -30 -52 0; FR -40 -70 -30 52 0; H -46; C 4; N 30; HD -2 16 0; E -14; lift -.02",
            ["pray"] = "@sit; FL -56 -78 -10 22 0; FR -56 -78 -10 -22 0; H -46; C -6; N 18; HD 18; E 12",
            ["slam"] = "@sit; FR -70 16 -30 4 0; H -32; S 8; C 10; N 4; HD 6; E -14",
            ["windup"] = "@sit; FR -168 -20 10 10 0; H -48; S -4; C -6 0 -8; N 22; HD 20 6 0; E 10",
            ["point_r"] = "@sit; FR -88 -4 8 0 -52; C 0 4 22; N 8 0 10; HD 6 0 12; E -8; H -44",
            ["point_l"] = "@sit; FL -88 -4 8 0 52; C 0 -4 -22; N 8 0 -10; HD 6 0 -12; E -8; H -44",
            ["cover"] = "@sit; FL -118 -66 10 30 0; FR -118 -66 10 -30 0; C 10; N 26; HD 30; E -40; H -36",
            ["lick"] = "@sit; FR -48 -74 30 -15; C 4 4 0; N 26 0 -12; HD 30 8 -14",
            ["lick2"] = "@sit; FR -56 -80 16 -15; C 4 4 0; N 20 0 -12; HD 14 8 -14",
            ["wave"] = "@sit; FR -140 -30 -20 26 0; C 0 -8 0; N 8; HD 6 12 0; E 8",
            ["wave2"] = "@sit; FR -140 -50 20 58 0; C 0 -8 0; N 8; HD 6 -8 0; E 8",
            ["rub"] = "@sit; FL -52 -60 6 26 0; FR -60 -50 -20 -26 0; H -36; C 14; N 24; HD 8; E -8",
            ["rub2"] = "@sit; FL -60 -50 -20 26 0; FR -52 -60 6 -26 0; H -34; C 14; N 24; HD 8; E -8",
            ["laugh"] = "@sit; H -50; S -8; C -10; N -16; HD -30; E 16; FL 30 12 0; FR 30 12 0; lift .0",
            ["laugh2"] = "@sit; H -44; S 2; C 0; N -8; HD -18; E 6; lift -.035",
            ["tap"] = "@sit; FR -96 -10 -10 4 0; C 4 0 8; N 10; HD 20 0 8; E 10",
            ["tap2"] = "@sit; FR -70 20 -40 4 0; C 8 0 8; N 12; HD 26 0 8; E 10",
            ["up"] = "FL -60 10 10; FR -60 10 10; BL 44 18 4; BR 44 18 4; T -34 10 14 10 6 0; H -62; C 4; N 24; HD 16; pos 0 .03 0",
            ["kick_l"] = "@up; BL -76 6 -6; BR 48 16 2; FL -60 -50 0 -60 0; FR -60 -50 0 60 0; H -72 -8 0; C 4 8 0; HD 14 10 0; lift .05; E 12",
            ["kick_r"] = "@up; BR -76 6 -6; BL 48 16 2; FL -60 -50 0 -60 0; FR -60 -50 0 60 0; H -72 8 0; C 4 -8 0; HD 14 -10 0; lift .05; E 12",
            ["dance_d"] = "@up; BL 10 62 -10; BR 10 62 -10; FL -60 -50 0 -60 0; FR -60 -50 0 60 0; H -56; HD 22; E -10",
            ["cheer"] = "@up; FL -160 10 -10 -16 0; FR -160 10 -10 16 0; H -70; N 32; HD 24; lift .08; E 14",
            ["yoohoo"] = "@up; FR -166 -10 -10 30 0; FL -50 40 20 -10 0; H -70 -8 0; C 0 -8 0; HD 6 14 0; E 14",
            ["yoohoo2"] = "@up; FR -150 -46 20 62 0; FL -50 40 20 -10 0; H -70 6 0; C 0 6 0; HD 6 -10 0; E 14",
            ["stiff"] = "FL 0 0 0; FR 0 0 0; BL 0 0 0; BR 0 0 0; T 80 0 0 0 0 0; E -40; N -20; HD 0; lift .02",
            // ---- the painter. AL AR = arm (upper three, elbow three, hand three); LL LR = leg (thigh, shin, foot); fist = fingers
            ["m_stand"] = "UpArm.L 0 62 0; UpArm.R 0 -62 0; LoArm.L 0 0 -22; LoArm.R 0 0 22; Fingers.L 0 30 0; Fingers.R 0 -30 0",
            ["m_shock"] = "UpArm.L 0 -20 -20; UpArm.R 0 20 20; LoArm.L 0 -40 -50; LoArm.R 0 40 50; H -8; S -10; C -6; N -8; HD -6; LL -14 10 4; LR -14 10 4; lift .05; Belly -14",
            ["m_up"] = "@m_stand; S -6; C -4; N -8; HD -12; UpArm.L 0 50 -10; UpArm.R 0 -50 10; Belly -10",
            ["m_shield"] = "UpArm.L 0 -40 -50; UpArm.R 0 40 50; LoArm.L 0 -70 -60; LoArm.R 0 70 60; S 10; HD -20; H 4; LL -24 40 -16; LR -24 40 -16; Fingers.L 0 0 0; Fingers.R 0 0 0",
            ["m_squash"] = "UpArm.L 0 10 -20; UpArm.R 0 -10 20; LoArm.L 0 -30 0; LoArm.R 0 30 0; LL -70 110 -40; LR -70 110 -40; S 12; C 8; N 10; HD 10; Belly 20; Fingers.L 0 0 0; Fingers.R 0 0 0",
            ["m_stomp"] = "@m_stand; UpArm.L 20 40 -30; UpArm.R 20 -40 30; LoArm.L 0 0 -80; LoArm.R 0 0 80; Fingers.L 0 80 0; Fingers.R 0 -80 0; S 10; C 8; HD -8",
            ["m_hips"] = "UpArm.L 14 52 22; UpArm.R 14 -52 -22; LoArm.L 0 0 -100; LoArm.R 0 0 100; Fingers.L 0 60 0; Fingers.R 0 -60 0; S -10; C -4; N 8; HD 12; Belly -8",
            ["m_lean"] = "@m_hips; H 20; S 24; C 10; N 8; HD -6 0 0; LL -10 0 0",
            ["m_tiptoe"] = "UpArm.L 0 0 -40; UpArm.R 0 0 40; LoArm.L 0 -30 -80; LoArm.R 0 30 80; S 16; C 12; N 6; HD -14; Fingers.L 0 20 0; Fingers.R 0 -20 0",
        };

        static Posture Get(string name)
        {
            if (poses.TryGetValue(name, out var done)) return done;
            if (!Lib.TryGetValue(name, out var line)) line = name;                    // a pose may also be written in place
            var p = new Posture();
            foreach (var part in line.Split(';'))
            {
                var w = part.Trim().Split(' '); if (w[0].Length == 0) continue; float N(int i) => w.Length > i ? float.Parse(w[i], Inv) : 0f; var v = new Vector3(N(1), N(2), N(3));
                if (w[0][0] == '@') { var b = Get(w[0].Substring(1)); foreach (var kv in b.bone) p.bone[kv.Key] = kv.Value; p.lift = b.lift; p.pos = b.pos; continue; }
                switch (w[0])
                {
                    case "H": p.bone["Hips"] = v; break; case "S": p.bone["Spine"] = v; break; case "C": p.bone["Chest"] = v; break; case "N": p.bone["Neck"] = v; break; case "HD": p.bone["Head"] = v; break;
                    case "E": p.bone["Ear.L"] = p.bone["Ear.R"] = new Vector3(v.x, 0f, 0f); break;
                    case "FL": case "FR": case "BL": case "BR": string s = w[0][0] + "." + w[0][1]; p.bone["UpLeg" + s] = new Vector3(N(1), N(4), N(5)); p.bone["LoLeg" + s] = new Vector3(N(2), 0f, 0f); p.bone["Paw" + s] = new Vector3(N(3), 0f, 0f); break;
                    case "LL": case "LR": string q = "." + w[0][1]; p.bone["Thigh" + q] = new Vector3(N(1), 0f, 0f); p.bone["Shin" + q] = new Vector3(N(2), 0f, 0f); p.bone["Foot" + q] = new Vector3(N(3), 0f, 0f); break;
                    case "T": { float sum = 0f, prev = 0f; var c = new float[5]; for (int i = 0; i < 5; i++) c[i] = sum += N(1 + i); for (int i = 0; i < 8; i++) { float u = Mathf.Clamp((i + 0.5f) / 8f * 5f - 0.5f, 0f, 4f); int k = Mathf.Min(3, (int)u); float a = Mathf.Lerp(c[k], c[k + 1], u - k); p.bone["Tail" + (i + 1)] = new Vector3(a - prev, N(6) * (i + 1) / 8f, 0f); prev = a; } } break;
                    case "lift": p.lift = v.x; break; case "pos": p.pos = new Vector3(-v.x, v.z, -v.y); break;
                    default: p.bone[w[0]] = v; break;
                }
            }
            return poses[name] = p;
        }

        partial class Puppet                                                     // V2 = the acting of clips 20 and later, see ShortsActing2.cs; everything before is filmed without it
        {
            public readonly Transform root; public readonly bool man; readonly CharacterFace face; public readonly Transform head;
            readonly Transform[] b; readonly int[] par; readonly Quaternion[] restL, restG; readonly Vector3[] restP; readonly Dictionary<string, int> id = new Dictionary<string, int>(); readonly float[] loose;
            readonly Spr[] full, plus; float f = 4f, z = 0.6f, r, pf = 4f, pz = 0.6f, pr;                       // full = the whole pose, plus = on top of whatever the clip does
            Spr weight, lift, px, py, pz_; readonly Dictionary<string, Spr> s = new Dictionary<string, Spr>(); readonly Dictionary<string, Vector2> how = new Dictionary<string, Vector2>();
            readonly List<(int i, Vector3 a, Vector3 b)> soles = new List<(int, Vector3, Vector3)>(); readonly Vector3[] p0; readonly Quaternion[] r0; readonly Vector3[] s0; readonly float seed;
            public Vector3? look, reachL, reachR; public float life = 1f, shiver, time; public bool ground = true;
            Transform mouth, browL, browR; int mouthUp; readonly Vector3 eyeL, eyeR; Transform goggles; Transform[] eyes = new Transform[2], pupils = new Transform[2], rims = new Transform[2], glints = new Transform[4]; Vector3[] eyeRest = new Vector3[2];

            public Puppet(Transform t, CharacterFace fc, string fbx, bool isMan, float sd)
            {
                root = t; face = fc; man = isMan; seed = sd; b = t.GetComponentsInChildren<Transform>(true).Where(x => x == t || BoneName(x)).ToArray(); int n = b.Length;
                par = new int[n]; restL = new Quaternion[n]; restG = new Quaternion[n]; restP = new Vector3[n]; loose = new float[n]; full = new Spr[n * 3]; plus = new Spr[n * 3]; p0 = new Vector3[n]; r0 = new Quaternion[n]; s0 = new Vector3[n];
                var skin = AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<SkinnedMeshRenderer>().First(x => x.name.EndsWith("_Body")); var top = skin.transform.root; var bind = new Dictionary<string, Matrix4x4>(); for (int i = 0; i < skin.bones.Length; i++) bind[skin.bones[i].name] = top.worldToLocalMatrix * skin.transform.localToWorldMatrix * skin.sharedMesh.bindposes[i].inverse;
                for (int i = 0; i < n; i++)
                {
                    id[b[i].name] = i; par[i] = Array.IndexOf(b, b[i].parent); bool ok = bind.TryGetValue(b[i].name, out var m); restG[i] = ok ? m.rotation : par[i] >= 0 ? restG[par[i]] * b[i].localRotation : Quaternion.identity; restP[i] = ok ? (Vector3)m.GetColumn(3) : Vector3.zero; if (i == 0) restG[0] = Quaternion.identity;
                    restL[i] = par[i] >= 0 && ok ? Quaternion.Inverse(restG[par[i]]) * restG[i] : b[i].localRotation; string q = b[i].name; loose[i] = q.StartsWith("Tail") ? 0.62f - 0.02f * (q[4] - '0') : q.StartsWith("Ear") ? 0.8f : q == "Head" ? 0.86f : q == "Belly" ? 0.7f : q == "Neck" ? 0.94f : 1f;
                    if (q.StartsWith("Paw") || q.StartsWith("Foot")) { var back = Quaternion.Inverse(restG[i]); soles.Add((i, back * (new Vector3(restP[i].x, 0f, restP[i].z - (man ? 0.07f : 0.02f)) - restP[i]), back * (new Vector3(restP[i].x, 0f, restP[i].z + (man ? 0.22f : 0.06f)) - restP[i]))); }
                }
                foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
                head = b[id["Head"]]; mouth = b[id["Mouth"]]; browL = b[id["Brow.L"]]; browR = b[id["Brow.R"]]; var up = restG[id["Head"]] * Vector3.up; { var g = restG[id["Mouth"]]; float best = 0f; for (int i = 0; i < 3; i++) { var a = Vector3.zero; a[i] = 1f; float d = Mathf.Abs((g * a).y); if (d > best) { best = d; mouthUp = i; } } }
                eyeL = restP[id["Swirl.L"]]; eyeR = restP[id["Swirl.R"]]; MakeEyes(); foreach (var k in new[] { "squash", "eyes", "open", "pupil", "puff", "size" }) Now(k, k == "eyes" ? 0f : k == "pupil" ? 0.55f : 1f);
                weight.Snap();
            }
            static bool BoneName(Transform x) => x.GetComponent<Renderer>() == null && x.GetComponent<Light>() == null;

            // ---------------- orders
            /// <summary>The whole body goes to this pose. "" = give the body back to the game's clip.</summary>
            public Puppet To(string pose, float speed = 4f, float damp = 0.5f, float react = 0f) { f = speed; z = damp; r = react; if (pose == "") { weight.goal = 0f; return this; } var p = Get(pose); for (int i = 0; i < b.Length; i++) { p.bone.TryGetValue(b[i].name, out var v); if (b[i].name == "Spine2" && p.bone.TryGetValue("Spine", out var sp)) v = sp * 0.5f; else if (b[i].name == "Spine" && id.ContainsKey("Spine2")) v *= 0.5f; if (V2) Want(true, i, v); else for (int k = 0; k < 3; k++) full[i * 3 + k].goal = v[k]; } if (V2 && react == 0f && speed >= 5.5f) r = -0.4f; if (V2) Weight(speed); lift.goal = p.lift; px.goal = p.pos.x; py.goal = p.pos.y; pz_.goal = p.pos.z; if (weight.goal < 0.5f) { weight.goal = 1f; if (weight.x < 0.02f) SnapPose(); } return this; }
            void SnapPose() { if (V2) Flush(); for (int i = 0; i < full.Length; i++) full[i].Snap(); lift.Snap(); px.Snap(); py.Snap(); pz_.Snap(); }
            /// <summary>A cut: be in the pose already.</summary>
            public Puppet Cut(string pose) { To(pose); SnapPose(); weight.Snap(); time = 0f; return this; }
            /// <summary>A bend on top of the clip on screen. "" = none.</summary>
            public Puppet Add(string pose, float speed = 4f, float damp = 0.5f, float react = 0f) { pf = speed; pz = damp; pr = react; var p = pose == "" ? null : Get(pose); for (int i = 0; i < b.Length; i++) { Vector3 v = Vector3.zero; p?.bone.TryGetValue(b[i].name, out v); if (V2) Want(false, i, v); else for (int k = 0; k < 3; k++) plus[i * 3 + k].goal = v[k]; } return this; }
            /// <summary>One number: squash, eyes (0..1 cartoon eyes on), open, pupil, size, lx, ly, brow, angry, mouth, wide, puff, tilt, hop.</summary>
            public Puppet Go(string k, float v, float speed = 5f, float damp = 0.45f) { s.TryGetValue(k, out var q); q.goal = v; s[k] = q; how[k] = new Vector2(speed, damp); return this; }
            public Puppet Now(string k, float v) { s.TryGetValue(k, out var q); q.goal = v; q.Snap(); s[k] = q; if (!how.ContainsKey(k)) how[k] = new Vector2(5f, 0.45f); return this; }
            /// <summary>Hit it: a push of speed, the spring does the rest.</summary>
            public Puppet Kick(string k, float v) { s.TryGetValue(k, out var q); q.v += v; s[k] = q; if (!how.ContainsKey(k)) how[k] = new Vector2(5f, 0.45f); return this; }
            public float At(string k) => s.TryGetValue(k, out var q) ? q.x : 0f;
            public Puppet Big(float pupil = 0.55f, float size = 1f, float open = 1f) { Go("eyes", 1f, 7f, 0.4f); Go("pupil", pupil, 6f, 0.4f); Go("size", size, 6f, 0.4f); Go("open", open, 8f, 0.6f); return this; }
            /// <summary>How fast the head turns.</summary>
            public void how2(float f_, float z_) => how["yaw"] = how["pitch"] = new Vector2(f_, z_);
            public Puppet Small() { Go("eyes", 0f, 9f, 1f); return this; }
            public Puppet Reset() { weight = default; foreach (var k in s.Keys.ToArray()) Now(k, k == "squash" || k == "open" || k == "puff" || k == "size" ? 1f : k == "pupil" ? 0.55f : 0f); Array.Clear(plus, 0, plus.Length); look = reachL = reachR = null; if (V2) Reset2(); shiver = 0f; life = 1f; ground = true; time = 0f; return this; }

            // ---------------- every frame
            public void Save() { for (int i = 0; i < b.Length; i++) { p0[i] = b[i].localPosition; r0[i] = b[i].localRotation; s0[i] = b[i].localScale; } }
            public void Restore() { for (int i = 0; i < b.Length; i++) { b[i].localPosition = p0[i]; b[i].localRotation = r0[i]; b[i].localScale = s0[i]; } }
            public IEnumerable<Transform> Bones => b;
            public Transform Bone(string n) => b[id[n]];
            /// <summary>Something to wear: position and rotation as on the standing animal.</summary>
            public void Wear(Transform t, string bone, Vector3 at, Quaternion rot) { int i = id[bone]; var inv = Quaternion.Inverse(restG[i]); t.SetParent(b[i], false); t.localPosition = inv * (at - restP[i]) / b[i].lossyScale.x * root.lossyScale.x; t.localRotation = inv * rot; }
            /// <summary>Something on the head: offset and turn as if he stood upright and looked ahead.</summary>
            public void Put(Transform t, Vector3 off, Quaternion rot) { var inv = Quaternion.Inverse(restG[id["Head"]]); t.SetParent(head, false); t.localPosition = inv * off / head.lossyScale.x * root.lossyScale.x; t.localRotation = inv * rot; t.localScale = Vector3.one * (root.lossyScale.x / head.lossyScale.x); }
            static Quaternion Q(Vector3 e) => Quaternion.AngleAxis(e.x, Vector3.right) * Quaternion.AngleAxis(e.y, Vector3.forward) * Quaternion.AngleAxis(-e.z, Vector3.up);
            float N(float hz, float n) => Mathf.PerlinNoise(time * hz + seed * 7.3f, n) * 2f - 1f;

            public void Apply(float dt)
            {
                time += dt; if (V2) Before(dt); foreach (var k in s.Keys.ToArray()) { var q = s[k]; var h = how[k]; q.Step(h.x, h.y, 0f, dt); s[k] = q; }
                float w = Mathf.Clamp01(weight.Step(9f, 1f, 0f, dt)); int hips = id["Hips"];
                for (int i = 1; i < b.Length; i++)
                {
                    float a = V2 ? Loose2(i) : loose[i]; Vector3 e = default, x = default; for (int k = 0; k < 3; k++) { e[k] = full[i * 3 + k].Step(f * a, z * Mathf.Lerp(0.72f, 1f, (a - 0.45f) / 0.55f), r, dt); x[k] = plus[i * 3 + k].Step(pf * a, pz * a, pr, dt); }
                    string n = b[i].name; if (V2) Fingers2(n, dt, ref e); Vector3 alive = Alive(n) * life; if (V2) alive += Alive2(n) * life + Mood2(n); if (shiver > 0f && n != "Hips") alive += new Vector3(Mathf.Sin(time * 71f + i), Mathf.Sin(time * 83f + i * 2f), Mathf.Sin(time * 77f + i * 3f)) * shiver;
                    if (w > 0f && !n.StartsWith("Blink") && !n.StartsWith("Swirl") && !n.StartsWith("Brow") && !n.StartsWith("Lid") && !n.StartsWith("Whisk") && !n.StartsWith("Pupil") && !n.StartsWith("Stache") && n != "Mouth" && n != "Hat" && n != "Root" && restP[i] != Vector3.zero) { var full_ = restL[i] * Quaternion.Inverse(restG[i]) * Q(e) * restG[i]; b[i].localRotation = Quaternion.SlerpUnclamped(b[i].localRotation, full_, w); }
                    Vector3 on = x + alive; if (on.sqrMagnitude > 0.0001f) b[i].rotation = root.rotation * Q(on) * Quaternion.Inverse(root.rotation) * b[i].rotation;
                }
                if (w > 0f) { var at = new Vector3(px.Step(f, z, r, dt), py.Step(f, z, r, dt), pz_.Step(f, z, r, dt)); b[hips].position = Vector3.Lerp(b[hips].position, root.TransformPoint(restP[hips] + at), w); }
                lift.Step(f, z, r, dt);
                if (w > 0f && ground) { float low = 99f; foreach (var o in soles) { low = Mathf.Min(low, b[o.i].TransformPoint(o.a).y, b[o.i].TransformPoint(o.b).y); } b[hips].position += Vector3.up * (root.position.y - low + lift.x * root.lossyScale.y) * w; }
                // head follows the look
                s.TryGetValue("yaw", out var yaw); s.TryGetValue("pitch", out var pit);
                var lookNow = V2 ? headLook : look; if (lookNow.HasValue) { var d = Quaternion.Inverse(root.rotation) * (lookNow.Value - head.position); yaw.goal = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -80f, 80f) * 0.85f; pit.goal = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -45f, 45f) * 0.8f; } else yaw.goal = pit.goal = 0f;
                s["yaw"] = yaw; s["pitch"] = pit; if (!how.ContainsKey("yaw")) how["yaw"] = how["pitch"] = new Vector2(3.4f, 0.62f);
                head.rotation = root.rotation * Quaternion.AngleAxis(yaw.x, Vector3.up) * Quaternion.AngleAxis(pit.x - 7f * At("talk"), Vector3.right) * Quaternion.AngleAxis(At("tilt"), Vector3.forward) * Quaternion.Inverse(root.rotation) * head.rotation;
                Reach(".L", reachL, dt); Reach(".R", reachR, dt); if (!man) { float puff = At("puff"); if (Mathf.Abs(puff - 1f) > 0.01f) b[id["Tail2"]].localScale = new Vector3(puff, 1f, puff); }
                float q_ = Mathf.Clamp(At("squash"), 0.35f, 1.9f), side = 1f / Mathf.Sqrt(q_); if (Mathf.Abs(q_ - 1f) > 0.002f) root.localScale = Vector3.Scale(s0[0], new Vector3(side, q_, side)); root.position += Vector3.up * Mathf.Max(0f, At("hop"));
                Face(dt);
            }

            Vector3 Alive(string n)
            {
                float br = Mathf.Sin(time * 3.3f + seed * 2f); switch (n)
                {
                    case "Chest": return new Vector3(-1.4f * br, 0.8f * N(0.5f, 1f), 0f); case "Belly": return new Vector3(-3f * br, 0f, 0f); case "Neck": return new Vector3(1.0f * br + 1.4f * N(0.6f, 2f), 0f, 1.6f * N(0.45f, 3f)); case "Head": return new Vector3(1.6f * N(0.7f, 4f), 2.4f * N(0.5f, 5f), 0f);
                    case "Ear.L": case "Ear.R": { float t = Mathf.Repeat(time * 0.41f + seed + (n == "Ear.L" ? 0f : 0.37f), 1f); return new Vector3(t < 0.07f ? -26f * Mathf.Sin(t / 0.07f * Mathf.PI) : 0f, 0f, 0f); }
                    default: if (n.StartsWith("Tail")) { int i = n[4] - '0'; return new Vector3(0f, (1f + 0.9f * i) * Mathf.Sin(time * 2.3f + seed - i * 0.55f), 0f); } return Vector3.zero;
                }
            }

            /// <summary>The paw goes to a point of the world; what is too far is reached by stretching, as cartoon arms do.</summary>
            void Reach(string leg, Vector3? to, float dt)
            {
                string k = "ik" + leg; s.TryGetValue(k, out var w); w.goal = to.HasValue ? 1f : 0f; if (!how.ContainsKey(k)) how[k] = new Vector2(5f, 0.75f); s[k] = w; int kk = leg == ".L" ? 0 : 1; if (to.HasValue) lastReach[kk] = to.Value; float a = Mathf.Clamp(w.x, 0f, 1.08f); if (a < 0.01f) return;
                Transform u = b[id[(man ? "UpArm" : "UpLegF") + leg]], l = b[id[(man ? "LoArm" : "LoLegF") + leg]], p = b[id[(man ? "Hand" : "PawF") + leg]]; Vector3 goal = Vector3.LerpUnclamped(p.position, lastReach[kk], a); Quaternion pr = p.rotation; float A = (l.position - u.position).magnitude, B = (p.position - l.position).magnitude, d = (goal - u.position).magnitude, k1 = Mathf.Max(1f, (d / 0.985f - A) / B); if (V2) k1 = Mathf.Min(k1, 1.25f);
                if (k1 > 1f) { p.localPosition *= k1; B *= k1; } d = Mathf.Clamp(d, Mathf.Abs(A - B) + 0.001f, A + B - 0.0005f);
                Vector3 dir = (goal - u.position).normalized, bend = Vector3.ProjectOnPlane(l.position - Vector3.Lerp(u.position, p.position, 0.5f), dir); if (man) bend = Vector3.ProjectOnPlane((u.position - b[id["Chest"]].position).normalized + Vector3.down * 0.9f, dir); if (bend.sqrMagnitude < 1e-6f) bend = Vector3.down; float cos = Mathf.Clamp((A * A + d * d - B * B) / (2f * A * d), -1f, 1f); Vector3 knee = u.position + dir * (A * cos) + bend.normalized * (A * Mathf.Sqrt(1f - cos * cos));
                u.rotation = Quaternion.FromToRotation(l.position - u.position, knee - u.position) * u.rotation; l.rotation = Quaternion.FromToRotation(p.position - l.position, goal - l.position) * l.rotation; if (!man) p.rotation = Quaternion.Slerp(p.rotation, pr, 0.4f); else if (V2) Lay(leg, p, a);
            }
            readonly Vector3[] lastReach = new Vector3[2];

            // ---------------- the face
            void MakeEyes()
            {
                goggles = new GameObject("CartoonEyes").transform; goggles.SetParent(head, false); var inv = Quaternion.Inverse(restG[id["Head"]]); goggles.localRotation = inv; Vector3 hp = restP[id["Head"]]; props.Add(goggles.gameObject);
                var white = Flat(null, new Color(0.97f, 0.96f, 0.92f), false); var ink = Flat(null, new Color(0.09f, 0.06f, 0.07f), false); var glint = Flat(null, Color.white, false); Vector3 size = man ? new Vector3(0.118f, 0.140f, 0.05f) : new Vector3(0.082f, 0.094f, 0.040f);
                for (int i = 0; i < 2; i++)
                {
                    int k = i == 0 ? -1 : 1; var e = new GameObject("Eye" + i).transform; e.SetParent(goggles, false); Vector3 at = (i == 0 ? eyeL : eyeR) - hp; at.x = k * (man ? 0.062f : 0.050f); at.z += man ? -0.012f : -0.010f; at.y += man ? 0.012f : 0.006f; e.localPosition = eyeRest[i] = at / head.lossyScale.x * root.lossyScale.x; e.localRotation = Quaternion.Euler(man ? 0f : -8f, k * (man ? 8f : 16f), 0f); eyes[i] = e;
                    rims[i] = Prim(PrimitiveType.Sphere, e, new Vector3(0f, 0f, -size.z * 0.14f), new Vector3(size.x * 1.16f, size.y * 1.14f, size.z * 0.96f), ink).transform; Prim(PrimitiveType.Sphere, e, Vector3.zero, size, white);
                    pupils[i] = new GameObject("Pupil").transform; pupils[i].SetParent(e, false); Prim(PrimitiveType.Sphere, pupils[i], new Vector3(0f, 0f, size.z * 0.40f), new Vector3(size.x, size.y, size.z * 0.42f), ink); glints[i * 2] = Prim(PrimitiveType.Sphere, pupils[i], new Vector3(-size.x * 0.17f, size.y * 0.20f, size.z * 0.60f), new Vector3(size.x * 0.30f, size.x * 0.30f, size.z * 0.16f), glint).transform; glints[i * 2 + 1] = Prim(PrimitiveType.Sphere, pupils[i], new Vector3(size.x * 0.16f, -size.y * 0.18f, size.z * 0.60f), new Vector3(size.x * 0.15f, size.x * 0.15f, size.z * 0.16f), glint).transform;
                }
            }
            float blinkAt = 1.4f;
            void Face(float dt)
            {
                if (V2) { Face2(dt); return; }
                float on = At("eyes"); bool show = on > 0.03f; goggles.gameObject.SetActive(show); if (time > blinkAt + 0.13f) blinkAt = time + 1.2f + 1.6f * Mathf.PerlinNoise(time, seed); float lid = time > blinkAt ? 1f - Mathf.Sin((time - blinkAt) / 0.13f * Mathf.PI) * 0.95f : 1f;
                if (show)
                {
                    float open = Mathf.Max(0.05f, At("open") * (life > 0f ? lid : 1f)), size = Mathf.Max(0.05f, on) * Mathf.Max(0.2f, At("size")), pup = Mathf.Clamp(At("pupil"), 0.12f, 0.95f), lx = Mathf.Clamp(At("lx") + 0.05f * N(1.3f, 9f), -1f, 1f), ly = Mathf.Clamp(At("ly"), -1f, 1f); float W = man ? 0.118f : 0.082f, H = man ? 0.140f : 0.094f, D = man ? 0.05f : 0.04f;
                    for (int i = 0; i < 2; i++) { eyes[i].localScale = new Vector3(size, size * open, size); float room = (1f - pup) * 0.47f, gx = lx * room, gy = ly * room; pupils[i].localPosition = new Vector3(gx * W, gy * H, -D * 0.22f * (gx * gx + gy * gy) * 4f); pupils[i].localRotation = Quaternion.Euler(-gy * 40f, gx * 40f, 0f); pupils[i].localScale = new Vector3(pup, pup, 1f); }
                    foreach (var n in new[] { "Blink.L", "Blink.R", "Lid.L", "Lid.R" }) b[id.TryGetValue(n, out int j) ? j : 0].localScale = j > 0 ? Vector3.one * 0.001f : b[0].localScale;
                }
                float up = At("brow") * (man ? 0.05f : 0.022f), ang = At("angry"); if (Mathf.Abs(up) > 0.0005f || Mathf.Abs(ang) > 0.1f) foreach (int k in new[] { -1, 1 }) { var br = k < 0 ? browL : browR; br.position += root.rotation * new Vector3(0f, up + (show && !man ? 0.030f * on : 0f), 0f) * root.lossyScale.x; br.rotation = Quaternion.AngleAxis(k * ang, head.rotation * Quaternion.Inverse(restG[id["Head"]]) * Vector3.forward) * br.rotation; }
                float m = At("mouth"); if (m > 0.03f) { var v = Vector3.one * (0.55f + 0.35f * m + At("wide")); v[mouthUp] = m; mouth.localScale = v; }
            }
        }

        // ------------------------------------------------------------------ voices: recorded first (Tools/Shorts/shorts_voice.py), acted afterwards
        static Dictionary<string, (float dur, float[] lips)> voices;
        static (float dur, float[] lips) Line(string id) { voices ??= File.ReadAllLines("Tools/Shorts/voice/lines.tsv").Select(l => l.Split('\t')).ToDictionary(w => w[0], w => (float.Parse(w[1], Inv), w[2].Split(',').Select(x => float.Parse(x, Inv)).ToArray())); return voices[id]; }
        static float D(string id) => Line(id).dur;
        /// <summary>Somebody we do not see (or do not look at).</summary>
        static void Off(string id, float t, float at) { if (At(t, at)) Mark(id, "voice"); }
        /// <summary>The line is spoken from this moment: lips and head follow the loudness of the recording.</summary>
        static void Say(Puppet p, string id, float t, float at)
        {
            Off(id, t, at); var v = Line(id); float a = t - at; if (a < -0.001f || a > v.dur + 0.1f) return; int i = Mathf.RoundToInt(a * Fps); float e = i < v.lips.Length && a <= v.dur ? v.lips[i] : 0f;
            p.Now("mouth", e < 0.12f ? 0f : Mathf.Lerp(0.18f, p.man ? 1.15f : 0.95f, e)); p.Go("talk", a <= v.dur ? e : 0f, 7f, 0.7f); if (p.man && At(t, at)) P.body.Face.Shout(v.dur, 0.5f);
        }

        // ------------------------------------------------------------------ ink on the picture: marks that hang in the air, drawn on three sheets like real cel animation
        class Mark2 { public Transform t; public Func<Vector3> at; public float size, born, life, spin, tilt; public Texture2D[] sheet; public Material m; public Vector3 drift; }
        static readonly List<Mark2> marks2 = new List<Mark2>(); static readonly Dictionary<string, Texture2D[]> sheets = new Dictionary<string, Texture2D[]>();
        static void Ink(string pic, Func<Vector3> at, float size = 0.2f, float life = 0.8f, Vector3 drift = default, float spin = 0f, float tilt = 0f)
        {
            if (!sheets.TryGetValue(pic, out var s)) sheets[pic] = s = Enumerable.Range(0, 3).Select(i => Pic("fx/" + pic + "_" + i + ".png")).ToArray();
            var m = Flat(s[0], Color.white, false); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; m.SetFloat("_Cull", 0f); m.SetFloat("_AlphaToMask", 1f); var g = Prim(PrimitiveType.Quad, null, at(), Vector3.one * 0.001f, m);
            marks2.Add(new Mark2 { t = g.transform, at = at, size = size, born = FilmT, life = life, sheet = s, m = m, drift = drift, spin = spin, tilt = tilt });
        }
        static float FilmT => frame / Fps;
        static void Burst(string pic, Vector3 at, int n, float size, float speed, float life = 0.6f) { for (int i = 0; i < n; i++) { float a = (i + UnityEngine.Random.value * 0.5f) * Mathf.PI * 2f / n; var d = (cam.transform.right * Mathf.Cos(a) + cam.transform.up * Mathf.Sin(a)) * speed; Ink(pic, () => at, size * UnityEngine.Random.Range(0.7f, 1.2f), life * UnityEngine.Random.Range(0.8f, 1.2f), d, UnityEngine.Random.Range(-160f, 160f)); } }
        static void StepInk()
        {
            for (int i = marks2.Count - 1; i >= 0; i--)
            {
                var k = marks2[i]; float a = FilmT - k.born; if (a >= k.life || k.t == null) { if (k.t != null) Object.DestroyImmediate(k.t.gameObject); marks2.RemoveAt(i); continue; }
                float inn = a < 0.2f ? 1f - Mathf.Exp(-a * 22f) * Mathf.Cos(a * 30f) : 1f, outt = Mathf.Clamp01((k.life - a) / 0.09f), dr = 1f - Mathf.Exp(-a * 5f); k.t.position = k.at() + k.drift * dr / 5f * 3f; k.t.localScale = Vector3.one * Mathf.Max(0.001f, k.size * inn * outt);
                int sheet = (int)(FilmT * 10f) % 3; k.m.SetTexture("_BaseMap", k.sheet[sheet]); k.t.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, k.tilt + k.spin * a + (sheet - 1) * 2.5f);
            }
        }

        // ------------------------------------------------------------------ a shutter: five exposures between two frames
        static Puppet pA, pB, pP; static readonly List<Transform> track = new List<Transform>(); static Vector3[] tp0, tp1, ts0, ts1; static Quaternion[] tr0, tr1; static float fov0; static bool shutter; static Material mean; static RenderTexture acc;
        static void Cast() { pA = new Puppet(A.transform, A.Face, "Assets/Art/Characters/CatGinger.fbx", false, 0.2f); pB = new Puppet(B.transform, B.Face, "Assets/Art/Characters/CatTuxedo.fbx", false, 0.7f); pP = new Puppet(P.transform, P.body.Face, "Assets/Art/Characters/Painter.fbx", true, 0.4f); }
        static void Track(bool cut)
        {
            var now = new List<Transform>(); now.AddRange(pA.Bones); now.AddRange(pB.Bones); now.AddRange(pP.Bones); foreach (var g in props) if (g != null && g.transform.parent == null) now.Add(g.transform); now.Add(cam.transform); bool same = !cut && now.Count == track.Count && tp1 != null; if (same) for (int i = 0; i < now.Count; i++) if (now[i] != track[i]) { same = false; break; } if (same && ((cam.transform.localPosition - tp1[now.Count - 1]).magnitude > 0.45f || Quaternion.Angle(cam.transform.localRotation, tr1[now.Count - 1]) > 25f)) same = false;
            tp0 = tp1; tr0 = tr1; ts0 = ts1; tp1 = now.Select(t => t.localPosition).ToArray(); tr1 = now.Select(t => t.localRotation).ToArray(); ts1 = now.Select(t => t.localScale).ToArray(); shutter = same; track.Clear(); track.AddRange(now);
        }
        /// <summary>k = 1: where things are now; less = on the way from the previous frame.</summary>
        static void Between(float k) { for (int i = 0; i < track.Count; i++) { var t = track[i]; if (t == null) continue; bool jump = (tp1[i] - tp0[i]).sqrMagnitude > 0.36f && t != cam.transform; if (k >= 1f || jump) { t.localPosition = tp1[i]; t.localRotation = tr1[i]; t.localScale = ts1[i]; } else { t.localPosition = Vector3.LerpUnclamped(tp0[i], tp1[i], k); t.localRotation = Quaternion.SlerpUnclamped(tr0[i], tr1[i], k); t.localScale = Vector3.LerpUnclamped(ts0[i], ts1[i], k); } } }
        static Material Mean() => mean ??= new Material(ShaderUtil.CreateShaderAsset("Shader \"Hidden/ShortsMean\"{Properties{_MainTex(\"\",2D)=\"\"{} _K(\"\",Float)=1} SubShader{Cull Off ZWrite Off ZTest Always Pass{Blend One One HLSLPROGRAM\n#pragma vertex v\n#pragma fragment f\n#include \"UnityCG.cginc\"\nsampler2D _MainTex;float _K;struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;};o v(appdata_img i){o r;r.p=UnityObjectToClipPos(i.vertex);r.u=i.texcoord;return r;}float4 f(o i):SV_Target{return float4(tex2D(_MainTex,i.u).rgb*_K,1);}ENDHLSL}}}"));
    }
}
