using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>Trailer, shots 7 and 9: three rooms, one rip each; the stolen roller.</summary>
    public static partial class ShortsStudio
    {
        static readonly Set BathW = new Set(4.9f, 3.05f, -4.0f, 90f), HallS = new Set(-5.4f, 0f, -1.30f, 0f);
        static readonly Color Cream = new Color(0.95f, 0.90f, 0.78f);
        /// <summary>Walls, skins and furniture between the lens and the stage are not filmed. Floors and ceilings stay.</summary>
        static void Cutaway(Bounds b, float thin = 0.7f) { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.bounds.size.y > 0.12f && b.Intersects(r.bounds) && r.bounds.size.z < thin && r.GetComponentInParent<PlayerCat>() == null && r.GetComponentInParent<PainterBrain>() == null) r.enabled = false; }

        /// <summary>Everything that stands between the lens and the stage: walls, rails, chairs. Floors and ceilings stay.</summary>
        static void Open_(Bounds b) { foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var z = r.bounds.size; if (r.enabled && b.Intersects(r.bounds) && !(z.y < 0.5f && z.x > 1f && z.z > 1f) && !(z.x > 12f && z.z > 12f) && r.GetComponentInParent<PlayerCat>() == null && r.GetComponentInParent<PainterBrain>() == null && !props.Any(p => p != null && r.transform.IsChildOf(p.transform))) r.enabled = false; } }
        /// <summary>The lens stands in the next room: everything nearer than this is not there.</summary>
        static void Through(float metres) => cam.nearClipPlane = metres;
        static void HallOpen() { foreach (var g in CatToy.All.OfType<ToyGlue>()) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false; Open_(new Bounds(V(-2.5f, 0.6f, -1.25f), V(13f, 1.0f, 1.55f))); }

        // 7. A cat runs along the wall with its claws in it, left to right, same height, same lens, three wallpapers.
        static IEnumerator RoomRip(Set s, string zone, float wall, PlayerCat[] who, Color paper, float x0, float x1, float up)
        {
            Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.2f), V(5.4f, 1.9f, 5.4f)), zone.StartsWith("Bath") ? 1.5f : 3.4f); MyPaper(); lips = new DrawnMouth(pP); lips.Off(); foreach (var c in who) { Put(c, s, x0, wall + 0.42f, 90f); (c == A ? pA : pB).Feel("manic", 6f, 0.5f, true); } if (who[0] == B) pB.Feel("smug", 6f, 0.5f, true); yield return Settle(16);
            float v = zone.StartsWith("Bath") ? 2.35f : 3.4f; if (zone.StartsWith("Bath")) BathOpen(); Vector3 last = Vector3.zero; float yaw = s.yaw - 90f;
            yield return Take("rip " + zone, 1.0f, t =>
            {
                for (int i = 0; i < who.Length; i++) { var c = who[i]; float lag = i * 0.75f, x = x0 + v * (t + 0.10f) - lag; c.transform.SetPositionAndRotation(s.W(x, 0.03f, wall + 0.27f), Quaternion.Euler(0f, yaw + 9f, 0f) * Quaternion.Euler(-15f, 0f, 0f)); c.Clips.Gait("ScratchRunL", v * 1.25f, 0.05f); var pp = c == A ? pA : pB; if (At(t, -0.9f)) pp.Add("H -10; C -4; HD 6"); pp.reachL = s.W(x + 0.36f, up + 0.06f + 0.05f * Mathf.Sin(t * 26f), wall + 0.035f); pp.reachR = s.W(x + 0.27f, up - 0.08f - 0.05f * Mathf.Sin(t * 26f), wall + 0.035f); }
                float hx = x0 + v * (t + 0.10f) + 0.22f, hy = up + 0.10f * Mathf.Sin(t * 13f); Vector3 at = s.W(hx, hy, wall); if (At(t, 0f)) { Mark("rip3"); last = s.W(hx - 0.35f, hy, wall); Confetti(at + (s.W(0f, 0f, 0.1f) - s.at), s.W(-0.5f, 0.8f, 1.2f) - s.at, 26, paper, 0.075f); } if (t >= 0f && last != Vector3.zero) { Gash(zone, last, at, 0.36f, 0.55f); last = at; if (Tick(t, 0f, 2f, 0.066f, out int n)) Confetti(at + (s.W(0f, 0f, 0.08f) - s.at), s.W(-1.1f, 0.5f, 1.0f) - s.at, 5, paper, 0.07f); }
                StepPaper(); Flutter(1.3f);
            }, null, t => { float x = Mathf.Lerp(x0, x0 + v * 1.0f, 0.5f) ; View(s, x, 0.95f, wall + 2.5f, x, 1.0f, wall, 46f); Focus(0f); },
            t => { float x = x0 + 0.65f + v * 0.62f * Mathf.Max(-0.2f, t); View(s, x, 0.62f, wall + 2.1f, x + 0.10f, 0.72f, wall, 42f); Focus(0f); if (t > 0f && t < 0.2f) Shake(1.1f); },
            t => { float x = x0 + 0.95f + v * 0.72f * Mathf.Max(-0.2f, t); if (zone.StartsWith("Bath")) { x = x0 + 0.80f + v * 0.50f * Mathf.Max(-0.2f, t); View(s, Mathf.Min(1.35f, x + 0.55f), 0.50f, wall + 1.75f, x - 0.05f, 0.70f, wall + 0.1f, 46f); } else View(s, x + 0.9f, 0.50f, wall + 1.6f, x + 0.0f, 0.68f, wall + 0.1f, 48f); Focus(0f); if (t > 0f && t < 0.2f) Shake(1.1f); },
            t => { float x = x0 + 0.55f + v * 0.55f * Mathf.Max(-0.2f, t); View(s, x, 0.55f, wall + 2.0f, x + 0.1f, 1.05f, wall, 50f); Focus(0f); });
        }

        // 9a. He admires. Something orange takes the roller out of his hand.
        static IEnumerator T9a()
        {
            Set s = HallS; Lit(s); HallOpen(); Fill(1.4f); lips = new DrawnMouth(pP); lips.Off(); var p0 = s.W(0.25f, 0f, -0.42f); Man(p0.x, p0.z, s.yaw + 160f, "Idle", Mood.Happy, Tool.Roller); const string Pose_ = "UpArm.R 14 -52 -22; LoArm.R 0 0 100; Fingers.R 0 -60 0; UpArm.L 0 44 -6; LoArm.L 0 0 -16; Fingers.L 0 60 0; S -12; C -7; N 5; HD 5; Belly -14"; 
            P.body.Hold(Tool.None); var roll = Loot(); pP.Cut(Pose_); pP.Feel("proud", 6f, 0.5f, true); Put(A, s, -1.9f, 0.10f, -90f); pA.Cut("crouch"); pA.Feel("smug", 6f, 0.5f, true); yield return Settle(20); const float bite = 0.72f, off = 1.52f; Vector3 hand = Vector3.zero;
            yield return Take("steal", 2.35f, t =>
            {
                float creep = S(-0.6f, bite - 0.12f, t); if (t < bite - 0.10f) { Along(A.transform, s.W(-1.9f, 0.02f, 0.18f), s.W(-0.62f, 0.02f, 0.18f), creep); if (creep > 0.01f && creep < 0.99f) { pA.To("", 9f, 1f); pA.Add("H 8; C 8; N 8; HD -10; E -10"); A.Clips.Gait("Walk", 1.4f, 0.1f); } }
                if (At(t, -0.8f)) pA.look = pP.Bone("Hand.L").position; if (At(t, bite - 0.10f)) { pA.Add(""); Play(A, "Steal", Mood.Smug, 0.04f, 1.5f); } if (At(t, bite)) { Mark("steal"); pA.Kick("squash", 2f); pP.Kick("sway", 3f); pA.look = null; }
                if (At(t, bite + 0.12f)) { pP.Go("tilt", -5f); } if (Tick(t, bite + 0.14f, 1.25f, 0.18f, out int g)) pP.Add(g % 2 == 0 ? "Fingers.L 0 40 0" : "Fingers.L 0 -30 0", 12f, 0.5f);                                 // the glove closes on nothing
                if (At(t, 1.12f)) { pP.still = true; pP.look = s.W(-0.7f, 0.9f, 0.9f); pP.Feel("empty", 8f, 0.7f); pP.To("UpArm.R 0 -50 10; LoArm.R 0 0 24; UpArm.L 0 10 -46; LoArm.L 0 -20 -70; Fingers.L 0 -10 0; S 2; C 0 0 -12; HD 4", 7f, 0.5f); Mark("huh"); }
                if (At(t, bite + 0.30f)) { Play(A, "Idle", Mood.Smug, 0.12f); pA.look = P.HeadPoint; pA.To("stand; HD -6; N -8", 6f, 0.5f); }                                                                      // she looks up at him with it in her teeth
                if (At(t, 1.38f)) { pP.Feel("panic", 10f, 0.4f); pP.Kick("hop", 1.5f); Mark("gasp"); Over(pP, "bang", 0.34f, 0.6f, 0.52f, 0.1f); } if (At(t, off)) { pA.To("", 9f, 1f); pA.look = null; Mark("dash"); pA.Kick("squash", -4f); Dust(s.W(-0.75f, 0.10f, 0.25f)); }
                if (t > off) { float k = (t - off) * 6.4f; A.transform.SetPositionAndRotation(s.W(-0.62f + k, 0.02f, 0.25f), Quaternion.Euler(0f, s.yaw - 90f, 0f)); A.Clips.Gait("Run", 6.4f, 0.04f); }
                if (At(t, off + 0.18f)) { pP.still = false; pP.look = s.W(3f, 0.5f, 0.2f); pP.Feel("angry", 9f, 0.5f); pP.To("", 9f, 1f); } if (t > off + 0.18f) { float k = Mathf.Max(0f, t - off - 0.42f); P.transform.position = p0 + (s.W(1f, 0f, 0f) - s.at) * (k * 5.4f); Turn(P.transform, s.yaw - 90f, 620f); P.body.Clips.Gait("Run", 6.4f, 0.06f); if (At(t, off + 0.24f)) Mark("scramble"); }
            }, t => { if (t < bite) { var h = pP.Bone("Hand.L"); var f = pP.Bone("Fingers.L"); roll.transform.SetPositionAndRotation(Vector3.Lerp(h.position, f.position, 0.6f), Quaternion.Euler(0f, 0f, 0f) * Quaternion.Euler(10f, s.yaw + 80f, 118f)); } else InMouth(roll, t); },
            t => { View(s, 0.0f, 0.70f, 2.9f, -0.10f, 0.86f, -0.6f, 35f); Through(2.16f); Focus(0f); },
            t => { View(s, 0.0f, 0.70f, 2.9f, -0.05f, 0.88f, -0.6f, 36f); Through(2.16f); Focus(0f); },
            t => { View(s, -1.7f, 0.55f, 1.9f, 0.05f, 0.95f, -0.3f, 46f); Focus(0f); },
            t => { View(s, 1.75f, 0.50f, 1.7f, -0.1f, 0.95f, -0.3f, 48f); Focus(0f); });
        }

        // 9b. The chase, seen from the side like a cartoon: the wallpaper has running cats too.
        static IEnumerator T9b()
        {
            Set s = HallS; Lit(s); HallOpen(); Fill(1.4f); var roll = Loot(); Put(A, s, -2f, 0.2f, -90f); pA.Feel("happy", 6f, 0.5f, true); var p0 = s.W(-4f, 0f, 0f); Man(p0.x, p0.z, s.yaw - 90f, "Run", Mood.Angry); pP.Feel("angry", 6f, 0.5f, true); pP.Now("pupil", 0.2f); yield return Settle(10); const float v = 5.6f; float x0 = -14.2f;
            yield return Take("chase", 1.9f, t =>
            {
                float x = x0 + v * (t + 1f), wob = 0.10f * Mathf.Sin(t * 5f); A.transform.SetPositionAndRotation(s.W(x + 1.30f + wob, 0.02f, 0.10f), Quaternion.Euler(0f, s.yaw - 90f, 0f)); A.Clips.Gait("Run", 6.3f, 0.05f); P.transform.SetPositionAndRotation(s.W(x, 0f, 0.0f), Quaternion.Euler(0f, s.yaw - 90f, 0f)); P.body.Clips.Gait("Run", 6.2f, 0.05f);
                if (At(t, -0.9f)) { pP.Add("UpArm.L 0 -66 -70; UpArm.R 0 66 70; LoArm.L 0 0 30; LoArm.R 0 0 -30; S 16; HD -16", 6f, 0.5f); pP.look = null; } if (Tick(t, -0.5f, 3f, 0.24f, out int g)) { pP.Hand('L', g % 2 == 0 ? "open" : "fist").Hand('R', g % 2 == 0 ? "fist" : "open"); Mark("snatch"); } if (At(t, 0.8f)) { pA.look = P.HeadPoint; } if (At(t, 1.4f)) pA.look = null;
                if (Tick(t, -1f, 3f, 0.17f, out int d)) { Mark("Step", "snd"); Vector3 f = P.transform.position; Dust(f + V(0f, 0.07f, 0.1f), 0.5f); }
            }, t => InMouth(roll, t),
            t => { float x = x0 + v * (t + 1f) + 0.55f; View(s, x, 0.90f, 3.2f, x, 0.92f, -0.6f, 36f); Through(2.46f); Focus(0f); },
            t => { float x = x0 + v * (t + 1f) + 0.62f; View(s, x, 0.70f, 3.0f, x, 0.88f, -0.6f, 36f); Through(2.26f); Focus(0f); },
            t => { float x = x0 + v * (t + 1f); View(s, x + 3.1f, 0.42f, 0.55f, x + 0.3f, 0.86f, 0.0f, 46f); Focus(0f); Shake(0.4f); },
            t => { float x = x0 + v * (t + 1f) + 0.4f; View(s, x + 1.4f, 0.45f, 2.6f, x, 0.86f, -0.2f, 40f); Focus(0f); });
        }

        // 9c. Piggy in the middle.
        static IEnumerator T9c()
        {
            Set s = HallS; Lit(s); HallOpen(); Fill(1.4f); var roll = Loot(); lips = new DrawnMouth(pP); lips.Off(); Put(A, s, -1.55f, 0.1f, -90f); Put(B, s, 1.62f, 0.1f, 90f); pA.Feel("happy", 6f, 0.5f, true); pB.Feel("bored", 6f, 0.5f, true); pB.Cut("sit"); PutMan(s, -0.35f, -0.05f, 90f, "Idle", Mood.Angry); pP.Cut("m_shield; H 10"); pP.Feel("angry", 6f, 0.5f, true); yield return Settle(16);
            const float thr = 0.47f, land = 1.60f; Vector3 m0 = Vector3.zero, to = s.W(1.40f, 0.50f, 0.1f); Vector3 fly = Vector3.zero; var sock = SfUtil.FindDeep(B.transform, "LootSocket");
            yield return Take("piggy", 2.35f, t =>
            {
                if (At(t, -0.9f)) { pA.look = B.Mid; pB.look = A.Mid; pP.look = A.Mid; } if (At(t, thr - 0.22f)) { Play(A, "Throw", Mood.Happy, 0.05f, 1.0f); pA.look = null; Mark("windup"); } if (At(t, thr)) { Mark("throw"); m0 = roll.transform.position; }
                if (Tick(t, -0.9f, thr, 0.26f, out int h)) pP.Go("sway", h % 2 == 0 ? 1.2f : -1.2f, 4f, 0.6f);
                float k = Mathf.InverseLerp(thr, land, t); fly = Vector3.Lerp(m0, to, k) + Vector3.up * (4f * 1.55f * k * (1f - k)); if (t > thr && t < land) { pP.look = fly; pB.look = fly; pA.look = fly; } if (t > thr + 0.10f && t < land + 0.1f) Turn(P.transform, s.yaw + Mathf.Lerp(90f, -84f, S(thr + 0.25f, land - 0.1f, t)), 900f);
                if (At(t, thr + 0.14f)) { pP.To("@m_squash; HD -20", 9f, 0.5f); pP.Feel("hope", 8f, 0.5f); } if (At(t, thr + 0.36f)) { Mark("jump"); pP.To("UpArm.L 0 -78 -20; UpArm.R 0 78 20; LoArm.L 0 -10 0; LoArm.R 0 10 0; S -8; C -6; HD -14; LL 18 40 20; LR -20 60 20", 9f, 0.45f); pP.Hand('L', "open").Hand('R', "open"); pP.ground = false; } if (t > thr + 0.34f && t < land + 0.05f) { float j = Mathf.InverseLerp(thr + 0.36f, land - 0.12f, t); P.transform.position = s.W(-0.35f + 0.35f * j, 0.42f * 4f * j * (1f - j), -0.05f); } 
                if (At(t, thr + 0.66f)) { pP.Hand('L', "fist").Hand('R', "fist"); Mark("miss"); } if (At(t, land - 0.12f)) { pP.ground = true; pP.To("@m_squash; UpArm.L 0 -50 -10; UpArm.R 0 50 10", 9f, 0.5f); Mark("land"); } if (At(t, land)) { Mark("catch"); pB.Kick("squash", -2.4f); pB.Add("N 10; HD 8", 10f, 0.5f); pB.look = null; pP.Feel("empty", 8f, 0.6f); } if (At(t, land + 0.14f)) pB.Add("");
                if (At(t, land + 0.22f)) { pP.To("@m_stand; S 8; HD 6", 6f, 0.5f); pP.look = B.Mid; pP.still = true; } if (At(t, land + 0.34f)) { pB.look = s.W(1.6f, 0.65f, 3.4f); pB.Go("open", 0.42f); } if (At(t, land + 0.10f)) { pA.To("sit", 7f, 0.5f); pA.Feel("happy"); pA.Kick("hop", 0.8f); }
            }, t =>
            {
                if (t < thr) InMouth(roll, t); else if (t < land) { roll.transform.position = fly; roll.transform.rotation = Quaternion.Euler(0f, s.yaw, (t - thr) * 640f) * Quaternion.Euler(0f, 90f, 90f); } else roll.transform.SetPositionAndRotation(sock.position, B.transform.rotation * Quaternion.Euler(0f, 90f, 90f + 4f * Mathf.Sin(t * 20f) * Mathf.Exp(-(t - land) * 6f)));
            },
            t => { View(s, 0.05f, 1.0f, 3.9f, 0.05f, 1.12f, -0.6f, 38f); Through(3.16f); Focus(0f); },
            t => { View(s, 0.03f, 0.95f, 3.35f, 0.03f, 1.16f, -0.6f, 41f); Through(2.61f); Focus(0f); },
            t => { View(s, 2.55f, 0.42f, 1.5f, -0.2f, 1.05f, -0.1f, 54f); Focus(0f); },
            t => { View(s, -2.55f, 0.45f, 1.6f, 0.3f, 1.05f, -0.1f, 54f); Focus(0f); });
        }
    }
}
