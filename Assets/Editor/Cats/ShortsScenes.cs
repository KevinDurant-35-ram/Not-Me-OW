using System;
using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>The six clips, shot by shot. Storyboards: Docs/Shorts_Plan.md.</summary>
    public static partial class ShortsStudio
    {
        static IEnumerator Scene(string name)
        {
            if (name[0] == 'T') return TrailerScene(name); switch (name) { case "poses": return PoseBook(); case "v1": return Jumpscare(); case "v2": return Innocence(); case "v3": return BeforeAfter(); case "v4": return Statement(); case "v5": return Cozy(); case "n1": return Nature(); case "n2": return Pitch(); case "n3": return Excuses(); case "tw": return Twists(); case "n4": return Gary2(); case "n5": return Gary3(); case "sets": return Sets(); case "arm": return Arms(); case "n6": return Santa(); case "n7": return GaryWins(); case "n8": return Breakup(); case "n9": return Suspect(); case "na": return Contract(); case "nb": return FindCat(); case "nc": return ExceptGary(); case "nd": return SameWall(); case "pr0": return Probe(false); case "pr1": return Probe(true); case "hd": return HandBook(); case "nf": return NotSorry(); case "ne": return Wallpaper(); case "ng": return NotLikeCats(); case "ni": return Renovation(); case "nj": return LastOne(); case "nh": return BossCall(); case "nk0": return BucketTruth(); case "nk": return BucketPlay(); default: return Plan(); }
        }

        /// <summary>All poses of the library, half a second each: ginger, tuxedo with cartoon eyes, painter.</summary>
        static IEnumerator PoseBook()
        {
            HouseLamps.Focus = V(-7.6f, 0.4f, 2.2f); Fill(1.5f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); Pose(A, -8.1f, 2.65f, 90f); Pose(B, -8.1f, 1.9f, 90f); Man(-9.0f, 2.25f, 90f); yield return Settle(6);
            var cats = Lib.Keys.Where(k => !k.StartsWith("m_")).ToArray(); var men = Lib.Keys.Where(k => k.StartsWith("m_")).ToArray(); int i = 0; pB.Big(); pP.Big(0.4f);
            foreach (var k in cats) { log.AppendLine((i / 2f).ToString("0.0", Inv) + " " + k); int j = i++; yield return Shot(k, 0.5f, t => { if (At(t, 0f)) { pA.To(k, 5f, 0.5f); pB.To(k, 5f, 0.5f); pP.To(men[j % men.Length], 4f, 0.5f); pB.Go("pupil", 0.25f + 0.15f * (j % 5)).Go("lx", (j % 3) - 1f).Go("ly", (j % 4 - 1.5f) * 0.5f).Go("open", j % 6 == 5 ? 0.4f : 1f); if (j % 4 == 1) Ink("sweat", () => pA.head.position + V(0.1f, 0.2f, 0.12f), 0.16f, 0.5f); } }, t => { Eye(V(-6.1f, 0.9f, 2.25f), V(-8.2f, 0.72f, 2.25f), 58f); }); }
        }

        // ------------------------------------------------------------------ little helpers of the director
        /// <summary>True on the first frame of every beat; i = its number.</summary>
        static bool Tick(float t, float from, float to, float per, out int i) { i = Mathf.FloorToInt((t - from) / per + 0.001f); if (t < from - 0.001f || t >= to) return false; return i != Mathf.FloorToInt((t - 1f / Fps - from) / per + 0.001f) || t < from + 1f / Fps - 0.001f; }
        /// <summary>Lips: n syllables from here to there.</summary>
        static void Lips(Puppet p, float t, float at, float len, int n, float size = 0.85f) { if (t >= at && t < at + len) { float k = (t - at) / len * n; p.Now("mouth", size * Mathf.Abs(Mathf.Sin(k * Mathf.PI)) * (0.75f + 0.25f * Mathf.Sin(k * 2.1f))); } else if (t >= at + len && t < at + len + 1.5f / Fps) p.Now("mouth", 0f); }
        /// <summary>The name of the game lands above the cats at this moment.</summary>
        static void Slam(float t, float at, params Puppet[] who) { if (At(t, at)) Mark("CARD"); foreach (var p in who) { if (At(t, at + 0.03f)) { p.To("duck", 9f, 0.45f); p.Big(0.22f, 1.12f).Kick("squash", -9f).Go("puff", 1.7f, 9f, 0.4f).Go("lx", 0f).Go("ly", 0.8f, 12f); } if (At(t, at + 0.55f)) p.To("tall", 3.4f, 0.45f).Go("puff", 1f, 2f, 0.8f).Go("pupil", 0.62f, 3f).Go("size", 1f).Go("ly", 0.95f); } }
        static Vector3 Above(PlayerCat c, float up = 1.2f) => cam.transform.position + Vector3.up * up + (c.Mid - cam.transform.position) * 0.6f;
        static void Sweat(Puppet p, float size = 0.12f, float side = 1f) => Ink("sweat", () => p.head.position + cam.transform.right * (0.16f * side) + Vector3.up * 0.24f - cam.transform.forward * 0.12f, size, 0.8f, Vector3.down * 0.35f, 0f, -14f * side);
        static void Over(Puppet p, string pic, float size, float life, float up = 0.46f, float side = 0f) => Ink(pic, () => p.head.position + Vector3.up * up + cam.transform.right * side - cam.transform.forward * 0.15f, size, life);

        // ================================================================== 1. "My cute cat game has a jumpscare"
        static IEnumerator Jumpscare()
        {
            Away(B); ManAway(); HouseLamps.Focus = V(-8.8f, 0.3f, 2f); Fill(0.9f);
            Free(A, -9.62f, 1.9f, -90f); yield return Settle(6); pa.Next.pawHeld = true; float eyeY = 0.62f;
            yield return Shot("cute", 3.0f, t =>
            {
                Off("v1_a1", t, 0.12f); Off("v1_b1", t, 1.52f); Off("v1_a2", t, 2.25f);
                if (Tick(t, 0f, 3f, 0.29f, out int i)) { pA.Add(i % 2 == 0 ? "H 0 9 7; HD 0 -10 0; T 0 0 0 0 0 40" : "H 0 -9 -7; HD 0 10 0; T 0 0 0 0 0 -40", 5f, 0.4f); if (i % 2 == 1) { float side = i % 4 == 1 ? 0.22f : -0.24f; Ink(i % 3 == 0 ? "heart" : "note", () => A.Mid + V(0.2f, 0.25f, side), 0.13f, 0.9f, V(0f, 0.7f, side * 0.8f), 0f, side * 60f); } }
            }, t => { eyeY = Mathf.Lerp(eyeY, Mathf.Clamp(pA.head.position.y + 0.05f, 0.55f, 1.2f), 0.10f); Eye(V(-7.95f - 0.10f * t, 0.62f + 0.15f * (eyeY - 0.62f), 2.95f - 0.12f * t), V(-9.75f, eyeY + 0.12f, 1.85f), 46f); Focus(2.1f, 4f); });

            // somebody is standing right behind
            pa.Next.pawHeld = false; Fresh(); pA.Reset(); Free(A, -9.62f, 1.5f, -90f); yield return Settle(75); pa.Next.pawHeld = true; Man(-6.4f, 0.1f, -72f, "Walk", Mood.Suspicious); pP.Reset(); pP.Add("S 12; C 10; N 4; HD -16; UpArm.L 0 -40 -20; UpArm.R 0 40 20", 4f, 1f); yield return Settle(9);
            Vector3 from = V(-6.3f, 0f, -0.05f), to = V(-8.95f, 0f, 0.42f);
            yield return Shot("behind", 3.35f, t =>
            {
                Off("v1_b2", t, 0.12f); if (At(t, 1.0f)) Mark("Painter_Sniff", "snd"); Say(pA, "v1_a3", t, 1.85f);
                float k = S(0f, 1.25f, t); P.transform.position = Vector3.Lerp(from, to, k); P.body.Face.lookAt = A.Mid; if (At(t, 1.2f)) { Play("Idle", Mood.Angry, 0.2f, 0.6f); pP.Add("", 3f, 0.4f, -0.5f); } if (At(t, 0.35f) || At(t, 0.85f) || At(t, 1.25f)) { Mark("Stomp", "snd"); pP.Kick("squash", -1.2f); }
                if (At(t, 1.9f)) pP.Add("H 10; S 16; C 6; HD -4", 1.2f, 0.7f);                       // leans over, slowly
                if (At(t, 1.3f)) { pa.Next.pawHeld = false; Mark("freeze"); A.Scripted = true; A.Clips.SetSpeed(0f); pA.Big(0.2f, 1.15f).Kick("hop", 1.1f).Kick("squash", 6f).Go("puff", 1.8f, 9f, 0.4f).Go("lx", 0f); pA.Add("E -40; T 30 10 0 0 0 0", 8f, 0.4f); Ink("bang", () => pA.head.position + V(0f, 0.42f, 0.05f), 0.30f, 0.7f); }
                if (At(t, 1.62f)) { Play(A, "Idle", Mood.Alarmed, 0f); pA.Add("", 9f); pA.Cut("@up; N 10; HD 34; E -40; FL -96 -40 0 20 0; FR -96 -40 0 -20 0"); pA.Go("lx", 0.9f, 12f, 1f); } if (t > 1.85f) { float u = S(1.85f, 2.45f, t); A.transform.SetPositionAndRotation(V(Mathf.Lerp(-9.62f, -9.36f, u), 0.02f, Mathf.Lerp(1.5f, 1.62f, u)), Quaternion.Euler(0f, Mathf.Lerp(-90f, 14f, u), 0f)); }                        // eyes first
                if (At(t, 1.95f)) { pA.Go("lx", 0f, 4f, 0.8f); pA.To("@up; N 10; HD 40; E -44; FL -50 -70 20 24 0; FR -50 -70 20 -24 0", 3f, 0.6f); }        // then the head, very slowly
                if (At(t, 2.15f)) Sweat(pA, 0.11f, -1f); if (At(t, 2.45f)) { Mark("gulp"); pA.Kick("squash", -5f); pA.Go("pupil", 0.13f); pA.shiver = 1.3f; }
            }, t => { float k = S(1.9f, 2.9f, t); Eye(Vector3.Lerp(V(-8.92f, 0.46f, 3.25f), V(-9.06f, 0.56f, 2.88f), k), V(-9.33f + 0.10f * k, 0.74f + 0.14f * S(0.4f, 1.4f, t) - 0.06f * k, 1.2f), 57f - 3f * k); Focus(Mathf.Lerp(1.8f, 1.35f, k), 8f); });
            pP.Reset(); pA.Reset(); pA.shiver = 0f;

            // through the cat's eyes
            Away(A); Vector3 at = V(-7.2f, 0f, 2.4f); Man(at.x, at.z, 90f, "Roar", Mood.Suspicious); Vector3 look = V(1f, 0f, 0f), up = Vector3.up, side = Vector3.Cross(up, look);
            var back = Prim(PrimitiveType.Quad, null, Vector3.zero, Vector3.one * 7f, new Material(Resources.Load<Shader>("Cats/Nightmare"))); var bm = back.GetComponent<Renderer>().sharedMaterial;
            var lamp = new GameObject("Torch").AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 1.7f; props.Add(lamp.gameObject);
            var pawTex = Resources.Load<Texture2D>("CatsUi/ui_catpaw"); var fur = Color.Lerp(A.color, Color.white, 0.12f); var L = Prim(PrimitiveType.Quad, cam.transform, Vector3.zero, Vector3.one, Flat(pawTex, fur)); var Rr = Prim(PrimitiveType.Quad, cam.transform, Vector3.zero, Vector3.one, Flat(pawTex, fur));
            float roarAt = 1.15f, meowAt = 2.55f, end = 2.55f + 0.4f + D("v1_a4") + 0.12f; P.body.Clips.Play("Roar", 0f, 19f / 30f / roarAt, true); Vector3 face = P.body.Head.position + up * 0.27f; grade.active = vig.active = true;
            yield return Shot("eyes", end, t =>
            {
                float a = t - roarAt; Off("v1_p1", t, roarAt + 0.02f); Off("v1_a4", t, meowAt + 0.4f); P.body.Face.lookAt = cam.transform.position; P.body.Face.lookWeight = 1f; P.body.Face.mood = a < 0f ? Mood.Suspicious : t < meowAt ? Mood.Furious : Mood.Calm; P.body.Face.pupils = a > 0f && t < meowAt ? 0.45f : 1f;
                if (At(t, 0.12f) || At(t, 0.5f) || At(t, 0.82f)) Mark("Heart", "snd"); if (At(t, 0.55f)) Mark("Painter_Sniff", "snd"); if (At(t, roarAt)) { Mark("ROAR", "snd"); P.body.Clips.SetSpeed(1f); P.body.Face.Shout(meowAt - roarAt - 0.15f, 1.35f); } if (At(t, meowAt - 0.1f)) P.body.Clips.Play("Idle", 0.18f, 0.5f); if (At(t, meowAt + 0.35f)) { Mark("meow", "snd"); pP.Kick("tilt", 60f); } if (At(t, meowAt + 0.55f)) { pP.Big(0.30f, 1.12f).Go("brow", 1.1f); pP.Go("tilt", 13f, 2.4f, 0.4f); } if (At(t, meowAt + 0.95f)) pP.Go("ly", -0.5f, 9f, 0.9f); if (At(t, meowAt + 1.2f)) pP.Go("ly", 0f, 9f, 0.9f);
            }, t =>
            {
                float a = t - roarAt; P.body.Head.localScale = Vector3.one * (a > 0f && t < meowAt ? 1.16f : 1f); face = Vector3.Lerp(face, P.body.Head.position + up * 0.27f, 0.4f); Vector3 e, w; float fov, roll;
                if (a < 0f) { float k = S(0.15f, roarAt * 0.92f, t); e = face + look * 1.25f - up * 0.16f + side * Mathf.Sin(t * 31f) * 0.004f; w = face - up * Mathf.Lerp(0.74f, 0.14f, k); fov = Mathf.Lerp(66f, 58f, k); roll = Mathf.Sin(t * 5f) * 2.5f; }
                else if (t < meowAt) { float z = Mathf.Clamp01(a / 0.07f), over = Mathf.Exp(-a * 9f) * Mathf.Cos(a * 34f); e = face + look * Mathf.Lerp(1.25f, 0.92f, z) + up * 0.05f; w = face - up * 0.05f; fov = Mathf.Lerp(58f, 60f, z) - 12f * over - 5f * Mathf.Clamp01(a / 1.2f); roll = Mathf.Lerp(0f, 8f, z) + Mathf.Sin(t * 43f) * 1.8f * Mathf.Clamp01(1.1f - a); e += (side * Mathf.Sin(t * 67f) + up * Mathf.Sin(t * 59f)) * 0.009f * Mathf.Clamp01(1.2f - a); }
                else { float k = S(meowAt, meowAt + 0.3f, t); e = face + look * Mathf.Lerp(0.92f, 1.2f, k) + up * 0.10f; w = face + up * 0.02f; fov = 54f - 4f * S(meowAt + 0.3f, end, t); roll = 8f * (1f - k); }
                cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(w - e, up) * Quaternion.Euler(0f, 0f, roll)); cam.fieldOfView = fov; Focus(0f);
                back.transform.SetPositionAndRotation(face - look * 0.55f, cam.transform.rotation); bm.SetFloat("_Roar", a < 0f ? 0f : t < meowAt ? 1f : Mathf.Clamp01(1f - (t - meowAt) * 5f) * 0.6f);
                lamp.transform.position = face + look * 0.55f - up * 0.52f; lamp.color = a < 0f || t > meowAt ? new Color(0.55f, 0.78f, 0.5f) : new Color(1f, 0.32f, 0.16f); lamp.intensity = (a < 0f ? Mathf.Lerp(0.1f, 1.1f, t / roarAt) : t < meowAt ? 2.6f : 0.9f) * (0.75f + 0.25f * Mathf.PerlinNoise(t * 17f, 3f));
                vig.intensity.Override(a < 0f ? 0.62f : t < meowAt ? 0.30f : 0.42f); vig.color.Override(a > 0f && t < meowAt ? new Color(0.5f, 0f, 0f) : Color.black); grade.postExposure.Override(a < 0f ? Mathf.Lerp(-2.4f, -0.4f, S(0f, 0.7f, t)) : a < 0.07f ? 1.1f : 0f);
                // paws: hang, jerk up, cover the eyes, peep, then politely together
                float d = 0.35f, H = 2f * d * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), Wd = H * 9f / 16f, cover = a < 0.28f ? 0f : a < 0.42f ? S(0.28f, 0.42f, a) : t < meowAt - 0.2f ? 1f : 1f - S(meowAt - 0.2f, meowAt + 0.15f, t), peep = S(0.7f, 0.88f, a) * (t < meowAt ? 1f : 0f), jerk = a > 0f && a < 0.28f ? Mathf.Sin(a / 0.28f * Mathf.PI) : 0f, fold = S(meowAt + 0.1f, meowAt + 0.3f, t), sh = (a < 0f ? 0.4f : 1f) * Mathf.Clamp01(1.2f - Mathf.Max(0f, t - meowAt) * 2f);
                for (int s = -1; s <= 1; s += 2) { var p = (s < 0 ? L : Rr).transform; float px = Mathf.Lerp(Mathf.Lerp(0.40f, 0.21f, cover), 0.12f, fold) + 0.12f * peep * (1f - fold), py = Mathf.Lerp(-0.78f, -0.30f, cover) + 0.18f * jerk + 0.20f * fold * (1f - cover); p.localPosition = new Vector3((s * px + Mathf.Sin(t * 61f + s) * 0.006f * sh) * Wd, (py + Mathf.Sin(t * 53f + s * 2f) * 0.005f * sh) * H, d); p.localRotation = Quaternion.Euler(0f, 0f, s * Mathf.Lerp(Mathf.Lerp(10f, 13f, cover), 5f, fold) - s * 30f * jerk); p.localScale = new Vector3(-s * 0.40f * Wd, 0.80f * Wd, 1f); }
            });
            foreach (var g in props) if (g != null && g.transform.parent != pA.head && g.name != "CartoonEyes" && g.GetComponentInParent<PlayerCat>() == null && g.GetComponentInParent<PainterBrain>() == null) g.SetActive(false); Fill(1.6f); P.body.Head.localScale = Vector3.one; P.body.Face.pupils = 1f; grade.postExposure.Override(0f); vig.intensity.Override(0.22f); vig.color.Override(Color.black); pP.Reset();

            // justice, and a witness who has never seen anything
            Wrecked(9, z => z.name.Contains("Living")); HouseLamps.Focus = V(-7.6f, 0.3f, 2.4f); Man(-8.7f, 0.2f, 0f, "Carry", Mood.Triumph); Pose(A, -8f, 1f, 0f); Carry(A); Pose(B, -6.75f, 2.0f, 84f, "Idle", Mood.Calm); pB.Reset(); pB.Cut("lick"); pA.Reset(); pA.Big(0.8f, 1.1f); yield return Settle(50);
            Vector3 c0 = V(-8.75f, 0f, 0.4f), c1 = V(-8.55f, 0f, 4.3f);
            float lie = 1.95f, wEnd = lie + D("v1_b3") + 0.1f;
            yield return Shot("witness", wEnd, t =>
            {
                Say(pA, "v1_a5", t, 0.18f); Say(pB, "v1_b3", t, lie);
                Along(P.transform, c0, c1, t / 3.6f + 0.06f); if (t < 0.02f) P.body.Clips.Play("Carry", 0f, 0.9f); if (Mathf.Repeat(t, 0.62f) < 0.033f) Mark("Step", "snd");
                pA.look = B.Mid; if (Tick(t, 0.4f, 3f, 0.22f, out int w)) pA.Add(w % 2 == 0 ? "FR -70 -30 -20 40 0; FL -30 10 0 -20 0" : "FR -100 -10 10 10 0; FL -60 -10 0 -30 0", 6f, 0.45f);        // help
                if (Tick(t, 0f, 1.2f, 0.2f, out int i)) pB.To(i % 2 == 0 ? "lick" : "lick2", 6f, 0.7f);
                if (At(t, 1.25f)) { pB.To("lick2", 8f, 0.4f); pB.Big(0.3f, 1.05f).Go("lx", -0.9f, 12f, 0.8f).Go("ly", 0.5f); Mark("look"); }
                if (At(t, 1.8f)) { pB.look = cam.transform.position; pB.Go("lx", 0f, 6f, 0.8f).Go("ly", 0f).Go("pupil", 0.5f); }
                if (At(t, 2.1f)) { pB.To("sit", 4f, 0.5f); } if (Tick(t, 2.25f, 3.1f, 0.2f, out int n)) { pB.look = cam.transform.position + V(0f, 0f, n % 2 == 0 ? 0.55f : -0.55f); pB.how2(6f, 0.6f); }
                if (At(t, wEnd - 0.55f)) { pB.look = cam.transform.position; pB.Small(); }
            }, t => { if (t < 1.72f) { Eye(V(-5.0f + 0.1f * t, 0.66f, 2.28f), V(-7.4f, 0.80f, 2.2f), 47f - 2f * t); Focus(2.6f, 7f); } else { float k = S(1.72f, wEnd, t); Eye(V(-5.88f - 0.10f * k, 0.46f, 2.04f), V(-6.75f, 0.42f, 2.0f), 40f - 3f * k); Focus(0.9f, 5f); } });
            ManAway(); Away(A); pA.Reset();
            yield return Shot("logo", 2.75f, t =>
            {
                Say(pB, "v1_b9", t, 1.42f); if (At(t, 0f)) { pB.look = null; pB.To("tall", 3f, 0.5f); pB.Big(0.5f).Go("lx", 0.9f, 5f, 0.8f).Go("ly", 0.8f, 5f, 0.8f).Go("mouth", 0.28f); }        // whistling
                if (Tick(t, 0.05f, 0.55f, 0.25f, out int i)) { pB.Go("tilt", i % 2 == 0 ? 11f : -11f, 3f, 0.6f); Ink("note", () => pB.head.position + V(0.15f, 0.20f, 0.17f), 0.10f, 0.7f, V(0f, 0.35f, 0.3f)); Mark("whistle"); }
                if (At(t, 0.6f)) pB.Now("mouth", 0f).Go("tilt", 0f); Slam(t, 0.6f, pB); if (At(t, 1.35f)) { pB.look = cam.transform.position; pB.Go("ly", 0f).Go("lx", 0f); pB.Small(); pB.To("heart", 4.5f, 0.45f, -0.5f); } if (At(t, 2.2f)) pB.Go("tilt", 12f, 4f, 0.5f);
            }, t => { Eye(V(-5.75f + 0.04f * t, 0.42f, 2.05f), V(-6.75f, 0.52f, 2.0f), 49f); Focus(1.0f, 5f); });
        }

        // ================================================================== 2. "In this game, you can look innocent"
        static IEnumerator Innocence()
        {
            const float Y = 3.06f; Away(B); HouseLamps.Focus = V(-3.2f, 3.2f, 2.8f); Free(A, -1.82f, 2.35f, 90f, Y); Man(-2.15f, 3.42f, 78f, "RollWall", Mood.Happy, Tool.Roller, 3.05f); yield return Settle(10); pa.Next.pawHeld = true; Fill(1.2f);
            Vector3 wide = V(-5.05f, 3.78f, 2.70f), wideAt = V(-1.6f, 3.74f, 2.80f), near = V(-4.35f, 3.50f, 2.42f), nearAt = V(-1.9f, 3.58f, 2.66f);
            yield return Shot("lie1", 4.62f, t =>
            {
                Off("v2_a1", t, 0.1f); Say(pP, "v2_p1", t, 2.35f); Say(pA, "v2_a2", t, 3.62f);
                if (Tick(t, 0f, 1.75f, 0.22f, out int i)) pA.Add(i % 2 == 0 ? "H 0 9 8" : "H 0 -9 -8", 6f, 0.4f);
                if (At(t, 1.80f)) { pa.Next.pawHeld = false; Mark("alert"); Play("Suspicious", Mood.Alarmed, 0.08f, 1.2f); pP.Kick("squash", 3f); Over(pP, "bang", 0.40f, 0.6f, 0.30f, 0.62f); pA.Add(""); }
                if (t > 1.80f) Turn(P.transform, 205f, 520f);
                if (At(t, 1.87f)) { Pose(A, -1.95f, 2.3f, -80f, "Idle", Mood.Innocent, Y); pA.Cut("up"); pA.To("tall", 6f, 0.36f); pA.Big(0.25f, 1.15f).Kick("hop", 2.2f).Kick("squash", 7f).Go("puff", 1.7f, 9f).Go("lx", 0f); Mark("innocent"); Burst("puff", A.Mid + V(-0.1f, -0.1f, 0f), 5, 0.13f, 0.9f, 0.45f); }
                if (At(t, 2.07f)) pA.Kick("squash", -7f); if (At(t, 2.25f)) pA.Go("pupil", 0.85f, 4f).Go("size", 1.08f).Go("puff", 1f, 2f, 0.9f);
                if (t > 1.90f) P.body.Face.lookAt = A.Mid; if (At(t, 2.45f)) { Play("Doubt", Mood.Suspicious, 0.2f); Mark("Painter_Hm", "snd"); }
                if (At(t, 2.75f)) pA.Go("lx", -1f, 12f, 0.8f).Go("ly", 0.3f); if (At(t, 3.07f)) { pA.Go("lx", 0f, 12f, 0.8f).Go("ly", 0f); Sweat(pA, 0.12f, 1f); }
                if (At(t, 3.30f)) { pA.look = V(-3.28f, 3.44f, 2.16f); pA.To("shrug", 5f, 0.4f, -0.6f); Mark("shrug"); } if (At(t, 3.90f)) { pA.To("sit", 4f, 0.5f); pA.look = cam.transform.position; pA.Small(); }
                if (At(t, 3.65f)) { Play("Idle", Mood.Confused, 0.2f); Over(pP, "what", 0.34f, 0.8f, 0.92f); }
            }, t => { if (t > 3.28f) { float c = t - 3.28f; Eye(V(-3.28f + 0.05f * c, 3.44f, 2.16f), V(-1.95f, 3.38f, 2.30f), 39f - 2f * c); Focus(1.25f, 6f); return; } float z = S(1.85f, 2.07f, t) * 0.45f + S(2.4f, 3.9f, t) * 0.55f; Eye(Vector3.Lerp(wide, near, z), Vector3.Lerp(wideAt, nearAt, z), Mathf.Lerp(66f, 60f, z)); Focus(Mathf.Lerp(3.0f, 2.4f, z), 11f); });

            // the very innocent one
            pA.Reset(); pP.Reset(); Free(A, -1.82f, 2.35f, 90f, Y); pa.Next.pawHeld = true; ManAway();
            yield return Shot("more", 1.2f, t => { if (Mathf.Repeat(t, 0.2f) < 0.033f) Tear("Kids_Void", V(-1.5f, 3.5f + 0.9f * t, 1.6f + 1.3f * Mathf.Repeat(t * 2.3f, 1f)), 0.07f); if (Tick(t, 0f, 1.1f, 0.17f, out int i)) { var at = V(-1.75f, 3.3f + 0.55f * Mathf.PerlinNoise(i * 3.1f, 1f), 1.9f + 0.9f * Mathf.PerlinNoise(2f, i * 2.7f)); Ink(i % 2 == 0 ? "boom" : "puff", () => at, 0.42f, 0.34f); pA.Kick("squash", i % 2 == 0 ? 5f : -5f); } }, t => { Eye(V(-3.1f, 3.35f, 1.7f), V(-1.6f, 3.75f, 2.35f), 60f - 6f * S(0f, 1.2f, t), Mathf.Sin(t * 9f) * 3f); Shake(1.4f); Focus(0f); });
            pa.Next.pawHeld = false; pA.Reset(); Fresh(); Wrecked(16, z => z.name.Contains("Kids")); Pose(A, -2.45f, 2.30f, -86f, "Idle", Mood.Innocent, Y); Man(-2.35f, 3.02f, 172f, "Doubt", Mood.Suspicious, Tool.None, 3.05f); var halo = Halo(A); pA.Cut("tall"); pA.Big(0.6f); yield return Settle(75); Play("Doubt", Mood.Suspicious, 0f); yield return Settle(6);
            var ray = new GameObject("Heaven").AddComponent<Light>(); ray.type = LightType.Spot; ray.range = 5f; ray.spotAngle = 34f; ray.color = new Color(1f, 0.93f, 0.7f); ray.shadows = LightShadows.None; props.Add(ray.gameObject); var ring = new Spr { x = 0.9f, goal = 0.9f, was = 0.9f };
            yield return Shot("halo", 3.6f, t =>
            {
                Off("v2_a3", t, 0.08f); Say(pP, "v2_p2", t, 1.62f);
                P.body.Face.lookAt = A.Mid + Vector3.up * 0.2f; if (At(t, 0.3f)) Mark("Choir", "snd"); ray.transform.position = A.transform.position + V(-0.5f, 2.2f, 0f); ray.transform.LookAt(A.Mid); ray.intensity = 34f * S(0.25f, 0.7f, t) * (1f - S(2.75f, 2.9f, t));
                if (At(t, 0.2f)) { pA.To("pray", 3f, 0.45f, -0.8f); pA.Go("pupil", 0.76f, 3f, 0.4f).Go("size", 1.32f, 3f, 0.35f).Go("brow", 1.6f, 3f); pA.look = cam.transform.position + Vector3.up * 0.5f; }
                if (At(t, 0.6f)) pA.Go("hop", 0.20f, 0.55f, 0.75f); if (t > 0.9f && t < 2.7f) pA.Go("hop", 0.20f + 0.025f * Mathf.Sin(t * 4f), 0.9f, 0.8f); if (Tick(t, 0.55f, 2.7f, 0.17f, out int i)) { float a = i * 2.4f; var at = A.Mid + V(-0.12f, 0.12f + 0.36f * Mathf.Sin(a), 0.36f * Mathf.Cos(a)); Ink("spark", () => at, 0.10f, 0.5f, V(0f, 0.25f, 0f), 90f); }
                if (At(t, 0.75f)) { Play("Idle", Mood.Alarmed, 0.25f); pP.Add("H -8; S -10; HD 6", 3f, 0.4f, -0.5f); Over(pP, "what", 0.36f, 0.9f, 0.86f, 0.05f); } if (At(t, 1.8f)) { Play("Doubt", Mood.Confused, 0.25f, 0.9f); pP.Add("", 3f); }
                if (At(t, 2.75f)) { Mark("tap", "snd"); pA.Go("hop", 0f, 6f, 1f).Go("size", 1f).Go("pupil", 0.5f).Go("brow", 0f); pA.To("sit", 5f, 0.4f); } if (At(t, 2.88f)) pA.Kick("squash", -8f); if (At(t, 3.05f)) { pA.Small(); pA.look = cam.transform.position; }
                if (At(t, 0.3f)) ring.goal = 0.27f; if (At(t, 2.7f)) ring.goal = 1.3f;
            }, t => { float y = ring.Step(2.2f, 0.32f, 0f, 1f / Fps); halo.transform.position = pA.head.position + V(-0.02f, 0.02f + y, 0f); halo.transform.rotation = Quaternion.Euler(8f + 16f * Mathf.Exp(-t * 1.4f) * Mathf.Sin(t * 9f), t * 60f, 6f); halo.SetActive(t > 0.28f && t < 3.0f); float k = S(0.2f, 2.4f, t); Eye(V(-4.35f + 0.22f * k, 3.42f, 2.50f), V(-2.4f, 3.62f + 0.06f * k, 2.58f), 57f - 3f * k); Focus(1.95f, 9f); });
            ray.gameObject.SetActive(false); halo.SetActive(false);

            // the best friend
            Wrecked(16, z => z.name.Contains("Kids")); Man(-2.25f, 3.12f, 200f, "Tantrum", Mood.Furious, Tool.None, 3.05f); pP.Reset(); Pose(A, -2.75f, 2.35f, -80f, "Idle", Mood.Innocent, Y); Pose(B, -2.75f, 1.72f, -95f, "InnocentLoaf", Mood.Calm, Y); pA.Reset(); pA.Cut("sit"); pA.Big(0.45f); pB.Reset(); yield return Settle(60);
            yield return Shot("blame", 4.72f, t =>
            {
                Say(pP, "v2_p3", t, 0.10f); Say(pA, "v2_a4", t, 1.38f); Say(pB, "v2_b1", t, 1.86f); Say(pA, "v2_a5", t, 3.18f);
                if (At(t, 0.1f)) Mark("Painter_Shout", "snd"); if (At(t, 0.15f)) Ink("vein", () => pP.head.position + V(-0.2f, 0.40f, -0.22f), 0.24f, 1.0f); P.body.Face.lookAt = t < 1.6f ? A.Mid : B.Mid; if (Tick(t, 0f, 0.75f, 0.26f, out int st)) { pP.Kick("squash", -2.5f); pA.Kick("hop", 0.7f); Mark("Stomp", "snd"); }
                if (At(t, 0.8f)) Play("Idle", Mood.Angry, 0.15f);
                if (At(t, 0.75f)) pA.Go("lx", 0.95f, 12f, 0.9f); if (At(t, 1.05f)) pA.Go("lx", 0f, 12f, 0.9f);                     // an idea
                if (At(t, 1.12f)) pA.To("windup", 7f, 0.5f); if (At(t, 1.38f)) { pA.To("point_l", 8f, 0.32f); pA.Go("pupil", 0.8f).Go("brow", 1.3f); pA.Kick("squash", 4f); Mark("point"); } if (t > 1.38f && t < 2.75f) pA.reachL = Vector3.Lerp(pA.head.position, pB.head.position, 0.66f) + V(-0.10f, -0.04f, 0f); if (At(t, 2.75f)) pA.reachL = null;
                if (At(t, 1.62f)) { pB.To("shock", 7f, 0.36f); pB.Big(0.2f, 1.2f).Kick("hop", 1.6f).Go("puff", 1.7f, 9f); pB.look = A.Mid; Mark("betrayal"); Over(pB, "gasp", 0.30f, 0.6f, 0.26f); } if (At(t, 2.05f)) { pB.look = cam.transform.position; pB.Go("pupil", 0.35f); } if (At(t, 2.35f)) { pB.look = P.HeadPoint; Sweat(pB, 0.12f, 1f); pB.To("slump", 4f, 0.5f); }
                if (At(t, 2.5f)) { Play("Grab", Mood.Triumph, 0.08f, 1.2f); Mark("Grab", "snd"); } if (t > 2.35f && t < 2.65f) P.transform.position = Vector3.MoveTowards(P.transform.position, V(-2.45f, 3.05f, 2.35f), 0.10f); if (At(t, 2.75f)) { pB.To(""); pB.look = null; Carry(B); Play("Carry", Mood.Triumph, 0.1f, 1f); Mark("yelp", "snd"); pB.Big(0.18f, 1.25f); Burst("puff", B.Mid, 6, 0.16f, 1.1f, 0.4f); }
                if (t > 2.75f) Turn(P.transform, 268f, 300f); if (At(t, 2.9f)) { pA.look = cam.transform.position; pA.Small(); } if (Tick(t, 2.95f, 4.72f, 0.2f, out int w)) pA.To(w % 2 == 0 ? "wave" : "wave2", 6f, 0.5f); if (Tick(t, 2.85f, 4.72f, 0.13f, out int h)) pB.Add(h % 2 == 0 ? "FL -80 10 0 -20 0; FR -30 40 0; BL -40 40 0; BR 20 10 0" : "FR -80 10 0 20 0; FL -30 40 0; BR -40 40 0; BL 20 10 0", 7f, 0.5f);
            }, t => { if (t > 3.08f) { float c = t - 3.08f; Eye(V(-4.35f + 0.05f * c, 3.46f, 2.34f), V(-2.75f, 3.58f, 2.36f), 47f - 2f * c); Focus(1.6f, 7f); return; } float z = S(1.38f, 1.55f, t) * (1f - S(2.4f, 2.6f, t)); Eye(Vector3.Lerp(V(-5.05f + 0.06f * t, 3.62f, 2.28f), V(-4.65f, 3.46f, 2.08f), z), Vector3.Lerp(V(-2.4f, 3.62f, 2.34f), V(-2.7f, 3.50f, 2.10f), z), 64f); Focus(Mathf.Lerp(2.7f, 1.95f, z), 11f); if (t < 0.9f) Shake(1.0f); });
            ManAway(); yield return Settle(2); pA.Reset(); pB.Reset(); Pose(A, -2.75f, 2.35f, -88f, "Idle", Mood.Smug, Y); pA.Cut("sit"); Man(-1.9f, 3.0f, 0f, "Carry", Mood.Triumph, Tool.None, 3.05f); Pose(B, -3f, 3f, 0f, "Idle", Mood.Calm, Y); Carry(B); yield return Settle(12);
            yield return Shot("logo", 3.0f, t =>
            {
                Off("v2_b2", t, 0.05f); Say(pA, "v2_a9", t, 1.82f);
                P.transform.position += V(0f, 0f, 0.55f) * Time.deltaTime; if (At(t, 0f)) pA.look = cam.transform.position; if (At(t, 0.25f)) { pA.Big(0.5f); pA.To("heart", 5f, 0.45f); } if (At(t, 0.45f)) { pA.Go("open", 0.12f, 12f, 0.8f); Mark("wink"); Ink("spark", () => pA.head.position + V(-0.15f, 0.16f, 0.12f), 0.16f, 0.45f, default, 120f); } if (At(t, 0.7f)) pA.Go("open", 1f, 12f, 0.7f);
                Slam(t, 0.95f, pA); if (At(t, 0.95f)) pA.look = null; if (At(t, 1.72f)) { pA.look = cam.transform.position; pA.Small(); pA.To("sit", 4f, 0.5f); } if (Tick(t, 2.82f, 3.9f, 0.24f, out int i)) { pA.look = null; pA.To(i % 2 == 0 ? "lick" : "lick2", 5f, 0.7f); }
            }, t => { float k = Out3(0f, 0.5f, t); Eye(Vector3.Lerp(V(-4.5f, 3.6f, 2.35f), V(-3.85f, 3.46f, 2.32f), k), V(-2.75f, 3.53f, 2.35f), 49f); Focus(1.1f, 5f); });
        }

        // ================================================================== 3. "My renovation before and after two cats"
        static readonly (string n, Vector3 from, Vector3 to, Vector3 at, float fov)[] Rooms =
        {
            ("kitchen", V(4.1f, 1.15f, 3.7f), V(4.5f, 1.05f, 3.3f), V(8f, 0.85f, 0f), 62f), ("bedroom", V(-5.9f, 4.55f, 1.1f), V(-6.2f, 4.4f, 1.4f), V(-9.4f, 3.75f, 3.9f), 62f), ("study", V(9.1f, 4.3f, 1.3f), V(8.8f, 4.2f, 1.6f), V(5.9f, 3.85f, 3.7f), 62f),
            ("dining", V(-0.3f, 1.15f, -0.35f), V(-0.3f, 1.05f, 0.05f), V(-0.3f, 1.05f, 4.6f), 62f), ("living", V(-5.6f, 1.0f, 2.2f), V(-6.0f, 0.9f, 2.2f), V(-9.9f, 1.0f, 2.2f), 60f),
        };
        /// <summary>Where the two dance in every room: ginger, then yaw towards the camera.</summary>
        static readonly (Vector3 at, float yaw)[] Floor = { (V(6.15f, 0.02f, 1.75f), -44f), (V(-7.9f, 3.62f, 2.6f), 120f), (V(7.25f, 3.06f, 2.7f), 126f), (V(-0.3f, 0.02f, 1.75f), 180f), (V(-7.45f, 0.02f, 2.2f), 90f) };
        const float Can = 60f / 208f;
        static void Pair(int i, float gap = 0.24f) { var f = Floor[i]; var side = Quaternion.Euler(0f, f.yaw, 0f) * Vector3.right; Pose(A, 0f, 0f, 0f); Pose(B, 0f, 0f, 0f); A.Teleport(f.at - side * gap, Quaternion.Euler(0f, f.yaw, 0f)); B.Teleport(f.at + side * gap, Quaternion.Euler(0f, f.yaw, 0f)); }
        /// <summary>Two beats of the can-can: down, kick, down, other leg. The clock is the film, so cuts do not break the step.</summary>
        static void CanCan(float zero) { float q = (FilmT - zero) / (Can * 0.5f); int i = Mathf.FloorToInt(q + 0.001f); if (i == Mathf.FloorToInt((FilmT - 1f / Fps - zero) / (Can * 0.5f) + 0.001f)) return; string p = i % 2 == 1 ? "dance_d" : (i / 2) % 2 == 0 ? "kick_l" : "kick_r"; foreach (var c in new[] { pA, pB }) { c.To(p, 7.5f, 0.5f); c.Kick("squash", i % 2 == 1 ? -3.5f : 3.5f); if (i % 2 == 0) c.Go("tilt", (i / 2) % 2 == 0 ? 9f : -9f, 5f, 0.5f); } }

        static IEnumerator BeforeAfter()
        {
            Fill(1.3f); ManAway(); float[] len = { D("v3_p1") + 0.22f, D("v3_p2") + 0.14f, D("v3_p3") + 0.16f, D("v3_p4") + 0.14f, 1.78f };
            for (int i = 0; i < 5; i++)
            {
                var v = Rooms[i]; HouseLamps.Focus = Vector3.Lerp(v.from, v.at, 0.5f); Away(A); Away(B); pA.Reset(); pB.Reset(); pP.Reset(); if (i == 0) { Man(6.15f, 1.75f, -44f, "Idle", Mood.Triumph); pP.Cut("m_stand"); } else ManAway();
                if (i == 1) { Pose(A, -7.9f, 2.6f, 120f, "Idle", Mood.Calm, 3.62f); pA.Cut("sit"); } if (i == 2) { Pose(B, 7.3f, 3.0f, 150f, "Idle", Mood.Calm, 3.06f); pB.Cut("sit"); } if (i == 3) { Pose(A, 0.05f, 1.95f, 180f); Pose(B, -0.62f, 1.95f, 180f); pA.Cut("tall"); pB.Cut("tall"); } if (i == 4) { Pose(A, -7.55f, 2.44f, 90f); Pose(B, -7.55f, 1.96f, 90f); pA.Cut("sit"); pB.Cut("sit"); }
                yield return Settle(14); int q = i; Vector3 eye = cam.transform.position;
                yield return Shot("before_" + v.n, len[i], t =>
                {
                    if (q == 0) Say(pP, "v3_p1", t, 0.10f); else Off("v3_p" + (q + 1), t, 0.05f);
                    if (q == 0) { if (At(t, 0.1f)) { pP.To("m_hips", 3.2f, 0.36f, -0.8f); pP.Kick("squash", 2.2f); pP.look = v.from + V(0f, 0.25f, 0f); } if (At(t, 1.05f) || At(t, 1.35f)) { pP.Kick("squash", 1.6f); pP.Go("tilt", t < 1.2f ? 9f : -5f, 3f, 0.4f); } if (Tick(t, 0.15f, 1.7f, 0.26f, out int s)) { float a = s * 1.9f; Ink("spark", () => pP.head.position + V(0.62f * (s % 2 * 2 - 1), 0.25f + 0.35f * Mathf.Sin(a), 0.62f * (s % 2 * 2 - 1)), 0.20f, 0.55f, default, 90f); } }
                    if (q == 1) { if (At(t, 0.05f)) { pA.look = v.from; pA.To("@tall; HD -10", 2f, 0.7f); pA.Go("mouth", 1.0f, 3f, 0.8f).Go("wide", 0.25f); } if (At(t, 0.75f)) { pA.Go("mouth", 0f, 6f, 0.8f); pA.To("sit", 3f, 0.4f); } if (At(t, 1.05f)) pA.Go("tilt", 14f, 3f, 0.5f); }
                    if (q == 2) { if (At(t, 0f)) { pB.Big(0.6f).Go("lx", 0.9f).Go("ly", 0.6f); } if (At(t, 0.45f)) { pB.look = v.from; pB.Go("lx", 0f, 9f, 0.8f).Go("ly", 0f); } if (At(t, 0.8f)) { pB.To("tall", 4f, 0.4f); pB.Go("open", 0.5f, 6f, 0.7f); } if (At(t, 1.1f)) pB.Small(); }
                    if (q == 3) { if (At(t, 0.05f)) { pA.Big(0.6f); pB.Big(0.6f); pA.look = pB.look = v.from; } if (At(t, 0.4f)) { pA.look = pB.head.position; pB.look = pA.head.position; } if (At(t, 0.75f) || At(t, 0.98f)) { pA.Add("HD 20; N 8", 7f, 0.5f); pB.Add("HD 20; N 8", 7f, 0.5f); } if (At(t, 0.86f) || At(t, 1.1f)) { pA.Add("", 7f); pB.Add("", 7f); } if (At(t, 1.2f)) { pA.look = pB.look = v.from; pA.Small(); pB.Small(); } }
                    if (q == 4) { if (At(t, 0f)) { pA.look = pB.look = v.to; } if (At(t, 0.35f)) { pA.To("windup", 2.2f, 0.5f, -0.5f); pB.To("windup", 2.2f, 0.5f, -0.5f); } if (t > 0.45f) foreach (var c in new[] { pA, pB }) c.reachR = c.head.position + V(0.15f, 0.10f + 0.14f * S(0.5f, 0.95f, t) + 0.05f * S(1.35f, 1.55f, t), -0.19f); if (At(t, 1.22f)) { Mark("shing"); foreach (var c in new[] { pA, pB }) Ink("spark", () => c.Bone("PawF.R").position + V(0.10f, 0.08f, 0f), 0.20f, 0.5f, default, 160f); } if (At(t, 1.4f)) { pA.Kick("squash", 3f); pB.Kick("squash", 3f); } }
                }, t => { Eye(Vector3.Lerp(v.from, v.to, t / len[q]), q == 0 ? pP.head.position + V(0f, 0.02f, 0f) : q == 1 ? Vector3.Lerp(v.at, A.Mid, 0.45f) : q == 2 ? Vector3.Lerp(v.at, B.Mid, 0.45f) : v.at, v.fov - (q == 0 ? 14f + 6f * S(0.1f, 1.3f, t) : q == 1 || q == 2 ? 10f + 4f * S(0.3f, 1.4f, t) : 0f) - (q == 4 ? 4f * S(1.0f, 1.6f, t) : 0f)); Focus(0f); });
            }
            Wrecked(17); Away(A); Away(B); pA.Reset(); pB.Reset(); yield return Settle(75); Mark("AFTER"); float zero = FilmT;

            // the same place, a second later
            var L = Rooms[4]; HouseLamps.Focus = V(-7.8f, 0.4f, 2.2f); Pair(4); Man(-8.9f, 2.2f, 90f, "Despair", Mood.Dizzy); pP.Reset(); pA.Cut("dance_d"); pB.Cut("dance_d"); pA.Big(0.5f); pB.Big(0.5f); yield return Settle(16);
            yield return Shot("after_living", Can * 4f, t => { CanCan(zero); Say(pP, "v3_p6", t, 0.10f); if (At(t, 0.02f)) { Burst("puff", V(-7.6f, 0.5f, 2.2f), 9, 0.34f, 2.4f, 0.5f); } if (Tick(t, 0f, 9f, Can, out int k)) pP.Kick("squash", -1.4f); }, t => { Eye(V(-5.55f - 0.1f * t, 0.72f, 2.2f), V(-9.0f, 0.92f, 2.2f), 60f); if (t < 0.4f) Shake(4f * (1f - t / 0.4f)); Focus(0f); });
            for (int i = 0; i < 4; i++)
            {
                var v = Rooms[i]; var f = Floor[i]; HouseLamps.Focus = Vector3.Lerp(v.from, v.at, 0.5f); ManAway(); Pair(i); yield return Settle(16); Vector3 to = f.at + Vector3.up * 0.55f, dir = (v.from - to).normalized; dir.y = Mathf.Min(dir.y, 0.35f); int q = i;
                yield return Shot("after_" + v.n, Can * 2f, t => { CanCan(zero); if (At(t, 0f)) Burst("star", f.at + Vector3.up * 0.4f, 5, 0.15f, 1.6f, 0.4f); }, t => { Eye(to + dir.normalized * Mathf.Lerp(2.15f, 1.95f, t / 0.58f) + Vector3.up * 0.1f, to + Vector3.up * 0.12f, 62f - 5f * Mathf.Exp(-t * 10f), (q % 2 == 0 ? 5f : -5f) * Mathf.Exp(-t * 3f)); Focus(0f); });
            }
            HouseLamps.Focus = V(-7.8f, 0.4f, 2.2f); Pair(4); Man(-8.6f, 2.2f, 90f, "SitDizzy", Mood.Dizzy); yield return Settle(16); float slam = Can * 4f;
            yield return Shot("logo", 2.25f + D("v3_p7") + 1.25f, t =>
            {
                float q7 = 2.0f, q9 = q7 + D("v3_p7") + 0.10f; Say(pP, "v3_p7", t, q7); Say(pA, "v3_a9", t, q9);
                if (t < slam - 0.02f) { CanCan(zero); if (Tick(t, 0f, 9f, Can, out int k)) { pP.Kick("squash", k % 2 == 0 ? 2f : -2f); pP.Go("tilt", k % 2 == 0 ? 12f : -12f, 4f, 0.6f); float a = k * 2f; Ink("star", () => pP.head.position + V(0.2f, 0.62f + 0.05f * Mathf.Sin(FilmT * 5f + a), 0.42f * Mathf.Cos(FilmT * 5f + a)), 0.14f, 1.6f, default, 60f); } }
                Slam(t, slam, pA, pB); if (At(t, slam)) { pP.Go("tilt", 0f); foreach (var c in new[] { pA, pB }) c.Go("tilt", 0f); } if (At(t, q9 - 0.35f)) { foreach (var c in new[] { pA, pB }) { c.look = cam.transform.position; c.Go("ly", 0f); } } if (At(t, q9 - 0.12f)) { pA.Small(); pB.Small(); pA.To("heart", 4f, 0.45f, -0.6f); } if (At(t, q9)) pB.To("heart", 4f, 0.45f, -0.6f); if (At(t, q9 + 0.6f)) { pA.Go("tilt", 12f, 3f); pB.Go("tilt", -12f, 3f); }
            }, t => { float d7 = D("v3_p7"); if (t > 1.95f && t < 2.0f + d7 + 0.04f) { Eye(V(-6.80f - 0.10f * (t - 2f), 1.06f, 2.2f), V(-8.6f, 1.40f, 2.2f), 46f); Focus(0f); return; } Eye(V(-5.15f - 0.06f * t, 0.62f, 2.2f), V(-7.6f, 0.86f, 2.2f), 51f); if (t > slam && t < slam + 0.35f) Shake(3f); Focus(2.1f, 6f); });
        }

        // ================================================================== 4. "An official statement from the cats"
        static float Round(float t) => Mathf.Round(t * Fps) / Fps;
        /// <summary>When each word of the line begins.</summary>
        static float[] Words(string id) { var m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText("Tools/Shorts/voice/words.tsv"), "^" + id + "\\t(.*)$", System.Text.RegularExpressions.RegexOptions.Multiline); return m.Groups[1].Value.Trim().Split(',').Select(x => float.Parse(x, Inv)).ToArray(); }
        static void Tie(Puppet p, Color c) { var g = new GameObject("Tie"); props.Add(g); var m = Toon(c); var d = Toon(c * 0.72f); Prim(PrimitiveType.Cube, g.transform, V(0f, 0f, 0f), V(0.040f, 0.030f, 0.022f), d); Prim(PrimitiveType.Cube, g.transform, V(0f, -0.055f, 0.002f), V(0.036f, 0.085f, 0.012f), m); Prim(PrimitiveType.Cube, g.transform, V(0f, -0.100f, 0.002f), V(0.034f, 0.034f, 0.012f), m, Quaternion.Euler(0f, 0f, 45f)); foreach (float y in new[] { -0.040f, -0.072f }) Prim(PrimitiveType.Cube, g.transform, V(0f, y, 0.0045f), V(0.040f, 0.009f, 0.012f), d, Quaternion.Euler(0f, 0f, 28f)); p.Wear(g.transform, "Chest", V(0f, 0.232f, 0.186f), Quaternion.Euler(12f, 0f, 0f)); }
        static IEnumerator Statement()
        {
            HouseLamps.Focus = V(-8f, 0.5f, 2.2f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f);
            foreach (var l in Object.FindAnyObjectByType<HouseLamps>().lamps) if (l.room == RoomId.Living) l.beam.color *= 0.75f; Tint(A, 0.66f); Tint(B, 1.35f); Fill(1.8f, -0.9f, 0.5f); var cloth = Toon(new Color(0.62f, 0.13f, 0.14f)); var cream = Toon(new Color(0.93f, 0.88f, 0.76f)); var dark = Toon(new Color(0.13f, 0.12f, 0.15f)); var metal = Toon(new Color(0.55f, 0.56f, 0.6f));
            Prim(PrimitiveType.Cube, null, V(-7.62f, 0.33f, 2.2f), V(0.56f, 0.66f, 1.9f), cloth); Prim(PrimitiveType.Cube, null, V(-7.60f, 0.675f, 2.2f), V(0.66f, 0.03f, 2.0f), cream); var bench = Prim(PrimitiveType.Cube, null, V(-8.16f, 0.33f, 2.2f), V(0.46f, 0.66f, 1.6f), dark);
            // everything that can jump when a paw hits the table: one empty per seat
            var desk = new GameObject[2]; var card = new GameObject[2]; var hopD = new Spr[2];
            for (int n = 0; n < 2; n++) { int s = n == 0 ? 1 : -1; float z = 2.2f + s * 0.25f; var g = desk[n] = new GameObject("Mic" + n); g.transform.position = V(-7.60f, 0.70f, z + s * 0.17f); props.Add(g); Prim(PrimitiveType.Cylinder, g.transform, Vector3.zero, V(0.10f, 0.012f, 0.10f), dark); Prim(PrimitiveType.Cylinder, g.transform, V(-0.06f, 0.12f, -s * 0.02f), V(0.016f, 0.13f, 0.016f), metal, Quaternion.Euler(-s * 8f, 0f, 24f)); Prim(PrimitiveType.Capsule, g.transform, V(-0.13f, 0.255f, -s * 0.04f), V(0.055f, 0.05f, 0.055f), dark, Quaternion.Euler(-s * 8f, 0f, 24f)); var pic = Flat(Pic(s > 0 ? "card1.png" : "card2.png"), new Color(0.92f, 0.90f, 0.86f), false); card[n] = Prim(PrimitiveType.Quad, null, V(-7.33f, 0.765f, z - 0.02f), V(0.31f, 0.112f, 1f), pic, Quaternion.Euler(14f, -90f, 0f)); }
            Prim(PrimitiveType.Quad, null, V(-7.332f, 0.255f, 2.2f), V(0.46f, 0.46f, 1f), Flat(Pic("seal.png"), new Color(1f, 1f, 1f, 0.9f)), Quaternion.Euler(0f, -90f, 0f)); var glass = Prim(PrimitiveType.Cylinder, null, V(-7.72f, 0.755f, 2.45f), V(0.062f, 0.062f, 0.062f), Flat(null, new Color(0.62f, 0.86f, 0.95f, 0.62f))); Vector3 g0 = glass.transform.position; Vector3[] d0 = { desk[0].transform.position, desk[1].transform.position }, k0 = { card[0].transform.position, card[1].transform.position }; bool free = false;
            void Bang(float v = 1f) { for (int i = 0; i < 2; i++) hopD[i].v += v * (i == 0 ? 1f : 0.8f); Mark("bang"); } void Desk() { for (int i = 0; i < 2; i++) { float y = Mathf.Abs(hopD[i].Step(3.4f, 0.22f, 0f, 1f / Fps)); desk[i].transform.position = d0[i] + Vector3.up * y; desk[i].transform.rotation = Quaternion.Euler(y * 160f * (i == 0 ? 1f : -1f), 0f, 0f); card[i].transform.position = k0[i] + Vector3.up * y * 0.8f; if (!free) glass.transform.position = g0 + Vector3.up * y * 0.7f; } }
            Tie(pA, new Color(0.16f, 0.22f, 0.42f)); Tie(pB, new Color(0.86f, 0.66f, 0.20f)); const float Yc = 0.66f; Pose(A, -8.12f, 2.45f, 90f, "Idle", Mood.Smug, Yc); Pose(B, -8.12f, 1.95f, 90f, "Idle", Mood.Offended, Yc); pA.Cut("sit"); pB.Cut("sit"); ManAway(); yield return Settle(20); float flash = -9f; Vector3 lens = V(-4.95f, 1.16f, 2.2f);
            void Flash(float t, params float[] at) { foreach (float f in at) if (At(t, f)) { flash = f; Mark("Camera_Flash", "snd"); } grade.active = true; grade.postExposure.Override(1.15f * Mathf.Exp(-Mathf.Max(0f, t - flash) * 16f) * (t >= flash && t - flash < 0.4f ? 1f : 0f)); }
            void Cam(float t) => Eye(V(-4.95f - 0.03f * t, 1.16f, 2.2f), V(-8.1f, 0.80f, 2.2f), 40f);
            void Face(int i, float t, float tight = 0f) { float z = i == 0 ? 2.45f : 1.95f; Eye(V(-6.42f - 0.06f * t, 1.08f, z + (i == 0 ? -0.10f : 0.10f)), V(-8.1f, 0.90f, z), 39f - tight); Focus(1.62f, 6f); }
            Vector3 Mic(int i) => desk[i].transform.TransformPoint(V(-0.13f, 0.255f, i == 0 ? -0.04f : 0.04f));

            yield return Shot("open", 2.3f, t =>
            {
                Say(pA, "v4_a1", t, 0.10f); Say(pB, "v4_b1", t, 1.58f);
                Flash(t, 0.1f, 0.5f, 0.75f, 1.75f); if (At(t, 0f)) { pA.look = pB.look = lens; } if (At(t, 0.25f)) { pB.To("tall", 4f, 0.4f); pA.To("@sit; H -34; C 8; N 10; HD 10", 4f, 0.5f); }
                if (t > 0.3f && t < 1.05f) pA.reachL = Mic(0) + V(-0.05f, 0.03f + 0.05f * Mathf.Abs(Mathf.Cos((t - 0.45f) * Mathf.PI / 0.26f)), 0.0f); if (At(t, 0.45f) || At(t, 0.71f) || At(t, 0.97f)) { Mark("mictap"); hopD[0].v += 0.10f; }
                if (At(t, 1.05f)) { pA.reachL = null; Mark("mic", "snd"); foreach (var p in new[] { pA, pB }) { p.To("duck", 9f, 0.45f); p.Big(0.16f, 1.15f).Go("puff", 1.6f, 9f); p.shiver = 1.6f; } Ink("gasp", () => Mic(0) + V(0.02f, 0.05f, 0f), 0.26f, 0.6f); }
                if (At(t, 1.6f)) { foreach (var p in new[] { pA, pB }) { p.shiver = 0f; p.To("sit", 4f, 0.42f); p.Go("puff", 1f, 2f, 0.9f).Go("pupil", 0.5f); } pB.look = pA.head.position; pB.Small(); } if (At(t, 1.85f)) { pA.Go("lx", -0.9f, 12f, 0.9f); } if (At(t, 2.1f)) { pA.Small(); pB.look = lens; pA.To("tall", 4f, 0.4f); }
            }, t => { Desk(); Cam(t); Focus(2.9f, 8f); }); flash = -9f;

            float fell = D("v4_a2") + 0.22f, wind = fell + 1.32f;
            yield return Shot("wallpaper", wind + D("v4_a3") + 0.25f, t =>
            {
                Say(pA, "v4_a2", t, 0.10f); Say(pA, "v4_a3", t, wind); Flash(t, 0.4f, fell + 1.1f); if (At(t, 0.1f)) pA.To("present", 5f, 0.4f, -0.5f); if (At(t, 0.55f)) pA.To("sweep", 6f, 0.4f, -0.4f); if (At(t, 1.15f)) pA.To("heart", 5f, 0.4f); if (Tick(t, 0.35f, fell - 0.1f, 0.36f, out int n)) { pB.Add(n % 2 == 0 ? "HD 18; N 8" : "", 6f, 0.5f); }
                if (t > fell && t < fell + 0.85f && Mathf.Repeat(t, 0.1f) < 0.033f) Tear("Living_W", V(-9.9f, 1.9f - 0.9f * Mathf.Repeat(t * 3f, 1f), 1.4f + 1.7f * Mathf.Repeat(t * 1.7f, 1f)), 0.065f, B); if (At(t, fell)) Mark("sheet", "snd");
                if (At(t, fell + 0.12f)) { pB.Add("", 6f); pA.To("shock", 7f, 0.4f); foreach (var p in new[] { pA, pB }) { p.Big(0.2f, 1.12f).Kick("squash", 5f).Go("puff", 1.6f, 8f); } } if (At(t, fell + 0.5f)) { pA.Go("lx", -1f, 10f, 0.9f).Go("ly", 0.35f); pB.Go("lx", 1f, 10f, 0.9f).Go("ly", 0.35f); Sweat(pA, 0.12f, 1f); Sweat(pB, 0.12f, -1f); } if (At(t, fell + 0.92f)) { pA.Go("lx", 0f, 10f, 0.9f).Go("ly", 0f); pB.Go("lx", 0f, 10f, 0.9f).Go("ly", 0f); }
                if (At(t, wind - 0.12f)) { pA.Small(); pA.To("tall", 4f, 0.45f); pB.Go("puff", 1f, 2f); pA.Go("puff", 1f, 2f); } if (At(t, wind + 0.35f)) { pB.Small(); pB.To("tall", 4f, 0.45f); }
            }, t => { Desk(); if (t < fell - 0.03f) { Face(0, t); return; } if (t > wind - 0.05f) { Face(0, t - wind, 3f); return; } Cam(t + 2.2f); Focus(3.3f, 9f); }); flash = -9f;

            var pail = Bucket(); Man(-9.15f, -0.2f, 0f, "BucketWalk", Mood.Alarmed); OnHead(pail, 1.95f * pail.transform.lossyScale.x); yield return Settle(4); float[] word = Words("v4_b2").Select(w => 0.12f + w).ToArray(); float say2 = 3.78f;
            yield return Shot("bucket", say2 + D("v4_b3") + 0.15f, t =>
            {
                Say(pB, "v4_b2", t, 0.12f); Off("v4_p1", t, 1.72f); Say(pB, "v4_b3", t, say2); foreach (float w in word) { if (At(t, Round(w - 0.1f))) pB.To("tall", 10f, 0.6f); if (At(t, Round(w + 0.03f))) { pB.To("@sit; H -34; S 6; C 8; N 12; HD 10; E -14", 11f, 0.45f); pB.Kick("squash", -3f); Bang(0.9f); pA.Kick("hop", 0.5f); } } if (t < word[3] + 0.28f) { bool dn = false; foreach (float w in word) if (t >= w && t < w + 0.13f) dn = true; pB.reachR = dn ? V(-7.80f, 0.72f, 1.90f) : pB.head.position + V(0.12f, 0.24f, -0.20f); } if (At(t, Round(word[3] + 0.28f))) pB.reachR = null; if (At(t, Round(word[3] + 0.4f))) pB.To("tall", 4f, 0.4f);
                Flash(t, 0.5f); if (t < 3.15f) { P.transform.SetPositionAndRotation(V(-9.1f + 0.08f * Mathf.Sin(t * 5f), 0f, Mathf.Lerp(0.0f, 3.2f, t / 3.15f)), Quaternion.Euler(0f, 12f * Mathf.Sin(t * 3.1f), 0f)); if (Mathf.Repeat(t, 0.5f) < 0.033f) { Mark("Step", "snd"); pP.Kick("squash", -2f); } if (Tick(t, 0f, 3.1f, 0.16f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -40 0; UpArm.R 0 -30 0; S 6 6 0" : "UpArm.L 0 30 0; UpArm.R 0 40 0; S 6 -6 0", 5f, 0.5f); } 
                if (At(t, 1.7f)) { pA.Big(0.3f); pA.Go("lx", -1f, 6f, 0.8f).Go("ly", 0.4f); } if (t > 1.9f && t < 2.8f) pA.Go("lx", Mathf.Lerp(-1f, 1f, (t - 1.9f) / 0.9f), 8f, 0.9f); if (At(t, 2.85f)) { pA.Go("lx", 0f, 9f, 0.9f).Go("ly", 0f); pB.look = lens; }
                if (At(t, 3.15f)) { Play("Bonk", Mood.Dizzy, 0.04f); pP.Add("", 9f); pP.Kick("squash", -7f); Mark("CLANG", "snd"); Bang(1.6f); foreach (var p in new[] { pA, pB }) { p.To("duck", 10f, 0.42f); p.Big(0.18f, 1.15f).Kick("hop", 1.3f); } var w = P.HeadPoint; Ink("boom", () => w + V(0.35f, 0.1f, 0f), 0.8f, 0.3f); Burst("star", w + V(0.4f, 0f, 0f), 7, 0.17f, 2.0f, 0.6f); } if (At(t, 3.6f)) { pA.To("sit", 4f, 0.45f); pB.To("sit", 4f, 0.45f); pA.Go("pupil", 0.45f); pB.Go("pupil", 0.45f); } if (At(t, say2 - 0.05f)) { pB.Small(); pB.look = V(-6.42f, 1.08f, 2.05f); pB.To("tall", 5f, 0.45f); }
            }, t => { Desk(); if (t < word[3] + 0.42f) { Face(1, t); return; } if (t > say2 - 0.10f) { Face(1, t - say2, 3f); return; } Cam(t + 5.7f); if (t > 3.15f && t < 3.6f) Shake(2.8f); Focus(Mathf.Lerp(2.9f, 3.7f, S(0.6f, 1.2f, t)), 9f); }); flash = -9f;
            ManAway(); pP.Reset();

            // two paws, one culprit
            yield return Shot("whodidit", 2.95f, t =>
            {
                Off("v4_r1", t, 0.05f); Say(pA, "v4_a4", t, 1.66f); Say(pB, "v4_b4", t, 1.70f);
                if (At(t, 0.05f)) Mark("crowd", "snd"); if (At(t, 0.02f)) pB.Big(0.4f); if (At(t, 0.1f)) { pA.Go("pupil", 0.25f); pB.Go("pupil", 0.25f); } if (At(t, 0.7f)) { Mark("crickets", "snd"); pA.Go("lx", -1f, 9f, 0.9f); pB.Go("lx", 1f, 9f, 0.9f); Sweat(pA, 0.12f, 1f); } if (At(t, 1.1f)) { pA.look = pB.head.position; pB.look = pA.head.position; pA.Go("lx", 0f, 6f); pB.Go("lx", 0f, 6f); }
                if (At(t, 1.5f)) { pA.To("@sit; H -46; E -10", 9f, 0.4f); pB.To("@sit; H -46; E -10", 9f, 0.4f); pA.Kick("squash", -4f); pB.Kick("squash", -4f); } if (At(t, 1.66f)) { Mark("both"); Bang(0.5f); foreach (var p in new[] { pA, pB }) p.Go("pupil", 0.7f).Go("brow", 1.2f).Kick("squash", 6f); pA.look = pB.look = lens; } if (t > 1.66f && t < 2.80f) { float q = 0.01f * Mathf.Sin(t * 40f); pA.reachR = pB.head.position + V(0.12f, 0.12f + q, 0.14f); pB.reachL = pA.head.position + V(0.14f, 0.03f - q, -0.14f); }
                if (At(t, 2.35f)) { pA.Go("lx", -1f, 10f, 0.9f); pB.Go("lx", 1f, 10f, 0.9f); } if (At(t, 2.6f)) { pA.Go("lx", 0f, 10f, 0.9f); pB.Go("lx", 0f, 10f, 0.9f); } if (At(t, 2.80f)) { pA.reachR = pB.reachL = null; }
            }, t => { Desk(); float z = S(1.62f, 1.74f, t); Eye(Vector3.Lerp(V(-5.75f - 0.05f * t, 1.05f, 2.2f), V(-6.15f, 1.02f, 2.2f), z), V(-8.1f, 0.88f, 2.2f), 41f); if (t > 1.66f && t < 1.95f) Shake(1.5f); Focus(Mathf.Lerp(2.35f, 1.95f, z), 7f); });

            pA.Small(); pA.To("tall"); pA.look = lens; yield return Settle(3); free = true; bool gone = false;
            yield return Shot("glass", 3.15f, t =>
            {
                Off("v4_r2", t, 0.45f); const float edge = 1.95f;
                if (At(t, 0.1f)) { pA.Small(); pA.look = V(-5.75f, 1.12f, 2.34f); pA.Go("brow", 0f); pB.Big(0.5f); pB.Go("brow", 0f); } if (t > 0.3f && t < edge + 0.15f) pA.reachR = glass.transform.position + V(-0.055f, 0.03f, 0f); if (At(t, edge + 0.15f)) pA.reachR = null; if (At(t, 0.3f)) pA.To("@tall; C 6; H -38", 3f, 0.6f);
                if (t > 0.6f && t < edge + 0.4f) pB.look = glass.transform.position; if (At(t, 0.9f)) { pB.Go("pupil", 0.2f, 1.2f, 0.9f).Go("size", 1.25f, 1.2f, 0.9f); Sweat(pB, 0.12f, -1f); } if (At(t, 0.55f)) Mark("slide", "snd"); if (At(t, edge + 0.45f)) { pB.To("cover", 7f, 0.5f); pB.look = null; pA.Kick("squash", 2.5f); } if (At(t, edge + 0.62f)) pA.To("shrug", 5f, 0.42f, -0.6f);
                if (t < edge) { float k = S(0.55f, edge, t); glass.transform.position = g0 + V(0.44f * k, 0f, 0.006f * Mathf.Sin(t * 60f) * (k > 0f && k < 1f ? 1f : 0f)); } else { float q = t - edge; if (!gone) { glass.transform.position = g0 + V(0.44f + 0.45f * q, -4.9f * q * q, 0f); glass.transform.rotation = Quaternion.Euler(0f, 0f, -420f * q); if (q > 0.42f) { gone = true; glass.SetActive(false); Mark("GLASS", "snd"); } } }
            }, t => { Desk(); Eye(V(-5.75f, 1.12f, 2.34f), V(-8.0f, 0.78f, 2.36f), 43f); if (t > 2.38f && t < 2.55f) Shake(1.2f); Focus(2.1f, 7f); }); flash = -9f;

            // no further questions: they leave by the shortest way, down
            pA.look = pB.look = lens; float sinkA = 0f, sinkB = 0f;
            yield return Shot("logo", 5.15f, t =>
            {
                Flash(t, 0.55f, 0.8f, 1.15f, 1.35f); if (At(t, 0f)) { pB.To("sit", 4f); pB.look = lens; pB.Go("size", 1f).Go("pupil", 0.4f); } Say(pA, "v4_a5", t, 0.08f); Off("v4_b5", t, 2.86f); Say(pA, "v4_a9", t, 4.05f); if (At(t, 0.05f)) pA.To("@sit; H -30; C 12; N 8; HD 6", 6f, 0.4f); if (At(t, 0.75f)) pA.To("sweep", 6f, 0.4f, -0.5f);
                if (At(t, 1.5f)) { Mark("micdrop"); pA.To("tall", 5f, 0.45f); hopD[0].v += 1.4f; } if (At(t, 1.62f)) { pA.Big(0.4f); pA.Go("lx", -0.9f, 10f, 0.9f); pB.Go("lx", 0.9f, 10f, 0.9f); } if (At(t, 1.7f)) { pA.Go("lx", 0f, 10f); pB.Go("lx", 0f, 10f); bench.SetActive(false); Mark("sink"); }
                sinkA = 0.30f * S(1.75f, 2.35f, t) + 0.30f * S(2.55f, 2.66f, t) - 0.36f * S(3.55f, 4.0f, t); sinkB = 0.30f * S(1.85f, 2.45f, t) + 0.30f * S(2.55f, 2.66f, t) - 0.36f * S(3.7f, 4.2f, t); A.transform.position = V(-8.12f, Yc - sinkA, 2.45f); B.transform.position = V(-8.12f, Yc - sinkB, 1.95f);
                if (At(t, 2.55f)) { Mark("CARD"); Bang(1.0f); } if (At(t, 3.5f)) { foreach (var p in new[] { pA, pB }) { p.To("sit", 3f); p.Big(0.6f).Go("ly", 0.8f); } } if (At(t, 3.98f)) { pA.Go("ly", 0f); pB.Go("ly", 0f); pB.Go("lx", 0.9f, 9f, 0.9f); }
            }, t => { Desk(); if (t < 1.60f) { Face(0, t); return; } Eye(V(-4.95f + 0.05f * t, 1.16f, 2.2f), V(-8.1f, 0.90f, 2.2f), 42f); if (t > 2.55f && t < 2.85f) Shake(1.5f); Focus(2.9f, 8f); });
        }

        // ================================================================== 5. "A co-op game about ruining a renovation"
        static IEnumerator Cozy()
        {
            Fill(1.5f); HouseLamps.Focus = V(-7f, 0.4f, -1.4f); Man(-9f, -1.4f, 90f, "Idle", Mood.Calm, Tool.None, -8f); float v = 1.0f; Vector3 a0 = V(-8.3f, 0.02f, -1.56f), a1 = V(9.2f, 0.02f, -1.56f);
            var roll = Object.Instantiate(P.body.rollerPrefab); foreach (var c in roll.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); props.Add(roll); var mouth = SfUtil.FindDeep(A.transform, "LootSocket"); Pose(A, a0.x, a0.z, 90f, "Idle", Mood.Smug); Away(B); yield return Settle(10, t => Trot(A, a0, a1, 0f, v));
            float dist = (a1 - a0).magnitude, total = 15.1f, drip = 0f, rip = 0f; int rips = 0; bool tripped = false; var paint = new Color(0.5f, 0.88f, 0.75f); float bz = -0.98f, by = 0f; const float Q = 0.5f; float near_ = 0f, aim = 0f;
            yield return Shot("walk", total, t =>
            {
                float x = a0.x + v * t; Trot(A, a0, a1, v * t / dist, v * 1.15f); if (Mathf.Repeat(t, 0.27f) < 0.033f) Mark("pat", "snd", 0.5f);
                Say(pA, "v5_a1", t, 0.35f); Say(pB, "v5_b1", t, 1.70f); Say(pA, "v5_a2", t, 3.02f); Say(pP, "v5_p1", t, 3.66f); Say(pB, "v5_b2", t, 4.62f); Say(pA, "v5_a3", t, 5.80f); Off("v5_p2", t, 6.40f); Say(pB, "v5_b3", t, 7.55f); Say(pA, "v5_a4", t, 8.62f); Say(pB, "v5_b4", t, 9.58f); Say(pA, "v5_a5", t, 11.95f); Say(pB, "v5_b9", t, 13.90f); if (t > 7.5f && t < 8.4f) pB.look = P.HeadPoint; if (At(t, 8.42f)) pB.look = null;
                // both walk to the music: shoulders one way, head the other, a nod on every beat
                if (Tick(t, 0.05f, total, Q, out int bt)) { string l = "H 0 7 9; C 0 -5 -7; HD 7 9 0; T 0 0 0 0 0 34", r_ = "H 0 -7 -9; C 0 5 7; HD 7 -9 0; T 0 0 0 0 0 -34"; pA.Add(bt % 2 == 0 ? l : r_, 3.2f, 0.42f); pA.Kick("squash", -1.5f); if (t > 3.20f && (t < 9.25f || t > 12.53f)) { pB.Add(bt % 2 == 0 ? r_ : l, 3.2f, 0.42f); pB.Kick("squash", -1.5f); } }
                if (At(t, 0.30f)) { pA.Big(0.55f); } if (At(t, 1.15f)) { pA.Go("open", 0.1f, 12f, 0.8f); Ink("spark", () => pA.head.position + V(0.18f, 0.2f, -0.13f), 0.13f, 0.4f, default, 120f); Mark("wink"); } if (At(t, 1.40f)) pA.Go("open", 1f, 12f, 0.7f); if (At(t, 1.70f)) pA.Small();
                drip -= Time.deltaTime; if (drip <= 0f) { drip = 0.30f; EmergentMessSystem.Instance.Splat(EmergentMessSystem.ProjectToFloor(A.transform.position - V(0.15f, 0f, 0.12f)), Vector3.up, paint, 0.13f + 0.07f * Mathf.PerlinNoise(t, 3f)); }
                bool claw = t > 10.25f && t < 12.30f; if (At(t, 0.33f)) { Pose(B, x - 2.2f, bz, 90f, "Trot", Mood.Smug); pB.Big(0.6f); }
                if (t >= 0.33f) { bz = Mathf.MoveTowards(bz, claw ? -0.60f : -1.0f, 1.1f * Time.deltaTime); by = 0f; float gap = Mathf.Lerp(-2.0f, 0.02f, S(0.3f, 1.9f, t)) - 0.80f * S(9.75f, 10.45f, t) + 0.80f * S(12.2f, 13.0f, t); B.transform.SetPositionAndRotation(V(x + gap, 0.02f, bz), Quaternion.Euler(0f, claw ? 84f : 90f, 0f)); B.Clips.Gait(claw ? "ScratchRunL" : "Trot", v * 1.25f); B.Face.mood = claw ? Mood.Happy : Mood.Smug; }
                if (Tick(t, 0.35f, 1.7f, 0.31f, out int hop)) pB.Kick("hop", 0.9f);                                            // runs up skipping
                if (At(t, 3.00f)) { pA.look = pB.head.position; pB.look = pA.head.position; } if (t > 3.00f && t < 3.55f) { pA.look = pB.head.position; pB.look = pA.head.position; } if (At(t, 3.55f)) { pA.look = pB.look = null; pB.Small(); }
                if (claw) { rip -= Time.deltaTime; if (rip <= 0f) { rip = 0.17f; rips++; Tear("Hall_Loop", V(B.transform.position.x + 0.15f, 0.55f + 0.9f * Mathf.PerlinNoise(t * 3f, 1f), -0.42f), 0.024f, B, rips % 6 == 1 ? RipSize.Strip : RipSize.Small); } if (At(t, 10.30f)) Mark("ribbon"); }
                // and the owner of the roller finds out
                if (At(t, 3.42f)) { Man(x - 3.7f, -1.32f, 90f, "NoRoller", Mood.Alarmed); pP.Reset(); pP.Big(0.2f, 1.3f); pP.Kick("hop", 2.2f); Over(pP, "bang", 0.6f, 0.8f, 1.05f); } if (t > 3.42f) P.body.Face.lookAt = A.Mid; if (At(t, 4.40f)) { pP.Small(); Ink("vein", () => pP.head.position + V(0.25f, 0.5f, -0.3f), 0.32f, 1.6f); }
                if (At(t, 4.45f)) { Play("Run", Mood.Angry, 0.15f, 1.0f); Mark("chase"); } if (Tick(t, 4.45f, 6.3f, 0.16f, out int fl)) pP.Add(fl % 2 == 0 ? "UpArm.L 0 -90 -20; UpArm.R 0 90 20; LoArm.L 0 -30 0; LoArm.R 0 30 0; HD 0 6 0" : "UpArm.L 0 -70 20; UpArm.R 0 70 -20; LoArm.L 0 30 0; LoArm.R 0 -30 0; HD 0 -6 0", 5f, 0.5f);
                if (t > 4.45f && !tripped) { P.transform.position += V(2.35f, 0f, 0f) * Time.deltaTime; if (Mathf.Repeat(t, 0.28f) < 0.033f) { Mark("Step", "snd", 0.8f); Ink("puff", ((Func<Func<Vector3>>)(() => { var w = P.transform.position + V(-0.2f, 0.1f, 0f); return () => w; }))(), 0.26f, 0.4f); } if (t > 6.35f) { tripped = true; Play("Slip", Mood.Alarmed, 0.04f, 1f); pP.Add("", 9f); pP.Big(0.18f, 1.35f).Kick("hop", 5.2f); Mark("SLIP", "snd"); } }
                if (At(t, 5.00f)) { pA.look = pB.look = null; pB.Big(0.3f).Go("lx", 0.95f, 10f, 0.9f); pA.Big(0.3f).Go("lx", -0.95f, 10f, 0.9f); } if (At(t, 5.50f)) { pA.Go("lx", 0f, 10f, 0.9f); pB.Go("lx", 0f, 10f, 0.9f); } if (At(t, 5.85f)) { pA.Small(); pB.Small(); }
                if (tripped && t < 7.05f) P.transform.position += V(1.5f, 0f, 0f) * Time.deltaTime; if (At(t, 7.07f)) { Mark("THUD", "snd"); JuiceVfxPool.Play(Vfx.DustPuff, P.transform.position, Quaternion.identity, null, 1.6f); pP.Kick("squash", -9f); pA.Kick("hop", 1.3f); pB.Kick("hop", 1.5f); Burst("star", P.transform.position + V(0.3f, 0.7f, 0f), 7, 0.26f, 2.2f, 0.7f); } if (At(t, 7.40f)) { Play("SitDizzy", Mood.Dizzy, 0.12f); pP.Small(); }
                if (Tick(t, 7.5f, 13f, 0.45f, out int o)) { float a = o * 2.1f; Ink("star", () => pP.head.position + V(0.4f * Mathf.Cos(FilmT * 4f + a), 0.72f, 0.4f * Mathf.Sin(FilmT * 4f + a)), 0.18f, 1.8f, default, 90f); }
                // well done, partner
                if (t > 9.00f && t < 9.50f) { var mid = (pA.head.position + pB.head.position) * 0.5f + V(0.16f, 0.06f + 0.10f * S(9.0f, 9.2f, t), 0f); pA.reachL = mid + V(0f, 0f, -0.03f); pB.reachR = mid + V(0f, 0f, 0.03f); pA.look = pB.look = mid; if (At(t, 9.25f)) { Ink("boom", () => mid, 0.26f, 0.28f); Mark("paws"); } } if (At(t, 9.53f)) { pA.reachL = pB.reachR = null; pA.look = pB.look = null; }
                if (At(t, 11.22f)) pA.Big(0.6f); if (At(t, 11.49f)) pA.Go("lx", -0.9f, 9f, 0.9f); if (At(t, 11.94f)) pA.Go("lx", 0f, 9f, 0.9f); if (At(t, 12.21f)) pA.Small();
                if (At(t, 13.15f)) { Mark("CARD"); foreach (var p in new[] { pA, pB }) { p.Kick("hop", 1.6f); p.Kick("squash", -5f); p.Big(0.2f, 1.15f).Go("ly", 0.9f, 10f).Go("puff", 1.6f, 9f); } } if (At(t, 13.80f)) { pA.Go("pupil", 0.6f).Go("puff", 1f, 2f); pB.Go("pupil", 0.6f).Go("puff", 1f, 2f); } if (At(t, 14.30f)) { pA.Small(); pB.Small(); }
                HouseLamps.Focus = V(x, 0.4f, -1.4f);
            }, t =>
            {
                roll.transform.SetPositionAndRotation(mouth.position, Quaternion.AngleAxis(5f * Mathf.Sin(t * 7f), A.transform.forward) * A.transform.rotation * Quaternion.Euler(0f, 90f, 90f));
                float x = a0.x + v * t, w = S(0.4f, 2.0f, t), lead = Mathf.Lerp(1.5f, 1.98f, w); bool toB = (t > 1.75f && t < 3.0f) || (t > 4.65f && t < 5.75f) || (t > 7.6f && t < 8.55f) || (t > 9.55f && t < 10.1f) || t > 13.85f, toA = t < 0.3f ? false : (t > 5.78f && t < 6.3f) || (t > 8.6f && t < 8.95f) || (t > 11.9f && t < 12.5f);
                near_ = Mathf.Lerp(near_, toA || toB ? 1f : 0f, 0.13f); aim = Mathf.Lerp(aim, toB ? 1f : toA ? -1f : 0f, 0.13f); lead -= 0.46f * near_ * w;
                Eye(V(x + lead, 0.46f + 0.10f * w - 0.04f * near_ + 0.012f * Mathf.Abs(Mathf.Sin(t * Mathf.PI / Q)), Mathf.Lerp(-1.42f, -1.30f, w) + 0.13f * aim), V(x - 1.2f, 0.60f - 0.03f * near_, Mathf.Lerp(-1.56f, -1.30f, w) + 0.24f * aim), 57f); if (t > 7.05f && t < 7.40f) Shake(1.8f); if (t > 13.15f && t < 13.45f) Shake(1.4f); Focus(lead, 10f);
            });
        }

        // ================================================================== 6. "Every bad plan needs two cats"
        static IEnumerator Plan()
        {
            HouseLamps.Focus = V(-7f, 0.3f, 1.6f); ManAway(); var pages = Enumerable.Range(0, 32).Select(i => Pic("plan/plan_" + i.ToString("00") + ".png")).ToArray(); var paper = Flat(pages[0], new Color(0.95f, 0.93f, 0.90f), false); var sheet = Prim(PrimitiveType.Quad, null, V(-7.6f, 0.025f, 1.35f), V(0.86f, 1.18f, 1f), paper, Quaternion.Euler(90f, 0f, 0f));
            Fill(1.5f); Pose(A, -7.84f, 2.12f, 176f, "Idle", Mood.Smug); Pose(B, -7.36f, 2.12f, 184f, "Idle", Mood.Calm); pA.Cut("tall"); pB.Cut("tall"); yield return Settle(16); Vector3 spot = V(-7.72f, 0.06f, 1.72f);
            float b1 = 0.10f + D("v6_a1") + 0.06f, a2 = b1 + D("v6_b1") + 0.05f, b2 = a2 + D("v6_a2") + 0.12f, over = b2 + D("v6_b2") + 0.85f;
            yield return Shot("plan", over, t =>
            {
                Say(pA, "v6_a1", t, 0.10f); Say(pB, "v6_b1", t, b1); Say(pA, "v6_a2", t, a2); Say(pB, "v6_b2", t, b2); float e = b2 + D("v6_b2") - 0.05f;
                paper.SetTexture("_BaseMap", pages[Mathf.Min(31, (int)(t * 10f))]); pA.look = t < b1 ? V(-7.7f, 0f, 1.3f) : t < e ? pB.head.position : cam.transform.position; pB.look = t < b1 - 0.2f ? V(-7.5f, 0f, 1.4f) : t < e ? pA.head.position : cam.transform.position;
                if (t > 0.25f && t < 1.35f) { float u = Mathf.Abs(Mathf.Sin((t - 0.25f) * Mathf.PI / 0.3f)); pA.reachL = spot + V(0f, 0.10f * u, 0f); } if (At(t, 1.35f)) pA.reachL = null; if (At(t, 0.2f)) pA.To("tap2", 5f, 0.5f); if (Tick(t, 0.55f, 1.3f, 0.3f, out int k)) { Mark("tap", "snd"); pA.Kick("squash", -2f); }
                if (At(t, 0.3f)) pB.Big(0.5f); if (At(t, 1.45f)) { Mark("paperbonk"); pB.Go("pupil", 0.25f).Go("size", 1.15f); pB.Kick("hop", 1.3f); pA.To("sit", 5f, 0.4f); } if (At(t, b1)) { pB.Go("pupil", 0.6f).Go("tilt", 12f, 4f, 0.45f); }
                if (At(t, a2)) { pA.To("shrug", 5f, 0.4f, -0.5f); } if (At(t, b2 - 0.25f)) { pB.Go("tilt", 0f); pB.Go("pupil", 0.9f, 3f).Go("size", 1.25f, 3f); pA.To("sit", 4f, 0.45f); } if (At(t, e - 0.1f)) { pB.Small(); Mark("nod"); }
                if (Tick(t, e, over, 0.12f, out int q)) { pA.To(q % 2 == 0 ? "rub" : "rub2", 7f, 0.6f); pB.To(q % 2 == 1 ? "rub" : "rub2", 7f, 0.6f); if (q % 2 == 0) { pA.Kick("squash", 2f); pB.Kick("squash", 2f); } } if (At(t, e + 0.05f)) Mark("evil"); Lips(pA, t, e + 0.05f, 0.7f, 5, 0.7f); Lips(pB, t, e + 0.1f, 0.65f, 5, 0.6f);
            }, t =>
            {
                if (t < b1 - 0.02f) { Eye(V(-7.6f, 1.50f - 0.06f * t, 0.14f + 0.05f * t), V(-7.6f, 0.08f, 1.62f), 57f - 1.5f * t); Focus(0f); }
                else if (t < a2) { Eye(V(-7.52f, 0.62f, 0.95f), V(-7.36f, 0.46f, 2.12f), 44f - 2f * (t - b1)); Focus(1.2f, 6f); }
                else if (t < b2 - 0.05f) { Eye(V(-7.70f, 0.62f, 0.95f), V(-7.84f, 0.46f, 2.12f), 44f - 2f * (t - a2)); Focus(1.2f, 6f); }
                else { Eye(V(-7.6f, 0.60f - 0.05f * (t - b2), 0.62f + 0.06f * (t - b2)), V(-7.6f, 0.44f, 2.12f), 51f); Focus(1.5f, 7f); }
            });
            sheet.SetActive(false); pA.Reset(); pB.Reset();

            // step 1
            Clear(new Bounds(V(0.2f, 0.9f, 2.7f), V(3.6f, 1.7f, 2.0f))); HouseLamps.Focus = V(0f, 0.4f, 1.5f); Pose(B, 0.05f, 2.45f, 180f); pB.Cut("sit"); Man(-0.1f, 0.0f, 0f, "Walk", Mood.Suspicious); Away(A); yield return Settle(8); Vector3 w0 = V(-0.1f, 0f, -0.1f), w1 = V(0f, 0f, 1.30f);
            yield return Shot("step1", 0.14f + D("v6_b3") + D("v6_p1") + 0.22f, t =>
            {
                Say(pB, "v6_b3", t, 0.14f); Say(pP, "v6_p1", t, 0.18f + D("v6_b3"));
                if (At(t, 0.05f)) pB.To("crouch", 9f, 0.6f); if (At(t, 0.18f)) { pB.To("yoohoo", 6f, 0.4f); pB.Kick("squash", 6f); JuiceVfxPool.Play(Vfx.SoundWave, B.Mid + V(0f, 0.1f, -0.25f), Quaternion.Euler(0f, 180f, 0f), B.color, 0.45f); } if (Tick(t, 0.42f, 1.5f, 0.17f, out int i)) pB.To(i % 2 == 0 ? "yoohoo2" : "yoohoo", 6f, 0.45f); 
                P.transform.position = Vector3.Lerp(w0, w1, S(0.35f, 1.7f, t)); P.body.Face.lookAt = B.Mid; if (At(t, 0.25f)) Over(pP, "what", 0.38f, 0.8f, 0.95f); if (At(t, 0.7f) || At(t, 1.2f) || At(t, 1.65f)) { Mark("Step", "snd"); pP.Kick("squash", -1.8f); } if (At(t, 1.65f)) { Play("Idle", Mood.Confused, 0.2f); pP.Add("H 10; S 16; C 6; N 6", 3f, 0.45f); pP.Go("tilt", 12f, 3f); }
                if (At(t, 1.6f)) pB.To("sit", 5f, 0.42f); if (At(t, 1.85f)) { pB.look = cam.transform.position; pB.how2(4f, 0.6f); pB.Add("N 0 0 30; C 0 0 20", 4f, 0.6f); }
            }, t => { Eye(V(0.66f - 0.05f * t, 0.42f, 3.52f), V(-0.02f, 0.84f, 1.4f), 57f); Focus(2.0f, 9f); });

            // step 2
            pP.Reset(); pB.Reset(); Clear(new Bounds(V(0f, 3.8f, 2.3f), V(3f, 2.0f, 2.6f)), 5f); var pail = Bucket(); Vector3 h0 = pail.transform.position; Quaternion r0 = pail.transform.rotation; Pose(A, 0.02f, h0.z - 0.42f, 0f, "Idle", Mood.Smug, 3.40f); pA.Cut("sit"); HouseLamps.Focus = V(0f, 3.4f, 0.4f); yield return Settle(10);
            yield return Shot("step2", 2.75f, t =>
            {
                Say(pA, "v6_a3", t, 2.02f);
                float k = S(1.25f, 2.25f, t); if (At(t, 0f)) { pA.look = cam.transform.position; pA.Big(0.6f); } if (At(t, 0.35f)) { pA.look = V(0f, 1f, 1.4f); pA.Go("ly", -0.9f); } if (At(t, 0.75f)) { pA.look = cam.transform.position; pA.Go("ly", 0f); pA.Go("open", 0.45f, 8f, 0.8f); } if (At(t, 0.95f)) { pA.look = null; pA.To("@crouch; H 10; HD -6; lift .10", 6f, 0.5f); pA.Go("open", 1f).Go("pupil", 0.75f); }
                if (t > 1.0f && t < 2.3f) { var on = pail.transform.position; pA.reachL = on + V(-0.10f, 0.19f, -0.15f); pA.reachR = on + V(0.10f, 0.19f, -0.15f); } if (Tick(t, 1.2f, 2.2f, 0.22f, out int i)) { pA.Kick("squash", i % 2 == 0 ? -2.5f : 2.5f); pA.Go("tilt", i % 2 == 0 ? 9f : -9f, 6f, 0.5f); } if (At(t, 2.25f)) { pA.reachL = pA.reachR = null; pA.To("cheer", 6f, 0.4f); }
                pail.transform.position = h0 + V(0f, 0.02f * Mathf.Sin(k * 3f), 0.22f * k); pail.transform.rotation = r0 * Quaternion.Euler(28f * k * k, 0f, 3f * Mathf.Sin(t * 40f) * (k > 0f && k < 1f ? 1f : 0f)); if (At(t, 1.25f)) Mark("slide", "snd"); if (At(t, 2.2f)) Mark("tip");
            }, t => { Eye(V(-0.16f, 3.80f, 2.35f - 0.12f * t), V(0f, 3.52f, 0.5f), 45f); Focus(1.9f, 8f); });
            pA.Reset();

            // gravity: it takes its time
            HouseLamps.Focus = V(0f, 0.6f, 1.6f); Away(A); Away(B); Man(0f, 1.45f, 0f, "Idle", Mood.Confused); pP.Cut("m_stand"); yield return Settle(6); float size = pail.transform.lossyScale.x;
            yield return Shot("fall", 1.9f, t =>
            {
                Say(pP, "v6_p2", t, 0.08f);
                Vector3 top = V(0f, 3.6f, 1.45f); if (At(t, 0.05f)) { pP.look = V(0.6f, 1.2f, 4f); pP.how2(4f, 0.5f); } if (At(t, 0.3f)) pP.look = V(-0.6f, 1.2f, 4f); if (At(t, 0.6f)) { pP.look = null; pP.To("m_up", 4f, 0.42f); } if (At(t, 0.85f)) { P.body.Face.mood = Mood.Alarmed; pP.Big(0.6f, 1.25f).Go("ly", 0.9f); Mark("ohno"); } if (At(t, 1.05f)) { pP.Go("pupil", 0.15f, 1.6f, 0.9f).Go("size", 1.7f, 1.6f, 0.9f); pP.shiver = 1.2f; Over(pP, "gasp", 0.5f, 0.7f, 0.55f); } if (At(t, 1.35f)) pP.To("@m_shock; HD -14; N -8; S -6", 6f, 0.4f);
                float k = Mathf.Clamp01((t - 0.15f) / 1.68f); pail.transform.position = Vector3.Lerp(top, P.HeadPoint + Vector3.up * 0.46f, k * k); pail.transform.rotation = Quaternion.Euler(180f * S(0.25f, 1.6f, t), 40f * t, 0f);
            }, t => { Eye(V(0.30f, 0.42f, 2.95f), V(0f, 1.72f + 0.1f * (1f - t), 1.45f), 60f - 6f * S(0.9f, 1.8f, t)); Focus(0f); });
            pP.Reset(); OnHead(pail, 1.95f * size); Play("Idle", Mood.Alarmed, 0f); pP.Cut("m_stand"); JuiceVfxPool.Play(Vfx.BigSplat, P.HeadPoint, Quaternion.identity, new Color(0.5f, 0.88f, 0.75f), 0.9f); Mark("CLANG", "snd");
            yield return Shot("clang", 2.0f, t =>
            {
                Off("v6_p3", t, 0.62f);
                if (At(t, 0f)) { pP.To("m_squash", 14f, 0.5f); pP.Now("squash", 0.62f).Go("squash", 1f, 3.6f, 0.16f); var w = P.HeadPoint + V(0f, 0.1f, 0.3f); Ink("boom", () => w, 1.25f, 0.24f); Burst("star", w, 9, 0.22f, 2.6f, 0.7f); } if (At(t, 0.28f)) pP.To("m_shock", 5f, 0.35f); if (At(t, 0.7f)) { pP.To(""); Play("BucketWalk", Mood.Alarmed, 0.15f, 1.2f); }
                if (Tick(t, 0.25f, 2.0f, 0.3f, out int o)) { float a = o * 2.1f; Ink("star", () => P.HeadPoint + V(0.48f * Mathf.Cos(FilmT * 6f + a), 0.50f, 0.48f * Mathf.Sin(FilmT * 6f + a)), 0.20f, 1.0f, default, 120f); }
                if (t > 0.7f) { float u = t - 0.7f; P.transform.SetPositionAndRotation(V(0.28f * Mathf.Sin(u * 3.4f), 0f, 1.45f + 0.25f * u), Quaternion.Euler(0f, 55f * Mathf.Sin(u * 4.2f), 0f)); if (Mathf.Repeat(t, 0.4f) < 0.033f) { Mark("Step", "snd"); pP.Kick("squash", -2.5f); } if (Tick(t, 0.7f, 2.1f, 0.15f, out int f)) pP.Add(f % 2 == 0 ? "UpArm.L 0 -40 0; UpArm.R 0 -30 0; S 0 8 0" : "UpArm.L 0 30 0; UpArm.R 0 40 0; S 0 -8 0", 5f, 0.5f); }
            }, t => { Eye(V(0.12f, 0.95f, 4.15f - 0.25f * Mathf.Exp(-t * 9f)), V(0f, 1.12f, 1.45f), 48f, 5f * Mathf.Exp(-t * 5f) * Mathf.Cos(t * 28f)); Shake(7f * Mathf.Exp(-t * 6f)); Focus(0f); });

            // deal with it
            pP.Reset(); HouseLamps.Focus = V(-6.5f, 0.4f, -1.4f); Man(-5.4f, -1.5f, 90f, "BucketWalk", Mood.Alarmed); Pose(A, -4f, -1.62f, 90f, "Idle", Mood.Smug); Pose(B, -4f, -1.14f, 90f, "Idle", Mood.Smug); Fill(2.0f); var ga = Shades(); var gb = Shades(); ga.transform.localScale = gb.transform.localScale = Vector3.one * 0.86f; yield return Settle(8); float cv = 0.95f; const float Bt = 60f / 94f; float low = 0f;
            yield return Shot("cool", 5.45f, t =>
            {
                Say(pB, "v6_b4", t, 0.76f); Say(pA, "v6_a4", t, 2.42f); Say(pA, "v6_a9", t, 4.38f);
                Vector3 s = V(-4f, 0.02f, -1.62f), e = V(3f, 0.02f, -1.62f); Trot(A, s, e, cv * t / 7f, cv, "Walk"); Trot(B, s + V(-0.05f, 0f, 0.48f), e + V(-0.05f, 0f, 0.48f), cv * t / 7f, cv, "Walk"); A.Face.mood = B.Face.mood = Mood.Smug;
                if (Tick(t, 0.02f, 6f, Bt, out int b)) { string l = "H 0 8 10; C 0 -6 -9; HD 12 10 0; T 0 0 0 0 0 40", r = "H 0 -8 -10; C 0 6 9; HD 12 -10 0; T 0 0 0 0 0 -40"; pA.Add(b % 2 == 0 ? l : r, 2.8f, 0.42f); pB.Add(b % 2 == 0 ? l : r, 2.8f, 0.42f); } if (Tick(t, 0.02f + Bt * 0.5f, 6f, Bt, out int c)) { pA.Kick("squash", 1.2f); pB.Kick("squash", 1.2f); }
                P.transform.SetPositionAndRotation(V(-6.2f + 0.95f * Mathf.Min(t, 1.9f), 0f, -1.4f + 0.35f * Mathf.Sin(t * 2.4f)), Quaternion.Euler(0f, 90f + 40f * Mathf.Sin(t * 2.6f), 0f)); if (At(t, 0.95f)) Mark("shades"); if (At(t, 1.05f)) { Ink("spark", () => ga.transform.position + V(0.05f, 0.03f, -0.1f), 0.16f, 0.4f, default, 120f); Ink("spark", () => gb.transform.position + V(0.05f, 0.03f, 0.1f), 0.16f, 0.4f, default, 120f); }
                if (At(t, 1.9f)) { Play("Bonk", Mood.Dizzy, 0.04f); pP.Kick("squash", -8f); Mark("CLANG", "snd"); var w = P.transform.position + V(0.4f, 1.0f, 0f); JuiceVfxPool.Play(Vfx.BigSplat, P.transform.position + Vector3.up * 1.2f, Quaternion.identity, new Color(0.5f, 0.88f, 0.75f), 1.6f); Ink("boom", () => w, 2.4f, 0.34f); Burst("puff", w, 10, 0.5f, 3.0f, 0.8f); Burst("star", w, 8, 0.3f, 3.4f, 0.8f); }
                if (Tick(t, 2.4f, 6f, 0.45f, out int o)) { float a = o * 2.1f; Ink("star", () => P.HeadPoint + V(0.45f * Mathf.Cos(FilmT * 4f + a), 0.42f, 0.45f * Mathf.Sin(FilmT * 4f + a)), 0.20f, 1.6f, default, 90f); }
                if (At(t, 3.62f)) { Mark("CARD"); pA.Kick("squash", -3f); pB.Kick("squash", -3f); }                                       // they do not even flinch
                if (At(t, 4.2f)) { pA.Big(0.5f); pB.Big(0.5f); Mark("peek"); } if (At(t, 5.2f)) { pA.Small(); pB.Small(); }
            }, t =>
            {
                low = Mathf.MoveTowards(low, t > 4.15f && t < 5.2f ? 1f : 0f, 0.14f);
                foreach (var (g, c, p, lag) in new[] { (ga, A, pA, 0f), (gb, B, pB, 0.12f) }) { float k = S(0.3f + lag, 0.95f + lag, t), bounce = t > 0.95f + lag ? 0.03f * Mathf.Exp(-(t - 0.95f - lag) * 9f) * Mathf.Cos((t - 0.95f - lag) * 30f) : 0f; var fwd = A.transform.forward; g.transform.position = Eyes(c) + V(0.080f + 0.02f * low, 0.026f + 0.75f * (1f - k) + bounce - 0.075f * low, 0f); g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, -(c.transform.rotation * Vector3.up).z + 360f * (1f - k)); }
                float x = -4f + cv * t; Eye(V(x + 1.55f, 0.36f, -1.38f), V(x - 1f, 0.62f, -1.38f), 52f); if (t > 1.9f && t < 2.5f) Shake(3.6f * (2.5f - t) / 0.6f); if (t > 3.62f && t < 3.87f) Shake(1.5f); Focus(1.55f, 9f);
            });
        }
    }
}
