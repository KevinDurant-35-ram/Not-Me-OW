using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The sixth place, part one. He crushed the cardboard home of two cats and did not even notice. Nine shots, 47 seconds, nothing in them has to be read.</summary>
    public partial class Story
    {
        const float WallX = -9.955f; static readonly Vector3 HomeAt = new Vector3(-9.10f, 0.012f, 1.25f), Out_ = Vector3.right;
        /// <summary>The wall where the painters of this flat have signed: its middle, and a point of the picture (0..1 from the left, 0..1 from the top) in the world.</summary>
        static readonly Vector3 Names = new Vector3(WallX, 1.78f, 2.35f); const float NamesW = 2.4f, NamesH = 1.94f;
        static Vector3 OnNames(float u, float v) => Names + new Vector3(0.02f, (0.5f - v) * NamesH, (u - 0.5f) * NamesW);
        Transform home; Sticker names, deal;

        void Corner(bool wall = true)
        {   // the corner of the living room where all this happens: loose things of the renovation are out of the picture
            Hide(V(-10.1f, -0.1f, 0.35f), V(-7.75f, 2.9f, 4.7f)); HouseLamps.Focus = V(-8.6f, 1f, 2f); if (wall) names = Pic(Lang("wall"), Names, Out_, NamesW, NamesH, 0f, 0.80f, 1);
        }
        void Deal(float grow = 1f) { deal = Pic(Lang("contract7"), OnNames(0.80f, 0.79f), Out_, 0.85f, 1.18f, -2f, 0.90f, 4); deal.t.localScale = new Vector3(0.85f, 1.18f, 1f) * grow; }
        void Asleep(StoryPuppet g, StoryPuppet b) { Ginger.Face.drowse = Bordo.Face.drowse = 1f; Ginger.Face.mood = Bordo.Face.mood = Mood.Asleep; }
        Vector3 InHome(float side, float forward) => HomeAt + new Vector3(forward, 0.012f, -side);

        IEnumerator Intro()
        {
            Corner(); home = Put(kit.home, HomeAt, 90f); Put(kit.bowl, HomeAt + V(0.72f, 0f, -0.62f), 20f, 1.15f); Transform mat = null, bucket = null;
            // ---------------------------------------------------------------- 1. a home of their own
            var g = Cat(Ginger, InHome(-0.185f, 0.10f), 96f, "Loaf"); var b = Cat(Bordo, InHome(0.185f, 0.12f), 84f, "Loaf"); Asleep(g, b); g.Add("HD 10 -12 0"); b.Add("HD 10 12 0"); Music("story_quiet", 0.9f); fill.intensity = 0.18f;
            void Purr(float v) { DemoSound.Loop("Purr_Duo", null, v); DemoSound.Loop("Cut_Morning", null, 0.8f); }
            yield return Shot("1", 5f, t => { Purr(1f); if (At(1.2f) || At(3.1f)) Hum("cat_sleep", (t < 2f ? Ginger : Bordo).Mid + V(0.16f, 0.14f, 0f), 0.7f); }, t => { float k = S(0.4f, 5f, t); Eye(L(HomeAt + V(1.15f, 0.26f, 0.05f), HomeAt + V(2.75f, 0.62f, 0.55f), k), HomeAt + V(0.2f, Mathf.Lerp(0.19f, 0.42f, k), 0f), Mathf.Lerp(30f, 36f, k)); });

            // ---------------------------------------------------------------- 2. the shadow
            Sticker light = Pic("doorlight", V(WallX, 1.35f, 2.55f), Out_, 2.5f, 2.8f, 0f, 1f, 6), shadow = Pic("shadow_gary", V(WallX, 1.25f, 2.6f), Out_, 1f, 1f, 0f, 1f, 8); light.Alpha = shadow.Alpha = 0f;
            yield return Shot("2", 4f, t =>
            {
                if (t < 0.25f) Purr(1f); if (At(0.25f)) { Snd("Door_Burst"); CatsScore.Instance?.Scene(null, 0f); shake = 0.5f; } if (At(0.55f)) g.Add("HD 6 -8 0; Ear.L -34 0 0; Ear.R 6 0 0", 9f); if (At(0.85f)) g.Add("HD 0 -4 0; E -38; N -8", 9f); if (At(1.15f)) b.Add("HD 6 8 0; Ear.L -34 0 0", 9f); if (At(1.4f)) { b.Add("HD 2 6 0; E -34; N -6", 9f); b.peek = 1f; }
                if (At(1.5f)) Line("Два дня, и готово!", 2.2f, "Painter_Grumble", top: true); if (At(1.2f) || At(1.9f) || At(2.6f) || At(3.3f)) { Snd("Cut_Boots"); shake = 0.12f; }
                light.Alpha = 0.55f * S(0.25f, 0.4f, t); float k = S(0.6f, 3.6f, t), h = Mathf.Lerp(1.1f, 2.75f, k); shadow.Alpha = 0.78f * S(0.6f, 1.0f, t); shadow.t.localScale = new Vector3(h, h, 1f); shadow.t.position = V(WallX + 0.03f, h * 0.5f + 0.02f * Mathf.Abs(Mathf.Sin(t * 4.5f)), Mathf.Lerp(3.5f, 2.75f, k));
            }, t => Eye(V(-6.55f, 0.42f, 0.95f), V(-9.9f, 1.12f, 2.05f), 47f));
            light.Alpha = shadow.Alpha = 0f; b.peek = 0f; g.Add(""); b.Add(""); Asleep(g, b);

            // ---------------------------------------------------------------- 3. next guy, run
            var at = V(-8.95f, 0f, 3.62f); var p = Man(at, 250f); Vector3 slap = OnNames(0.80f, 0.60f); Music("story_funny"); fill.intensity = 0.35f; p.Cut("m_stand"); P.body.Hold(Tool.None);
            yield return Shot("3", 5.6f, t =>
            {
                if (t < 1.7f) { float k = t / 1.7f; p.look = OnNames(0.15f + 0.7f * Mathf.PingPong(k * 3f, 1f), 0.10f + 0.40f * k); } else if (t < 2.4f) p.look = OnNames(0.8f, 0.66f);
                if (At(3.7f)) AudioManager.Play(Sfx.Whoosh, null, 0.22f, 1.2f); if (At(2.42f)) AudioManager.Play(Sfx.StickSwish, null, 0.4f, 0.9f); if (At(1.95f)) { Line("Пф-ф!", 1f, "Painter_Pff"); p.Kick(-1.2f); Gary.mood = Mood.Smug; } if (At(2.25f)) { p.To("m_stand", 6f); p.reachSpeed = 5f; p.reachR = slap + V(0.5f, 0.25f, 0.2f); } if (At(2.5f)) p.reachR = slap;
                if (At(2.6f)) { Deal(); Snd("Paper_Slap"); shake = 0.25f; MischiefFx.PlayAt("wreck_small", slap + Out_ * 0.1f); } if (At(3.3f)) { p.reachR = null; p.look = null; p.To("@m_stand; S -8; C -4; N 6", 4f); Gary.mood = Mood.Triumph; }
            }, t => { float k = S(3.7f, 4.35f, t); Eye(L(V(-6.0f, 1.52f, 2.15f), OnNames(0.77f, 1.01f) + Out_ * 0.95f, k), L(V(-9.9f, 1.48f, 2.55f), OnNames(0.77f, 1.01f), k), Mathf.Lerp(46f, 40f, k)); });

            // ---------------------------------------------------------------- 4. like dough
            int mark4 = hidden.Count; Hide(V(-10.1f, -0.1f, -0.35f), V(-8.9f, 1.6f, 0.6f)); p = Man(V(-9.20f, 0f, 0.24f), 0f, "Idle", Mood.Happy); p.Cut("m_hold"); p.reachSpeed = 7f; Vector3 up = HomeAt + V(0.0f, 0.66f, 0.27f), landG = V(-8.38f, 0.012f, 1.78f), landB = V(-8.34f, 0.012f, 1.08f); float outG = 2.3f, outB = 3.0f; g.ground = b.ground = true;
            yield return Shot("4", 5.8f, t =>
            {
                p.look = P.transform.position + V(0.9f + Mathf.Sin(t * 1.1f), 2.2f + 0.2f * Mathf.Sin(t * 3f), 3f); p.reachL = home.TransformPoint(0.54f, 0.22f, -0.565f); p.reachR = home.TransformPoint(0.54f, 0.22f, 0.565f); if (At(0.2f)) Snd("Painter_Hum", 0.9f);
                float raise = S(0.35f, 1.35f, t), jolt = Jolt(t - 1.7f) + Jolt(t - 2.4f), tip = 62f * S(1.35f, 1.7f, t) * (1f - S(3.4f, 3.9f, t)); home.position = L(HomeAt, up, raise) + Vector3.up * (0.10f * jolt); home.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(tip, 0f, 9f * jolt);
                if (At(0.35f)) Snd("Box_Shake", 0.5f); if (At(outG) || At(outB)) AudioManager.Play(Sfx.SlideWhistle, null, 0.16f, t < outB ? 1.5f : 1.35f); if (At(1.7f) || At(2.4f)) Snd("Box_Shake"); Pour(Ginger, g, t, outG, -0.185f, landG, 128f); Pour(Bordo, b, t, outB, 0.185f, landB, 62f); if (At(outG + 0.34f) || At(outB + 0.34f)) { Snd("Cat_Plop"); shake = 0.1f; }
                if (At(4.2f)) { Gary.mood = Mood.Triumph; }
            }, t => Eye(L(V(-5.75f, 0.95f, 1.45f), V(-5.95f, 0.85f, 1.30f), S(0f, 5.8f, t)), V(-9.1f, 0.86f, 1.08f), 40f), t => { });

            // ---------------------------------------------------------------- 5. a drop cloth
            Unhide(mark4); home.SetPositionAndRotation(HomeAt, Quaternion.Euler(0f, 90f, 0f)); CatAway(Ginger); CatAway(Bordo); p = Man(HomeAt + Vector3.up * 1.5f, 90f, "Idle", Mood.Calm); p.Cut("m_stand"); float squeeze = 1f, flat = 1f, fv = 0f; int hits = 0; float[] beat = { 0.5f, 1.15f, 1.8f };
            yield return Shot("5", 4.6f, t =>
            {
                for (int i = 0; i < 3; i++) { if (At(beat[i])) { p.Kick(-2.5f); hits = i + 1; Snd("Box_Crush", 1f, 1f - 0.06f * i); shake = 0.4f - 0.08f * i; squeeze = i == 0 ? 0.58f : i == 1 ? 0.27f : 0.07f; MischiefFx.PlayAt("ladder_stop", HomeAt + V(0.35f, 0.05f, 0.25f)); } if (At(beat[i] - 0.10f)) AudioManager.Play(Sfx.StickSwish, null, 0.3f, Random.Range(0.6f, 0.72f)); }
                fv += ((squeeze - flat) * 420f - fv * 20f) * Mathf.Min(0.033f, Time.deltaTime); flat = Mathf.Max(0.05f, flat + fv * Mathf.Min(0.033f, Time.deltaTime)); float wide = 1f + 0.10f * (1f - flat); home.localScale = new Vector3(wide, flat, wide); home.rotation = Quaternion.Euler(0f, 90f + 5f * hits * (hits % 2 == 0 ? -1f : 1f), 0f);
                float[] top = { 0.50f, 0.24f, 0.03f }; float y = t < beat[0] ? Mathf.Lerp(1.7f, 0.86f, Mathf.Pow(t / beat[0], 2f)) : 0.03f; for (int i = 0; i < 2; i++) if (t >= beat[i] && t < beat[i + 1]) { float k = (t - beat[i]) / (beat[i + 1] - beat[i]); y = Mathf.Lerp(Mathf.Min(top[i], 0.86f * flat + 0.02f), top[i], k) + 0.30f * 4f * k * (1f - k); } P.transform.position = V(HomeAt.x, HomeAt.y + y, HomeAt.z + 0.285f * S(0.15f, beat[2], t));      // hop, hop, hop: only the boots are in the picture
                if (At(1.95f)) { Hide(home); mat = Put(kit.mat, HomeAt, 90f); Boots(mat); } if (mat != null && bucket == null && t >= 2.42f) { bucket = Put(kit.bucket, Vector3.zero); }
                if (bucket != null) { float k = Mathf.Clamp01((t - 2.42f) / 0.28f); bucket.position = mat.TransformPoint(0.235f, 0.02f, 0.03f) + V(0.62f * (1f - k), 0.95f * (1f - k * k), -0.10f * (1f - k)); if (At(2.7f)) { Snd("Bucket_Set"); shake = 0.3f; Hum("roller_spatter", bucket.position + V(0.15f, 0.25f, 0f)); } }
                if (At(3.1f)) Line("О! Подстилка.", 1.4f, "Painter_Oh"); if (At(3.5f)) Snd("Paint_Drip");
            }, t => Eye(V(-6.95f, 0.15f, 1.42f), V(-9.2f, 0.28f, 1.22f), 23f));

            // ---------------------------------------------------------------- 6. silence
            CatsScore.Instance?.Scene(null, 0f); ManAway(); g = Cat(Ginger, V(-9.38f, 0.052f, 1.42f), 90f, "Idle", Mood.Alarmed); b = Cat(Bordo, V(-9.52f, 0.012f, 2.02f), 90f, "Idle", Mood.Alarmed); g.Cut("slump"); b.Cut("slump"); fill.intensity = 0.5f; Vector3 wreck = HomeAt + V(0.05f, 0f, 0f), sky = V(-7.4f, 2.2f, 1.25f);
            yield return Shot("6", 4.4f, t =>
            {
                if (At(0f)) { g.look = b.look = wreck; } if (At(0.6f) || At(2.6f)) Snd("Paint_Drip"); if (At(1.5f)) { g.To("tall", 2.5f, 0.7f); g.look = sky; Ginger.Face.mood = Mood.Confused; } if (At(1.75f)) { b.To("tall", 2f, 0.8f); b.look = sky; }
                if (At(2.75f)) { g.look = Bordo.Mid + Vector3.up * 0.12f; Ginger.Face.mood = Mood.Offended; } if (At(2.95f)) { b.look = Ginger.Mid + Vector3.up * 0.12f; Bordo.Face.mood = Mood.Offended; } if (At(3.5f)) { Ginger.Face.mood = Bordo.Face.mood = Mood.Angry; g.look = b.look = V(-7.2f, 0.5f, 1.25f); }
            }, t => Eye(L(V(-6.7f, 0.66f, 1.55f), V(-7.35f, 0.56f, 1.60f), S(0f, 4.4f, t)), V(-9.5f, 0.25f, 1.58f), 32f));

            // ---------------------------------------------------------------- 7. the plan
            Loft(-1, false); PlanUp(0, 0f); g = Cat(Ginger, Floor(2.62f, 3.55f), 340f, "Idle", Mood.Happy); b = Cat(Bordo, OnTrunk, 12f, "Idle", Mood.Calm); g.Cut("tall"); b.Cut("draw"); Music("story_funny", 0.75f); fill.intensity = 0.4f; float next = 0.5f; int stroke = 0; float[] ideaSize = { 0.85f, 0.85f, 0.75f, 0.62f, 0.55f }; var ideas = new Transform[5]; for (int i = 0; i < 5; i++) { ideas[i] = Put(CatsHouse.Instance.Kit.things[i], PlanPoint(i) + V(0f, i == 0 ? 0f : -0.13f, -0.22f), i == 4 ? 210f : 200f); CatsHouse.Undress(ideas[i].gameObject, (Thing)i); if (i == 3) ideas[i].position += V(-0.10f, 0.20f, 0f); if (i == 2) { ideas[i].rotation = Quaternion.Euler(-90f, 25f, 0f); ideas[i].position += V(0f, 0.12f, 0f); } }        // his things, as they have them in mind: each turns into chalk
            yield return Shot("7", 7f, t =>
            {
                for (int i = 0; i < 5; i++) { float a = 0.5f + i * 1.15f; plan[i].Alpha = S(a + 0.25f, a + 0.85f, t) * 0.95f; float show = S(a - 0.10f, a + 0.08f, t) * (1f - S(a + 0.62f, a + 0.85f, t)); ideas[i].localScale = Vector3.one * (Mathf.Max(0.001f, show) * ideaSize[i]); ideas[i].gameObject.SetActive(show > 0.01f); if (At(a + 0.8f)) { AudioManager.Play(Sfx.Pop, null, 0.35f, Random.Range(0.92f, 1.12f)); g.Kick(2.4f); if (i % 2 == 0) { Ginger.Clips.Play(Ginger.Own("Victory"), 0.1f, 1.2f, true); g.To("cheer", 5f); } else g.To("tall", 5f); } }
                if (t >= next && t < 6.0f) { next += 0.38f; stroke++; Snd("Chalk_Line", 0.85f); b.To(stroke % 2 == 0 ? "draw" : "draw2", 6f); } int part = Mathf.Clamp((int)((t - 0.5f) / 1.15f), 0, 4); b.look = PlanPoint(part); b.reachR = L(PlanPoint(part), OnTrunk + V(0.1f, 0.62f, 0.12f), 0.3f) + V(0.05f * Mathf.Sin(t * 13f), 0.05f * Mathf.Cos(t * 9f), 0f); g.look = PlanPoint(part);
                if (At(6.2f)) { b.reachR = null; b.To("tall"); b.look = null; }
            }, t => Eye(L(V(3.25f, 4.08f, 1.70f), V(2.90f, 4.18f, 2.25f), S(0f, 7f, t)), V(2.34f, 4.10f, 4.5f), 48f));

            // ---------------------------------------------------------------- 8. four clicks
            CatsScore.Instance?.Scene(null, 0f); g = Cat(Ginger, Floor(3.0f, 2.2f), 180f, "Idle", Mood.Angry); CatAway(Bordo); foreach (var s in plan) s.Alpha = 0f; g.Cut("claw"); var paw = g.Bone("PawF.R"); var claws = new Transform[4]; var horn = Paint(new Color(1.25f, 1.22f, 1.12f)); for (int i = 0; i < 4; i++) { claws[i] = Keep(new GameObject("Story_Claw")).transform; claws[i].gameObject.AddComponent<MeshFilter>().sharedMesh = Claw(); claws[i].gameObject.AddComponent<MeshRenderer>().sharedMaterial = horn; claws[i].localScale = Vector3.zero; }
            var clawLen = new float[4]; fill.intensity = 0.3f; Vector3 hold = Floor(3.0f, 2.2f) + V(0.02f, 0.30f, -0.34f); g.reachSpeed = 20f; g.reachR = hold;
            yield return Shot("8", 4f, t =>
            {
                for (int i = 0; i < 4; i++) { float a = 0.75f + i * 0.55f; if (At(a)) { DemoSound.PlayTake("Claw_Click", i); MischiefFx.PlayAt("wreck_small", claws[i].position, scale: 0.25f); shake = 0.05f; } clawLen[i] = Out(a, a + 0.09f, t); }
            }, t => Eye(L(hold + V(0.05f, 0.05f, -0.52f), hold + V(0.03f, 0.03f, -0.44f), S(0f, 4f, t)), hold + V(0f, 0.015f, 0f), 27f),
            t => { for (int i = 0; i < 4; i++) { float x = i - 1.5f; claws[i].position = paw.position + cam.transform.right * (x * 0.021f) + cam.transform.up * (0.034f - 0.006f * x * x) - cam.transform.forward * 0.028f; claws[i].rotation = Quaternion.LookRotation(-cam.transform.forward, cam.transform.up) * Quaternion.Euler(-52f, x * -9f, 0f); claws[i].localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, clawLen[i])) * 0.05f; } });

            // ---------------------------------------------------------------- 9. Not Me-Ow
            Unloft(); CatAway(Ginger); if (mat != null) Hide(mat); if (bucket != null) Hide(bucket); p = Man(V(-8.92f, 0f, 2.35f), 90f, "Idle", Mood.Triumph, Tool.Roller); p.Cut("m_proud"); var sheet = Sheet(V(WallX + 0.05f, 0.35f, 2.35f), Out_, 2.5f, 2.55f); fill.intensity = 0.3f; Hide(V(-7.9f, 0f, 0.3f), V(-5.9f, 2f, 4.6f));
            Sticker s1 = Pic("friend", V(WallX + 0.08f, 0f, 1.62f), Out_, 1.9f, 1.9f, 0f, 1f, 12), s2 = Pic("friend", V(WallX + 0.08f, 0f, 3.08f), Out_, 1.9f, 1.9f, 0f, 0.35f, 12), e1 = Pic("eyes", V(WallX + 0.09f, 0f, 1.55f), Out_, 0.62f, 0.31f, 0f, 1f, 14), e2 = Pic("eyes", V(WallX + 0.09f, 0f, 3.15f), Out_, 0.62f, 0.31f, 0f, 1f, 14); s1.Alpha = s2.Alpha = e1.Alpha = e2.Alpha = 0f; var ghost = Ghost(); ghost.gameObject.SetActive(false); var eyes = ghost.GetChild(0); float squashG = 0f;
            yield return Shot("9", 6.6f, t =>
            {
                if (At(0.15f)) Snd("Painter_Hum"); p.look = t < 0.9f ? V(-9.9f, 2f, 3.4f) : V(-5f, 1.7f, 2.35f); float rise = S(1.1f, 2.4f, t); s1.Alpha = s2.Alpha = 0.92f * S(1.0f, 1.5f, t) * (1f - S(2.9f, 3.1f, t)); e1.Alpha = S(1.9f, 2.0f, t) * (1f - S(2.9f, 3.1f, t)); e2.Alpha = S(2.15f, 2.25f, t) * (1f - S(2.9f, 3.1f, t)); s1.t.position = V(WallX + 0.08f, Mathf.Lerp(-0.2f, 1.62f, rise), 1.55f); s2.t.position = V(WallX + 0.08f, Mathf.Lerp(-0.4f, 1.55f, S(1.35f, 2.6f, t)), 3.15f); s2.t.localScale = new Vector3(-1.9f, 1.9f, 1f); e1.t.position = s1.t.position + V(0.02f, 0.33f, 0f); e2.t.position = s2.t.position + V(0.02f, 0.33f, 0f);
                if (At(1.9f)) Gary.mood = Mood.Suspicious; if (At(2.5f)) { Gary.mood = Mood.Alarmed; p.To("m_stand", 8f); } if (At(2.7f)) { Snd("Rip_Big"); shake = 0.35f; for (int i = 0; i < 3; i++) MischiefFx.PlayAt("wreck_strip", V(WallX + 0.3f, 2.7f, 1.7f + 0.65f * i)); }
                float k = S(2.7f, 3.45f, t); sheet.Peel(k * 0.55f); if (At(3.4f)) { sheet.t.gameObject.SetActive(false); ghost.gameObject.SetActive(true); squashG = 1f; Snd("Paper_Slap"); shake = 0.3f; MischiefFx.PlayAt("cut_sheet", P.HeadPoint); P.body.Hold(Tool.None); P.HatVisible(false); p.Cut("m_ghost"); p.Kick(-2f); }
                squashG = Mathf.MoveTowards(squashG, 0f, Time.deltaTime * 1.4f); ghost.localScale = Vector3.one * 1f + new Vector3(0.10f, -0.16f, 0.10f) * (squashG * Mathf.Cos((1f - squashG) * 18f)); bool shut = t < 3.95f || t > 4.62f && t < 4.74f || t > 5.7f && t < 5.82f; eyes.localScale = new Vector3(1f, shut ? 0.06f : 1f, 1f);
                if (At(4.2f)) { hud.Title(); Snd("Title_Hit"); shake = 0.55f; CatsScore.Instance?.Cue("st_win", 9); }
            }, t => Eye(L(V(-5.45f, 1.35f, 2.35f), V(-5.8f, 1.33f, 2.35f), S(0f, 4f, t)), V(-9.4f, 1.22f, 2.35f), 41f), t => { ghost.position = P.transform.position; ghost.rotation = Quaternion.Euler(0f, 90f + 2f * Mathf.Sin(t * 5f), 0f); });
        }

        /// <summary>His soles on the flattened home: the same prints are found again at the end.</summary>
        void Boots(Transform mat) { for (int i = 0; i < 2; i++) { var b = Pic("boot", mat.TransformPoint(i == 0 ? -0.46f : -0.10f, 0.024f, i == 0 ? 0.04f : 0.09f), Vector3.up, 0.17f, 0.36f, 0f, 1f, 1, mat.TransformDirection(new Vector3(i == 0 ? 0.25f : -0.1f, 0f, 1f)).normalized); b.t.SetParent(mat, true); } }

        static float Jolt(float t) => t < 0f || t > 0.45f ? 0f : Mathf.Sin(t * 28f) * Mathf.Exp(-t * 7f);

        /// <summary>A sleeping cat runs out of the box like dough, lands as a pancake and sleeps on.</summary>
        void Pour(PlayerCat c, StoryPuppet p, float t, float when, float side, Vector3 land, float yaw)
        {
            const float Fall = 0.34f; if (t < when) { c.transform.position = home.TransformPoint(side, 0.02f, 0.10f + 0.30f * S(when - 0.5f, when, t)); c.transform.rotation = home.rotation; return; }
            Vector3 mouth = home.TransformPoint(side * 0.8f, 0.03f, 0.55f); float k = (t - when) / Fall;
            if (k < 1f) { if (At(when)) { from_[c.slot] = c.transform.position; p.Squash(1.55f); } c.transform.position = L(from_[c.slot], land, k) + Vector3.up * (0.16f * Mathf.Sin(k * Mathf.PI)); c.transform.rotation = Quaternion.Slerp(home.rotation, Quaternion.Euler(0f, yaw, 0f), S(0.2f, 1f, k)); }
            else { if (At(when + Fall)) { p.Squash(0.45f, true); p.Squash(1f); c.Clips.Play("Loaf", 0.05f); } c.transform.SetPositionAndRotation(land, Quaternion.Euler(0f, yaw, 0f)); }
        }
        readonly Vector3[] from_ = new Vector3[2];

        static Mesh claw;
        /// <summary>A bent cone, one unit long along z.</summary>
        static Mesh Claw()
        {
            if (claw != null) return claw; const int Rings = 7, Sides = 8; var v = new System.Collections.Generic.List<Vector3>(); var q = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= Rings; i++) { float k = i / (float)Rings, r = 0.17f * Mathf.Pow(1f - k, 0.7f) + 0.004f; var c = new Vector3(0f, -0.32f * k * k, k); for (int j = 0; j < Sides; j++) { float a = j * Mathf.PI * 2f / Sides; v.Add(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 1.25f, 0f)); if (i == Rings) continue; int p = i * Sides + j, n = i * Sides + (j + 1) % Sides; q.AddRange(new[] { p, n, p + Sides, n, n + Sides, p + Sides }); } }
            claw = new Mesh { name = "StoryClaw", hideFlags = HideFlags.DontSave }; claw.SetVertices(v); claw.SetTriangles(q, 0); claw.RecalculateNormals(); claw.RecalculateBounds(); return claw;
        }

        /// <summary>The first sheet over his head like a sheet over a ghost, two round eyes looking out of it. Child 0 = the eyes.</summary>
        Transform Ghost()
        {
            var g = Empty("Ghost", P.transform.position); var eyes = new GameObject("Eyes").transform; eyes.SetParent(g, false); eyes.localPosition = new Vector3(0f, 1.50f, 0f); var white = Paint(new Color(0.98f, 0.97f, 0.93f)); var ink = Paint(new Color(0.10f, 0.08f, 0.09f)); for (int s = -1; s <= 1; s += 2) { Shape(PrimitiveType.Sphere, eyes, new Vector3(s * 0.095f, 0f, 0.447f), new Vector3(0.175f, 0.205f, 0.07f), ink); Shape(PrimitiveType.Sphere, eyes, new Vector3(s * 0.095f, 0f, 0.459f), new Vector3(0.150f, 0.180f, 0.07f), white); Shape(PrimitiveType.Sphere, eyes, new Vector3(s * 0.083f, -0.012f, 0.487f), new Vector3(0.062f, 0.080f, 0.04f), ink); }
            const int A = 56, B = 14; var v = new Vector3[(A + 1) * (B + 1)]; var u = new Vector2[v.Length]; var q = new int[A * B * 6]; int n = 0;
            for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++)
            {
                float a = i * Mathf.PI * 2f / A, k = j / (float)B, fold = Mathf.Sin(a * 7f) * 0.055f + Mathf.Sin(a * 4f + 1f) * 0.035f, r, y; if (k < 0.3f) { float c = k / 0.3f * Mathf.PI * 0.5f; r = 0.36f * Mathf.Sin(c); y = 1.56f + 0.46f * Mathf.Cos(c); } else { float d = (k - 0.3f) / 0.7f; r = Mathf.Lerp(0.36f, 0.76f, Mathf.Pow(d, 0.55f)) + fold * d * d; y = Mathf.Lerp(1.56f, 0.52f + 0.09f * Mathf.Sin(a * 4f), d); }
                v[i * (B + 1) + j] = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); u[i * (B + 1) + j] = new Vector2(a * 0.42f, y); if (i == A || j == B) continue; int p = i * (B + 1) + j; q[n++] = p; q[n++] = p + 1; q[n++] = p + B + 1; q[n++] = p + 1; q[n++] = p + B + 2; q[n++] = p + B + 1;
            }
            var m = Keep(new Mesh { name = "StoryGhost", vertices = v, uv = u, triangles = q }); m.RecalculateNormals(); m.RecalculateBounds(); g.gameObject.AddComponent<MeshFilter>().sharedMesh = m; g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Wallpaper(); return g;
        }
    }
}
