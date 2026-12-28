using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>Trailer, shots 13, 14, 16, 17, 19: caught, the friend, the last spot, the inspector, one more meow.</summary>
    public static partial class ShortsStudio
    {
        static readonly Set BathS = new Set(4.85f, 3.05f, -4.05f, 0f), GalW = new Set(2.0f, 3.05f, -0.85f, 90f);
        static LinenCloset Wardrobe() => Object.FindObjectsByType<LinenCloset>(FindObjectsSortMode.None).First(c => c.transform.position.y > 1f);
        static void BathOpen() { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var c = r.bounds.center; var z = r.bounds.size; if (r.enabled && c.y > 3.0f && c.y < 4.25f && c.z < -2.55f && c.z > -5.50f && c.x < 5.98f && c.x > 3.15f && (c.z > -5.25f || c.x < 5.05f) && z.x < 2.0f && z.z < 2.4f && z.y > 0.03f && z.y < 1.4f && r.GetComponentInParent<LinenCloset>() == null && r.GetComponentInParent<PlayerCat>() == null && r.GetComponentInParent<PainterBrain>() == null && !props.Any(p => p != null && r.transform.IsChildOf(p.transform))) r.enabled = false; } }

        // 13a. For once he has won, and he dances about it. In profile: from the front his gloves hide the cat.
        static IEnumerator TDa()
        {
            Set s = HallS; Lit(s); HallOpen(); Fill(1.5f); lips = new DrawnMouth(pP); PutMan(s, -3f, 0f, -90f, "Hold", Mood.Triumph); P.transform.rotation = Quaternion.Euler(0f, s.yaw - 90f, 0f); Put(A, s, -2.4f, 0f); yield return Settle(4); Carry(A); P.body.Clips.Play("Carry", 0f, 1f, true); yield return Settle(16); pP.Feel("happy", 6f, 0.5f, true); pA.Feel("angry", 6f, 0.5f, true); pA.Now("open", 0.42f); const float v = 1.5f, x0 = -3.4f;
            yield return Take("la la la", 2.35f, t =>
            {
                float ph = (t + 1f) / BeatS, hop = Mathf.Abs(Mathf.Sin(ph * Mathf.PI)), x = x0 + v * (t + 1f); P.transform.SetPositionAndRotation(s.W(x, 0.13f * hop, 0f), Quaternion.Euler(0f, s.yaw - 78f + 10f * Mathf.Sin(ph * Mathf.PI), 0f)); P.body.Clips.Gait("Carry", 2.3f, 0.1f);
                if (Tick(t, -0.94f, 3f, BeatS, out int i)) { pP.Go("tilt", i % 2 == 0 ? 12f : -12f, 3.2f, 0.5f); pP.Add(i % 2 == 0 ? "S -9; C -5; HD -6" : "S 5; C 3; HD 4", 4f, 0.5f); pP.Kick("squash", -2.6f); Mark("Step", "snd"); Mark("la"); Note(pP.head.position + V(0.05f, 0.30f, 0.1f), i % 2 == 0 ? 0.6f : -0.6f, 0.15f); pA.Go("tilt", i % 2 == 0 ? -8f : 8f, 3f, 0.5f); }
                if (At(t, 0.9f)) { pA.look = s.W(x0 + v * 2.4f, 1.0f, 3f); pA.Go("open", 0.5f); } if (At(t, 1.85f)) { pP.look = s.W(x0 + v * 3.1f, 1.45f, 3f); }
            }, t => { float o = Mathf.Abs(Mathf.Sin((t + 1f) / BeatS * Mathf.PI)); lips.Set(0.075f + 0.02f * o, 0.030f + 0.075f * o, 0.55f, 0f, 0.4f, 0f, 0.35f); },
            t => { float x = x0 + v * (t + 1f); View(s, x + 0.2f, 1.05f, 2.6f, x + 0.2f, 1.12f, -0.6f, 44f); Through(1.82f); Focus(0f); },
            t => { float x = x0 + v * (t + 1f) + 0.28f; View(s, x, 0.95f, 2.55f, x, 1.08f, -0.6f, 41f); Through(1.82f); Focus(0f); },
            t => { float x = x0 + v * (t + 1f); View(s, x + 2.1f, 0.75f, 1.75f, x + 0.25f, 1.10f, 0f, 44f); Focus(0f); },
            t => { float x = x0 + v * (t + 1f); View(s, x + 0.3f, 1.0f, 2.3f, x + 0.25f, 1.10f, -0.6f, 48f); Through(1.56f); Focus(0f); });
        }
        const float BeatS = 60f / 128f;

        // 13b. In, shut, dust off. 14. Bordo looks at the door. Looks at the wall. Looks at the door.
        static IEnumerator TDb()
        {
            Set s = BathS; Lit(s); BathOpen(); Fill(1.45f); var c = Wardrobe(); Vector3 shelf = c.transform.position + V(0f, 0.12f, 0.01f); Pose(A, shelf.x, shelf.z, 0f, "Idle", Mood.Offended, shelf.y); pA.Cut("sit"); pA.Feel("angry", 6f, 0.5f, true); pA.Now("open", 0.5f); lips = new DrawnMouth(pP); PutMan(s, 0.30f, -0.42f, 215f, "Idle", Mood.Triumph); pP.Cut("S 6; UpArm.L 0 0 -70; UpArm.R 0 0 70; LoArm.L 0 -10 -10; LoArm.R 0 10 10; HD 4"); pP.Feel("happy", 6f, 0.5f, true); yield return Settle(16); const float shut = 0.34f; float op = 1f, vel = 0f;
            yield return Take("time-out", 1.45f, t =>
            {
                if (t < shut) { pP.reachL = c.doorR.position + c.doorR.rotation * V(0f, 0f, 0f) + V(0f, 0.75f, 0.12f); } if (At(t, shut - 0.12f)) { pP.To("S 14; C 6; UpArm.L 0 6 -84; UpArm.R 0 -6 84; HD -4", 10f, 0.5f); } if (At(t, shut)) { Mark("SHUT"); pP.reachL = null; pP.Kick("squash", 3f); Dust(c.transform.position + V(0f, 0.25f, 0.45f)); vel = 0f; }
                if (At(t, shut + 0.16f)) { pP.To("", 9f, 1f); Play("DustOff", Mood.Triumph, 0.10f, 1.25f); Mark("dust"); } if (t > shut + 0.12f) Turn(P.transform, s.yaw + 30f, 420f); if (At(t, shut + 0.55f)) { pP.Feel("proud"); pP.look = s.W(0f, 1.0f, 3f); }
            }, t => { op = 1f - S(shut - 0.13f, shut, t); float th = t > shut ? 0.05f * Mathf.Exp(-(t - shut) * 5f) * Mathf.Abs(Mathf.Sin((t - shut) * 26f)) : 0f; Doors(c, op * 0.9f + th); Smile_(1f); },
            t => { View(s, -0.15f, 1.0f, 2.45f, -0.12f, 1.12f, -1.0f, 50f); Through(1.0f); Focus(0f); if (t > shut && t < shut + 0.15f) Shake(2f); },
            t => { View(s, 0.0f, 0.95f, 2.2f, -0.18f, 1.05f, -1.0f, 46f); Through(0.8f); Focus(0f); if (t > shut && t < shut + 0.15f) Shake(2f); },
            t => { View(s, 0.45f, 0.75f, 1.9f, -0.30f, 1.0f, -1.0f, 50f); Through(0.6f); Focus(0f); if (t > shut && t < shut + 0.15f) Shake(2f); });
        }

        static IEnumerator TE()
        {
            Set s = BathS; const string Z = "Bath_Center"; const float W_ = -1.42f; Lit(s); BathOpen(); Fill(1.5f); MyPaper(); var c = Wardrobe(); float cx = s.at.x - c.transform.position.x; Vector3 shelf = c.transform.position + V(0f, 0.12f, 0.01f); Pose(A, shelf.x, shelf.z, 0f, "Idle", Mood.Offended, shelf.y); pA.Cut("sit"); pA.Feel("hope", 6f, 0.5f, true); Put(B, s, 0.10f, -0.35f, 20f); pB.Cut("sit"); pB.Feel("bored", 6f, 0.5f, true); Doors(c, 0f); yield return Settle(16); lips = new DrawnMouth(pP); lips.Off(); float th = 0f, tv = 0f;
            // beats of the scene, seconds: door 0.5, wall 1.6, door 2.45, wall 3.05, scratch 3.75, door 4.7, sigh 5.1, open 5.62, gone 6.4
            Vector3 lens = s.W(0f, 0.6f, 2.4f), wallAt = s.W(0.62f, 0.85f, W_); Vector3 closet = c.transform.position + V(0f, 0.55f, 0.4f); const float open = 6.5625f, claw = 3.75f; float bx = 0.10f, by = -0.35f;
            yield return Take("save your friend", 7.5f, t =>
            {
                if (At(t, -0.9f)) pB.look = lens; foreach (float k in new[] { 0f, 0.94f, 1.41f, 2.34f, 2.81f, 4.69f, 5.16f, 6.09f }) if (At(t, k)) { tv = 24f; Mark("thump"); } if (At(t, 0.62f)) Mark("meowJail"); if (At(t, 5.35f)) Mark("meowJail");
                if (At(t, 0.24f)) { pB.look = closet; Mark("eyes"); } if (At(t, 1.30f)) { pB.look = wallAt; Mark("eyes"); } if (At(t, 2.10f)) { pB.look = closet; Mark("eyes"); } if (At(t, 2.62f)) { pB.look = wallAt; pB.Feel("smug", 5f, 0.6f); }
                if (At(t, 3.02f)) { pB.To("", 7f, 1f); Mark("Step", "snd"); } if (t > 3.02f && t < 3.55f) { float k = S(3.02f, 3.50f, t); Trot(B, s.W(0.10f, 0.02f, -0.35f), s.W(0.50f, 0.02f, W_ + 0.52f), k * 0.995f, 1.8f, "Walk"); }
                if (At(t, 3.52f)) { Move(B, s, 0.50f, W_ + 0.36f, 180f); pB.To("up", 9f, 0.5f); pB.look = null; } if (t > 3.52f && t < 4.54f) { Move(B, s, 0.50f, W_ + 0.36f, 180f); float k = Mathf.Pow(Mathf.InverseLerp(claw, claw + 0.62f, t), 1.2f); Vector3 q = Vector3.Lerp(s.W(0.64f, 1.04f, W_ + 0.03f), s.W(0.34f, 0.44f, W_ + 0.03f), k); pB.reachR = q; if (At(t, claw)) Mark("ripSlow"); if (t >= claw && t < claw + 0.66f) { Claws3(Z + "", s.W(0.66f, 1.06f, W_), s.W(0.32f, 0.42f, W_), k, 0.17f, 0.10f); if (Tick(t, claw, claw + 0.62f, 0.09f, out int n)) Confetti(q, V(-0.1f, 0.3f, 0.9f), 4, new Color(0.26f, 0.42f, 0.36f), 0.05f); } }
                if (At(t, 4.55f)) { pB.reachR = null; pB.To("sit", 7f, 0.5f); Move(B, s, 0.40f, W_ + 0.78f, 0f); pB.look = closet; pB.Feel("bored"); } if (At(t, 4.92f)) { pB.look = lens; pB.Go("open", 0.55f); } if (At(t, 5.45f)) { pB.look = closet; Mark("eyes"); } if (At(t, 5.72f)) { pB.look = lens; pB.Go("open", 0.30f); Mark("sighCat"); pB.Kick("squash", -2.5f); }
                if (At(t, 6.08f)) { pB.look = null; pB.To("", 9f, 1f); } if (t > 6.08f && t < open - 0.12f) { Trot(B, s.W(0.40f, 0.02f, W_ + 0.78f), s.W(-0.02f, 0.02f, W_ + 0.86f), S(6.08f, open - 0.13f, t) * 0.995f, 1.8f, "Walk"); } if (At(t, open - 0.12f)) { B.transform.rotation = Quaternion.LookRotation(c.transform.position + V(0f, 0f, 0.5f) - B.transform.position); pB.Cut("stand; H -20; FR -80 0 0"); pB.look = closet; }
                if (At(t, open)) { Mark("OPEN"); pA.Feel("happy", 9f, 0.5f); pA.To("", 12f, 1f); Burst("star", c.transform.position + V(0f, 0.6f, 0.5f), 6, 0.16f, 1.6f, 0.5f); Mark("meowA"); }
                if (t > open + 0.04f) { float k = (t - open - 0.04f); Vector3 a0 = shelf, a1 = s.W(cx + 0.15f, 0.02f, 0.30f); if (k < 0.30f) { float u = k / 0.30f; A.transform.position = Vector3.Lerp(a0, a1, u) + Vector3.up * 0.55f * Mathf.Sin(Mathf.PI * u); A.transform.rotation = Quaternion.LookRotation(V(-0.25f, 0f, 1f)); A.Clips.Gait("Run", 7f, 0.03f); } else { float d = (k - 0.30f) * 6.4f; A.transform.position = a1 + V(-0.93f, 0f, 0.36f) * d; A.transform.rotation = Quaternion.LookRotation(V(-0.93f, 0f, 0.36f)); A.Clips.Gait("Run", 6.4f, 0.03f); } }
                if (At(t, open + 0.46f)) { pB.look = null; pB.To("", 12f, 1f); pB.Feel("happy"); Mark("dash"); } if (t > open + 0.46f) { float d = (t - open - 0.46f) * 6.4f; B.transform.position = s.W(-0.05f, 0.02f, W_ + 0.82f) + V(-0.90f, 0f, 0.43f) * d; B.transform.rotation = Quaternion.LookRotation(V(-0.90f, 0f, 0.43f)); B.Clips.Gait("Run", 6.4f, 0.03f); }
                StepPaper(); Flutter(1.1f, 3.07f);
            }, t => { tv += (-th * 300f - tv * 9f) / Fps; th += tv / Fps; float o = t < open ? Mathf.Clamp(0.15f + 0.36f * Mathf.Max(0f, th), 0f, 0.55f) : Out3(open, open + 0.10f, t); Doors(c, o); },
            t => { View(s, 0.02f, 0.75f, 2.6f, -0.05f, 0.92f, W_, 42f); Through(1.15f); Focus(0f); },
            t => { View(s, 0.0f, 0.62f, 2.2f, -0.02f, 0.58f, W_, 38f); Through(0.8f); Focus(0f); },
            t => { View(s, 0.05f, 0.45f, 1.9f, -0.02f, 0.70f, W_, 45f); Through(0.5f); Focus(0f); },
            t => { View(s, 0.0f, 0.62f, 2.3f, -0.05f, 0.95f, W_, 54f); Through(0.9f); Focus(0f); });
        }

        // 16. One spot left. He covers it. Three, two, one, a dark paw.
        static IEnumerator TH()
        {
            Set s = Dining; const float W_ = -2.67f; const string Z = "Dining_N"; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.2f), V(5.4f, 1.9f, 5.4f)), 3.4f); foreach (var g in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (g.enabled && g.bounds.size.x < 0.8f && g.bounds.size.y < 0.9f && Mathf.Abs(g.bounds.center.z - 4.55f) < 0.16f && g.bounds.center.y > 0.9f && g.bounds.center.y < 2.2f) g.enabled = false; Fill(1.2f); MyPaper(); lips = new DrawnMouth(pP); Vector3 spot = s.W(0.42f, 1.25f, W_); Gash(Z, spot, spot + V(0.05f, 0.1f, 0f), 0.30f, 0.5f); StepPaper(true); PutMan(s, -0.42f, W_ + 0.80f, 205f, "Idle", Mood.Angry); P.body.Hold(Tool.Roller); pP.Cut("S 2; HD 0"); pP.To("", 9f, 1f); P.body.Clips.Play("RollWall", 0f, 2.2f, true); pP.Feel("angry", 6f, 0.5f, true); Away(B); yield return Settle(10); StepPaper(true); bool healed = false; float beat = BeatS; float cut = 8f * beat;       // the last chord
            yield return Take("so close", 4.4f, t =>
            {
                if (t < 0.95f) { P.body.Clips.Play("RollWall", 0.1f, 2.4f); if (Tick(t, 0f, 0.95f, 0.24f, out int r)) Mark("roll"); Heal(spot + V(0f, 0.05f, 0f), 0.42f * S(0.05f, 0.85f, t)); } if (t > 0.88f && !healed) { healed = true; Heal(spot, 9f); Mark("done"); }
                if (At(t, 1.0f)) { P.body.Clips.Play("Idle", 0.15f); pP.To("UpArm.R 14 -52 -22; LoArm.R 0 0 96; Fingers.R 0 -80 0; UpArm.L 14 52 22; LoArm.L 0 0 -100; Fingers.L 0 60 0; S -9; C -6; HD 6; Belly -12", 5f, 0.45f); pP.Feel("happy", 6f, 0.5f); pP.Go("low", 0.30f); } if (t > 0.98f) Turn(P.transform, s.yaw - 14f, 330f); if (At(t, 1.30f)) { pP.look = s.W(0f, 1.3f, 1.4f); }
                foreach (int n in new[] { 3, 2, 1 }) if (At(t, Mathf.Round((cut - n * beat) * Fps) / Fps)) { Mark("tick" + n); pP.Kick("squash", 1.6f); pP.Go("tilt", n % 2 == 0 ? 6f : -6f, 5f, 0.6f); }
                float rise = S(cut - 1.9f * beat, cut - 0.55f * beat, t); Vector3 hook = V(0.66f, 1.55f, W_ + 0.03f), end = V(0.22f, 0.92f, W_ + 0.03f); float k = Mathf.Pow(Mathf.InverseLerp(cut, cut + 0.26f, t), 1.2f); Vector3 q = Vector3.Lerp(V(0.80f, 0.15f, W_ + 0.16f), hook, rise); if (t > cut) q = Vector3.Lerp(hook, end, k); if (t > cut - 2f * beat) { Move(B, s, q.x + 0.10f, W_ + 0.27f, 184f, q.y - 0.60f); pB.reachR = s.W(q.x, q.y, q.z); pB.Now("ik.R", 1f); if (At(t, cut - 2f * beat) || pB.At("size") < 0.1f) { pB.ground = false; pB.Cut("up"); } }
                if (At(t, Mathf.Round(cut * Fps) / Fps)) { Mark("RIPCHORD"); pP.still = true; } if (t >= cut - 0.001f) { Claws3(Z, s.W(hook.x, hook.y, W_), s.W(end.x, end.y, W_), Mathf.Max(0.05f, k), 0.17f, 0.10f); if (Tick(t, cut, cut + 0.3f, 0.05f, out int n)) Confetti(s.W(q.x, q.y, W_ + 0.06f), s.W(-0.4f, 0.4f, 1.2f) - s.at, 8, new Color(0.42f, 0.24f, 0.30f), 0.055f); }
                StepPaper(); Flutter(1.1f);
            }, t => { if (t < 0.95f) lips.Set(0.055f, 0.02f, -0.2f); else Smile_(S(0.95f, 1.2f, t)); },
            t => { float z = S(1.0f, 3.6f, t); View(s, 0.10f, 1.15f, W_ + Mathf.Lerp(3.5f, 3.35f, z), 0.08f, 1.12f, W_, 54f); Focus(0f); if (t > cut && t < cut + 0.3f) Shake(2f); },
            t => { float z = S(1.0f, 3.6f, t); View(s, 0.12f, 1.20f, W_ + Mathf.Lerp(3.0f, 2.65f, z), 0.10f, 1.22f, W_, 40f); Focus(0f); if (t > cut && t < cut + 0.3f) Shake(2f); },
            t => { float z = S(1.0f, 3.6f, t); View(s, 0.8f, 1.0f, W_ + Mathf.Lerp(2.7f, 2.4f, z), 0.08f, 1.20f, W_ + 0.2f, 43f); Focus(0f); if (t > cut && t < cut + 0.3f) Shake(2f); },
            t => { float z = S(1.0f, 3.6f, t); View(s, 0.15f, 1.12f, W_ + Mathf.Lerp(2.3f, 2.0f, z), 0.04f, 1.18f, W_, 54f); Focus(0f); }); pB.ground = true;
        }

        // 17. The inspector, in the game's own hall and with the game's own finale.
        static IEnumerator TI()
        {
            var f = Object.FindFirstObjectByType<CatsFinale>(FindObjectsInactive.Include); Set s = new Set(f.painterAt.position.x, 0f, -1.35f, 90f); Lit(s); Fill(1.5f); MyPaper(); foreach (var z in new[] { "Hall_Loop" }) for (int i = 0; i < 7; i++) { float x = -9.4f + 0.95f * i; Gash(z, V(x, 0.9f + 1.3f * Rnd(i * 1.3f), -2.32f), V(x + 0.6f, 1.6f + 0.9f * Rnd(i * 2.9f), -2.32f), 0.42f, 0.7f); Gash(z, V(x, 1.0f + 1.2f * Rnd(i * 2.3f), -0.38f), V(x + 0.6f, 1.7f + 0.8f * Rnd(i * 1.9f), -0.38f), 0.42f, 0.7f); Gash(z, V(-9.97f, 1.0f + 0.2f * i, -2.2f + 0.25f * i), V(-9.97f, 1.7f, -2.0f + 0.25f * i), 0.35f, 0.6f); } StepPaper(true); Scraps(60, i => V(-9.4f + 4.8f * Rnd(i * 1.7f), 0.02f, -2.2f + 1.7f * Rnd(i * 2.3f)), i => Vector3.zero, i => i % 3 == 0 ? Cream : new Color(0.30f, 0.29f, 0.14f), 0.09f); Flutter();
            var ins = f.inspector; ins.gameObject.SetActive(true); var it = ins.transform; Vector3 from = f.inspectorFrom.position, at = f.inspectorAt.position; it.SetPositionAndRotation(from, f.inspectorFrom.rotation); lips = new DrawnMouth(pP); Man(f.painterAt.position.x, f.painterAt.position.z, f.painterAt.eulerAngles.y, "Idle", Mood.Alarmed); P.body.Hold(Tool.Roller); pP.Cut("@m_stand; S -2"); pP.Feel("panic", 6f, 0.5f, true); Pose(A, f.catsAt[0].position.x, f.catsAt[0].position.z, f.catsAt[0].eulerAngles.y); Pose(B, f.catsAt[1].position.x, f.catsAt[1].position.z, f.catsAt[1].eulerAngles.y); Both(p => { p.Cut("sit"); p.Feel("neutral", 6f, 0.5f, true); }); yield return Settle(16); Vector3 lens = f.cam.transform.position; const float stop = 0.72f, flash = 1.40f;
            yield return Take("ruined", 4.0f, t =>
            {
                if (t < stop) { it.position = Vector3.Lerp(from, at, Mathf.InverseLerp(-0.6f, stop, t)); ins.Gait("Walk", 2f, 0.05f); if (Tick(t, -0.6f, stop, 0.36f, out int q)) Mark("Step", "snd"); } if (At(t, stop)) { it.SetPositionAndRotation(at, f.inspectorAt.rotation); ins.Play("ShakeFist", 0.10f, 1.3f, true); Mark("gaspInspector"); }
                if (At(t, -0.9f)) { pP.look = from + V(0f, 1.5f, 0f); Both(p => p.look = pP.head.position); } if (t > -0.5f && t < stop) pP.look = it.position + V(0f, 1.5f, 0f); if (At(t, 0.95f)) { pP.look = lens; pP.Feel("lie", 7f, 0.5f); Both(p => p.look = lens); }
                if (At(t, flash - 0.28f)) { pA.To("wave", 8f, 0.45f); pA.Feel("happy"); pB.To("tall", 7f, 0.5f); pB.Feel("smug"); pB.Tail("hook"); pP.To("UpArm.L 0 -30 -30; LoArm.L 0 -60 -70; UpArm.R 0 30 30; LoArm.R 0 60 70; S -4; HD -2", 8f, 0.45f); pP.Hand('L', "open").Hand('R', "open"); pP.Feel("panic", 9f, 0.5f); } if (At(t, flash)) { Mark("FLASH"); }
            }, t => { float k = S(0.9f, 1.1f, t) * (1f - S(1.12f, 1.25f, t)); if (t < 1.12f) Smile_(0.75f * k); else lips.Set(0.090f, 0.075f, -0.15f, 0f, 0.4f, 0.4f, 0f, 0.4f, 1f, 1f); },
            t => { Eye(lens, lens + f.cam.transform.forward, 44f); Focus(0f); },
            t => { Eye(V(-3.9f, 0.95f, -1.40f), V(-8f, 0.98f, -1.40f), 33f); Focus(0f); },
            t => { Eye(V(-4.05f, 0.85f, -1.36f), V(-8f, 0.80f, -1.42f), 37f); Focus(0f); },
            t => { Eye(V(-4.2f, 0.85f, -1.38f), V(-8f, 1.0f, -1.42f), 56f); Focus(0f); }); ins.gameObject.SetActive(false);
        }

        // 19. One whole piece of wallpaper in the house. He strokes it. Meow.
        static IEnumerator TJ()
        {
            Set s = Living; Stage1(); Fill(0.12f); Day(); grade.active = true; grade.postExposure.Override(-0.32f); MyPaper(); Vector3 keep = s.W(0.30f, 1.28f, WallL); var p = PanelAt(LW, keep); { var z = Zone(LW); z.ApplySabotage(0.6f, PestKind.Cat); for (int i = 0; i < p.torn.Length; i++) { var m = p.World(p.Mid(i)); Vector3 d = m - keep; if (p.live[i] && (Mathf.Abs(d.z) > 0.40f || Mathf.Abs(d.y) > 0.46f)) { p.torn[i] = true; p.count++; } } mine.Add(p); foreach (var m in p.mats) { m.SetFloat("_CleanProgress", 1f); m.SetFloat("_SabotageAmount", 1f); } } StepPaper(true); Scraps(50, i => s.W(-1.8f + 3.6f * Rnd(i * 1.7f), 0.02f, WallL + 0.2f + 1.6f * Rnd(i * 2.3f)), i => Vector3.zero, i => i % 3 == 0 ? Cream : new Color(0.17f, 0.34f, 0.30f), 0.09f); Flutter();
            PutMan(s, -0.46f, WallL + 0.78f, -44f, "Idle", Mood.Calm); pP.Cut("S 6; C 4; UpArm.R 0 -60 6; LoArm.R 0 0 14; HD 0"); pP.Feel("tender", 6f, 0.5f, true); pP.Now("low", 0.25f); pP.Hand('L', "open"); yield return Settle(16); lips = new DrawnMouth(pP); const float meow = 1.38f;
            yield return Take("the last piece", 2.5f, t =>
            {
                float st = Mathf.Sin((t + 0.2f) * 3.4f); if (t < 9f) { pP.reachL = s.W(0.22f + 0.02f * st, 1.34f + (t < meow ? 0.16f * st : pat), WallL + 0.075f); pP.palmL = (V(0f, 1f, 0f), V(-1f, 0f, 0f)); if (t < meow) pat = 0.16f * st; } if (Tick(t, -0.8f, meow, 0.92f, out int q)) Mark("stroke");
                if (At(t, -0.9f)) pP.look = keep; if (At(t, meow)) { Mark("meowB"); pP.still = true; pP.life = 0.1f; pP.Go("low", 0f, 9f).Go("open", 1f, 9f).Go("pupil", 0.3f, 9f); } if (At(t, meow + 0.36f)) { pP.look = s.W(0f, 1.42f, 1.2f); pP.Go("tilt", 0f); } if (At(t, meow + 0.72f)) { pP.Go("open", 0.03f, 1.9f, 1f); pP.Go("low", 0.30f, 1.9f, 1f); pP.Go("brow", 0.9f, 2f, 1f); pP.Go("angry", -14f, 2f, 1f); Mark("sigh"); pP.Add("HD 10; N 4; S 6", 2.2f, 0.8f); }
            }, t => { if (t < meow) Smile_(0.55f); else lips.Set(Mathf.Lerp(0.06f, 0.045f, S(meow, meow + 0.2f, t)), 0.012f, Mathf.Lerp(0.3f, -0.45f, S(meow, meow + 0.3f, t))); },
            t => { View(s, 0.15f, 1.25f, WallL + 2.55f, -0.02f, 1.27f, WallL, 40f); Focus(0f); },
            t => { View(s, 0.18f, 1.30f, WallL + 2.15f, 0.02f, 1.32f, WallL, 40f); Focus(0f); },
            t => { View(s, 0.55f, 1.27f, WallL + 1.95f, -0.17f, 1.36f, WallL + 0.55f, 42f); Focus(0f); },
            t => { View(s, 0.10f, 1.20f, WallL + 2.1f, -0.05f, 1.25f, WallL, 50f); Focus(0f); }); pP.life = 1f; pP.still = false;
        }
        // 18. The wall behind the title: two cats who have a plan for it.
        static IEnumerator TK()
        {
            Set s = Living; Stage1(); Fill(0.6f); MyPaper(); foreach (float q in new[] { 1.1f, 0.1f }) { var lm = new GameObject("TitleLamp").AddComponent<Light>(); lm.type = LightType.Point; lm.range = 4.5f; lm.intensity = q > 1f ? 2.4f : 0.7f; lm.color = new Color(1f, 0.93f, 0.80f); lm.shadows = LightShadows.None; lm.transform.position = s.W(q, 1.5f, WallL + 1.5f); props.Add(lm.gameObject); } float cx = pick == "v" ? 0.42f : 1.30f; Put(A, s, cx, WallL + 0.55f, -14f); Put(B, s, -cx, WallL + 0.55f, 14f); Both(p => { p.Cut("sit"); p.Feel("neutral", 6f, 0.5f, true); }); pB.Feel("bored", 6f, 0.5f, true); foreach (var g in new[] { new Bounds(s.W(0f, 1.0f, WallL + 0.6f), V(1.6f, 2.0f, 4.4f)) }) Clear(g, 3f); yield return Settle(16); Vector3 lens = s.W(0f, 0.9f, 1.2f), sign = s.W(0f, 1.9f, WallL + 0.2f);
            yield return Take("the title", 5.0f, t =>
            {
                if (At(t, -0.9f)) { pA.look = lens; pB.look = lens; } if (At(t, 0.02f)) { Both(p => { p.Kick("squash", -4f); p.look = sign; }); pA.Feel("happy"); Mark("ears"); } if (At(t, 1.4f)) { pA.look = pB.head.position; pB.look = lens; } if (At(t, 2.2f)) { pB.look = pA.head.position; pA.Go("tilt", -8f, 3f, 0.5f); } if (At(t, 2.62f)) { Both(p => p.look = lens); pA.Go("tilt", 0f); }
                if (At(t, 3.7f)) { pA.look = sign; pA.Feel("smug", 6f, 0.5f); } if (At(t, 4.0f)) { pB.look = sign; pB.Feel("smug", 6f, 0.5f); } if (At(t, 4.34f)) Both(p => p.To("windup", 7f, 0.5f)); if (At(t, 4.60f)) { Both(p => p.To("slam", 14f, 0.5f)); }
            }, null, t => { View(s, 0f, 0.95f, WallL + 2.7f, 0f, 1.0f, WallL, 52f); Focus(0f); }, t => { View(s, 0f, 1.0f, WallL + 3.1f, 0f, 1.10f, WallL, 41f); Focus(0f); }, t => { View(s, 0f, 0.8f, WallL + 2.9f, 0f, 1.05f, WallL, 45f); Focus(0f); });
        }
        static float pat;
    }
}
