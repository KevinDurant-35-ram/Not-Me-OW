using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>
    /// His first revenge, told once: on outstretched arms through the cat's eyes; three strips of tape from inside the bathroom; then he walks away, a friend's shadow waves behind the film, and one claw comes out.
    /// It lives in the half of the cat that was caught: the friend keeps playing, and a rescue ends it. The carrying and the taping are the ordinary ones, only the camera is different; the last three seconds are its own.
    /// </summary>
    [DefaultExecutionOrder(290)]
    public class StoryRevenge : MonoBehaviour
    {
        static StoryRevenge me; PlayerCat cat; PainterBrain man; CatsPlayerHud half; RectTransform root, pawL, pawR; Transform shade; Material[] skins; StoryPuppet puppet; int step = -1; float t, held; bool clicked, armed; CatsRound R => CatsRound.Instance;
        const float Alone = 3.1f;
        void Awake() => me = this;
        void OnDestroy() { End(); if (me == this) me = null; }

        public static bool Of(PlayerCat c) => me != null && me.step >= 0 && me.cat == c;
        /// <summary>The film waits until the picture is told.</summary>
        public static bool Holding => me != null && me.step >= 1;

        /// <summary>He is on his way to the bathroom with this cat.</summary>
        public static void Carried(PainterBrain p, PlayerCat c)
        {
            if (me == null || me.step >= 0 || !Story.On || CatsRound.Instance.Headless && !Force || c == null || c.slot > 1 || Story.Saw(Story.RevengeBit)) return; var h = FindAnyObjectByType<CatsHud>(); if (h == null || h.Halves == null || c.cam == null) return; Force = false; me.Begin(p, c, h.Halves[c.slot]);
        }
        /// <summary>For the lab.</summary>
        public static bool Force;

        void Begin(PainterBrain p, PlayerCat c, CatsPlayerHud h)
        {
            man = p; held = 0f; armed = false; cat = c; half = h; step = 0; t = 0f; clicked = false; half.Cinema = true; root = CatsUi.Fill(half.root, "Revenge", Vector2.zero, Vector2.one); Color fur = Color.Lerp(c.color, Color.white, 0.12f); pawL = CatchScene.Paw(root, "PawL", fur, 1f); pawR = CatchScene.Paw(root, "PawR", fur, -1f);
        }

        void End()
        {
            if (step < 0) return; step = -1; if (half != null) half.Cinema = false; if (root != null) Destroy(root.gameObject); if (shadeAt != null) Destroy(shadeAt.gameObject); shade = shadeAt = null; if (skins != null) foreach (var m in skins) if (m != null) Destroy(m); skins = null;
            if (puppet != null) { puppet.Restore(); puppet = null; } if (cat != null) { cat.Scripted = false; if (cat.cam != null) cat.cam.Snap(); }
        }

        public static void Rewind() { if (me != null && me.puppet != null) me.puppet.Restore(); }

        void Update()
        {
            if (step < 0) return; float dt = Time.deltaTime; if (dt <= 0f) return; t += dt; var V = Revenge.Instance; if (R.Phase != CatsPhase.Playing || cat == null || V == null) { End(); return; }
            if (step == 0)
            {
                if (man.State == PainterState.Taping) { Story.Mark(Story.RevengeBit); step = 1; t = 0f; root.gameObject.SetActive(false); cat.Scripted = true; cat.Teleport(V.Inside, Quaternion.identity); cat.Clips.Play("Idle", 0f, 1f, true); cat.Face.mood = Mood.Offended; }
                else if (man.State != PainterState.Carry || !cat.Held) End(); return;
            }
            if (!V.Up || V.Prisoner != cat) { End(); return; }                                          // a friend was faster
            var cmd = cat.Input != null ? cat.Input.Read() : default; bool down = cmd.pawHeld || cmd.useHeld; if (!down) armed = true; held = down && armed ? held + Mathf.Min(0.05f, dt) : 0f; if (held >= Story.HoldFor) { DemoSound.Play("Skip_Done"); End(); return; }        // the same hold as everywhere; it is the claw button, so he is already tearing
            if (step == 1 && man.State != PainterState.Taping) { step = 2; t = 0f; Shade(); var kit = Story.Instance.Kit; puppet = new StoryPuppet(cat.transform, kit.Of(cat.slot == 0 ? "CatGinger" : "CatTuxedo"), false, 0.3f); puppet.Cut("sit"); puppet.look = CatsConfig.I.filmAt + Vector3.up * 0.9f; }
            if (step == 2)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.5f); if (shade != null) { shade.localPosition = new Vector3(0.16f, Mathf.Lerp(-0.95f, 0.44f, k), 0f); shade.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -18f + 22f * Mathf.Sin(t * 11f) * Mathf.Clamp01((t - 1.1f) * 4f)); }
                if (!clicked && t > 2.2f) { clicked = true; puppet.To("claw", 6f); DemoSound.PlayTake("Claw_Click", 0); cat.Face.mood = Mood.Smug; } if (t > Alone) { End(); var hud = FindAnyObjectByType<CatsHud>(); if (hud != null) hud.Say("claw", "Рви плёнку когтями!", CatsUi.Sage, 3f); }
            }
        }

        void LateUpdate() { if (step == 2 && puppet != null) puppet.Apply(Mathf.Max(Time.deltaTime, 1e-4f)); }

        /// <summary>Ears and a waving paw on the other side.</summary>
        void Shade()
        {
            shadeAt = new GameObject("FriendShade").transform; shadeAt.position = CatsConfig.I.filmAt + new Vector3(0f, 0f, 0.05f); var hold = shade = new GameObject("Shade").transform; hold.SetParent(shadeAt, false); shade.localPosition = Vector3.down; skins = new Material[2];
            Transform One(Transform to, string tex, Vector3 at, float s, int i) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(to, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * s; var m = skins[i] = EmergentMessSystem.MakeTransparentUnlit("Shade"); m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Story/" + tex)); m.SetColor("_BaseColor", cat.slot == 0 ? new Color(0.36f, 0.13f, 0.19f, 0.90f) : new Color(0.86f, 0.46f, 0.14f, 0.90f)); m.SetFloat("_Cull", 0f); m.renderQueue = 3060 + i; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }
            var arm = new GameObject("Arm").transform; arm.SetParent(hold, false); arm.localPosition = new Vector3(0.13f, -0.10f, 0f); One(arm, "friend_paw", new Vector3(0f, 0.24f, 0f), 0.52f, 0); One(hold, "friend", Vector3.zero, 0.95f, 1);
        }
        Transform shadeAt;

        /// <summary>The camera of that half. Called by it instead of the ordinary behaviour.</summary>
        public static void Drive(CatCamera rig, float dt) => me.Look(rig);
        void Look(CatCamera rig)
        {
            Vector3 up = Vector3.up, eye, at; float fov, roll = 0f; Vector3 film = CatsConfig.I.filmAt;
            if (step == 0)
            {
                Vector3 f = man.transform.forward, face = man.body.Head.position + up * 0.24f; float walk = Time.time * 7.5f; eye = face + f * 0.92f + up * (0.04f + 0.028f * Mathf.Abs(Mathf.Sin(walk))) + man.transform.right * (0.03f * Mathf.Sin(walk)); at = face - up * 0.05f; fov = 58f; roll = 4f * Mathf.Sin(walk);
                man.body.Face.lookAt = eye; float w = half.root.rect.width, sc = half.root.rect.height / 900f; for (int s = -1; s <= 1; s += 2) { var p = s < 0 ? pawL : pawR; p.anchoredPosition = new Vector2(s * 0.27f * w, (-330f + 22f * Mathf.Sin(walk + s)) * sc); p.localRotation = Quaternion.Euler(0f, 0f, s * (9f + 4f * Mathf.Sin(walk))); p.localScale = new Vector3(-s, 1f, 1f) * sc * 1.05f; }
            }
            else if (step == 1) { float k = Mathf.SmoothStep(0f, 1f, t / 2.2f); eye = film + new Vector3(0.12f, 1.12f, -1.70f + 0.12f * k); at = film + new Vector3(0f, 1.22f, 0f); fov = 62f; man.body.Face.lookAt = cat.Mid; man.body.Face.mood = Mood.Triumph; }
            else { float k = Mathf.SmoothStep(0f, 1f, t / Alone); eye = film + new Vector3(0.62f, 0.66f, Mathf.Lerp(-2.05f, -1.80f, k)); at = film + new Vector3(-0.10f, 0.70f, 0f); fov = 58f; }
            rig.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye, up) * Quaternion.Euler(0f, 0f, roll)); rig.cam.fieldOfView = fov / Mathf.Lerp(1f, 0.92f, rig.cam.aspect < 1f ? 1f : 0f);
        }
    }
}
