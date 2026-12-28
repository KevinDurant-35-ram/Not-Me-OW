using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// nd, one wall twelve times (file 19_SameWall). A loop of 15.8 s: the last frame is the first one. From 2.8 to 12.6 s the camera does not move at all, only the calendar does.
    /// Lines: Tools/Shorts/shorts_takes.py. Waltz, calendar, titles: Tools/Shorts/shorts_samewall.py.
    /// </summary>
    public static partial class ShortsStudio
    {
        const string SobPose = "@m_stand; S -5; C -7; N 2; HD 3; UpArm.L 0 50 -8; UpArm.R 0 -50 8; Belly -8", SmilePose = "@m_stand; S 2; C 2; HD 4", Grin = "Stache.L 0 -24 0; Stache.R 0 24 0";
        /// <summary>Cartoon eyes that are there from the first frame of a short shot.</summary>
        static void Stare(Puppet p, float pupil, float size = 1.1f, float open = 1f, float brow = 0f) { p.Now("eyes", 1f).Now("pupil", pupil).Now("size", size).Now("open", open).Now("brow", brow); }
        /// <summary>The picture where the loop closes: first frame and last frame.</summary>
        static void LoopPose() { pP.Cut(SobPose); Stare(pP, 0.72f, 1.18f, 1f, 1.5f); pP.Now("tilt", 0f).Now("talk", 0f).Now("squash", 1f).Now("mouth", 0.85f); pP.life = 0f; }
        /// <summary>The same picture again and again, bones, paper and all.</summary>
        static IEnumerator StandStill(float seconds) { int n = Mathf.RoundToInt(seconds * Fps); for (int i = 0; i < n; i++) { if (buf != null && frame % every == 0) pipe.Write(buf, 0, buf.Length); Heads(); frame++; } yield break; }

        static IEnumerator SameWall()
        {
            Tint(B, 1.45f); Fill(1.1f); Away(A); Away(B); Set s = Living; Lit(s); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); const string W_ = "Living_W"; Func<RenovationZone, bool> wall = z => z.name.Contains(W_);
            void Fixed() { View(s, 0f, 1.16f, 2.05f, 0f, 1.16f, -1.4f, 55f); Focus(0f); }                    // one place, one lens, ten seconds
            void Face_(float push = 0f) { View(s, 0f, 1.42f, 1.36f - push, 0f, 1.40f, -0.4f, 42f); Focus(0f); NoSheets(s); }
            void Gone() { Clean(); Away(A); Away(B); ManAway(); Sweep(); P.HatVisible(true); }
            // wet eyes: a rim of tears that sits in the eye itself
            var tears = new[] { "Eye0", "Eye1" }.Select(n => { var e = SfUtil.FindDeep(P.transform, n); var g = Prim(PrimitiveType.Sphere, e, V(0f, -0.046f, 0.022f), V(0.104f, 0.066f, 0.040f), Flat(null, new Color(0.62f, 0.86f, 1f), false)); Prim(PrimitiveType.Sphere, g.transform, V(-0.22f, 0.16f, 0.40f), V(0.22f, 0.34f, 0.3f), Flat(null, Color.white, false)); return g.transform; }).ToArray();
            void Wet(float k) { foreach (var x in tears) { x.gameObject.SetActive(k > 0.02f); x.localScale = V(0.104f, 0.066f, 0.040f) * Mathf.Max(0.02f, k); } }

            // 0.0  "I did NOTHING this year." Behind him the wall is bare: this is December
            Wrecked(24, wall); PutMan(s, 0f, -0.4f, 0f, "Idle", Mood.Alarmed); yield return Settle(75); LoopPose(); Wet(1f); CutNext("gary", pP); float not = Round(1f / Fps + Words("nd_p1")[2]);
            yield return Shot("cry", 1.5f, t => { Say(pP, "nd_p1", t, 1f / Fps); if (t < 0.10f) pP.Now("mouth", 0.85f); if (At(t, 1f / Fps)) pP.life = 1f; Sob(pP, t, 0.12f, 9f, 0.13f, 0.12f); if (At(t, not)) { pP.To("@m_stand; S 4; C 4; HD -2; UpArm.L 0 30 -20; UpArm.R 0 -30 20", 6f, 0.42f); pP.Kick("squash", 3f); pP.shiver = 0.8f; } if (At(t, Round(1.10f))) { pP.life = 0f; pP.shiver = 0f; } }, t => Face_(0.05f * S(0f, 1.4f, t)));
            // 1.5  "This is Gary."
            Mark("n7_r1", "voice"); yield return Freeze(1.3f); Wet(0f);

            // one shot = one month. Between the shots the wall is hung again
            void Month() => Mark("month");
            IEnumerator Ready(bool fresh, int hits) { Gone(); if (fresh) Fresh(); if (hits > 0) Wrecked(hits, wall); yield return Settle(fresh ? 100 : 60); }

            // 2.8  JAN. "DONE!"
            yield return Ready(true, 0); PutMan(s, 0f, -0.75f, 0f, "Idle", Mood.Triumph); pP.Cut("@m_squash; HD -4; N 0"); Stare(pP, 0.6f, 1.12f, 1f, 0.8f); float peel = Round(1.13f);
            yield return Shot("jan", 1.8f, t =>
            {
                Say(pP, "nd_p2", t, 0.14f); if (At(t, 0f)) Month(); if (At(t, 0.10f)) { pP.To("@m_shock; UpArm.L 0 -56 -10; UpArm.R 0 56 10; LoArm.L 0 -14 -10; LoArm.R 0 14 10; HD 4; N 2; S 0; C 0", 9f, 0.38f); pP.Kick("hop", 1.9f).Kick("squash", 4f); Mark("ta"); for (int k = 0; k < 4; k++) { var at = s.W(-0.75f + 0.5f * k, 1.95f + 0.2f * (k % 2), -1.9f); Ink("spark", () => at, 0.26f, 0.7f, default, 90f); } }
                if (At(t, peel)) { Tear(W_, s.W(0.62f, 1.75f, -2.4f), 0.10f); Mark("peel1"); } if (At(t, Round(peel + 0.16f))) { pP.Go("lx", 0.95f, 9f, 0.9f).Go("pupil", 0.22f).Go("brow", 0.2f); pP.To("@m_up; HD 2; UpArm.L 0 10 -30; UpArm.R 0 -10 30", 6f, 0.5f); }
            }, t => Fixed());

            // 4.6  FEB. The bucket
            yield return Ready(false, 5); PutMan(s, -0.10f, -0.75f, 8f, "BucketWalk", Mood.Alarmed); var pail = Bucket(); OnHead(pail, 1.95f * pail.transform.lossyScale.x); Put(B, s, 0.55f, -0.45f, -14f); pB.Cut("sit"); Stare(pB, 0.5f, 1.05f, 0.55f); yield return Settle(6);
            yield return Shot("feb", 0.9f, t => { if (At(t, 0f)) { Month(); Mark("pail"); pP.Kick("squash", -5f); } if (Tick(t, 0f, 9f, 0.15f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -40 0; UpArm.R 0 -30 0; S 0 8 0" : "UpArm.L 0 30 0; UpArm.R 0 40 0; S 0 -8 0", 6f, 0.5f); P.transform.position = s.W(-0.10f + 0.14f * Mathf.Sin(t * 6f), 0f, -0.75f); Dizzy(t, 0f, 9f, 0.55f); if (At(t, 0.35f)) pB.look = cam.transform.position; }, t => Fixed());
            pail.SetActive(false);

            // 5.5  MAR. "MY WALL!" The line runs on into the dark
            yield return Ready(false, 5); var roll = Loot(); const float v = 2.0f; float X(float t) => -0.20f + v * t; Move(A, s, X(0f), -0.35f, -90f); Pose(A, s.W(X(0f), 0f, -0.35f).x, s.W(X(0f), 0f, -0.35f).z, s.yaw - 90f, "Idle", Mood.Smug); Stare(pA, 0.6f, 1.05f, 0.7f); PutMan(s, X(0f) - 0.80f, -0.70f, -90f, "Run", Mood.Furious); Stare(pP, 0.25f, 1.25f); yield return Settle(4);
            yield return Shot("mar", 0.8f, t => { Say(pP, "n8_p4", t, 0f); if (At(t, 0f)) { Month(); Mark("dash"); pP.look = cam.transform.position; } Move(A, s, X(t), -0.35f, -90f); A.Clips.Gait("Run", v); P.transform.SetPositionAndRotation(s.W(X(t) - 0.80f + 0.1f * t, 0f, -0.70f), Quaternion.Euler(0f, s.yaw - 90f, 0f)); Flail(t, 0f, 9f); if (Mathf.Repeat(t, 0.25f) < 1f / Fps) Mark("Step", "snd", 0.7f); }, t => { InMouth(roll, t); Fixed(); });
            roll.SetActive(false);

            // 6.3  APR. Somebody turned off the light
            yield return Ready(false, 4); Put(A, s, 0.33f, -0.10f, 0f, 0.55f); Put(B, s, -0.33f, -0.10f, 0f, 0.55f); Both(p => { p.Cut("sit"); Stare(p, 0.62f, 1.45f); }); yield return Settle(4); var back = EyeGlow(pA, pB); var vm = Flat(null, new Color(0.004f, 0.006f, 0.02f, 0.95f)); vm.renderQueue = 3150; var veil = Prim(PrimitiveType.Quad, null, Vector3.zero, V(2f, 2f, 1f), vm);
            yield return Shot("apr", 0.7f, t => { if (At(t, 0f)) { Month(); Mark("lights"); } if (At(t, 0.20f)) pA.Go("lx", -0.9f, 9f, 0.9f); if (At(t, 0.30f)) { pB.Go("lx", 0.9f, 9f, 0.9f); Mark("blinkeyes"); } }, t => { Fixed(); InLens(veil.transform, 0f, 0f, 0.5f); });
            back(); veil.SetActive(false);

            // 7.0  MAY. Down the wall, paper and all
            yield return Ready(true, 0); void Hang(PlayerCat c, float side, float up) => c.transform.SetPositionAndRotation(s.W(side, up, -2.22f), Quaternion.Euler(0f, s.yaw + 180f, 0f)); Put(A, s, 0.64f, -2.22f, 180f, 1.6f); Put(B, s, 0.02f, -2.22f, 180f, 1.75f); Both(p => p.Cut("cheer")); Vector3 cat0 = A.transform.localScale, cat1 = B.transform.localScale; A.transform.localScale = cat0 * 1.45f; B.transform.localScale = cat1 * 1.45f; for (int i = 0; i < 3; i++) Tear(W_, s.W(i % 2 == 0 ? 0.64f : 0.02f, 2.1f, -2.4f), 0.05f); yield return Settle(2);
            yield return Shot("may", 0.6f, t => { if (At(t, 0f)) { Month(); Mark("slidedown"); } float d = 1.9f * t; Hang(A, 0.64f, Mathf.Max(0.02f, 1.55f - d)); Hang(B, 0.02f, Mathf.Max(0.02f, 1.72f - d)); if (Tick(t, 0f, 9f, 0.067f, out int i)) { float q = i % 2 == 0 ? 0.64f : 0.02f; Tear(W_, s.W(q, Mathf.Max(0.2f, 2.1f - d), -2.4f), 0.045f); } }, t => Fixed());

            A.transform.localScale = cat0; B.transform.localScale = cat1;

            // 7.6  JUN. The slipper
            yield return Ready(false, 3); PutMan(s, 0.26f, -0.60f, 0f, "Idle", Mood.Furious); pP.Cut("@m_hips; UpArm.R 0 30 24; LoArm.R 0 30 40; S -6; HD 8"); Stare(pP, 0.35f, 1.15f); pP.Now("angry", 18f); var slip = SlipperProp(); yield return Settle(4);
            yield return Shot("jun", 0.5f, t => { if (At(t, 0f)) { Month(); Mark("shoe"); pP.To("@m_stomp; S 8; HD -4; UpArm.R 0 50 40; LoArm.R 0 24 20", 6f, 0.4f); pP.Kick("squash", 3f); } }, t => { slip.transform.position = Vector3.Lerp(pP.Bone("Hand.R").position, pP.Bone("Fingers.R").position, 0.8f) + Vector3.up * 0.12f; Fixed(); slip.transform.rotation = Quaternion.LookRotation(Vector3.down + cam.transform.right * 0.25f, -cam.transform.forward + cam.transform.right * 0.25f); slip.transform.localScale = Vector3.one * 1.35f; });
            slip.SetActive(false);

            // 8.1  JUL. Holidays
            yield return Ready(false, 5); var box = Group("Crate", s.W(0f, 0f, -0.15f), s.yaw); Prim(PrimitiveType.Cube, box.transform, V(0f, 0.22f, 0f), V(1.25f, 0.44f, 0.46f), Toon(new Color(0.50f, 0.33f, 0.21f))); foreach (float y in new[] { 0.10f, 0.34f }) Prim(PrimitiveType.Cube, box.transform, V(0f, y, 0.01f), V(1.29f, 0.15f, 0.47f), Toon(new Color(0.63f, 0.43f, 0.27f))); Put(A, s, 0.30f, -0.12f, 0f, 0.45f); Put(B, s, -0.30f, -0.12f, 0f, 0.45f); Both(p => p.Cut("sit")); var ga = Shades(); var gb = Shades(); ga.transform.localScale = gb.transform.localScale = Vector3.one * 0.86f; yield return Settle(4);
            yield return Shot("jul", 0.5f, t => { if (At(t, 0f)) { Month(); Mark("shades"); } if (At(t, 0.10f)) Both(p => p.Add("HD 12; N 4", 8f, 0.5f)); if (At(t, 0.30f)) Both(p => p.Add("", 7f)); }, t => { foreach (var (g, c, p) in new[] { (ga, A, pA), (gb, B, pB) }) { g.transform.position = Eyes(c) + c.transform.forward * 0.085f + Vector3.up * 0.026f; g.transform.rotation = c.transform.rotation; } Fixed(); });
            ga.SetActive(false); gb.SetActive(false); box.SetActive(false);

            // 8.6  AUG. He does it himself
            yield return Ready(true, 5); PutMan(s, 0f, -1.75f, 155f, "Tantrum", Mood.Happy); yield return Settle(3);
            yield return Shot("aug", 0.4f, t => { if (At(t, 0f)) { Month(); Mark("rip"); } if (Tick(t, 0f, 9f, 0.10f, out int i)) { pP.Add(i % 2 == 0 ? "UpArm.L 0 -96 -30; UpArm.R 0 40 40; S 0 10 0; HD 0 12 0" : "UpArm.L 0 -40 -40; UpArm.R 0 96 30; S 0 -10 0; HD 0 -12 0", 8f, 0.5f); Tear(W_, s.W(i % 2 == 0 ? 0.45f : -0.45f, 1.7f, -2.4f), 0.10f); var at = s.W(0.72f * (i % 2 * 2 - 1), 1.75f, -1.9f); Ink("boom", () => at, 0.34f, 0.2f); } }, t => Fixed());

            // 9.0  SEP. If you cannot beat them
            yield return Ready(false, 4); PutMan(s, 0f, -0.55f, 0f, "Idle", Mood.Innocent); var ears = PaperEars(pP); foreach (var q in ears.GetComponentsInChildren<Renderer>()) if (q.sharedMaterial.GetTexture("_BaseMap") == Look("T_Kids_Fresh")) { q.sharedMaterial.SetTexture("_BaseMap", Look("T_Living_Fresh")); q.sharedMaterial.SetTextureScale("_BaseMap", new Vector2(0.22f, 0.15f)); q.sharedMaterial.SetTextureOffset("_BaseMap", new Vector2(0.07f, 0.665f)); } P.HatVisible(false); pP.Cut("m_tiptoe"); Stare(pP, 0.72f, 1.22f, 1f, 1.3f); pP.Now("tilt", 4f); yield return Settle(3);
            yield return Shot("sep", 0.4f, t => { if (At(t, 0f)) { Month(); Mark("ears"); pP.Go("tilt", 14f, 4f, 0.45f); pP.Kick("squash", 2.5f); } }, t => Fixed());
            ears.SetActive(false);

            // 9.4  OCT. Snow, indoors
            yield return Ready(false, 3); PutMan(s, 0f, -0.75f, 0f, "Idle", Mood.Confused); pP.Cut("@m_stand; S -4; HD -10; UpArm.L 0 20 -34; UpArm.R 0 -20 34; LoArm.L 0 -10 -50; LoArm.R 0 10 50"); Stare(pP, 0.45f, 1.15f, 1f, 1.2f); pP.Now("ly", 0.8f); Scraps(90, i => s.W(-1.2f + 2.4f * Mathf.Repeat(i * 0.618f, 1f), 0.5f + 2.3f * Mathf.Repeat(i * 0.377f, 1f), -1.7f + 2.2f * Mathf.Repeat(i * 0.271f, 1f)), i => V(0f, -0.6f, 0f), i => i % 3 == 0 ? Snowy : i % 3 == 1 ? new Color(0.55f, 0.72f, 0.64f) : new Color(0.24f, 0.42f, 0.40f), 0.075f); yield return Settle(3);
            yield return Shot("oct", 0.4f, t => { if (At(t, 0f)) { Month(); Mark("snow"); } }, t => { Flutter(0.9f); Fixed(); });

            // 9.8  NOV. He sits
            yield return Ready(false, 2); PutMan(s, 0f, -0.70f, 0f, "SitDizzy", Mood.Calm); yield return Settle(14); Stare(pP, 0.6f, 1.1f, 0.6f, 1.3f); pP.Now("ly", -0.6f);
            yield return Shot("nov", 0.4f, t => { if (At(t, 0f)) { Month(); Mark("sitdown"); pP.Kick("squash", -4f); pP.Add("HD 16", 12f, 0.8f); } }, t => Fixed());

            // 10.2  DEC. "TWELVE walls!"
            yield return Ready(false, 24); PutMan(s, 0f, -0.75f, 0f, "Idle", Mood.Calm); string Count(int l, int q) => "@m_stand; S 6; C 4; HD 8; UpArm.L 0 -4 -34; UpArm.R 0 4 34; LoArm.L 0 -24 -58; LoArm.R 0 24 58; Fingers.L 0 " + l + " 0; Fingers.R 0 " + -q + " 0"; pP.Cut(Count(0, 0)); Stare(pP, 0.55f, 1.1f, 0.9f, 0.9f); pP.Now("ly", -0.7f); yield return Settle(4); float tw = Round(0.98f);
            yield return Shot("dec", 2.4f, t =>
            {
                Say(pP, "nd_p3", t, tw); if (At(t, 0f)) Month(); if (Tick(t, 0.10f, 0.90f, 0.16f, out int i)) { Mark("count1"); pP.To(Count(i % 2 == 0 ? 95 : 0, i % 2 == 1 ? 95 : 0), 9f, 0.5f); pP.Go("lx", i % 2 == 0 ? -0.8f : 0.8f, 9f, 0.9f); pP.Kick("squash", 1.5f); }
                if (At(t, Round(tw - 0.06f))) { pP.Go("lx", 0f); pP.Add(Grin, 6f, 0.5f); pP.To("@m_stand; S 3; C 2; HD 6; UpArm.L 0 -10 -36; UpArm.R 0 10 36; LoArm.L 0 -20 -60; LoArm.R 0 20 60; Fingers.L 0 0 0; Fingers.R 0 0 0", 6f, 0.42f); pP.Go("ly", 0f).Go("open", 1f).Go("size", 1.22f).Go("pupil", 0.76f).Go("brow", 1.6f); pP.Kick("hop", 1.0f); P.body.Face.mood = Mood.Happy; Mark("twelve"); } if (At(t, Round(tw + 0.75f))) pP.Go("tilt", 6f, 3f, 0.6f);
            }, t => { Fixed(); NoSheets(s); });
            // 12.6  nothing. Not a sound, not a hair
            Mark("SILENCE"); yield return StandStill(0.4f);

            // 13.0  "ONE wall. Twelve times."
            Gone(); Put(B, s, 0f, 0.15f); pB.Cut("sit"); Stare(pB, 0.55f, 1.05f, 0.62f); yield return Settle(5); float b1 = 0.07f, gap = Round(b1 + Words("nd_b1")[1] + 0.34f);
            yield return Shot("bordo", 2.0f, t => { Say(pB, "nd_b1", t, b1); if (At(t, 0f)) { Mark("BORDO"); pB.life = 0.4f; pB.Go("ly", 0.15f); } if (At(t, gap)) pB.Go("open", 0.05f, 2.4f, 1f); if (At(t, Round(gap + 0.42f))) pB.Go("open", 0.62f, 2.4f, 1f); if (At(t, 1.80f)) pB.Go("open", 0.3f, 3f, 1f); }, t => { View(s, 0f, 0.60f, 1.30f - 0.04f * t, 0f, 0.60f, 0f, 36f); Focus(0f); NoSheets(s); });

            // 15.0  the smile goes, the air comes in, and it is January again
            Gone(); PutMan(s, 0f, -0.4f, 0f, "Idle", Mood.Alarmed); yield return Settle(20); pP.Cut(SmilePose); pP.Add(Grin, 30f, 1f); Stare(pP, 0.70f, 1.10f, 1f, 1.0f); pP.Now("wide", 0.9f).Now("mouth", 0.16f); const float End = 0.8f;
            yield return Shot("loop", End, t =>
            {
                if (At(t, 0f)) Mark("smile"); if (At(t, 0.16f)) { pP.Add("", 2.6f, 1f); pP.Go("wide", 0f, 3f, 1f).Go("mouth", 0.05f, 4f, 1f).Go("pupil", 0.4f, 4f, 1f); pP.To("@m_stand; S 8; C 6; HD 5", 3.5f, 0.8f); } if (At(t, 0.40f)) { Mark("inhale"); pP.To(SobPose, 4.5f, 0.9f); pP.Go("mouth", 0.85f, 4f, 1f).Go("pupil", 0.72f, 5f, 1f).Go("size", 1.18f, 5f, 1f).Go("brow", 1.5f, 5f, 1f); }
                pP.life = 1f - S(0.2f, 0.7f, t); Wet(S(0.12f, 0.6f, t)); if (t > End - 1.5f / Fps) LoopPose();
            }, t => Face_());
        }
    }
}
