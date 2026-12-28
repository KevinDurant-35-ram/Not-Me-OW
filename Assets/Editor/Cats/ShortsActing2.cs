using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Second layer of the puppet, on for clips 20 and later (V2 = true in the scene). A new pose travels through the arm bone by bone, one side a little after the other;
    /// eyes lead the head, lids and brows work one by one, the mouth has shapes and not only loudness, gloves have gestures, cats have tails with an opinion.
    /// Why delays and not only looser springs: a loose hand is slow, a late hand is still quick. Plan: Docs/Shorts_Animation_Plan.md
    /// </summary>
    public static partial class ShortsStudio
    {
        static bool V2;

        /// <summary>Faces by name. Everything not named goes back to neutral. "x.L"/"x.R" are added to the common value; low = lower lid, st = moustache up.</summary>
        static readonly Dictionary<string, string> Faces = new Dictionary<string, string>
        {
            ["neutral"] = "open .92; pupil .55; size 1.05",
            ["proud"] = "open .62; low .16; pupil .52; size 1.05; brow .9; brow.L .5; st 16; tilt -5",
            ["lie"] = "open .95; open.L -.22; pupil .34; size 1.1; brow .7; brow.R .9; st 9; st.L 8; tilt 6",
            ["hope"] = "open 1; low .12; pupil .78; size 1.2; brow 1.5; angry -13; st 12; tilt 5",
            ["hurt"] = "open .74; low .20; pupil .72; size 1.12; brow .7; brow.L .7; angry -17; st -15; tilt 5",
            ["panic"] = "open 1.05; pupil .17; size 1.42; brow 1.7; st -6; st.R 12",
            ["manic"] = "open 1.05; open.R -.30; low.R .22; pupil .15; size 1.34; brow 1.0; brow.L 1.0; angry 7; st 14; tilt 7",
            ["bored"] = "open .42; pupil .5; size 1; brow -.1; st -9",
            ["suspect"] = "open .50; open.R .22; low .26; pupil .42; size 1.05; brow -.3; brow.R 1.2; angry 9; st -5; tilt -6",
            ["tender"] = "open .80; low .30; pupil .84; size 1.15; brow 1.1; angry -9; st 15; tilt 9",
            ["smug"] = "open .48; low .24; pupil .5; size 1.02; brow .4; brow.L .9; st 14; st.L 8; tilt -6",
            ["guilt"] = "open .70; pupil .5; size 1.05; brow 1.1; angry -15; ly -.6; st -12; tilt 4",
            ["empty"] = "open .86; pupil .22; size 1.08; brow .1; st -7",
            ["happy"] = "open 1; low .46; pupil .72; size 1.12; brow 1.2; st 15; tilt -4",
            ["angry"] = "open .76; low .14; pupil .3; size 1.12; brow -.6; angry 21; st -10",
        };
        static readonly string[] FaceKeys = { "open", "open.L", "open.R", "low", "low.L", "low.R", "pupil", "size", "brow", "brow.L", "brow.R", "angry", "st", "st.L", "st.R", "tilt", "ly" };

        partial class Puppet
        {
            // ---------------- a pose arrives late at the far end
            struct Late { public float at; public Vector3 v; public bool on; } Late[] lateF, lateP; float[] loose2; int[] wait; Vector3[] crook;
            /// <summary>The arm that moves first: 'L' or 'R'.</summary>
            public char lead = 'R'; public float quick = 1f;
            void Plan2()
            {
                if (wait != null) return; int n = b.Length; lateF = new Late[n]; lateP = new Late[n]; loose2 = new float[n]; wait = new int[n]; crook = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    string q = b[i].name; bool arm = q.StartsWith("UpArm") || q.StartsWith("LoArm") || q.StartsWith("Hand") || q.StartsWith("Fingers") || q.StartsWith("Thumb"); loose2[i] = loose[i];
                    if (man) { loose2[i] = q.StartsWith("LoArm") ? 0.95f : q.StartsWith("Hand") ? 0.90f : q.StartsWith("Fingers") || q.StartsWith("Thumb") ? 0.86f : q.StartsWith("Clavicle") ? 1.1f : loose[i]; wait[i] = q.StartsWith("LoArm") ? 1 : q.StartsWith("Hand") ? 2 : q.StartsWith("Fingers") || q.StartsWith("Thumb") ? 3 : q == "Head" ? 1 : 0; if (arm) crook[i] = new Vector3(Rnd(i + seed) - 0.5f, Rnd(i * 2.3f + seed) - 0.5f, Rnd(i * 3.1f + seed) - 0.5f) * 11f; }
                    else wait[i] = q.StartsWith("Ear") ? 1 : q.StartsWith("Tail") ? (q[4] - '0') / 3 : 0;
                }
            }
            void Want(bool whole, int i, Vector3 v)
            {
                Plan2(); if (whole && v != Vector3.zero) v += crook[i]; string q = b[i].name; bool side = man && (q.StartsWith("UpArm") || q.StartsWith("LoArm") || q.StartsWith("Hand") || q.StartsWith("Fingers") || q.StartsWith("Thumb")) && !q.EndsWith(lead.ToString()); int d = wait[i] + (side ? 3 : 0);
                var l = whole ? lateF : lateP; if (d == 0) { l[i].on = false; Give(whole, i, v); } else l[i] = new Late { at = time + d / 30f - 0.001f, v = v, on = true };
            }
            void Give(bool whole, int i, Vector3 v) { var to = whole ? full : plus; for (int k = 0; k < 3; k++) to[i * 3 + k].goal = v[k]; }
            void Flush() { Plan2(); for (int i = 0; i < b.Length; i++) { if (lateF[i].on) Give(true, i, lateF[i].v); if (lateP[i].on) Give(false, i, lateP[i].v); lateF[i].on = lateP[i].on = false; } }
            float Loose2(int i) { Plan2(); return loose2[i] * quick; }
            void Reset2() { Plan2(); Array.Clear(lateF, 0, lateF.Length); Array.Clear(lateP, 0, lateP.Length); headLook = lastLook = null; palmL = palmR = null; HandNow('L', ""); HandNow('R', ""); still = false; }

            // ---------------- eyes first, then the head
            Vector3? headLook, lastLook; float headAt, dartAt = 0.6f; Vector2 dart; /// <summary>No darting eyes: the pause before a joke.</summary>
            public bool still;
            void Before(float dt)
            {
                Plan2(); for (int i = 0; i < b.Length; i++) { if (lateF[i].on && time >= lateF[i].at) { lateF[i].on = false; Give(true, i, lateF[i].v); } if (lateP[i].on && time >= lateP[i].at) { lateP[i].on = false; Give(false, i, lateP[i].v); } }
                if (look != lastLook) { bool far = !look.HasValue || !lastLook.HasValue || Vector3.Angle(look.Value - head.position, lastLook.Value - head.position) > 12f; if (far) { headAt = time + 3f / 30f; if (look.HasValue && lastLook.HasValue && life > 0f) blinkAt = time; } lastLook = look; }
                if (time >= headAt) headLook = look;
                if (still || life <= 0f) dart = Vector2.zero; else if (time > dartAt) { dartAt = time + 0.4f + 0.8f * Rnd(time * 3f + seed); dart = Rnd(time * 5f) > 0.45f ? new Vector2(Rnd(time * 7f + seed) - 0.5f, (Rnd(time * 11f) - 0.5f) * 0.6f) * 0.55f : Vector2.zero; }
            }
            Vector2 EyeLead() { if (!look.HasValue) return Vector2.zero; var d = Quaternion.Inverse(root.rotation) * (look.Value - head.position); float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, p = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; return new Vector2(Mathf.Clamp((y - At("yaw")) / 38f, -1f, 1f), Mathf.Clamp((p + At("pitch")) / 34f, -1f, 1f)); }

            // ---------------- a body that is never a statue
            Vector3 Alive2(string n)
            {
                float br = Mathf.Sin(time * 3.3f + seed * 2f), t = At("talk"); if (!man) return Vector3.zero; float s = n.EndsWith(".L") ? 1f : -1f, k = n.EndsWith(lead.ToString()) ? 1f : 0.45f;
                if (n.StartsWith("Clavicle")) { float lift = Mathf.Clamp01((34f - s * full[id["UpArm" + n.Substring(8)] * 3 + 1].x) / 95f); return new Vector3(0f, -s * (2.4f * br + 7f * t * k + 17f * lift), 0f); }                       // a raised arm takes the shoulder with it
                float dip = At("dip"), sway = At("sway"); if (n == "Hips") return new Vector3(0f, 1.3f * Mathf.Sin(time * 1.15f + seed) + 4.5f * sway, 1.6f * N(0.3f, 21f) + 5f * sway); if (n == "Chest") return new Vector3(2f * dip, -5.5f * sway, 5f * sway);       // weight goes to one leg, the chest answers
                if (n.StartsWith("Thigh")) return new Vector3(-26f * Mathf.Max(0f, dip) - 7f * Mathf.Max(0f, -s * sway), 0f, 0f); if (n.StartsWith("Shin")) return new Vector3(48f * Mathf.Max(0f, dip) + 14f * Mathf.Max(0f, -s * sway), 0f, 0f); if (n.StartsWith("Foot")) return new Vector3(-22f * Mathf.Max(0f, dip) - 7f * Mathf.Max(0f, -s * sway), 0f, 0f);
                if (n == "Hat") { int hd = id["Head"] * 3; return new Vector3(Mathf.Clamp(-(full[hd].v + plus[hd].v + Vel("pitch")) * 0.035f - Vel("hop") * 5f, -16f, 16f), Mathf.Clamp(-Vel("tilt") * 0.05f, -10f, 10f), Mathf.Clamp(-Vel("yaw") * 0.03f, -14f, 14f)); }                         // the hat is only put on, not glued on
                if (n.StartsWith("UpArm")) return new Vector3(2f * N(0.4f, 11f + s), s * (2.5f * N(0.5f, 12f + s) - 9f * t * k), 0f);
                if (n.StartsWith("LoArm")) return new Vector3(0f, 3f * N(0.6f, 13f + s), -s * (3f * N(0.45f, 14f + s) + 15f * t * k));
                if (n.StartsWith("Hand")) { string sd = n.Substring(4); int lo = id["LoArm" + sd] * 3, up = id["UpArm" + sd] * 3; float dz = Mathf.Clamp(-(full[lo + 2].v + 0.6f * full[up + 2].v) * 0.045f, -34f, 34f), dy = Mathf.Clamp(-(full[lo + 1].v + 0.8f * full[up + 1].v) * 0.045f, -34f, 34f); return new Vector3(5f * N(0.7f, 15f + s), 6f * N(0.6f, 16f + s) + s * 12f * t * k + dy, 4f * N(0.5f, 17f + s) + dz); }       // the wrist drags behind the forearm
                if (n.StartsWith("Fingers")) return new Vector3(0f, s * (8f * N(0.8f, 18f + s) - 10f * t * k), 0f);
                return Vector3.zero;
            }
            /// <summary>Tail and ears: tUp raises the tail, tCurl bends the tip, tFlick lashes it; ear.L / ear.R in degrees.</summary>
            Vector3 Mood2(string n)
            {
                if (man) return Vector3.zero; if (n == "Ear.L") return new Vector3(At("ear.L"), 0f, 0f); if (n == "Ear.R") return new Vector3(At("ear.R"), 0f, 0f);
                if (!n.StartsWith("Tail")) return Vector3.zero; int i = n[4] - '0'; float tip = Mathf.Clamp01((i - 3) / 4f), fl = At("tFlick"); return new Vector3(i <= 2 ? At("tUp") * 0.5f : At("tCurl") * tip, fl * tip * 26f * Mathf.Sin(time * 13f - i * 0.5f) * Mathf.Max(0f, Mathf.Sin(time * 2.6f + seed)), 0f);
            }
            float Vel(string k) => s.TryGetValue(k, out var q) ? q.v : 0f; int swayTo = 1;
            /// <summary>A big change of pose goes through the knees and puts the weight on the other leg.</summary>
            void Weight(float speed) { if (!man || speed < 5.5f || life < 0.5f) return; swayTo = -swayTo; Kick("dip", Mathf.Min(16f, speed * 1.6f)); Go("dip", 0f, 3.6f, 0.42f); Go("sway", 0.55f * swayTo, 3f, 0.55f); }
            public Puppet Tail(string mood) { var v = mood == "hook" ? new Vector4(70f, -34f, 0f, 1f) : mood == "pipe" ? new Vector4(96f, 0f, 0f, 1.75f) : mood == "flick" ? new Vector4(8f, 0f, 1f, 1f) : new Vector4(0f, 0f, 0f, 1f); Go("tUp", v.x, 4f, 0.5f).Go("tCurl", v.y, 4f, 0.5f).Go("tFlick", v.z, 5f, 0.9f).Go("puff", v.w, 8f, 0.4f); return this; }

            // ---------------- gloves
            readonly Spr[] hs = new Spr[12]; readonly string[] shape = { "", "" }; readonly GameObject[] extra = new GameObject[4]; readonly float[] shrink = { 1f, 1f };
            /// <summary>open, fist, stop, relax, thumb, point, pinch; "" = as the pose says. Fingers and thumb are the bones of the glove, only the pointing and the pinching finger are props.</summary>
            public Puppet Hand(char side, string to) { shape[side == 'L' ? 0 : 1] = to; return this; }
            void HandNow(char side, string to) { Hand(side, to); int q = side == 'L' ? 0 : 6; for (int k = 0; k < 6; k++) hs[q + k] = default; }
            static (Vector3 f, Vector3 t) Glove(string s) => s switch { "open" => (V(0f, -8f, 0f), V(0f, -14f, -26f)), "stop" => (V(0f, -4f, 0f), V(0f, 0f, 18f)), "fist" => (V(0f, 96f, 0f), V(0f, 34f, 40f)), "thumb" => (V(0f, 100f, 0f), V(0f, -30f, -58f)), "point" => (V(0f, 100f, 0f), V(0f, 30f, 36f)), "pinch" => (V(0f, 62f, 0f), V(0f, 44f, 12f)), _ => (V(0f, 34f, 0f), V(0f, 6f, 4f)) };
            void Fingers2(string n, float dt, ref Vector3 e)
            {
                if (!man || !(n.StartsWith("Fingers") || n.StartsWith("Thumb"))) return; int s = n.EndsWith(".L") ? 0 : 1, q = s * 6 + (n[0] == 'T' ? 3 : 0); string to = shape[s]; if (to == "") { for (int k = 0; k < 3; k++) { hs[q + k].goal = e[k]; hs[q + k].Snap(); } Prop(s, ""); return; }
                var g = Glove(to); Vector3 v = n[0] == 'T' ? g.t : g.f; if (s == 1) v = new Vector3(v.x, -v.y, -v.z); for (int k = 0; k < 3; k++) { hs[q + k].goal = v[k]; e[k] = hs[q + k].Step(9f, 0.55f, 0f, dt); } if (n[0] == 'F') { float sc = to == "fist" || to == "thumb" || to == "point" ? 0.58f : to == "pinch" ? 0.80f : 1f; shrink[s] = Mathf.Lerp(shrink[s], sc, 0.5f); b[id[n]].localScale *= shrink[s]; Prop(s, to); }
            }
            /// <summary>One straight finger in the green of the glove.</summary>
            void Prop(int s, string to)
            {
                int hand = id["Hand" + (s == 0 ? ".L" : ".R")], fing = id["Fingers" + (s == 0 ? ".L" : ".R")]; bool need = to == "point"; if (!need) { if (extra[s] != null) extra[s].SetActive(false); return; }
                if (extra[s] == null)
                {
                    var g = new GameObject("GloveFinger"); props.Add(g); var m = Toon(GloveGreen); Vector3 ax = (restP[fing] - restP[hand]).normalized; float l = 0.150f; var rot = Quaternion.FromToRotation(Vector3.up, ax);
                    Prim(PrimitiveType.Capsule, g.transform, ax * l * 0.55f, new Vector3(0.062f, l * 0.62f, 0.062f), m, rot); Prim(PrimitiveType.Sphere, g.transform, ax * l * 1.05f, Vector3.one * 0.070f, m); extra[s] = g; g.transform.SetParent(b[hand], false); var inv = Quaternion.Inverse(restG[hand]); g.transform.localRotation = inv; g.transform.localPosition = inv * (restP[fing] + Vector3.forward * 0.030f - restP[hand]) / b[hand].lossyScale.x * root.lossyScale.x; g.transform.localScale = Vector3.one * (root.lossyScale.x / b[hand].lossyScale.x);
                }
                extra[s].SetActive(true); extra[s].transform.GetChild(0).localRotation = Quaternion.FromToRotation(Vector3.up, (restP[fing] - restP[hand]).normalized) * Quaternion.Euler(to == "pinch" ? 0f : 0f, 0f, 0f);
            }

            // ---------------- the palm lies on what it touches
            public (Vector3 fingers, Vector3 palm)? palmL, palmR;
            /// <summary>Directions as the character sees them (x = his right, y up, z ahead): where the fingers point, where the palm looks.</summary>
            void Lay(string leg, Transform hand, float a) { var p = leg == ".L" ? palmL : palmR; if (!p.HasValue) return; int h = id["Hand" + leg], f = id["Fingers" + leg]; Vector3 f0 = (restP[f] - restP[h]).normalized; var delta = Quaternion.LookRotation(p.Value.fingers, -p.Value.palm) * Quaternion.Inverse(Quaternion.LookRotation(f0, Vector3.up)); hand.rotation = Quaternion.Slerp(hand.rotation, root.rotation * delta * restG[h], Mathf.Clamp01(a)); }

            // ---------------- the face, one side at a time
            Transform[] lidU = new Transform[2], lidD = new Transform[2]; static Mesh shell;
            static Mesh Shell() { if (shell != null) return shell; const int N = 24, M = 10; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N, h = j * Mathf.PI * 0.5f / M; v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Sin(a) * Mathf.Cos(h)) * 0.5f); if (i < N && j < M) { int k = j * (N + 1) + i; t.AddRange(new[] { k, k + N + 1, k + 1, k + 1, k + N + 1, k + N + 2 }); } } shell = new Mesh { vertices = v.ToArray(), normals = v.Select(x => x.normalized).ToArray(), triangles = t.ToArray() }; shell.RecalculateBounds(); return shell; }
            public Color skin = new Color(1.10f, 0.84f, 0.66f);
            void Lids() { if (lidU[0] != null) return; var m = Toon(skin); Vector3 size = man ? new Vector3(0.118f, 0.140f, 0.05f) : new Vector3(0.082f, 0.094f, 0.040f); for (int i = 0; i < 2; i++) { var h = new GameObject("Lids").transform; h.SetParent(eyes[i], false); h.localScale = new Vector3(size.x * 1.15f, size.y * 1.13f, size.z * 1.62f); lidU[i] = Form(Shell(), h, Vector3.zero, Vector3.one, m).transform; lidD[i] = Form(Shell(), h, Vector3.zero, Vector3.one, m).transform; } }
            /// <summary>A whole expression by its name.</summary>
            public Puppet Feel(string face, float speed = 6f, float damp = 0.5f, bool now = false)
            {
                var want = Faces[face].Split(';').Select(x => x.Trim().Split(' ')).ToDictionary(x => x[0], x => float.Parse(x[1], Inv)); float half = man ? 1f : 0.8f; Go("eyes", 1f, 7f, 0.5f); if (now) Now("eyes", 1f);
                foreach (var k in FaceKeys) { want.TryGetValue(k, out float v); if (!man && (k == "brow" || k == "tilt")) v *= half; if (now) Now(k, v); else Go(k, v, speed * (k.EndsWith(".R") ? 0.8f : 1f), damp); } return this;
            }
            void Face2(float dt)
            {
                Lids(); float on = At("eyes"); bool show = on > 0.03f; goggles.gameObject.SetActive(show); if (time > blinkAt + 0.17f) blinkAt = time + 1.3f + 1.8f * Mathf.PerlinNoise(time, seed); float bl = time > blinkAt && !still && life > 0f ? Mathf.Sin(Mathf.Clamp01((time - blinkAt) / 0.17f) * Mathf.PI) : 0f;
                if (show)
                {
                    var lead2 = EyeLead(); float size = Mathf.Max(0.05f, on) * Mathf.Max(0.2f, At("size")), pup = Mathf.Clamp(At("pupil"), 0.12f, 0.95f), lx = Mathf.Clamp(At("lx") + lead2.x + dart.x, -1f, 1f), ly = Mathf.Clamp(At("ly") + lead2.y + dart.y, -1f, 1f), W = man ? 0.118f : 0.082f, H = man ? 0.140f : 0.094f, D = man ? 0.05f : 0.04f;
                    for (int i = 0; i < 2; i++)
                    {
                        string sd = eyeRest[i].x < 0f ? ".L" : ".R"; float open = Mathf.Clamp(At("open") + At("open" + sd), 0.02f, 1.12f), low = Mathf.Clamp01(At("low") + At("low" + sd)), up = Mathf.Clamp01(1f - open), wide = Mathf.Max(1f, open); up = Mathf.Lerp(up * (1f - low * 0.3f), 1f - low, bl);
                        if (up + low > 1f) up = 1f - low; eyes[i].localScale = new Vector3(size, size * wide, size); float room = (1f - pup) * 0.47f, gx = lx * room, gy = ly * room; pupils[i].localPosition = new Vector3(gx * W, gy * H, -D * 0.22f * (gx * gx + gy * gy) * 4f); pupils[i].localRotation = Quaternion.Euler(-gy * 40f, gx * 40f, 0f); pupils[i].localScale = new Vector3(pup, pup, 1f);
                        float k = i == 0 ? -1f : 1f, tl = k * At("angry") * 0.55f; lidU[i].localRotation = Quaternion.Euler(0f, 0f, tl) * Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(1f - 2f * up, -1f, 1f)) * Mathf.Rad2Deg, 0f, 0f); lidD[i].localRotation = Quaternion.Euler(0f, 0f, -tl * 0.4f) * Quaternion.Euler(Mathf.Asin(Mathf.Clamp(1f - 2f * low, -1f, 1f)) * Mathf.Rad2Deg, 0f, 0f) * Quaternion.Euler(180f, 0f, 0f); lidU[i].gameObject.SetActive(up > 0.03f); lidD[i].gameObject.SetActive(low > 0.03f);
                    }
                    foreach (var n in new[] { "Blink.L", "Blink.R", "Lid.L", "Lid.R" }) b[id.TryGetValue(n, out int j) ? j : 0].localScale = j > 0 ? Vector3.one * 0.001f : b[0].localScale;
                }
                Vector3 fwd = head.rotation * Quaternion.Inverse(restG[id["Head"]]) * Vector3.forward; foreach (int k in new[] { -1, 1 })
                {
                    string sd = k < 0 ? ".L" : ".R"; var br = k < 0 ? browL : browR; float up = (At("brow") + At("brow" + sd)) * (man ? 0.05f : 0.022f), ang = At("angry"); br.position += root.rotation * new Vector3(0f, up + (show && !man ? 0.030f * on : 0f), 0f) * root.lossyScale.x; br.rotation = Quaternion.AngleAxis(k * ang, fwd) * br.rotation;
                    if (man && id.TryGetValue("Stache" + sd, out int m)) { float st = 0.7f * (At("st") + At("st" + sd)) + 4f * At("talk") + 1.5f * Mathf.Sin(time * 3.3f) + Mathf.Clamp(-(full[id["Head"] * 3].v + Vel("pitch")) * 0.03f, -12f, 12f); b[m].rotation = Quaternion.AngleAxis(k * st, fwd) * b[m].rotation; float pf = 1f + 0.25f * At("stpuff"); b[m].localScale *= pf; }
                }
                float mo = At("mouth"); if (mo > 0.03f) { var v = Vector3.one * Mathf.Max(0.18f, 0.55f + 0.35f * mo + At("wide")); v[mouthUp] = mo; mouth.localScale = v; }
            }
        }
        static readonly Color GloveGreen = new Color(0.27f, 0.66f, 0.50f);

        // ------------------------------------------------------------------ a mouth that says letters: Tools/Shorts/visemes.py writes height and width for every frame
        static Dictionary<string, Vector2[]> shapes; static Vector2[] Shapes(string id) { shapes ??= File.ReadAllLines("Tools/Shorts/voice/visemes.tsv").Select(l => l.Split('\t')).ToDictionary(w => w[0], w => w[1].Split(' ').Select(x => { var q = x.Split(','); return new Vector2(float.Parse(q[0], Inv), float.Parse(q[1], Inv)); }).ToArray()); return shapes.TryGetValue(id, out var s) ? s : null; }
        /// <summary>Lips one frame ahead of the sound, shaped by the letters; loudness drives the head and the hands.</summary>
        static void Speak(Puppet p, string id, float t, float at)
        {
            if (!V2) { Say(p, id, t, at); return; }
            Off(id, t, at); var v = Line(id); var s = Shapes(id); float a = t - at; if (a < -0.04f || a > v.dur + 0.1f) return; int i = Mathf.RoundToInt(a * Fps) + 1; float e = i - 1 >= 0 && i - 1 < v.lips.Length ? v.lips[i - 1] : 0f; var m = s != null && i >= 0 && i < s.Length ? s[i] : Vector2.zero;
            p.Now("mouth", m.x * (p.man ? 1.75f : 1.15f)); p.Now("wide", m.y); p.Go("talk", a >= 0f && a <= v.dur ? e : 0f, 7f, 0.7f); if (p.man && At(t, at)) P.body.Face.Shout(v.dur, 0.35f);
        }
        static void Cast2() { V2 = true; pA.skin = new Color(1.05f, 0.56f, 0.15f); pB.skin = new Color(0.36f, 0.14f, 0.20f); pA.quick = 1.2f; pB.quick = 0.72f; }

        // ================================================================== hd: every glove and every face, half a second each
        static IEnumerator HandBook()
        {
            Cast2(); Tint(B, 1.45f); Fill(1.1f); Set s = Living; Lit(s); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); PutMan(s, 0f, -0.4f); pP.Cut("@m_stand; UpArm.L 0 4 -34; UpArm.R 0 -4 34; LoArm.L 0 -24 -70; LoArm.R 0 24 70"); Put(A, s, 0.42f, 0.35f, 0f, 0.42f); Put(B, s, -0.42f, 0.35f, 0f, 0.42f); Both(p => p.Cut("sit")); yield return Settle(20); var g = new[] { "open", "stop", "fist", "thumb", "point", "pinch", "relax" }; int n = 0;
            foreach (var f in Faces.Keys) { string h = g[n % g.Length]; log.AppendLine((n * 0.4f).ToString("0.0", Inv) + " " + f + " / " + h); n++; yield return Shot("f" + n, 0.4f, t => { if (At(t, 0f)) { foreach (var p in new[] { pA, pB, pP }) { p.Feel(f, 9f, 0.7f); p.look = cam.transform.position; p.still = true; } pP.Hand('L', h).Hand('R', h); } }, t => { View(s, 0f, 1.16f, 1.72f, 0f, 1.10f, -0.4f, 52f); Focus(0f); }); }
        }

        // ================================================================== pr0 / pr1: the same eight seconds, old and new acting
        static IEnumerator Probe(bool v2)
        {
            if (v2) Cast2(); Tint(B, 1.45f); Fill(1.1f); Set s = Living; Lit(s); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); PutMan(s, 0f, -0.55f); foreach (int q in new[] { -1, 1 }) { var c = Group("Crate", s.W(0.45f * q, 0f, 0.26f), s.yaw); Prim(PrimitiveType.Cube, c.transform, V(0f, 0.12f, 0f), V(0.42f, 0.24f, 0.40f), Toon(new Color(0.58f, 0.39f, 0.25f))); }
            Put(A, s, 0.45f, 0.26f, -8f, 0.25f); Put(B, s, -0.45f, 0.26f, 8f, 0.25f); Both(p => p.Cut("sit")); pP.Cut("m_stand"); if (v2) { pP.Feel("proud", 6f, 0.5f, true); pA.Feel("neutral", 6f, 0.5f, true); pB.Feel("bored", 6f, 0.5f, true); } else { pP.Big(0.55f, 1.05f); Both(p => p.Big(0.6f)); } yield return Settle(20);
            float per = Round(0.35f + Words("n7_p2")[1]), rip = 3.0f, wall = 3.85f, pt = 5.35f; const string Show = "S -4; C -4; HD 4; UpArm.L 0 46 14; LoArm.L 0 0 -70; UpArm.R 0 -8 44; LoArm.R 0 30 52; Fingers.L 0 40 0", Offer = "S -6; C -6; HD 6; UpArm.L 0 40 10; LoArm.L 0 0 -60; UpArm.R 0 -2 30; LoArm.R 0 10 24; Fingers.L 0 40 0", Slump = "S 7; C 6; N 2; HD -5; UpArm.L 0 66 -4; UpArm.R 0 -66 4; LoArm.L 0 0 -10; LoArm.R 0 0 10; Fingers.L 0 24 0; Fingers.R 0 -24 0";
            yield return Shot("probe", 8f, t =>
            {
                Speak(pP, "n7_p2", t, 0.35f); Speak(pP, "n8_p4", t, wall); if (At(t, 0f)) { pP.look = cam.transform.position; pA.look = pP.head.position; pB.look = cam.transform.position; pP.Hand('L', "fist").Hand('R', "relax"); }
                if (At(t, 0.30f)) { pP.To(Show, 5f, 0.5f); pP.Hand('R', "open"); }                                       // look at that wall
                if (At(t, Round(per - 0.12f))) { pP.Hand('R', "pinch"); if (v2) pP.Feel("tender"); pP.Go("tilt", 8f, 3f, 0.5f); } if (t > per - 0.12f && t < per + 0.42f) { pP.reachR = pP.root.position + pP.root.rotation * V(0.15f, 1.10f, 0.40f); pP.palmR = (V(-0.5f, 0.8f, 0.1f), V(0f, 0f, -1f)); } if (At(t, Round(per + 0.42f))) { pP.reachR = null; pP.palmR = null; pP.To(Offer, 7f, 0.42f); pP.Hand('R', "open"); if (v2) pP.Feel("happy"); pP.Kick("squash", 2f); }
                if (At(t, 1.2f)) { if (v2) { pA.Feel("smug"); pA.Tail("hook"); } pA.look = s.W(0.6f, 1.6f, -2f); }
                if (At(t, rip)) { Tear("Living_W", s.W(0.75f, 1.9f, -2.4f), 0.22f); Mark("peel1"); if (v2) { pP.Feel("empty", 9f, 0.8f); pP.still = true; pA.Go("ear.R", -34f); pB.Go("ear.L", -30f); pA.Feel("lie"); } pP.To("m_stand", 6f, 0.6f); pP.Hand('L', "relax").Hand('R', "relax"); } if (At(t, Round(rip + 0.20f))) { pP.still = false; pP.look = s.W(1.5f, 1.7f, -1.0f); pA.look = cam.transform.position; }
                if (At(t, Round(wall - 0.10f))) { pP.look = cam.transform.position; pP.To("S -4; C -2; N 2; HD 10; UpArm.L 0 -30 -30; UpArm.R 0 30 30; LoArm.L 0 -60 -70; LoArm.R 0 60 70", 9f, 0.42f); pP.Hand('L', "open").Hand('R', "open"); if (v2) pP.Feel("panic", 9f, 0.4f); else pP.Big(0.18f, 1.45f); pP.Kick("hop", 1.3f); pA.Kick("hop", 0.6f); if (v2) { pA.Tail("pipe"); pB.Tail("flick"); } }
                if (t > wall - 0.02f && t < pt - 0.12f) { float q = 0.012f * Mathf.Sin(t * 34f); pP.reachL = pP.head.position + pP.root.rotation * V(-0.34f, 0.33f + q, 0.02f); pP.reachR = pP.head.position + pP.root.rotation * V(0.34f, 0.33f - q, 0.02f); pP.palmL = (V(0.25f, 0.95f, 0f), V(1f, 0f, 0f)); pP.palmR = (V(-0.25f, 0.95f, 0f), V(-1f, 0f, 0f)); } if (At(t, Round(wall + 0.12f))) { pP.Hand('L', "fist").Hand('R', "fist"); pP.Add("Hat 6 0 0"); }
                if (At(t, Round(pt - 0.12f))) { pP.reachL = null; pP.reachR = null; pP.palmL = pP.palmR = null; pP.Add(""); pP.To("S 10; C 6 0 -8; HD -4; UpArm.R 0 -40 20; LoArm.R 0 0 96; UpArm.L 0 4 -40; LoArm.L 0 -4 -6", 8f, 0.45f); pP.Hand('R', "fist").Hand('L', "point"); pP.lead = 'L'; pP.look = A.Mid; if (v2) pP.Feel("angry", 8f, 0.45f); else pP.Go("angry", 20f); pA.look = pP.head.position; }
                if (At(t, 5.75f)) { pA.To("heart", 7f, 0.42f); if (v2) { pA.Feel("hope"); pA.Tail("calm"); pA.Go("ear.R", 0f); } } if (Tick(t, 6.2f, 8f, 0.24f, out int l)) pA.To(l % 2 == 0 ? "lick" : "lick2", 6f, 0.7f); if (At(t, 6.2f) && v2) { pA.Feel("smug"); pA.look = cam.transform.position; }
                if (At(t, 5.6f)) { if (v2) pB.Go("open", 0.04f, 1.8f, 1f); else pB.Go("open", 0.05f, 1.8f, 1f); } if (At(t, 6.25f)) pB.Go("open", 0.45f, 1.8f, 1f);
                if (At(t, 6.45f)) { pP.look = cam.transform.position; pP.To(Slump, 3.2f, 0.62f); pP.Hand('L', "relax").Hand('R', "relax"); if (v2) { pP.Feel("hurt", 3f, 0.7f); pP.Go("stpuff", 1f, 6f, 0.5f); } else pP.Go("angry", 0f).Go("brow", 0.6f); Mark("sigh"); } if (At(t, 6.95f) && v2) pP.Go("stpuff", 0f, 3f, 0.8f);
            }, t => { View(s, 0f, 1.06f, 2.32f, 0f, 0.96f, -0.4f, 56f); Focus(0f); NoSheets(s, -0.3f); });
        }
    }
}
