using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// "This is Gary", parts two and three: n4 Gary fights back (slipper, time-out in the linen closet, the friend pulls you out), n5 your best friend (blame him, he remembers).
    /// Everything here exists in the game; only the acting is staged. Lines: Tools/Shorts/shorts_takes.py, graphics: Tools/Shorts/shorts_stories.py.
    /// </summary>
    public static partial class ShortsStudio
    {
        /// <summary>A place to act: the origin on the floor and the yaw of somebody who looks into the camera. Side = right on the screen, near = towards the camera.</summary>
        struct Set
        {
            public Vector3 at; public float yaw; public Set(float x, float y, float z, float yaw) { at = new Vector3(x, y, z); this.yaw = yaw; }
            public Vector3 W(float side, float up, float near) => at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-side, up, near);
        }
        static readonly Set Living = new Set(-7.5f, 0f, 2.2f, 90f), Dining = new Set(-0.3f, 0f, 1.95f, 180f), Study = new Set(7.25f, 3.04f, 2.7f, 126f), Closet = new Set(3.62f, 0f, -4.72f, 0f);
        static void Put(PlayerCat c, Set s, float side, float near = 0f, float turn = 0f, float up = 0.02f) { Pose(c, 0f, 0f, 0f); c.Teleport(s.W(side, up, near), Quaternion.Euler(0f, s.yaw + turn, 0f)); }
        static void Move(PlayerCat c, Set s, float side, float near = 0f, float turn = 0f, float up = 0.02f) => c.transform.SetPositionAndRotation(s.W(side, up, near), Quaternion.Euler(0f, s.yaw + turn, 0f));
        static void PutMan(Set s, float side, float near, float turn = 0f, string clip = "Idle", Mood mood = Mood.Calm) { var p = s.W(side, 0f, near); Man(p.x, p.z, s.yaw + turn, clip, mood, Tool.None, p.y); }
        static void View(Set s, float side, float up, float near, float ls, float lu, float ln, float fov, float roll = 0f) => Eye(s.W(side, up, near), s.W(ls, lu, ln), fov, roll);
        static void Lit(Set s) => HouseLamps.Focus = s.W(0f, 0.4f, 0f);
        static GameObject SlipperProp()
        {
            var g = new GameObject("FilmSlipper"); props.Add(g); var felt = Toon(new Color(0.75f, 0.22f, 0.20f)); var sole = Toon(new Color(0.93f, 0.84f, 0.66f));
            Prim(PrimitiveType.Sphere, g.transform, Vector3.zero, V(0.17f, 0.045f, 0.38f), sole); Prim(PrimitiveType.Sphere, g.transform, V(0f, 0.035f, 0.075f), V(0.18f, 0.13f, 0.22f), felt); Prim(PrimitiveType.Sphere, g.transform, V(0f, 0.105f, 0.10f), Vector3.one * 0.055f, sole); return g;
        }
        /// <summary>The doors of the linen closet, by hand: 0 shut, 1 wide open.</summary>
        static void Doors(LinenCloset c, float open) { c.enabled = false; float a = 105f * open; c.doorL.localRotation = Quaternion.Euler(0f, -a, 0f); c.doorR.localRotation = Quaternion.Euler(0f, a, 0f); }
        static void Weep(float t, float from, float to) { if (Tick(t, from, to, 0.34f, out int s)) { float sd = s % 2 == 0 ? 1f : -1f; Ink("sweat", () => pP.head.position + cam.transform.right * (0.2f * sd) + Vector3.up * 0.12f - cam.transform.forward * 0.1f, 0.13f, 0.6f, cam.transform.right * (0.3f * sd) + Vector3.down * 0.5f); pP.Kick("squash", -1.2f); } }

        // ================================================================== n4. Gary fights back
        static IEnumerator Gary2()
        {
            Tint(B, 1.4f); Fill(1.5f); Away(A); Away(B); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); Wrecked(16); yield return Settle(60);
            var cold = SlipperProp(); Lit(Living); PutMan(Living, 0f, -0.9f, 0f, "Idle", Mood.Furious); pP.Cut("@m_hips; UpArm.R 0 30 24; LoArm.R 0 30 40; S -10; HD 10"); pP.Big(0.35f, 1.15f); yield return Settle(4);
            yield return Shot("cold", 0.60f, t => { if (At(t, 0f)) { Mark("throw"); pP.To("@m_stomp; S 16; HD -6; UpArm.R 0 40 60; LoArm.R 0 10 0", 9f, 0.45f); pP.Kick("squash", 3f); pP.look = cam.transform.position; } if (At(t, 0.40f)) Mark("smack"); }, t => { float k = Mathf.Clamp01(t / 0.42f); View(Living, 0f, 1.12f, 2.1f, 0f, 1.10f, -0.5f, 56f, 6f - 12f * k); Vector3 from = pP.Bone("Hand.R").position, to = cam.transform.position + cam.transform.forward * 0.24f; cold.transform.position = Vector3.Lerp(from, to, k * k); cold.transform.rotation = cam.transform.rotation * Quaternion.Euler(-90f + 1080f * (1f - k), 0f, 14f); if (t > 0.40f) Shake(5f); Focus(0f); });
            cold.SetActive(false); pP.Reset(); PutMan(Living, 0f, -0.45f, 0f, "Idle", Mood.Furious); pP.Cut("m_stomp"); yield return Settle(10); CutNext("gary", pP); var w1 = Words("n4_r1"); float again = Round(0.05f + w1[3]);
            yield return Shot("gary", 0.05f + D("n4_r1") + 0.02f, t =>
            {
                Off("n4_r1", t, 0.05f); P.transform.rotation = Quaternion.Euler(0f, Living.yaw + Mathf.Lerp(-200f, 0f, Out3(0f, 0.40f, t)), 0f); if (At(t, 0f)) Mark("spin"); if (At(t, 0.28f)) { pP.To("m_hips", 5f, 0.4f, -0.5f); pP.Kick("squash", 3f); pP.look = cam.transform.position; pP.Go("angry", 14f); }
                if (Tick(t, 0.75f, 9f, 0.17f, out int f)) { pP.Go("tilt", f % 2 == 0 ? 2f : -2f, 9f, 0.6f); Mark("tapfoot"); } if (At(t, again)) { pP.To("m_stomp", 8f, 0.4f); pP.Kick("squash", -4f); pP.Go("angry", 20f); Mark("stomp1"); Ink("vein", () => pP.head.position + V(0.3f, 0.42f, -0.26f), 0.28f, 1.5f); }
            }, t => { float z = 1f - S(again - 0.03f, again + 0.09f, t); View(Living, 0f, 1.20f + 0.16f * z, 2.12f - 1.02f * z, 0f, 1.20f + 0.16f * z, -0.45f, 50f); if (t > again && t < again + 0.3f) Shake(2f); Focus(0f); });
            yield return Freeze(0.75f); Clean();

            // "Gary has had ENOUGH of you." In the study, with two very calm cats
            Lit(Study); PutMan(Study, 0f, -0.75f, 0f, "Tantrum", Mood.Furious); Put(A, Study, 0.30f); Put(B, Study, -0.26f); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(16); var w2 = Words("n4_r2"); float en = Round(0.04f + w2[3]), p1 = Round(0.04f + D("n4_r2") + 0.04f), who = p1 + D("n4_p1") + 0.10f;
            yield return Shot("enough", who, t =>
            {
                Off("n4_r2", t, 0.04f); Say(pP, "n4_p1", t, p1); if (Tick(t, 0f, 9f, 0.27f, out int i)) { Mark("Stomp", "snd"); pP.Kick("squash", -2f); pA.Kick("hop", 0.55f); pB.Kick("hop", 0.55f); if (t < p1 - 0.2f) { pA.To(i % 2 == 0 ? "lick" : "lick2", 6f, 0.7f); } }
                if (At(t, 0f)) { pB.look = Study.W(-0.4f, 0.8f, 2f); } if (At(t, Round(p1 - 0.12f))) { Play("Idle", Mood.Furious, 0.1f); pP.To("m_shock", 7f, 0.4f); pP.look = Study.W(0f, 0.3f, 0.1f); pP.Go("angry", 18f); } if (At(t, Round(p1 + 0.25f))) { foreach (var p in new[] { pA, pB }) { p.look = cam.transform.position; p.Big(0.5f); p.To("sit", 5f, 0.45f); } } if (At(t, Round(p1 + 0.75f))) { pA.Go("lx", -0.9f, 9f, 0.9f); pB.Go("lx", 0.9f, 9f, 0.9f); Sweat(pA, 0.12f, 1f); }
            }, t => { float k = S(p1 - 0.05f, p1 + 0.1f, t); View(Study, 0f, 0.82f + 0.1f * k, 2.12f - 0.25f * k, 0f, 0.98f, -0.3f, 56f - 5f * k); if (t > p1 && t < p1 + 0.4f) Shake(1.6f); Focus(0f); });
            Clean(); Away(A); Away(B);

            // "So now he's got a SLIPPER!"
            var slip = SlipperProp(); var hand = pP.Bone("Hand.R"); Lit(Living); PutMan(Living, 0f, -0.45f, 0f, "Idle", Mood.Furious); pP.Cut("m_hips"); yield return Settle(8); var w3 = Words("n4_r3"); float shoe = Round(0.04f + w3[5]); CutNext("slipper", pP, slip);
            void Hold() { slip.transform.position = Vector3.Lerp(hand.position, pP.Bone("Fingers.R").position, 0.8f) + Vector3.up * 0.10f; slip.transform.rotation = Quaternion.LookRotation(Vector3.up + cam.transform.right * -0.25f, -cam.transform.forward); }
            yield return Shot("slipper", 0.04f + D("n4_r3") + 0.04f, t => { Off("n4_r3", t, 0.04f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Go("angry", 10f); } if (At(t, 0.5f)) { pP.To("m_tiptoe", 4f, 0.5f); pP.Go("tilt", 8f, 3f); pP.look = Living.W(-0.3f, 0.3f, 0f); } if (At(t, Round(shoe - 0.14f))) { pP.look = cam.transform.position; pP.Go("tilt", 0f); pP.To("@m_hips; UpArm.R 0 30 24; LoArm.R 0 30 40; S -6; HD 8", 7f, 0.36f, -0.6f); } if (At(t, shoe)) { Mark("shoe"); pP.Big(0.45f, 1.1f); pP.Kick("squash", 4f); Ink("spark", () => slip.transform.position + V(0.12f, 0.12f, 0f), 0.3f, 0.6f, default, 90f); } }, t => { slip.SetActive(t > shoe - 0.12f); Hold(); View(Living, -0.16f, 0.42f, 1.85f - 0.05f * t, -0.18f, 1.34f, -0.45f, 58f); Focus(0f); });
            yield return Freeze(0.70f); Clean(); Fresh();

            // two slippers, one cat
            const float v = 2.6f; Vector3 h0 = V(-7.4f, 0.02f, -1.5f); HouseLamps.Focus = V(-6f, 0.4f, -1.4f); Man(h0.x - 2.6f, -1.25f, 90f, "Run", Mood.Furious); Pose(A, h0.x, h0.z, 90f, "Idle", Mood.Smug); Pose(B, h0.x - 0.35f, -0.98f, 90f, "Idle", Mood.Smug); var slip2 = SlipperProp(); slip2.SetActive(false); yield return Settle(6); float miss = 0.40f, a1 = 0.52f, bonk = Round(a1 + D("n4_a1") + 0.10f), a2 = bonk + 0.10f; bool worn = false;
            yield return Shot("throw", a2 + D("n4_a2") + 0.12f, t =>
            {
                float x = h0.x + v * t; Say(pA, "n4_a1", t, a1); Say(pA, "n4_a2", t, a2); Move(A, new Set(x, 0f, -1.5f, 90f), 0f); Move(B, new Set(x - 0.35f, 0f, -0.98f, 90f), 0f); A.Clips.Gait("Run", v); B.Clips.Gait("Run", v); P.transform.SetPositionAndRotation(V(x - 2.35f, 0f, -1.25f), Quaternion.Euler(0f, 90f, 0f)); Flail(t, 0f, 9f); HouseLamps.Focus = V(x, 0.4f, -1.4f); if (Mathf.Repeat(t, 0.25f) < 1f / Fps) Mark("Step", "snd", 0.6f);
                if (At(t, 0f)) { pA.Big(0.6f); pB.Big(0.5f); Mark("throw"); } if (At(t, Round(miss))) { pA.Kick("squash", -5f); Mark("miss"); } if (At(t, Round(a1 - 0.03f))) { pA.Go("open", 0.55f); pA.Go("tilt", 10f, 4f, 0.5f); } if (At(t, Round(bonk - 0.32f))) Mark("throw"); if (At(t, bonk)) { worn = true; Mark("slap"); pA.Kick("squash", -8f); pA.Go("open", 1f).Go("pupil", 0.2f).Go("size", 1.2f).Go("tilt", 0f); var w = pA.head.position; Ink("boom", () => pA.head.position + V(0.1f, 0.1f, 0f), 0.5f, 0.2f); Burst("star", w + V(v * 0.15f, 0.1f, 0f), 5, 0.14f, 1.6f, 0.5f); pB.look = pA.head.position; } if (At(t, Round(a2 + 0.12f))) { pA.Go("open", 0.45f).Go("angry", 14f).Go("pupil", 0.5f); }
            }, t =>
            {
                float x = h0.x + v * t; Eye(V(x + 1.62f, 0.50f, -1.27f), V(x - 1f, 0.72f, -1.27f), 58f, 3f * Mathf.Sin(t * 6f)); Shake(0.8f); Focus(0f);
                // the first one flies over the ears and past the camera, the second one arrives
                float k = t / 0.56f; slip.SetActive(k < 1f); slip.transform.position = Vector3.Lerp(V(x - 2.0f, 1.5f, -1.2f), V(x + 1.7f, 0.92f, -1.38f), k) + Vector3.up * 0.25f * Mathf.Sin(k * Mathf.PI); slip.transform.rotation = Quaternion.Euler(900f * t, 90f, 0f);
                float q = Mathf.InverseLerp(bonk - 0.34f, bonk, t); slip2.SetActive(q > 0f); if (worn) { slip2.transform.position = pA.head.position + pA.head.rotation * Vector3.zero + V(0.02f, 0.185f, 0f); slip2.transform.rotation = Quaternion.Euler(-8f, 60f, pA.At("tilt")); } else { slip2.transform.position = Vector3.Lerp(V(x - 2.0f, 1.5f, -1.2f), pA.head.position + V(0f, 0.19f, 0f), q) + Vector3.up * 0.4f * Mathf.Sin(q * Mathf.PI); slip2.transform.rotation = Quaternion.Euler(720f * q - 8f, 60f, 0f); }
            });
            slip2.SetActive(false); slip.SetActive(false); Clean();

            // "And if he CATCHES you?" "GOTCHA!"
            Pose(A, h0.x, h0.z, 90f, "Idle", Mood.Alarmed); Away(B); Man(h0.x - 1.5f, -1.4f, 90f, "Run", Mood.Triumph); yield return Settle(5); var w4 = Words("n4_r4"); float ca = Round(0.04f + w4[3]);
            yield return Shot("catches", 0.04f + D("n4_r4") + 0.03f, t => { float x = h0.x + 2.2f * t, near = Mathf.Lerp(1.6f, 0.62f, S(0f, ca + 0.3f, t)); Off("n4_r4", t, 0.04f); Move(A, new Set(x, 0f, -1.42f, 90f), 0f); A.Clips.Gait("Run", 3.2f); P.transform.SetPositionAndRotation(V(x - near, 0f, -1.42f), Quaternion.Euler(0f, 90f, 0f)); P.body.Face.lookAt = A.Mid; HouseLamps.Focus = V(x, 0.4f, -1.4f); if (At(t, 0f)) { pA.Big(0.35f, 1.1f); pP.Go("angry", 14f); pP.Add("UpArm.L 0 -30 -50; UpArm.R 0 30 50; LoArm.L 0 -30 -20; LoArm.R 0 30 20; S 10", 3f, 0.6f); } if (At(t, ca)) { pA.Go("lx", 0f).Go("ly", 0.95f, 8f, 0.8f).Go("pupil", 0.16f).Go("size", 1.25f); Mark("uhoh"); Sweat(pA, 0.12f, 1f); } if (Mathf.Repeat(t, 0.25f) < 1f / Fps) Mark("Step", "snd", 0.7f); }, t => { float x = h0.x + 2.2f * t; Eye(V(x + 1.45f, 0.44f, -1.36f), V(x - 0.8f, 0.80f, -1.42f), 60f - 5f * S(ca, ca + 0.4f, t), -4f); Shake(1f); Focus(0f); });
            Clean(); Lit(Living); PutMan(Living, -0.42f, -0.25f, -90f, "Hold", Mood.Triumph); Put(A, Living, 0f, 0.3f); yield return Settle(3); Carry(A); yield return Settle(10); pA.Big(0.2f, 1.2f);
            yield return Shot("gotcha", D("n4_p2") + 0.42f, t => { Say(pP, "n4_p2", t, 0.05f); if (At(t, 0f)) { Mark("Grab", "snd"); Mark("gotcha"); pP.Kick("squash", 3f); pP.look = cam.transform.position; pP.Go("brow", 0.8f); pA.look = cam.transform.position; } if (Tick(t, 0f, 9f, 0.13f, out int h)) pA.Add(h % 2 == 0 ? "BL -40 40 0; BR 20 10 0" : "BR -40 40 0; BL 20 10 0", 7f, 0.5f); if (At(t, 0.7f)) { pA.Go("lx", 0.8f, 9f, 0.9f); Sweat(pA, 0.12f, 1f); } }, t => { View(Living, -0.20f, 1.16f, 2.05f - 0.14f * Out3(0f, 0.2f, t), -0.20f, 1.12f, -0.25f, 54f); if (t < 0.3f) Shake(2.4f); Focus(0f); });
            if (A.Held) A.ResetForRound(true); Clean();

            // "TIME... OUT."
            var closet = Object.FindObjectsByType<LinenCloset>(FindObjectsSortMode.None).First(c => c.transform.position.y < 1f); Doors(closet, 1f); Clear(new Bounds(Closet.W(0f, 0.8f, 1.2f), V(2.0f, 1.7f, 1.9f)), 2f); Lit(Closet); Fill(1.9f); Vector3 shelf = closet.transform.position + V(0f, 0.12f, 0.12f); Pose(A, shelf.x, shelf.z, 0f, "Idle", Mood.Alarmed, shelf.y); A.transform.localScale *= 0.92f; pA.Cut("sit"); pA.Big(0.3f, 1.1f); PutMan(Closet, -0.92f, 0.42f, -30f, "Idle", Mood.Triumph); pP.Cut("m_hips"); yield return Settle(10); var w5 = Words("n4_r5"); float shut = Round(0.04f + w5[1] + 0.02f), p3 = 0.04f + D("n4_r5") + 0.16f, a3 = p3 + D("n4_p3") + 0.14f, thump = 0f, tv = 0f;
            yield return Shot("timeout", a3 + D("n4_a3") + 0.14f, t =>
            {
                Off("n4_r5", t, 0.04f); Say(pP, "n4_p3", t, p3); Say(pA, "n4_a3", t, a3); if (At(t, 0f)) { pA.look = cam.transform.position; } if (At(t, Round(shut - 0.16f))) { pP.To("@m_stand; UpArm.L 0 0 -60; LoArm.L 0 -20 -10", 8f, 0.45f); } if (At(t, shut)) { Mark("closet"); tv = 26f; pP.Kick("squash", 3f); var w = Closet.W(0f, 0.2f, 0.25f); Burst("puff", w, 6, 0.24f, 1.5f, 0.45f); }
                if (At(t, Round(p3 - 0.12f))) { Play("DustOff", Mood.Triumph, 0.12f, 1.1f); pP.To(""); pP.look = cam.transform.position; } if (At(t, Round(p3 + 1.0f))) { pP.look = null; pP.To("m_hips", 4f, 0.45f); pP.Go("tilt", -8f, 2f, 0.6f); } if (t > shut + 0.5f && Tick(t, shut + 0.5f, a3 - 0.1f, 0.62f, out int k)) { tv = 20f; Mark("thump"); } if (At(t, Round(a3 - 0.18f))) { Mark("creak"); pA.look = Closet.W(0.02f, 0.52f, 1.42f); pA.Go("open", 0.5f).Go("pupil", 0.5f).Go("size", 1f); pA.To("tall", 4f, 0.5f); }
            }, t => { float open = t < shut ? 1f - S(shut - 0.14f, shut, t) : 0.26f * S(a3 - 0.2f, a3 - 0.02f, t); tv += (-thump * 260f - tv * 9f) / Fps; thump += tv / Fps; Doors(closet, open + Mathf.Abs(thump) * 0.05f); float z = S(a3 - 0.22f, a3 - 0.05f, t); View(Closet, Mathf.Lerp(-0.56f, 0.02f, z), Mathf.Lerp(1.0f, 0.52f, z), Mathf.Lerp(2.15f, 1.42f, z), Mathf.Lerp(-0.50f, 0f, z), Mathf.Lerp(1.16f, 0.44f, z), -0.2f, Mathf.Lerp(65f, 46f, z)); if (t > shut && t < shut + 0.3f) Shake(2.8f); Focus(0f); });
            ManAway(); pP.Reset();

            // "But this is CO-OP!" "You called?"
            Put(B, Closet, -1.6f, 0.75f, 90f); pB.Cut("stand"); yield return Settle(4); var w6 = Words("n4_r6"); float coop = Round(0.04f + w6[3]), b1 = 0.04f + D("n4_r6") + 0.06f; var gb = Shades(); gb.transform.localScale = Vector3.one * 0.86f;
            yield return Shot("coop", b1 + D("n4_b1") + 0.12f, t =>
            {
                Off("n4_r6", t, 0.04f); Say(pB, "n4_b1", t, b1); Doors(closet, 0.10f); float k = Out3(coop - 0.18f, coop + 0.05f, t); Move(B, Closet, Mathf.Lerp(-1.7f, 0f, k), 0.75f, Mathf.Lerp(-90f, 0f, S(coop - 0.04f, coop + 0.10f, t))); if (At(t, Round(coop - 0.18f))) Mark("slidein"); if (At(t, coop)) { pB.To("sit", 7f, 0.4f); pB.Kick("squash", -5f); Mark("hero"); var w = Closet.W(-0.2f, 0.08f, 0.8f); Burst("puff", w, 6, 0.2f, 1.6f, 0.45f); pB.look = cam.transform.position; } if (At(t, Round(b1 + 0.1f))) { pB.Go("tilt", 9f, 4f, 0.5f); }
            }, t => { gb.transform.position = Eyes(B) + B.transform.forward * 0.085f + Vector3.up * 0.026f; gb.transform.rotation = B.transform.rotation; View(Closet, 0f, 0.42f, 2.12f - 0.04f * t, 0f, 0.56f, 0.6f, 47f - 3f * S(coop, coop + 0.1f, t)); Focus(1.35f, 6f); });
            gb.SetActive(false); pB.Reset();

            // "So your friend pulls you out..."
            Move(B, Closet, -0.42f, 0.42f, 150f); pB.Cut("up"); pA.Reset(); pA.Cut("sit"); pA.Big(0.4f); Pose(A, shelf.x, shelf.z, 0f, "Idle", Mood.Alarmed, shelf.y); var sock = new GameObject("Sock"); props.Add(sock); { var wool = Toon(new Color(0.86f, 0.32f, 0.30f)); var pale = Toon(new Color(0.95f, 0.92f, 0.84f)); Prim(PrimitiveType.Capsule, sock.transform, V(0f, 0.05f, 0f), V(0.12f, 0.09f, 0.12f), wool); Prim(PrimitiveType.Sphere, sock.transform, V(0.04f, 0.16f, 0f), V(0.09f, 0.12f, 0.09f), pale); Prim(PrimitiveType.Cylinder, sock.transform, V(0f, -0.02f, 0f), V(0.135f, 0.022f, 0.135f), pale); } yield return Settle(5);
            var w7 = Words("n4_r7"); float outAt = Round(0.04f + w7[5] - 0.02f), doIt = Round(0.04f + w7[6] + 0.02f);
            yield return Shot("pull", doIt, t =>
            {
                Off("n4_r7", t, 0.04f); if (At(t, 0f)) { pB.look = A.Mid; } if (t < outAt) { pB.reachR = Closet.W(-0.04f, 0.42f, 0.02f) + V(0f, 0.02f * Mathf.Sin(t * 50f), 0f); if (Tick(t, 0.1f, outAt, 0.26f, out int i)) { pB.Kick("squash", 3f); Mark("tug"); } }
                if (At(t, outAt)) { Mark("popout"); pB.reachR = null; pB.To("cheer", 7f, 0.45f); pA.To("@up; FL -120 0 0 -50 0; FR -120 0 0 50 0; BL -30 20 0; BR -30 20 0", 9f, 0.45f); pA.Go("pupil", 0.25f).Go("size", 1.15f); var w = Closet.W(0f, 0.45f, 0.2f); Burst("star", w, 7, 0.17f, 2.0f, 0.5f); Burst("puff", w, 5, 0.24f, 1.6f, 0.4f); } if (t > outAt) { float q = t - outAt; A.transform.position = shelf + V(0.10f * q, 1.6f * q - 2.6f * q * q, 2.2f * q); pA.ground = true; }
            }, t => { Doors(closet, t < outAt ? 0.14f + 0.05f * Mathf.Sin(t * 40f) : 0.14f + 0.9f * S(outAt - 0.02f, outAt + 0.08f, t)); sock.transform.position = pA.head.position + V(0f, 0.13f, 0f); sock.transform.rotation = Quaternion.Euler(0f, 20f, -14f); View(Closet, 0f, 0.66f, 2.05f, -0.05f, 0.62f, 0f, 54f); if (t > outAt) Shake(2f); Focus(0f); });
            sock.SetActive(false); Clean(); A.transform.localScale = B.transform.localScale; Fresh(); Fill(1.5f);

            // "...and you do it all AGAIN!"
            Lit(Living); Free(A, -9.60f, 1.70f, -90f); Free(B, -9.60f, 2.62f, -90f); yield return Settle(10); pa.Next.pawHeld = pb.Next.pawHeld = true; yield return Settle(3); Mark("DROP"); float all = D("n4_r7") - (doIt - 0.04f), a4 = all + 0.04f;
            yield return Shot("again", a4 + D("n4_a4") + 0.10f, t => { Off("n4_a4", t, a4); Shred(t, "Living_W", LW0, LW1, 0.06f, 0.1f); if (Tick(t, 0f, 9f, 0.17f, out int i)) { pA.Add(i % 2 == 0 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); pB.Add(i % 2 == 1 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); var at = V(-9.5f, 0.6f + 0.7f * Mathf.PerlinNoise(i * 2.3f, 1f), i % 2 == 0 ? 1.7f : 2.6f); Ink(i % 2 == 0 ? "boom" : "puff", () => at, 0.4f, 0.24f); } }, t => { Eye(V(-7.5f + 0.1f * t, 0.6f, 2.16f), V(-9.8f, 1.05f, 2.16f), 62f, 5f - 6f * t); Shake(1.5f); Focus(0f); });
            pa.Next.pawHeld = pb.Next.pawHeld = false; Away(A); Away(B); Wrecked(16, z => z.name.Contains("Living")); PutMan(Living, 0f, -0.1f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); yield return Settle(16);
            yield return Shot("notagain", D("n4_p4") + 0.10f, t => { Say(pP, "n4_p4", t, 0.02f); if (At(t, 0f)) { pP.To("@m_shock; HD 6; N 4; S 0; C 0", 8f, 0.36f); pP.Big(0.18f, 1.5f).Kick("hop", 1.5f); pP.look = cam.transform.position; Mark("nope"); } if (At(t, 0.45f)) pP.shiver = 1.6f; Weep(t, 0.4f, 9f); }, t => { View(Living, 0f, 1.40f, 1.75f - 0.35f * S(0.3f, 1.2f, t), 0f, 1.38f, -0.1f, 50f, 3f * Mathf.Sin(t * 5f)); Shake(1.4f); Focus(0f); });
            Clean(); PutMan(Living, 0f, -1.25f, 0f, "Despair", Mood.Alarmed); Put(A, Living, 0.24f); Put(B, Living, -0.24f); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(6); float name = Round(0.05f + Words("n4_s1")[1]), sorry = name + 0.92f;
            yield return Shot("logo", sorry + D("n4_s2") + 0.40f, t => { Off("n4_s1", t, 0.05f); Off("n4_s2", t, sorry); Slam(t, name, pA, pB); Weep(t, 0f, 9f); if (At(t, Round(sorry - 0.05f))) foreach (var p in new[] { pA, pB }) { p.Go("ly", 0f); p.look = P.HeadPoint; } if (At(t, Round(sorry + 0.6f))) { pA.look = pB.look = cam.transform.position; pA.Small(); pB.Small(); pA.To("shrug", 5f, 0.42f, -0.5f); pB.To("shrug", 5f, 0.42f, -0.5f); } }, t => { View(Living, 0f, 0.66f, 2.25f + 0.04f * t, 0f, 0.90f, -0.3f, 50f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(2.2f, 9f); });
            yield return Twist(4);
        }

        // ================================================================== n5. Your best friend
        static IEnumerator Gary3()
        {
            Tint(B, 1.5f); Fill(2.0f); ManAway(); Away(B); Clear(new Bounds(Dining.W(0f, 0.7f, 0.9f), V(3.0f, 1.6f, 2.6f)), 3f); Clear(new Bounds(Dining.W(0f, 0.5f, -0.9f), V(3.6f, 1.2f, 1.7f)), 1.0f); Lit(Dining); Put(A, Dining, 0f, 0f, 180f); pA.Cut("sit"); yield return Settle(20);
            Put(A, Dining, 0.12f, 0.1f); pA.Cut("sit"); pA.Big(0.7f, 1.15f); yield return Settle(3);
            yield return Shot("cold", D("n5_a2") + 0.08f, t => { Say(pA, "n5_a2", t, 0.02f); if (At(t, 0f)) { Mark("cold"); pA.To("@sit; C 0 -6 -16; HD 4 -8 0; E -8", 11f, 0.3f); pA.Go("brow", 1.3f).Kick("squash", 6f); pA.look = cam.transform.position; } pA.reachR = Dining.W(-0.34f, 0.42f, 0.95f); }, t => { View(Dining, 0f, 0.50f, 1.42f - 0.16f * Out3(0f, 0.12f, t), 0.02f, 0.52f, 0f, 48f, -5f); Shake(2f); Focus(0f); });
            Clean(); Put(A, Dining, 0f, 0f, 180f); pA.Cut("sit"); yield return Settle(3); float you = Round(0.05f + Words("n5_r1")[2] - 0.05f); CutNext("you", pA);
            yield return Shot("you", 0.05f + D("n5_r1") + 0.02f, t => { Off("n5_r1", t, 0.05f); Move(A, Dining, 0f, 0f, Mathf.Lerp(180f, 0f, Out3(0.18f, 0.42f, t))); if (At(t, 0.16f)) { Mark("spin"); pA.Kick("hop", 1.1f); pA.look = cam.transform.position; } if (At(t, 0.38f)) { pA.Big(0.55f, 1.05f); pA.Go("open", 0.55f, 12f, 0.8f); pA.Kick("squash", 4f); } if (At(t, you)) { Mark("popup"); pA.To("heart", 6f, 0.4f); pA.Go("tilt", 9f, 4f, 0.45f); } }, t => { View(Dining, 0f, 0.52f, 1.56f, 0f, 0.56f, 0f, 45f - 2f * t); Focus(1.5f, 6f); });
            yield return Freeze(0.60f);

            // "And THIS is your best friend."
            pA.To("sit"); pA.Go("tilt", 0f); Put(A, Dining, 0.26f); Put(B, Dining, -1.7f, 0f, 90f); pB.Cut("sit"); yield return Settle(4); var w2 = Words("n5_r2"); float th = Round(0.04f + w2[1]); CutNext("friend", pB);
            yield return Shot("friend", 0.04f + D("n5_r2") + 0.02f, t => { Off("n5_r2", t, 0.04f); float k = Out3(th - 0.12f, th + 0.14f, t); Move(B, Dining, Mathf.Lerp(-1.7f, -0.10f, k), 0.18f, Mathf.Lerp(-90f, 0f, S(th, th + 0.16f, t))); Move(A, Dining, Mathf.Lerp(0f, 0.36f, k), -0.1f); if (At(t, Round(th - 0.12f))) Mark("slidein"); if (At(t, Round(th + 0.12f))) { pB.Kick("squash", -5f); pB.look = cam.transform.position; pB.Big(0.5f); pB.Go("open", 0.6f); pA.look = pB.head.position; Mark("pop1"); } if (At(t, Round(0.04f + w2[4]))) { pA.reachR = pB.head.position + Dining.W(0.1f, 0f, -0.05f) - Dining.at; pB.To("heart", 5f, 0.42f); } if (Tick(t, 0.04f + w2[4], 9f, 0.18f, out int i)) Ink("heart", () => (pA.head.position + pB.head.position) * 0.5f + Vector3.up * 0.3f, 0.15f, 0.8f, V((i % 2 - 0.5f) * 0.5f, 0.6f, 0f)); }, t => { View(Dining, 0f, 0.56f, 1.72f, 0f, 0.58f, 0f, 47f - 2f * t); Focus(1.6f, 7f); });
            yield return Freeze(0.62f); pA.reachR = null;
            yield return Shot("charmed", D("n5_b1") + 0.10f, t => { Say(pB, "n5_b1", t, 0.03f); if (At(t, 0f)) { pB.Small(); pB.Add("HD 16; N 8", 6f, 0.5f); } if (At(t, 0.35f)) pB.Add("", 5f); }, t => { View(Dining, -0.10f, 0.52f, 1.42f, -0.10f, 0.54f, 0.18f, 42f); Focus(1.2f, 5f); });

            // "Step one! Do something TERRIBLE."
            Clean(); Put(A, Dining, 0.26f); Put(B, Dining, -0.25f, 0.12f); pA.Cut("sit"); pB.Cut("lick"); var w3 = Words("n5_r3"); float ter = Round(0.04f + w3[4]); yield return Settle(4);
            yield return Shot("terrible", 0.04f + D("n5_r3") + 0.34f, t =>
            {
                Off("n5_r3", t, 0.04f); if (At(t, 0f)) { Mark("step1"); pA.look = cam.transform.position; pA.Big(0.6f); } if (Tick(t, 0f, ter, 0.22f, out int i)) pB.To(i % 2 == 0 ? "lick" : "lick2", 6f, 0.7f); if (At(t, Round(ter - 0.42f))) { pA.Go("open", 0.45f); pA.look = pB.head.position; } if (At(t, Round(ter - 0.2f))) { pA.To("windup", 7f, 0.45f); Mark("shing"); }
                if (t >= ter && t < ter + 0.55f && Mathf.Repeat(t, 0.1f) < 1f / Fps) { var w = Dining.W(-0.9f + 1.8f * Mathf.Repeat(t * 3.1f, 1f), 1.1f + 0.9f * Mathf.Repeat(t * 2.3f, 1f), -2.6f); foreach (var z in RenovationZone.All) if (z.name.Contains("Dining")) z.ApplySabotage(0.10f, PestKind.Cat); Mark("claw"); Ink("boom", () => w, 0.8f, 0.2f); } if (At(t, ter)) { Mark("terrible"); pA.To("slam", 9f, 0.4f); pA.Go("open", 1f).Go("pupil", 0.7f); pB.To("shock", 8f, 0.4f); pB.Big(0.2f, 1.2f).Kick("hop", 1.4f); pB.look = Dining.W(0f, 1.4f, -2f); }
            }, t => { View(Dining, 0f, 0.74f, 1.95f, 0f, 0.86f, -0.3f, 53f - 3f * S(ter - 0.3f, ter, t)); if (t > ter) Shake(3f); Focus(0f); });
            Wrecked(16, z => z.name.Contains("Dining")); yield return Settle(30);

            // "Step two. Sit down and look INNOCENT."
            var w4 = Words("n5_r4"); float sit = Round(0.04f + w4[2]), inn = Round(0.04f + w4[6]), a1 = 0.04f + D("n5_r4") + 0.06f; var halo = Halo(A); halo.SetActive(false); pA.Reset(); pA.Cut("cheer"); pA.Big(0.6f); pB.Reset(); pB.Cut("sit"); pB.Big(0.35f); float ringUp = 1f;
            yield return Shot("innocent", a1 + D("n5_a1") + 0.12f, t =>
            {
                Off("n5_r4", t, 0.04f); Say(pA, "n5_a1", t, a1); if (At(t, 0f)) { Mark("step2"); pB.look = Dining.W(0.2f, 1.2f, -2f); pA.look = Dining.W(0.8f, 1f, -1f); } if (Tick(t, 0f, 9f, 0.38f, out int st)) { Mark("Stomp", "snd", 0.7f); pA.Kick("hop", 0.4f); pB.Kick("hop", 0.4f); } if (At(t, sit)) { pA.To("sit", 7f, 0.4f); pA.Kick("squash", -6f); Mark("plop"); pA.look = cam.transform.position; } if (At(t, Round(0.04f + w4[3] + 0.2f))) { pB.look = pA.head.position; } if (At(t, inn)) { pA.To("pray", 5f, 0.45f); pA.Go("pupil", 0.8f, 5f).Go("size", 1.3f, 4f, 0.4f).Go("brow", 1.6f); Mark("cute"); } if (Tick(t, inn, 9f, 0.14f, out int i)) { float a = i * 2.4f; var at = A.Mid + Dining.W(0.36f * Mathf.Cos(a), 0.18f + 0.36f * Mathf.Sin(a), 0.05f) - Dining.at; Ink("spark", () => at, 0.11f, 0.5f, V(0f, 0.25f, 0f), 90f); } if (At(t, Round(inn + 0.45f))) { pB.look = cam.transform.position; pB.Go("open", 0.5f); }
            }, t => { ringUp = Mathf.Lerp(0.9f, 0.27f, Out3(inn, inn + 0.3f, t)); halo.SetActive(t > inn); halo.transform.position = pA.head.position + Vector3.up * ringUp; halo.transform.rotation = Quaternion.Euler(10f, t * 60f, 4f); float z = S(inn - 0.05f, inn + 0.1f, t); View(Dining, 0.18f * z, 0.64f, 1.86f - 0.22f * z, 0.18f * z, 0.68f, 0f, 48f - 2f * z); Focus(0f); });
            halo.SetActive(false);

            // "Which one of you did THIS?!" "Step three!" "HIM!"
            pA.Go("size", 1f).Go("brow", 0f); pA.To("sit"); pA.look = pB.look = null; PutMan(Dining, 0f, -0.85f, 0f, "Idle", Mood.Furious); pP.Cut("m_stomp"); yield return Settle(5); var wp = Words("n5_p1"); float p1 = 0.06f, r5 = p1 + D("n5_p1") + 0.05f, a2 = Round(r5 + D("n5_r5") + 0.05f), p2 = a2 + D("n5_a2") + 0.05f;
            yield return Shot("which", p2, t =>
            {
                Say(pP, "n5_p1", t, p1); Off("n5_r5", t, r5); Say(pA, "n5_a2", t, a2); if (At(t, 0f)) { Mark("THUD", "snd"); pP.Go("angry", 18f); foreach (var p in new[] { pA, pB }) { p.look = cam.transform.position; p.Go("pupil", 0.22f).Go("open", 1f).Kick("hop", 1.3f); } pP.look = pA.head.position; } if (At(t, Round(p1 + wp[3]))) { pP.To("@m_hips; S 9; HD 4; N 6", 3f, 0.6f); pP.look = pB.head.position; Sweat(pA, 0.12f, 1f); } if (At(t, Round(p1 + wp[4]))) pP.look = pA.head.position; if (At(t, Round(r5))) { Mark("step3"); pA.Go("lx", -0.95f, 9f, 0.9f); } if (At(t, Round(r5 + 0.35f))) { pA.Go("lx", 0f, 9f, 0.9f); pA.Go("open", 0.5f); }
                if (At(t, Round(a2 - 0.04f))) { Mark("point"); pA.To("point_l", 9f, 0.32f); pA.Go("open", 1f).Go("pupil", 0.7f).Go("brow", 1.2f).Kick("squash", 5f); pA.look = pP.head.position; } if (t > a2 - 0.04f) pA.reachR = pB.head.position + Dining.W(0.16f, 0.05f, 0.1f) - Dining.at; if (At(t, Round(a2 + 0.16f))) { pB.To("shock", 9f, 0.36f); pB.Go("size", 1.25f).Kick("hop", 1.6f); pB.look = pA.head.position; }
            }, t => { float z = S(a2 - 0.05f, a2 + 0.05f, t); View(Dining, 0f, 0.80f, 1.95f - 0.12f * z, 0f, 0.96f - 0.04f * z, -0.3f, 56f - 4f * z); if (t < 0.3f) Shake(2.6f); if (z > 0f) Shake(1.4f); Focus(0f); });
            pA.reachR = null;
            pP.Reset(); PutMan(Dining, -0.2f, -0.3f, 0f, "Idle", Mood.Furious); pP.Cut("m_stand"); Away(A); Away(B); yield return Settle(4);
            yield return Shot("you2", D("n5_p2") + 0.08f, t => { Say(pP, "n5_p2", t, 0.02f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Go("angry", 22f); pP.To("@m_stand; UpArm.R 0 34 60; LoArm.R 0 10 6; Fingers.R 0 0 0; S 8", 10f, 0.4f); pP.Kick("squash", 4f); Mark("you2"); } }, t => { View(Dining, -0.2f, 1.02f, 1.30f - 0.12f * Out3(0f, 0.15f, t), -0.2f, 1.32f, -0.3f, 56f, -5f); Shake(2.2f); Focus(0f); });

            // "I TRUSTED you!" ... "And off he goes." "FRIENDSHIP!"
            Clean(); PutMan(Dining, -0.55f, -0.55f, -90f, "Hold", Mood.Triumph); Put(A, Dining, 0.30f, 0.30f); Put(B, Dining, -0.1f, 0f); pA.Cut("sit"); yield return Settle(3); Carry(B); yield return Settle(10); pB.Big(0.2f, 1.2f); pA.Big(0.6f); float b2 = 0.05f, r6 = b2 + D("n5_b2") + 0.05f, r7 = Round(r6 + D("n5_r6") + 0.04f); Vector3 m0 = P.transform.position; var side = Dining.W(-2.2f, 0f, -0.55f) - Dining.W(-0.55f, 0f, -0.55f);
            yield return Shot("trusted", r7 + D("n5_r7") + 0.25f, t =>
            {
                Say(pB, "n5_b2", t, b2); Off("n5_r6", t, r6); Off("n5_r7", t, r7); if (At(t, 0f)) { Mark("Grab", "snd"); Mark("betrayal2"); pB.look = cam.transform.position; pA.look = cam.transform.position; pA.Go("open", 0.5f); } if (Tick(t, 0f, r7, 0.13f, out int h)) pB.Add(h % 2 == 0 ? "BL -40 40 0; BR 20 10 0" : "BR -40 40 0; BL 20 10 0", 7f, 0.5f);
                if (At(t, Round(r6))) { Play("Carry", Mood.Triumph, 0.12f, 1f); pA.look = null; } if (t > r6) { float k = (t - r6) / 1.5f; P.transform.position = m0 + side * k; Turn(P.transform, Dining.yaw + 90f, 420f); if (Mathf.Repeat(t, 0.36f) < 1f / Fps) Mark("Step", "snd", 0.8f); } if (Tick(t, r6 + 0.1f, r7, 0.2f, out int w)) pA.To(w % 2 == 0 ? "wave" : "wave2", 6f, 0.5f);
                if (At(t, r7)) { Mark("friendship"); pA.look = cam.transform.position; pA.To("cheer", 7f, 0.4f); pA.Go("open", 1f).Go("pupil", 0.8f).Kick("hop", 1.6f); } if (Tick(t, r7, 9f, 0.07f, out int q)) { float a = q * 2.3f; Ink(q % 3 == 0 ? "star" : "heart", () => pA.head.position + Vector3.up * 0.1f, 0.18f, 0.8f, V(1.3f * Mathf.Cos(a), 0.9f + 0.5f * Mathf.Sin(a), 0f)); }
            }, t => { float z = S(r7 - 0.05f, r7 + 0.07f, t); float y = S(r6 + 0.25f, r6 + 0.85f, t); View(Dining, Mathf.Lerp(-0.14f, 0.26f, y), 0.80f - 0.2f * y, 2.02f - 0.24f * y, Mathf.Lerp(-0.14f, 0.26f, y), 0.90f - 0.24f * y, -0.2f, 60f - 6f * y - 4f * z); if (t < 0.25f) Shake(2f); Focus(0f); });
            if (B.Held) B.ResetForRound(true); Clean(); Away(A); ManAway();

            // "But careful... He REMEMBERS."
            var closet = Object.FindObjectsByType<LinenCloset>(FindObjectsSortMode.None).First(c => c.transform.position.y < 1f); Clear(new Bounds(Closet.W(0f, 0.8f, 1.2f), V(2.0f, 1.7f, 1.9f)), 2f); Lit(Closet); Fill(1.1f); Vector3 shelf = closet.transform.position + V(0f, 0.12f, 0.14f); Pose(B, shelf.x, shelf.z, 0f, "Idle", Mood.Angry, shelf.y); pB.Cut("sit"); pB.Big(0.3f, 1.15f); pB.Go("open", 0.42f).Go("angry", 16f); pB.life = 0f; Doors(closet, 0.05f); yield return Settle(6); var w8 = Words("n5_r8"); float rem = Round(0.04f + w8[3]); grade.active = vig.active = true;
            yield return Shot("remembers", 0.04f + D("n5_r8") + 0.30f, t => { Off("n5_r8", t, 0.04f); if (At(t, 0.05f)) Mark("creak"); if (At(t, rem)) { Mark("remembers"); pB.Go("pupil", 0.18f, 7f, 0.6f).Go("open", 0.6f); pB.look = cam.transform.position; } if (At(t, Round(rem + 0.45f))) pB.Go("tilt", 12f, 2.5f, 0.6f); }, t => { Doors(closet, 0.05f + 0.30f * S(0.05f, rem, t)); vig.intensity.Override(0.55f); vig.color.Override(Color.black); grade.postExposure.Override(-0.9f); View(Closet, 0f, 0.52f, 1.95f - 0.55f * S(0.1f, rem + 0.1f, t), 0f, 0.46f, -0.2f, 44f - 4f * S(rem, rem + 0.1f, t)); Focus(0f); });
            vig.intensity.Override(0.22f); grade.postExposure.Override(0f); Clean(); Fill(1.6f); Fresh();

            // five minutes later
            Lit(Dining); Put(A, Dining, 0.40f, -0.45f, 180f); Put(B, Dining, -0.26f, 0.05f); pA.Cut("windup"); pB.Cut("sit"); PutMan(Dining, -0.12f, -1.15f, -10f, "Idle", Mood.Furious); pP.Cut("m_stomp"); yield return Settle(20); foreach (var z in RenovationZone.All) if (z.name.Contains("Dining")) for (int i = 0; i < 5; i++) z.ApplySabotage(0.06f, PestKind.Cat); yield return Settle(8); float b3 = 0.24f, a3 = b3 + D("n5_b3") + 0.10f;
            yield return Shot("later", a3 + D("n5_a3") + 0.10f, t =>
            {
                Say(pB, "n5_b3", t, b3); Say(pA, "n5_a3", t, a3); if (At(t, 0f)) { Mark("later"); pP.look = pA.head.position; pB.look = cam.transform.position; pB.Go("brow", 1.2f); pP.Go("angry", 16f); } if (Tick(t, 0f, b3 + 0.35f, 0.12f, out int i)) { pA.Cut(i % 2 == 0 ? "windup" : "slam"); Mark("claw"); } if (At(t, Round(b3 + 0.2f))) { pB.To("point_l", 6f, 0.45f); } if (t > b3 + 0.2f && t < a3 + 0.5f) pB.reachL = pA.head.position + Dining.W(-0.24f, 0f, 0.12f) - Dining.at; if (At(t, Round(b3 + 0.45f))) { pA.life = 0f; Mark("freeze"); pA.Big(0.3f, 1.1f); }
                if (t > a3 - 0.12f) Move(A, Dining, 0.40f - 0.12f * S(a3 - 0.12f, a3 + 0.2f, t), -0.45f + 0.4f * S(a3 - 0.12f, a3 + 0.2f, t), Mathf.Lerp(180f, 0f, S(a3 - 0.12f, a3 + 0.10f, t))); if (At(t, Round(a3 - 0.02f))) { pA.life = 1f; pA.To("shock", 8f, 0.36f); pA.look = pB.head.position; pA.Go("pupil", 0.2f).Go("size", 1.25f); } if (At(t, Round(a3 + 0.54f))) { pA.look = cam.transform.position; pA.Kick("hop", 1.6f); } if (At(t, Round(a3 + 0.6f))) { pB.reachL = null; pB.To("lick", 5f, 0.6f); pB.look = null; }
            }, t => { View(Dining, 0.02f, 0.78f, 1.96f, 0.02f, 0.88f, -0.4f, 56f - 3f * S(a3, a3 + 0.15f, t)); if (t > a3 + 0.5f) Shake(1.4f); Focus(0f); });
            pB.reachL = null; Clean(); PutMan(Dining, 0.62f, -0.55f, 90f, "Hold", Mood.Triumph); Put(A, Dining, 0.1f, 0f); Put(B, Dining, -0.22f, 0.25f); pB.Cut("sit"); yield return Settle(3); Carry(A); yield return Settle(10); pA.Big(0.2f, 1.25f); pB.Big(0.5f); pB.Go("open", 0.5f);
            yield return Shot("bye", D("n5_b4") + 0.16f, t => { Say(pB, "n5_b4", t, 0.05f); if (At(t, 0f)) { Mark("Grab", "snd"); pB.look = cam.transform.position; pA.look = cam.transform.position; } if (Tick(t, 0f, 9f, 0.18f, out int w)) pB.To(w % 2 == 0 ? "wave" : "wave2", 6f, 0.5f); if (Tick(t, 0f, 9f, 0.13f, out int h)) pA.Add(h % 2 == 0 ? "BL -40 40 0; BR 20 10 0" : "BR -40 40 0; BL 20 10 0", 7f, 0.5f); }, t => { View(Dining, 0.16f, 0.80f, 2.04f - 0.05f * t, 0.16f, 0.88f, -0.2f, 60f); Focus(0f); });
            if (A.Held) A.ResetForRound(true); Clean(); ManAway(); Put(B, Dining, 0f, 0f); pB.Cut("sit"); Away(A); yield return Settle(6); float name = Round(0.05f + Words("n5_s1")[1]), wise = name + 0.92f; var halo2 = Halo(B); halo2.SetActive(false);
            yield return Shot("logo", wise + D("n5_s2") + 0.35f, t => { Off("n5_s1", t, 0.05f); Off("n5_s2", t, wise); Slam(t, name, pB); if (At(t, Round(wise - 0.05f))) { pB.Go("ly", 0f); pB.look = cam.transform.position; pB.To("pray", 4f, 0.45f); pB.Go("pupil", 0.75f); Mark("wink"); } if (At(t, Round(wise + 0.95f))) { pB.Small(); pB.To("tall", 4f, 0.45f); } }, t => { halo2.SetActive(t > wise - 0.05f && t < wise + 0.95f); halo2.transform.position = pB.head.position + Vector3.up * Mathf.Lerp(0.8f, 0.27f, Out3(wise - 0.05f, wise + 0.25f, t)); halo2.transform.rotation = Quaternion.Euler(10f, t * 60f, 4f); View(Dining, 0f, 0.56f, 1.80f, 0f, 0.72f, 0f, 48f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(1.7f, 7f); });
            yield return Twist(5);
        }
    }
}
