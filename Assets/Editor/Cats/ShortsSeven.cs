using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Seven clips of 23 December, part one: n6 Santa checks the cats, n7 Gary wins, n8 the breakup, n9 the suspect. Storyboards: Docs/Shorts_Seven_Storyboards.md.
    /// Lines: Tools/Shorts/shorts_takes.py. Props: ShortsProps.cs. Graphics and sound: Tools/Shorts/shorts_seven.py.
    /// </summary>
    public static partial class ShortsStudio
    {
        const string Shock = "@m_shock; HD 6; N 4; S 0; C 0";
        static readonly Set Bed2 = new Set(-7.35f, 3.05f, 2.75f, 270f);
        static void Duo(Set s, float gap = 0.25f, float near = 0f, string pose = "sit") { Put(A, s, gap, near); Put(B, s, -gap, near); pA.Cut(pose); pB.Cut(pose); }
        static void Both(Action<Puppet> f) { f(pA); f(pB); }
        /// <summary>Paper comes off a wall for as long as this is called.</summary>
        static void RipAt(float t, string zone, Func<float, Vector3> at, float share, float per = 0.12f) { if (Mathf.Repeat(t, per) < 1f / Fps) { Tear(zone, at(t), share); Mark("rip"); } }
        static float Rnd(float n) => Mathf.PerlinNoise(n * 7.13f, 3.7f);
        static void Halos(GameObject h, Puppet p, float t, float at, float off = 0.40f) { h.SetActive(t > at); h.transform.position = p.head.position + Vector3.up * Mathf.Lerp(0.95f, off, Out3(at, at + 0.3f, t)); h.transform.rotation = Quaternion.Euler(10f, t * 60f, 4f); }

        // ================================================================== n6. Santa checks the cats
        static IEnumerator Santa()
        {
            Tint(B, 1.45f); Fill(1.15f); Lit(Living); ManAway(); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.4f, 1.4f, 3.2f)), 3.2f); Set s = Living; Tree(s.W(-0.66f, 0f, -1.75f), 0.98f); Gift(s.W(-0.52f, 0f, -0.55f), 20f, V(0.30f, 0.20f, 0.26f), new Color(0.24f, 0.45f, 0.62f), Gold); Gift(s.W(0.78f, 0f, -0.75f), -25f, V(0.34f, 0.28f, 0.30f), Red, Snowy); Gift(s.W(0.98f, 0f, -0.35f), 12f, V(0.22f, 0.16f, 0.2f), Gold, Red);
            var glow = new GameObject("TreeGlow").AddComponent<Light>(); glow.transform.position = s.W(-0.55f, 0.9f, -0.5f); glow.color = new Color(1f, 0.62f, 0.32f); glow.range = 2.2f; glow.intensity = 0.55f;
            var hatA = SantaHat(pA); var hatB = SantaHat(pB); var ha = Halo(A); var hb = Halo(B); ha.SetActive(false); hb.SetActive(false); var list = Card("list0", 0.46f, 0.546f); var hand = SantaHand(); var pics = Enumerable.Range(0, 4).Select(i => Pic("seven/list" + i + ".png")).ToArray();
            void Paper(float up, float y = -0.355f) { InLens(list.transform, -0.015f, Mathf.Lerp(-1.05f, y, up), 0.80f, -2.5f, 8f); InLens(hand.transform, 0.205f, Mathf.Lerp(-1.02f, y + 0.262f, up), 0.735f, 62f, 0f, 0f); }
            Duo(s); Both(p => p.Big(0.85f, 1.12f)); yield return Settle(24); var w1 = Words("n6_s1"); float gi = Round(0.04f + w1[0]), bo = Round(0.02f + w1[2]), ask = 0.02f + D("n6_s1") + 0.02f;

            // "Ho ho ho! Ginger and Bordo... Were you GOOD this year?"
            yield return Shot("list", ask + D("n6_s2") - 0.06f, t =>
            {
                Off("n6_s1", t, 0.02f); Off("n6_s2", t, ask); if (At(t, 0f)) { Mark("sleigh"); Mark("unroll"); Both(p => { p.look = cam.transform.position; p.Kick("hop", 0.7f); }); } 
                if (At(t, gi)) { pA.To("cheer", 7f, 0.45f); pA.Kick("hop", 1.2f); Mark("pop1"); } if (At(t, Round(gi + 0.55f))) pA.To("sit", 4f, 0.45f); if (At(t, bo)) { pB.To("tall", 7f, 0.4f); pB.Go("brow", 1f); Mark("pop1"); } if (At(t, Round(bo + 0.6f))) pB.To("sit", 4f, 0.45f);
                if (At(t, Round(ask + 0.45f))) { Both(p => p.Go("pupil", 0.3f)); pA.Go("lx", -0.9f, 9f, 0.9f); pB.Go("lx", 0.9f, 9f, 0.9f); Sweat(pA, 0.12f, 1f); Mark("uhoh2"); } if (At(t, Round(ask + 0.95f))) Both(p => p.Go("lx", 0f, 9f, 0.9f));
            }, t => { View(s, 0f, 0.98f - 0.06f * t / 3f, 1.72f - 0.10f * S(0f, 3f, t), 0f, 0.17f, -0.25f, 54f - 3f * S(ask, ask + 0.6f, t)); Paper(0.55f + 0.45f * Out3(0f, 0.22f, t) - S(ask + 0.7f, ask + 1.0f, t)); Focus(0f); });

            // "VEEERY good!" "ANGELS, sir." and the wall gives up
            float b1 = 0.03f + D("n6_a1") - 0.16f, fall = Round(b1 + 0.46f), what = fall + 0.66f; list.SetActive(false); hand.SetActive(false);
            yield return Shot("angels", what, t =>
            {
                Say(pA, "n6_a1", t, 0.03f); Say(pB, "n6_b1", t, b1); if (At(t, 0f)) { pA.To("pray", 6f, 0.42f); pA.Go("pupil", 0.85f).Go("size", 1.25f).Go("brow", 1.6f); Mark("cute"); } if (At(t, Round(b1 - 0.1f))) { pB.To("pray", 6f, 0.42f); pB.Go("pupil", 0.85f).Go("size", 1.25f).Go("brow", 1.6f); Mark("halo2"); }
                if (Tick(t, 0.1f, fall, 0.13f, out int i)) { float a = i * 2.4f; var at = s.W(0.52f * Mathf.Cos(a), 0.45f + 0.36f * Mathf.Sin(a), 0.05f); Ink("spark", () => at, 0.11f, 0.5f, V(0f, 0.25f, 0f), 90f); }
                if (t > fall && t < fall + 0.5f) RipAt(t, "Living_W", q => V(-9.9f, 2.3f - 2.4f * (q - fall), 1.5f + 1.5f * Rnd(q * 3f)), 0.10f, 0.1f); if (At(t, fall)) { Mark("peel"); Both(p => { p.Go("pupil", 0.18f).Go("open", 1f).Kick("hop", 1.0f); p.life = 0f; }); }
            }, t => { Halos(ha, pA, t, 0.10f); Halos(hb, pB, t, b1 - 0.05f); View(s, 0f, 0.70f, 1.62f - 0.05f * t, 0f, 0.56f + 0.06f * S(fall - 0.05f, fall + 0.15f, t), -0.25f, 52f + 5f * S(fall - 0.05f, fall + 0.15f, t)); if (t > fall) Shake(2.4f); Focus(0f); });

            // "What was THAT?" "Snow, sir."
            Wrecked(8, z => z.name.Contains("Living")); Scraps(64, i => s.W(-1.3f + 2.6f * Mathf.Repeat(i * 0.618f, 1f), 1.15f + 1.7f * Mathf.Repeat(i * 0.377f, 1f), -1.1f + 1.7f * Mathf.Repeat(i * 0.271f, 1f)), i => V(0f, -0.4f, 0f), i => i % 4 == 0 ? Snowy : i % 4 == 1 ? new Color(0.55f, 0.72f, 0.64f) : new Color(0.24f, 0.42f, 0.40f), 0.075f); for (int i = 0; i < 8; i++) Flutter(0.5f); yield return Settle(20); float snow = 0.05f + D("n6_s3") + 0.42f;
            yield return Shot("snow", snow + D("n6_b2") + 0.55f, t =>
            {
                Off("n6_s3", t, 0.05f); Say(pB, "n6_b2", t, snow); if (At(t, 0f)) { pA.Go("lx", 0.95f, 9f, 0.9f); pB.Go("lx", -0.95f, 9f, 0.9f); Mark("crickets", "snd", 0.6f); } if (At(t, 0.6f)) { pA.Go("ly", 0.95f, 5f, 0.8f).Go("lx", 0f); pB.Go("ly", 0.95f, 5f, 0.8f).Go("lx", 0f); }
                if (At(t, Round(snow - 0.12f))) { pB.life = 1f; pB.Go("ly", 0f).Go("pupil", 0.6f).Go("open", 0.75f); pB.To("present", 5f, 0.42f, -0.4f); pA.life = 1f; } if (At(t, Round(snow + 0.4f))) { pA.Go("ly", 0f).Go("pupil", 0.7f); pA.look = pB.head.position; } if (Tick(t, snow + 0.55f, 9f, 0.13f, out int n)) pA.Add(n % 2 == 0 ? "HD 20; N 10" : "", 9f, 0.6f); if (At(t, Round(snow + 0.6f))) pA.look = cam.transform.position;
            }, t => { Flutter(0.42f); Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); View(s, 0f, 0.66f, 1.95f - 0.10f * t / 2f, 0f, 0.66f, -0.3f, 53f); Focus(0f); });

            // "Hmmmm... NICE!"
            list.SetActive(true); hand.SetActive(true); pA.Add(""); Both(p => { p.To("pray", 5f, 0.5f); p.look = cam.transform.position; p.Go("pupil", 0.85f); }); float nice = Round(0.03f + Words("n6_s4")[1] + 0.05f); float hit = 0f;
            yield return Shot("nice", 0.03f + D("n6_s4") + 0.52f, t =>
            {
                Off("n6_s4", t, 0.03f); if (At(t, 0f)) { Both(p => { p.life = 0.3f; p.shiver = 0.6f; }); } if (At(t, nice)) { Show(list, pics[1]); Mark("stampnice"); hit = 1f; Both(p => { p.shiver = 0f; p.life = 1f; p.To("cheer", 7f, 0.42f); p.Kick("hop", 1.7f); }); } if (t > nice + 0.42f) { var mid = (pA.head.position + pB.head.position) * 0.5f + V(0.16f, 0.12f, 0f); pA.reachL = mid + V(0f, 0f, 0.03f); pB.reachR = mid - V(0f, 0f, 0.03f); if (At(t, Round(nice + 0.52f))) { Ink("boom", () => mid, 0.3f, 0.28f); Mark("paws"); } }
            }, t => { Flutter(0.42f); hit *= 0.80f; Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); View(s, 0f, 0.98f, 1.72f, 0f, 0.13f, -0.25f, 56f - 4f * S(0f, nice, t) + 4f * S(nice, nice + 0.1f, t)); Paper(Out3(0f, 0.2f, t), -0.27f - 0.03f * hit); if (t > nice && t < nice + 0.25f) Shake(2.6f); Focus(0f); });
            pA.reachL = pB.reachR = null; list.SetActive(false); hand.SetActive(false);

            // "SANTA! They destroyed my WALLPAPER!"
            Wrecked(14, z => z.name.Contains("Living")); Sweep(); Fill(0.42f); glow.intensity = 0.18f; PutMan(s, 0f, -0.85f, 0f, "Idle", Mood.Furious); pP.Cut("m_stand"); Duo(s, 0.30f, 0.15f, "sit"); Both(p => p.Big(0.85f, 1.2f)); yield return Settle(40); var wp = Words("n6_p1");
            yield return Shot("gary", D("n6_p1") + 0.08f, t =>
            {
                Say(pP, "n6_p1", t, 0.02f); if (At(t, 0f)) { Mark("barge"); pP.look = cam.transform.position; pP.To(Shock, 8f, 0.36f); pP.Big(0.25f, 1.2f).Kick("hop", 1.3f); Both(p => { p.look = cam.transform.position; p.Kick("hop", 0.7f); }); } if (At(t, Round(0.02f + wp[1]))) { pP.To("m_stomp", 7f, 0.4f); pP.Go("angry", 20f); Both(p => { p.To("pray", 5f, 0.45f); p.Go("brow", 1.6f); }); } if (At(t, Round(0.02f + wp[4]))) { pP.To("m_up", 7f, 0.4f); pP.Kick("squash", 4f); Ink("vein", () => pP.head.position + V(0.3f, 0.42f, -0.26f), 0.28f, 1.0f); } if (Tick(t, 0.02f + wp[4], 9f, 0.16f, out int f)) pP.Add(f % 2 == 0 ? "S 0 5 0; HD 0 -5 0" : "S 0 -5 0; HD 0 5 0", 7f, 0.5f);
            }, t => { Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); View(s, 0f, 0.88f, 2.12f - 0.08f * Out3(0f, 0.2f, t), 0f, 0.94f, -0.4f, 57f); Shake(t < 0.3f ? 2.4f : 1.0f); Focus(0f); });

            // "Gary... You yelled at two angels. Forty-seven TIMES!"
            var w5 = Words("n6_s5"); float angels = Round(0.03f + w5[5]), times = Round(0.03f + w5[7]); pP.Add("");
            yield return Shot("yelled", 0.03f + D("n6_s5") + 0.04f, t =>
            {
                Off("n6_s5", t, 0.03f); if (At(t, 0f)) { pP.To("m_stand", 4f, 0.5f); pP.Go("angry", 0f).Go("pupil", 0.3f).Go("brow", 1.0f); pP.life = 0.4f; Sweat(pP, 0.2f, 1f); } if (At(t, Round(0.03f + w5[1]))) { pP.To("m_tiptoe", 4f, 0.5f); pP.Go("lx", -0.8f, 8f, 0.9f); } if (At(t, angels)) { Mark("cute"); Both(p => { p.Go("size", 1.35f); p.Add("HD 16; N 6", 4f, 0.5f); }); pA.Go("tilt", 12f, 3f, 0.5f); pB.Go("tilt", -12f, 3f, 0.5f); pP.look = s.W(0.35f, 1.05f, 1.6f); pP.Go("lx", 0.5f).Go("ly", -0.6f); }
                if (At(t, Round(0.03f + w5[6]))) Mark("count47"); if (At(t, times)) { pP.look = cam.transform.position; pP.To("m_shield", 6f, 0.4f); pP.Go("size", 1.4f).Kick("squash", -5f); Mark("boom2"); }
            }, t => { Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); float z = S(0f, times, t); View(s, 0f, 1.00f, 2.10f - 0.22f * z, 0f, 0.92f + 0.03f * z, -0.45f, 57f); if (t > times && t < times + 0.3f) Shake(2.4f); Focus(0f); });

            // "NAUGHTY!" and a present
            list.SetActive(true); hand.SetActive(true); hit = 0f; var coal = Group("Coal"); { var m = Toon(new Color(0.10f, 0.09f, 0.11f)); for (int i = 0; i < 5; i++) Prim(PrimitiveType.Cube, coal.transform, V(0.05f * Mathf.Cos(i * 1.3f), 0.03f * (i % 2), 0.05f * Mathf.Sin(i * 1.3f)), Vector3.one * (0.085f + 0.015f * (i % 3)), m, Quaternion.Euler(i * 37f, i * 71f, i * 53f)); } coal.SetActive(false); float drop = 1.02f, but = 1.50f;
            yield return Shot("naughty", but + D("n6_p2") + 0.10f, t =>
            {
                Off("n6_s6", t, 0.10f); Say(pP, "n6_p2", t, but); if (At(t, 0.10f)) { Show(list, pics[2]); hit = 1f; Mark("stampnaughty"); pP.To("m_squash", 9f, 0.4f); Both(p => { p.look = pP.head.position; p.Add(""); p.Go("size", 1f).Go("tilt", 0f); p.To("sit", 5f, 0.5f); p.Go("open", 0.55f).Go("pupil", 0.5f); }); } if (At(t, 0.72f)) { pP.To("S 0; C 2; UpArm.L 0 30 -34; UpArm.R 0 -30 34; LoArm.L 0 -16 -78; LoArm.R 0 16 78; Fingers.L 0 20 0; Fingers.R 0 -20 0", 5f, 0.45f); pP.Go("ly", 0.8f); } if (At(t, drop + 0.22f)) { Mark("coal"); pP.Kick("squash", -4f); pP.Go("ly", -0.8f).Go("brow", 1.4f); } if (t > but) Weep(t, but, 9f);
                if (At(t, Round(but + 0.2f))) Both(p => { p.look = cam.transform.position; p.Go("open", 0.45f); });
            }, t => { hit *= 0.80f; Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); float k = S(0.62f, 0.80f, t); View(s, 0f, Mathf.Lerp(1.10f, 0.92f, k), 2.05f, 0f, Mathf.Lerp(0.72f, 0.94f, k), -0.45f, 56f); Paper(1f - S(0.70f, 0.94f, t), -0.08f - 0.04f * hit); if (t > 0.1f && t < 0.35f) Shake(3f); coal.SetActive(t > drop - 0.02f); Vector3 palm = (pP.Bone("Hand.L").position + pP.Bone("Hand.R").position) * 0.5f + V(0.10f, 0.0f, 0f); float q = Mathf.InverseLerp(drop, drop + 0.22f, t); coal.transform.position = Vector3.Lerp(palm + Vector3.up * 1.3f, palm, q * q); coal.transform.rotation = Quaternion.Euler(200f * (1f - q), 40f, 0f); Focus(0f); });

            // the name, with two tails of the story
            list.SetActive(false); hand.SetActive(false); float name = 0.12f;
            yield return Shot("logo", name + 0.92f, t => { Slam(t, name, pA, pB); Weep(t, 0f, 9f); }, t => { Halos(ha, pA, 9f, 0f); Halos(hb, pB, 9f, 0f); coal.transform.position = (pP.Bone("Hand.L").position + pP.Bone("Hand.R").position) * 0.5f + V(0.10f, 0.0f, 0f); View(s, 0f, 0.66f, 2.25f, 0f, 0.90f, -0.3f, 52f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(0f); });

            // "Did you touch the list?" "I IMPROVED it."
            Fill(1.0f); glow.intensity = 0.5f; coal.SetActive(false); ha.SetActive(false); hb.SetActive(false); ManAway(); Clean(); Put(A, s, 0.20f, 0.1f, 12f); Put(B, s, -0.22f, 0.1f, -12f); pA.Cut("sit"); pB.Cut("sit"); Show(list, pics[3]); yield return Settle(12); float a9 = 0.12f + D("n6_b9") + 0.16f, imp = Round(a9 + Words("n6_a9")[1]), end = a9 + D("n6_a9") + 1.20f; Mark("TWIST");
            yield return Shot("twist", end, t =>
            {
                Say(pB, "n6_b9", t, 0.12f); Say(pA, "n6_a9", t, a9); if (At(t, 0f)) { pB.Big(0.45f); pB.look = pA.head.position; pA.Big(0.7f); pA.look = s.W(0.7f, 0.7f, 1.5f); pB.Add("N 6; HD 0 -8 0", 4f, 0.5f); } if (At(t, 0.55f)) pA.Go("lx", -0.8f, 7f, 0.9f); if (At(t, Round(a9 - 0.06f))) { pA.look = pB.head.position; pA.Go("lx", 0f); pA.Go("open", 0.6f); pA.Kick("squash", 3f); }
                if (At(t, imp)) { list.SetActive(true); Mark("improved"); pB.To("shock", 8f, 0.4f); pB.Go("pupil", 0.2f).Go("size", 1.25f); pA.Go("tilt", 10f, 4f, 0.45f); pA.look = pB.look = cam.transform.position; } if (At(t, Round(imp + 0.62f))) { Mark("ASK"); pB.To("sit", 4f, 0.5f); pB.Go("open", 0.55f).Go("pupil", 0.6f).Go("size", 1f); }
            }, t => { View(s, 0f, Mathf.Lerp(0.56f, 0.92f, S(imp - 0.05f, imp + 0.12f, t)), 1.55f, 0f, Mathf.Lerp(0.55f, -0.13f, S(imp - 0.05f, imp + 0.12f, t)), 0f, 54f); if (list.activeSelf) InLens(list.transform, -0.01f, Mathf.Lerp(-1.25f, -0.13f, Out3(imp, imp + 0.2f, t)), 1.10f, 3f, 0f); grade.active = vig.active = true; vig.intensity.Override(0.42f); grade.postExposure.Override(-0.35f); Focus(0f); });
            Day();
        }

        // ================================================================== n7. Gary wins
        static IEnumerator GaryWins()
        {
            Tint(B, 1.4f); Fill(1.3f); Away(A); Away(B); Set s = Kids; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.8f), V(3.4f, 1.8f, 3.4f)), 2.2f); PutMan(s, 0f, -0.35f, 0f, "Idle", Mood.Triumph); pP.Cut("@m_squash; HD -4; N 0"); pP.Big(0.6f, 1.15f); yield return Settle(26); Scraps(70, i => s.W(-0.9f + 1.8f * Mathf.Repeat(i * 0.618f, 1f), 0.2f, -0.6f + 0.9f * Mathf.Repeat(i * 0.377f, 1f)), i => s.W(1.6f * Mathf.Sin(i * 2.4f), 3.4f + 1.8f * Mathf.Repeat(i * 0.43f, 1f), 0.8f * Mathf.Cos(i * 1.9f)) - s.at, i => Party[i % 6], 0.06f); CutNext("winner", pP);

            // "I WON!"
            float won = Round(0.02f + Words("n7_p1")[1] - 0.04f); yield return Shot("won", 0.02f + D("n7_p1") + 0.02f, t =>
            {
                Say(pP, "n7_p1", t, 0.02f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Go("brow", 0.8f); Mark("DRUM"); } if (At(t, won)) { Mark("won"); pP.To("@m_shock; UpArm.L 0 -56 -10; UpArm.R 0 56 10; LoArm.L 0 -14 -10; LoArm.R 0 14 10; HD 4; N 2; S 0; C 0", 9f, 0.38f); pP.Kick("hop", 2.2f).Kick("squash", 5f); pP.Now("eyes", 1f); }
            }, t => { if (t > won) Flutter(0.5f, 3.07f, 2.0f); View(s, 0f, 0.52f, 1.72f - 0.10f * S(won - 0.1f, won + 0.1f, t), 0f, 1.12f, -0.3f, 60f, 4f - 8f * S(0f, 0.9f, t)); if (t > won && t < won + 0.35f) Shake(3f); Focus(0f); });
            Mark("n7_r1", "voice"); yield return Freeze(D("n7_r1") + 0.16f); Sweep();

            // "And today... there are NO cats."
            var w2 = Words("n7_r2"); float no = Round(0.03f + w2[4]); Clean(); PutMan(s, 0f, -0.45f, 0f, "LookAround", Mood.Suspicious); yield return Settle(4);
            yield return Shot("nocats", 0.03f + D("n7_r2") + 0.12f, t => { Off("n7_r2", t, 0.03f); if (At(t, no)) { Mark("nocats"); Play("Idle", Mood.Triumph, 0.1f); pP.To("m_hips", 6f, 0.36f, -0.6f); pP.Big(0.65f, 1.1f); pP.Kick("hop", 1.1f); pP.look = cam.transform.position; } if (Tick(t, no + 0.25f, 9f, 0.22f, out int i)) { pP.Add(i % 2 == 0 ? "H 0 8 6; HD 0 -9 0" : "H 0 -8 -6; HD 0 9 0", 5f, 0.45f); Ink("note", () => pP.head.position + s.W(0.45f * (i % 2 * 2 - 1), 0.25f, 0.2f) - s.at, 0.16f, 0.7f, V(0f, 0.5f, 0f)); } }, t => { View(s, 0f, 1.0f, 1.80f, 0f, 1.05f, -0.4f, 58f - 4f * S(no - 0.1f, no + 0.1f, t)); Focus(0f); });

            // "So Gary finally FINISHED the wall!" "It's... PERFECT."
            Clean(); PutMan(s, -0.1f, -1.18f, 170f, "RollWall", Mood.Happy); P.body.Hold(Tool.Roller); yield return Settle(16); float fin = Round(0.03f + Words("n7_r3")[3]);
            yield return Shot("finished", 0.03f + D("n7_r3") + 0.04f, t => { Off("n7_r3", t, 0.03f); if (Tick(t, 0f, 9f, 0.25f, out int i)) { pP.Add(i % 2 == 0 ? "H 0 9 7; HD 0 -11 0" : "H 0 -9 -7; HD 0 11 0", 5f, 0.45f); Mark("roll"); } if (At(t, fin)) { Mark("ta"); for (int k = 0; k < 5; k++) { var at = s.W(-1f + 0.5f * k, 1.2f + 0.3f * (k % 2), -1.7f); Ink("spark", () => at, 0.3f, 0.7f, default, 90f); } } }, t => { View(s, 0.05f, 1.30f, 1.55f, 0f, 1.32f, -1.4f, 64f - 5f * t / 2.3f, -2f); Focus(0f); });
            Clean(); PutMan(s, 0f, -0.35f, 0f, "Admire", Mood.Happy); pP.Cut("m_stand"); pP.Big(0.70f, 1.15f); yield return Settle(4); float per = Round(0.04f + Words("n7_p2")[1]);
            yield return Shot("perfect", 0.04f + D("n7_p2") + 0.20f, t => { Say(pP, "n7_p2", t, 0.04f); if (At(t, 0f)) { pP.look = s.W(0.2f, 1.75f, 1.2f); pP.To("S 6; C 4; UpArm.L 0 4 -52; UpArm.R 0 -4 52; LoArm.L 0 -40 -100; LoArm.R 0 40 100; Fingers.L 0 20 0; Fingers.R 0 -20 0", 3.5f, 0.45f); pP.Go("brow", 1.2f); } if (At(t, per)) { Mark("choir1"); pP.Go("tilt", 12f, 2f, 0.5f); } if (Tick(t, per, 9f, 0.13f, out int i)) { float a = i * 1.9f; Ink("spark", () => pP.head.position + s.W(0.55f * Mathf.Cos(a), 0.1f + 0.4f * Mathf.Sin(a), 0.1f) - s.at, 0.16f, 0.5f, default, 90f); } }, t => { View(s, 0f, 1.24f, 1.42f - 0.08f * t, 0f, 1.26f, -0.3f, 50f); Focus(0f); });

            // three empty places, each one quieter
            ManAway(); Clean(); yield return Settle(4); yield return Shot("noclaws", D("n7_r4") + 0.30f, t => { Off("n7_r4", t, 0.05f); if (At(t, 0f)) Mark("hush1"); }, t => { View(s, 0.1f, 1.5f, 0.75f - 0.06f * t, 0.1f, 1.5f, -2f, 52f); Focus(0f); });
            var pail = CatToy.All.OfType<ToyBucket>().First(x => x.galleryDrop); Vector3 b0 = pail.transform.position; Clear(new Bounds(V(0.25f, 3.8f, 2.2f), V(2.4f, 2.4f, 2.8f)), 5f); HouseLamps.Focus = V(0f, 3.4f, 0.4f); yield return Settle(12); yield return Shot("nobuckets", D("n7_r5") + 0.30f, t => { Off("n7_r5", t, 0.05f); if (At(t, 0f)) Mark("hush2"); }, t => { Eye(b0 + V(-0.10f, 0.62f, 1.75f - 0.08f * t), b0 + V(0f, 0.12f, 0f), 44f); Focus(0f); });
            HouseLamps.Focus = V(-4f, 0.4f, -1.4f); yield return Settle(12); yield return Shot("nonoise", D("n7_r6") + 0.60f, t => { Off("n7_r6", t, 0.05f); if (At(t, 0f)) Mark("hush3"); if (At(t, 0.95f)) Mark("crickets", "snd", 0.8f); }, t => { Eye(V(-8.6f + 0.1f * t, 0.9f, -1.4f), V(0f, 1.0f, -1.4f), 52f); Focus(0f); });

            // "Huh. It's... quiet."
            Lit(s); PutMan(s, 0f, -0.75f, 0f, "SitDizzy", Mood.Calm); var bowl = Bowl(s.W(0f, 0f, 0.35f), s.yaw); yield return Settle(20); pP.Big(0.6f); pP.Go("brow", 1.0f);
            yield return Shot("quiet", 0.25f + D("n7_r7") + 0.15f, t => { Off("n7_r7", t, 0.25f); if (At(t, 0.7f)) pP.Go("lx", -0.9f, 4f, 0.9f); if (At(t, 1.4f)) pP.Go("lx", 0.9f, 4f, 0.9f); if (At(t, 2.1f)) { pP.Go("lx", 0f, 5f, 0.9f).Go("ly", -0.5f); Mark("sigh"); } }, t => { View(s, 0f, 1.20f, 1.82f, 0f, 0.66f, -0.8f, 66f - 3f * t / 2.7f); grade.active = true; grade.saturation.Override(-32f); grade.postExposure.Override(-0.25f); Focus(0f); });
            var wk = Words("n7_p3");
            yield return Shot("kitty", 0.05f + D("n7_p3") + 0.50f, t => { Say(pP, "n7_p3", t, 0.05f); if (At(t, 0f)) { pP.look = s.W(-0.9f, 0.5f, 0.8f); pP.Go("brow", 1.4f).Go("ly", 0f); } if (At(t, Round(0.05f + wk[1]))) pP.look = s.W(0.9f, 0.5f, 0.8f); if (At(t, Round(0.05f + D("n7_p3") + 0.15f))) { pP.look = s.W(0f, 0.45f, 1.2f); pP.Go("ly", -0.7f); pP.Kick("squash", -2f); Mark("violin"); } }, t => { View(s, 0f, 0.50f, 1.42f, 0f, 0.62f, -0.7f, 52f); Focus(0f); });
            bowl.SetActive(false);

            // one finger
            Clean(); grade.saturation.Override(0f); grade.postExposure.Override(0f); Vector3 wall = V(-1.52f, 4.42f, 2.86f); Man(-2.22f, 2.85f, 96f, "Idle", Mood.Suspicious, Tool.None, 3.05f); pP.Cut("m_stand"); pP.Big(0.5f, 1.1f); yield return Settle(10); float touch = 1.38f, heh = touch + 0.42f, gno = heh + D("n7_p4") * 0.72f;
            yield return Shot("finger", gno + D("n7_r8") + 0.10f, t =>
            {
                Say(pP, "n7_p4", t, heh); Off("n7_r8", t, gno); if (At(t, 0.05f)) { pP.look = V(-2.7f, 4.4f, 0.6f); Mark("look1"); } if (At(t, 0.45f)) { pP.look = V(-1.6f, 4.45f, 4.6f); Mark("look1"); } if (At(t, 0.80f)) { pP.look = wall; pP.To("@m_stand; UpArm.R 0 20 76; LoArm.R 0 6 10; Fingers.R 0 40 0; S 2", 3.4f, 0.6f); pP.Go("pupil", 0.35f); } if (At(t, touch)) { Tear("Kids_Void", wall, 0.012f, null, RipSize.Strip); Mark("scritch"); pP.Go("size", 1.35f).Go("pupil", 0.2f); } if (At(t, heh)) { pP.look = cam.transform.position; pP.Go("pupil", 0.6f).Go("open", 0.6f); pP.Kick("squash", 2f); } if (At(t, Round(gno + 0.5f))) { pP.Go("open", 0.45f).Go("angry", 14f); pP.look = wall; Mark("evil"); }
            }, t => { Eye(V(-2.45f, 4.40f, 0.78f), V(-1.86f, 4.36f, 2.80f), 54f - 6f * S(0.8f, touch, t)); Focus(0f); });

            // "HA HA HA HA! YES!"
            Clean(); PutMan(s, 0f, -1.0f, 180f, "Tantrum", Mood.Happy); yield return Settle(3); Mark("DROP"); Scraps(90, i => s.W(-1.4f + 2.8f * Mathf.Repeat(i * 0.618f, 1f), 1.0f + 1.6f * Mathf.Repeat(i * 0.377f, 1f), -1.6f), i => (s.W(1.8f * Mathf.Sin(i * 2.4f), 1.6f * Mathf.Repeat(i * 0.43f, 1f), 2.6f + 1.4f * Mathf.Cos(i * 1.9f)) - s.at) * 1.1f, i => i % 3 == 0 ? Snowy : new Color(0.24f, 0.32f, 0.48f), 0.10f);
            const float half = 1.20f; yield return Shot("riot", half, t =>
            {
                Off("n7_p5", t, 0.03f); RipAt(t, "Kids_Void", q => V(-1.5f, 4.0f + 1.4f * Rnd(q * 2f), 1.2f + 2.9f * Rnd(q * 3f + 5f)), 0.085f, 0.1f); float side = 0.75f * Mathf.Sin(t * 4.4f); P.transform.position = s.W(side, 0f, -1.0f); if (Tick(t, 0f, 9f, 0.15f, out int i)) { pP.Add(i % 2 == 0 ? "UpArm.L 0 -96 -30; UpArm.R 0 40 40; S 0 10 0; HD 0 12 0" : "UpArm.L 0 -40 -40; UpArm.R 0 96 30; S 0 -10 0; HD 0 -12 0", 6f, 0.5f); pP.Kick("squash", i % 2 == 0 ? 3f : -3f); var at = s.W(side + 0.5f * (i % 2 * 2 - 1), 1.5f, -1.5f); Ink(i % 2 == 0 ? "boom" : "puff", () => at, 0.45f, 0.24f); }
            }, t => { Flutter(0.6f, 3.07f, 1.6f); View(s, 0.2f * Mathf.Sin(t * 3f), 0.9f, 1.55f, 0f, 1.25f, -1.4f, 68f, 6f * Mathf.Sin(t * 6f)); Shake(2.6f); Focus(0f); });

            PutMan(s, 0f, -0.62f, 0f, "Idle", Mood.Happy); pP.Cut("m_stand"); pP.Big(0.5f, 1.25f); foreach (var x in bits) { x.p = s.W(-0.9f + 1.8f * Mathf.Repeat(x.phase * 0.618f, 1f), 1.0f + 1.5f * Mathf.Repeat(x.phase * 0.377f, 1f), -1.1f + 1.7f * Mathf.Repeat(x.phase * 0.271f, 1f)); x.v = Vector3.up * 0.8f; } yield return Settle(3);
            yield return Shot("laugh", D("n7_p5") + 0.95f - half, t =>
            {
                Say(pP, "n7_p5", t, 0.03f - half); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Go("brow", 1.1f).Go("angry", 9f); Mark("rip"); } if (Tick(t, 0f, 9f, 0.13f, out int i)) { pP.To(i % 2 == 0 ? "@m_shock; HD 12; N 4; S -6; C 0; UpArm.L 0 -58 -6; UpArm.R 0 58 6; LoArm.L 0 -14 -6; LoArm.R 0 14 6" : "@m_shock; HD 2; N 0; S 2; C 0; UpArm.L 0 -34 0; UpArm.R 0 34 0; LoArm.L 0 -30 -4; LoArm.R 0 30 4", 8f, 0.5f); pP.Kick("squash", i % 2 == 0 ? 3.4f : -3.4f); if (i % 3 == 0) Mark("rip"); }
            }, t => { Flutter(0.5f, 3.07f, 1.6f); View(s, 0f, 0.92f, 1.62f - 0.22f * S(0f, 1.4f, t), 0f, 1.16f, -0.5f, 56f, 5f * Mathf.Sin(t * 5f)); Shake(2.2f); Focus(0f); });

            // "Should we... stop him?" "He's one of us now."
            Sweep(); ManAway(); Set d = new Set(-4.55f, 3.05f, 2.6f, 90f); Lit(d); Duo(d, 0.22f); Both(p => p.Big(0.4f, 1.12f)); Scraps(46, i => d.W(-0.9f + 1.8f * Mathf.Repeat(i * 0.618f, 1f), 0.5f + 1.4f * Mathf.Repeat(i * 0.377f, 1f), 0.2f + 1.5f * Mathf.Repeat(i * 0.27f, 1f)), i => V(-1.2f, 0.2f, 0f), i => i % 3 == 0 ? Snowy : new Color(0.24f, 0.32f, 0.48f), 0.07f); yield return Settle(8); float a1 = 0.28f + D("n7_b1") + 0.18f; Mark("HUSH");
            yield return Shot("watch", a1 + D("n7_a1") + 0.42f, t => { Say(pB, "n7_b1", t, 0.28f); Say(pA, "n7_a1", t, a1); if (Tick(t, 0f, 9f, 0.31f, out int i)) { Mark("rip"); Both(p => p.look = d.W(0.5f * Mathf.Sin(i * 1.7f), 1.1f + 0.3f * (i % 2), 2.2f)); } if (At(t, Round(0.28f + 0.3f))) { pB.Add("HD 0 -8 0", 4f); } if (At(t, Round(a1 - 0.10f))) { pA.Go("open", 0.55f).Go("pupil", 0.75f); pA.To("tall", 4f, 0.45f); } if (At(t, Round(a1 + 0.95f))) Both(p => { p.Add("HD 14; N 6", 5f, 0.5f); }); if (At(t, Round(a1 + 1.25f))) Both(p => p.Add("", 5f)); }, t => { Flutter(0.5f, 3.07f); View(d, 0f, 0.50f, 1.50f - 0.05f * t, 0f, 0.55f, 0f, 48f); Focus(0f); });

            // "Not ME-OW!"
            Sweep(); Clean(); Wrecked(16, z => z.name.Contains("Kids_Void")); PutMan(s, 0f, -0.85f, 0f, "Triumph", Mood.Triumph); Duo(s, 0.34f, 0.05f); yield return Settle(26); float name = Round(0.04f + Words("n7_s1")[1]);
            yield return Shot("logo", name + 0.92f, t => { Off("n7_s1", t, 0.04f); Slam(t, name, pA, pB); }, t => { View(s, 0f, 0.70f, 1.82f, 0f, 0.96f, -0.3f, 60f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(0f); NoSheets(s); });

            // "Which one of you did THIS?!" Three suspects.
            Clean(); PutMan(s, 0f, -0.15f, 0f, "SitDizzy", Mood.Innocent); PaperEars(pP); P.HatVisible(false); pP.Big(0.68f, 1.15f); PutMan(s, 0f, -0.75f, 0f, "SitDizzy", Mood.Innocent); Duo(s, 0.34f, 0.42f); Both(p => p.Big(0.6f, 1.1f)); yield return Settle(16); float who = 0.12f + D("n7_s9") + 0.20f, meow = who + 0.42f; Mark("TWIST"); grade.active = vig.active = true;
            yield return Shot("twist", meow + D("n7_p9") + 1.35f, t =>
            {
                Off("n7_s9", t, 0.12f); Say(pP, "n7_p9", t, meow); if (At(t, 0f)) { pA.look = pB.look = pP.look = cam.transform.position; Both(p => p.To("pray", 5f, 0.45f)); pP.Go("brow", 1.3f); } if (At(t, Round(who))) { pA.look = pP.head.position; pB.look = pP.head.position; Both(p => { p.To("sit", 5f, 0.5f); p.Go("lx", 0f); }); Mark("look"); pP.Go("lx", -0.9f, 7f, 0.9f); Sweat(pP, 0.2f, 1f); } if (At(t, Round(meow - 0.1f))) { pP.Go("lx", 0f, 9f, 0.9f).Go("size", 1.3f).Go("pupil", 0.74f); pP.Go("tilt", 12f, 3f, 0.45f); Mark("cute"); } if (At(t, Round(meow + 0.62f))) { Mark("ASK"); pA.look = pB.look = cam.transform.position; Both(p => p.Go("open", 0.5f)); }
            }, t => { View(s, 0f, 0.86f, 1.82f - 0.12f * S(meow - 0.15f, meow + 0.1f, t), 0f, 0.70f, -0.4f, 60f); vig.intensity.Override(0.34f); Focus(0f); NoSheets(s); });
            Day();
        }

        // ================================================================== n8. The breakup
        static IEnumerator Breakup()
        {
            Tint(B, 1.5f); Fill(1.5f); ManAway(); Set s = Bed2; Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 0.9f), V(3.6f, 1.7f, 3.4f)), 2.6f); const string W_ = "Bedroom_Kids"; Duo(s, 0.30f); Both(p => p.Big(0.9f, 1.2f)); yield return Settle(26); grade.active = vig.active = true; void Soap(float k = 1f) { grade.saturation.Override(-14f * k); grade.colorFilter.Override(Color.Lerp(Color.white, new Color(1f, 0.90f, 0.90f), k)); vig.color.Override(new Color(0.20f, 0.03f, 0.10f)); vig.intensity.Override(0.38f * k); }

            // "You said the roller was OURS!"
            float ours = Round(0.02f + Words("n8_a1")[5]); yield return Shot("ours", 0.02f + D("n8_a1") + 0.10f, t =>
            {
                Say(pA, "n8_a1", t, 0.02f); Sob(pA, t, 0f, 9f, 0.10f, 0.11f); if (At(t, 0f)) { pA.look = s.W(0.1f, 0.62f, 0.8f); pA.To("heart", 4f, 0.45f); pA.Go("brow", 1.6f); Mark("gasp1"); } if (At(t, ours)) { pA.look = cam.transform.position; pA.Go("angry", 14f).Kick("squash", 4f); pA.To("slam", 7f, 0.4f); Mark("piano"); }
            }, t => { Soap(); View(s, 0.30f, 0.52f, 1.02f - 0.16f * S(0f, 2.2f, t), 0.28f, 0.55f, 0f, 44f, 2f); if (t > ours && t < ours + 0.25f) Shake(1.6f); Focus(0.95f, 4f); });

            // "You were seeing... another BUCKET." one, two, three
            Put(B, s, -0.30f, 0f, 150f); pB.Cut("tall"); yield return Settle(3); var wb = Words("n8_b1"); float buck = Round(0.05f + wb[4]), z1 = buck + 0.42f, z2 = z1 + 0.24f, z3 = z2 + 0.24f;
            yield return Shot("bucket", z3 + 0.62f, t => { Say(pB, "n8_b1", t, 0.05f); if (At(t, 0f)) { pB.look = s.W(-1.2f, 0.7f, -0.6f); pB.Go("open", 0.55f); } if (At(t, Round(0.05f + wb[3]))) { pB.look = cam.transform.position; pB.how2(6f, 0.7f); } Move(B, s, -0.30f, 0f, Mathf.Lerp(150f, 20f, S(0.05f + wb[3], buck, t))); if (At(t, buck)) { pB.Go("open", 1f).Go("pupil", 0.35f); Sob(pB, 0f, 0f, 1f); } if (At(t, Round(z1)) || At(t, Round(z2)) || At(t, Round(z3))) { Mark(t < z1 + 0.1f ? "STING" : "zoom3"); pB.Kick("squash", 2.5f); } }, t => { Soap(); float f = t < z1 ? 46f - 3f * t : t < z2 ? 32f : t < z3 ? 23f : 15f - 1.2f * (t - z3), r = t < z1 ? 0f : t < z2 ? 6f : t < z3 ? -7f : 4f; Vector3 h = pB.head.position; View(s, -0.26f, 0.56f, 1.25f, -0.28f, 0.55f, 0f, f, r); if (t >= z1) cam.transform.rotation = Quaternion.LookRotation(h + V(0f, 0.02f, 0f) - cam.transform.position) * Quaternion.Euler(0f, 0f, r); if (t > z1) Shake(0.5f); Focus(0f); });
            pB.how2(3.4f, 0.62f);

            // "It meant NOTHING!"
            Put(A, s, 0.30f); pA.Cut("sit"); yield return Settle(3); float noth = Round(0.03f + Words("n8_a2")[2]); yield return Shot("nothing", 0.03f + D("n8_a2") + 0.12f, t => { Say(pA, "n8_a2", t, 0.03f); Sob(pA, t, 0f, 9f, 0.12f, 0.08f); if (At(t, 0f)) { pA.look = s.W(-0.2f, 0.5f, 1.0f); pA.To("present", 6f, 0.4f); pA.Go("brow", 1.6f); } if (At(t, noth)) { pA.look = null; pA.look = cam.transform.position; pA.To("@sit; H -50; C -4 14 0; N 10; HD 10 20 0; FR -142 -64 20 34 0; FL 30 10 0 -20 0; E -20", 6f, 0.42f); Mark("swoon"); } }, t => { Soap(); View(s, 0.32f, 0.60f, 1.45f, 0.30f, 0.54f, 0f, 47f, -3f); Focus(0f); });

            // "And how did that make you FEEL?"
            PutMan(s, 0f, -0.80f, 0f, "SitDizzy", Mood.Calm); Put(A, s, 0.36f, 0.30f, 50f); Put(B, s, -0.36f, 0.30f, -50f); pA.Cut("slump"); pB.Cut("tall"); pP.Big(0.6f, 1.05f); var tis = Tissue(); yield return Settle(16); var wf = Words("n8_p1"); float feel = Round(0.03f + wf[6]);
            void Hanky(bool up) { tis.SetActive(true); if (up) { tis.transform.position = pP.head.position + (cam.transform.position - pP.head.position).normalized * 0.34f + V(0f, 0.02f, 0f); tis.transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(FilmT * 30f)); } else { tis.transform.position = pP.Bone("Hand.R").position + V(0f, 0.12f, 0f); tis.transform.rotation = cam.transform.rotation * Quaternion.Euler(20f, 0f, -14f); } }
            const string Cry = "UpArm.L 0 -10 -58; UpArm.R 0 10 58; LoArm.L 0 -60 -86; LoArm.R 0 60 86; Fingers.L 0 20 0; Fingers.R 0 -20 0; S 10; C 8; N 8";
            yield return Shot("feel", 0.03f + D("n8_p1") + 0.10f, t => { Say(pP, "n8_p1", t, 0.03f); if (At(t, 0f)) { pP.look = pB.head.position; pP.Go("tilt", -8f, 2f, 0.6f).Go("brow", 1.2f); pA.look = s.W(1.4f, 0.6f, 0.4f); pB.look = s.W(-1.4f, 0.9f, 0.4f); Mark("therapy"); } if (At(t, Round(0.03f + wf[5]))) { pP.look = cam.transform.position; pP.Go("tilt", 8f, 2f, 0.6f); } if (At(t, feel)) pP.Kick("squash", 2f); }, t => { Soap(); View(s, 0f, 0.80f, 1.86f - 0.05f * t, 0f, 0.70f, -0.4f, 59f); Hanky(false); Focus(0f); });

            // "I feel... UNPETTED." "That's so SAD!"
            float unp = Round(0.03f + Words("n8_b2")[2]); yield return Shot("unpetted", 0.03f + D("n8_b2") + 0.10f, t => { Say(pB, "n8_b2", t, 0.03f); if (At(t, 0f)) { Put(B, s, -0.10f, 0.62f, 0f); Put(A, s, 1.4f, 0.3f); pB.Cut("tall"); pB.Big(0.7f, 1.05f); pP.look = pB.head.position; pB.look = s.W(-0.9f, 0.9f, 0.7f); pB.Go("open", 0.7f); } if (At(t, unp)) { pB.look = cam.transform.position; pB.Go("open", 1f).Go("size", 1.15f).Go("pupil", 0.84f).Go("brow", 1.6f); pB.To("slump", 4f, 0.5f); pB.shiver = 0.9f; Mark("sad1"); } Sob(pB, t, unp, 9f, 0.09f, 0.16f); }, t => { Soap(); tis.SetActive(false); View(s, 0.02f, 0.62f, 1.86f - 0.08f * t, 0.02f, 0.50f, 0f, 47f); Focus(0f); });
            pB.shiver = 0f; pP.Reset(); pP.Big(0.7f, 1.2f); yield return Settle(2); float sad = Round(0.03f + Words("n8_p2")[2]); yield return Shot("sosad", 0.03f + D("n8_p2") + 0.04f, t => { Say(pP, "n8_p2", t, 0.03f); Sob(pP, t, 0f, 9f, 0.20f, 0.07f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Go("brow", 1.6f); Mark("sad2"); } if (At(t, sad)) { pP.Add(Cry, 6f, 0.45f); pP.Go("open", 0.08f, 7f, 0.8f); pP.shiver = 1.6f; Mark("honk"); } }, t => { Soap(); Hanky(t > sad); View(s, 0f, 1.02f, 1.35f, 0f, 0.96f, -0.4f, 52f); Focus(0f); });

            // "I need a MOMENT!" They cry against the wall. Look closely.
            pP.shiver = 0f; pP.Go("open", 0.05f); Free(A, s.W(0.80f, 0f, -1.36f).x, s.W(0.80f, 0f, -1.36f).z, 90f, 3.07f); Free(B, s.W(0.30f, 0f, -1.36f).x, s.W(0.30f, 0f, -1.36f).z, 90f, 3.07f); Clean(); pP.Big(0.6f, 1.2f); pP.Now("open", 0.05f); pP.Add(Cry); PutMan(s, -0.40f, -0.30f, 0f, "SitDizzy", Mood.Alarmed); yield return Settle(12); pa.Next.pawHeld = pb.Next.pawHeld = true; yield return Settle(3); float me = 0.45f;
            yield return Shot("moment", 3.05f, t =>
            {
                Off("n8_a3", t, 0.03f); Sob(pP, t, 0.2f, 9f, 0.18f, 0.12f); pP.shiver = 1.1f; if (Tick(t, 0f, 9f, 0.17f, out int i)) { pA.Add(i % 2 == 0 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); pB.Add(i % 2 == 1 ? "H 0 10 8" : "H 0 -10 -8", 6f, 0.4f); } if (Tick(t, me, 9f, 0.14f, out int k)) { Tear(W_, s.W((k % 2 == 0 ? 0.8f : 0.3f) + 0.4f * (Rnd(k) - 0.5f), 0.7f + 1.2f * Rnd(k + 9f), -1.72f), 0.042f); Mark("sobrip"); } if (At(t, 1.3f)) Mark("honk"); if (At(t, 2.3f)) Mark("honk");
            }, t => { Soap(); Hanky(true); View(s, 0.02f, 0.95f, 1.88f - 0.05f * t, 0.08f, 0.82f, -0.5f, 62f); Focus(2.05f, 2.6f, 110f); });
            pa.Next.pawHeld = pb.Next.pawHeld = false;

            // "Hug it OUT!"
            tis.SetActive(false); Clean(); PutMan(s, 0f, -0.36f, 0f, "SitDizzy", Mood.Happy); pP.Big(0.70f, 1.15f); Duo(s, 0.30f, 0.22f); Both(p => p.Big(0.8f, 1.1f)); yield return Settle(10); float hug = Round(0.03f + Words("n8_p3")[2]);
            yield return Shot("hug", 0.03f + D("n8_p3") + 1.15f, t =>
            {
                Say(pP, "n8_p3", t, 0.03f); Sob(pP, t, 0f, 9f, 0.16f, 0.16f); if (At(t, 0f)) { pA.look = pB.head.position; pB.look = pA.head.position; pP.look = cam.transform.position; pP.Go("brow", 1.4f); } if (At(t, hug)) { Mark("hug"); pA.To("heart", 6f, 0.42f); pB.To("heart", 6f, 0.42f); Both(p => p.Kick("squash", 4f)); } if (t > hug) { float k = Out3(hug, hug + 0.18f, t); Move(A, s, Mathf.Lerp(0.30f, 0.145f, k), 0.22f, -38f * k); Move(B, s, Mathf.Lerp(-0.30f, -0.145f, k), 0.22f, 38f * k); pA.reachL = pB.Bone("Chest").position + s.W(-0.05f, 0.06f, 0.12f) - s.at; pB.reachR = pA.Bone("Chest").position + s.W(0.05f, 0.02f, 0.14f) - s.at; Both(p => p.Go("open", 0.08f, 4f, 0.9f)); }
                if (Tick(t, hug, 9f, 0.09f, out int i)) { float a = i * 2.3f; Ink("heart", () => s.W(0f, 0.72f, 0.3f), 0.15f, 0.9f, s.W(1.0f * Mathf.Cos(a), 0.7f + 0.4f * Mathf.Sin(a), 0f) - s.at); } if (At(t, Round(hug + 0.75f))) Both(p => { p.look = cam.transform.position; p.Go("open", 0.5f, 9f, 0.8f).Go("pupil", 0.5f); });
            }, t => { Soap(); View(s, 0f, 0.70f, 1.72f - 0.10f * S(hug, hug + 0.3f, t), 0f, 0.72f, -0.1f, 54f); Focus(1.66f, 4.0f, 100f); NoSheets(s); });
            pA.reachL = pB.reachR = null;

            // "But nobody was watching... the WALL."
            Wrecked(20, z => z.name.Contains(W_)); yield return Settle(40); var wr = Words("n8_r1"); float wall = Round(0.02f + wr[5]);
            yield return Shot("wall", 0.02f + D("n8_r1") + 0.42f, t => { Off("n8_r1", t, 0.02f); if (At(t, wall)) { Mark("reveal2"); Both(p => { p.Go("open", 0.55f); }); } if (At(t, Round(0.02f + wr[3]))) Both(p => p.look = s.W(0f, 1.4f, -1.5f)); }, t => { float k = S(0.1f, wall, t); Soap(1f - k); View(s, 0f, Mathf.Lerp(0.70f, 1.25f, k), Mathf.Lerp(1.62f, 1.78f, k), 0f, Mathf.Lerp(0.72f, 1.42f, k), -1.0f, Mathf.Lerp(52f, 72f, k)); if (t > wall && t < wall + 0.3f) Shake(2.6f); if (t < wall) Focus(Mathf.Lerp(1.66f, 2.9f, S(wall - 0.55f, wall, t)), Mathf.Lerp(4.0f, 9f, S(wall - 0.55f, wall, t)), Mathf.Lerp(100f, 50f, S(wall - 0.55f, wall, t))); else Focus(0f); NoSheets(s); });

            // "MY WALL!"
            Day(); Clean(); PutMan(s, 0f, -0.55f, 180f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); Duo(s, 0.33f, 0.02f); Both(p => { p.Big(0.5f); p.Go("open", 0.5f); }); yield return Settle(5); float mw = Round(0.30f + Words("n8_p4")[1]);
            yield return Shot("mywall", 0.30f + D("n8_p4") + 0.06f, t => { Say(pP, "n8_p4", t, 0.30f); P.transform.rotation = Quaternion.Euler(0f, s.yaw + Mathf.Lerp(180f, 0f, Out3(0.10f, 0.30f, t)), 0f); if (At(t, 0.10f)) Mark("spin"); if (At(t, 0.28f)) { pP.look = cam.transform.position; pP.To(Shock, 9f, 0.35f); pP.Big(0.16f, 1.5f).Kick("hop", 1.6f); Mark("nope"); } if (At(t, mw)) pP.shiver = 2f; if (At(t, Round(mw + 0.2f))) Both(p => p.look = cam.transform.position); }, t => { View(s, 0f, 0.98f, 1.86f - 0.12f * Out3(0.26f, 0.4f, t), 0f, 0.98f, -0.5f, 60f); if (t > 0.28f) Shake(2f); Focus(0f); NoSheets(s); });

            float name = 0.10f; pP.shiver = 0f; yield return Shot("logo", name + 0.92f, t => { Slam(t, name, pA, pB); Weep(t, 0f, 9f); if (At(t, 0f)) { pP.To(""); Play("Despair", Mood.Alarmed, 0.15f); } }, t => { View(s, 0f, 0.70f, 1.82f, 0f, 0.92f, -0.3f, 58f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(0f); NoSheets(s); });

            // "Therapy WORKS." "Same time tomorrow?"
            ManAway(); Clean(); Duo(s, 0.21f, 0.05f); var ga = Shades(); var gb = Shades(); ga.transform.localScale = gb.transform.localScale = Vector3.one * 0.86f; yield return Settle(8); float a9 = 0.22f + D("n8_b9") + 0.16f; Mark("TWIST");
            yield return Shot("twist", a9 + D("n8_a9") + 1.35f, t => { Say(pB, "n8_b9", t, 0.22f); Say(pA, "n8_a9", t, a9); if (At(t, 0f)) { Both(p => p.look = cam.transform.position); Mark("cool"); } if (At(t, 0.75f)) { pB.Add("HD 12", 6f, 0.5f); } if (At(t, 1.0f)) pB.Add("", 5f); if (At(t, Round(a9 - 0.05f))) { pA.look = pB.head.position; pA.Go("tilt", 9f, 4f, 0.5f); } if (At(t, Round(a9 + 0.8f))) { var mid = (pA.head.position + pB.head.position) * 0.5f + s.W(0f, 0.08f, 0.2f) - s.at; pA.reachL = mid; pB.reachR = mid; pA.look = cam.transform.position; Mark("paws"); } if (At(t, Round(a9 + D("n8_a9") + 0.10f))) Mark("ASK"); }, t => { foreach (var (g, c) in new[] { (ga, A), (gb, B) }) { g.transform.position = Eyes(c) + c.transform.forward * 0.085f + Vector3.up * 0.026f; g.transform.rotation = c.transform.rotation * Quaternion.Euler(0f, (c == A ? pA : pB).At("yaw"), 0f); } View(s, 0f, 0.56f, 1.84f - 0.04f * t, 0f, 0.66f, 0f, 49f); Focus(0f); });
        }

        // ================================================================== n9. The suspect
        static GameObject Fedora(Puppet p) { var g = Group("Fedora"); var m = Toon(new Color(0.20f, 0.18f, 0.22f)); var r = Toon(new Color(0.60f, 0.16f, 0.14f)); Prim(PrimitiveType.Cylinder, g.transform, Vector3.zero, V(0.29f, 0.007f, 0.27f), m); Prim(PrimitiveType.Sphere, g.transform, V(0f, 0.045f, 0f), V(0.175f, 0.155f, 0.165f), m); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 0.022f, 0f), V(0.178f, 0.016f, 0.168f), r); p.Put(g.transform, V(0f, 0.156f, -0.02f), Quaternion.Euler(-9f, 0f, 7f)); return g; }
        /// <summary>Where his wrist has to be for the fingers to touch the moustache; q: side, up, towards the lens.</summary>
        static Vector3 Stache(Set s, Vector3 q) => pP.Bone("Mouth").position + s.W(q.x, q.y, q.z) - s.at;
        static readonly Vector3 STACHE = V(-0.24f, -0.10f, 0.16f);
        const string MOUSTACHE = "@m_stand; UpArm.R 0 8 62; LoArm.R 0 70 118; Fingers.R 0 -20 0";
        static IEnumerator Suspect()
        {
            Tint(B, 1.7f); Fill(0.75f, -0.5f, 0.35f); Set s = Study; Lit(s); Clear(new Bounds(s.W(0f, 0.6f, 0.9f), V(3.0f, 1.5f, 3.0f)), 2.4f); var wood = Toon(new Color(0.34f, 0.24f, 0.18f)); var top = Toon(new Color(0.46f, 0.33f, 0.23f)); var desk = Group("Desk", s.W(0f, 0f, 0.12f), s.yaw); Prim(PrimitiveType.Cube, desk.transform, V(0f, 0.30f, 0f), V(1.70f, 0.60f, 0.62f), wood); Prim(PrimitiveType.Cube, desk.transform, V(0f, 0.62f, 0f), V(1.86f, 0.05f, 0.74f), top); const float T_ = 0.645f;
            var beam = HangingLamp(s.W(0f, 2.02f, -0.28f), 26f, 78f); var lampG = beam.transform.parent; Fedora(pA); Fedora(pB); Tie(pA, new Color(0.62f, 0.14f, 0.14f)); Tie(pB, new Color(0.20f, 0.30f, 0.46f)); PutMan(s, 0f, -0.52f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); pP.Big(0.3f, 1.2f); Put(A, s, 0.52f, 0.05f, 0f, T_); Put(B, s, -0.52f, 0.05f, 0f, T_); pA.Cut("sit"); pB.Cut("sit"); Both(p => p.Big(0.5f)); House(0.10f, beam); yield return Settle(20); House(0.10f, beam); float swing = 1f;
            void Noir(float t) { House(0.10f, beam); swing *= 0.994f; float a = 13f * swing * Mathf.Sin(FilmT * 3.4f); lampG.position = s.W(0f, 2.02f, -0.28f) + s.W(0.022f * a, 0f, 0f) - s.at; lampG.rotation = Quaternion.Euler(0f, s.yaw, 0f) * Quaternion.Euler(0f, 0f, a); grade.active = vig.active = true; grade.saturation.Override(-22f); grade.contrast.Override(14f); grade.colorFilter.Override(new Color(1f, 0.95f, 0.86f)); vig.color.Override(Color.black); vig.intensity.Override(0.46f); }

            // "Where were you at NINE FOURTEEN?!"
            var w1 = Words("n9_a1"); float nine = Round(0.02f + w1[4]);
            yield return Shot("nine", 0.02f + D("n9_a1") + 0.08f, t => { Say(pA, "n9_a1", t, 0.02f); if (At(t, 0f)) { Mark("lampon"); Mark("deskslam"); pA.look = pP.head.position; pB.look = pP.head.position; pA.To("slam", 9f, 0.36f); pA.Go("angry", 18f).Kick("hop", 0.6f); pP.look = pA.head.position; pP.To(Shock, 8f, 0.4f); pP.Kick("hop", 1.0f); pP.Go("brow", 1.2f); } Move(A, s, 0.34f, 0.26f, 40f + 60f * S(0f, 0.15f, t), T_); Move(B, s, -0.36f, 0.20f, -40f, T_); if (At(t, nine)) { Mark("deskslam"); pA.Cut("windup"); pA.To("slam", 10f, 0.34f); pP.Kick("hop", 0.8f); pB.Kick("hop", 0.4f); Sweat(pP, 0.22f, -1f); } }, t => { Noir(t); View(s, 0f, 1.22f, 2.08f - 0.10f * t / 2f, 0f, 1.12f, -0.4f, 57f, t < 0.15f ? 3f : 0f); if (t < 0.25f || t > nine && t < nine + 0.25f) Shake(2.6f); Focus(0f); });

            // "I was PAINTING!" "So you ADMIT... you touched the wall." "He TOUCHED it!"
            float pain = Round(0.02f + Words("n9_p1")[2]); pP.look = cam.transform.position; yield return Shot("painting", 0.02f + D("n9_p1") + 0.04f, t => { Say(pP, "n9_p1", t, 0.02f); if (At(t, 0f)) { pP.look = s.W(0.2f, 1.2f, 1.4f); pP.To("S 4; C 2; UpArm.L 0 44 -6; UpArm.R 0 -44 6; LoArm.L 0 -10 -70; LoArm.R 0 10 70; Fingers.L 0 0 0; Fingers.R 0 0 0", 6f, 0.42f); pP.Go("brow", 1.4f); } if (Tick(t, 0f, 9f, 0.2f, out int i)) Sweat(pP, 0.18f, i % 2 * 2 - 1); if (At(t, pain)) pP.Kick("squash", 3f); }, t => { Noir(t); View(s, 0.1f, 1.40f, 1.02f, 0f, 1.32f, -0.5f, 50f, -3f); Focus(0f); });
            float adm = Round(0.04f + Words("n9_b1")[2]), tou = Round(0.04f + Words("n9_b1")[4]); Put(B, s, -0.52f, 0.05f, -90f, T_); pB.Cut("tall"); yield return Settle(3); House(0.1f, beam);
            yield return Shot("admit", 0.04f + D("n9_b1") + 0.03f, t => { Say(pB, "n9_b1", t, 0.04f); if (At(t, 0f)) { pB.Go("open", 0.5f); pB.look = s.W(-1.2f, 1.2f, 0.4f); } Move(B, s, -0.50f, 0.08f, Mathf.Lerp(-90f, 8f, S(adm, adm + 0.35f, t)), T_); if (At(t, adm)) { pB.look = cam.transform.position; Mark("snap"); } if (At(t, tou)) { pB.Go("open", 0.7f).Go("pupil", 0.35f); pB.To("heart", 4f, 0.5f); Mark("bass"); } }, t => { Noir(t); View(s, -0.40f, 1.14f, 1.36f - 0.16f * S(adm, 2.3f, t), -0.40f, 1.10f, 0f, 43f); Focus(0f); });
            pB.To("sit"); yield return Shot("touched", 0.02f + D("n9_a2") + 0.04f, t => { Say(pA, "n9_a2", t, 0.02f); Move(A, s, Mathf.Lerp(1.4f, 0.12f, Out3(0f, 0.14f, t)), 0.12f, 0f, T_); if (At(t, 0f)) { Mark("slidein"); pA.look = cam.transform.position; pA.To("cheer", 9f, 0.4f); pA.Big(0.25f, 1.2f); pA.Go("angry", 16f); pP.To(Shock, 8f, 0.4f); } }, t => { Noir(t); View(s, 0.02f, 1.18f, 1.62f, 0.06f, 1.20f, 0f, 50f, 5f); Shake(2.4f); Focus(0f); });

            // "And whose ORANGE hair... is THIS?"
            var ex = Card("exhibit", 0.385f, 0.30f); var wx = Words("n9_b2"); float or = Round(0.03f + wx[2]), th = Round(0.03f + wx[5]); Put(A, s, 0.34f, 0.26f, 0f, T_); Put(B, s, -0.36f, 0.20f, 0f, T_); Clean(); Both(p => p.Cut("sit")); Both(p => p.Big(0.5f)); pP.Cut("m_stand"); pP.Big(0.4f, 1.15f); yield return Settle(4); House(0.1f, beam); float p3 = 0.03f + D("n9_b2") + 0.10f, mine = Round(p3 + Words("n9_p3")[1]);
            yield return Shot("hair", p3 + D("n9_p3") + 0.45f, t =>
            {
                Say(pB, "n9_b2", t, 0.03f); Say(pP, "n9_p3", t, p3); if (At(t, 0f)) { pB.look = cam.transform.position; pB.Go("open", 0.55f); pP.look = pB.head.position; pA.look = pB.head.position; } if (At(t, or)) Mark("exhibit"); if (At(t, Round(th - 0.05f))) { Mark("dundun2"); pP.look = cam.transform.position; pP.Go("pupil", 0.2f); pA.Go("pupil", 0.15f).Go("size", 1.35f); pA.look = cam.transform.position; pA.To("shock", 8f, 0.4f); }
                if (At(t, Round(th + 0.40f))) { pA.To("tall", 3f, 0.6f); pA.look = s.W(1.6f, 1.5f, 0.6f); pA.Go("open", 0.6f); Sweat(pA, 0.12f, 1f); Mark("whistle"); } if (At(t, Round(p3))) { pP.look = s.W(0f, 1.05f, 1.6f); pP.To("m_stand", 5f, 0.5f); } if (t > p3) pP.reachR = Stache(s, STACHE); if (At(t, mine)) { pP.look = cam.transform.position; pP.Go("brow", 1.5f); }
            }, t => { Noir(t); float c = S(or - 0.06f, or + 0.06f, t) * (1f - S(th - 0.10f, th, t)); ex.SetActive(c > 0.01f); if (t < th - 0.05f) View(s, -0.34f, 1.14f, 1.36f, -0.36f, 1.10f, 0f, 44f); else View(s, 0f, 1.20f, 2.06f - 0.10f * S(th, p3 + 1f, t), 0f, 1.12f, -0.4f, 55f); InLens(ex.transform, -0.005f, Mathf.Lerp(-0.62f, 0.03f, c), 0.72f, Mathf.Lerp(-22f, -4f, c), 0f); Focus(0f); });

            pP.reachR = null; pP.Now("ik.R", 0f);
            // "Was it... ME?"
            float mee = Round(0.10f + Words("n9_p4")[2]); yield return Shot("me", 0.10f + D("n9_p4") + 0.06f, t => { Say(pP, "n9_p4", t, 0.10f); if (At(t, 0f)) { pP.look = s.W(-0.1f, 0.95f, 0.9f); pP.To("S 2; C 4; N 8; UpArm.L 0 10 -40; UpArm.R 0 -10 40; LoArm.L 0 -40 -80; LoArm.R 0 40 80", 3f, 0.6f); Mark("CONFUSE"); } if (At(t, mee)) { pP.look = cam.transform.position; pP.Go("size", 1.5f).Go("pupil", 0.14f); pP.shiver = 1.2f; Mark("boom2"); } }, t => { Noir(t); float k = S(0f, 1.7f, t); View(s, 0f, 1.36f, Mathf.Lerp(1.45f, 0.62f, k), 0f, 1.34f, -0.5f, Mathf.Lerp(36f, 74f, k), 4f * Mathf.Sin(t * 2.5f)); Focus(0f); });

            // "Sign here." "I'm a MONSTER!"
            pP.shiver = 0f; var conf = Card("confess", 0.52f, 0.347f); var near = Card("confess", 0.40f, 0.267f); Put(A, s, 0.34f, 0.24f, -20f, T_); Put(B, s, -0.36f, 0.20f, 10f, T_); pA.Cut("sit"); pA.Big(0.8f, 1.15f); yield return Settle(3); House(0.1f, beam); float p5 = 0.04f + D("n9_a3") + 0.20f, mon = Round(p5 + Words("n9_p5")[2]);
            yield return Shot("sign", p5 + D("n9_p5") + 0.06f, t =>
            {
                Say(pA, "n9_a3", t, 0.04f); Say(pP, "n9_p5", t, p5); Sob(pP, t, p5, 9f, 0.2f, 0.09f); if (At(t, 0f)) { pA.look = cam.transform.position; pA.To("present", 6f, 0.42f); Mark("cute"); pP.look = s.W(0.1f, 1.0f, 1.4f); } if (At(t, Round(p5))) { pP.To("@m_shock; HD 12; N 8", 7f, 0.4f); pP.Go("open", 0.1f); pP.look = null; Mark("sad2"); } if (At(t, mon)) { pP.To("UpArm.L 0 -10 -58; UpArm.R 0 10 58; LoArm.L 0 -60 -86; LoArm.R 0 60 86; S 6; C 4; N 10; HD 14", 5f, 0.5f); pP.shiver = 1.4f; } if (At(t, Round(mon + 0.35f))) { pB.look = pA.head.position; pA.look = pB.head.position; Both(p => p.Go("open", 0.5f)); }
            }, t => { Noir(t); View(s, 0f, 1.26f, 2.02f, 0f, 1.06f, -0.3f, 55f); conf.transform.position = s.W(Mathf.Lerp(0.7f, 0.0f, Out3(0.05f, 0.3f, t)), T_ + 0.012f, 0.20f); conf.transform.rotation = Quaternion.Euler(90f, s.yaw + 180f + 8f, 0f); float c = S(0.02f, 0.14f, t) * (1f - S(0.62f, 0.74f, t)); near.SetActive(c > 0.01f); InLens(near.transform, 0f, Mathf.Lerp(-0.62f, 0.06f, c), 0.72f, Mathf.Lerp(18f, 3f, c)); Focus(0f); });
            conf.SetActive(false); near.SetActive(false); pP.shiver = 0f;

            // the mugshot
            foreach (var g in new[] { desk, lampG.gameObject }) g.SetActive(false); Away(A); Away(B); Clean(); Lit(Living); Fill(0.7f); House(1f); Set m_ = Living; PutMan(m_, 0f, -0.9f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); pP.Big(0.5f, 1.15f); pP.Go("brow", 1.5f); yield return Settle(30); CutNext("suspect", pP);
            yield return Shot("mug", 0.20f, t => { if (At(t, 0f)) { pP.look = cam.transform.position; Mark("Camera_Flash", "snd"); Mark("mug"); } }, t => { Day(); grade.contrast.Override(0f); grade.postExposure.Override(2.2f * Mathf.Exp(-t * 16f)); View(m_, 0f, 1.22f, 1.62f, 0f, 1.20f, -0.9f, 46f); Focus(0f); });
            yield return Freeze(1.20f);

            // the name
            desk.SetActive(true); lampG.gameObject.SetActive(true); Lit(s); Fill(0.75f, -0.5f, 0.35f); ManAway(); Clean(); Put(A, s, 0.24f, 0.05f, 0f, T_); Put(B, s, -0.24f, 0.05f, 0f, T_); Both(p => p.Cut("sit")); yield return Settle(16); House(0.1f, beam); swing = 0.4f; float name = 0.12f;
            yield return Shot("logo", name + 0.92f, t => { Slam(t, name, pA, pB); }, t => { Noir(t); grade.postExposure.Override(0.55f); View(s, 0f, 1.10f, 2.08f, 0f, 1.24f, 0f, 50f); if (t > name && t < name + 0.3f) Shake(2.4f); Focus(0f); });

            // "That's the fourth painter this month." "NEXT!"
            pA.Small(); pB.Small(); Both(p => p.To("sit")); float a9 = 0.20f + D("n9_b9") + 0.22f, nx = Round(a9 + 0.05f); Mark("TWIST");
            yield return Shot("twist", a9 + D("n9_a9") + 1.45f, t => { Say(pB, "n9_b9", t, 0.20f); Say(pA, "n9_a9", t, a9); if (At(t, 0f)) { pB.Big(0.5f); pA.Big(0.5f); pB.look = pA.head.position; pA.look = s.W(0f, 1f, 1.4f); pB.Go("open", 0.5f); pA.Go("open", 0.5f); } if (At(t, 1.35f)) pA.Go("lx", -0.9f, 7f, 0.9f); if (At(t, nx)) { pA.look = pB.look = cam.transform.position; pA.Go("lx", 0f).Go("open", 1f); pA.To("slam", 9f, 0.36f); Mark("deskslam"); pB.Kick("hop", 0.4f); } if (At(t, Round(nx + 0.55f))) Mark("ASK"); }, t => { Noir(t); grade.postExposure.Override(0.55f); View(s, 0f, 1.08f, 2.06f - 0.05f * t, 0f, 1.16f, 0f, 44f); if (t > nx && t < nx + 0.25f) Shake(2.2f); Focus(0f); });
            Day(); grade.contrast.Override(0f); House(1f);
        }
    }
}
