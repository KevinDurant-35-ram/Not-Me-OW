using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SixtyFun.Cats
{
    /// <summary>The sixth place, part two: the funniest and the only sad scene. Then the inspector sees a house he likes, contract No. 8, and the last screen.</summary>
    public partial class Story
    {
        const float LineA = 0.585f, LineB = 0.735f; Sticker nameA, nameB, nameC;
        /// <summary>His own line under the names, as it is being written; u0 = where a line begins.</summary>
        void OwnName() { nameA = Pic(Lang("sign_a"), OnNames(0.335f, LineA), Out_, 1.31f, 0.246f, 0f, 1f, 5); nameB = Pic(Lang("sign_b"), OnNames(0.285f, LineB), Out_, 0.92f, 0.345f, 0f, 1f, 5); nameC = Pic(Lang("sign_c"), OnNames(0.285f, LineB), Out_, 0.92f, 0.345f, 0f, 1f, 6); nameA.Write(0f); nameB.Write(0f); nameC.Write(0f); }
        static Vector3 Tip(float v, float u0, float metres, float k, float t) => OnNames(u0 + metres / NamesW * k, v) + new Vector3(0.02f, 0.03f * Mathf.Sin(t * 23f), 0f);
        Transform Pencil() { var g = Empty("Pencil", Vector3.zero); g.localScale = Vector3.one * 1.7f; Shape(PrimitiveType.Cylinder, g, new Vector3(0f, 0f, 0f), new Vector3(0.022f, 0.085f, 0.022f), Paint(new Color(0.95f, 0.66f, 0.20f))); Shape(PrimitiveType.Cylinder, g, new Vector3(0f, -0.09f, 0f), new Vector3(0.012f, 0.012f, 0.012f), Paint(new Color(0.15f, 0.14f, 0.16f))); return g; }

        IEnumerator Finale()
        {
            // ---------------------------------------------------------------- 1. rejected
            Corner(); Deal(); var strip = Sheet(V(WallX + 0.05f, 0.35f, 1.55f), Out_, 0.9f, 2.45f); P.HatVisible(false); var boss = Boss(V(-7.95f, 0f, 2.55f), 90f, "Write", Mood.Suspicious); CatsScore.Instance?.Scene("inspector", 0.8f); fill.intensity = 0.5f; HouseLamps.Focus = V(-8.2f, 1f, 2f); Hide(V(-7.9f, 0f, 0.3f), V(-5.2f, 2f, 4.6f)); var bossFace = R.finale.inspector.GetComponent<CharacterFace>();
            yield return Shot("1", 5.6f, t =>
            {
                boss.look = t < 1.6f ? V(-7.2f, 1.1f, 2.45f) : V(-5f, 1.6f, 2.4f); if (At(1.55f)) { boss.To("m_stamp", 3.5f, 0.7f); bossFace.mood = Mood.Angry; } if (At(2.42f)) { boss.To("m_slam", 9f, 0.5f); AudioManager.Play(Sfx.StickSwish, null, 0.5f, 0.8f); }
                if (At(2.6f)) { hud.Stamp(false); Snd("Stamp"); shake = 0.9f; CatsScore.Instance?.Scene(null, 0f);  } if (At(3.7f)) { hud.StampOff(); boss.To("m_hips", 4f); }
                if (At(3.75f)) Snd("Paper_Slide", 1f, 0.8f); strip.Peel(S(3.6f, 5.0f, t)); if (At(4.6f)) Snd("Paper_Slap", 0.6f, 0.8f);
            }, t => Eye(L(V(-5.35f, 1.42f, 2.25f), V(-5.55f, 1.40f, 2.25f), S(0f, 5.6f, t)), V(-8.2f, 1.28f, 2.35f), 44f));

            // ---------------------------------------------------------------- 2. "ran..."
            R.finale.inspector.gameObject.SetActive(false); Hide(strip.t); OwnName(); var pen = Pencil(); var p = Man(V(-9.32f, 0f, 2.35f), 270f, "Idle", Mood.Weepy); p.Cut("m_stand"); p.Add("Fingers.L 0 75 0"); p.reachSpeed = 9f; bool snapped = false; Vector3 broken = Vector3.zero;
            Vector3 nib = Vector3.zero; void Write(float t, float a0, float a1, float b0, float b1, Sticker last, float lastMetres)
            {
                float a = Mathf.InverseLerp(a0, a1, t), b = Mathf.InverseLerp(b0, b1, t); nameA.Write(a); last.Write(b); Vector3 tip = b <= 0f ? Tip(LineA, 0.07f, 1.22f, a, t) : Tip(LineB, 0.10f, lastMetres, b, t); float z = Mathf.Clamp(tip.z + 0.54f, 1.9f, 3.05f); P.transform.position = V(-9.32f, 0f, Mathf.Lerp(P.transform.position.z, z, 1f - Mathf.Exp(-4f * Time.deltaTime))); p.reachL = tip + V(0.19f, -0.06f, 0.12f); p.look = tip; nib = tip;
            }
            yield return Shot("2", 5.6f, t =>
            {
                if (t < 3.0f) Write(t, 0.5f, 2.05f, 2.3f, 3.0f, nameB, 0.30f); if (At(0.6f)) DemoSound.PlayTake("Pencil_Write", 3); if (At(2.3f)) DemoSound.PlayTake("Pencil_Write", 0);
                if (At(3.0f)) { snapped = true; broken = pen.position; Snd("Pencil_Snap"); shake = 0.15f; p.reachL = null; p.To("m_sag"); p.Kick(-1.5f); p.look = nameB.t.position; } if (At(3.7f)) Snd("Painter_Sigh", 0.8f); if (t > 4.1f) DemoSound.Loop("Purr_Duo", null, 0.7f); if (At(4.05f)) Hum("cat_sleep", V(-9.1f, 2.45f, 1.55f), 1.5f); if (At(4.4f)) { p.look = V(-8.4f, 4.2f, 1.2f); p.To("m_stand", 3f); Gary.mood = Mood.Confused; }
            }, t => { float k = S(3.5f, 4.2f, t); Eye(L(V(-7.45f, 1.72f, 0.95f), V(-6.35f, 1.35f, 0.85f), k), L(V(-9.9f, 1.62f, 2.12f), V(-9.3f, 1.45f, 2.4f), k), Mathf.Lerp(40f, 46f, k)); },
            t => { pen.gameObject.SetActive(t > 0.45f); if (!snapped) Held(pen, p, nib); else { float f = t - 3f; pen.position = broken + V(0.35f * f, 0.5f * f - 4.9f * f * f, 0.1f * f); pen.Rotate(0f, 0f, 420f * Time.deltaTime); if (pen.position.y < 0.02f) pen.position = V(pen.position.x, 0.02f, pen.position.z); } });

            // ---------------------------------------------------------------- 3. pink paws
            Loft(4, false); HouseLamps.Focus = V(1.8f, 3.6f, 0.2f); p = Man(V(-2.4f, 3.052f, -1.35f), 90f, "Idle", Mood.Confused); p.To(""); Vector3 from = V(-1.35f, 3.052f, -1.30f), door = V(2.85f, 3.052f, -0.35f); for (int i = 0; i < 15; i++) { float k = i / 14f; Vector3 q = L(from, door, k) + V(0f, 0.012f, 0f) + Vector3.Cross(Vector3.up, (door - from).normalized) * (i % 2 == 0 ? 0.09f : -0.09f); Pic("paw", q, Vector3.up, 0.15f, 0.15f, 0f, 1f, 2, (door - from).normalized); }
            var glow = Keep(new GameObject("Story_Glow")).AddComponent<Light>(); glow.type = LightType.Point; glow.range = 6f; glow.intensity = 4f; glow.color = new Color(1f, 0.74f, 0.40f); glow.shadows = LightShadows.None; glow.transform.position = V(2.95f, 4.2f, 0.9f); Music("story_warm", 0.7f); fill.intensity = 0.15f;
            yield return Shot("3", 4.4f, t => { DemoSound.Loop("Purr_Duo", null, Mathf.Lerp(0.6f, 1.1f, t / 4.4f)); Walk(from, L(from, door, 0.92f), t, 1.12f); if (At(0.4f) || At(1.05f) || At(1.7f) || At(2.35f) || At(3.0f) || At(3.65f)) Snd("Cut_Boots", 0.6f); p.look = t < 1.6f ? P.transform.position + P.transform.forward * 0.9f : V(3f, 4.1f, 1.2f); glow.intensity = Mathf.Lerp(4f, 8f, t / 4.4f); }, t => Eye(L(V(-3.15f, 3.42f, -1.55f), V(-2.25f, 3.40f, -1.45f), S(0f, 4.4f, t)), V(2.2f, 3.78f, 0.1f), 47f));

            // ---------------------------------------------------------------- 4. we just sit here
            Destroy(glow.gameObject); foreach (var x in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (x.name == "Story_Pic" && x.transform.position.y < 3.1f && x.transform.position.y > 3f) Hide(x.transform); HouseLamps.Focus = House.transform.position + Vector3.up; House.Shine = 0.5f; ManAway(); PlanUp(5); Rag(); var mat = Put(kit.mat, Floor(2.92f, 1.62f), 180f); Boots(mat); var at = House.transform; fill.color = new Color(1f, 0.80f, 0.52f); fill.intensity = 0.2f;
            var g = Cat(Ginger, at.TransformPoint(-0.24f, 0.012f, -0.18f), 172f, "Loaf", Mood.Asleep, 1f); var b = Cat(Bordo, at.TransformPoint(0.22f, 0.012f, -0.20f), 190f, "Loaf", Mood.Asleep, 1f);
            yield return Shot("4", 4.8f, t =>
            {
                DemoSound.Loop("Purr_Duo", null, t < 2.05f ? 1.1f : 0f); if (At(2.05f)) { AudioManager.Play(Sfx.Pop, null, 0.5f, 1.1f); Bordo.Face.drowse = 0f; Bordo.Face.mood = Mood.Alarmed; b.To("tall", 7f, 0.4f); b.Kick(3f); b.look = V(2.88f, 3.45f, 0.8f); } if (At(2.3f)) { AudioManager.Play(Sfx.Pop, null, 0.5f, 1.3f); Ginger.Face.drowse = 0f; Ginger.Face.mood = Mood.Alarmed; g.To("tall", 7f, 0.4f); g.Kick(3f); g.look = V(2.86f, 3.45f, 0.8f); }
                if (At(3.0f)) { AudioManager.Play(Sfx.StarTwinkle, null, 0.5f, 1.2f); Ginger.Face.mood = Bordo.Face.mood = Mood.Innocent; g.Tilt(9f); b.Tilt(-9f); } Ginger.Face.overact = Bordo.Face.overact = S(3f, 3.8f, t);
            }, t => Eye(L(V(2.98f, 4.60f + 0.02f * Mathf.Sin(t * 5f) * (1f - S(0f, 1.4f, t)), Mathf.Lerp(0.55f, 1.0f, S(0f, 1.6f, t))), V(2.86f, 3.62f, 1.28f), S(2.4f, 3.6f, t)), V(2.85f, Mathf.Lerp(3.50f, 3.36f, S(2.4f, 3.6f, t)), 2.70f), Mathf.Lerp(52f, 38f, S(2.4f, 3.6f, t))));

            // ---------------------------------------------------------------- 5. my roller
            p = Man(V(3.0f, 3.052f, 0.98f), 0f, "Idle", Mood.Grumpy); p.Cut("m_stand"); fill.intensity = 0.4f; Vector3 face = V(3.0f, 4.40f, 1.0f); CatsScore.Instance?.Scene(null, 0f);
            yield return Shot("5", 6f, t =>
            {
                p.look = t < 1.0f ? House.Spot(Thing.Roll) + V(-0.5f, 0.5f, 0f) : t < 2.0f ? House.Spot(Thing.Hat) + V(0f, 0.9f, 0f) : t < 3.4f ? House.Spot(Thing.Roller) + V(0.4f, 0.3f, 0f) : t < 4.3f ? V(3f, 5.2f, 4f) : V(2.9f, 3.05f, 1.62f); if (At(4.3f)) p.lookSpeed = 1.6f; Mischief.Instance?.Blush(t < 4.6f ? S(0.6f, 3.2f, t) : 1f - S(4.6f, 5.8f, t));
                if (At(0.35f)) Line("Мой рулон.", 0.95f, "Painter_Hm"); if (At(1.35f)) { Line("Моя шапка.", 0.95f, "Painter_Hm"); Gary.mood = Mood.Boiling; } if (At(2.3f)) { Line("МОЙ ВАЛИК!", 1.1f, "Painter_Grumble"); shake = 0.2f; p.To("@m_stand; S -6; C -6", 7f); }
                if (At(1.6f)) Snd("Steam_Ears", 0.8f); if (At(2.0f) || At(2.8f)) { MischiefFx.PlayAt("anger2_enter", face + V(-0.36f, 0.12f, 0f), scale: 0.7f); MischiefFx.PlayAt("anger2_enter", face + V(0.36f, 0.12f, 0f), mirror: true, scale: 0.7f); } if (At(3.4f)) { Snd("Painter_Inhale"); Gary.mood = Mood.Furious; p.To("@m_stand; S -7; C -6; N -2; HD -2; Belly -20", 2.2f, 0.9f); } if (At(4.3f)) { Gary.mood = Mood.Confused; p.To("m_stand", 1.6f, 1f); }
                if (At(5.0f)) Gary.mood = Mood.Weepy;
            }, t => { float k = S(3.4f, 4.3f, t); Eye(L(V(2.92f, 4.36f, 2.45f), V(2.96f, 4.34f, 2.30f), k), face + V(0f, -0.03f, 0f), Mathf.Lerp(36f, 34f, k)); });

            // ---------------------------------------------------------------- 6. the mat
            Vector3 paw = mat.TransformPoint(-0.17f, 0.03f, -0.10f); p = Man(V(3.02f, 3.052f, 0.60f), 0f, "Idle", Mood.Weepy); p.Cut("m_crouch"); p.reachSpeed = 1.6f; Music("story_quiet", 0.6f); fill.intensity = 0.25f; CatAway(Ginger); CatAway(Bordo); var memory = Put(kit.home, mat.position + Vector3.up * 0.02f, 180f, 0.01f);
            yield return Shot("6", 4.6f, t =>
            {
                if (At(0.4f)) p.reachR = paw + V(0.03f, 0.05f, -0.03f); if (At(1.3f)) Snd("Fur_Pat", 0.5f); if (At(1.7f)) p.reachR = V(3.5f, 3.3f, 1.05f);
                float k = S(1.75f, 2.1f, t), flat = t < 2.95f ? 1f + 0.12f * Mathf.Sin((t - 1.9f) * 16f) * Mathf.Exp(-(t - 1.9f) * 5f) * (t > 1.9f ? 1f : 0f) : t < 3.25f ? 0.5f : 0.06f; memory.localScale = new Vector3(0.56f, 0.56f * flat, 0.56f) * Mathf.Max(0.001f, k); memory.gameObject.SetActive(k > 0.01f && t < 3.6f);        // he sees what it was
                if (At(1.75f)) { AudioManager.Play(Sfx.Pop, null, 0.35f, 0.9f); MischiefFx.PlayAt("loot_home", mat.position + Vector3.up * 0.2f, scale: 0.6f); } if (At(2.95f)) { Snd("Box_Crush", 0.7f, 0.85f); shake = 0.14f; } if (At(3.25f)) { Snd("Box_Crush", 0.6f, 0.75f); shake = 0.12f; } if (At(4.0f)) Snd("Painter_Sigh", 0.7f);
            }, t => Eye(L(V(2.88f, 3.92f, 1.22f), V(2.93f, 3.78f, 1.06f), S(0f, 1.9f, t)), L(V(2.94f, 3.08f, 1.64f), V(2.94f, 3.17f, 1.70f), S(0f, 1.9f, t)), 58f));

            // ---------------------------------------------------------------- 7. the sixth place
            var six = Pic("p_sixth", PlanAt, Vector3.back, PlanSize, PlanSize, 0f, 1f, 7); p = Man(V(3.02f, 3.092f, 1.74f), 340f, "Idle", Mood.Weepy); p.Cut("m_sag"); b = Cat(Bordo, OnTrunk, 150f, "Idle", Mood.Calm); b.Cut("tall"); g = Cat(Ginger, Floor(2.27f, 2.22f), 60f, "Idle", Mood.Happy); g.Cut("sit"); b.look = P.body.Head.position; p.look = V(2.2f, 4.0f, 4.2f); Music("story_warm"); fill.intensity = 0.55f; Vector3 ragAt = rag.t.position;
            yield return Shot("7", 7f, t =>
            {
                g.look = t < 1.6f ? P.body.Head.position : PlanPoint(5); if (At(1.1f)) { b.look = PlanPoint(5); b.reachR = PlanPoint(5) + V(-0.12f, 0.12f, -0.08f); Turn(Bordo.transform, 40f, 9999f); } if (At(1.6f)) { Snd("Paper_Slide"); } if (At(2.1f)) { b.reachR = null; b.look = P.body.Head.position; Turn(Bordo.transform, 150f, 9999f); b.To("tall"); }
                float k = S(1.55f, 2.2f, t); rag.Peel(k * 0.7f); if (t > 1.9f) { float f = t - 1.9f; rag.t.position = ragAt + V(-0.15f * f, -2.6f * f * f, -0.35f * f); if (rag.t.position.y < 3.06f) rag.t.position = V(rag.t.position.x, 3.06f, rag.t.position.z); }
                if (At(2.5f)) { p.look = PlanPoint(5); Gary.mood = Mood.Confused; p.To("m_stand", 2f, 0.9f); } if (At(5.0f)) { Line("Это… я?", 1.8f, "Painter_Me"); Gary.mood = Mood.Melting; } if (At(4.6f)) { p.reachSpeed = 2f; p.reachR = P.transform.position + V(-0.02f, 1.05f, 0.20f); }
            }, t => { float k = S(2.5f, 5.2f, t); Eye(L(V(3.72f, 4.58f, 1.12f), V(3.46f, 4.40f, 3.10f), k) + Vector3.up * (0.22f * Mathf.Sin(k * Mathf.PI)), L(V(2.55f, 4.18f, 4.5f), PlanPoint(5) + V(0f, 0.08f, 0f), k), Mathf.Lerp(46f, 40f, k)); });

            // ---------------------------------------------------------------- 8. the hat
            CatAway(Ginger); House.Show(Thing.Hat, false); Vector3 roof = at.TransformPoint(0f, 0.57f, 0.02f), seat = V(2.06f, 3.092f, 1.92f); var hat = Put(kit.hat, roof, 0f, 3.35f); p = Man(seat, 128f, "Idle", Mood.Melting); p.Cut("m_sit"); Hide(V(1.4f, 3f, 1.9f), V(2.1f, 4f, 2.7f)); Vector3 perch = V(4.06f, 3.80f, 2.80f); if (Physics.Raycast(perch + Vector3.up * 0.8f, Vector3.down, out var arm, 1.4f, ~0, QueryTriggerInteraction.Ignore)) perch = arm.point; b = Cat(Bordo, perch, 262f, "Idle", Mood.Smug); b.Cut("push"); g = Cat(Ginger, Floor(3.02f, 1.72f) + V(0f, 0.04f, 0f), 260f, "Idle", Mood.Happy); g.Cut("tall"); bool landed = false; fill.intensity = 0.25f;
            yield return Shot("8", 9f, t =>
            {
                DemoSound.Loop("Purr_Duo", null, Mathf.Lerp(0.4f, 1.1f, t / 9f)); if (t < 4.2f) { b.look = P.body.Head.position; p.look = t < 0.9f ? V(3f, 3.4f, 1.2f) : Bordo.Mid + Vector3.up * 0.15f; } g.look = t < 4.2f ? hat.position : P.body.Head.position; if (At(1.7f) || At(2.6f)) { Snd("Paper_Slide"); b.To("push2", 5f); } if (At(2.1f) || At(3.0f)) b.To("push", 4f); if (t < 3.3f) b.reachR = hat.position + V(0.56f, 0.10f, -0.05f);
                float slide = 0.16f * S(1.7f, 2.0f, t) + 0.20f * S(2.6f, 2.95f, t) + 0.22f * S(3.3f, 3.6f, t); Vector3 crown = P.body.Head.position + Vector3.up * 0.16f, edge = roof + (V(-0.35f, 0f, -0.95f)).normalized * slide * 1.3f; float fall = Mathf.InverseLerp(3.55f, 4.2f, t);
                if (!landed) { Vector3 over = crown + Vector3.up * 0.75f; hat.position = fall < 0.6f ? L(edge, over, fall / 0.6f) + Vector3.up * (0.30f * 4f * (fall / 0.6f) * (1f - fall / 0.6f)) : L(over, crown, Mathf.Pow((fall - 0.6f) / 0.4f, 1.6f)); hat.localScale = Vector3.one * Mathf.Lerp(3.35f, 1.0f, S(0f, 0.6f, fall)); hat.rotation = Quaternion.Euler(18f * S(2.6f, 3.6f, t) * (1f - fall), 0f, -14f * S(3.3f, 3.6f, t) * (1f - fall) + 360f * S(0f, 1f, fall)); } if (At(3.3f)) { b.reachR = null; } if (At(3.6f)) AudioManager.Play(Sfx.SlideWhistle, null, 0.28f, 1.25f);
                if (At(4.2f)) { landed = true; Hide(hat); P.HatVisible(true); Snd("Hat_Land"); p.Kick(-2.2f); shake = 0.08f; Gary.mood = Mood.Happy; b.To("sit"); Bordo.Face.mood = Mood.Happy; } if (At(4.6f)) Snd("Painter_Melt");
                Vector3 lap = seat + Quaternion.Euler(0f, 128f, 0f) * V(0f, 0.24f, 0.56f); if (At(4.6f)) { g.To(""); Ginger.Clips.Play("Air", 0.08f); g.look = null; Snd("Ginger_Bell", 0.8f); AudioManager.Play(Sfx.Whoosh, null, 0.25f, 1.5f); } if (t > 4.7f && t < 5.0f) { float k = (t - 4.7f) / 0.3f; Ginger.transform.position = L(Floor(3.02f, 1.72f), lap, k) + Vector3.up * (0.45f * 4f * k * (1f - k)); } if (At(5.0f)) { Ginger.transform.SetPositionAndRotation(lap, Quaternion.Euler(0f, 215f, 0f)); Ginger.Clips.Play("Loaf", 0.05f); g.Squash(0.55f, true); g.Squash(1f); Ginger.Face.drowse = 1f; Ginger.Face.mood = Mood.Asleep; Snd("Cat_Flop"); p.Kick(-1.2f); Hum("cut_stay", lap + V(0.62f, 0.55f, 0.1f), 0.55f); }
                if (At(5.6f)) { p.reachSpeed = 2.4f; p.look = lap; } p.reachL = seat + Quaternion.Euler(0f, 128f, 0f) * (t < 5.6f ? V(-0.24f, 0.50f, 0.38f) : V(-0.20f + 0.06f * Mathf.Sin(t * 4f), 0.62f + 0.015f * Mathf.Sin(t * 8f), 0.38f));        // the far hand: the cat stays in the picture if (At(6.6f)) Gary.mood = Mood.Melting; if (At(6.9f)) Bordo.Face.drowse = 0.7f;
            }, t => Eye(L(V(3.30f, 4.10f, 0.86f), V(3.22f, 4.00f, 0.80f), S(0f, 9f, t)), L(V(3.02f, 3.78f, 2.55f), V(2.62f, 3.87f, 2.45f), S(3.3f, 4.1f, t)), 66f));

            // ---------------------------------------------------------------- 9. staying
            Unloft(); House.Show(Thing.Hat, true); CatAway(Ginger); CatAway(Bordo); HouseLamps.Focus = V(-8.6f, 1f, 2f); fill.color = new Color(1f, 0.90f, 0.80f); snapped = false; pen.gameObject.SetActive(true); nameA.Write(1f); nameB.Write(1f); var print = Pic("paw", OnNames(0.53f, LineB + 0.015f), Out_, 0.21f, 0.21f, -12f, 1f, 8); print.Alpha = 0f; p = Man(V(-9.32f, 0f, 2.17f), 270f, "Idle", Mood.Happy); p.Cut("m_stand"); p.Add("Fingers.L 0 75 0"); p.reachSpeed = 9f; fill.intensity = 0.4f; nib = OnNames(0.2f, LineB);
            yield return Shot("9", 6.2f, t =>
            {
                if (t < 0.9f) { p.look = nameB.t.position; p.reachL = OnNames(0.20f + 0.04f * Mathf.Sin(t * 22f), LineB) + V(0.19f, -0.04f, 0.12f); nameB.Alpha = 1f - S(0.25f, 0.85f, t); if (At(0.2f)) Snd("Rag_Scrub", 0.6f); } else if (t < 2.8f) Write(t, -2f, -1f, 1.1f, 2.6f, nameC, 0.66f); if (At(1.1f)) DemoSound.PlayTake("Pencil_Write", 3);
                if (At(2.8f)) { p.reachL = null; p.To("@m_stand; S -8; C -4; N 6; HD 6", 3f); p.look = nameC.t.position; Gary.mood = Mood.Triumph; } if (At(3.3f)) { print.Alpha = 1f; Snd("Paw_Wet"); shake = 0.04f; } if (t >= 3.3f) print.t.localScale = Vector3.one * 0.21f * Mathf.Lerp(1.6f, 1f, Out(3.3f, 3.45f, t)); if (At(3.6f)) { Cat(Ginger, V(-9.0f, 0.012f, 1.35f), 285f, "Idle", Mood.Happy).Cut("tall").look = nameC.t.position; Cat(Bordo, V(-8.92f, 0.012f, 1.92f), 275f, "Idle", Mood.Happy).Cut("sit").look = nameC.t.position; }
            }, t => { float k = S(3.0f, 6.0f, t); Eye(L(V(-8.15f, 1.52f, 1.25f), V(-6.35f, 1.28f, 1.35f), k), L(OnNames(0.36f, 0.665f), V(-9.7f, 1.10f, 2.10f), k), Mathf.Lerp(38f, 52f, k)); },
            t => { pen.gameObject.SetActive(t > 0.95f); Held(pen, p, t < 2.8f ? nib : (Vector3?)null); });
        }

        /// <summary>The pencil between his fist and the word he writes; with nothing to write it stands in the fist.</summary>
        static void Held(Transform pen, StoryPuppet p, Vector3? nib)
        {
            Vector3 fist = Vector3.Lerp(p.Bone("Hand.L").position, p.Bone("Fingers.L").position, 0.9f), axis = nib.HasValue ? (fist - nib.Value).normalized : (Vector3.up + p.root.forward * 0.4f).normalized; pen.position = nib.HasValue && (fist - nib.Value).magnitude < 0.45f ? nib.Value + axis * 0.17f : fist + axis * 0.05f; pen.rotation = Quaternion.FromToRotation(Vector3.up, axis);
        }

        // ------------------------------------------------------------------ after the title
        Texture2D crew; /// <summary>The picture taken at the end; null when the scene was skipped (then the last screen shows a ready one).</summary>
        public Texture2D CrewPhoto => crew;
        IEnumerator After()
        {
            // ---------------------------------------------------------------- approved
            Loft(4, false); PlanUp(5); Pic("p_sixth", PlanAt, Vector3.back, PlanSize, PlanSize, 0f, 1f, 7); ManAway(); Folded(); fill.intensity = 0.4f; var at = House.transform; var g = Cat(Ginger, at.TransformPoint(-0.30f, 0.012f, -0.86f), 170f, "Idle", Mood.Innocent); var b = Cat(Bordo, at.TransformPoint(0.12f, 0.012f, -0.90f), 188f, "Idle", Mood.Innocent); g.Cut("sit"); b.Cut("tall");
            var boss = Boss(V(3.68f, 3.052f, 1.75f), 205f, "Write", Mood.Suspicious); var face = R.finale.inspector.GetComponent<CharacterFace>(); g.look = b.look = V(3.6f, 4.5f, 1.7f); CatsScore.Instance?.Scene("inspector", 0.7f);
            yield return Shot("yes", 4.8f, t =>
            {
                boss.look = t < 1.1f ? House.Spot(Thing.Hat) + Vector3.up * 0.4f : t < 1.7f ? House.Spot(Thing.Roll) : V(3.0f, 4.4f, 0.1f); if (At(1.75f)) { boss.To("m_stamp", 3.5f, 0.7f); face.mood = Mood.Calm; } if (At(2.52f)) { boss.To("m_slam", 9f, 0.5f); AudioManager.Play(Sfx.StickSwish, null, 0.5f, 0.85f); }
                if (At(2.7f)) { hud.Stamp(true); Snd("Stamp"); shake = 0.7f; CatsScore.Instance?.Scene(null, 0f); CatsScore.Instance?.Cue("st_win", 9); g.To("cheer", 5f); b.To("tall", 5f); Ginger.Face.mood = Bordo.Face.mood = Mood.Happy; face.mood = Mood.Happy; } if (At(4.0f)) hud.StampOff();
            }, t => Eye(L(V(2.75f, 4.42f, 0.02f), V(2.78f, 4.40f, 0.14f), S(0f, 4.8f, t)), V(3.10f, 4.02f, 2.6f), 54f));

            // ---------------------------------------------------------------- cats included
            R.finale.inspector.gameObject.SetActive(false); Vector3 seat = V(2.84f, 3.052f, 1.62f); var p = Man(seat, 180f, "Idle", Mood.Suspicious); p.Cut("@m_sit; S 2; C 0; N -8; HD -10"); g = Cat(Ginger, Floor(3.42f, 1.42f), 196f, "Idle", Mood.Smug); b = Cat(Bordo, Floor(2.26f, 1.40f), 164f, "Idle", Mood.Smug); g.Cut("sit"); b.Cut("tall"); Vector3 sheet = seat + V(0f, 0.37f, -0.74f), look = V(2.88f, 3.85f, -0.6f); fill.intensity = 0.35f; Music("story_warm", 0.7f);
            var deal8 = Pic(Lang("contract8"), sheet, (V(2.84f, 4.0f, -0.4f) - sheet).normalized, 0.50f, 0.695f, 2f, 0.95f, 9); p.reachSpeed = 9f; Vector3 hr = deal8.t.right * 0.25f, address = deal8.t.TransformPoint(-0.18f, 0.08f, -0.02f);
            yield return Shot("eight", 6.4f, t =>
            {
                p.reachL = sheet + hr * (P.transform.right.x > 0f == hr.x > 0f ? -1f : 1f) * 1.12f + V(0f, -0.20f, 0.04f); p.reachR = sheet - hr * (P.transform.right.x > 0f == hr.x > 0f ? -1f : 1f) * 1.12f + V(0f, -0.20f, 0.04f); p.look = deal8.t.TransformPoint(0.1f * Mathf.Sin(t * 5f), t < 1.4f ? 0.55f - 0.3f * t : 0.15f, 0f); if (At(0.4f)) Snd("Painter_Grumble", 0.7f); g.look = t < 3.6f ? deal8.t.TransformPoint(0f, -0.38f, 0f) : look;
                if (At(0.9f)) { b.look = address; b.reachR = address; b.reachSpeed = 3f; } if (At(1.6f)) { Line("Коты… прилагаются.", 2.4f, "Painter_Hm", top: true); Gary.mood = Mood.Confused; } if (At(3.7f)) { p.look = look; Gary.mood = Mood.Alarmed; b.look = look; } if (At(4.9f)) { Gary.mood = Mood.Happy; Ginger.Face.mood = Bordo.Face.mood = Mood.Happy; }
                for (int i = 0; i < 4; i++) if (At(3.9f + i * 0.22f)) { DemoSound.PlayTake("Claw_Click", i); shake = 0.04f; (i % 2 == 0 ? g : b).Kick(1.6f); }
                if (At(5.4f)) { hud.Flash(); AudioManager.Play(Sfx.UnlockLatch); DemoSound.Play("Camera_Flash"); }
            }, t => Eye(V(2.90f, 3.66f, -0.72f), V(2.88f, 3.62f, 1.6f), 45f), t => { if (At(5.4f)) Crew(); });
        }

        /// <summary>He has his hat back, so the house has a new roof: contract No. 7, folded in two.</summary>
        void Folded() { House.Show(Thing.Hat, false); Vector3 mid = House.transform.TransformPoint(0f, 0.80f, -0.32f), o = new Vector3(0f, 0.64f, -0.42f).normalized, up = new Vector3(0f, 0.42f, 0.64f); var paper = Paint(new Color(0.96f, 0.93f, 0.84f)); for (int s = -1; s <= 1; s += 2) { var b = Shape(PrimitiveType.Cube, null, House.transform.TransformPoint(0f, 0.80f, s * 0.32f + 0.01f), new Vector3(1.36f, 0.012f, 0.80f), paper); b.rotation = Quaternion.Euler(s * 33f, 0f, 0f); } Pic(Lang("contract7"), mid + o * 0.02f, o, 0.54f, 0.75f, 0f, 0.92f, 3, up); }

        /// <summary>The picture for the last screen: the whole crew.</summary>
        void Crew()
        {
            const int W = 1280, H = 800; var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32); var act = RenderTexture.active; cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; if (crew == null) crew = new Texture2D(W, H, TextureFormat.RGB24, false); crew.ReadPixels(new Rect(0, 0, W, H), 0, 0); crew.Apply(); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
        }

        // ------------------------------------------------------------------ the last screen
        /// <summary>Photo, score, three buttons. The round waits in the story phase.</summary>
        public bool Ending { get; private set; } EventSystem events;
        void LastScreen()
        {
            Ending = true; var h = CatsHouse.Instance; int pranks = 0; foreach (var i in R.Pranks.items) if (i.Done) pranks++; var t0 = R.tally[0]; var t1 = R.tally[1];
            string score = Loc.F("Украли сами: {0} из 5", h.StarCount) + "\n" + Loc.F("Пакостей за последнюю смену: {0}", t0.gags + t1.gags); hud.Ending(crew != null ? crew : Tex(Lang("crew")), score, Again, Scenes, Leave); CatsScore.Instance?.Scene("story_warm", 0.8f);
            events = EventSystem.current; if (events == null) { events = new GameObject("StoryEvents").AddComponent<EventSystem>(); events.transform.SetParent(transform, false); var m = events.gameObject.AddComponent<InputSystemUIInputModule>(); m.AssignDefaultActions(); m.deselectOnBackgroundClick = false; } events.enabled = true; events.SetSelectedGameObject(hud.First); last = hud.First; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Menu.MenuLine.MouseLeads = null;
        }
        GameObject last;
        void FixedUpdate()
        {   // the focus never gets lost: a click beside the buttons must not leave a gamepad without them
            if (!Ending || events == null) return; if (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.activeInHierarchy) events.SetSelectedGameObject(last != null ? last : hud.First); else last = events.currentSelectedGameObject; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        /// <summary>Space is the confirm key everywhere, but the UI module only knows Enter.</summary>
        void Space() { var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && k.spaceKey.wasPressedThisFrame && events != null && events.currentSelectedGameObject != null) ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler); }
        void Off() { Ending = false; if (events != null) events.SetSelectedGameObject(null); hud.EndingOff(); }
        /// <summary>From the first shift, with an empty attic. The intro has been seen, the notes come again.</summary>
        void Again() { Off(); CatsHouse.StartOver(); Mark(IntroBit); R.Begin(); }
        void Scenes() { Off(); Tell("intro note1 evening1 note2 evening2 note3 evening3 note4 evening4 note5 evening5 finale after", LastScreen); }
        void Leave() { Off(); R.ToJoin(); Menu.CatsMenuFlow.ToMenu(); }
    }
}
