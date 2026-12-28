using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>Trailer, shots 1 to 6: the promise and the clock. Stage: the living room, wall Living_W. side = right on the screen, near = towards the camera; the wall is at near -2.47.</summary>
    public static partial class ShortsStudio
    {
        const float WallL = -2.47f; const string LW = "Living_W";
        const string Hips = "@m_hips", Proud_ = "UpArm.L 14 52 22; UpArm.R 14 -52 -22; LoArm.L 0 0 -100; LoArm.R 0 0 100; Fingers.L 0 60 0; Fingers.R 0 -60 0; S -13; C -8; N 6; HD 6; Belly -14";
        static DrawnMouth lips; static void Lips0() { if (lips == null || pP.Bone("Mouth").Find("x") == null) lips = new DrawnMouth(pP); }
        static void Smile_(float k) => lips.Set(Mathf.Lerp(0.050f, 0.105f, k), Mathf.Lerp(0.010f, 0.034f, k), Mathf.Lerp(-0.12f, 0.62f, k), 0f, 0.6f * k, 0f, 0f);
        static void Stage1(bool clean = true) { Set s = Living; Lit(s); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.4f, 1.3f, 2.8f)), 3.4f); NoFan(); lips = new DrawnMouth(pP); lips.Off(); pP.Bone("Mouth").localScale = Vector3.one; }
        static void NoFan() { }
        // ---- the game's own torn paper, but exactly where the director wants it: cells of a wall are switched by hand, the shader and the layers under it are the game's
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        static readonly System.Collections.Generic.HashSet<Panel> mine = new System.Collections.Generic.HashSet<Panel>();
        static object WorkOf(string zone) => ((IDictionary)typeof(Wreckage).GetField("works", Any).GetValue(Wreckage.Instance))[Zone(zone)];
        static Panel PanelAt(string zone, Vector3 at) { Panel best = null; float d = 0.45f; foreach (Panel p in (IEnumerable)typeof(Wreckage).GetField("all", Any).GetValue(Wreckage.Instance)) { if (p.floor || !p.zone.name.Contains(zone)) continue; float off = Mathf.Abs(Vector3.Dot(at - p.origin, p.n)); var q = p.On(at); if (off < d && q.x > -0.1f && q.y > -0.1f && q.x < p.size.x + 0.1f && q.y < p.size.y + 0.1f) { d = off; best = p; } } return best; }
        /// <summary>From now on the paper of the house does only what Gash and Heal say.</summary>
        static void MyPaper() { Wreckage.Instance.enabled = false; mine.Clear(); }
        static void Gash(string zone, Vector3 a, Vector3 b, float r, float rough = 0.35f) { var p = PanelAt(zone, (a + b) * 0.5f); if (p == null) return; var z = Zone(zone); if (z.Damage < 0.02f) z.ApplySabotage(0.04f, PestKind.Cat); Vector2 A2 = p.On(a), B2 = p.On(b), d = B2 - A2; for (int i = 0; i < p.torn.Length; i++) { if (!p.live[i] || p.torn[i]) continue; var m = p.Mid(i); float k = Mathf.Clamp01(Vector2.Dot(m - A2, d) / Mathf.Max(1e-5f, d.sqrMagnitude)); if ((m - A2 - d * k).magnitude < r * (1f - rough * p.grain[i])) { p.torn[i] = true; p.count++; p.start[i] = 0f; p.dirty = true; } } mine.Add(p); foreach (var m in p.mats) { m.SetFloat("_CleanProgress", 1f); m.SetFloat("_SabotageAmount", 1f); } }
        /// <summary>Paper grows back where x (metres along the wall) is on his side of the front.</summary>
        static void Heal(Vector3 at, float r) { foreach (var p in mine) { var q = p.On(at); for (int i = 0; i < p.torn.Length; i++) if (p.torn[i] && (p.Mid(i) - q).magnitude < r) { p.torn[i] = false; p.count--; p.dirty = true; } } }
        /// <summary>Every frame: the edge of the tear runs on. now = be there already.</summary>
        static void StepPaper(bool now = false) { var run = typeof(Wreckage).GetMethod("Run", Any); foreach (var p in mine) { p.dirty = false; run.Invoke(null, new object[] { p, now ? 9f : 1f / Fps }); if (p.count == 0) foreach (var m in p.mats) m.SetFloat("_SabotageAmount", 0f); } }
        /// <summary>Three parallel claw lines from a to b, drawn up to share k.</summary>
        static void Claws3(string zone, Vector3 a, Vector3 b, float k, float gap = 0.17f, float r = 0.062f) { var side = Vector3.Cross((b - a).normalized, Zone(zone).Normal) * gap; for (int i = -1; i <= 1; i++) { Vector3 o = side * i + (b - a) * (0.07f * Mathf.Abs(i)); Gash(zone, a + o, Vector3.Lerp(a, b, k) + o, r, 0.25f); } }
        static void Confetti(Vector3 at, Vector3 dir, int n, Color c, float size = 0.05f) => Scraps(n, i => at + V(0.05f * Mathf.Sin(i * 2.1f), 0.05f * Mathf.Cos(i * 1.3f), 0.05f * Mathf.Sin(i * 3.3f)), i => dir * (0.7f + 0.8f * Rnd(i)) + V(0.9f * Mathf.Sin(i * 2.4f), 0.8f * Rnd(i * 1.7f), 0.9f * Mathf.Cos(i * 2.9f)), i => i % 3 == 0 ? new Color(0.95f, 0.90f, 0.78f) : c, size);

        /// <summary>Three claw lines on the wall with a little paper gone, the signature of this trailer. k = how much of it is there, 0..1.</summary>
        static void Rip3(Set s, string zone, Vector3 a, Vector3 b, PlayerCat by, RipSize size = RipSize.Small, bool quiet = false) { var z = Zone(zone); z.ApplySabotage(0.02f, PestKind.Cat); Vector3 m = (a + b) * 0.5f; Wreckage.Touch(z, b, by); Wreckage.Rip(Wreckage.Wall(b, 0.8f), b, by, size, false, quiet, 1f, true); ClawMarks.Instance.Add(b, z.Normal, (b - a).normalized, z, Wreckage.Wall(b, 0.8f)); }
        /// <summary>The game's own dust.</summary>
        static void Dust(Vector3 at, float k = 0.9f) => JuiceVfxPool.Play(Vfx.DustPuff, at, Quaternion.LookRotation(Vector3.up), null, k);
        static void Note(Vector3 at, float side, float size = 0.13f) => Ink("note", () => at, size, 1.0f, V(0f, 0.55f, 0f) + cam.transform.right * side, 0f, side * 30f);

        // 1. Too good to last. The last stroke, three steps back, hands on hips, a hum.
        static IEnumerator T01()
        {
            Set s = Living; Stage1(); Vector3 from = s.W(-0.55f, 0f, -1.55f), to = s.W(-0.75f, 0f, -0.55f); Man(from.x, from.z, s.yaw + 172f, "RollWall", Mood.Happy, Tool.Roller); pP.Feel("happy", 6f, 0.5f, true); Tear(LW, s.W(-0.75f, 1.5f, WallL), 0.03f, null, RipSize.Small); yield return Settle(30);
            var z = Zone(LW); Vector3 spot = s.W(-0.75f, 1.5f, WallL); Put(A, s, 0.52f, 1.30f, 186f, 0.02f); Put(B, s, 0.98f, 1.36f, 176f, 0.02f); Both(p => { p.Cut("duck"); p.ground = false; }); Clear(new Bounds(s.W(0.6f, 0.7f, 2.0f), V(3.2f, 1.6f, 3.4f)), 4f);
            yield return Take("last stroke", 3.0f, t =>
            {
                if (t < 0.95f) { z.LastWorkPoint = spot; z.LastWorkTime = Time.time; z.ApplyWork(1f / Fps, t < -0.4f ? 0.2f : 1.6f); }
                if (At(t, -0.5f)) P.body.Clips.Play("RollWall", 0.2f, 0.8f); if (At(t, 0.70f)) { Mark("stroke"); z.DebugCompleteAll(); }
                if (At(t, 0.85f)) { P.body.Clips.Play("Idle", 0.25f); Mark("hum"); } if (t > 0.85f) { float k = Mathf.InverseLerp(0.85f, 1.65f, t); if (k < 1f) { P.transform.position = Vector3.Lerp(from, to, S(0f, 1f, k)); P.body.Clips.Gait("Walk", -1.5f, 0.15f); } else if (t < 1.7f) P.body.Clips.Play("Idle", 0.2f); Turn(P.transform, s.yaw + 172f - 58f * S(1.2f, 1.7f, t), 300f); }
                if (At(t, 1.55f)) { pP.To("UpArm.L 14 52 22; LoArm.L 0 0 -100; Fingers.L 0 60 0; UpArm.R 0 -46 10; LoArm.R 0 0 34; Fingers.R 0 -70 0; S -13; C -8; N 4; HD 4; Belly -14", 4.2f, 0.42f, -0.4f); pP.Feel("proud"); }
                if (Tick(t, 1.55f, 4f, 0.46f, out int i)) { pP.Go("sway", i % 2 == 0 ? 0.9f : -0.9f, 2.4f, 0.6f); pP.Go("tilt", i % 2 == 0 ? 8f : -8f, 2.6f, 0.6f); Note(pP.head.position + V(0f, 0.32f, 0f), i % 2 == 0 ? 0.35f : -0.35f); }
                float ea = Out3(1.75f, 2.15f, t), eb = Out3(2.15f, 2.6f, t); Move(A, s, 0.52f, 1.30f, 186f, Mathf.Lerp(-0.45f, 0.30f, ea)); Move(B, s, 0.98f, 1.36f, 176f, Mathf.Lerp(-0.45f, 0.30f, eb)); if (At(t, 1.75f) || At(t, 2.15f)) Mark("ears"); if (At(t, 2.55f)) { pA.look = pB.head.position; pB.look = pA.head.position; }
            }, null, t => { View(s, -0.35f, 1.15f, 2.3f, -0.45f, 1.15f, -1.5f, 50f); Focus(0f); },
            t => { View(s, 0.40f, 1.10f, 2.75f, 0.05f, 1.22f, WallL, 42f); Focus(0f); },
            t => { View(s, 0.45f, 0.95f, 2.55f, 0.05f, 1.22f, WallL, 46f); Focus(0f); },
            t => { View(s, 1.25f, 0.42f, 1.15f, -0.35f, 1.18f, WallL, 50f); Focus(0f); },
            t => { View(s, 1.55f, 1.30f, -0.2f - 0.1f * t, -0.6f, 1.30f, -1.3f, 42f); Focus(0f); });
        }

        // 2. The paw. It comes from below, hooks, waits a beat, and drags the paper down.
        static IEnumerator T02()
        {
            Set s = Living; Stage1(); ManAway(); MyPaper(); Put(A, s, 0.34f, WallL + 0.30f, 180f, 0.62f); pA.ground = false; pA.Cut("up"); yield return Settle(20);
            Vector3 hook = V(0.34f, 1.72f, WallL), end = V(-0.42f, 0.98f, WallL); const float catchAt = 0.24f, pull = 0.50f, done = 0.80f; Vector3 body = V(0.36f, 0f, 0f); bool burst = false;
            yield return Take("the paw", 1.5f, t =>
            {
                float up = Out3(0.0f, 0.22f, t), k = Mathf.Pow(Mathf.InverseLerp(pull, done, t), 1.5f); Vector3 q = t < catchAt ? Vector3.Lerp(V(0.40f, 0.95f, WallL + 0.20f), hook + V(0f, 0.04f, 0.03f), up) : t < pull ? hook - V(0f, 0.045f * S(catchAt, pull, t), -0.015f) : Vector3.Lerp(hook, end, k) + V(0f, 0f, 0.02f);
                pA.reachR = s.W(q.x, q.y, q.z); pA.Now("ik.R", 1f); float bodyY = q.y - 0.60f; Move(A, s, q.x + 0.05f, WallL + 0.27f, 184f, bodyY);
                if (At(t, catchAt)) { Mark("hook"); pA.Kick("squash", 1.5f); Claws3(LW, s.W(hook.x, hook.y, WallL), s.W(end.x, end.y, WallL), 0.03f); } if (At(t, pull)) Mark("rip3");
                if (t >= pull && t <= done + 0.05f) { Claws3(LW, s.W(hook.x, hook.y, WallL), s.W(end.x, end.y, WallL), k); if (Tick(t, pull, done, 0.05f, out int n)) Confetti(s.W(q.x, q.y, WallL + 0.06f), s.W(-0.6f, 0.2f, 0.9f) - s.at, 7, new Color(0.17f, 0.34f, 0.30f), 0.045f); } if (!burst && t >= done) { burst = true; Confetti(s.W(end.x, end.y, WallL + 0.08f), s.W(-0.8f, 0.9f, 1.4f) - s.at, 22, new Color(0.17f, 0.34f, 0.30f), 0.06f); }
                StepPaper(); Flutter(1.1f);
            }, null, t => { View(s, 0.14f, 1.36f, WallL + 2.1f, 0.10f, 1.36f, WallL, 48f); Focus(0f); if (t > pull && t < pull + 0.3f) Shake(1.2f); },
            t => { View(s, -0.02f, 1.44f, WallL + 1.30f, -0.02f, 1.44f, WallL, 42f); Focus(0f); if (t > pull && t < pull + 0.3f) Shake(1.3f); },
            t => { View(s, -0.85f, 1.30f, WallL + 0.80f, 0.02f, 1.40f, WallL, 50f); Focus(0f); if (t > pull && t < pull + 0.3f) Shake(1.3f); },
            t => { View(s, 0.60f, 0.85f, WallL + 1.1f, -0.06f, 1.44f, WallL, 48f); Focus(0f); if (t > pull && t < pull + 0.3f) Shake(1.3f); }); pA.ground = true;
        }

        // 3. The smile goes. Eyes, then head, then the rest of him.
        static IEnumerator T03()
        {
            Set s = Living; Stage1(); Tear(LW, s.W(0.9f, 0.9f, WallL), 0.10f, A, RipSize.Strip); Away(A); Man(s.W(0f, 0f, -0.9f).x, s.W(0f, 0f, 0f).z, s.yaw + 180f, "Idle", Mood.Happy); pP.Cut(Proud_); pP.Feel("proud", 6f, 0.5f, true); pP.Now("low", 0.4f); yield return Settle(24); Vector3 wall = s.W(0.9f, 0.7f, WallL);
            yield return Take("the smile dies", 1.75f, t =>
            {
                if (Tick(t, -0.95f, 0.05f, 0.40f, out int i)) { pP.Go("tilt", i % 2 == 0 ? 6f : -6f, 2.6f, 0.6f); Note(pP.head.position + V(0f, 0.30f, 0f), 0.3f, 0.10f); }
                if (At(t, 0.05f)) { pP.still = true; pP.life = 0.15f; pP.Go("tilt", 0f, 9f, 0.7f); Mark("silence"); pP.Go("open", 1.0f, 9f, 0.6f).Go("low", 0f, 9f).Go("pupil", 0.34f, 8f, 0.6f); }
                if (At(t, 0.42f)) { pP.Go("lx", 1.0f, 9f, 0.75f).Go("ly", -0.35f, 9f, 0.8f); Mark("eyes"); } if (At(t, 0.74f)) { pP.Feel("suspect", 5f, 0.6f); pP.Go("lx", 0.9f).Go("ly", -0.3f); }
                if (At(t, 0.86f)) { pP.life = 0.5f; pP.Add("HD 6 0 -46; N 2 0 -12", 1.7f, 0.8f); Mark("creak"); } if (At(t, 1.25f)) pP.Add("HD 6 0 -52; N 2 0 -16; C 0 0 -14; S 0 0 -8", 1.6f, 0.8f); if (t > 1.3f) Turn(P.transform, s.yaw + 180f + 40f, 60f);
            }, t => { float k = 1f - S(0.10f, 0.75f, t); Smile_(k); }, t => { var h = P.HeadPoint; Eye(s.W(0.05f, 1.45f, WallL + 0.30f), h + V(0f, -0.13f, 0f), 44f - 2f * t); Focus(0f); },
            t => { Eye(s.W(0.02f, 1.42f, WallL + 0.22f), s.W(0.02f, 1.43f, -0.9f), 36f - 2.2f * S(0f, 1.7f, t)); Focus(1.3f, 6f, 70f); },
            t => { Eye(s.W(-0.75f, 1.28f, WallL + 0.35f), s.W(0.05f, 1.42f, -0.9f), 38f); Focus(0f); },
            t => { Eye(s.W(0.45f, 0.95f, WallL + 0.22f), s.W(0.02f, 1.36f, -0.9f), 48f); Focus(0f); });
            pP.life = 1f; pP.still = false; lips.Off();
        }

        // 4. Two cats who have never seen a wall.
        static IEnumerator T04()
        {
            Set s = Living; Stage1(); Fill(0.55f); MyPaper(); Claws3(LW, s.W(0.34f, 1.72f, WallL), s.W(-0.42f, 0.98f, WallL), 1f); StepPaper(true); yield return Settle(10); StepPaper(true); Scraps(16, i => s.W(-0.8f + 1.6f * Rnd(i * 1.7f), 0.02f, WallL + 0.35f + 0.9f * Rnd(i * 2.3f)), i => Vector3.zero, i => i % 3 == 0 ? new Color(0.95f, 0.90f, 0.78f) : new Color(0.17f, 0.34f, 0.30f), 0.07f); Flutter();
            Put(A, s, 0.30f, WallL + 0.62f, -4f); Put(B, s, -0.30f, WallL + 0.62f, 4f); Both(p => { p.Cut("tall"); p.Feel("neutral", 6f, 0.5f, true); p.Go("pupil", 0.74f).Go("open", 1f).Go("size", 1.12f); }); pB.Feel("neutral", 6f, 0.5f, true); PutMan(s, 1.28f, WallL + 1.05f, 226f, "Idle", Mood.Suspicious); pP.Cut("@m_lean"); pP.Feel("suspect", 6f, 0.5f, true); yield return Settle(16); Vector3 man = P.HeadPoint;
            yield return Take("not us", 1.75f, t =>
            {
                if (At(t, -0.9f)) { pA.look = pB.look = s.W(1.7f, 0.46f, WallL + 1.7f); pP.look = A.Mid; } if (Tick(t, -0.6f, 2.6f, 0.42f, out int f)) { pP.Add(f % 2 == 0 ? "Foot.R -26 0 0" : "", 9f, 0.6f); if (f % 2 == 1) Mark("tap"); }
                if (At(t, 0.16f)) { pA.Kick("squash", -2f); pA.Go("pupil", 0.82f).Go("open", 1f); } if (At(t, 0.40f)) { Mark("meowA"); pA.Go("mouth", 0.85f, 9f, 0.6f); pA.Add("HD -14; N -4", 7f, 0.5f); pA.Go("open", 0.55f, 9f, 0.6f); } if (At(t, 0.72f)) { pA.Go("mouth", 0f, 9f, 0.8f); pA.Add(""); pA.Go("open", 1f, 7f, 0.5f); }
                if (At(t, 0.62f)) pB.look = pA.head.position; if (At(t, 0.95f)) { pB.look = s.W(0f, 0.62f, 1.5f); pB.Go("open", 0.60f, 5f, 0.7f); Mark("eyes"); } if (At(t, 1.08f)) { pA.look = s.W(0f, 0.62f, 1.5f); pA.Go("tilt", 9f, 4f, 0.5f); }
            }, null, t => { View(s, 0.02f, 0.80f, WallL + 2.6f, 0.02f, 0.86f, WallL, 46f); Focus(0f); },
            t => { View(s, 0.06f, 0.66f, WallL + 2.35f, 0.10f, 0.60f, WallL, 45f); Focus(0f); },
            t => { View(s, 0.05f, 0.45f, WallL + 1.95f, 0.14f, 0.70f, WallL, 46f); Focus(0f); },
            t => { View(s, 0.28f, 0.55f, WallL + 1.75f, 0.10f, 0.70f, WallL, 48f); Focus(0f); });
        }

        // 5. Sixty seconds. Grab, scramble on the spot, go. The cats step aside like toreros.
        static IEnumerator T05()
        {
            Set s = Living; Stage1(); for (int i = 0; i < 6; i++) Tear(LW, s.W(-0.9f + 0.36f * i, 1.0f + 0.25f * (i % 3), WallL), 0.05f, A, RipSize.Strip); yield return Settle(75);
            var roll = Loot(); var can = Bucket(); Vector3 st = s.W(0f, 0f, 0.9f), go = s.W(-0.05f, 0f, -1.50f); can.transform.SetPositionAndRotation(s.W(0.46f, 0f, 0.85f), Quaternion.identity); roll.transform.SetPositionAndRotation(s.W(0.44f, 0.30f, 0.85f), Quaternion.Euler(8f, s.yaw + 40f, 12f)); foreach (var r in can.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            Man(st.x, st.z, s.yaw + 180f, "Idle", Mood.Alarmed); pP.Cut("m_shock"); pP.Feel("panic", 6f, 0.5f, true); Put(A, s, 0.50f, WallL + 0.95f, 0f); Put(B, s, -0.50f, WallL + 0.95f, 0f); Both(p => p.Cut("sit")); yield return Settle(10); foreach (var r in Wreckage.Instance.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Paper") r.enabled = false;
            const float grab = 0.22f, run = 0.62f, hit = 1.82f; Vector3 cp = s.W(0.3f, 0.95f, 2.9f);
            yield return Take("sixty", 1.9f, t =>
            {
                if (At(t, 0f)) { Mark("TIMER"); pP.Kick("hop", 1.6f); pP.To("@m_squash; UpArm.R 0 30 10", 9f, 0.5f); } if (t > 0.04f && t < grab + 0.06f) { pP.reachR = roll.transform.position + V(0f, 0.05f, 0f); }
                if (At(t, grab)) { Mark("grab"); roll.SetActive(false); P.body.Hold(Tool.Roller); pP.reachR = null; pP.To("", 9f, 1f); }
                if (t > grab && t < run) { P.body.Clips.Gait("Run", 9f, 0.05f); if (Tick(t, grab, run, 0.10f, out int d)) { Mark("scramble"); Dust(P.transform.position + V(0f, 0.08f, 0f), 0.5f); } }
                if (At(t, run)) { Mark("dash"); pP.Kick("squash", -4f); } if (t >= run) { float k = Mathf.InverseLerp(run, hit, t); k = Mathf.Min(1f, k * k * 0.55f + k * 0.45f); P.transform.position = Vector3.Lerp(st, go, k); P.body.Clips.Gait("Run", 6.2f, 0.05f); }
                if (At(t, 0.10f)) Both(p => p.look = P.HeadPoint); if (At(t, 1.05f)) { pA.To("crouch", 9f, 0.5f); pB.To("crouch", 9f, 0.5f); } if (At(t, 1.22f)) { Both(p => p.To("", 9f, 1f)); Mark("skitter"); }
                if (t > 1.22f) { float k = Out3(1.22f, 1.75f, t); Trot(A, s.W(0.50f, 0.02f, WallL + 0.95f), s.W(2.1f, 0.02f, WallL + 1.1f), k * 0.98f, 6f, "Run"); Trot(B, s.W(-0.50f, 0.02f, WallL + 0.95f), s.W(-2.1f, 0.02f, WallL + 1.1f), k * 0.98f, 6f, "Run"); }
            }, null, t => { float n = Mathf.Lerp(3.6f, 2.0f, S(run + 0.1f, 1.9f, t)); View(s, 0f, 0.62f, WallL + 0.14f, 0f, 1.0f, 0.9f, 80f); Focus(0f); if (t > 0f && t < 0.16f) Shake(2f); },
            t => { float n = Mathf.Lerp(3.15f, 1.45f, S(run + 0.1f, 1.9f, t)); View(s, 0.45f, 0.78f, n, -0.02f, 1.02f, n - 3f, 50f); Focus(0f); if (t > 0f && t < 0.16f) Shake(2f); },
            t => { float n = Mathf.Lerp(0f, -2.0f, S(run, 1.8f, t)); View(s, -1.85f, 0.70f, 0.6f + n * 0.75f, 0.1f, 1.0f, 0.75f + n, 52f); Focus(0f); if (t > 0f && t < 0.16f) Shake(2f); },
            t => { View(s, 0f, 0.62f, WallL + 0.14f, 0f, 0.98f, 0.9f, 52f); Focus(0f); if (t > run) Shake(1.0f * S(run, hit, t)); });
        }

        // 6. How he wins: the roller goes over it and the wall is new again.
        static IEnumerator T06()
        {
            Set s = Living; Stage1(); var z = Zone(LW); for (int i = 0; i < 14; i++) Tear(LW, s.W(-1.7f + 0.25f * i, 0.8f + 0.4f * (i % 4), WallL), 0.045f, A, RipSize.Strip); yield return Settle(50); Sweep(); foreach (var r in Wreckage.Instance.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Paper" && r.bounds.center.x > s.at.x + WallL + 0.25f) r.enabled = false;
            float x0 = 1.35f, x1 = -0.75f; var p0 = s.W(x0, 0f, WallL + 0.86f); Man(p0.x, p0.z, s.yaw + 176f, "RollWall", Mood.Angry, Tool.Roller); pP.Feel("angry", 6f, 0.5f, true); P.body.Clips.Play("RollWall", 0f, 2.6f, true); yield return Settle(6); float clean0 = z.Clean;
            yield return Take("paint it over", 2.85f, t =>
            {
                foreach (var r in Wreckage.Instance.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Paper") r.enabled = false; float k = Mathf.InverseLerp(-0.2f, 2.9f, t), x = Mathf.Lerp(x0, x1, k); var p = s.W(x, 0f, WallL + 0.86f); P.transform.position = p; if (Tick(t, -0.2f, 3f, 0.36f, out int i)) { Mark("roll"); pP.Kick("squash", i % 2 == 0 ? 2.2f : -2.2f); pP.Go("sway", i % 2 == 0 ? 0.8f : -0.8f, 4f, 0.5f); }
                z.LastWorkPoint = s.W(x - 0.1f, 1.4f, WallL); z.LastWorkTime = Time.time; float want = Mathf.Lerp(clean0, 1f, Mathf.InverseLerp(0f, 2.7f, t)); if (z.Clean < want) z.AddInstantProgress(want - z.Clean); if (At(t, 2.35f)) { pP.Feel("happy"); Mark("done"); } if (At(t, 1.1f)) Sweat(pP, 0.16f, 1f);
            }, null, t => { float k = Mathf.InverseLerp(-0.2f, 2.9f, t), x = Mathf.Lerp(x0, x1, k); View(s, x * 0.7f - 0.2f, 1.2f, WallL + 3.0f, x * 0.8f - 0.1f, 1.25f, WallL, 50f); Focus(0f); },
            t => { float k = Mathf.InverseLerp(-0.2f, 2.9f, t), x = Mathf.Lerp(0.55f, -0.55f, k); View(s, x, 1.10f, WallL + 3.15f, x, 1.22f, WallL, 45f); Focus(0f); },
            t => { float k = Mathf.InverseLerp(-0.2f, 2.9f, t), x = Mathf.Lerp(x0, x1, k); View(s, Mathf.Max(-1.95f, x - 1.7f), 1.28f, WallL + 1.10f, x + 0.12f, 1.34f, WallL + 0.55f, 50f); Focus(0f); },
            t => { float k = Mathf.InverseLerp(-0.2f, 2.9f, t), x = Mathf.Lerp(x0, x1, k); View(s, x * 0.6f - 1.0f, 0.45f, WallL + 2.1f, x * 0.8f, 1.30f, WallL, 52f); Focus(0f); });
        }
    }
}
