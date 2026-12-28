using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>Trailer, shot 8 (the real split screen, real controls, real HUD) and the ten gags of shot 15.</summary>
    public static partial class ShortsStudio
    {
        // 8. Nothing staged here: two pads, two cats, the game's own cameras, HUD and painter.
        static IEnumerator T08()
        {
            HouseLamps.Focus = null; if (fill != null) Fill(0f); Tint(B, 1f / 1.55f); foreach (var q in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.name == "CatsCanvas") log.AppendLine("canvas " + q.renderMode + " " + q.enabled);
            Free(A, -9.35f, 0.6f, -90f); Free(B, 9.0f, 0.28f, 180f); Clean(); foreach (var p in new[] { pA, pB, pP }) p.Small(); Man(7.2f, 2.2f, 90f, "Idle", Mood.Calm, Tool.None, 3.05f); P.Script(false); foreach (var c in R.cameras) { var k = c.GetComponent<Camera>(); k.enabled = false; } CatsRound.Instance.cats[0].cam?.Snap(); CatsRound.Instance.cats[1].cam?.Snap();
            var hud = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name == "CatsCanvas"); var ui = new GameObject("FilmHud").AddComponent<Camera>(); ui.enabled = false; ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = new Color(0f, 0f, 0f, 0f); ui.cullingMask = 1 << 30; ui.allowHDR = false; ui.GetUniversalAdditionalCameraData().renderPostProcessing = false; ui.nearClipPlane = 0.1f; ui.farClipPlane = 10f; ui.transform.position = V(0f, -200f, 0f);
            hud.renderMode = RenderMode.ScreenSpaceCamera; hud.worldCamera = ui; hud.planeDistance = 1f; hud.enabled = true; foreach (var x in hud.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 30;
            int w = Mathf.RoundToInt(1920 * scale / 2f) * 2, h = Mathf.RoundToInt(1080 * scale / 2f) * 2; var half = new RenderTexture[2]; for (int i = 0; i < 2; i++) half[i] = new RenderTexture(w / 2, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var top = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var l = Open('a'); var x0 = new Texture2D(w / 2, h, TextureFormat.RGB24, false); var x1 = new Texture2D(w, h, TextureFormat.RGBA32, false);
            ui.targetTexture = top; int n = Mathf.RoundToInt(5.75f * Fps); rolling = true; Mark("split", "shot"); var full = new byte[w * h * 3];
            for (int i = -Mathf.RoundToInt(1f * Fps); i < n; i++)
            {
                float t = i / Fps - Air; MatchStateController.Instance.DebugSetTimeRemaining(52.4f - Mathf.Max(0f, t)); pa.Next.pawHeld = true; pb.Next.pawHeld = true; pa.Next.move = new Vector2(t > 0.2f ? 1f : 0f, 0.25f); pb.Next.move = new Vector2(t > 0.6f ? 1f : 0f, 0.25f); if (At(t, 2.6f)) pa.Next.jump = true; yield return null; if (i < 0) continue; Canvas.ForceUpdateCanvases();
                for (int k = 0; k < 2; k++)
                {
                    var c = R.cameras[k].GetComponent<Camera>(); var was = c.rect; c.rect = new Rect(0f, 0f, 1f, 1f); c.aspect = (w / 2f) / h; c.targetTexture = half[k]; c.Render(); c.targetTexture = null; c.rect = was; var old = RenderTexture.active; RenderTexture.active = half[k]; x0.ReadPixels(new Rect(0, 0, w / 2, h), 0, 0); RenderTexture.active = old; var raw = x0.GetRawTextureData<byte>();
                    for (int y = 0; y < h; y++) Unity.Collections.NativeArray<byte>.Copy(raw, y * (raw.Length / h), full, (y * w + k * w / 2) * 3, w / 2 * 3);
                }
                ui.Render(); { var old = RenderTexture.active; RenderTexture.active = top; x1.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old; var px = x1.GetRawTextureData<byte>(); for (int q = 0, r = 0; q < px.Length; q += 4, r += 3) { int a = px[q + 3]; if (a == 0) continue; for (int e = 0; e < 3; e++) full[r + e] = (byte)Mathf.Min(255, px[q + e] + full[r + e] * (255 - a) / 255); } }
                int line = Mathf.Max(1, w / 640); for (int y = 0; y < h; y++) for (int e = -line; e < line; e++) { int r = (y * w + w / 2 + e) * 3; full[r] = 24; full[r + 1] = 20; full[r + 2] = 26; }
                l.pipe.Write(full, 0, full.Length); frame++;
            }
            rolling = false; pa.Next = default; pb.Next = default; P.Script(true); hud.renderMode = RenderMode.ScreenSpaceOverlay; Tint(B, 1.55f);
        }

        const string Leap = "FL -78 8 10; FR -62 8 10; BL 62 10 0; BR 74 10 0; H -6; C -4; N 6; HD 8; T 24 10 4 0 0 0; E -16; lift .04";
        static void Splat(Vector3 at, Color c, int n = 16) { for (int i = 0; i < n; i++) { float a = i * 2.4f, r = 0.10f + 0.5f * Rnd(i * 1.3f); Prim(PrimitiveType.Cylinder, null, at + V(Mathf.Cos(a) * r, 0.006f, Mathf.Sin(a) * r), V(0.12f + 0.28f * Rnd(i * 2.2f), 0.006f, 0.12f + 0.28f * Rnd(i * 2.2f)), Toon(c)); } }

        // the cover: he has just understood. They have understood long ago.
        static IEnumerator TP()
        {
            Set s = Living; Stage1(); Fill(0.75f); MyPaper(); foreach (var (x0, y0, x1, y1) in new[] { (1.75f, 2.55f, 0.75f, 0.75f), (1.15f, 2.6f, 0.20f, 0.85f), (0.55f, 2.6f, -0.35f, 0.95f) }) Gash(LW, s.W(x0, y0, WallL), s.W(x1, y1, WallL), 0.15f, 0.4f); StepPaper(true); lips = new DrawnMouth(pP);
            PutMan(s, 0.45f, WallL + 1.0f, -4f, "Idle", Mood.Alarmed); pP.Cut("S -4; C -2; HD 6; UpArm.L 0 -30 -30; UpArm.R 0 30 30; LoArm.L 0 -60 -70; LoArm.R 0 60 70"); pP.Feel("panic", 6f, 0.5f, true); pP.Hand('L', "open").Hand('R', "open"); Put(A, s, -0.30f, WallL + 2.45f, 10f); Put(B, s, 1.10f, WallL + 2.45f, -10f); Both(p => { p.Cut("tall"); p.Feel("smug", 6f, 0.5f, true); }); pA.Feel("happy", 6f, 0.5f, true); pA.Go("low", 0.1f); Scraps(40, i => s.W(-1.6f + 3.6f * Rnd(i * 1.7f), 0.02f, WallL + 0.2f + 2.2f * Rnd(i * 2.3f)), i => Vector3.zero, i => i % 3 == 0 ? Cream : new Color(0.17f, 0.34f, 0.30f), 0.09f); Flutter(); yield return Settle(16); Vector3 lens = s.W(0.1f, 0.85f, WallL + 4f);
            yield return Take("cover", 0.6f, t => { Both(p => p.look = lens); pP.look = lens; pP.still = pA.still = pB.still = true; pP.reachL = pP.head.position + s_(s, -0.33f, 0.30f, 0.05f); pP.reachR = pP.head.position + s_(s, 0.33f, 0.30f, 0.05f); }, t => lips.Set(0.100f, 0.105f, -0.1f, 0f, 0.3f, 0.3f, 0.3f, 0f, 1f, 1f), t => { View(s, 0.35f, 0.75f, WallL + 4.0f, 0.35f, 0.95f, WallL, 50f); Focus(0f); },
            t => { View(s, 0.02f, 0.62f, WallL + 4.1f, 0.02f, 1.02f, WallL, 42f); Focus(0f); }, t => { View(s, 0.17f, 0.62f, WallL + 4.1f, 0.17f, 1.02f, WallL, 42f); Focus(0f); });
        }

        /// <summary>Ten gags, a beat of air each. k = its number.</summary>
        static IEnumerator Gag_(int k)
        {
            Fill(1.4f); lips = new DrawnMouth(pP); lips.Off(); const float B1 = BeatS;
            switch (k)
            {
                case 0:     // through the cat door, and the man after her
                {
                    Set s = new Set(4.6f, 0f, 2.6f, 180f); Lit(s); Clear(new Bounds(s.W(0.6f, 0.7f, 0.3f), V(6f, 1.6f, 2.9f)), 1.6f); Vector3 door = s.W(-0.82f, 0.02f, -2.6f), a0 = s.W(3.2f, 0.02f, -0.9f), a1 = s.W(-0.55f, 0.02f, -1.35f); Put(A, s, 3f, -0.9f, 90f); pA.Feel("happy", 6f, 0.5f, true); Vector3 m0 = s.W(4.4f, 0f, -1.0f), m1 = s.W(-0.62f, 0f, -1.40f); Man(m0.x, m0.z, s.yaw + 90f, "Run", Mood.Angry); pP.Feel("angry", 6f, 0.5f, true); yield return Settle(10); const float inn = 0.42f, hit = 0.9375f;
                    yield return Take("gag vent", 1.41f, t =>
                    {
                        float d = (a1 - a0).magnitude, v = 6.6f, u = d - (inn - 0.12f - t) * v; if (t < inn - 0.12f) { Along(A.transform, a0, a1, Mathf.Clamp01(u / d)); A.Clips.Gait("Run", v, 0.03f); } else { float q = Mathf.InverseLerp(inn - 0.12f, inn + 0.10f, t); A.transform.position = Vector3.Lerp(a1, door, q) + V(0f, 0.12f * Mathf.Sin(Mathf.PI * q), 0f); A.transform.rotation = Quaternion.RotateTowards(A.transform.rotation, Quaternion.LookRotation(door - a1), 1400f / Fps); } if (At(t, inn)) Mark("flap");
                        float dm = (m1 - m0).magnitude, um = dm - (hit - t) * 5.6f; if (t < hit) { Along(P.transform, m0, m1, Mathf.Clamp01(um / dm)); P.body.Clips.Gait("Run", 6f, 0.03f); if (At(t, hit - 0.30f)) { pP.To("UpArm.L 0 -10 -86; UpArm.R 0 10 86; S 30; H 30; HD -30; LL 30 20 0; LR 40 30 0", 9f, 0.5f); Mark("dive"); } if (t > hit - 0.30f) P.transform.rotation = Quaternion.RotateTowards(P.transform.rotation, Quaternion.Euler(0f, s.yaw + 180f, 0f), 500f / Fps); }
                        if (At(t, hit)) { Mark("BONK"); pP.To("UpArm.L 0 -70 0; UpArm.R 0 70 0; LoArm.L 0 0 0; LoArm.R 0 0 0; H 0; S 0; HD 0; LL 0 0 0; LR 0 0 0", 14f, 0.35f); pP.Kick("squash", 9f); P.transform.rotation = Quaternion.Euler(0f, s.yaw + 180f, 0f); P.transform.position = s.W(-0.70f, 0f, -1.62f); var w = s.W(-0.7f, 1.1f, -1.4f); Burst("star", w, 7, 0.2f, 1.9f, 0.6f); }
                    }, null, t => { View(s, -0.45f, 0.9f, 1.75f, -0.45f, 0.95f, -2f, 50f); Focus(0f); }, t => { View(s, -0.15f, 0.85f, 1.35f, -0.35f, 0.92f, -2f, 50f); Focus(0f); if (t > hit && t < hit + 0.2f) Shake(3f); }, t => { View(s, -1.0f, 0.55f, 1.0f, -0.2f, 0.85f, -2f, 58f); Focus(0f); if (t > hit && t < hit + 0.2f) Shake(3f); }); break;
                }
                case 1:     // off the ladder, by way of his hat
                {
                    Set s = Living; Stage1(); Fill(0.55f); PutMan(s, -0.05f, -0.9f, 0f, "Idle", Mood.Angry); pP.Cut("m_shield"); pP.Feel("angry", 6f, 0.5f, true); Put(A, s, 1.35f, -1.2f, 90f, 1.62f); pA.ground = false; pA.Cut("crouch"); pA.Feel("happy", 6f, 0.5f, true); yield return Settle(10); const float go = 0.20f, land = 0.62f, off = 0.80f; Vector3 from = s.W(1.35f, 1.55f, -1.2f);
                    yield return Take("gag ladder", 1.41f, t =>
                    {
                        Vector3 top = P.HeadPoint + V(0f, 0.02f, 0f); if (At(t, -0.9f)) pP.look = A.Mid; if (At(t, go)) { Mark("jump"); pA.Cut(Leap); } if (t < go) A.transform.position = from; else if (t < land) { float q = Mathf.InverseLerp(go, land, t); A.transform.position = Vector3.Lerp(from, top, q) + V(0f, 0.55f * 4f * q * (1f - q) * 0.6f, 0f); pP.look = A.Mid; if (At(t, land - 0.2f)) { pP.To("UpArm.L 0 -60 -20; UpArm.R 0 60 20; LoArm.L 0 -30 0; LoArm.R 0 30 0; S -4", 10f, 0.5f); pP.Feel("panic", 9f, 0.5f); } }
                        else if (t < off) A.transform.position = top; else { float q = (t - off) / 0.5f; A.transform.position = top + s_(s, -3.0f * q, 1.9f * q - 3.2f * q * q, 1.0f * q); } A.transform.rotation = Quaternion.Euler(0f, s.yaw + 90f, 0f) * Quaternion.Euler(t > off ? 20f : 0f, 0f, 0f); if (At(t, land)) { Mark("boing"); pP.Kick("squash", -11f); pA.Cut("crouch"); pP.still = true; } if (At(t, off)) { Mark("jump"); pA.Cut(Leap); pP.Kick("squash", 9f); } if (At(t, off + 0.2f)) { pP.Feel("empty", 9f, 0.6f); pP.To("@m_stand", 7f, 0.5f); pP.look = null; }
                    }, null, t => { View(s, 0.15f, 1.25f, 1.9f, 0.10f, 1.35f, -1f, 50f); Focus(0f); }, t => { View(s, 0.15f, 1.15f, 1.6f, 0.12f, 1.42f, -1f, 52f); Focus(0f); }, t => { View(s, -0.5f, 0.6f, 1.2f, 0.12f, 1.45f, -1f, 58f); Focus(0f); }); pA.ground = true; break;
                }
                case 2:     // the slipper. Bordo bows
                {
                    Set s = Dining; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.2f), V(5.4f, 1.9f, 5.4f)), 3.4f); PutMan(s, 0.55f, -1.6f, 8f, "Hurl", Mood.Angry); pP.Feel("angry", 6f, 0.5f, true); Put(B, s, -0.25f, 0.75f, 0f); pB.Cut("sit"); pB.Feel("bored", 6f, 0.5f, true); var sl = SlipperProp(); yield return Settle(10); const float thr = 0.47f, pass = 0.80f; Vector3 a = Vector3.zero, b = s.W(-0.28f, 0.62f, 0.72f), c = s.W(-0.22f, 0.66f, 1.80f);
                    yield return Take("gag slipper", 1.41f, t =>
                    {
                        if (At(t, thr - 0.40f)) { P.body.Clips.Play("Hurl", 0f, 1.0f, true); Mark("windup"); } if (At(t, thr)) { Mark("throw"); } if (At(t, -0.9f)) pB.look = s.W(0f, 0.5f, 3f);
                        if (At(t, pass - 0.13f)) { pB.To("@sit; H -8; S 22; C 20; N 22; HD 8; lift -.05", 12f, 0.5f); pB.Go("open", 0.03f, 12f, 0.8f); } if (At(t, pass + 0.10f)) { pB.To("sit", 7f, 0.5f); pB.Go("open", 0.5f, 6f, 0.7f); } if (At(t, thr + 0.52f)) { P.body.Clips.Play("Tantrum", 0.1f, 1.4f); }
                    }, t => { if (t < thr) { var h = pP.Bone("Fingers.R"); sl.transform.SetPositionAndRotation(h.position, h.rotation); a = h.position; } else { float q = Mathf.InverseLerp(thr, pass, t), q2 = Mathf.InverseLerp(pass, pass + 0.17f, t); sl.transform.position = q < 1f ? Vector3.Lerp(a, b, q) + V(0f, 0.35f * Mathf.Sin(Mathf.PI * q), 0f) : Vector3.LerpUnclamped(b, c, q2 * 1.5f); sl.transform.rotation = Quaternion.Euler((t - thr) * 1100f, s.yaw + 20f, 20f); if (At(t, pass)) Mark("swish"); } },
                    t => { View(s, 0.0f, 0.62f, 2.0f, 0.08f, 0.80f, -1f, 48f); Focus(0f); }, t => { View(s, -0.12f, 0.55f, 1.95f, 0.10f, 0.78f, -1f, 48f); Focus(0f); }, t => { View(s, 1.3f, 0.7f, 1.6f, 0f, 0.8f, -0.6f, 50f); Focus(0f); }); break;
                }
                case 3:     // he slides past, on his back, like a curling stone
                {
                    Set s = HallS; Lit(s); HallOpen(); Put(A, s, -1.15f, -0.45f, 10f); Put(B, s, 1.25f, -0.45f, -10f); Both(p => { p.Cut("sit"); p.Feel("neutral", 6f, 0.5f, true); }); pB.Feel("bored", 6f, 0.5f, true); PutMan(s, -4f, 0.1f, 90f, "Run", Mood.Alarmed); pP.Feel("panic", 6f, 0.5f, true); Splat(s.W(-1.9f, 0f, 0.15f), new Color(0.95f, 0.80f, 0.20f)); yield return Settle(10); float x = -4.6f;
                    yield return Take("gag slide", 1.41f, t =>
                    {
                        float slip = 0.12f; x = t < slip ? -1.9f - (slip - t) * 5.6f : -1.9f + 4.9f * (t - slip) * (1f - 0.16f * (t - slip)); P.transform.position = s.W(x, t < slip ? 0f : 0.16f, 0.25f); if (t < slip) { P.transform.rotation = Quaternion.Euler(0f, s.yaw - 90f, 0f); P.body.Clips.Gait("Run", 6f, 0.03f); } if (At(t, slip)) { Mark("slip"); pP.ground = false; pP.To("UpArm.L 0 -70 -10; UpArm.R 0 70 10; LL -60 20 0; LR -84 10 0; HD -10; S 10", 10f, 0.45f); }
                        if (t >= slip) { float q = Out3(slip, slip + 0.28f, t); P.transform.rotation = Quaternion.Euler(0f, s.yaw - 90f + 210f * Mathf.Max(0f, t - slip - 0.15f), 0f) * Quaternion.Euler(-78f * q, 0f, 0f); if (At(t, slip + 0.26f)) { Mark("thudBig"); pP.Kick("squash", -5f); } if (Tick(t, slip + 0.2f, 1.4f, 0.12f, out int g)) pP.Add(g % 2 == 0 ? "LL -20 0 0; LR 20 0 0" : "LL 20 0 0; LR -20 0 0", 9f, 0.5f); } Both(p => p.look = P.HeadPoint);
                    }, null, t => { View(s, 0.0f, 0.85f, 3.2f, 0f, 0.85f, -0.6f, 40f); Through(2.46f); Focus(0f); }, t => { View(s, 0.02f, 0.62f, 2.9f, 0.02f, 0.72f, -0.6f, 38f); Through(2.16f); Focus(0f); }, t => { View(s, 2.2f, 0.4f, 1.6f, -0.2f, 0.6f, -0.2f, 52f); Focus(0f); }); pP.ground = true; break;
                }
                case 4:     // it was him
                {
                    Set s = Living; Stage1(); Fill(0.6f); MyPaper(); Claws3(LW, s.W(0.44f, 1.72f, WallL), s.W(-0.52f, 0.88f, WallL), 1f, 0.2f, 0.14f); StepPaper(true); Put(A, s, 0.34f, WallL + 0.7f, 0f); Put(B, s, -0.34f, WallL + 0.7f, 0f); pA.Cut("sit"); pB.Cut("sit"); pA.Feel("neutral", 6f, 0.5f, true); pB.Feel("bored", 6f, 0.5f, true); PutMan(s, 1.12f, WallL + 1.0f, 240f, "Idle", Mood.Suspicious); pP.Cut("@m_lean"); pP.Feel("suspect", 6f, 0.5f, true); yield return Settle(12); const float point = 0.30f;
                    yield return Take("gag framed", 0.95f, t => { Vector3 lens = s.W(0f, 0.6f, 1.2f); if (At(t, -0.9f)) { pA.look = lens; pB.look = lens; pP.look = A.Mid; } if (At(t, point - 0.06f)) { pA.To("@sit; H -46; FR -88 -4 8 0 60; C 0 -4 -16; HD 6 0 10", 11f, 0.42f); pA.Feel("lie", 9f, 0.5f); Mark("point"); } if (t > point - 0.06f) pA.reachR = pA.head.position + s_(s, -0.42f, 0.06f, 0.14f); if (At(t, point + 0.10f)) { pP.look = B.Mid; pP.Feel("angry", 9f, 0.5f); } if (At(t, point + 0.18f)) { pB.look = pA.head.position; pB.Feel("empty", 10f, 0.5f); pB.Kick("hop", 0.7f); Mark("gasp"); } if (At(t, point + 0.42f)) pB.Go("mouth", 0.6f, 9f, 0.5f); },
                    null, t => { View(s, 0.12f, 0.68f, WallL + 2.3f, 0.14f, 0.78f, WallL, 40f); Focus(0f); }, t => { View(s, 0.05f, 0.60f, WallL + 2.0f, 0.08f, 0.68f, WallL, 40f); Focus(0f); }, t => { View(s, -0.6f, 0.52f, WallL + 1.95f, 0.1f, 0.60f, WallL + 0.5f, 46f); Focus(0f); }); break;
                }
                case 5:     // the roller in the air
                {
                    Set s = Kids; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.2f), V(5.4f, 1.9f, 5.4f)), 3.4f); var roll = Loot(); Put(B, s, 1.5f, -0.6f, 90f); pB.ground = false; pB.Cut(Leap); pB.Feel("manic", 6f, 0.5f, true); PutMan(s, -0.55f, -1.0f, -60f, "Idle", Mood.Alarmed); pP.Cut("m_shock"); pP.Feel("panic", 6f, 0.5f, true); yield return Settle(10); const float got = 0.52f; var sock = SfUtil.FindDeep(B.transform, "LootSocket"); Vector3 Fly(float t) => s.W(Mathf.LerpUnclamped(-1.7f, 0.72f, t / got), 1.15f + 0.42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / got * 0.8f + 0.1f)), -0.30f);
                    yield return Take("gag flying", 0.95f, t => { float q = (t - got) * 2.6f; B.transform.SetPositionAndRotation(s.W(0.92f - q, 0.92f - 1.6f * (t - got) * (t - got) * 2.2f, -0.35f), Quaternion.Euler(0f, s.yaw + 90f, 0f) * Quaternion.Euler(t < got ? -22f : 12f, 0f, 0f)); if (At(t, got)) { Mark("catch"); pB.Kick("squash", 3f); pP.Feel("empty", 9f, 0.5f); } if (At(t, 0f)) Mark("throw"); pP.look = t < got ? Fly(t) : B.Mid; }, t => { if (t < got) { roll.transform.position = Fly(t); roll.transform.rotation = Quaternion.Euler(0f, s.yaw, t * 900f) * Quaternion.Euler(0f, 90f, 90f); } else roll.transform.SetPositionAndRotation(sock.position, B.transform.rotation * Quaternion.Euler(0f, 90f, 90f)); },
                    t => { View(s, 0.1f, 0.95f, 1.7f, 0.05f, 1.15f, -1f, 50f); Focus(0f); }, t => { View(s, 0.15f, 0.70f, 1.35f, 0.10f, 1.12f, -1f, 52f); Focus(0f); }, t => { View(s, -0.9f, 0.7f, 1.0f, 0.3f, 1.1f, -0.6f, 56f); Focus(0f); }); pB.ground = true; break;
                }
                case 6:     // the bucket misses. He is so happy. The paint does not miss
                {
                    Set s = DinS; Lit(s); Clear(new Bounds(V(0f, 0.7f, 2.9f), V(6.4f, 1.7f, 4.4f)), 3.4f); var pail = Pail(); pail.transform.localScale *= 1.2f; PutMan(s, -0.25f, 0.1f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_shock"); pP.Feel("panic", 6f, 0.5f, true); yield return Settle(10); const float hit = 0.24f; Vector3 g = s.W(0.62f, 0.02f, 0.35f); var paint = new Color(1f, 0.80f, 0.18f); GameObject mask = null;
                    yield return Take("gag missed", 0.95f, t => { if (At(t, hit)) { Mark("CLANG"); Splat(g, paint, 20); JuiceVfxPool.Play(Vfx.BigSplat, g + V(0f, 0.25f, 0f), Quaternion.LookRotation(Vector3.up), paint, 1.6f); for (int i = 0; i < 12; i++) { float q = 0.025f + 0.045f * Rnd(i * 1.7f); var o = Prim(PrimitiveType.Sphere, null, g, V(q, q * 2.2f, q), Toon(paint)); bits.Add(new Bit { t = o.transform, p = g + V(0f, 0.2f, 0f), v = s_(s, -2.6f * Rnd(i * 2.3f) + 0.7f, 2.5f + 2.6f * Rnd(i * 1.1f), 1.2f * Rnd(i * 3.1f)), spin = V(90f, 0f, 0f), phase = i }); } } if (At(t, hit + 0.10f)) { pP.Feel("happy", 9f, 0.5f); pP.look = pail.transform.position; pP.To("m_hips", 9f, 0.45f); } if (At(t, hit + 0.40f)) { Mark("splat"); JuiceVfxPool.Play(Vfx.BigSplat, pP.head.position + s_(s, 0f, 0.2f, 0.25f), Quaternion.LookRotation(s_(s, 0f, 0f, 1f)), paint, 0.9f); pP.Feel("empty", 14f, 0.6f); pP.look = s.W(0f, 1.4f, 3f); pP.still = true; mask = Group("PaintFace"); foreach (var (x, y, r) in new[] { (0.00f, 0.27f, 0.34f), (-0.09f, 0.15f, 0.22f), (0.10f, 0.12f, 0.21f), (0.15f, 0.33f, 0.18f), (-0.16f, 0.36f, 0.17f), (0.02f, 0.00f, 0.16f) }) Prim(PrimitiveType.Sphere, mask.transform, V(x, y, 0.235f), V(r, r * 1.1f, 0.07f), Toon(paint)); pP.Put(mask.transform, Vector3.zero, Quaternion.identity); pP.Kick("squash", -4f); } Flutter(6f, 0.02f, 0.8f); }, t => { float q = Mathf.InverseLerp(-0.35f, hit, t), b2 = Mathf.InverseLerp(hit, hit + 0.34f, t); pail.transform.position = Vector3.Lerp(g + V(0f, 3.4f, 0f), g + V(0f, 0.12f, 0f), q * q) + V(0f, 0.30f * Mathf.Sin(Mathf.PI * b2), 0f); pail.transform.rotation = Quaternion.Euler(0f, 30f, 60f * q + 30f * b2); if (t > hit + 0.1f && t < hit + 0.4f) Smile_(1f); else if (t >= hit + 0.4f) lips.Off(); },
                    t => { View(s, 0.15f, 1.0f, 2.6f, 0.12f, 1.05f, 0f, 46f); Focus(0f); }, t => { View(s, 0.10f, 1.05f, 2.35f, 0.08f, 1.10f, 0f, 46f); Focus(0f); if (t > hit && t < hit + 0.2f) Shake(3f); }, t => { View(s, 0.9f, 0.45f, 1.9f, -0.05f, 1.0f, 0f, 54f); Focus(0f); if (t > hit && t < hit + 0.2f) Shake(3f); }); break;
                }
                case 7:     // full speed into the paste
                {
                    Set s = KitN; Lit(s); Clear(new Bounds(s.W(0.3f, 0.7f, 0.3f), V(6f, 1.6f, 2.9f)), 1.6f); Vector3 m = s.W(0.35f, 0f, -0.35f); Splat(m, new Color(1.30f, 1.24f, 0.98f), 18); Vector3 m0 = s.W(3.4f, 0f, -0.35f); Man(m0.x, m0.z, s.yaw + 90f, "Run", Mood.Angry); pP.Feel("angry", 6f, 0.5f, true); Put(A, s, -1.72f, 0.05f, 55f); pA.Cut("sit"); pA.Feel("smug", 6f, 0.5f, true); yield return Settle(10); const float stick = 0.24f, flat = 0.56f;
                    yield return Take("gag glued", 0.95f, t => { pA.look = P.HeadPoint; if (t < stick) { P.transform.position = Vector3.LerpUnclamped(m, m0, (stick - t) * 5.8f / 3.05f); P.transform.rotation = Quaternion.Euler(0f, s.yaw + 90f, 0f); P.body.Clips.Gait("Run", 6f, 0.03f); } if (At(t, stick)) { Mark("squelchBig"); pP.ground = false; pP.To("UpArm.L 0 -60 -60; UpArm.R 0 60 60; LL 0 0 0; LR 0 0 0; HD -20", 12f, 0.5f); pP.Feel("panic", 12f, 0.5f); pP.Kick("squash", 6f); } if (t > stick) { float q = Mathf.InverseLerp(stick + 0.05f, flat, t); P.transform.position = m; P.transform.rotation = Quaternion.Euler(0f, s.yaw + 90f, 0f) * Quaternion.Euler(86f * q * q, 0f, 0f); if (At(t, flat)) { Mark("thudBig"); pP.Kick("squash", 5f); pA.Kick("hop", 0.9f); Dust(s.W(-0.6f, 0.1f, 0.2f)); } } },
                    null, t => { View(s, -0.35f, 0.72f, 2.3f, -0.35f, 0.82f, -1f, 48f); Focus(0f); }, t => { View(s, -0.40f, 0.55f, 2.15f, -0.40f, 0.76f, -1f, 47f); Focus(0f); if (t > flat && t < flat + 0.2f) Shake(3f); }, t => { View(s, -2.0f, 0.35f, 0.9f, 0.2f, 0.75f, -0.4f, 58f); Focus(0f); if (t > flat && t < flat + 0.2f) Shake(3f); }); pP.ground = true; break;
                }
                case 8:     // lights
                {
                    Set s = StudyW; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.6f), V(4.0f, 2.2f, 3.6f)), 3f); MyPaper(); const string Z = "Study_Attic"; const float W_ = -1.70f; PutMan(s, 0f, W_ + 1.05f, 0f, "Idle", Mood.Alarmed); pP.Cut("@m_stand; UpArm.L 0 -10 -60; UpArm.R 0 10 60; LoArm.L 0 -20 -20; LoArm.R 0 20 20"); pP.Feel("panic", 6f, 0.5f, true); Gash(Z, s.W(-1.2f, 1.5f, W_), s.W(1.2f, 1.6f, W_), 0.6f, 0.6f); StepPaper(true); Put(A, s, -0.42f, W_ + 1.2f, 0f, 1.05f); Put(B, s, 0.42f, W_ + 1.2f, 0f, 1.05f); Both(p => { p.ground = false; p.Cut("@up; FL -120 0 0 -30 0; FR -120 0 0 30 0; BL 20 20 0 -20 0; BR 20 20 0 20 0; H -60; lift .02"); p.Feel("manic", 6f, 0.5f, true); p.look = s.W(0f, 1.2f, 3f); }); yield return Settle(10); Action back = EyeGlow(pA, pB); Both(p => { p.still = true; p.Feel("neutral", 6f, 0.5f, true); p.Now("size", 1.4f); }); const float on = 0.47f; bool lit_ = false;
                    yield return Take("gag lights", 0.95f, t => { if (t < on) { Veil(0.996f); if (At(t, 0.12f)) ClawSparks(s.W(-1.3f, 2.1f, W_), s.W(-0.7f, 1.2f, W_), s_(s, 0f, 0f, 1f)); if (At(t, 0.24f)) ClawSparks(s.W(1.3f, 2.1f, W_), s.W(0.7f, 1.2f, W_), s_(s, 0f, 0f, 1f)); if (At(t, 0.12f) || At(t, 0.24f)) Mark("rip3"); } else if (!lit_) { lit_ = true; Mark("CLICKON"); back(); Both(p => { p.still = false; p.Feel("manic", 9f, 0.5f, true); }); Veil(0f); pP.Kick("hop", 2f); pP.To("m_shock", 12f, 0.4f); pA.Go("mouth", 0.8f, 9f); pB.Go("mouth", 0.8f, 9f); } float j = t - on; Move(A, s, -0.42f - 0.35f * Mathf.Max(0f, j), W_ + 1.2f + 1.0f * Mathf.Max(0f, j), 0f, 1.05f + 0.5f * Mathf.Max(0f, j) - 2.2f * Mathf.Max(0f, j) * Mathf.Max(0f, j)); Move(B, s, 0.42f + 0.35f * Mathf.Max(0f, j), W_ + 1.2f + 1.0f * Mathf.Max(0f, j), 0f, 1.05f + 0.5f * Mathf.Max(0f, j) - 2.2f * Mathf.Max(0f, j) * Mathf.Max(0f, j)); StepSparks(); }, null,
                    t => { View(s, 0f, 1.2f, 2.0f, 0f, 1.25f, W_, 48f); VeilAt(); Focus(0f); }, t => { View(s, 0f, 1.1f, 1.75f, 0f, 1.28f, W_, 50f); VeilAt(); Focus(0f); if (t > on && t < on + 0.2f) Shake(3f); }, t => { View(s, 0f, 0.6f, 1.6f, 0f, 1.25f, W_, 56f); VeilAt(); Focus(0f); }); Veil(0f); Both(p => p.ground = true); break;
                }
                default:    // both at once
                {
                    Set s = Living; Stage1(); MyPaper(); foreach (int q in new[] { -1, 1 }) { var c = q < 0 ? B : A; Put(c, s, 0.95f * q, WallL + 0.28f, 180f, 1.35f); } Both(p => { p.ground = false; p.Cut("up"); }); yield return Settle(10); const float go = 0.0f, len = 0.36f;
                    yield return Take("gag both", 0.95f, t => { float k = Mathf.Pow(Mathf.InverseLerp(go, go + len, t), 1.2f); if (At(t, 0f)) { Mark("rip3"); Mark("ripBig"); } if (At(t, len)) Mark("rip3"); foreach (int q in new[] { -1, 1 }) { var a = V(1.00f * q, 2.35f, WallL); var b = V(-0.62f * q, 0.72f, WallL); Vector3 at = Vector3.Lerp(a, b, k); var c = q < 0 ? B : A; Move(c, s, at.x + 0.06f * q, WallL + 0.27f + (q > 0 ? 0.12f : 0f), 180f, at.y - 0.58f); (q < 0 ? pB : pA).reachR = s.W(at.x, at.y, WallL + 0.03f); (q < 0 ? pB : pA).reachL = s.W(at.x - 0.1f, at.y, WallL + 0.03f); if (t >= 0f) { Gash(LW, s.W(a.x, a.y, WallL), s.W(at.x, at.y, WallL), 0.30f, 0.6f); if (Tick(t, 0f, len, 0.05f, out int n)) Confetti(s.W(at.x, at.y, WallL + 0.08f), s_(s, -0.4f * q, 0.5f, 1.8f), 7, new Color(0.17f, 0.34f, 0.30f), 0.075f); } } StepPaper(); Flutter(1.2f); }, null,
                    t => { View(s, 0f, 1.35f, WallL + 2.7f, 0f, 1.35f, WallL, 46f); Focus(0f); if (t > 0f && t < 0.5f) Shake(2f); }, t => { View(s, 0f, 1.30f, WallL + 2.35f, 0f, 1.35f, WallL, 48f); Focus(0f); if (t > 0f && t < 0.5f) Shake(2.5f); }, t => { View(s, 0f, 0.7f, WallL + 2.1f, 0f, 1.35f, WallL, 56f); Focus(0f); if (t > 0f && t < 0.5f) Shake(2.5f); }); Both(p => { p.ground = true; p.reachL = p.reachR = null; }); break;
                }
            }
        }
    }
}
