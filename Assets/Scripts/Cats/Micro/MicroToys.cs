using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>His shoelaces. Undone from behind while he stands; they wait for him to run.</summary>
    public class ToyLaces : CatToy
    {
        readonly LineRenderer[] lace = new LineRenderer[4]; Material skin; Transform footL, footR; readonly Vector3[] tail = new Vector3[4]; float restAt;
        public bool Loose { get; private set; } public PlayerCat By { get; private set; }
        void Awake()
        {
            reach = 0.62f; up = 0.5f; down = 0.5f; skin = new Material(Shader.Find("Universal Render Pipeline/Unlit")); skin.SetColor("_BaseColor", new Color(0.93f, 0.88f, 0.76f));
            for (int i = 0; i < 4; i++) { var g = new GameObject("Lace" + i); g.transform.SetParent(transform, false); var l = lace[i] = g.AddComponent<LineRenderer>(); l.sharedMaterial = skin; l.positionCount = 7; l.widthMultiplier = 0.016f; l.numCapVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; }
        }
        void OnDestroy() { if (skin != null) Destroy(skin); }
        public override string Verb => "Развязать шнурки";
        public override string Clip => "Steal";
        public override Vector3 Point => Painter != null ? Painter.transform.position - Painter.transform.forward * 0.16f + Vector3.up * 0.10f : transform.position;
        public override bool CanUse(PlayerCat c)
        {
            if (Loose || Time.time < restAt || !MicroPranks.Open(Micro.Laces) || Painter == null || !Painter.Teasable || Painter.Speed > 0.7f || !c.Grounded || CatsHouse.Hunts(Thing.Roller)) return false;      // tonight his roller is the thing to take
            Vector3 d = c.transform.position - Painter.transform.position; d.y = 0f; return Vector3.Angle(Painter.transform.forward, d) > 80f;
        }
        public override void Use(PlayerCat c) { Loose = true; By = c; DemoSound.Play("Lace_Pull", Point); CatsBus.Say(c.Mid + Vector3.up * 0.4f, "Хе-хе.", c.color); for (int i = 0; i < 4; i++) tail[i] = Point; }
        /// <summary>He has found out.</summary>
        public void Done() { Loose = false; restAt = Time.time + 14f; foreach (var l in lace) if (l != null) l.enabled = false; }

        void LateUpdate()
        {
            if (!Loose || Painter == null) return; if (footL == null) { footL = SfUtil.FindDeep(Painter.transform, "Foot.L"); footR = SfUtil.FindDeep(Painter.transform, "Foot.R"); } if (footL == null || footR == null) return; float floor = Painter.transform.position.y + 0.012f;
            for (int i = 0; i < 4; i++)
            {   // each end drags behind the shoe like a tail
                Vector3 a = (i < 2 ? footL : footR).position + Painter.transform.forward * 0.10f; Vector3 side = Painter.transform.right * (i % 2 == 0 ? -0.20f : 0.20f); a.y = Mathf.Max(floor + 0.05f, a.y);
                Vector3 want = tail[i]; want.y = floor; Vector3 d = want - a; d.y = 0f; if (d.magnitude > 0.30f) want = a + d.normalized * 0.30f; want = Vector3.Lerp(want, a + side - Painter.transform.forward * 0.10f, Time.deltaTime * 2.5f); want.y = floor; tail[i] = want; lace[i].enabled = true;
                for (int k = 0; k < 7; k++) { float t = k / 6f; Vector3 p = Vector3.Lerp(a, want, t); p.y = Mathf.Lerp(a.y, floor, Mathf.Clamp01(t * 2.4f)); p += Vector3.Cross(Vector3.up, d.normalized) * 0.03f * Mathf.Sin(t * 7f + i); lace[i].SetPosition(k, p); }
            }
        }
        public override void ResetForRound(bool full) { Done(); restAt = 0f; By = null; }
    }

    /// <summary>Between his feet while he is on his way somewhere.</summary>
    public class ToyLegs : CatToy
    {
        void Awake() { reach = 1.0f; up = 0.5f; down = 0.5f; }
        public override string Verb => "Под ноги!";
        public override string Clip => "Nudge";
        public override CatTouch Touch => CatTouch.None;
        public override float Lock => 0.2f;
        public override Vector3 Point => Painter != null ? Painter.transform.position + Painter.transform.forward * 0.35f + Vector3.up * 0.12f : transform.position;
        public override bool CanUse(PlayerCat c) => MicroPranks.Open(Micro.Underfoot) && Painter != null && Painter.Teasable && !CatsHouse.Hunts(Thing.Roller) && Painter.Speed > 1.3f && c.Grounded && c.Free && MicroPranks.Instance.Fresh(Micro.Underfoot);
        public override void Use(PlayerCat c)
        {   // the cat shoots through between the boots
            Vector3 through = Painter.transform.position - c.transform.position; through.y = 0f; c.Push((through.sqrMagnitude > 0.01f ? through.normalized : c.transform.forward) * 6.5f); Painter.Underfoot(c);
        }
    }

    /// <summary>A tail under his nose, when the nose is low enough.</summary>
    public class ToyNose : CatToy
    {
        void Awake() { reach = 1.05f; up = 1.25f; down = 0.4f; }
        public override string Verb => "Хвостом под нос";
        public override string Clip => "TailFlick";
        public override int Frame => 8;
        public override float Pace => 1.2f;
        public override float Lock => 0.55f;
        public override CatTouch Touch => CatTouch.None;
        public override bool Backwards => true;
        public override Vector3 Point => Painter != null ? Painter.body.Head.position + Painter.transform.forward * 0.12f : transform.position;
        public override bool CanUse(PlayerCat c) => MicroPranks.Open(Micro.Sneeze) && Painter != null && Painter.NoseDown(c) && c.Grounded;
        public override void Use(PlayerCat c) => Painter.Sneezes(c);
    }

    /// <summary>His tea. A paw in it now, a fountain later.</summary>
    public class ToyTea : CatToy
    {
        Transform mug; Vector3 mugAt; Quaternion mugTurn; Renderer tea; Material skin; public bool Dipped { get; private set; } public PlayerCat By { get; private set; } public float DippedAt { get; private set; } public Transform Mug => mug; bool held; Vector3 small = Vector3.one;
        public void Make(MicroKit kit)
        {
            reach = 0.85f; up = 0.75f; down = 0.5f; transform.position = MicroPranks.Spot(CatsConfig.I.teaAt, 0.26f); transform.rotation = Quaternion.Euler(0f, 14f, 0f); Mischief.Spawn(kit.crate, transform, "Crate"); mug = Mischief.Spawn(kit.mug, transform, "Mug").transform; mug.localPosition = new Vector3(0.02f, 0.306f, 0.01f); mug.localScale *= 1.7f; small = mug.localScale; mugAt = mug.position; mugTurn = mug.rotation;
            var b = SfUtil.RendererBounds(mug.gameObject); var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "TeaTop"; g.transform.SetParent(mug, true); g.transform.position = new Vector3(mug.position.x, b.max.y - b.size.y * 0.16f, mug.position.z); g.transform.localScale = Vector3.one; float s = Mathf.Min(b.size.x, b.size.z) * 0.62f; var l = mug.lossyScale; g.transform.localScale = new Vector3(s / l.x, 0.002f / l.y, s / l.z);
            tea = g.GetComponent<Renderer>(); skin = new Material(kit.toon); skin.SetTexture("_BaseMap", null); skin.SetColor("_BaseColor", new Color(0.62f, 0.30f, 0.12f)); skin.SetFloat("_OutlineWidth", 0f); skin.SetFloat("_VertexAO", 0f); tea.sharedMaterial = skin; tea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void OnDestroy() { if (skin != null) Destroy(skin); }
        public override string Verb => "Лапу в его чай";
        public override string Clip => "PawDip";
        public override int Frame => 10;
        public override float Pace => 1.35f;
        public override float Lock => 0.6f;
        public override Vector3 Point => mugAt + Vector3.up * 0.10f;
        public override bool CanUse(PlayerCat c) => MicroPranks.Open(Micro.Tea) && !Dipped && !held;
        public override void Use(PlayerCat c) { Dipped = true; By = c; DippedAt = Time.time; DemoSound.Play("Tea_Dip", Point); MischiefFx.PlayAt("tea_dip", Point); CatsBus.Say(c.Mid + Vector3.up * 0.4f, "Буль.", c.color); }
        /// <summary>In his hand, after the pose of this frame is final.</summary>
        public void Hold(Vector3 at, Quaternion turn) { if (!held) { held = true; mug.localScale = small * 1.3f; } mug.SetPositionAndRotation(at - turn * Vector3.up * 0.06f, turn); }
        public void PutBack() { held = false; if (mug == null) return; mug.SetPositionAndRotation(mugAt, mugTurn); mug.localScale = small; }
        public void Drunk() { Dipped = false; By = null; }
        public override void ResetForRound(bool full) { PutBack(); Drunk(); bool on = MicroPranks.Open(Micro.Tea); foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
    }

    /// <summary>His radio plays his song. After a paw it plays the cats' version of it. He switches it back; they switch it over; the third time he takes the batteries out.</summary>
    public class ToyRadio : CatToy
    {
        Transform box; Vector3 at; float askAt; public bool Remix { get; private set; } public bool Dead { get; private set; } public int Rounds { get; private set; } public PlayerCat By { get; private set; } int fx;
        public void Make(MicroKit kit) { reach = 0.95f; up = 0.8f; down = 0.5f; transform.position = MicroPranks.Spot(CatsConfig.I.radioAt, 0.26f); transform.rotation = Quaternion.Euler(0f, 160f, 0f); Mischief.Spawn(kit.crate, transform, "Crate"); box = Mischief.Spawn(kit.radio, transform, "Radio").transform; box.localPosition = Vector3.up * 0.305f; box.localScale *= 1.25f; at = box.localPosition; }
        public override string Verb => "Поставить кошачий ремикс";
        public override Vector3 Point => transform.position + Vector3.up * 0.42f;
        public override bool CanUse(PlayerCat c) => MicroPranks.Open(Micro.Radio) && !Remix && !Dead && Painter != null && !(Painter.State == PainterState.Teased && Painter.Act == Micro.Radio);
        public override void Use(PlayerCat c) { Remix = true; By = c; Rounds++; DemoSound.Play("Radio_Click", Point); if (fx == 0) fx = MischiefFx.Play("radio_meow", box, Vector3.up * 0.34f); }
        public void Off(bool forGood) { Remix = false; Dead |= forGood; DemoSound.Play("Radio_Click", Point, 1f, 0.85f); MischiefFx.Stop(fx); fx = 0; }
        void Update()
        {
            if (box == null || !MicroPranks.Open(Micro.Radio) || Dead || MatchStateController.Instance == null || !MatchStateController.Instance.IsPlaying) { if (box != null) box.localPosition = at; return; }
            DemoSound.Loop(Remix ? "Radio_Cats" : "Radio_His", Point, Remix ? 0.95f : 0.22f); float beat = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 2.2f)); box.localPosition = at + Vector3.up * (Remix ? 0.035f * beat : 0f); box.localRotation = Quaternion.Euler(0f, 0f, Remix ? 5f * Mathf.Sin(Time.time * Mathf.PI * 2.2f) : 0f);
            if (Remix && Time.time > askAt && Painter != null && Painter.Teasable) { askAt = Time.time + 0.4f; Painter.RadioCalls(this); }
        }
        public override void ResetForRound(bool full) { MischiefFx.Stop(fx); fx = 0; Remix = Dead = false; Rounds = 0; By = null; bool on = MicroPranks.Open(Micro.Radio); foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
    }

    /// <summary>A box with a cat in it. It stands still when he looks and is somewhere else when he looks again. Three times; the fourth time he lifts it.</summary>
    public class ToyCarton : CatToy
    {
        Transform look; Vector3 home; Quaternion homeTurn; public PlayerCat In { get; private set; } float since, seenMoving, slideAt, wob; Vector3 lookedAt; bool watched, armed; public int Noticed { get; private set; } bool gone; Vector3 fly; float flyT = -1f;
        public void Make(MicroKit kit) { reach = 0.95f; up = 0.6f; down = 0.5f; transform.position = MicroPranks.Spot(CatsConfig.I.cartonAt, 0.36f); transform.rotation = Quaternion.Euler(0f, 200f, 0f); home = transform.position; homeTurn = transform.rotation; look = Mischief.Spawn(kit.carton, transform, "Carton").transform; }
        public override string Verb => "Залезть в коробку";
        public override string Clip => "Nudge";
        public override CatTouch Touch => CatTouch.None;
        public override Vector3 Point => transform.position + Vector3.up * 0.22f;
        public override bool CanUse(PlayerCat c) => MicroPranks.Open(Micro.Carton) && In == null && !gone && flyT < 0f && c.Free && c.Paw.Loot == null && !(Painter != null && Painter.Target == c && Painter.senses.CanSee(c, true));
        public override void Use(PlayerCat c) { In = c; since = Time.time; seenMoving = 0f; lookedAt = transform.position; watched = armed = false; c.Teleport(transform.position + Vector3.up * 0.02f, transform.rotation); c.Boxed = true; c.Show(false); DemoSound.Play("Box_Slide", Point); CatsBus.Say(Point + Vector3.up * 0.45f, "Я коробка.", c.color); }
        public void Leave(bool thrown)
        {
            var c = In; In = null; if (c == null) return; c.Boxed = false; c.Show(true); if (c.State == PestState.Active && !c.Riding) { c.Teleport(transform.position + Vector3.up * 0.03f, transform.rotation); c.Zoom(); }
            if (!thrown) return; flyT = 0f; fly = -transform.forward * 1.4f + Vector3.up * 3.4f;
        }
        /// <summary>He has a good look at it.</summary>
        public void Lifted() { gone = true; Leave(true); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || look == null) return;
            if (flyT >= 0f) { flyT += dt; fly += Vector3.down * 9f * dt; transform.position += fly * dt; look.Rotate(330f * dt, 40f * dt, 0f, Space.Self); if (transform.position.y < home.y && fly.y < 0f || flyT > 2f) { flyT = -1f; look.localRotation = Quaternion.identity; transform.position = gone ? new Vector3(transform.position.x, home.y, transform.position.z) : MicroPranks.Spot(new Vector3(transform.position.x, home.y, transform.position.z), 0.3f); if (gone) look.localScale = new Vector3(1.15f, 0.12f, 1.15f); DemoSound.Play("Box_Crush", transform.position, 0.6f); } return; }
            var c = In; if (c == null) return; if (!c.Boxed || c.State != PestState.Active) { In = null; c.Boxed = false; c.Show(c.State != PestState.InAppliance); return; }
            if (MatchStateController.Instance == null || !MatchStateController.Instance.IsPlaying) { Leave(false); return; } if (c.Tumbling) { Leave(true); return; }                 // the bell, or a puff of the spray bottle
            if (Time.time - since > 0.45f && (c.Cmd.usePressed || c.Cmd.jump || c.Cmd.pawPressed)) { Leave(true); return; }
            float v = c.Velocity.magnitude; transform.SetPositionAndRotation(c.transform.position, Quaternion.RotateTowards(transform.rotation, c.transform.rotation, 420f * dt)); wob += v * dt * 9f; look.localPosition = Vector3.up * (v > 0.3f ? 0.05f + 0.035f * Mathf.Abs(Mathf.Sin(wob)) : 0f); look.localRotation = Quaternion.Euler(0f, 0f, v > 0.3f ? 4f * Mathf.Sin(wob) : 0f); if (v > 0.4f && Time.time > slideAt) { slideAt = Time.time + 0.34f; DemoSound.Play("Box_Slide", Point, 0.7f); }
            var p = Painter; if (p == null) return; bool sees = p.Teasable && p.senses.LooksAt(c); if (sees && v > 0.55f) seenMoving += dt; else seenMoving = Mathf.Max(0f, seenMoving - dt * 0.5f);
            if (seenMoving > 0.38f) { CatsBus.Say(p.HeadPoint + Vector3.up * 0.7f, "КОРОБКА?!", new Color(0.94f, 0.56f, 0.47f)); Leave(true); p.BoxCaught(c); return; }
            if (!sees && (transform.position - lookedAt).magnitude > 1.1f) armed = true; if (sees && !watched && armed && v < 0.4f) { armed = false; lookedAt = transform.position; Noticed++; p.BoxMoved(this, c); } if (sees && !armed) lookedAt = transform.position; watched = sees;
        }
        public override void ResetForRound(bool full) { Leave(false); gone = false; flyT = -1f; Noticed = 0; if (look == null) return; look.localScale = Vector3.one; look.localPosition = Vector3.zero; look.localRotation = Quaternion.identity; transform.SetPositionAndRotation(home, homeTurn); bool on = MicroPranks.Open(Micro.Carton); foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
    }

    /// <summary>A sheet of bubble wrap from his new lamp. Paws pop it, he comes to stop that, and then it gets him too.</summary>
    public class BubbleWrap : MonoBehaviour, IRoundResettable
    {
        const int NX = 13, NZ = 9; const float Step = 0.115f, Rad = 0.047f; Mesh mesh; Vector3[] v; Vector3[] rest; readonly bool[] popped = new bool[NX * NZ]; int per, fresh; float last; Material skin; Renderer r;
        public int Popped { get; private set; } public PlayerCat By { get; private set; } public Vector3 Middle => transform.position; public bool Spent => Popped > NX * NZ * 0.8f;
        /// <summary>Pops since he last had enough of it.</summary>
        public int Fresh => fresh;
        public void Make(MicroKit kit)
        {
            transform.position = MicroPranks.Spot(CatsConfig.I.wrapAt, 0.6f) + Vector3.up * 0.006f; transform.rotation = Quaternion.Euler(0f, 8f, 0f); var vs = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); const int S = 8; per = 1 + S * 2;
            for (int z = 0; z < NZ; z++) for (int x = 0; x < NX; x++)
            {
                Vector3 c = new Vector3((x - (NX - 1) * 0.5f + (z % 2) * 0.5f - 0.25f) * Step, 0.004f, (z - (NZ - 1) * 0.5f) * Step); int b = vs.Count; vs.Add(c + Vector3.up * 0.036f); ns.Add(Vector3.up); uv.Add(Vector2.zero);
                for (int ring = 0; ring < 2; ring++) for (int i = 0; i < S; i++) { float a = i * Mathf.PI * 2f / S; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); vs.Add(c + d * (ring == 0 ? Rad * 0.72f : Rad) + Vector3.up * (ring == 0 ? 0.027f : 0f)); ns.Add((d * (ring == 0 ? 0.7f : 1.4f) + Vector3.up).normalized); uv.Add(Vector2.zero); }
                for (int i = 0; i < S; i++) { int j = (i + 1) % S; tr.AddRange(new[] { b, b + 1 + j, b + 1 + i, b + 1 + i, b + 1 + j, b + 1 + S + i, b + 1 + j, b + 1 + S + j, b + 1 + S + i }); }
            }
            int f = vs.Count; float w = NX * Step * 0.5f + 0.03f, h = NZ * Step * 0.5f + 0.03f; foreach (var c in new[] { new Vector3(-w, 0f, -h), new Vector3(-w, 0f, h), new Vector3(w, 0f, h), new Vector3(w, 0f, -h) }) { vs.Add(c + Vector3.up * 0.002f); ns.Add(Vector3.up); uv.Add(Vector2.zero); } tr.AddRange(new[] { f, f + 1, f + 2, f, f + 2, f + 3 });
            v = vs.ToArray(); rest = vs.ToArray(); mesh = new Mesh { name = "BubbleWrap", vertices = v, normals = ns.ToArray(), uv = uv.ToArray(), triangles = tr.ToArray() }; mesh.MarkDynamic(); mesh.RecalculateBounds(); gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; r = gameObject.AddComponent<MeshRenderer>();
            skin = new Material(kit.toon); skin.SetTexture("_BaseMap", null); skin.SetColor("_BaseColor", new Color(0.70f, 0.86f, 0.92f)); skin.SetFloat("_OutlineWidth", 0f); skin.SetFloat("_VertexAO", 0f); skin.SetFloat("_SpecStrength", 0.9f); skin.SetFloat("_Gloss", 60f); r.sharedMaterial = skin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Start() => MatchStateController.Instance?.RegisterResettable(this);
        void OnDestroy() { if (mesh != null) Destroy(mesh); if (skin != null) Destroy(skin); }
        Vector3 Cell(int i) => transform.TransformPoint(new Vector3(rest[i * per].x, 0f, rest[i * per].z));

        void Flat(int i) { popped[i] = true; Popped++; for (int k = 0; k <= 8; k++) { var q = rest[i * per + k]; q.y = k == 0 ? 0.004f : 0.011f; v[i * per + k] = q; } mesh.vertices = v; }
        /// <summary>The nearest whole bubble within r. True = it popped.</summary>
        public bool Pop(Vector3 at, float r2, float volume = 1f)
        {
            int best = -1; float bd = r2 * r2; for (int i = 0; i < popped.Length; i++) if (!popped[i]) { Vector3 d = Cell(i) - at; d.y = 0f; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = i; } }
            if (best < 0) return false; Vector3 c = Cell(best); Flat(best); DemoSound.Play("Bubble_Pop", c, volume, Random.Range(0.9f, 1.18f)); MischiefFx.PlayAt("bubble", c + Vector3.up * 0.05f); return true;
        }
        void Update()
        {
            if (mesh == null || !MicroPranks.Open(Micro.Wrap) || !MatchStateController.Instance.IsPlaying || Time.time - last < 0.055f) return; var p = CatsRound.Instance.painter;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || !c.Grounded || c.Velocity.magnitude < 0.5f || Mathf.Abs(c.transform.position.y - transform.position.y) > 0.2f) continue; Vector3 paw = c.Motion.Paw(Random.value < 0.5f); if (Random.value < 0.5f) paw = c.transform.position - c.transform.forward * 0.12f;
                if (!Pop(paw, 0.13f)) continue; last = Time.time; By = c; fresh++; if (fresh > 9 && p.Teasable && (p.transform.position - transform.position).magnitude < 11f) { p.WrapCalls(this); fresh = 0; } break;
            }
        }
        public void ResetForRound(bool full) { if (mesh == null) return; System.Array.Clear(popped, 0, popped.Length); Popped = fresh = 0; System.Array.Copy(rest, v, v.Length); mesh.vertices = v; By = null; r.enabled = MicroPranks.Open(Micro.Wrap); }
    }
}
