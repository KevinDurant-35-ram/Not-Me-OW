using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Three clips told by a narrator while the characters answer back: n1 a nature documentary, n2 "this is Gary", n3 a ranking of excuses.
    /// Lines: Tools/Shorts/shorts_takes.py. Graphics on top: Tools/Shorts/shorts_stories.py, it reads where the heads are from {job}_track.tsv.
    /// </summary>
    public static partial class ShortsStudio
    {
        // ------------------------------------------------------------------ what the graphics need from the film
        static readonly StringBuilder heads = new StringBuilder(); static string cut; static Puppet cutWho; static GameObject cutToo;
        static void Heads()
        {
            heads.Append(Now.ToString("0.000", Inv)); foreach (var p in new[] { pA, pB, pP })
            {
                var l = cam.transform.InverseTransformPoint(p.head.position); float k = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad); if (l.z < 0.1f) { heads.Append("\t-1\t-1\t0"); continue; }
                heads.Append("\t" + ((0.5f + l.x / (2f * l.z * k * 9f / 16f)) * 1080f).ToString("0", Inv) + "\t" + ((0.5f - l.y / (2f * l.z * k)) * 1920f).ToString("0", Inv) + "\t" + (1920f / (2f * l.z * k)).ToString("0", Inv));
            }
            heads.Append('\n');
        }
        /// <summary>The last frame of a shot stands still; the silhouette of one actor goes to a file, so that the edit can cut him out.</summary>
        static void Cutout()
        {
            var rs = cutWho.root.GetComponentsInChildren<Renderer>().Concat(cutToo != null ? cutToo.GetComponentsInChildren<Renderer>() : new Renderer[0]).Where(r => r.enabled).Select(r => r.gameObject).Distinct().ToArray(); var was = rs.Select(g => g.layer).ToArray(); foreach (var g in rs) g.layer = 31; int mask = cam.cullingMask; var flags = cam.clearFlags; var bg = cam.backgroundColor; var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor;
            var r2 = new RenderTexture(W0, H0, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var t = new Texture2D(W0, H0, TextureFormat.RGB24, false); var px = new Color32[2][];
            for (int i = 0; i < 2; i++) { cam.backgroundColor = i == 0 ? Color.black : Color.white; cam.targetTexture = r2; cam.Render(); var old = RenderTexture.active; RenderTexture.active = r2; t.ReadPixels(new Rect(0, 0, W0, H0), 0, 0); RenderTexture.active = old; px[i] = t.GetPixels32(); }
            var o = new Color32[px[0].Length]; for (int i = 0; i < o.Length; i++) { int q = 255 - Mathf.Clamp(px[1][i].g - px[0][i].g, 0, 255); o[i] = new Color32((byte)q, (byte)q, (byte)q, 255); } t.SetPixels32(o); t.Apply(); File.WriteAllBytes(Out + job + "_mask_" + cut + ".png", t.EncodeToPNG());
            cam.targetTexture = null; r2.Release(); Object.DestroyImmediate(t); for (int i = 0; i < rs.Length; i++) rs[i].layer = was[i]; cam.cullingMask = mask; cam.clearFlags = flags; cam.backgroundColor = bg; d.renderPostProcessing = true;
        }
        /// <summary>The next shot ends in a freeze frame with this actor cut out.</summary>
        static void CutNext(string name, Puppet who, GameObject too = null) { cut = name; cutWho = who; cutToo = too; }
        static IEnumerator Freeze(float seconds) { Mark(cut, "freeze"); int n = Mathf.RoundToInt(seconds * Fps); for (int i = 0; i < n; i++) { if (buf != null && frame % every == 0) pipe.Write(buf, 0, buf.Length); Heads(); frame++; } Mark(cut, "thaw"); cut = null; yield break; }

        // ------------------------------------------------------------------ small things all three use
        static void Clean() { pA.Reset(); pB.Reset(); pP.Reset(); }
        /// <summary>A roller in the mouth of the ginger cat.</summary>
        static GameObject Loot() { var roll = Object.Instantiate(P.body.rollerPrefab); foreach (var c in roll.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); props.Add(roll); return roll; }
        static void InMouth(GameObject roll, float t) { var m = SfUtil.FindDeep(A.transform, "LootSocket"); roll.transform.SetPositionAndRotation(m.position, Quaternion.AngleAxis(5f * Mathf.Sin(t * 7f), A.transform.forward) * A.transform.rotation * Quaternion.Euler(0f, 90f, 90f)); }
        static void Shred(float t, string zone, Vector3 a, Vector3 b, float share, float per = 0.17f) { if (Mathf.Repeat(t, per) < 1f / Fps) { float n = t * 7.3f; Tear(zone, V(Mathf.Lerp(a.x, b.x, Mathf.PerlinNoise(n, 1f)), Mathf.Lerp(a.y, b.y, Mathf.PerlinNoise(2f, n)), Mathf.Lerp(a.z, b.z, Mathf.Repeat(n * 0.61f, 1f))), share); } }
        /// <summary>Stars that circle around a head.</summary>
        static void Dizzy(float t, float from, float to, float up = 0.5f, float r = 0.45f) { if (Tick(t, from, to, 0.3f, out int o)) { float a = o * 2.1f; Ink("star", () => P.HeadPoint + V(r * Mathf.Cos(FilmT * 5f + a), up, r * Mathf.Sin(FilmT * 5f + a)), 0.2f, 1.1f, default, 120f); } }
        /// <summary>He runs down the hall behind them, arms everywhere.</summary>
        static void Flail(float t, float from, float to) { if (Tick(t, from, to, 0.16f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -90 -20; UpArm.R 0 90 20; LoArm.L 0 -30 0; LoArm.R 0 30 0; HD 0 6 0" : "UpArm.L 0 -70 20; UpArm.R 0 70 -20; LoArm.L 0 30 0; LoArm.R 0 -30 0; HD 0 -6 0", 5f, 0.5f); }
        static readonly Vector3 LW0 = new Vector3(-9.9f, 0.5f, 1.2f), LW1 = new Vector3(-9.9f, 2.0f, 3.3f);

        // ================================================================== n1. A nature documentary about two cats
        static IEnumerator Nature()
        {
            const float Y = 3.06f, Beat = 60f / 130f; Tint(B, 1.4f); Fill(1.4f); ManAway(); Away(B); HouseLamps.Focus = V(-7.6f, 0.4f, 2.2f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f);
            var wood = Toon(new Color(0.62f, 0.42f, 0.27f)); var cream = Toon(new Color(0.93f, 0.88f, 0.76f)); var table = new[] { Prim(PrimitiveType.Cylinder, null, V(-7.62f, 0.33f, 2.15f), V(0.16f, 0.33f, 0.16f), wood), Prim(PrimitiveType.Cylinder, null, V(-7.62f, 0.67f, 2.15f), V(1.0f, 0.025f, 1.0f), cream) };
            Pose(A, -7.62f, 2.24f, 62f, "Idle", Mood.Calm, 0.70f); pA.Cut("sit"); yield return Settle(20);

            // "The domestic cat. A gentle, graceful creature."
            float g1 = 0.10f + D("n1_r1") + 0.16f, fallAt = Round(g1 + Words("n1_r2")[3] + 0.10f);
            yield return Shot("cat", g1 - 0.04f, t => { Off("n1_r1", t, 0.10f); pA.look = V(-5f, 1.6f, 3.6f); if (At(t, 0.35f)) pA.Go("tilt", 7f, 1.6f, 0.7f); if (At(t, 0.7f)) pA.To("tall", 1.6f, 0.8f); }, t => { Eye(V(-6.18f - 0.10f * t, 1.02f, 2.78f - 0.06f * t), V(-7.62f, 1.08f, 2.24f), 33f); Focus(1.5f, 3f); });
            float z0 = 2.24f, off = g1;
            yield return Shot("graceful", fallAt - g1 + 1.02f, t =>
            {
                float T = t + off; Off("n1_r2", T, Round(g1)); if (Tick(t, 0f, fallAt - off - 0.25f, 0.24f, out int i)) { pA.look = null; pA.To(i % 2 == 0 ? "lick" : "lick2", 6f, 0.7f); pA.Go("tilt", 0f); }
                float tip = T - fallAt; if (At(T, Round(fallAt - 0.34f))) { pA.look = null; pA.To("sit", 6f, 0.5f); pA.Big(0.2f, 1.2f); Mark("wobble"); } if (tip > -0.2f && tip < 0.55f) { float k = S(-0.2f, 0.42f, tip), q = Mathf.Max(0f, tip - 0.24f); pA.life = 0f; A.transform.position = V(-7.62f, 0.70f - 5.2f * q * q, z0 + 0.46f * k); A.transform.rotation = Quaternion.AngleAxis(96f * k * k, Vector3.right) * Quaternion.Euler(0f, 62f, 0f); }
                if (At(t, Round(fallAt - off + 0.58f))) { Mark("flop"); var w = V(-7.5f, 0.1f, 2.85f); Burst("puff", w, 6, 0.24f, 1.5f, 0.5f); Burst("star", w + V(0f, 0.2f, 0f), 4, 0.14f, 1.4f, 0.5f); A.transform.position = V(-7.62f, -3f, 2f); }
            }, t => { Eye(V(-5.65f, 1.14f, 2.30f), V(-7.62f, 1.10f, 2.36f), 47f); if (t + off > fallAt + 0.57f && t + off < fallAt + 0.8f) Shake(2.4f); Focus(1.9f, 5f); });
            foreach (var g in table) g.SetActive(false); Clean(); pA.ground = true;

            // "It respects its environment."
            Free(A, -9.60f, 1.70f, -90f); Free(B, -9.60f, 2.62f, -90f); yield return Settle(10); pa.Next.pawHeld = pb.Next.pawHeld = true; yield return Settle(4); float rAt = 0.05f + Words("n1_r3")[1];
            yield return Shot("respects", 0.05f + D("n1_r3") + 0.14f, t => { Off("n1_r3", t, 0.05f); Shred(t, "Living_W", LW0, LW1, 0.055f, 0.13f); if (Tick(t, 0f, 9f, 0.18f, out int i)) { pA.Add(i % 2 == 0 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); pB.Add(i % 2 == 1 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); var at = V(-9.5f, 0.6f + 0.7f * Mathf.PerlinNoise(i * 2.3f, 1f), i % 2 == 0 ? 1.7f : 2.6f); if (i % 2 == 0) Ink("puff", () => at, 0.24f, 0.3f); } }, t => { Eye(V(-7.35f + 0.1f * t, 0.74f, 2.16f), V(-9.8f, 0.98f, 2.16f), 58f); if (t > rAt) Shake(1.1f); Focus(0f); });
            pa.Next.pawHeld = pb.Next.pawHeld = false; Fresh(); Away(A); Away(B); Clean();

            // "And here, the male."
            HouseLamps.Focus = V(-3.2f, 3.2f, 2.8f); Fill(1.1f); Man(-2.15f, 3.42f, 78f, "RollWall", Mood.Happy, Tool.Roller, 3.05f); yield return Settle(60); var w4 = Words("n1_r4"); float male = 0.06f + w4[4] - 0.05f, three = 0.06f + w4[11];
            yield return Shot("male", male, t => { Off("n1_r4", t, 0.06f); }, t => { Eye(V(-5.05f + 0.10f * t, 3.62f, 2.52f), V(-1.9f, 4.16f, 3.10f), 55f - 2f * t); Focus(2.9f, 9f); });
            HouseLamps.Focus = V(-7.8f, 0.5f, 2.2f); Fill(1.4f); Man(-8.6f, 2.2f, 90f, "Idle", Mood.Happy, Tool.Roller); pP.Cut("m_hips"); pP.Big(0.6f, 1.05f); yield return Settle(14);
            yield return Shot("months", 0.06f + D("n1_r4") + 0.12f - male, t => { if (Tick(t, 0f, 9f, 0.42f, out int i)) { float sd = i % 2 == 0 ? 1f : -1f; pP.Add(i % 2 == 0 ? "H 0 7 5; HD 0 -9 0; S 0 -4 0" : "H 0 -7 -5; HD 0 9 0; S 0 4 0", 3f, 0.45f); Ink("spark", () => pP.head.position + V(0.3f, 0.25f, 0.5f * sd), 0.2f, 0.7f, default, 90f); Ink("note", () => pP.head.position + V(0.25f, 0.1f, -0.42f * sd), 0.15f, 0.8f, V(0f, 0.5f, -0.3f * sd), 0f, sd * 15f); } if (At(t, 0.1f)) pP.Go("brow", 1f); if (At(t + male, Round(three))) { Mark("three"); pP.Kick("squash", 3.5f); } }, t => { Eye(V(-6.05f - 0.06f * t, 1.16f, 2.2f), V(-8.6f, 1.42f, 2.2f), 47f); Focus(2.4f, 6f); });
            Clean(); Fill(1.1f); HouseLamps.Focus = V(-3.2f, 3.2f, 2.8f); Man(-2.15f, 3.42f, 78f, "RollWall", Mood.Happy, Tool.Roller, 3.05f); yield return Settle(30);

            // "He does not know he is being watched."
            Pose(A, -3.78f, 2.52f, 86f, "Idle", Mood.Smug, Y); Pose(B, -3.78f, 2.96f, 92f, "Idle", Mood.Smug, Y); pA.Cut("tall"); pB.Cut("tall"); pP.Add(""); var w5 = Words("n1_r5"); float up1 = 0.06f + w5[4], up2 = 0.06f + w5[6]; yield return Settle(4);
            yield return Shot("watched", 0.06f + D("n1_r5") + 0.18f, t =>
            {
                Off("n1_r5", t, 0.06f); if (Tick(t, 0f, 9f, 0.42f, out int i)) pP.Add(i % 2 == 0 ? "H 0 7 5; HD 0 -9 0" : "H 0 -7 -5; HD 0 9 0", 3f, 0.45f); if (At(t, Round(up1)) || At(t, Round(up2))) Mark("pop1"); float a = Mathf.Clamp01((t - up1) / 0.16f), b = Mathf.Clamp01((t - up2) / 0.16f);
                A.transform.position = V(-3.78f, Y - 0.62f * (1f - Out3(0f, 1f, a)), 2.52f); B.transform.position = V(-3.78f, Y - 0.62f * (1f - Out3(0f, 1f, b)), 2.96f); pA.ground = pB.ground = true; if (At(t, Round(up1 + 0.1f))) pA.Kick("squash", 3f); if (At(t, Round(up2 + 0.1f))) { pB.Kick("squash", 3f); } if (At(t, Round(up2 + 0.28f))) { pA.look = pB.head.position; pB.look = pA.head.position; }
            }, t => { float k = S(up1 - 0.1f, up1 + 0.4f, t); Eye(V(-5.05f, 3.62f, 2.78f), V(-2.4f, Mathf.Lerp(3.86f, 3.70f, k), 2.80f), 58f); Focus(Mathf.Lerp(2.6f, 1.3f, k), 6f); });

            // they heard that
            ManAway(); pA.look = pB.look = null; pA.Cut("sit"); pB.Cut("tall"); A.transform.position = V(-3.78f, Y, 2.50f); B.transform.position = V(-3.78f, Y, 2.98f); Fill(1.7f); yield return Settle(6); float a1 = 0.10f, r6 = a1 + D("n1_a1") + 0.10f, a2 = r6 + D("n1_r6") + 0.42f, hearEnd = a2 + D("n1_a2") + 0.16f; Vector3 lens = V(-2.12f, 3.50f, 2.74f);
            yield return Shot("heard", hearEnd, t =>
            {
                Say(pA, "n1_a1", t, a1); Off("n1_r6", t, r6); Say(pA, "n1_a2", t, a2);
                if (At(t, 0f)) { pA.look = V(-2f, 4.2f, 3.3f); pB.look = V(-2f, 4.2f, 3.3f); } if (At(t, 0.12f)) { pA.Big(0.5f); pA.Go("lx", 0.9f, 10f, 0.9f); pA.To("@sit; H -40; N 14; HD 10 -12 0; C 0 0 14", 4f, 0.5f); pB.Big(0.5f); } if (At(t, 1.0f)) { pA.Go("lx", 0f, 9f, 0.9f); pA.look = lens; } if (At(t, 1.35f)) { pB.Go("lx", -0.2f, 9f, 0.9f); pB.look = lens; Mark("look"); }
                // two statues
                if (At(t, Round(r6))) { foreach (var p in new[] { pA, pB }) { p.life = 0f; p.Go("pupil", 0.28f).Go("open", 0.8f); } pA.To("wave", 12f, 0.9f); pB.To("yoohoo", 12f, 0.9f); Mark("statue"); } if (At(t, Round(r6 + 0.6f))) { Sweat(pA, 0.12f, -1f); } if (At(t, Round(r6 + 0.95f))) Sweat(pB, 0.12f, 1f);
                if (At(t, Round(a2 - 0.42f))) { pA.Go("open", 0.35f, 9f, 0.9f); pB.Go("open", 0.35f, 9f, 0.9f); } if (At(t, Round(a2 - 0.16f))) { Mark("crickets", "snd", 0.6f); }
                if (At(t, Round(a2 - 0.03f))) { pA.life = pB.life = 1f; pA.To("@sit; H -20; S 10; C 12; N 8; HD -8; E -30; FL -30 -30 0 -70 0; FR -30 -30 0 70 0", 10f, 0.4f); pA.Go("open", 1f).Go("pupil", 0.35f).Go("size", 1.15f).Go("angry", 16f); pB.To("sit", 6f, 0.5f); pB.Go("open", 1f); Mark("dude"); } if (t > a2 - 0.03f) A.transform.position = Vector3.Lerp(V(-3.78f, Y, 2.50f), V(-3.38f, Y, 2.60f), Out3(a2 - 0.03f, a2 + 0.22f, t));
                if (At(t, Round(a2 + 0.8f))) { pA.Kick("squash", 3f); pB.Add("HD 16; N 8", 6f, 0.5f); } if (At(t, Round(a2 + 1.15f))) { pB.Add("", 6f); pA.Kick("squash", 3f); }
            }, t => { float k = Out3(a2 - 0.03f, a2 + 0.2f, t), z = S(r6 - 0.05f, r6 + 0.9f, t); Eye(Vector3.Lerp(V(-2.12f, 3.50f, 2.74f), V(-2.30f, 3.46f, 2.70f), k), V(-3.78f, 3.50f, 2.74f - 0.05f * k), 52f - 3f * z + 10f * k); if (k > 0f && t < a2 + 0.4f) Shake(2.2f); Focus(Mathf.Lerp(1.62f, 1.1f, k), 8f); });

            // "Oh! The hunt BEGINS!"
            pA.look = pB.look = null; pA.Go("angry", 0f); A.transform.position = V(-3.78f, Y, 2.54f); B.transform.position = V(-3.78f, Y, 2.94f); pA.Cut("crouch"); pB.Cut("crouch"); pA.life = pB.life = 1f; pA.Big(0.9f, 1.1f); pB.Big(0.9f, 1.1f); yield return Settle(3); float begins = Round(0.05f + Words("n1_r7")[3]);
            yield return Shot("hunt", begins + 0.36f, t =>
            {
                Off("n1_r7", t, 0.05f); if (At(t, 0.02f)) Mark("ohh"); if (Tick(t, 0.35f, begins - 0.05f, 0.12f, out int i)) { pA.To(i % 2 == 0 ? "@wiggle; H 16 10 8" : "@wiggle; H 16 -10 -8", 8f, 0.6f); pB.To(i % 2 == 1 ? "@wiggle; H 16 10 8" : "@wiggle; H 16 -10 -8", 8f, 0.6f); if (i % 2 == 0) Mark("wig"); }
                if (At(t, begins)) { Mark("pounce"); pA.To("cheer", 9f, 0.5f); pB.To("cheer", 9f, 0.5f); pA.ground = pB.ground = false; } if (t >= begins) { float q = t - begins; A.transform.position = V(-3.78f + 3.6f * q, Y + 2.4f * q - 2f * q * q, 2.54f + 0.2f * q); B.transform.position = V(-3.78f + 3.6f * q, Y + 2.1f * q - 2f * q * q, 2.94f - 0.2f * q); }
            }, t => { Eye(V(-2.20f, 3.36f, 2.74f), V(-3.78f, 3.42f + 0.35f * S(begins, begins + 0.3f, t), 2.74f), 52f - 4f * S(0.3f, begins, t) + 14f * S(begins, begins + 0.2f, t)); Focus(1.5f, 7f); });
            Clean(); Mark("DROP");

            // chaos, on the beat
            var roll = Loot(); HouseLamps.Focus = V(-5f, 0.4f, -1.4f); Fill(1.5f); Vector3 h0 = V(-7f, 0.02f, -1.56f), h1 = V(9f, 0.02f, -1.56f); const float v = 3.1f; Pose(A, h0.x, h0.z, 90f, "Idle", Mood.Smug); Pose(B, h0.x - 0.5f, -1.02f, 90f, "Idle", Mood.Smug); Man(h0.x - 2.6f, -1.3f, 90f, "Run", Mood.Furious); yield return Settle(6);
            yield return Shot("chase", Beat * 4f, t =>
            {
                float x = h0.x + v * t; Say(pP, "n1_p1", t, 0.04f); A.transform.SetPositionAndRotation(V(x, 0.02f, -1.56f), Quaternion.Euler(0f, 90f, 0f)); B.transform.SetPositionAndRotation(V(x - 0.35f + 0.25f * Mathf.Sin(t * 5f), 0.02f, -1.02f), Quaternion.Euler(0f, 90f, 0f)); A.Clips.Gait("Run", v); B.Clips.Gait("Run", v); P.transform.SetPositionAndRotation(V(x - 2.35f + 0.35f * t, 0f, -1.32f), Quaternion.Euler(0f, 90f, 0f)); P.body.Face.lookAt = A.Mid;
                if (At(t, 0f)) { pA.Big(0.6f); pB.Big(0.6f); pA.Go("ly", 0.3f); Mark("chase"); } Flail(t, 0f, 3f); if (Mathf.Repeat(t, Beat * 0.5f) < 1f / Fps) { Mark("Step", "snd", 0.7f); var w = P.transform.position + V(-0.2f, 0.1f, 0f); Ink("puff", () => w, 0.3f, 0.35f); } HouseLamps.Focus = V(x, 0.4f, -1.4f);
            }, t => { InMouth(roll, t); float x = h0.x + v * t; Eye(V(x + 1.75f, 0.44f, -1.36f), V(x - 1.2f, 0.72f, -1.30f), 60f, 4f * Mathf.Sin(t * 6f)); Shake(1.2f); Focus(0f); });
            roll.SetActive(false); Clean(); ManAway(); HouseLamps.Focus = V(-7.6f, 0.4f, 2.2f); Free(A, -9.60f, 1.70f, -90f); Free(B, -9.60f, 2.62f, -90f); yield return Settle(8); pa.Next.pawHeld = pb.Next.pawHeld = true; yield return Settle(3);
            yield return Shot("shred", Beat * 2f, t => { Shred(t, "Living_W", LW0, LW1, 0.09f, 0.1f); if (Tick(t, 0f, 3f, Beat * 0.5f, out int i)) { var at = V(-9.5f, 0.9f, 1.8f + 0.4f * i); Ink("boom", () => at, 0.6f, 0.2f); } }, t => { Eye(V(-8.1f, 0.5f, 2.16f), V(-9.8f, 1.2f, 2.16f), 74f, 8f - 16f * t); Shake(2f); Focus(0f); });
            pa.Next.pawHeld = pb.Next.pawHeld = false; Away(A); Away(B); var pail = Bucket(); float size = pail.transform.lossyScale.x; Clear(new Bounds(V(0.2f, 0.9f, 2.7f), V(3.6f, 1.7f, 2.0f))); HouseLamps.Focus = V(0f, 0.6f, 1.6f); Man(0f, 1.45f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_up"); pP.Big(0.2f, 1.6f).Go("ly", 0.9f); yield return Settle(5);
            yield return Shot("fall", Beat, t => { float k = t / Beat; pail.transform.position = Vector3.Lerp(V(0f, 3.4f, 1.45f), P.HeadPoint + Vector3.up * 0.46f, k * k); pail.transform.rotation = Quaternion.Euler(180f * k, 40f * t, 0f); }, t => { Eye(V(0.30f, 0.42f, 2.95f), V(0f, 1.80f, 1.45f), 58f); Focus(0f); });
            pP.Reset(); OnHead(pail, 1.95f * size); Play("Idle", Mood.Alarmed, 0f); pP.Cut("m_stand"); JuiceVfxPool.Play(Vfx.BigSplat, P.HeadPoint, Quaternion.identity, new Color(0.5f, 0.88f, 0.75f), 0.9f); Mark("CLANG", "snd");
            yield return Shot("clang", Beat * 2f, t => { if (At(t, 0f)) { pP.To("m_squash", 14f, 0.5f); pP.Now("squash", 0.62f).Go("squash", 1f, 3.6f, 0.16f); var w = P.HeadPoint + V(0f, 0.1f, 0.3f); Ink("boom", () => w, 1.25f, 0.24f); Burst("star", w, 9, 0.22f, 2.6f, 0.7f); } if (At(t, 0.28f)) pP.To("m_shock", 5f, 0.35f); }, t => { Eye(V(0.12f, 0.95f, 4.15f - 0.25f * Mathf.Exp(-t * 9f)), V(0f, 1.12f, 1.45f), 48f, 5f * Mathf.Exp(-t * 5f) * Mathf.Cos(t * 28f)); Shake(7f * Mathf.Exp(-t * 6f)); Focus(0f); });
            Wrecked(17); ManAway(); Clean(); yield return Settle(60);
            foreach (int i in new[] { 0, 3 }) { var r = Rooms[i]; var f = Floor[i]; HouseLamps.Focus = Vector3.Lerp(r.from, r.at, 0.5f); Pair(i); pA.Cut(i == 0 ? "kick_l" : "kick_r"); pB.Cut(i == 0 ? "kick_l" : "kick_r"); pA.Big(0.5f); pB.Big(0.5f); yield return Settle(8); Vector3 to = f.at + Vector3.up * 0.55f, dir = (r.from - to).normalized; dir.y = Mathf.Min(dir.y, 0.35f); yield return Shot("party" + i, Beat, t => { if (At(t, 0f)) { Mark("stab"); Burst("star", f.at + Vector3.up * 0.4f, 5, 0.15f, 1.6f, 0.4f); pA.Kick("squash", 4f); pB.Kick("squash", 4f); } if (At(t, Round(Beat * 0.5f))) { pA.To("dance_d", 9f, 0.5f); pB.To("dance_d", 9f, 0.5f); } }, t => { Eye(to + dir.normalized * (2.1f - 0.3f * t) + Vector3.up * 0.1f, to + Vector3.up * 0.12f, 60f, i == 0 ? 6f : -6f); Focus(0f); }); }

            // "Nature is beautiful."
            Clean(); if (pail != null) pail.SetActive(false); P.HatVisible(true); HouseLamps.Focus = V(-7.8f, 0.4f, 2.2f); Man(-8.75f, 2.2f, 90f, "Despair", Mood.Alarmed); Pose(A, -7.55f, 2.42f, 90f, "Idle", Mood.Smug); Pose(B, -7.55f, 1.98f, 90f, "Idle", Mood.Smug); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(20); float r8 = 0.35f, p2 = r8 + D("n1_r8") + 0.02f, calm = p2 + D("n1_p2") + 0.05f; Mark("CALM");
            yield return Shot("beautiful", calm, t =>
            {
                Off("n1_r8", t, r8); Say(pP, "n1_p2", t, p2); if (At(t, 0.1f)) { pA.Go("tilt", -12f, 1.2f, 0.8f); pB.Go("tilt", 12f, 1.2f, 0.8f); pA.Go("open", 0.06f, 2f, 1f); pA.Big(0.8f); pB.Big(0.8f); pA.life = pB.life = 0.6f; } if (At(t, 0.5f)) { pA.Go("open", 0.08f, 2f, 1f); pB.Go("open", 0.08f, 2f, 1f); } if (Tick(t, 0.5f, r8 + 1.8f, 0.5f, out int i)) Ink("heart", () => (pA.head.position + pB.head.position) * 0.5f + V(0.1f, 0.30f, (i % 2 - 0.5f) * 0.2f), 0.15f, 1.1f, V(0f, 0.5f, (i % 2 - 0.5f) * 0.4f));
                if (Tick(t, 0.6f, calm, 0.36f, out int s)) { float sd = s % 2 == 0 ? 1f : -1f; Ink("sweat", () => pP.head.position + V(0.1f, 0.12f, 0.20f * sd), 0.12f, 0.6f, V(0f, -0.5f, 0.3f * sd)); pP.Kick("squash", -1.2f); } if (At(t, Round(p2 + 0.5f))) { pA.Go("open", 1f, 8f, 0.8f); pB.Go("open", 1f, 8f, 0.8f); pA.Go("lx", -0.8f, 8f, 0.9f); pB.Go("lx", 0.8f, 8f, 0.9f); pA.Go("tilt", 0f); pB.Go("tilt", 0f); }
            }, t => { Eye(V(-5.35f + 0.10f * t, 0.72f, 2.2f), V(-8.2f, 0.92f, 2.2f), 48f); Focus(2.2f, 9f); });
            float b9 = 0.95f; yield return Shot("logo", b9 + D("n1_b9") + 0.30f, t => { Say(pB, "n1_b9", t, b9); Slam(t, 0.2f, pA, pB); if (At(t, Round(b9 - 0.12f))) { pB.look = cam.transform.position; pB.Go("ly", 0f); pB.Small(); pB.To("heart", 4f, 0.45f, -0.5f); } if (At(t, Round(b9 + 0.8f))) { pA.look = pB.head.position; pA.Go("ly", 0f).Go("open", 0.5f); } }, t => { Eye(V(-5.25f - 0.05f * t, 0.62f, 2.2f), V(-7.6f, 0.86f, 2.2f), 50f); if (t > 0.2f && t < 0.5f) Shake(2.4f); Focus(2.1f, 6f); });
            yield return Twist(1);
        }

        // ================================================================== n2. "This is Gary"
        static IEnumerator Pitch()
        {
            Fill(1.5f); Away(A); Away(B); HouseLamps.Focus = V(-7.6f, 0.5f, 2.2f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); Man(-7.9f, 2.2f, 90f, "Idle", Mood.Triumph); pP.Cut("m_stand"); yield return Settle(14); CutNext("gary", pP);
            yield return Shot("gary", 0.06f + D("n2_r1") - 0.02f, t => { Off("n2_r1", t, 0.06f); P.transform.rotation = Quaternion.Euler(0f, Mathf.Lerp(-170f, 90f, Out3(0f, 0.42f, t)), 0f); if (At(t, 0f)) Mark("spin"); if (At(t, 0.26f)) { pP.To("m_hips", 5f, 0.36f, -0.5f); pP.Kick("squash", 3f); pP.look = cam.transform.position; } if (At(t, 0.5f)) { pP.Big(0.55f, 1.05f); pP.Go("brow", 0.8f); } if (Tick(t, 0.42f, 1f, 0.2f, out int s)) Ink("spark", () => pP.head.position + V(0.3f, 0.3f, 0.5f * (s % 2 * 2 - 1)), 0.2f, 0.5f, default, 90f); }, t => { Eye(V(-5.35f - 0.12f * t, 1.20f, 2.2f), V(-7.9f, 1.20f, 2.2f), 53f - 4f * t); Focus(0f); });
            yield return Freeze(0.80f);
            yield return Shot("hello", D("n2_p1") + 0.10f, t => { Say(pP, "n2_p1", t, 0.03f); if (Tick(t, 0f, 1f, 0.13f, out int i)) pP.To(i % 2 == 0 ? "@m_hips; UpArm.R 0 30 10; LoArm.R 0 30 70" : "@m_hips; UpArm.R 0 30 10; LoArm.R 0 0 30", 7f, 0.5f); }, t => { Eye(V(-5.85f, 1.30f, 2.2f), V(-7.9f, 1.34f, 2.2f), 48f); Focus(0f); });

            // "Gary just spent THREE months renovating his dream apartment."
            var w2 = Words("n2_r2"); float dream = Round(0.04f + w2[6] - 0.05f), hand = 0.04f + D("n2_r2") + 0.05f; Clean(); HouseLamps.Focus = V(-3.2f, 3.2f, 2.8f); Man(-2.15f, 3.42f, 78f, "RollWall", Mood.Happy, Tool.Roller, 3.05f); yield return Settle(50);
            yield return Shot("months", dream, t => { Off("n2_r2", t, 0.04f); if (At(t, Round(0.04f + w2[3]))) Mark("three"); if (Tick(t, 0f, 9f, 0.254f, out int i)) { pP.Add(i % 2 == 0 ? "H 0 9 7; HD 0 -11 0" : "H 0 -9 -7; HD 0 11 0", 5f, 0.45f); if (i % 2 == 0) { float sd = i % 4 == 0 ? 1f : -1f; Ink("sweat", () => pP.head.position + V(-0.2f, 0.25f, -0.3f * sd), 0.15f, 0.5f, V(-0.3f, 0.3f, -0.4f * sd)); } } }, t => { Eye(V(-4.75f + 0.25f * t, 3.75f, 2.35f), V(-1.95f, 4.02f, 3.05f), 54f, 2f * Mathf.Sin(t * 4f)); Focus(0f); });
            Clean(); HouseLamps.Focus = Vector3.Lerp(Rooms[3].from, Rooms[3].at, 0.5f); Man(-0.3f, 2.2f, 180f, "Idle", Mood.Triumph); pP.Cut("m_stand"); yield return Settle(16); float o2 = dream;
            yield return Shot("dream", hand + D("n2_p2") + 0.10f - o2, t => { float T = t + o2; Say(pP, "n2_p2", T, Round(hand)); if (At(t, 0.02f)) { pP.To("m_shock", 3.5f, 0.4f, -0.6f); pP.Big(0.6f, 1.1f); Mark("choir1"); } if (Tick(t, 0f, 1.4f, 0.16f, out int s)) { float a = s * 1.9f; Ink("spark", () => pP.head.position + V(0.6f * Mathf.Cos(a), 0.2f + 0.4f * Mathf.Sin(a), -0.2f), 0.2f, 0.5f, default, 90f); } if (At(T, Round(hand - 0.1f))) { pP.To("m_hips", 6f, 0.36f, -0.6f); pP.look = cam.transform.position; pP.Go("open", 0.7f); } if (At(T, Round(hand + 0.62f))) { pP.Kick("squash", 4f); pP.To("m_up", 7f, 0.4f); } }, t => { float k = S(hand - o2 - 0.06f, hand - o2 + 0.04f, t); Eye(Vector3.Lerp(V(-0.3f, 1.15f, -0.20f + 0.1f * t), V(-0.3f, 1.26f, 0.40f), k), V(-0.3f, 1.24f + 0.16f * k, 2.2f), 56f - 7f * k); Focus(0f); });

            // "And this is YOU."
            Clean(); ManAway(); HouseLamps.Focus = V(-7.6f, 0.4f, 2.2f); Pose(A, -7.5f, 2.2f, -90f, "Idle", Mood.Smug); pA.Cut("sit"); yield return Settle(14); float you = Round(0.05f + Words("n2_r3")[3] - 0.06f); CutNext("you", pA);
            yield return Shot("you", 0.05f + D("n2_r3") + 0.02f, t => { Off("n2_r3", t, 0.05f); A.transform.rotation = Quaternion.Euler(0f, Mathf.Lerp(-90f, 90f, Out3(you - 0.05f, you + 0.17f, t)), 0f); if (Tick(t, 0f, you - 0.2f, 0.45f, out int i)) pA.Go("tilt", i % 2 == 0 ? 7f : -7f, 2f, 0.6f); if (At(t, Round(you - 0.05f))) { pA.Go("tilt", 0f); pA.look = cam.transform.position; pA.Kick("hop", 1.3f); } if (At(t, you)) { Mark("popup"); pA.Big(0.55f, 1.05f); pA.Go("open", 0.55f, 12f, 0.8f); } if (At(t, Round(you + 0.13f))) { pA.Kick("squash", 5f); pA.Go("tilt", 8f, 4f, 0.4f); Burst("puff", V(-7.3f, 0.12f, 2.2f), 6, 0.2f, 1.5f, 0.4f); } }, t => { Eye(V(-6.02f, 0.52f, 2.2f), V(-7.5f, 0.50f, 2.2f), 46f - 5f * S(0f, you, t)); Focus(1.4f, 5f); });
            yield return Freeze(0.72f);
            yield return Shot("sup", 0.72f, t => { Say(pA, "n2_a1", t, 0.04f); if (At(t, 0.04f)) { pA.Add("HD -26; N -6", 9f, 0.5f); pA.Go("tilt", 0f); } if (At(t, 0.26f)) pA.Add("", 6f, 0.5f); }, t => { Eye(V(-6.12f, 0.52f, 2.2f), V(-7.5f, 0.52f, 2.2f), 38f); Focus(1.4f, 5f); });

            // "You're a cat. And your job? Ruin EVERYTHING."
            var w4 = Words("n2_r4"); float job = Round(0.04f + w4[3] - 0.04f), ruin = Round(0.04f + w4[6]), all = Round(0.04f + w4[7]); pA.Small(); Pose(A, -7.5f, 2.42f, 90f, "Idle", Mood.Smug); Pose(B, -7.5f, 1.98f, 90f, "Idle", Mood.Smug); B.transform.position = V(-7.5f, 0.02f, 0.6f); pA.Cut("lick"); pB.Cut("sit"); yield return Settle(5);
            yield return Shot("job", all + 0.72f, t =>
            {
                Off("n2_r4", t, 0.04f); if (Tick(t, 0f, job - 0.1f, 0.2f, out int i)) pA.To(i % 2 == 0 ? "lick2" : "lick", 6f, 0.7f); if (At(t, job)) { pA.To("sit", 5f, 0.45f); pA.Big(0.6f); pA.Go("tilt", 14f, 4f, 0.45f); pA.look = cam.transform.position; } float k = Out3(ruin - 0.10f, ruin + 0.16f, t); B.transform.position = V(-7.5f, 0.02f, Mathf.Lerp(0.6f, 1.98f, k)); if (At(t, Round(ruin + 0.10f))) { pB.Kick("squash", -5f); pA.Kick("hop", 0.8f); var w = V(-7.4f, 0.1f, 1.8f); Burst("puff", w, 5, 0.16f, 1.2f, 0.4f); } if (At(t, Round(ruin - 0.06f))) { Mark("pop1"); pB.look = cam.transform.position; pB.Big(0.5f); pB.Go("open", 0.5f); pA.Go("tilt", 0f).Go("open", 0.5f, 9f, 0.8f); }
                if (At(t, Round(ruin + 0.18f))) { pA.To("windup", 5f, 0.45f, -0.4f); pB.To("windup", 5f, 0.45f, -0.4f); } if (t > ruin + 0.2f) foreach (var c in new[] { pA, pB }) c.reachR = c.head.position + V(0.15f, 0.10f + 0.10f * S(ruin + 0.2f, all, t), -0.19f); if (At(t, all)) { Mark("shing"); foreach (var c in new[] { pA, pB }) { c.Go("open", 1f, 9f, 0.7f).Go("pupil", 0.25f).Go("angry", 12f).Kick("squash", 5f); Ink("spark", () => c.Bone("PawF.R").position + V(0.10f, 0.08f, 0f), 0.24f, 0.5f, default, 160f); } }
            }, t => { float z = S(all - 0.05f, all + 0.12f, t); float c = Mathf.Lerp(2.42f, 2.2f, S(ruin - 0.25f, ruin + 0.05f, t)), near = 0.45f * (1f - S(ruin - 0.25f, ruin + 0.05f, t)); Eye(V(-5.45f - 0.05f * t - near - 0.10f * z, 0.62f, c), V(-7.5f, 0.62f, c), 46f); if (z > 0f && t < all + 0.4f) Shake(2.4f); Focus(1.9f, 6f); });

            // one, two, three
            Clean(); Free(A, -9.60f, 1.70f, -90f); Free(B, -9.60f, 2.62f, -90f); yield return Settle(8); pa.Next.pawHeld = pb.Next.pawHeld = true; yield return Settle(3); Mark("DROP");
            yield return Shot("shred", 0.02f + D("n2_r5") + 0.04f, t => { Off("n2_r5", t, 0.02f); Shred(t, "Living_W", LW0, LW1, 0.075f, 0.1f); if (Tick(t, 0f, 9f, 0.17f, out int i)) { pA.Add(i % 2 == 0 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); pB.Add(i % 2 == 1 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); var at = V(-9.5f, 0.6f + 0.7f * Mathf.PerlinNoise(i * 2.3f, 1f), i % 2 == 0 ? 1.7f : 2.6f); Ink(i % 2 == 0 ? "boom" : "puff", () => at, 0.4f, 0.24f); } }, t => { Eye(V(-7.5f + 0.15f * t, 0.6f, 2.16f), V(-9.8f, 1.05f, 2.16f), 62f, 5f - 9f * t); Shake(1.5f); Focus(0f); });
            pa.Next.pawHeld = pb.Next.pawHeld = false; Away(A); Away(B); Man(-7.6f, 2.2f, 90f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); yield return Settle(4);
            yield return Shot("hey", D("n2_p3") + 0.06f, t => { Say(pP, "n2_p3", t, 0f); if (At(t, 0f)) { pP.To("m_shock", 9f, 0.35f); pP.Big(0.2f, 1.45f).Kick("hop", 1.4f); Over(pP, "bang", 0.4f, 0.6f, 0.55f); } }, t => { Eye(V(-6.05f - 0.3f * Out3(0f, 0.2f, t), 1.36f, 2.2f), V(-7.6f, 1.34f, 2.2f), 52f); Shake(1.5f); Focus(0f); });
            Clean(); Fresh(); var roll = Loot(); float p4 = 0.02f + D("n2_r6") + 0.02f; const float v = 2.3f; Vector3 h0 = V(-7.5f, 0.02f, -1.5f); HouseLamps.Focus = V(-6f, 0.4f, -1.4f); Pose(A, h0.x, h0.z, 90f, "Idle", Mood.Smug); Pose(B, h0.x, -1f, 90f, "Idle", Mood.Smug); Man(h0.x - 3f, -1.3f, 90f, "NoRoller", Mood.Alarmed, Tool.None, -8f); yield return Settle(6);
            yield return Shot("steal", p4 + D("n2_p4") + 0.04f, t =>
            {
                float x = h0.x + v * t; Off("n2_r6", t, 0.02f); Say(pP, "n2_p4", t, Round(p4)); A.transform.SetPositionAndRotation(V(x, 0.02f, -1.52f), Quaternion.Euler(0f, 90f, 0f)); B.transform.SetPositionAndRotation(V(x - 0.30f, 0.02f, -1.0f), Quaternion.Euler(0f, 90f, 0f)); A.Clips.Gait("Trot", v); B.Clips.Gait("Trot", v); if (At(t, 0f)) { pA.Big(0.6f); pB.Big(0.6f); pA.Go("open", 0.6f); Mark("steal"); } if (Tick(t, 0f, 9f, 0.254f, out int b)) { pA.Kick("squash", 1.8f); pB.Kick("squash", 1.8f); }
                if (At(t, Round(p4 - 0.10f))) { Man(x - 1.75f, -1.28f, 90f, "Run", Mood.Furious); pP.Reset(); pP.Big(0.25f, 1.25f); pP.Kick("hop", 1.6f); Over(pP, "bang", 0.5f, 0.6f, 0.75f); Mark("chase"); } if (t > p4 - 0.08f) { P.transform.position = V(x - 1.75f, 0f, -1.28f); P.body.Face.lookAt = A.Mid; Flail(t, p4, 9f); if (Mathf.Repeat(t, 0.25f) < 1f / Fps) Mark("Step", "snd", 0.7f); } HouseLamps.Focus = V(x, 0.4f, -1.4f);
            }, t => { InMouth(roll, t); float x = h0.x + v * t, k = S(p4 - 0.1f, p4 + 0.12f, t); Eye(V(x + 1.62f, 0.46f + 0.1f * k, -1.27f), V(x - 1f, 0.55f + 0.32f * k, -1.27f), 56f + 6f * k); if (k > 0f) Shake(1f); Focus(0f); });
            roll.SetActive(false); Clean(); ManAway(); Away(B); Clear(new Bounds(V(0f, 3.8f, 2.3f), V(3f, 2.0f, 2.6f)), 5f); var pail = Bucket(); Vector3 b0 = pail.transform.position; Quaternion q0 = pail.transform.rotation; float size = pail.transform.lossyScale.x; Pose(A, 0.02f, b0.z - 0.42f, 0f, "Idle", Mood.Smug, 3.40f); pA.Cut("crouch"); pA.Big(0.8f); HouseLamps.Focus = V(0f, 3.4f, 0.4f); yield return Settle(10); var w7 = Words("n2_r7"); float push = Round(0.03f + w7[3] - 0.03f), hit = Round(0.03f + w7[5] + 0.36f);
            yield return Shot("push", push, t => { Off("n2_r7", t, 0.03f); float k = S(0.25f, push - 0.1f, t); if (At(t, 0f)) { pA.look = cam.transform.position; pA.Go("open", 0.45f); } if (At(t, 0.3f)) { pA.look = null; pA.To("@crouch; H 10; HD -6; lift .10", 6f, 0.5f); pA.Go("open", 1f); } if (t > 0.15f) { var on = pail.transform.position; pA.reachL = on + V(-0.10f, 0.19f, -0.15f); pA.reachR = on + V(0.10f, 0.19f, -0.15f); } pail.transform.position = b0 + V(0f, 0.02f * Mathf.Sin(k * 3f), 0.24f * k); pail.transform.rotation = q0 * Quaternion.Euler(34f * k * k, 0f, 3f * Mathf.Sin(t * 40f)); if (At(t, 0.25f)) Mark("slide", "snd", 0.8f); if (At(t, Round(push - 0.12f))) Mark("tip2"); }, t => { Eye(V(-0.16f, 3.94f, 2.40f - 0.2f * t), V(0f, 3.78f, 0.5f), 46f); Focus(1.9f, 8f); });
            Away(A); HouseLamps.Focus = V(0f, 0.6f, 1.6f); Clear(new Bounds(V(0.2f, 0.9f, 2.7f), V(3.6f, 1.7f, 2.0f))); Man(0f, 1.45f, 0f, "Idle", Mood.Confused); pP.Cut("m_stand"); yield return Settle(5); float f0 = push, fl = hit - push;
            yield return Shot("fall", fl, t => { if (At(t, 0.02f)) { pP.To("m_up", 7f, 0.42f); pP.Big(0.6f, 1.25f).Go("ly", 0.9f); } if (At(t, Round(fl * 0.5f))) { pP.Go("pupil", 0.15f, 6f, 0.9f).Go("size", 1.7f, 6f, 0.9f); pP.shiver = 1.2f; } float k = t / fl; pail.transform.position = Vector3.Lerp(V(0f, 3.6f, 1.45f), P.HeadPoint + Vector3.up * 0.46f, k * k); pail.transform.rotation = Quaternion.Euler(180f * k, 40f * t, 0f); }, t => { Eye(V(0.30f, 0.42f, 2.95f), V(0f, 1.80f, 1.45f), 60f - 6f * t); Focus(0f); });
            pP.Reset(); OnHead(pail, 1.95f * size); Play("Idle", Mood.Alarmed, 0f); pP.Cut("m_stand"); JuiceVfxPool.Play(Vfx.BigSplat, P.HeadPoint, Quaternion.identity, new Color(0.5f, 0.88f, 0.75f), 0.9f); Mark("CLANG", "snd"); float p5 = 0.42f;
            yield return Shot("clang", p5 + D("n2_p5") + 0.10f, t =>
            {
                Off("n2_p5", t, p5); if (At(t, 0f)) { pP.To("m_squash", 14f, 0.5f); pP.Now("squash", 0.62f).Go("squash", 1f, 3.6f, 0.16f); var w = P.HeadPoint + V(0f, 0.1f, 0.3f); Ink("boom", () => w, 1.25f, 0.24f); Burst("star", w, 9, 0.22f, 2.6f, 0.7f); } if (At(t, 0.28f)) pP.To("m_shock", 5f, 0.35f); if (At(t, 0.55f)) { pP.To(""); Play("BucketWalk", Mood.Alarmed, 0.15f, 1.2f); } Dizzy(t, 0.25f, 9f);
                if (t > 0.55f) { float u = t - 0.55f; P.transform.SetPositionAndRotation(V(0.28f * Mathf.Sin(u * 3.4f), 0f, 1.45f + 0.2f * u), Quaternion.Euler(0f, 55f * Mathf.Sin(u * 4.2f), 0f)); if (Mathf.Repeat(t, 0.4f) < 1f / Fps) Mark("Step", "snd", 0.7f); if (Tick(t, 0.55f, 9f, 0.15f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -40 0; UpArm.R 0 -30 0; S 0 8 0" : "UpArm.L 0 30 0; UpArm.R 0 40 0; S 0 -8 0", 5f, 0.5f); }
            }, t => { Eye(V(0.12f, 0.95f, 4.15f - 0.25f * Mathf.Exp(-t * 9f)), V(0f, 1.12f, 1.45f), 48f, 5f * Mathf.Exp(-t * 5f) * Mathf.Cos(t * 28f)); Shake(7f * Mathf.Exp(-t * 6f)); Focus(0f); });

            // "And when he catches you..."
            pail.SetActive(false); P.HatVisible(true); Clean(); Wrecked(16, z => z.name.Contains("Living")); Away(B); HouseLamps.Focus = V(-7.6f, 0.4f, 2.2f); Man(-8.2f, 2.2f, 90f, "Idle", Mood.Furious); Away(A); pP.Cut("m_stomp"); yield return Settle(60); Mark("STOP");
            yield return Shot("catches", 0.04f + D("n2_r8") + 0.04f, t => { Off("n2_r8", t, 0.04f); P.body.Face.lookAt = cam.transform.position; if (At(t, 0.02f)) { pP.look = cam.transform.position; pP.To("@m_hips; S 8; HD 2; N 6", 1.6f, 0.8f); pP.Go("angry", 18f); Ink("vein", () => pP.head.position + V(0.3f, 0.42f, -0.26f), 0.26f, 1.7f); } if (At(t, 0.3f) || At(t, 0.95f)) Mark("Heart", "snd"); P.transform.position = V(-8.3f + 0.22f * S(0f, 1.6f, t), 0f, 2.2f); }, t => { Eye(V(-6.45f, 0.46f, 2.2f), V(-8.1f, 1.16f, 2.2f), 62f - 8f * S(0f, 1.7f, t), 3f * Mathf.Sin(t * 2f)); Focus(0f); });
            Clean(); Man(-8.2f, 2.2f, 90f, "Idle", Mood.Calm, Tool.None, -8f); Pose(A, -7.5f, 2.2f, 90f, "Idle", Mood.Innocent); pA.Cut("sit"); pA.Big(0.8f, 1.35f); yield return Settle(5); float awAt = 0.10f + D("n2_a2") + 0.32f;
            yield return Shot("meow", awAt, t => { Say(pA, "n2_a2", t, 0.10f); if (At(t, 0f)) { pA.look = cam.transform.position + V(0f, 0.3f, 0f); pA.To("pray", 5f, 0.45f); pA.Go("brow", 1.6f); Mark("cute"); } if (At(t, 0.35f)) pA.Go("tilt", 13f, 3f, 0.45f); if (Tick(t, 0.1f, 1f, 0.12f, out int i)) { float a = i * 2.4f; var at = A.Mid + V(0.05f, 0.18f + 0.36f * Mathf.Sin(a), 0.38f * Mathf.Cos(a)); Ink("spark", () => at, 0.11f, 0.5f, V(0f, 0.25f, 0f), 90f); } }, t => { Eye(V(-6.32f - 0.05f * t, 0.72f, 2.2f), V(-7.5f, 0.48f, 2.2f), 43f - 3f * t); Focus(1.25f, 4f); });
            Away(A); Man(-7.9f, 2.2f, 90f, "Idle", Mood.Calm); pP.Cut("m_stand"); pP.Big(0.85f, 1.25f); yield return Settle(4);
            yield return Shot("aww", D("n2_p6") + 0.16f, t => { Say(pP, "n2_p6", t, 0.04f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.To("S 6; C 4; UpArm.L 0 4 -52; UpArm.R 0 -4 52; LoArm.L 0 -40 -100; LoArm.R 0 40 100; Fingers.L 0 20 0; Fingers.R 0 -20 0", 3.5f, 0.45f); pP.Go("brow", 1.2f); } if (At(t, 0.45f)) pP.Go("tilt", 16f, 2f, 0.5f); if (Tick(t, 0.05f, 2f, 0.16f, out int i)) { float a = i * 2.2f; Ink("heart", () => pP.head.position + V(0.1f, 0.1f, 0.5f * Mathf.Cos(a)), 0.2f, 0.9f, V(0f, 0.8f, 0.5f * Mathf.Cos(a))); } }, t => { Eye(V(-5.95f, 1.06f, 2.2f), V(-7.9f, 1.20f, 2.2f), 50f - 3f * t); Focus(0f); });

            // "Works EVERY time."
            ManAway(); pP.Reset(); pA.Reset(); Pose(A, -7.5f, 2.2f, 90f, "Idle", Mood.Smug); pA.Cut("sit"); var ga = Shades(); ga.transform.localScale = Vector3.one * 0.86f; yield return Settle(4); float sh = Round(0.04f + Words("n2_r9")[1]);
            yield return Shot("works", 0.04f + D("n2_r9") + 0.10f, t => { Off("n2_r9", t, 0.04f); if (At(t, 0f)) pA.look = cam.transform.position; if (At(t, sh)) { Mark("shades"); pA.Kick("squash", -4f); Ink("spark", () => ga.transform.position + V(0.05f, 0.03f, 0.1f), 0.18f, 0.4f, default, 120f); } if (At(t, Round(sh + 0.18f))) { pA.Add("HD 8", 7f, 0.5f); } if (At(t, Round(sh + 0.42f))) pA.Add("", 5f, 0.5f); }, t => { float k = S(sh - 0.35f, sh, t), bo = t > sh ? 0.03f * Mathf.Exp(-(t - sh) * 9f) * Mathf.Cos((t - sh) * 30f) : 0f; ga.transform.position = Eyes(A) + V(0.085f, 0.026f + 0.75f * (1f - k) + bo, 0f); ga.transform.rotation = Quaternion.Euler(0f, 90f, 360f * (1f - k)); Eye(V(-6.25f - 0.1f * S(sh, sh + 0.1f, t), 0.48f, 2.2f), V(-7.5f, 0.52f, 2.2f), 41f); Focus(1.2f, 5f); });
            ga.SetActive(false);

            // "It's co-op! So you can always blame a friend."
            pA.Reset(); pB.Reset(); Pose(A, -7.5f, 2.46f, 90f, "Idle", Mood.Smug); Pose(B, -7.5f, 1.94f, 90f, "Idle", Mood.Smug); pA.Cut("sit"); pB.Cut("sit"); Man(-8.9f, 2.2f, 90f, "Idle", Mood.Calm, Tool.None, -8f); pA.Big(0.6f); pB.Big(0.6f); yield return Settle(5); var wc = Words("n2_s1"); float co = Round(0.04f + wc[1]), him = 0.04f + D("n2_s1") + 0.04f, beg = him + D("n2_a3") + 0.02f; bool came = false;
            yield return Shot("coop", beg, t =>
            {
                Off("n2_s1", t, 0.04f); Say(pA, "n2_a3", t, Round(him)); if (At(t, 0f)) { pA.look = pB.head.position; pB.look = pA.head.position; } if (t > co - 0.12f && t < co + 0.42f) { var mid = (pA.head.position + pB.head.position) * 0.5f + V(0.16f, 0.06f + 0.10f * S(co - 0.12f, co, t), 0f); pA.reachL = mid + V(0f, 0f, 0.03f); pB.reachR = mid + V(0f, 0f, -0.03f); if (At(t, co)) { Ink("boom", () => mid, 0.3f, 0.28f); Mark("paws"); } } if (At(t, Round(co + 0.42f))) { pA.reachL = pB.reachR = null; }
                if (!came && t > wc[4] + 0.1f) { came = true; Man(-8.9f, 2.2f, 90f, "Idle", Mood.Furious); pP.Cut("m_stomp"); pP.Go("angry", 18f); pP.look = V(-7.5f, 0.5f, 2.2f); Mark("THUD", "snd"); foreach (var p in new[] { pA, pB }) { p.look = cam.transform.position; p.Go("pupil", 0.22f).Kick("hop", 1.2f); } Sweat(pA, 0.12f, 1f); Sweat(pB, 0.12f, -1f); }
                if (At(t, Round(him - 0.05f))) { pA.To("point_l", 9f, 0.32f); pA.Go("pupil", 0.7f).Go("brow", 1.2f).Kick("squash", 5f); pA.look = P.HeadPoint; Mark("point"); } if (t > him - 0.05f) pA.reachR = pB.head.position + V(0.12f, 0.06f, 0.15f);
            }, t => { float z = S(him - 0.06f, him + 0.04f, t); Eye(V(-5.55f - 0.05f * t - 0.12f * z, 0.72f, 2.2f), V(-7.6f, 0.78f, 2.2f), 49f); if (came && t < wc[4] + 0.45f) Shake(2f); if (z > 0f) Shake(1.2f); Focus(2.0f, 8f); });
            yield return Shot("beg", D("n2_b1") + 0.10f, t => { Say(pB, "n2_b1", t, 0.04f); if (At(t, 0f)) { pB.To("shock", 7f, 0.36f); pB.Big(0.2f, 1.25f).Kick("hop", 1.6f).Go("puff", 1.7f, 9f); Mark("betrayal"); pB.look = pA.head.position; Over(pB, "gasp", 0.26f, 0.6f, 0.26f); } if (At(t, 0.55f)) { pB.look = cam.transform.position; pB.To("heart", 6f, 0.4f); } if (At(t, 1.05f)) { pB.Go("open", 0.5f, 9f, 0.8f); pB.Kick("squash", 3f); } }, t => { Eye(V(-6.32f - 0.08f * t, 0.52f, 1.98f), V(-7.5f, 0.50f, 1.98f), 42f); Focus(1.2f, 5f); });
            pA.reachR = pA.reachL = null; Clean(); Man(-8.75f, 2.2f, 90f, "Despair", Mood.Alarmed); Pose(A, -7.55f, 2.42f, 90f, "Idle", Mood.Smug); Pose(B, -7.55f, 1.98f, 90f, "Idle", Mood.Smug); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(6); float name = Round(0.06f + Words("n2_s2")[1]), sorry = name + 0.92f;
            yield return Shot("logo", sorry + D("n2_s3") + 0.50f, t => { Off("n2_s2", t, 0.06f); Off("n2_s3", t, sorry); Slam(t, name, pA, pB); if (Tick(t, 0f, 9f, 0.36f, out int s)) { float sd = s % 2 == 0 ? 1f : -1f; Ink("sweat", () => pP.head.position + V(0.1f, 0.12f, 0.20f * sd), 0.12f, 0.6f, V(0f, -0.5f, 0.3f * sd)); pP.Kick("squash", -1.2f); } if (At(t, Round(sorry - 0.05f))) { foreach (var p in new[] { pA, pB }) { p.Go("ly", 0f); p.look = P.HeadPoint; } } if (At(t, Round(sorry + 0.60f))) { foreach (var p in new[] { pA, pB }) { p.look = cam.transform.position; p.Small(); p.To("shrug", 5f, 0.42f, -0.5f); } } }, t => { Eye(V(-5.25f - 0.04f * t, 0.66f, 2.2f), V(-7.8f, 0.90f, 2.2f), 50f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(2.2f, 9f); });
            yield return Twist(2);
        }

        // ================================================================== n3. Ranking the excuses
        static IEnumerator Excuses()
        {
            Fill(1.6f); HouseLamps.Focus = V(-7.8f, 0.4f, 2.2f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); Wrecked(16, z => z.name.Contains("Living")); Tint(A, 0.92f); const float X = -7.5f, ZA = 2.44f, ZB = 1.96f; Vector3 lens = V(-5.6f, 0.75f, 2.2f);
            Pose(A, X, ZA, 90f, "Idle", Mood.Innocent); Pose(B, X, ZB, 90f, "Idle", Mood.Calm); pA.Cut("sit"); pB.Cut("sit"); pA.Big(0.6f); pB.Big(0.6f); Man(-8.9f, 2.2f, 90f, "Tantrum", Mood.Furious); yield return Settle(60);
            void Two(float t, float tight = 0f) { Eye(V(-5.45f + 0.35f * tight - 0.03f * t, 0.66f, 2.2f), V(-7.6f, 0.80f, 2.2f), 50f - 6f * tight); Focus(2.0f, 8f); }
            void One(int i, float t, float tight = 0f) { float z = i == 0 ? ZA : ZB; Eye(V(-6.05f - 0.04f * t, 0.58f, z), V(X, 0.60f, z), 48f - tight); Focus(1.35f, 6f); }

            // first of all, a scream
            pP.Cut("@m_shock; HD 10; N 6; C 0; S 0"); P.body.Clips.Play("Idle", 0f, 1f, true); pP.Big(0.18f, 1.5f); Man(-8.9f, 2.2f, 90f, "Idle", Mood.Furious); yield return Settle(3);
            yield return Shot("scream", 0.5f, t => { if (At(t, 0f)) { Mark("scream"); pP.Kick("hop", 1.2f); pP.shiver = 2f; } pP.Now("mouth", 1.1f); }, t => { Eye(V(-7.35f - 0.25f * Out3(0f, 0.12f, t), 1.42f, 2.2f), V(-8.9f, 1.42f, 2.2f), 50f, 5f - 10f * t); Shake(3f); Focus(0f); });
            pP.Reset(); Man(-8.9f, 2.2f, 90f, "Tantrum", Mood.Furious); yield return Settle(4);
            // "Ranking the excuses my cats gave me, after DESTROYING the apartment!"
            var w1 = Words("n3_r1"); float dest = Round(0.05f + w1[8]);
            yield return Shot("intro", 0.05f + D("n3_r1") + 0.10f, t =>
            {
                Off("n3_r1", t, 0.05f); if (At(t, 0f)) { pA.look = pB.look = lens; } if (At(t, 0.5f)) { pA.Go("lx", -0.9f, 9f, 0.9f); pB.Go("lx", 0.9f, 9f, 0.9f); } if (At(t, 1.0f)) { pA.Go("lx", 0.9f, 9f, 0.9f); pB.Go("lx", -0.9f, 9f, 0.9f); } if (At(t, 1.5f)) { pA.Go("lx", 0f); pB.Go("lx", 0f); } if (Tick(t, 1.6f, 2.5f, 0.16f, out int i)) { pA.To(i % 2 == 0 ? "wave" : "wave2", 6f, 0.5f); } if (At(t, 2.5f)) pA.To("sit", 5f, 0.45f);
                if (At(t, dest)) { Mark("reveal"); pA.Kick("hop", 1.1f); pB.Kick("hop", 1.1f); pA.Go("pupil", 0.25f); pB.Go("pupil", 0.25f); } if (t > dest && Tick(t, dest, 9f, 0.25f, out int st)) { Mark("Stomp", "snd"); pP.Kick("squash", -2.5f); pA.Kick("hop", 0.5f); pB.Kick("hop", 0.5f); } if (At(t, Round(dest + 0.1f))) Ink("vein", () => pP.head.position + V(0.3f, 0.42f, -0.26f), 0.28f, 1.4f); if (At(t, Round(dest + 0.6f))) { Sweat(pA, 0.12f, 1f); Sweat(pB, 0.12f, -1f); }
            }, t => { float k = S(dest - 0.08f, dest + 0.10f, t); Eye(Vector3.Lerp(V(-6.02f - 0.03f * t, 0.52f, 2.2f), V(-5.05f, 0.80f, 2.2f), k), Vector3.Lerp(V(X, 0.50f, 2.2f), V(-7.9f, 0.98f, 2.2f), k), Mathf.Lerp(47f, 52f, k)); if (k > 0f) Shake(1.6f); Focus(Mathf.Lerp(1.45f, 2.4f, k), 9f); });

            // four: "It was like that when I got here."
            ManAway(); pP.Reset(); var hat = new GameObject("Strip"); props.Add(hat); { var pap = Toon(new Color(0.42f, 0.60f, 0.55f)); var back = Toon(new Color(0.93f, 0.88f, 0.76f)); Prim(PrimitiveType.Cube, hat.transform, V(0f, 0f, 0f), V(0.30f, 0.014f, 0.17f), pap, Quaternion.Euler(0f, 0f, 3f)); foreach (int s in new[] { -1, 1 }) { Prim(PrimitiveType.Cube, hat.transform, V(s * 0.185f, -0.060f, 0f), V(0.014f, 0.14f, 0.17f), pap, Quaternion.Euler(0f, 0f, s * 28f)); Prim(PrimitiveType.Cube, hat.transform, V(s * 0.225f, -0.150f, 0.01f), V(0.014f, 0.07f, 0.16f), back, Quaternion.Euler(0f, 0f, s * 60f)); } for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Sphere, hat.transform, V(i * 0.09f, 0.009f, i % 2 * 0.03f), V(0.05f, 0.006f, 0.05f), back); }
            pA.Cut("sit"); pB.Cut("sit"); pA.Small(); pB.Small(); float a1 = D("n3_r2") + 0.06f, land = Round(a1 + D("n3_a1") - 0.05f), r3 = land + 0.42f, s4 = r3 + D("n3_r3") + 0.04f; float yHat = 1.6f, vHat = 0f; bool on = false; var wr3 = Words("n3_r3");
            yield return Shot("four", s4 + 0.55f, t =>
            {
                Off("n3_r2", t, 0.02f); Say(pA, "n3_a1", t, a1); Off("n3_r3", t, r3); if (At(t, 0f)) { pA.look = pB.look = V(-6.12f, 0.6f, ZA); Mark("n4"); } if (At(t, Round(a1 - 0.08f))) { pA.Big(0.7f, 1.1f); pA.To("shrug", 5f, 0.4f, -0.6f); } if (At(t, Round(a1 + 0.7f))) { pA.Go("lx", 0.9f, 9f, 0.9f); pA.To("heart", 5f, 0.45f); } if (At(t, Round(a1 + 1.05f))) pA.Go("lx", 0f, 9f, 0.9f);
                if (At(t, land)) { on = true; Mark("flap"); pA.Kick("squash", -6f); pA.Go("pupil", 0.2f).Go("size", 1.2f); pA.To("duck", 8f, 0.45f); } if (At(t, Round(land + 0.35f))) { pA.To("sit", 4f, 0.5f); pA.Go("size", 1.05f); } if (At(t, Round(r3 + wr3[2]))) { pA.Go("ly", 0.95f, 7f, 0.8f); } if (At(t, Round(r3 + wr3[4]))) { pA.Go("ly", 0f, 9f, 0.9f).Go("pupil", 0.4f); Sweat(pA, 0.12f, -1f); } if (At(t, Round(r3 + wr3[5]))) { Mark("zoomhead"); pA.Kick("squash", -3f); } if (At(t, Round(s4))) { Mark("score4"); pA.Kick("squash", -5f); pA.Go("open", 0.45f, 9f, 0.8f); pA.To("@sit; HD 14; E -20", 4f, 0.5f); }
            }, t => { if (!on) { yHat = Mathf.Lerp(1.7f, 0.18f, Mathf.Pow(Mathf.InverseLerp(land - 0.38f, land, t), 2f)); } else { vHat += (0.150f - yHat) * 0.35f; vHat *= 0.72f; yHat += vHat; } hat.transform.position = pA.head.position + pA.head.rotation * Vector3.zero + V(0.0f, yHat, 0f); hat.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, on ? pA.At("tilt") : 25f * Mathf.Sin(t * 14f)); float z = S(r3 + wr3[5] - 0.04f, r3 + wr3[5] + 0.06f, t) * (t < s4 ? 1f : 0f); bool wide = t > land - 0.1f && t < r3 - 0.05f; if (wide) { Two(t, 0.4f); return; } One(0, t, 15f * z); if (z > 0f) { cam.transform.rotation = Quaternion.LookRotation(pA.head.position + V(0f, 0.06f, 0f) - cam.transform.position); } });

            // three: "That was... the WIND."
            hat.SetActive(false); pA.Reset(); pA.Cut("sit"); pB.Cut("sit"); float a2 = 0.42f, r5 = a2 + D("n3_a2") + 0.12f, s3 = r5 + D("n3_r5") + 0.40f; pA.Small(); yield return Settle(3);
            yield return Shot("three", s3 + 0.55f, t =>
            {
                Say(pA, "n3_a2", t, a2); Off("n3_r5", t, r5); if (At(t, 0f)) { pA.look = pB.look = lens; Mark("n3"); } if (Tick(t, 0.1f, a2 - 0.1f, 0.12f, out int c)) Shred(0f, "Living_W", LW0, LW1, 0.02f);
                if (At(t, Round(a2 - 0.05f))) { pA.Big(0.35f, 1.1f); pA.Go("lx", 0.8f, 8f, 0.9f); Sweat(pA, 0.12f, 1f); } if (At(t, Round(a2 + 0.9f))) { pA.Go("lx", 0f, 8f, 0.9f); pA.To("@sit; FR -120 -10 -10 40 0; H -46; C -4; N 8; HD 6", 6f, 0.4f, -0.4f); pA.Kick("squash", 3f); }
                if (t > a2 + 0.5f && t < r5) { pB.Big(0.5f); if (At(t, Round(a2 + 0.55f))) { pB.look = pA.head.position; pB.Now("mouth", 0.35f); pB.Add("HD -8; C -6", 5f, 0.5f); Mark("blow"); } if (Tick(t, a2 + 0.6f, r5, 0.14f, out int q)) Ink("puff", () => pB.head.position + V(0.12f, 0.02f, 0.18f), 0.12f, 0.5f, V(0f, 0.05f, 0.7f)); } if (At(t, Round(r5))) { pB.Now("mouth", 0f); pB.Add("", 5f); }
                if (At(t, Round(r5 + 0.7f))) { Mark("indoors"); foreach (var p in new[] { pA, pB }) { p.look = lens; p.To("duck", 9f, 0.45f); p.Big(0.2f, 1.15f).Kick("hop", 0.8f); } } if (At(t, Round(r5 + 1.25f))) { pA.To("sit", 4f, 0.5f); pB.To("sit", 4f, 0.5f); pA.look = pB.head.position; pB.look = pA.head.position; } if (At(t, Round(s3 - 0.12f))) { pA.look = pB.look = lens; Mark("bruh"); } if (At(t, Round(s3))) { Mark("score3"); foreach (var p in new[] { pA, pB }) { p.Kick("squash", -5f); p.Go("open", 0.5f, 9f, 0.8f).Go("pupil", 0.5f); } }
            }, t => { if (t < a2 + 0.5f) { One(0, t); return; } float z = S(r5 + 0.62f, r5 + 0.72f, t) * (1f - S(r5 + 1.2f, r5 + 1.5f, t)); Two(t, 0.35f + 0.9f * z); if (z > 0.3f && t < r5 + 1.1f) Shake(2.2f); });

            // two: "There is NO bucket."
            pA.Reset(); pA.Cut("sit"); pB.Reset(); pB.Cut("sit"); Away(A); var pail = Bucket(); Man(-8.95f, 0.75f, 0f, "BucketWalk", Mood.Alarmed); OnHead(pail, 1.95f * pail.transform.lossyScale.x); yield return Settle(4); float b1 = 0.36f, clang = Round(b1 + D("n3_b1") + 0.10f), r7 = clang + 0.72f; var w7 = Words("n3_r7"); float conf = Round(r7 + w7[6]), s2 = Round(r7 + w7[7]); var gb = Shades(); gb.transform.localScale = Vector3.one * 0.86f;
            yield return Shot("two", s2 + 0.85f, t =>
            {
                Say(pB, "n3_b1", t, b1); Off("n3_r7", t, r7); if (At(t, 0f)) { pB.look = V(-6.12f, 0.6f, ZB); Mark("n2"); } if (At(t, Round(b1 - 0.05f))) { pB.To("tall", 3f, 0.6f); } if (At(t, Round(b1 + 0.78f))) { pB.Kick("squash", 2f); pB.Go("tilt", 7f, 3f, 0.5f); } if (At(t, Round(b1 + 1.3f))) pB.Go("tilt", 0f);
                if (t < clang) { P.transform.SetPositionAndRotation(V(-8.85f + 0.10f * Mathf.Sin(t * 5f), 0f, Mathf.Lerp(0.75f, 2.55f, t / clang)), Quaternion.Euler(0f, 14f * Mathf.Sin(t * 3.1f), 0f)); if (Mathf.Repeat(t, 0.4f) < 1f / Fps) { Mark("Step", "snd", 0.8f); pP.Kick("squash", -2f); } if (Tick(t, 0f, clang, 0.16f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -40 0; UpArm.R 0 -30 0; S 6 6 0" : "UpArm.L 0 30 0; UpArm.R 0 40 0; S 6 -6 0", 5f, 0.5f); }
                if (At(t, clang)) { Play("Bonk", Mood.Dizzy, 0.04f); pP.Add("", 9f); pP.Kick("squash", -7f); Mark("CLANG", "snd"); pB.To("duck", 10f, 0.42f); pB.Big(0.18f, 1.2f).Kick("hop", 1.3f); var w = P.HeadPoint; Ink("boom", () => w + V(0.35f, 0.1f, 0f), 0.9f, 0.3f); Burst("star", w + V(0.4f, 0f, 0f), 7, 0.2f, 2.0f, 0.6f); } if (At(t, Round(clang + 0.3f))) Play("SitDizzy", Mood.Dizzy, 0.15f); Dizzy(t, clang + 0.4f, 99f, 0.42f);
                if (At(t, Round(clang + 0.42f))) { pB.To("sit", 4f, 0.45f); pB.look = P.HeadPoint; } if (At(t, Round(r7 + 1.0f))) { pB.look = V(-6.12f, 0.6f, ZB); pB.Go("pupil", 0.45f); } if (At(t, Round(r7 + 1.45f))) { pB.Small(); pB.To("tall", 5f, 0.45f); }
                if (At(t, conf)) { Mark("shades"); pB.Kick("squash", -4f); Ink("spark", () => gb.transform.position + V(0.05f, 0.03f, 0.1f), 0.18f, 0.4f, default, 120f); } if (At(t, s2)) { Mark("score2"); pB.Add("HD 9", 7f, 0.5f); } if (At(t, Round(s2 + 0.3f))) pB.Add("", 5f, 0.5f);
            }, t => { float k = S(conf - 0.35f, conf, t), bo = t > conf ? 0.03f * Mathf.Exp(-(t - conf) * 9f) * Mathf.Cos((t - conf) * 30f) : 0f; gb.SetActive(t > conf - 0.4f); gb.transform.position = Eyes(B) + V(0.085f, 0.026f + 0.75f * (1f - k) + bo, 0f); gb.transform.rotation = Quaternion.Euler(0f, 90f, 360f * (1f - k)); if (t < conf - 0.45f) { float z = S(clang - 0.02f, clang + 0.08f, t) * (1f - S(r7 + 0.95f, r7 + 1.05f, t)); Eye(Vector3.Lerp(V(-6.05f - 0.03f * t, 0.70f, ZB + 0.14f), V(-5.75f, 0.80f, 2.12f), z), Vector3.Lerp(V(X, 0.70f, ZB + 0.12f), V(-8f, 0.95f, 2.16f), z), 50f); if (t > clang && t < clang + 0.4f) Shake(3f); Focus(Mathf.Lerp(1.5f, 2.6f, z), 10f); } else One(1, t - conf, 8f * S(conf, conf + 0.1f, t)); });
            gb.SetActive(false); pail.SetActive(false); P.HatVisible(true); ManAway(); pP.Reset(); pB.Reset(); Pose(A, X, ZA, 90f, "Idle", Mood.Innocent); Pose(B, X, ZB, 90f, "Idle", Mood.Calm); pA.Cut("sit"); pB.Cut("sit"); pA.Big(0.35f); pB.Big(0.35f); yield return Settle(5);

            // one
            float both = Round(D("n3_r8") + 0.12f), himAt = Round(both + Words("n3_a3")[2]), r9 = both + D("n3_b2") + 0.06f; var w9 = Words("n3_r9"); float ten = Round(r9 + w9[4]); grade.active = vig.active = true;
            yield return Shot("one", r9 + D("n3_r9") + 0.40f, t =>
            {
                Off("n3_r8", t, 0.02f); Say(pA, "n3_a3", t, both); Say(pB, "n3_b2", t, both); Off("n3_r9", t, r9); if (At(t, 0f)) { pA.look = pB.look = lens; Mark("n1"); } if (At(t, 0.45f)) { pA.Go("lx", -0.9f, 6f, 0.9f); pB.Go("lx", 0.9f, 6f, 0.9f); } if (At(t, 0.8f)) { pA.Go("lx", 0f, 9f); pB.Go("lx", 0f, 9f); Sweat(pA, 0.12f, 1f); Sweat(pB, 0.12f, -1f); }
                if (At(t, Round(himAt - 0.16f))) { pA.To("@sit; H -46; E -10", 9f, 0.4f); pB.To("@sit; H -46; E -10", 9f, 0.4f); } if (At(t, himAt)) { Mark("both"); foreach (var p in new[] { pA, pB }) p.Go("pupil", 0.7f).Go("brow", 1.2f).Kick("squash", 6f); } if (t > himAt && t < ten - 0.4f) { float q = 0.01f * Mathf.Sin(t * 40f); pA.reachR = pB.head.position + V(0.12f, 0.12f + q, 0.14f); pB.reachL = pA.head.position + V(0.14f, 0.03f - q, -0.14f); } if (At(t, Round(ten - 0.4f))) { pA.reachR = pB.reachL = null; }
                if (At(t, Round(r9 + w9[1]))) { pA.Go("lx", -1f, 10f, 0.9f); pB.Go("lx", 1f, 10f, 0.9f); } if (At(t, Round(r9 + w9[3]))) { pA.look = pB.head.position; pB.look = pA.head.position; pA.Go("lx", 0f); pB.Go("lx", 0f); } if (At(t, ten)) { Mark("score1"); pA.look = pB.look = lens; foreach (var p in new[] { pA, pB }) { p.To("cheer", 6f, 0.4f); p.Kick("hop", 1.8f); } Burst("star", V(-7.2f, 0.7f, 2.2f), 9, 0.2f, 2.4f, 0.8f); } if (Tick(t, ten + 0.25f, 99f, 0.2f, out int d)) { pA.To(d % 2 == 0 ? "kick_l" : "cheer", 8f, 0.5f); pB.To(d % 2 == 0 ? "kick_r" : "cheer", 8f, 0.5f); }
            }, t => { float dk = S(0.0f, 0.3f, t) * (1f - S(himAt - 0.05f, himAt + 0.03f, t)); vig.intensity.Override(Mathf.Lerp(0.22f, 0.62f, dk)); grade.postExposure.Override(-0.9f * dk); float z = S(himAt - 0.04f, himAt + 0.08f, t) * (1f - S(ten - 0.05f, ten + 0.05f, t)); float zl = r9 + w9[2] - 0.03f; if (t > r9 && t < zl) { One(0, t - r9, 4f); return; } if (t >= zl && t < ten - 0.03f) { One(1, t - zl, 4f); return; } Two(t, 0.35f * S(0f, himAt, t) + 0.9f * z); if (t > himAt && t < himAt + 0.3f) Shake(2f); });
            vig.intensity.Override(0.22f); grade.postExposure.Override(0f);

            // "And who PAYS for the wallpaper?"
            Clean(); Man(-8.35f, 2.2f, 90f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(5); var wp = Words("n3_p1"); float who = 0.04f + D("n3_p1") + 0.10f, card = Round(who + 0.62f), not = card + 0.80f;
            yield return Shot("pays", card - 0.2f, t =>
            {
                Say(pP, "n3_p1", t, 0.04f); Say(pA, "n3_a4", t, who); Say(pB, "n3_b3", t, who + 0.03f); if (At(t, 0f)) { pP.look = lens; pP.Big(0.6f, 1.2f); pP.Go("brow", 1.4f); pP.To("S 4; C 2; UpArm.L 0 44 -6; UpArm.R 0 -44 6; LoArm.L 0 -10 -70; LoArm.R 0 10 70; Fingers.L 0 0 0; Fingers.R 0 0 0", 4f, 0.45f); pA.look = pB.look = P.HeadPoint; } if (At(t, Round(0.04f + wp[2]))) { pP.Kick("squash", 2.5f); pP.shiver = 0.6f; pP.Go("tilt", 10f, 2f, 0.5f); } if (Tick(t, 0.2f, 9f, 0.25f, out int s)) { float sd = s % 2 == 0 ? 1f : -1f; Ink("sweat", () => pP.head.position + V(0.15f, 0.12f, 0.22f * sd), 0.14f, 0.6f, V(0f, -0.4f, 0.4f * sd)); } if (At(t, Round(who - 0.35f))) { pA.look = pB.look = lens; pA.Big(0.5f); pB.Big(0.5f); }
                if (t > who - 0.06f) { pA.reachR = P.HeadPoint + V(0.42f, -0.45f, 0.12f); pB.reachL = P.HeadPoint + V(0.42f, -0.45f, -0.12f); } if (At(t, Round(who - 0.06f))) { Mark("both"); pA.Kick("squash", 4f); pB.Kick("squash", 4f); }
            }, t => { float k = S(who - 0.4f, who - 0.3f, t); Eye(Vector3.Lerp(V(-6.35f, 1.20f, 2.2f), V(-5.15f, 0.80f, 2.2f), k), Vector3.Lerp(V(-8.35f, 1.26f, 2.2f), V(-7.9f, 0.96f, 2.2f), k), Mathf.Lerp(50f - 2f * t, 50f, k)); Focus(0f); });
            pA.reachR = pB.reachL = null; pA.look = pB.look = null; float o7 = card - 0.2f;
            yield return Shot("logo", not - o7 + D("n3_a9") + 0.75f, t => { float T = t + o7; Say(pA, "n3_a9", T, Round(not)); Slam(T, card, pA, pB); if (At(T, Round(card + 0.1f))) { pP.shiver = 0f; pP.To("m_up", 4f, 0.45f); } if (At(T, Round(not - 0.12f))) { pA.look = cam.transform.position; pA.Go("ly", 0f); pA.Small(); pA.To("heart", 4f, 0.45f, -0.5f); } if (At(T, Round(not + 0.5f))) pA.Go("tilt", 12f, 4f, 0.5f); }, t => { Eye(V(-5.25f - 0.05f * t, 0.66f, 2.2f), V(-7.8f, 0.90f, 2.2f), 50f); if (t > 0.2f && t < 0.5f) Shake(2.4f); Focus(2.2f, 9f); });
            yield return Twist(3);
        }
    }
}
