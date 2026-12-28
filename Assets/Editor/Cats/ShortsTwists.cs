using System.Collections;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>After the name of the game: one more turn of the story and something to argue about. One per narrator clip; the question itself is drawn by Tools/Shorts/shorts_stories.py at the mark ASK.</summary>
    public static partial class ShortsStudio
    {
        static void Quiet() { if (A.Held || A.Jailed) A.ResetForRound(true); if (B.Held || B.Jailed) B.ResetForRound(true); Clean(); Away(A); Away(B); ManAway(); foreach (var g in props) if (g != null && g.transform.parent == null && g.name != "Halo") g.SetActive(false); P.HatVisible(true); grade.active = vig.active = true; vig.intensity.Override(0.22f); grade.postExposure.Override(0f); }
        static IEnumerator Twists() { Tint(B, 1.4f); Fill(1.5f); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); Wrecked(16); yield return Settle(60); for (int i = 1; i <= 5; i++) yield return Twist(i); }

        static IEnumerator Twist(int n)
        {
            Quiet(); Lit(Living); Fill(1.5f); if (n != 5) Wrecked(16, z => z.name.Contains("Living"));
            if (n == 1)
            {
                // "They're right behind me... aren't they?"
                Put(A, Living, 0.15f, 0.88f); Put(B, Living, -0.15f, 0.86f); pA.Cut("tall"); pB.Cut("tall"); pA.Big(0.9f, 1.1f); pB.Big(0.9f, 1.1f); pA.life = pB.life = 0f; yield return Settle(40); var w = Words("n1_s9"); float arent = Round(0.25f + w[4]), end = Round(0.25f + D("n1_s9") + 1.5f); Mark("TWIST");
                yield return Shot("twist", end, t =>
                {
                    Off("n1_s9", t, 0.25f); if (At(t, 0.2f) || At(t, 0.75f) || At(t, 1.3f)) Mark("Heart", "snd"); if (At(t, Round(arent - 0.10f))) Mark("whip"); if (At(t, Round(arent + 0.35f))) { pA.look = pB.look = cam.transform.position; pA.Go("tilt", 14f, 2f, 0.6f); pB.Go("tilt", -14f, 2f, 0.6f); } if (At(t, Round(arent + 0.55f))) Mark("ASK"); if (At(t, Round(end - 0.30f))) { Mark("lunge"); pA.To("cheer", 10f, 0.5f); pB.To("cheer", 10f, 0.5f); }
                    if (t > end - 0.30f) { float q = (t - end + 0.30f) / 0.30f; Move(A, Living, 0.15f - 0.03f * q, 0.88f + 0.85f * q, 0f, 0.02f + 0.35f * q); Move(B, Living, -0.15f + 0.03f * q, 0.86f + 0.85f * q, 0f, 0.02f + 0.35f * q); }
                }, t => { float k = Out3(arent - 0.12f, arent + 0.14f, t); View(Living, 0f, 0.62f, 2.05f, Mathf.Lerp(-2.6f, 0f, k), Mathf.Lerp(0.9f, 0.50f, k), Mathf.Lerp(1.2f, 1.0f, k), 52f, 3f * Mathf.Sin(t * 3f) * (1f - k)); Shake(0.8f); vig.intensity.Override(0.5f); grade.postExposure.Override(-0.55f); Focus(0f); });
            }
            if (n == 2)
            {
                // "I'm a DOG person."
                PutMan(Living, 0f, -0.55f, 0f, "Idle", Mood.Calm); pP.Cut("m_hips"); Put(A, Living, 0.30f, 0.28f); Put(B, Living, -0.28f, 0.28f); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(40); float dog = Round(0.22f + Words("n2_p9")[2]); Mark("TWIST");
                yield return Shot("twist", 0.22f + D("n2_p9") + 1.75f, t =>
                {
                    Say(pP, "n2_p9", t, 0.22f); if (At(t, 0f)) { pP.look = cam.transform.position; pP.Big(0.55f); pP.Go("open", 0.6f); } if (At(t, dog)) { Mark("dog"); foreach (var p in new[] { pA, pB }) { p.To("shock", 9f, 0.36f); p.Big(0.16f, 1.25f).Kick("hop", 1.4f).Go("puff", 1.7f, 9f); p.look = cam.transform.position; } } if (At(t, Round(dog + 0.65f))) { pA.look = pB.look = P.HeadPoint; pA.To("sit", 4f, 0.5f); pB.To("sit", 4f, 0.5f); } if (At(t, Round(dog + 0.75f))) Mark("ASK"); if (At(t, Round(dog + 1.35f))) { pA.look = pB.look = cam.transform.position; pA.Go("open", 0.4f).Go("angry", 16f).Go("pupil", 0.4f); pB.Go("open", 0.4f).Go("angry", 16f).Go("pupil", 0.4f); pP.Go("lx", 0.9f, 7f, 0.9f); Sweat(pP, 0.2f, 1f); }
                }, t => { float z = S(dog - 0.05f, dog + 0.08f, t); View(Living, 0f, Mathf.Lerp(1.32f, 0.86f, z), Mathf.Lerp(1.15f, 2.2f, z), 0f, Mathf.Lerp(1.32f, 0.98f, z), -0.4f, 52f); if (t > dog && t < dog + 0.3f) Shake(2.4f); Focus(0f); });
            }
            if (n == 3)
            {
                // "It was... the wind."
                PutMan(Living, 0f, -0.55f, 0f, "Idle", Mood.Alarmed); pP.Cut("m_stand"); Put(A, Living, 0.32f, 0.25f); Put(B, Living, -0.30f, 0.25f); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(40); var w = Words("n3_p9"); float wind = Round(0.45f + w[3]); Mark("TWIST");
                yield return Shot("twist", 0.45f + D("n3_p9") + 1.7f, t =>
                {
                    Say(pP, "n3_p9", t, 0.45f); if (At(t, 0f)) { pP.Big(0.45f, 1.1f); pP.look = cam.transform.position; pA.look = pB.look = cam.transform.position; pP.Go("lx", -0.8f, 7f, 0.9f); } if (At(t, 0.35f)) pP.Go("lx", 0f, 7f, 0.9f); if (At(t, Round(0.45f + w[1] + 0.3f))) { pP.Go("lx", 0.9f, 6f, 0.9f); Sweat(pP, 0.2f, 1f); } if (At(t, wind)) { pP.Go("lx", 0f, 9f, 0.9f); pP.To("S 4; C 2; HD 2 14 0; UpArm.L 0 44 -6; UpArm.R 0 -44 6; LoArm.L 0 -10 -70; LoArm.R 0 10 70; Fingers.L 0 0 0; Fingers.R 0 0 0", 5f, 0.4f, -0.5f); Mark("windy"); } if (At(t, Round(wind + 0.55f))) { pA.look = pB.look = P.HeadPoint; pA.Big(0.4f); pB.Big(0.4f); Mark("crickets", "snd"); } if (At(t, Round(wind + 0.75f))) Mark("ASK"); if (At(t, Round(wind + 1.2f))) { pA.look = pB.look = cam.transform.position; pA.Go("open", 0.45f, 7f); pB.Go("open", 0.45f, 7f); Sweat(pP, 0.2f, -1f); }
                }, t => { View(Living, 0f, 0.84f, 2.2f - 0.05f * t, 0f, 0.98f, -0.4f, 54f - 3f * S(wind + 0.5f, wind + 1.4f, t)); Focus(0f); });
            }
            if (n == 4)
            {
                // "Round... THREE."
                PutMan(Living, 0f, -0.45f, 0f, "Idle", Mood.Furious); pP.Cut("m_hips"); var a = SlipperProp(); var b = SlipperProp(); yield return Settle(40); var w = Words("n4_p9"); float three = Round(0.25f + w[1]); Mark("TWIST");
                yield return Shot("twist", 0.25f + D("n4_p9") + 1.35f, t =>
                {
                    Say(pP, "n4_p9", t, 0.25f); if (At(t, 0f)) { pP.look = Living.W(0f, 0.2f, 0.8f); pP.Go("angry", 18f); } if (At(t, 0.3f)) { pP.look = cam.transform.position; } if (At(t, Round(three - 0.16f))) { pP.To("@m_hips; UpArm.R 0 30 24; LoArm.R 0 30 40; UpArm.L 0 -30 -24; LoArm.L 0 -30 -40; S -6; HD 8", 8f, 0.36f, -0.6f); } if (At(t, three)) { Mark("shoe"); Mark("dual"); pP.Kick("squash", 4f); foreach (var g in new[] { a, b }) { var k = g; Ink("spark", () => k.transform.position + V(0.12f, 0.12f, 0f), 0.3f, 0.6f, default, 90f); } } if (At(t, Round(three + 0.55f))) Mark("ASK"); if (Tick(t, three + 0.4f, 99f, 0.24f, out int i)) { pP.Go("tilt", i % 2 == 0 ? 5f : -5f, 5f, 0.5f); Mark("tapfoot"); }
                }, t => { foreach (var (g, s) in new[] { (a, "R"), (b, "L") }) { g.SetActive(t > three - 0.14f); g.transform.position = Vector3.Lerp(pP.Bone("Hand." + s).position, pP.Bone("Fingers." + s).position, 0.8f) + Vector3.up * 0.10f; g.transform.rotation = Quaternion.LookRotation(Vector3.up + cam.transform.right * (s == "R" ? -0.25f : 0.25f), -cam.transform.forward); } View(Living, 0f, 0.42f, 1.95f - 0.10f * S(three, three + 1.2f, t), 0f, 1.30f, -0.45f, 60f); if (t > three && t < three + 0.35f) Shake(2.4f); vig.intensity.Override(0.42f); Focus(0f); });
            }
            if (n == 5)
            {
                // "I remember... TOO." and the clip starts again with HIM!
                var closet = Object.FindObjectsByType<LinenCloset>(FindObjectsSortMode.None).First(c => c.transform.position.y < 1f); Clear(new Bounds(Closet.W(0f, 0.8f, 1.2f), V(2.0f, 1.7f, 1.9f)), 2f); Lit(Closet); Fill(1.1f); Vector3 shelf = closet.transform.position + V(0f, 0.12f, 0.14f); Pose(A, shelf.x, shelf.z, 0f, "Idle", Mood.Angry, shelf.y); pA.Cut("sit"); pA.Big(0.3f, 1.15f); pA.Go("open", 0.42f).Go("angry", 16f); Doors(closet, 0.05f); yield return Settle(8); var w = Words("n5_a9"); float too = Round(0.35f + w[2]); Mark("TWIST");
                yield return Shot("twist", 0.35f + D("n5_a9") + 1.05f, t => { Say(pA, "n5_a9", t, 0.35f); if (At(t, 0f)) { pA.look = Closet.W(0f, 0.50f, 1.4f); Mark("creak"); } if (At(t, too)) { Mark("remembers2"); pA.Go("pupil", 0.18f, 7f, 0.6f).Go("open", 0.65f); } if (At(t, Round(too + 0.30f))) { pA.Go("tilt", -12f, 2.5f, 0.6f); Mark("ASK"); } }, t => { Doors(closet, 0.05f + 0.30f * S(0.05f, too, t)); vig.intensity.Override(0.55f); vig.color.Override(Color.black); grade.postExposure.Override(-0.8f); View(Closet, 0f, 0.52f, 1.95f - 0.60f * S(0.1f, too + 0.1f, t), 0f, 0.46f, -0.2f, 44f - 4f * S(too, too + 0.1f, t)); Focus(0f); });
            }
            grade.postExposure.Override(0f); vig.intensity.Override(0.22f);
        }
    }
}
