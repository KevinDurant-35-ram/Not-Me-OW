using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Caught: a few seconds through the cat's own eyes. Darkness and a heartbeat, he breathes in, then his whole face at once. Then silence, a small "meow?", and the circle closes.
    /// The scare is in the wait and in the cut; the joke is in what comes after. The first time in a shift it is told in full, later only the punch line.
    /// Lives in that player's half only: the friend keeps playing and can still save the day, which ends it at once.
    /// </summary>
    public class CatchScene : MonoBehaviour
    {
        static readonly CatchScene[] running = new CatchScene[2]; static readonly int[] seen = new int[2]; static int shift = -1;
        /// <summary>The scene this cat is in right now.</summary>
        public static CatchScene Of(PlayerCat c) => c != null && c.slot < 2 ? running[c.slot] : null;
        public static bool Wanted => SettingsManager.Instance == null || SettingsManager.Instance.catchScene;

        static readonly SfxProfile Breath = new SfxProfile { bus = SfxBus.Ui, gain = 1f, pitchVar = 0.03f, duckDb = 26f, duckTime = 0.75f, priority = 5 };
        static readonly SfxProfile Scream = new SfxProfile { bus = SfxBus.Ui, gain = 1.15f, pitchVar = 0.03f, duckDb = 14f, duckTime = 1.1f, priority = 4 };
        static readonly string[] Lines = { "МОИ ОБО-О-ОИ!!!", "ПОПАЛСЯ, ШЕРСТЯНОЙ!", "КТО?! ЭТО?! СДЕЛАЛ?!", "ЭТО ФИАСКО, КОТАН!!!", "Я ТОЛЬКО ПОКЛЕИЛ!!!", "БЕЗ УЖИНА!!!", "МИНУС 1000 АУРЫ!!!", "ТЫ НЕ СИГМА! ТЫ КОТ!", "ШЕСТЬ-СЕ-Е-ЕМЬ!!!" };
        static readonly string[] Excuses = { "мяу?", "это не я", "оно само", "я тут сплю", "мур?..", "я мебель" };
        static int line = -1, excuse = -1;

        PainterBrain man; PlayerCat cat; System.Action onRoar;
        float t, roarAt, meowAt, closeAt, endAt, yaw, headGrow; bool full, roared, meowed, squinted; int beats; Vector3 face, look; bool ready;
        Light lamp; MeshRenderer back; Material backMat, veilMat; RectTransform veil, pawL, pawR; Text shout, small; CatsPlayerHud half; readonly RectTransform[] spit = new RectTransform[6]; readonly Vector2[] spitAt = new Vector2[6];
        static readonly int Roar = Shader.PropertyToID("_Roar"), Open_ = Shader.PropertyToID("_Open"), Red = Shader.PropertyToID("_Red"), Aspect = Shader.PropertyToID("_Aspect"), Lines_ = Shader.PropertyToID("_Lines");

        public bool Done => t >= endAt;
        public bool Roaring => roared && t < roarAt + 1f;

        public static CatchScene Begin(PainterBrain p, PlayerCat c, System.Action roar)
        {
            var hud = FindAnyObjectByType<CatsHud>(); if (!Wanted || c.slot > 1 || hud == null || hud.Halves == null || c.cam == null) return null;
            if (running[c.slot] != null) running[c.slot].Stop();
            int now = CatsRound.Instance.Shift; if (now != shift) { shift = now; seen[0] = seen[1] = 0; }
            var s = new GameObject("CatchScene_" + c.slot).AddComponent<CatchScene>(); s.man = p; s.cat = c; s.half = hud.Halves[c.slot]; s.onRoar = roar; s.full = seen[c.slot]++ == 0; running[c.slot] = s; s.Set(); return s;
        }

        void Set()
        {
            roarAt = full ? 1.0f : 0.42f; meowAt = roarAt + (full ? 1.25f : 0.8f); closeAt = meowAt + (full ? 0.62f : 0.34f); endAt = closeAt + 0.26f;
            // turn him to where there is room for both of them; the cut hides it
            yaw = man.transform.eulerAngles.y; float best = -1f; Vector3 chest = man.transform.position + Vector3.up * 1.1f;
            foreach (float a in new[] { 0f, 40f, -40f, 85f, -85f, 130f, -130f, 180f })
            {
                Vector3 d = Quaternion.Euler(0f, yaw + a, 0f) * Vector3.forward; float room = Physics.Raycast(chest, d, out var h, 1.5f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? h.distance : 1.5f;
                if (room > best + 0.25f) { best = room; look = d; }
            }
            yaw = Quaternion.LookRotation(look).eulerAngles.y;
            man.body.Halt(); man.body.Clips.Play("Roar", 0.04f, 19f / 30f / roarAt, true);

            backMat = new Material(Resources.Load<Shader>("Cats/Nightmare")); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Nightmare"; q.layer = 2; q.transform.SetParent(transform, false); q.transform.localScale = Vector3.one * 7f;
            back = q.GetComponent<MeshRenderer>(); back.sharedMaterial = backMat; back.shadowCastingMode = ShadowCastingMode.Off;
            lamp = new GameObject("Torch").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.type = LightType.Point; lamp.range = 1.7f; lamp.shadows = LightShadows.None; lamp.intensity = 0f; lamp.color = new Color(0.55f, 0.75f, 0.45f);
            RenderPipelineManager.beginCameraRendering += Before;

            // ---- what is on the lens and on the eyes
            var root = CatsUi.Fill(half.root, "Scare", Vector2.zero, Vector2.one); veil = root;
            for (int i = 0; i < spit.Length; i++) { spit[i] = CatsUi.Rect(root, "Drop" + i, MC, MC, Vector2.zero, Vector2.one * Random.Range(26f, 74f)); CatsUi.Img(spit[i], "ui_drop", new Color(0.86f, 0.95f, 1f, 0.75f)); CatsUi.Show(spit[i], false); }
            Color fur = Color.Lerp(cat.color, Color.white, 0.12f);
            pawL = Paw(root, "PawL", fur, 1f); pawR = Paw(root, "PawR", fur, -1f);
            veilMat = new Material(Resources.Load<Shader>("Cats/ScareVeil")); var v = CatsUi.Fill(root, "Veil", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>(); v.raycastTarget = false; v.material = veilMat;
            shout = CatsUi.Label(root, "", 74, new Color(1f, 0.93f, 0.74f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(760f, 100f), true); CatsUi.Rim(shout, 4f);
            small = CatsUi.Label(root, "", 34, CatsUi.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(500f, 50f), true); CatsUi.Rim(small, 2.5f);
            half.Cinema = true; Veil(0f, 0f, 0f);
            AudioManager.Play(Sfx.Grab, null, 0.9f, 0.8f); AudioManager.Play(Sfx.StickSwish, null, 0.9f, 0.55f);
        }

        static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
        public static RectTransform Paw(RectTransform root, string n, Color c, float side)
        {
            var rt = CatsUi.Rect(root, n, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300f, 600f)); CatsUi.Img(rt, "ui_catpaw", c); rt.localScale = new Vector3(side, 1f, 1f); return rt;
        }

        void Before(ScriptableRenderContext x, Camera c) { if (back != null) back.forceRenderingOff = cat.cam == null || c != cat.cam.cam; }

        /// <summary>A new round: nobody was caught.</summary>
        public void Cancel() { onRoar = null; Stop(); }

        public void Stop()
        {
            if (cat != null && running[cat.slot] == this) running[cat.slot] = null;
            RenderPipelineManager.beginCameraRendering -= Before;
            if (half != null) half.Cinema = false; if (veil != null) Destroy(veil.gameObject);
            if (man != null && man.body.Head != null) { man.body.Head.localScale = Vector3.one; man.body.Face.pupils = 1f; }
            Tell(); if (backMat != null) Destroy(backMat); if (veilMat != null) Destroy(veilMat); Destroy(gameObject);
        }
        void OnDestroy() { RenderPipelineManager.beginCameraRendering -= Before; if (cat != null && running[cat.slot] == this) running[cat.slot] = null; if (half != null) half.Cinema = false; }

        /// <summary>The rest of the game hears about the catch on the roar, not before: the band must not give it away.</summary>
        void Tell() { var a = onRoar; onRoar = null; a?.Invoke(); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; t += dt;
            if (!cat.Held || man.Carrying != cat || CatsRound.Instance.Phase != CatsPhase.Playing) { Stop(); return; }                                   // saved, or the round is over
            man.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var f = man.body.Face; f.lookAt = cat.cam.transform.position; f.lookWeight = 1f; f.mood = t < roarAt ? Mood.Suspicious : t < meowAt ? Mood.Furious : t < closeAt ? Mood.Suspicious : Mood.Triumph;
            f.pupils = t > roarAt && t < meowAt ? 0.45f : 1f;

            float beat = full ? 0.36f : 0.2f;                                                                // a heart, faster and faster
            if (!roared && beats < (full ? 3 : 1) && t > 0.10f + beats * beat * (1f - beats * 0.12f)) { beats++; AudioManager.Play(Sfx.Thud, null, 0.9f, 0.5f); CatsFeel.Rumble(cat, 0.5f, 0f, 0.09f); }
            if (beats == (full ? 2 : 1) && !sniffed) { sniffed = true; AudioManager.PlayClip(CatsClips.Take("Painter_Sniff"), Breath, null, 1f, full ? 0.8f : 1.2f); }
            if (!roared && t >= roarAt)
            {
                roared = true; Tell(); man.body.Clips.SetSpeed(1f); f.Shout(meowAt - roarAt - 0.15f, 1.35f);
                AudioManager.PlayClip(CatsClips.Take("Painter_Shout"), Scream, null, 1f, 0.92f); AudioManager.Play(Sfx.HornBlast, null, 0.55f, 0.55f); AudioManager.Play(Sfx.Bonk, null, 0.7f, 0.6f); AudioManager.Play(Sfx.CatHiss, null, 0.7f, 1.2f);
                cat.cam.Shake(0.95f); CatsFeel.Rumble(cat, 1f, 1f, 0.5f); shoutLine = Loc.T(Pick(Lines, ref line)); shout.text = shoutLine;
                float wide = CatsUi.Width(shout), room = half.root.rect.width - 60f; if (wide > room) shout.fontSize = Mathf.FloorToInt(74f * room / wide);
                for (int i = 0; i < spit.Length; i++) { spitAt[i] = new Vector2(Random.Range(-0.42f, 0.42f) * half.root.rect.width, Random.Range(-0.1f, 0.42f) * half.root.rect.height); }
            }
            if (!meowed && t >= meowAt)
            {
                meowed = true; small.text = Loc.T(Pick(Excuses, ref excuse)); shout.text = "";
                AudioManager.PlayClip(CatsClips.Take(cat.slot == 0 ? "Ginger_Meow" : "Tuxedo_Meow"), Breath, null, 0.5f, 1.45f);
            }
            if (!squinted && t >= closeAt) { squinted = true; AudioManager.Play(Sfx.MalletSqueak, null, 0.8f, 1.1f); AudioManager.Play(Sfx.SlideWhistle, null, 0.35f, 1.5f); }
            Lens(dt);
            if (Done) Stop();
        }
        bool sniffed; string shoutLine;
        static string Pick(string[] a, ref int last) { int i = Random.Range(0, a.Length); if (i == last) i = (i + 1) % a.Length; last = i; return a[i]; }

        /// <summary>Paws in front of the face: hang, jerk up, cover the eyes, peep through.</summary>
        void Lens(float dt)
        {
            float a = t - roarAt, w = half.root.rect.width, h = half.root.rect.height, sc = h / 900f;
            float open = t < 0.1f ? 0f : t < roarAt ? Mathf.Lerp(0.30f, 0.52f, (t - 0.1f) / (roarAt - 0.1f)) + 0.03f * Mathf.Sin(t * 22f) : t < closeAt ? Mathf.Lerp(0.9f, 2f, a / 0.06f) : Mathf.Lerp(0.55f, 0f, Mathf.Pow((t - closeAt) / (endAt - closeAt), 0.6f));
            float red = a < 0f ? 0f : Mathf.Clamp01(1f - a * 0.9f) * (0.75f + 0.25f * Mathf.Sin(t * 40f)); Veil(open, red, a < 0f || t > meowAt ? 0f : Mathf.Clamp01(1.3f - a));
            // 0 = hanging, 1 = over the eyes
            float cover = a < 0.28f ? 0f : a < 0.42f ? Mathf.SmoothStep(0f, 1f, (a - 0.28f) / 0.14f) : t < meowAt - 0.2f ? 1f : Mathf.SmoothStep(1f, 0f, (t - meowAt + 0.2f) / 0.35f), peep = Mathf.SmoothStep(0f, 1f, (a - 0.7f) / 0.18f) * (t < meowAt ? 1f : 0f), jerk = a > 0f && a < 0.28f ? Mathf.Sin(a / 0.28f * Mathf.PI) : 0f;
            float shiver = (a < 0f ? 3f : 7f) * Mathf.Clamp01(1.2f - Mathf.Max(0f, t - meowAt) * 2f), fold = t > meowAt ? Mathf.SmoothStep(0f, 1f, (t - meowAt - 0.1f) / 0.2f) : 0f;   // at the end both paws are politely together
            for (int s = -1; s <= 1; s += 2)
            {
                var p = s < 0 ? pawL : pawR; float x = Mathf.Lerp(Mathf.Lerp(0.33f, 0.17f, cover), 0.07f, fold) + 0.10f * peep * (1f - fold), y = Mathf.Lerp(-430f, 20f, cover) + 160f * jerk + 70f * fold * (1f - cover);
                p.anchoredPosition = new Vector2(s * x * w + Mathf.Sin(t * 61f + s) * shiver, (y + Mathf.Sin(t * 53f + s * 2f) * shiver) * sc);
                p.localRotation = Quaternion.Euler(0f, 0f, s * Mathf.Lerp(Mathf.Lerp(10f, 13f, cover), 5f, fold) + s * -30f * jerk); p.localScale = new Vector3(-s, 1f, 1f) * sc * 1.05f;
            }
            for (int i = 0; i < spit.Length; i++)
            {
                float b = a - 0.05f - i * 0.05f; bool on = b > 0f && t < endAt; CatsUi.Show(spit[i], on); if (!on) continue;
                spit[i].anchoredPosition = spitAt[i] - Vector2.up * (b * b * (16f + i * 9f)); float k = Mathf.Min(1f, b / 0.05f); spit[i].localScale = new Vector3(k * (1f + 0.4f * Mathf.Max(0f, 0.12f - b) * 8f), k * (1f + 0.25f * b), 1f);
            }
            float q = Mathf.Clamp01(a / 0.09f), pop = a < 0f ? 0f : Mathf.Lerp(1.35f, 1f, q); shout.rectTransform.localScale = Vector3.one * pop * (1f + 0.03f * Mathf.Sin(t * 47f));
            shout.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f + 2.2f * Mathf.Sin(t * 39f)); shout.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 71f) * 7f, 210f + Mathf.Sin(t * 83f) * 6f);
            small.rectTransform.localScale = Vector3.one * Mathf.Clamp01((t - meowAt) / 0.08f);
        }

        void Veil(float open, float red, float lines) { veilMat.SetFloat(Open_, open); veilMat.SetFloat(Red, red); veilMat.SetFloat(Lines_, lines); veilMat.SetFloat(Aspect, half.root.rect.width / Mathf.Max(1f, half.root.rect.height)); }

        void LateUpdate()
        {
            if (man == null || man.body.Head == null) return;
            float a = t - roarAt; headGrow = Mathf.Lerp(headGrow, a > 0f && t < meowAt ? 0.16f : 0f, 1f - Mathf.Exp(-(a > 0f ? 40f : 8f) * Time.deltaTime)); man.body.Head.localScale = Vector3.one * (1f + headGrow);
        }

        /// <summary>The eyes of the cat. Called by its camera instead of the ordinary behaviour.</summary>
        public void Drive(CatCamera rig, Quaternion shake, float dt)
        {
            Vector3 up = Vector3.up, side = Vector3.Cross(up, look), f = man.body.Head.position + up * 0.27f;
            face = ready ? Vector3.Lerp(face, f, 1f - Mathf.Exp(-16f * dt)) : f; ready = true;
            float a = t - roarAt; Vector3 eye, at; float fov, roll;
            if (a < 0f)
            {
                // eyes on his belly, then slowly, against all better judgement, up
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, roarAt * 0.92f, t)); eye = face + look * 1.25f - up * 0.16f; at = face - up * Mathf.Lerp(0.72f, 0.16f, k); fov = Mathf.Lerp(58f, 50f, k); roll = Mathf.Sin(t * 5f) * 2.5f;
                eye += side * Mathf.Sin(t * 31f) * 0.004f + up * Mathf.Sin(t * 37f) * 0.004f;
            }
            else if (t < meowAt)
            {
                float z = Mathf.Clamp01(a / 0.07f), over = Mathf.Exp(-a * 9f) * Mathf.Cos(a * 34f); eye = face + look * Mathf.Lerp(1.25f, 0.95f, z) + up * 0.07f; at = face - up * 0.05f; fov = Mathf.Lerp(50f, 47f, z) - 9f * over - 5f * Mathf.Clamp01(a / 1.2f); roll = Mathf.Lerp(0f, 8f, z) + Mathf.Sin(t * 43f) * 1.6f * Mathf.Clamp01(1.1f - a);
                eye += (side * Mathf.Sin(t * 67f) + up * Mathf.Sin(t * 59f)) * 0.007f * Mathf.Clamp01(1.2f - a);
            }
            else { float k = Mathf.SmoothStep(0f, 1f, (t - meowAt) / 0.3f); eye = face + look * Mathf.Lerp(0.95f, 1.15f, k) + up * 0.05f; at = face - up * 0.04f; fov = Mathf.Lerp(42f, 40f, k); roll = Mathf.Lerp(8f, 0f, k); }
            rig.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye, up) * Quaternion.Euler(0f, 0f, roll) * shake); rig.cam.fieldOfView = fov / Mathf.Lerp(1f, 0.92f, rig.cam.aspect < 1f ? 1f : 0f);
            back.transform.SetPositionAndRotation(face - look * 0.55f, rig.transform.rotation); backMat.SetFloat(Roar, a < 0f ? 0f : t < meowAt ? 1f : Mathf.Clamp01(1f - (t - meowAt) * 5f) * 0.6f);
            lamp.transform.position = face + look * 0.55f - up * 0.52f; float flick = 0.75f + 0.25f * Mathf.PerlinNoise(t * 17f, 3f);
            lamp.color = a < 0f || t > meowAt ? new Color(0.55f, 0.78f, 0.5f) : new Color(1f, 0.32f, 0.16f); lamp.intensity = (a < 0f ? Mathf.Lerp(0.1f, 1.1f, t / roarAt) : t < meowAt ? 2.6f : 0.9f) * flick;
        }
    }
}
