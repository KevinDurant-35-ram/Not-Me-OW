using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Between the shifts: his note on the door, and the attic after the bell. The window there shows the real yard, the real van and him in it, through a second camera that lives only as long as the evening.</summary>
    public partial class Story
    {
        // ------------------------------------------------------------------ the attic: plan, window, yard
        const float LoftY = 3.054f, LoftWall = 4.605f; static Vector3 Floor(float x, float z) => new Vector3(x, LoftY, z); static readonly Vector3 OnTrunk = new Vector3(2.12f, 3.665f, 4.16f), PlanAt = new Vector3(2.36f, 4.50f, LoftWall); const float PlanSize = 1.30f;
        static readonly string[] Parts = { "p_roll", "p_hat", "p_roller", "p_bucket", "p_lamp" }; static readonly Vector2[] Where = { new Vector2(0.47f, 0.60f), new Vector2(0.47f, 0.29f), new Vector2(0.81f, 0.54f), new Vector2(0.16f, 0.67f), new Vector2(0.80f, 0.85f), new Vector2(0.475f, 0.86f) };
        readonly Sticker[] plan = new Sticker[5], ticks = new Sticker[5]; Camera view; Transform van; Light vanLamp; Paper rag; Transform pane;
        static Vector3 PlanPoint(int i) => PlanAt + new Vector3((Where[i].x - 0.5f) * PlanSize, (0.5f - Where[i].y) * PlanSize, 0f);
        static readonly Vector3 VanAt = new Vector3(-4.6f, -0.45f, 8.6f), VanBack = new Vector3(-2.90f, -0.45f, 8.15f), VanOut = new Vector3(0.966f, 0f, -0.259f), PaneAt = new Vector3(3.86f, 4.64f, LoftWall);

        /// <summary>The attic as a set. have = things of the house that already stand there (the last one, -1 = none).</summary>
        void Loft(int have, bool window = true)
        {
            HouseLamps.Focus = House.transform.position + Vector3.up; for (int i = 0; i < 5; i++) House.Show((Thing)i, i <= have); House.Shine = 0.5f; Hide(V(1.4f, 3f, 0.6f), V(2.5f, 4f, 1.9f)); if (!window) return;
            var w = Put(kit.window, PaneAt - Vector3.up * 0.70f + Vector3.back * 0.05f, 180f, 0.90f); w.name = "Story_Window"; foreach (var r in w.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var old = GameObject.Find("Van"); if (old != null) Hide(old.transform); van = Put(kit.van, VanAt, 285f); var rt = Keep(new RenderTexture(768, 832, 24) { antiAliasing = 2, name = "StoryWindow" }); var g = Instantiate(cam.gameObject); g.name = "StoryYard"; foreach (Transform c in g.transform) Destroy(c.gameObject); view = g.GetComponent<Camera>(); view.targetTexture = rt; view.enabled = true;
            view.transform.SetPositionAndRotation(V(0.55f, 1.10f, 6.55f), Quaternion.LookRotation(V(-2.95f, 0.40f, have == 1 || have == 2 ? 7.70f : 8.15f) - V(0.55f, 1.10f, 6.55f))); view.fieldOfView = 34f; vanLamp = Keep(new GameObject("Story_VanLamp")).AddComponent<Light>(); vanLamp.type = LightType.Point; vanLamp.range = 3.2f; vanLamp.color = new Color(1f, 0.74f, 0.40f); vanLamp.intensity = 0f; vanLamp.shadows = LightShadows.None; vanLamp.transform.position = VanBack + VanOut * 0.75f + V(0f, 1.45f, -0.45f);
            var s = Pic(rt, PaneAt + Vector3.back * 0.012f, Vector3.back, 1.20f, 1.30f, 0f, 1f, 1); s.m.SetColor("_BaseColor", new Color(0.62f, 0.68f, 1.05f, 1f)); pane = s.t;
        }
        void Unloft() { House.Rest(); HouseLamps.Focus = V(-8.6f, 1f, 2f); foreach (var p in plan) if (p != null) p.Alpha = 0f; }

        /// <summary>The plan on the wall with that many ticks; k = how clearly the drawing is there.</summary>
        void PlanUp(int done, float k = 0.95f)
        {
            for (int i = 0; i < 5; i++) { plan[i] = Pic(Parts[i], PlanAt, Vector3.back, PlanSize, PlanSize, 0f, 1f, 1 + i); plan[i].Alpha = k; ticks[i] = Pic("p_check", PlanPoint(i), Vector3.back, 0.36f, 0.36f, 0f, 1f, 8 + i); ticks[i].m.SetColor("_BaseColor", new Color(0.72f, 0.95f, 0.62f, 1f)); ticks[i].Alpha = i < done ? 1f : 0f; }
        }
        IEnumerator Tick(int i) { Snd("Chalk_Line"); var s = ticks[i]; for (float t = 0f; t < 0.3f && s.t != null; t += Time.deltaTime) { s.Alpha = 1f; s.Write(t / 0.3f); yield return null; } if (s.t != null) s.Write(1f); }        // the scene may be skipped meanwhile

        /// <summary>A cloth over the place on the plan that Bordo does not want to be seen yet.</summary>
        void Rag() { rag = new Paper(0.46f, 0.44f); Keep(rag.mesh); var g = Keep(new GameObject("Story_RagOnPlan")); rag.t = g.transform; g.transform.SetPositionAndRotation(PlanPoint(5) + V(0f, -0.20f, -0.06f), Quaternion.LookRotation(Vector3.back)); g.AddComponent<MeshFilter>().sharedMesh = rag.mesh; var m = Paint(new Color(0.80f, 0.33f, 0.30f)); m.SetFloat("_Cull", 0f); g.AddComponent<MeshRenderer>().sharedMaterial = m; }

        /// <summary>He sits on the back step of his van with the doors open and the lamp on.</summary>
        StoryPuppet AtVan(bool lying)
        {
            foreach (var t in van.GetComponentsInChildren<Transform>()) { if (t.name.EndsWith("RearDoor_L")) t.localRotation *= Quaternion.Euler(0f, 118f, 0f); if (t.name.EndsWith("RearDoor_R")) t.localRotation *= Quaternion.Euler(0f, -118f, 0f); } vanLamp.intensity = 2.6f; P.HatVisible(false); var p = Man(VanBack + VanOut * 0.28f, 105f, "Idle", lying ? Mood.Melting : Mood.Weepy);
            p.Cut(lying ? "@m_sit; LL -84 84 4; LR -84 84 4; S 14; C 12; N 18; HD 12; UpArm.L 0 66 -10; UpArm.R 0 -66 10" : "@m_sit; LL -84 84 4; LR -84 84 4; S 8; C 6; HD 6"); return p;
        }

        // ------------------------------------------------------------------ the evenings
        IEnumerator Attic_(Thing k, bool stole)
        {
            int n = (int)k; Loft(n - 1); PlanUp(n); if (k == Thing.Lamp) { Rag(); Pic("p_start", PlanAt, Vector3.back, PlanSize, PlanSize, 0f, 1f, 6); } ManAway(); Music(k == Thing.Lamp ? "story_warm" : "story_quiet", 0.85f); fill.intensity = 0.35f; var at = House.transform;
            Vector3 seatG = at.TransformPoint(-0.32f, 0.012f, -0.57f), seatB = at.TransformPoint(0.32f, 0.012f, -0.64f), wide = V(2.98f, 4.42f, 0.42f), look = V(3.02f, 3.70f, 4.2f); var g = Cat(Ginger, seatG, 165f, "Idle", Mood.Happy); var b = Cat(Bordo, seatB, 200f, "Idle", Mood.Calm); g.Cut("tall"); b.Cut("sit"); g.look = b.look = House.Spot(k); StoryPuppet p = null; Transform bowl = null, spoon = null;
            if (k == Thing.Roller) { p = AtVan(false); bowl = Put(kit.bowl, VanBack + VanOut * 0.92f + V(0f, 0.70f, 0f), 0f, 1.9f); spoon = Put(kit.spoon, bowl.position, 0f, 1.8f); } if (k == Thing.Bucket) { p = AtVan(true); var news = Put(kit.sheet, VanBack + VanOut * 0.86f + V(0f, 0.34f, 0f), 15f, 1.1f); news.rotation = Quaternion.FromToRotation(Vector3.up, (VanOut + Vector3.up * 0.7f).normalized) * Quaternion.Euler(0f, 24f, 0f); }
            void Air() { DemoSound.Loop("Attic_Air", null, 0.7f); if (k == Thing.Lamp) DemoSound.Loop("Purr_Duo", null, 0.8f); }
            void Arrive(float t)
            {
                Air(); if (At(0.45f)) { House.Drop(k); AudioManager.Play(Sfx.StickSwish, null, 0.35f, 0.8f); } if (At(0.77f)) { DemoSound.Play("Home_" + k); if (stole) DemoSound.Play("Loot_Ours", null, 0.8f); MischiefFx.PlayAt("loot_home", House.Spot(k)); shake = 0.12f; CatsScore.Instance?.Cue("st_loot", 5); g.Kick(2.6f); b.Kick(1.4f); Snd("Ginger_Bell", 0.6f); Bordo.Face.mood = Mood.Happy; }
            }
            Vector3 roomG = Ginger.transform.position; float len = k == Thing.Roll ? 5.6f : k == Thing.Hat ? 5.2f : k == Thing.Roller ? 3.6f : k == Thing.Bucket ? 2.6f : 5.8f; float drive = 0f, speed = 0f;
            yield return Shot("wide", len, t =>
            {
                Arrive(t); if (At(k == Thing.Lamp ? 2.0f : 1.7f)) StartCoroutine(Tick(n)); if (At(1.55f)) g.look = PlanPoint(n);
                switch (k)
                {
                    case Thing.Roll: if (At(1.1f)) { g.look = null; g.To(""); Ginger.Clips.Play("LoafDown", 0.15f, 1f, true); } if (At(2.0f)) { Ginger.Clips.Play("Loaf", 0.15f); Ginger.Face.drowse = 1f; Ginger.Face.mood = Mood.Asleep; Hum("cat_sleep", Ginger.Mid + V(0f, 0.12f, -0.05f)); } if (At(2.7f)) { AudioManager.Play(Sfx.Honk, null, 0.10f, 0.9f); b.look = PaneAt; } if (t > 2.9f) { speed += Time.deltaTime * 2.2f; drive += speed * Time.deltaTime; van.position = VanAt - VanOut * drive + Vector3.up * (0.012f * Mathf.Sin(t * 40f)); } break;
                    case Thing.Hat: vanLamp.intensity = 1.6f; if (At(1.05f)) { g.To("cheer", 5f); Ginger.Clips.Play(Ginger.Own("Victory"), 0.1f, 1.1f, true); } if (At(2.3f)) g.To("tall"); if (At(2.4f)) { b.look = PaneAt; b.To("tall", 2f, 0.9f); Bordo.Face.mood = Mood.Suspicious; } if (At(3.8f)) Bordo.Face.mood = Mood.Calm; break;
                    case Thing.Roller: if (At(1.35f)) { g.look = null; g.To(""); Cat(Ginger, at.TransformPoint(0.80f, 0.012f, -0.40f), 24f, "ScratchWall", Mood.Happy); } if (t > 1.5f && t < 5.2f && Mathf.Repeat(t, 0.5f) < Time.deltaTime) DemoSound.Play("Claw_Rip", null, 0.45f); if (At(2.2f)) { b.look = PaneAt; b.To("tall", 2f, 0.9f); Bordo.Face.mood = Mood.Suspicious; } if (At(2.5f)) Snd("Spoon_Bowl", 0.7f); break;
                    case Thing.Bucket: if (At(1.2f)) { g.look = null; g.To(""); Ginger.Clips.Play("LoafDown", 0.12f, 1f, true); } if (At(2.0f)) { Ginger.Clips.Play("Loaf", 0.12f); Ginger.Face.drowse = 1f; Ginger.Face.mood = Mood.Asleep; } if (At(1.6f)) { b.look = PaneAt; b.To("tall", 2f, 0.9f); } break;
                    case Thing.Lamp: if (At(0.8f)) fill.color = new Color(1f, 0.80f, 0.52f); if (t > 0.8f) fill.intensity = Mathf.Lerp(0.35f, 1.1f, S(0.8f, 1.6f, t)); if (At(1.2f)) g.To("cheer", 5f); if (At(2.4f)) g.To("sit"); if (At(2.9f)) { b.look = PlanPoint(5); } if (At(3.8f)) { b.look = V(3f, 4.2f, 0.4f); Bordo.Face.mood = Mood.Innocent; } if (At(4.0f)) g.look = PlanPoint(5); break;
                }
                if (spoon != null) Eat(p, bowl, spoon, t);
            }, t => { float q = S(0f, len, t); Eye(L(wide, wide + V(0.02f, -0.04f, 0.18f), q), look, 61f); });
            if (k == Thing.Roller) yield return Shot("window", 3.2f, t => { Air(); if (At(0.35f) || At(1.9f)) Snd("Spoon_Bowl"); Eat(p, bowl, spoon, t); }, t => { float q = S(0f, 1.2f, t); Eye(L(V(3.55f, 4.35f, 2.6f), PaneAt + V(0.10f, -0.05f, -1.05f), q), L(PaneAt + V(-0.25f, -0.1f, 0f), PaneAt + V(0.10f, -0.08f, 0f), q), 50f); });      // he eats alone
            if (k != Thing.Bucket) yield break;

            // ---------------------------------------------------------------- he sleeps in the van, and Bordo starts to draw something
            yield return Shot("window", 3.2f, t => { Air(); if (At(0.3f)) Hum("cat_sleep", P.body.Head.position + V(0f, 0.30f, 0.12f), 1.3f); if (At(0.4f)) Snd("Van_Snore"); if (At(2.0f)) Snd("Van_Snore"); p.Add("S " + (2.5f * Mathf.Sin(t * 2.6f)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), 6f, 1f); }, t => { float q = S(0f, 1.5f, t); Eye(L(V(3.55f, 4.35f, 2.6f), PaneAt + V(0.10f, -0.05f, -1.05f), q), L(PaneAt + V(-0.25f, -0.1f, 0f), PaneAt + V(0.10f, -0.08f, 0f), q), 50f); });
            b = Cat(Bordo, OnTrunk, 14f, "Idle", Mood.Calm); b.Cut("draw"); var start = Pic("p_start", PlanAt, Vector3.back, PlanSize, PlanSize, 0f, 1f, 6); start.Alpha = 0f; float next = 0.3f; int stroke = 0;
            Rag(); rag.t.gameObject.SetActive(false);
            yield return Shot("draw", 4.8f, t =>
            {
                Air(); start.Alpha = 0.95f * S(0.3f, 2.4f, t); Vector3 tip = PlanPoint(5) + V(0.16f * Mathf.Cos(2.6f - t * 1.3f), 0.05f + 0.10f * Mathf.Sin(2.6f - t * 1.3f), 0f); if (t < 2.5f) { b.look = tip; b.reachR = L(tip, OnTrunk + V(0.1f, 0.5f, 0.12f), 0.4f); if (t > next) { next += 0.5f; Snd("Chalk_Line", 0.8f); b.To(stroke++ % 2 == 0 ? "draw2" : "draw", 5f); } }
                if (At(2.6f)) { b.look = PlanPoint(5); b.reachR = b.reachL = null; b.To("draw", 5f); } if (t > 2.7f) { rag.t.gameObject.SetActive(true); rag.Peel(1f - S(2.7f, 3.3f, t)); if (t < 3.3f) b.reachR = L(rag.t.position + V(-0.2f, 0.44f, -0.05f), rag.t.position + V(-0.2f, 0.05f, -0.05f), S(2.7f, 3.2f, t)); } if (At(2.75f)) Snd("Paper_Slide"); if (At(3.5f)) { b.reachR = null; b.To("tall", 3f); b.look = V(3.4f, 4.5f, 1f); Bordo.Face.mood = Mood.Innocent; }        // nobody has seen anything
            }, t => Eye(L(V(3.72f, 4.28f, 3.30f), V(3.52f, 4.28f, 3.38f), S(0f, 3.8f, t)), V(2.30f, 4.16f, 4.5f), 54f));
        }

        void Eat(StoryPuppet p, Transform bowl, Transform spoon, float t)
        {
            float k = Mathf.Repeat(t / 1.6f, 1f), lift = k < 0.35f ? S(0f, 0.35f, k) : k < 0.6f ? 1f : 1f - S(0.6f, 0.9f, k); Vector3 mouth = P.body.Head.position + VanOut * 0.36f - Vector3.up * 0.10f, dip = bowl.position + Vector3.up * 0.08f, at = L(dip, mouth, lift); Vector3 side = Vector3.Cross(Vector3.up, VanOut); p.reachSpeed = 9f; p.reachR = at + side * 0.27f + VanOut * 0.10f - Vector3.up * 0.08f; p.reachL = bowl.position - side * 0.25f - VanOut * 0.06f - Vector3.up * 0.04f; spoon.SetPositionAndRotation(at - VanOut * 0.03f, Quaternion.LookRotation(-VanOut + Vector3.down * 0.2f)); p.Add(lift > 0.5f ? "HD -4 0 0" : "HD 10 0 0; N 6", 4f, 0.8f);
        }

        // ------------------------------------------------------------------ the notes
        IEnumerator Note(int day)
        {
            day = Mathf.Clamp(day, 0, 4); bool quiet = day == 4; HouseLamps.Focus = V(-9f, 1f, -1.4f); Hide(V(-10f, -0.1f, -2.35f), V(-7.6f, 2f, -0.5f), 0.9f); fill.intensity = 0.45f; Vector3 at = V(-9.05f, quiet ? 1.12f : 1.34f, -2.335f); float[] roll = { 0f, -1.5f, 4f, -5f, 2f }; CatsScore.Instance?.Scene(null, 0f);
            var note = Pic(Lang("note" + (day + 1)), at, Vector3.forward, 0.60f, 0.75f, roll[day], 0.95f, 6); var tape = Pic(Texture2D.whiteTexture, at + V(0.01f, 0.36f, 0f), Vector3.forward, 0.20f, 0.065f, -4f + roll[day], 1f, 9); tape.m.SetColor("_BaseColor", new Color(0.93f, 0.84f, 0.58f, 0.85f)); if (!quiet) { note.Alpha = 0f; tape.Alpha = 0f; }
            if (quiet) { var g = Cat(Ginger, V(-9.36f, 0.012f, -1.50f), 172f, "Idle", Mood.Calm); var b = Cat(Bordo, V(-8.74f, 0.012f, -1.48f), 188f, "Idle", Mood.Calm); g.Cut("sit"); b.Cut("tall"); g.look = b.look = at; Music("story_quiet", 0.7f); }
            yield return Shot("note", quiet ? 4f : 3.4f, t =>
            {
                if (!quiet) { if (At(0.45f)) { Snd("Door_Shut"); shake = 0.22f; } if (t >= 0.62f) { note.Alpha = 1f; float k = Out(0.62f, 0.78f, t); note.t.localScale = V(0.60f, 0.75f, 1f) * Mathf.Lerp(1.35f, 1f, k); } if (At(0.7f)) Snd("Tape_Bit"); if (t > 0.78f) tape.Alpha = 0.85f; if (day == 1 && At(1.9f)) DemoSound.Play("Bell_Ring", null, 0.22f); }
                else if (At(2.4f)) { pB.look = Ginger.Mid + Vector3.up * 0.1f; pG.Tilt(12f); }
            }, t => { float k = S(0f, 3.4f, t); if (quiet) Eye(L(V(-9.05f, 0.78f, -0.48f), V(-9.05f, 0.82f, -0.62f), k), at + V(0f, -0.22f, 0f), 60f); else Eye(L(at + V(0.12f, 0.05f, 1.55f), at + V(0.03f, 0f, 1.18f), k), at, 46f); });
        }
    }
}
