using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>Trailer, shots 10, 11, 12: the bucket, the dark, the glue.</summary>
    public static partial class ShortsStudio
    {
        static readonly Set DinS = new Set(0f, 0f, 1.35f, 0f), KitN = new Set(4.9f, 0f, 2.6f, 180f);
        static GameObject Pail() { var g = Bucket(); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = true; return g; }
        static void PailOn(GameObject g) { P.HatVisible(false); pP.Put(g.transform, V(0f, 0.60f, 0.02f), Quaternion.Euler(174f, 0f, 5f)); g.transform.localScale *= 1.22f; }

        // 10a. From below: a painter, and a long way above him a bucket, and above the bucket a cat.
        static IEnumerator TAa()
        {
            Set s = DinS; Lit(s); HouseLamps.Focus = V(0f, 2.2f, 1.6f); Clear(new Bounds(V(0f, 0.7f, 2.9f), V(6.4f, 1.7f, 4.4f)), 3.4f); Cutaway(new Bounds(V(0f, 2.9f, 3.4f), V(4.5f, 1.1f, 1.6f)), 3f); Fill(1.2f); var pail = Pail(); Vector3 home = pail.transform.position; Quaternion hr = pail.transform.rotation; lips = new DrawnMouth(pP);
            PutMan(s, 0f, -0.02f, 0f, "Idle", Mood.Happy); pP.Cut(Proud_); pP.Feel("happy", 6f, 0.5f, true); float post = 3.95f; { float best = 9f; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (r.enabled && b.Contains(V(0.46f, b.center.y, b.center.z)) && Mathf.Abs(b.center.z - 0.74f) < 0.25f && b.size.z < 0.5f && b.max.y > 3.6f && b.max.y < 4.4f && 4.4f - b.max.y < best) { best = 4.4f - b.max.y; post = b.max.y; } } log.AppendLine("rail top " + post); } Pose(B, 0.44f, 0.74f, -14f, "Idle", Mood.Calm, post); pB.Cut("sit"); pB.Feel("bored", 6f, 0.5f, true); yield return Settle(16); const float push = 1.92f, hit = 2.8125f; Vector3 edge = home + V(0f, 0f, 0.20f);
            yield return Take("bucket falls", 2.85f, t =>
            {
                if (Tick(t, -0.9f, push + 0.2f, 0.46f, out int i)) { pP.Go("tilt", i % 2 == 0 ? 7f : -7f, 2.6f, 0.6f); pP.Go("sway", i % 2 == 0 ? 0.8f : -0.8f, 2.4f, 0.6f); if (t > -0.1f) Note(pP.head.position + V(-0.12f, 0.25f, 0.1f), i % 2 == 0 ? 0.3f : -0.3f, 0.12f); }
                if (At(t, -0.6f)) pB.look = P.HeadPoint; if (At(t, 0.62f)) pB.look = s.W(0.2f, 1.6f, 3f); if (At(t, 1.15f)) { pB.look = pail.transform.position; pB.Go("open", 0.55f); }
                foreach (float n in new[] { 0.25f, 0.95f, push - 0.05f }) { if (At(t, n - 0.16f)) { pB.reachL = pail.transform.position + V(0.17f, 0.30f, 0f); } if (At(t, n + 0.16f)) pB.reachL = null; if (At(t, n) && n < push - 0.1f) Mark("nudge"); }
                if (At(t, 1.35f)) { Mark("silence"); } if (At(t, push)) { Mark("tip"); pB.look = P.HeadPoint; } if (At(t, push + 0.40f)) { pP.still = true; pP.Go("tilt", 0f, 9f, 0.8f); pP.Feel("empty", 9f, 0.7f); pP.Add("HD -24; N -6", 5f, 0.6f); Mark("shadow"); } if (At(t, push + 0.62f)) pP.Feel("panic", 12f, 0.5f);
            }, t =>
            {
                float n1 = S(0.22f, 0.36f, t) * 0.07f + S(0.92f, 1.06f, t) * 0.07f + S(push - 0.08f, push + 0.06f, t) * 0.08f; float f = Mathf.InverseLerp(push + 0.05f, hit, t); Vector3 top = home + V(0f, 0f, 0.22f), end = P.HeadPoint + V(0f, 0.12f, 0f); pail.transform.position = f <= 0f ? home + V(0f, 0.03f * Mathf.Exp(-Mathf.Abs(t - 0.3f) * 12f), n1) : Vector3.Lerp(top, V(end.x, top.y, end.z), Mathf.Min(1f, f * 1.3f)) + V(0f, 0.10f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, f * 2.2f)) - (top.y - end.y) * f * f, 0f);
                pail.transform.rotation = hr * Quaternion.identity; if (f > 0f) pail.transform.rotation = Quaternion.AngleAxis(178f * Mathf.SmoothStep(0f, 1f, f * 1.05f), Vector3.right) * hr; else pail.transform.rotation = Quaternion.AngleAxis(14f * S(push - 0.08f, push + 0.05f, t), Vector3.right) * hr; float sm = 1f - S(push + 0.3f, push + 0.45f, t); if (t < hit) Smile_(sm);
            },
            t => { float up = S(0.05f, 0.42f, t), dn = S(push - 0.06f, push + 0.30f, t), f = Mathf.InverseLerp(push + 0.05f, hit, t); View(s, 0.15f, 1.15f, 2.65f, Mathf.Lerp(-0.12f, 0f, dn), Mathf.Lerp(Mathf.Lerp(1.62f, 3.65f, up), Mathf.Lerp(2.60f, 2.15f, f), dn), -0.45f, Mathf.Lerp(Mathf.Lerp(48f, 40f, up), 66f, dn)); Focus(0f); },
            t => { float up = S(0.05f, 0.42f, t), dn = S(push - 0.06f, push + 0.30f, t), f = Mathf.InverseLerp(push + 0.05f, hit, t); View(s, 0.35f, 1.15f, 2.65f, 0.02f, Mathf.Lerp(Mathf.Lerp(1.62f, 3.55f, up), Mathf.Lerp(2.55f, 2.02f, f), dn), -0.45f, Mathf.Lerp(Mathf.Lerp(36f, 25f, up), 48f, dn)); Focus(0f); },
            t => { View(s, -0.35f, 0.55f, 1.75f, 0f, 2.05f, -0.4f, 66f); Focus(0f); },
            t => { Eye(V(0.75f, 4.25f, -0.35f), V(-0.05f, 2.2f, 1.25f), 58f); Focus(0f); });
        }

        // 10b. CLANG. Silence. Meow. He goes to the meow. The meow moves over. The wall does not.
        static IEnumerator TAb()
        {
            Set s = DinS; Lit(s); Clear(new Bounds(V(0f, 0.7f, 2.9f), V(6.4f, 1.7f, 4.4f)), 3.4f); Clear(new Bounds(V(-1.9f, 0.6f, 0.2f), V(2.6f, 1.8f, 0.9f)), 3.4f); Fill(1.35f); var pail = Pail(); PutMan(s, -0.35f, 0f, 0f, "Idle", Mood.Alarmed); PailOn(pail); pP.Cut("@m_stand; UpArm.L 0 10 -20; UpArm.R 0 -10 20; LL -16 26 -10; LR -16 26 -10"); Vector3 lp = pail.transform.localPosition;
            float wallSide = 3.34f; Put(A, s, 2.72f, -0.42f, 26f); pA.Cut("sit"); pA.Feel("neutral", 6f, 0.5f, true); yield return Settle(16); const float meow = 0.94f, go = 1.36f, bonk = 2.81f; float x1 = wallSide - 0.50f;
            yield return Take("clang and bonk", 3.75f, t =>
            {
                if (At(t, 0f)) { Mark("CLANG"); pP.Kick("squash", -13f); pP.Kick("dip", 12f); pP.To("m_shock; lift 0", 12f, 0.35f); pP.shiver = 3.2f; pP.ground = true; Burst("star", P.HeadPoint + V(0f, 0.15f, 0.2f), 6, 0.20f, 1.7f, 0.6f); } if (t > 0f && t < 0.6f) pP.shiver = 3.2f * (1f - t / 0.6f); if (At(t, 0.6f)) pP.shiver = 0f;
                if (At(t, 0.46f)) { pP.To("@m_stand; UpArm.L 0 0 -30; UpArm.R 0 0 30; LoArm.L 0 -40 -30; LoArm.R 0 40 30", 5f, 0.5f); Mark("mumble"); } if (At(t, 0.70f)) pA.look = P.HeadPoint;
                if (At(t, meow)) { Mark("meowA"); pA.Go("mouth", 0.9f, 9f, 0.6f); pA.Add("HD -12", 8f, 0.5f); } if (At(t, meow + 0.28f)) { pA.Go("mouth", 0f, 9f, 0.8f); pA.Add(""); pA.Feel("smug"); }
                if (At(t, meow + 0.20f)) { pP.Add("HD 0 0 40; N 0 0 14", 6f, 0.5f); Mark("mumble2"); } if (At(t, go - 0.06f)) { pP.To("", 7f, 1f); pP.Add("", 5f, 0.6f); }
                if (t > meow + 0.24f && t < bonk) Turn(P.transform, s.yaw - 90f, 420f); if (t > go - 0.06f && t < bonk) { float k = Mathf.InverseLerp(go, bonk, t); P.transform.position = s.W(Mathf.Lerp(-0.35f, x1, k), 0f, Mathf.Lerp(0f, -0.40f, k)); P.body.Clips.Gait("BucketWalk", (x1 + 0.35f) / (bonk - go), 0.1f); if (Tick(t, go, bonk, 0.24f, out int q)) Mark("Step", "snd"); }
                if (t > bonk - 0.52f) { float k = Out3(bonk - 0.52f, bonk - 0.12f, t); Move(A, s, 2.72f, -0.42f + 0.95f * k, 26f - 60f * k * (1f - k)); if (At(t, bonk - 0.50f)) { pA.To("stand", 9f, 0.5f); Mark("aside"); } if (At(t, bonk - 0.14f)) pA.To("sit", 8f, 0.5f); }
                if (At(t, bonk)) { Mark("BONK"); pP.Kick("squash", -9f); pP.shiver = 3f; Vector3 w = s.W(wallSide - 0.1f, 1.62f, -0.40f); Ink("boom", () => w + V(0.1f, 0f, 0.35f), 0.62f, 0.22f); Burst("star", w + V(0.1f, 0.1f, 0.3f), 7, 0.2f, 1.9f, 0.7f); pP.To("UpArm.L 0 50 10; UpArm.R 0 -50 -10; S -4; H -4", 14f, 0.4f); } if (t > bonk && t < bonk + 0.4f) pP.shiver = 3f * (1f - (t - bonk) / 0.4f); if (At(t, bonk + 0.42f)) pP.shiver = 0f;
                if (t > bonk + 0.30f) { float k = Mathf.InverseLerp(bonk + 0.34f, bonk + 0.82f, t); k *= k; if (At(t, bonk + 0.30f)) { pP.ground = false; pP.To("UpArm.L 0 46 6; UpArm.R 0 -46 -6; LoArm.L 0 0 -10; LoArm.R 0 0 10", 9f, 0.7f); Mark("timber"); } P.transform.rotation = Quaternion.Euler(0f, s.yaw - 90f, 0f) * Quaternion.Euler(-84f * k, 0f, 0f); P.transform.position = s.W(x1 - 0.12f * k, 0.10f * k, -0.40f); if (At(t, bonk + 0.82f)) { Mark("thudBig"); pP.Kick("squash", 3f); } }
                if (At(t, bonk + 0.30f)) { pA.look = s.W(1.2f, 0.6f, 3.2f); pA.Feel("neutral"); }
            }, null,
            t => { float x = Mathf.Lerp(-0.32f, 2.36f, S(go, bonk - 0.1f, t)); View(s, x, 0.95f, 3.05f, x + 0.02f, 1.02f, -0.4f, 52f); Focus(0f); if (t > 0f && t < 0.25f || t > bonk && t < bonk + 0.25f) Shake(3f); },
            t => { float k = S(go, bonk - 0.15f, t), x = Mathf.Lerp(-0.25f, 1.95f, k); View(s, x, Mathf.Lerp(1.35f, 0.85f, k), Mathf.Lerp(2.05f, 2.9f, k), x + 0.02f, Mathf.Lerp(1.45f, 1.02f, k), -0.4f, 48f); Focus(0f); if (t > 0f && t < 0.25f || t > bonk && t < bonk + 0.25f) Shake(3f); },
            t => { View(s, 0.9f, 0.85f, 3.0f, 1.25f, 1.02f, -0.4f, 56f); Focus(0f); if (t > 0f && t < 0.25f || t > bonk && t < bonk + 0.25f) Shake(3f); },
            t => { View(s, 1.3f, 0.45f, 2.6f, 1.45f, 1.0f, -0.4f, 62f); Focus(0f); if (t > bonk && t < bonk + 0.25f) Shake(3f); }); pP.ground = true;
        }

        // ---- a dark that the eyes shine through
        static GameObject veil; static Material veilM; static void Veil(float k) { if (veil == null) { veilM = Flat(null, new Color(0.010f, 0.014f, 0.035f, 1f)); veilM.renderQueue = 3150; veil = Prim(PrimitiveType.Quad, null, Vector3.zero, V(3f, 3f, 1f), veilM); veil.name = "Veil"; } veil.SetActive(k > 0.001f); veilM.SetColor("_BaseColor", new Color(0.010f, 0.014f, 0.035f, k)); }
        static void VeilAt() { if (veil != null) { veil.transform.position = cam.transform.position + cam.transform.forward * 0.12f; veil.transform.rotation = cam.transform.rotation; } }
        class Spark { public Transform t; public Vector3 p, v; public float born, life; } static readonly System.Collections.Generic.List<Spark> sparks = new System.Collections.Generic.List<Spark>();
        /// <summary>Claws on plaster in the dark: three glowing strokes and a handful of sparks. They are drawn after the veil.</summary>
        static void ClawSparks(Vector3 a, Vector3 b, Vector3 n)
        {
            var hot = Flat(null, new Color(1f, 0.72f, 0.25f, 1f)); hot.renderQueue = 3300; var white = Flat(null, new Color(1f, 0.95f, 0.75f, 1f)); white.renderQueue = 3301; Vector3 d = b - a, side = Vector3.Cross(d.normalized, n) * 0.11f; for (int i = -1; i <= 1; i++) { var g = Prim(PrimitiveType.Cube, null, (a + b) * 0.5f + side * i + n * 0.05f, V(0.018f, d.magnitude * (1f - 0.18f * Mathf.Abs(i)), 0.01f), i == 0 ? white : hot, Quaternion.LookRotation(n, d)); sparks.Add(new Spark { t = g.transform, p = g.transform.position, born = FilmT, life = 0.16f }); }
            for (int i = 0; i < 16; i++) { var g = Prim(PrimitiveType.Cube, null, Vector3.Lerp(a, b, Rnd(i)), Vector3.one * (0.014f + 0.014f * Rnd(i * 1.9f)), i % 2 == 0 ? hot : white); sparks.Add(new Spark { t = g.transform, p = Vector3.Lerp(a, b, Rnd(i * 2.2f)) + n * 0.06f, v = d.normalized * (1.2f + 2.2f * Rnd(i * 3f)) + n * (0.6f + Rnd(i * 5f)) + V(Mathf.Sin(i * 3f), 0.8f + Mathf.Cos(i * 2f), Mathf.Sin(i * 5f)) * 0.8f, born = FilmT, life = 0.25f + 0.3f * Rnd(i * 4f) }); }
        }
        static void StepSparks() { foreach (var k in sparks) { if (k.t == null) continue; float a = FilmT - k.born; if (a > k.life) { k.t.gameObject.SetActive(false); continue; } if (k.v != Vector3.zero) { k.v += Vector3.down * 5f / Fps; k.p += k.v / Fps; k.t.position = k.p; k.t.localScale = Vector3.one * 0.026f * (1f - a / k.life); } } sparks.RemoveAll(x => x.t == null || !x.t.gameObject.activeSelf); }

        // 11. Click. Eyes. Claws. Click. Nobody has moved.
        static IEnumerator TBa()
        {
            Set s = StudyW; const string Z = "Study_Attic"; const float W_ = -1.70f; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.6f), V(4.0f, 2.2f, 3.6f)), 3f); Fill(1.25f); MyPaper(); lips = new DrawnMouth(pP); PutMan(s, -0.62f, W_ + 0.85f, -10f, "Idle", Mood.Happy); P.body.Hold(Tool.Roller); pP.Cut("UpArm.R 0 10 30; LoArm.R 0 62 40; Fingers.R 0 -80 0; UpArm.L 14 52 22; LoArm.L 0 0 -100; Fingers.L 0 60 0; S -3; C -2; HD 8; Belly -8"); pP.Feel("happy", 6f, 0.5f, true); pP.Now("low", 0.12f); pP.life = 0.5f; Away(A); Away(B); yield return Settle(20); const float off = 0.47f, on = 3.28f; Action back = null; bool wrecked = false; Vector3 lens = s.W(0.1f, 0.95f, 2.0f);
            Vector3 N3 = s.W(0f, 0f, 1f) - s.at; var cuts = new (float t, float x0, float y0, float x1, float y1)[] { (1.41f, 1.35f, 1.7f, 0.75f, 0.9f), (1.875f, -1.5f, 1.6f, -1.0f, 0.8f), (2.11f, 0.55f, 2.2f, 1.15f, 1.5f), (2.34f, -0.35f, 2.35f, 0.25f, 1.75f), (2.58f, 1.55f, 1.2f, 1.0f, 0.5f), (2.70f, -1.7f, 2.2f, -1.2f, 1.5f) };
            yield return Take("the dark", 5.65f, t =>
            {
                if (Tick(t, -0.9f, off, 0.46f, out int i)) { pP.Go("tilt", i % 2 == 0 ? 6f : -6f, 2.6f, 0.6f); } if (At(t, -0.9f)) pP.look = lens;
                if (At(t, off)) { Mark("CLICKOFF"); Put(A, s, 0.42f, 0.10f, 0f); Put(B, s, 0.98f, 0.02f, 0f); Both(p => { p.Cut("sit"); p.Feel("neutral", 6f, 0.5f, true); p.Now("open", 0.02f); p.look = lens; }); pP.Feel("panic", 12f, 0.5f); pP.Go("pupil", 0.42f); pP.Go("tilt", 0f); pP.still = true; back = EyeGlow(pA, pB); Veil(1f); }
                if (At(t, 0.78f)) pP.Now("open", 0.02f); if (At(t, 0.86f)) pP.Now("open", 1.05f); if (At(t, 0.98f)) pA.Go("open", 0.95f, 9f, 0.6f); if (At(t, 1.12f)) { pB.Go("open", 0.55f, 9f, 0.7f); Mark("eyesopen"); }
                if (At(t, 1.24f)) { pP.Go("lx", 0.95f, 9f, 0.7f); pP.Go("ly", -0.5f); pA.Go("open", 0.5f, 9f); } if (At(t, 1.32f)) { Both(p => p.Now("open", 0.02f)); Away(A); Away(B); }
                foreach (var c in cuts) if (At(t, c.t)) { Mark("rip3"); ClawSparks(s.W(c.x0, c.y0, W_), s.W(c.x1, c.y1, W_), N3); pP.Go("lx", Mathf.Sign(c.x0 + 0.45f), 14f, 0.6f); pP.Go("ly", c.y0 > 1.8f ? 0.8f : 0f, 12f, 0.6f); }
                for (int e = 0; e < cuts.Length; e++) { var c = cuts[e]; float till = e + 1 < cuts.Length ? cuts[e + 1].t : 2.86f; var cat = e % 2 == 0 ? A : B; var q = e % 2 == 0 ? pA : pB; if (At(t, c.t - 0.05f)) { Away(e % 2 == 0 ? B : A); Put(cat, s, (c.x0 + c.x1) * 0.5f + (c.x0 < -0.4f ? -0.05f : 0.30f), W_ + 0.55f, 0f, Mathf.Max(0.02f, c.y1 - 0.45f)); q.ground = false; q.Cut("sit"); q.look = lens; q.still = true; q.Feel("neutral", 9f, 0.5f, true); q.Now("open", 1.05f).Now("pupil", 0.5f).Now("size", 1.4f); } if (At(t, till - 0.09f)) q.Now("open", 0.02f); }
                if (At(t, 2.85f)) Both(p => p.ground = true); foreach (var c in cuts) { float a = t - c.t; if (a >= 0f && a < 0.14f) Veil(0.90f + 0.09f * a / 0.14f); } if (t > off && t < on && !cuts.Any(c => t >= c.t && t < c.t + 0.14f)) Veil(0.996f);
                if (At(t, 2.86f)) { pP.Go("lx", 0f, 9f); pP.Go("ly", 0f); Put(A, s, 0.42f, 0.10f, 0f); Put(B, s, 0.98f, 0.02f, 0f); Both(p => { p.Cut("sit"); p.look = lens; p.still = true; p.Feel("neutral", 6f, 0.5f, true); }); pA.Now("open", 1f); pB.Now("open", 0.9f); Mark("back"); }
                if (t > 2.9f && !wrecked) { wrecked = true; foreach (var c in cuts) Claws3(Z, s.W(c.x0, c.y0, W_), s.W(c.x1, c.y1, W_), 1f, 0.24f, 0.16f); Gash(Z, s.W(-0.6f, 1.9f, W_), s.W(0.9f, 1.35f, W_), 0.34f, 0.7f); StepPaper(true); Scraps(46, i => s.W(-1.7f + 3.4f * Rnd(i * 1.7f), 0.03f, W_ + 0.2f + 1.9f * Rnd(i * 2.3f)), i => Vector3.zero, i => i % 3 == 0 ? Cream : new Color(0.20f, 0.36f, 0.22f), 0.085f); }
                if (At(t, on)) { Mark("CLICKON"); back?.Invoke(); back = null; Veil(0f); Both(p => { p.still = false; p.Feel("neutral", 6f, 0.5f, true); p.Now("pupil", 0.8f); }); pP.Feel("empty", 12f, 0.6f); pP.still = true; }
                if (At(t, on + 0.55f)) { pP.look = s.W(1.6f, 1.5f, W_ + 0.2f); Mark("eyes"); } if (At(t, on + 1.15f)) { pP.look = A.Mid; pP.Feel("suspect", 5f, 0.6f); pP.To("UpArm.R 0 -30 20; LoArm.R 0 10 50; Fingers.R 0 -80 0; UpArm.L 14 52 22; LoArm.L 0 0 -100; Fingers.L 0 60 0; S 8; C 6 0 -6; HD 2", 4f, 0.6f); } if (At(t, on + 1.40f)) { pA.Kick("squash", -2f); pA.look = B.Mid; pB.look = A.Mid; Mark("meowB"); pB.Go("mouth", 0.6f, 9f, 0.6f); } if (At(t, on + 1.62f)) pB.Go("mouth", 0f, 9f, 0.8f);
                StepSparks(); StepPaper(); Flutter(0.8f, 3.07f);
            }, t => { if (t < off) Smile_(1f); else if (t < on) lips.Off(); else Smile_(1f - S(on + 0.05f, on + 0.5f, t)); },
            t => { View(s, 0.18f, 1.15f, 2.0f, 0.10f, 1.10f, W_, 50f); VeilAt(); Focus(0f); },
            t => { View(s, 0.14f, 1.42f, 2.1f, 0.06f, 0.95f, W_, 48f); VeilAt(); Focus(0f); },
            t => { View(s, 0.10f, 0.60f, 1.75f, 0.06f, 0.98f, W_, 56f); VeilAt(); Focus(0f); },
            t => { View(s, 0.55f, 0.75f, 1.6f, 0.0f, 0.95f, W_, 52f); VeilAt(); Focus(0f); }); Veil(0f); pP.life = 1f; pP.still = false;
        }

        // 12. Stuck. The black cat has all the time in the world.
        static IEnumerator TC()
        {
            Set s = KitN; Lit(s); Clear(new Bounds(s.W(0.3f, 0.7f, 0.3f), V(5f, 1.6f, 2.9f)), 1.6f); Fill(1.35f); lips = new DrawnMouth(pP); lips.Off(); Vector3 m = s.W(0.85f, 0f, -0.55f); var glue = Toon(new Color(1.30f, 1.24f, 0.98f)); var pud = Group("Glue", m, 0f); foreach (var (x, z, r) in new[] { (0f, 0f, 1.15f), (0.45f, 0.15f, 0.6f), (-0.42f, -0.12f, 0.7f), (0.1f, 0.42f, 0.5f), (-0.2f, 0.35f, 0.42f) }) Prim(PrimitiveType.Cylinder, pud.transform, V(x, 0.008f, z), V(r, 0.010f, r), glue); var strings = Enumerable.Range(0, 10).Select(i => Prim(PrimitiveType.Capsule, null, m, Vector3.one * 0.01f, glue)).ToArray();
            Man(m.x, m.z, s.yaw + 18f, "StuckGlue", Mood.Angry); pP.Feel("angry", 6f, 0.5f, true); P.body.Clips.Play("StuckGlue", 0f, 1.25f, true); Vector3 b0 = s.W(2.3f, 0.02f, 0.62f), b1 = s.W(-0.45f, 0.02f, 0.55f), b2 = s.W(-1.12f, 0.02f, -1.35f), door = s.W(-1.12f, 0.02f, -2.55f); Put(B, s, 2.3f, 0.62f, 90f); pB.Feel("bored", 6f, 0.5f, true); pB.Tail("hook"); yield return Settle(24);
            var path = new Func<float, Vector3>(u => u < 0.62f ? Vector3.Lerp(b0, b1, u / 0.62f) : Vector3.Lerp(b1, b2, (u - 0.62f) / 0.38f)); float dist = 0f; float full = (b1 - b0).magnitude + (b2 - b1).magnitude;
            yield return Take("take your time", 3.75f, t =>
            {
                float v = 1.42f, stop = 2.70f, go2 = 3.08f; float d = v * (Mathf.Min(t, stop) + 0.65f); dist = Mathf.Clamp(d, 0f, full); Vector3 at, ahead; float a1 = (b1 - b0).magnitude; at = dist < a1 ? Vector3.Lerp(b0, b1, dist / a1) : Vector3.Lerp(b1, b2, (dist - a1) / (full - a1)); ahead = dist + 0.35f < a1 ? b1 - b0 : b2 - b1; 
                bool walking = dist < full - 0.01f && t < stop; if (t < go2) { B.transform.position = at; B.transform.rotation = Quaternion.RotateTowards(B.transform.rotation, Quaternion.LookRotation(ahead), 420f / Fps); } if (t > -0.65f && walking) B.Clips.Gait("Walk", v, 0.15f); else if (t < go2) B.Clips.Play("Idle", 0.2f);
                if (At(t, 0.55f)) { pB.look = pP.head.position; pB.Go("open", 0.42f); Mark("eyes"); } if (At(t, 1.15f)) { pB.look = null; pB.Go("open", 0.34f); } if (At(t, stop - 0.02f)) { pB.look = pP.head.position; Mark("lookback"); } if (At(t, stop + 0.28f)) { pB.Go("open", 0.04f, 7f, 0.8f); } if (At(t, stop + 0.42f)) pB.Go("open", 0.5f, 7f, 0.8f);
                if (t > go2) { pB.look = null; float k = S(go2, go2 + 0.62f, t); B.transform.position = Vector3.Lerp(b2, door, k); B.transform.rotation = Quaternion.RotateTowards(B.transform.rotation, Quaternion.LookRotation(door - b2), 700f / Fps); B.Clips.Gait("Walk", 1.9f, 0.1f); if (At(t, go2 + 0.12f)) Mark("flap"); }
                if (Tick(t, -0.8f, 4f, 0.47f, out int i)) { Mark("squelch"); pP.Kick("squash", i % 2 == 0 ? 3.5f : -2f); } if (t > 0.15f && t < 1.75f) { pP.look = B.Mid; pP.reachR = Vector3.Lerp(pP.Bone("Hand.R").position, B.Mid + V(0f, 0.25f, 0f), 0.75f); if (At(t, 0.2f)) pP.Add("S 16; C 8; HD -12", 4f, 0.5f); pP.Hand('R', Mathf.Repeat(t, 0.3f) < 0.15f ? "open" : "fist"); } if (At(t, 1.75f)) { pP.reachR = null; pP.Add(""); pP.Feel("hurt", 6f, 0.5f); pP.look = door; pP.Hand('R', ""); } if (At(t, 3.1f)) { pP.Feel("empty", 6f, 0.6f); Mark("sigh"); }
            }, t =>
            {
                int n = 0; foreach (var ft in new[] { "Foot.L", "Foot.R" }) { var f = pP.Bone(ft).position; for (int k = 0; k < 5; k++) { Vector3 g = V(f.x + 0.10f * (k - 2) * 0.6f, 0.012f, f.z + 0.05f * Mathf.Sin(k * 2f)), top = f + V(0.05f * (k - 2) * 0.6f, -0.02f, 0f); var st = strings[n++].transform; float h = (top - g).magnitude; st.position = (top + g) * 0.5f; st.rotation = Quaternion.FromToRotation(Vector3.up, top - g); st.localScale = V(0.028f / (1f + 5f * h), h * 0.5f, 0.028f / (1f + 5f * h)); } }
            },
            t => { View(s, -0.25f, 0.32f, 1.95f, 0.05f, 0.78f, -1.2f, 52f); Focus(0f); },
            t => { View(s, -0.10f, 0.28f, 1.85f, 0.02f, 0.80f, -1.2f, 54f); Focus(0f); },
            t => { View(s, 0.0f, 0.55f, 2.3f, 0.0f, 0.86f, -1.2f, 46f); Focus(0f); },
            t => { View(s, -1.72f, 0.34f, 1.15f, 0.12f, 0.74f, -0.9f, 54f); Focus(0f); });
        }
    }
}
