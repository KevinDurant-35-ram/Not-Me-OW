using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    /// <summary>Wardrobe and stores of the seven clips of 23 December (n6..n9, na..nc): hats, a Christmas tree, paper snow, evidence, a lamp for questions. Nothing of it is in the game. Pictures: Tools/Shorts/props_seven.py.</summary>
    public static partial class ShortsStudio
    {
        static readonly Set StudyW = new Set(7.2f, 3.04f, 2.45f, 90f), Kids = new Set(-3.35f, 3.05f, 2.65f, 270f), Laundry = new Set(5.0f, 0f, -4.35f, 0f), Hall = new Set(-3f, 0f, -1.4f, 90f), Bedroom = new Set(-7.6f, 3.05f, 2.6f, 90f), KitchenS = new Set(6.15f, 0f, 1.75f, -44f);
        static GameObject Group(string n, Vector3 at = default, float yaw = 0f) { var g = new GameObject(n); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); props.Add(g); return g; }
        static GameObject Form(Mesh mesh, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null) { var g = new GameObject("Form"); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m; if (parent != null) g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = size; props.Add(g); return g; }
        static Mesh cone; static Mesh Cone()
        {
            if (cone != null) return cone; const int N = 20; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var q = (d + Vector3.up * 0.5f).normalized; v.Add(d * 0.5f); n.Add(q); u.Add(new Vector2(i / (float)N, 0f)); v.Add(Vector3.up); n.Add(q); u.Add(new Vector2(i / (float)N, 1f)); if (i < N) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2 }); } }
            int c = v.Count; v.Add(Vector3.zero); n.Add(Vector3.down); u.Add(Vector2.zero); for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f)); n.Add(Vector3.down); u.Add(Vector2.zero); if (i < N) t.AddRange(new[] { c, c + 1 + i, c + 2 + i }); }
            cone = new Mesh { vertices = v.ToArray(), normals = n.ToArray(), uv = u.ToArray(), triangles = t.ToArray() }; return cone;
        }
        /// <summary>Two-sided flat triangle, point down: a flag of bunting, a paper ear.</summary>
        static Mesh flag; static Mesh Flag() => flag ??= new Mesh { vertices = new[] { V(-0.5f, 0f, 0f), V(0.5f, 0f, 0f), V(0f, -1f, 0f), V(-0.5f, 0f, 0f), V(0.5f, 0f, 0f), V(0f, -1f, 0f) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward }, uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f) }, triangles = new[] { 0, 1, 2, 3, 5, 4 } };
        static Material Glow(Color c) => Flat(null, c, false);
        static Texture2D Look(string name) => UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Look/" + name + ".png");
        static readonly Color Red = new Color(0.72f, 0.12f, 0.11f), Snowy = new Color(0.95f, 0.93f, 0.88f), Gold = new Color(1f, 0.80f, 0.30f);

        // ------------------------------------------------------------------ to wear
        static GameObject SantaHat(Puppet p) { var g = Group("SantaHat"); var r = Toon(Red); var w = Toon(Snowy); Form(Cone(), g.transform, V(0f, 0f, 0f), V(0.17f, 0.17f, 0.17f), r, Quaternion.Euler(0f, 0f, -14f)); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f; Prim(PrimitiveType.Sphere, g.transform, V(0.078f * Mathf.Cos(a), 0.008f, 0.078f * Mathf.Sin(a)), Vector3.one * 0.056f, w); } Prim(PrimitiveType.Sphere, g.transform, V(0.045f, 0.170f, 0f), Vector3.one * 0.058f, w); p.Put(g.transform, V(0f, 0.138f, -0.012f), Quaternion.Euler(-6f, 0f, 0f)); return g; }
        static GameObject PartyHat(Puppet p, Color a, Color b, Vector3 at, float size = 1f) { var g = Group("PartyHat"); Form(Cone(), g.transform, Vector3.zero, V(0.13f, 0.20f, 0.13f) * size, Toon(a)); for (int i = 0; i < 7; i++) { float h = 0.03f + i * 0.022f, k = 0.065f * (1f - h / 0.20f), q = i * 2.4f; Prim(PrimitiveType.Sphere, g.transform, V(k * Mathf.Cos(q), h, k * Mathf.Sin(q)) * size, Vector3.one * 0.024f * size, Toon(b)); } Prim(PrimitiveType.Sphere, g.transform, V(0f, 0.20f, 0f) * size, Vector3.one * 0.045f * size, Toon(b)); p.Put(g.transform, at, Quaternion.Euler(-4f, 0f, 7f)); return g; }
        /// <summary>Ears cut out of his own wallpaper.</summary>
        static GameObject PaperEars(Puppet p) { var g = Group("PaperEars"); var m = Toon(new Color(1.9f, 1.9f, 1.9f), Look("T_Kids_Fresh")); m.SetTextureScale("_BaseMap", new Vector2(0.16f, 0.12f)); var pink = Toon(new Color(0.86f, 0.52f, 0.50f)); foreach (int s in new[] { -1, 1 }) { Form(Flag(), g.transform, V(0.17f * s, 0f, 0f), V(0.25f, -0.32f, 1f), m, Quaternion.Euler(0f, 0f, -14f * s)); Form(Flag(), g.transform, V(0.17f * s, 0.015f, 0.010f), V(0.13f, -0.20f, 1f), pink, Quaternion.Euler(0f, 0f, -14f * s)); } p.Put(g.transform, V(0f, 0.36f, 0.05f), Quaternion.identity); return g; }

        // ------------------------------------------------------------------ to stand on the floor
        static GameObject Tree(Vector3 at, float size = 1f)
        {
            var g = Group("Tree", at); var a = Toon(new Color(0.07f, 0.21f, 0.14f)); var b = Toon(new Color(0.09f, 0.26f, 0.17f)); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 0.12f, 0f), V(0.14f, 0.12f, 0.14f), Toon(new Color(0.36f, 0.23f, 0.15f)));
            for (int i = 0; i < 4; i++) Form(Cone(), g.transform, V(0f, 0.20f + i * 0.36f, 0f), V(1.15f - 0.24f * i, 0.62f, 1.15f - 0.24f * i), i % 2 == 0 ? a : b); var c = new[] { new Color(1f, 0.34f, 0.24f), Gold, new Color(0.45f, 0.85f, 1f), new Color(1f, 0.6f, 0.85f) };
            for (int i = 0; i < 34; i++) { int k = i % 4; float w = i * 2.399f, h = (i * 0.37f % 1f) * 0.40f, r = (1.15f - 0.24f * k) * 0.5f * (1f - h / 0.62f) + 0.012f; Prim(PrimitiveType.Sphere, g.transform, V(r * Mathf.Cos(w), 0.22f + k * 0.36f + h, r * Mathf.Sin(w)), Vector3.one * (i % 3 == 0 ? 0.075f : 0.045f), i % 3 == 0 ? Toon(i % 2 == 0 ? Red : new Color(0.86f, 0.62f, 0.22f)) : Glow(c[i % 4] * 1.5f)); }
            Prim(PrimitiveType.Quad, g.transform, V(0f, 1.98f, 0.02f), Vector3.one * 0.42f, Flat(Pic("fx/star_0.png"), Gold * 1.3f), Quaternion.Euler(0f, -90f, 0f)); g.transform.localScale = Vector3.one * size; return g;
        }
        static GameObject Gift(Vector3 at, float yaw, Vector3 size, Color a, Color b) { var g = Group("Gift", at, yaw); Prim(PrimitiveType.Cube, g.transform, V(0f, size.y * 0.5f, 0f), size, Toon(a)); var m = Toon(b); Prim(PrimitiveType.Cube, g.transform, V(0f, size.y * 0.5f, 0f), V(size.x * 0.18f, size.y * 1.03f, size.z * 1.03f), m); Prim(PrimitiveType.Cube, g.transform, V(0f, size.y * 0.5f, 0f), V(size.x * 1.03f, size.y * 1.03f, size.z * 0.18f), m); foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Sphere, g.transform, V(0.05f * s, size.y + 0.03f, 0f), V(0.11f, 0.06f, 0.05f), m, Quaternion.Euler(0f, 0f, 24f * s)); return g; }
        static GameObject Bowl(Vector3 at, float yaw) { var g = Group("Bowl", at, yaw); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 0.045f, 0f), V(0.30f, 0.045f, 0.30f), Toon(Red)); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 0.086f, 0f), V(0.25f, 0.006f, 0.25f), Toon(new Color(0.30f, 0.16f, 0.12f))); for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.026f * Mathf.Sqrt(i); Prim(PrimitiveType.Sphere, g.transform, V(r * Mathf.Cos(a), 0.10f + 0.008f * (i % 3), r * Mathf.Sin(a)), V(0.045f, 0.03f, 0.045f), Toon(new Color(0.72f, 0.45f, 0.22f))); } Prim(PrimitiveType.Quad, g.transform, V(0f, 0.047f, 0.153f), V(0.17f, 0.055f, 1f), Flat(Pic("seven/kitty.png"), Color.white), Quaternion.Euler(0f, 180f, 0f)); return g; }
        /// <summary>A sheet with a picture; both sides face the camera if you turn it.</summary>
        static GameObject Card(string pic, float w, float h) { var g = Prim(PrimitiveType.Quad, null, V(0f, -20f, 0f), V(w, h, 1f), Flat(Pic("seven/" + pic + ".png"), new Color(0.96f, 0.95f, 0.93f))); g.name = "Card"; g.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cull", 0f); return g; }
        static void Show(GameObject card, Texture2D t) => card.GetComponent<Renderer>().sharedMaterial.SetTexture("_BaseMap", t);
        /// <summary>Something hangs in front of the lens: right, up, forward in metres.</summary>
        static void InLens(Transform t, float x, float y, float z, float roll = 0f, float tilt = 0f, float yaw = 0f) { t.position = cam.transform.TransformPoint(V(x, y, z)); t.rotation = cam.transform.rotation * Quaternion.Euler(tilt, yaw, roll); }
        /// <summary>A white mitten out of a red sleeve, fingers up the local y.</summary>
        static GameObject SantaHand() { var g = Group("SantaHand"); var w = Toon(new Color(0.93f, 0.92f, 0.90f)); var r = Toon(Red); var s = Toon(Snowy); Prim(PrimitiveType.Sphere, g.transform, V(0f, 0f, 0f), V(0.13f, 0.15f, 0.08f), w); for (int i = 0; i < 4; i++) Prim(PrimitiveType.Capsule, g.transform, V(-0.045f + i * 0.030f, 0.085f - 0.006f * Mathf.Abs(i - 1.5f), 0.004f), V(0.034f, 0.046f, 0.036f), w, Quaternion.Euler(8f, 0f, 6f - 4f * i)); Prim(PrimitiveType.Capsule, g.transform, V(-0.075f, 0.018f, -0.012f), V(0.038f, 0.048f, 0.038f), w, Quaternion.Euler(0f, 0f, 48f)); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f; Prim(PrimitiveType.Sphere, g.transform, V(0.062f * Mathf.Cos(a), -0.095f, 0.055f * Mathf.Sin(a)), Vector3.one * 0.072f, s); } Prim(PrimitiveType.Cylinder, g.transform, V(0f, -0.33f, 0f), V(0.145f, 0.22f, 0.13f), r); return g; }
        static GameObject Magnifier() { var g = Group("Magnifier"); Form(Ring(0.155f, 0.017f), g.transform, Vector3.zero, Vector3.one, Toon(new Color(0.80f, 0.60f, 0.26f)), Quaternion.Euler(90f, 0f, 0f)); Prim(PrimitiveType.Cylinder, g.transform, V(0f, -0.27f, 0f), V(0.034f, 0.115f, 0.034f), Toon(new Color(0.36f, 0.20f, 0.13f))); Prim(PrimitiveType.Sphere, g.transform, Vector3.zero, V(0.30f, 0.30f, 0.004f), Flat(null, new Color(0.75f, 0.92f, 1f, 0.13f))); return g; }
        static GameObject Phone() { var g = Group("Phone"); var m = Toon(new Color(0.70f, 0.13f, 0.12f)); Prim(PrimitiveType.Capsule, g.transform, Vector3.zero, V(0.038f, 0.085f, 0.038f), m); foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cylinder, g.transform, V(-0.022f, 0.072f * s, 0f), V(0.068f, 0.022f, 0.068f), m, Quaternion.Euler(0f, 0f, 90f)); return g; }
        static GameObject Tissue() { var g = Group("Tissue"); var m = Toon(Snowy); Prim(PrimitiveType.Cube, g.transform, Vector3.zero, V(0.20f, 0.20f, 0.012f), m, Quaternion.Euler(0f, 0f, 9f)); Prim(PrimitiveType.Cube, g.transform, V(0.02f, -0.01f, 0.012f), V(0.18f, 0.18f, 0.012f), m, Quaternion.Euler(0f, 14f, -22f)); return g; }
        /// <summary>A lamp on a wire with a hard cone of light. Returns the light; the shade is its parent's child.</summary>
        static Light HangingLamp(Vector3 at, float power, float angle = 74f) { var g = Group("Lamp", at); Form(Cone(), g.transform, V(0f, 0f, 0f), V(0.40f, 0.20f, 0.40f), Toon(new Color(0.16f, 0.24f, 0.22f))); Prim(PrimitiveType.Sphere, g.transform, V(0f, 0.01f, 0f), Vector3.one * 0.10f, Glow(new Color(1f, 0.90f, 0.62f) * 2f)); Prim(PrimitiveType.Cylinder, g.transform, V(0f, 1.2f, 0f), V(0.012f, 1.1f, 0.012f), Toon(new Color(0.08f, 0.08f, 0.08f))); var l = new GameObject("Beam").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = V(0f, -0.02f, 0f); l.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.55f; l.range = 6f; l.intensity = power; l.color = new Color(1f, 0.87f, 0.62f); l.shadows = LightShadows.Soft; return l; }
        /// <summary>A string of flags cut from wallpaper.</summary>
        static GameObject Bunting(Vector3 a, Vector3 b, int n, string tex, float sag = 0.25f, float size = 0.26f) { var g = Group("Bunting"); var m = Toon(new Color(2.4f, 2.4f, 2.4f), Look(tex)); m.SetTextureScale("_BaseMap", new Vector2(0.22f, 0.15f)); m.SetTextureOffset("_BaseMap", new Vector2(0.07f, 0.665f)); var line = Toon(Snowy); Vector3 P_(float k) => Vector3.Lerp(a, b, k) + Vector3.down * sag * 4f * k * (1f - k); var face = Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up)); for (int i = 0; i < n; i++) { float k = (i + 0.5f) / n; var f = Form(Flag(), g.transform, P_(k), V(size, size * 1.15f, 1f), m, face * Quaternion.Euler(0f, 0f, (i % 3 - 1) * 5f)); f.name = "Flag" + i; Vector3 p0 = P_(i / (float)n), p1 = P_((i + 1f) / n); Prim(PrimitiveType.Cylinder, g.transform, (p0 + p1) * 0.5f, V(0.012f, (p1 - p0).magnitude * 0.5f, 0.012f), line, Quaternion.FromToRotation(Vector3.up, p1 - p0)); } return g; }

        // ------------------------------------------------------------------ paper in the air
        class Bit { public Transform t; public Vector3 p, v, spin; public float phase; }
        static readonly List<Bit> bits = new List<Bit>();
        static void Sweep() { foreach (var b in bits) if (b.t != null) b.t.gameObject.SetActive(false); bits.Clear(); }
        static void Scraps(int n, Func<int, Vector3> at, Func<int, Vector3> speed, Func<int, Color> col, float size = 0.055f) { for (int i = 0; i < n; i++) { var g = Prim(PrimitiveType.Cube, null, at(i), V(size * (0.7f + 0.6f * Mathf.Repeat(i * 0.37f, 1f)), 0.004f, size * (0.6f + 0.7f * Mathf.Repeat(i * 0.61f, 1f))), Toon(col(i))); bits.Add(new Bit { t = g.transform, p = at(i), v = speed(i), spin = V(200f * Mathf.Sin(i * 3.1f), 160f, 240f * Mathf.Cos(i * 1.7f)), phase = i * 1.3f }); } }
        /// <summary>g = how fast it wants to fall, m/s; it flutters on the way.</summary>
        static void Flutter(float g = 0.55f, float floor = 0.02f, float drag = 3.2f) { float dt = 1f / Fps; foreach (var b in bits) { if (b.p.y <= floor) continue; b.v = Vector3.Lerp(b.v, Vector3.down * g, 1f - Mathf.Exp(-drag * dt)); b.p += (b.v + V(0.35f * Mathf.Sin(FilmT * 3.1f + b.phase), 0f, 0.35f * Mathf.Cos(FilmT * 2.6f + b.phase))) * dt; if (b.p.y < floor) b.p.y = floor; b.t.position = b.p; b.t.rotation = b.p.y <= floor ? Quaternion.Euler(0f, b.phase * 57f, 0f) : Quaternion.Euler(b.spin * FilmT); } }
        static readonly Color[] Party = { new Color(1f, 0.80f, 0.22f), new Color(0.96f, 0.35f, 0.26f), new Color(0.40f, 0.86f, 0.72f), new Color(1f, 0.56f, 0.75f), new Color(0.95f, 0.93f, 0.88f), new Color(0.45f, 0.62f, 0.95f) };

        // ------------------------------------------------------------------ acting that several clips share
        /// <summary>Two cartoon streams of tears.</summary>
        static void Sob(Puppet p, float t, float from, float to, float size = 0.10f, float gap = 0.10f) { if (Tick(t, from, to, gap, out int s)) { float sd = s % 2 == 0 ? 1f : -1f; float w = p.man ? 0.15f : 0.10f; Ink("sweat", () => p.head.position + cam.transform.right * (w * sd) + Vector3.up * (p.man ? 0.10f : 0.05f) - cam.transform.forward * 0.12f, size, 0.5f, cam.transform.right * (0.75f * sd) + Vector3.up * 0.35f, 0f, -40f * sd); if (s % 2 == 0) p.Kick("squash", -1.6f); } }
        /// <summary>Cartoon eyes shine k times brighter (cats in a dark room).</summary>
        static void EyeShine(Puppet p, float k) { var done = new HashSet<Material>(); foreach (var r in p.head.GetComponentsInChildren<Renderer>(true)) if (r.transform.parent != null && r.transform.parent.name.StartsWith("Eye") && done.Add(r.sharedMaterial)) { var c = r.sharedMaterial.GetColor("_BaseColor"); if (c.maxColorComponent > 0.5f) r.sharedMaterial.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a)); } }
        /// <summary>Eyes that stay bright under the veil: they are drawn after it. The returned action puts the old eyes back.</summary>
        static Action EyeGlow(params Puppet[] ps)
        {
            var old = new List<(Renderer r, Material m)>(); foreach (var p in ps) foreach (var r in p.head.GetComponentsInChildren<Renderer>(true))
            {
                string q = r.transform.parent == null ? "" : r.transform.parent.name; if (!q.StartsWith("Eye") && q != "Pupil") continue; var c = r.sharedMaterial.GetColor("_BaseColor"); bool light = c.maxColorComponent > 0.5f; c.a = 1f; old.Add((r, r.sharedMaterial)); var m = Flat(null, c); m.renderQueue = q == "Pupil" ? light ? 3203 : 3202 : light ? 3201 : 3200; r.sharedMaterial = m;
            }
            return () => { foreach (var (r, m) in old) if (r != null) r.sharedMaterial = m; };
        }
        /// <summary>Loose sheets of wallpaper that drift between the lens and the actors are not filmed.</summary>
        static void NoSheets(Set s, float back = -0.75f)
        {
            var box = new Bounds(s.W(0f, 1.2f, (back + 2.4f) * 0.5f), Vector3.zero); foreach (int x in new[] { -1, 1 }) { box.Encapsulate(s.W(1.1f * x, 0.10f, back)); box.Encapsulate(s.W(1.1f * x, 2.6f, 2.4f)); }
            foreach (var r in Wreckage.Instance.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Paper") r.enabled = !r.bounds.Intersects(box);
        }
        static float Beats(float t, params float[] at) { float k = 0f; foreach (var a in at) if (t >= a) k = Mathf.Max(k, Mathf.Exp(-(t - a) * 7f)); return k; }
        /// <summary>The room goes dark: k = 1 night.</summary>
        static void Night(float k, Color? tint = null, float stops = 2.0f, float edge = 0.5f) { grade.active = vig.active = true; grade.postExposure.Override(-stops * k); grade.colorFilter.Override(Color.Lerp(Color.white, tint ?? new Color(0.62f, 0.76f, 1f), k)); vig.color.Override(Color.black); vig.intensity.Override(Mathf.Lerp(0.22f, edge, k)); }
        static void Day() { grade.postExposure.Override(0f); grade.colorFilter.Override(Color.white); grade.saturation.Override(0f); vig.intensity.Override(0.22f); }
        /// <summary>All light of the house except what a clip brings itself.</summary>
        static readonly Dictionary<Light, float> lit = new Dictionary<Light, float>();
        static void House(float k, params Light[] keep) { foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) { if (keep.Contains(l) || l == fill) continue; if (!lit.ContainsKey(l)) lit[l] = l.intensity; l.intensity = lit[l] * k; } }

        /// <summary>Which way does his hand find the moustache? One try every half second.</summary>
        static IEnumerator Arms()
        {
            Fill(1f); Away(A); Away(B); Lit(Living); Clear(new Bounds(V(-6.6f, 0.6f, 2.2f), V(3.0f, 1.3f, 2.6f)), 3.2f); PutMan(Living, 0f, -0.5f); pP.Cut("m_stand"); yield return Settle(10); int n = 0;
            foreach (var q in new[] { V(-0.17f, -0.13f, 0.17f), V(-0.20f, -0.17f, 0.20f), V(-0.14f, -0.20f, 0.20f), V(-0.24f, -0.10f, 0.16f), V(-0.12f, -0.16f, 0.24f), V(-0.20f, -0.24f, 0.18f) }) { pP.Cut("m_stand"); var g_ = q; yield return Settle(2); log.AppendLine((n++ * 0.6f).ToString("0.0", Inv) + " " + q); yield return Shot("arm", 0.6f, t => { pP.reachR = Stache(Living, g_); }, t => { View(Living, 0f, 1.2f, 1.7f, 0f, 1.15f, -0.4f, 54f); Focus(0f); }); } pP.reachR = null;
        }
        // ================================================================== looking for places: every set with its actors, half a second each
        static IEnumerator Sets()
        {
            Fill(1.6f); foreach (var z in RenovationZone.All) log.AppendLine("zone " + z.name + " " + z.WorldBounds.center.ToString("0.0") + " " + z.WorldBounds.size.ToString("0.0")); SantaHat(pA); PartyHat(pB, Party[1], Party[0], V(0.02f, 0.135f, 0f)); int n = 0;
            foreach (var (name, s) in new[] { ("living", Living), ("dining", Dining), ("study", Study), ("studyW", StudyW), ("kids", Kids), ("laundry", Laundry), ("closet", Closet), ("bedroom", Bedroom), ("kitchen", KitchenS), ("hall", Hall) })
            {
                Lit(s); Clear(new Bounds(s.W(0f, 0.8f, 1.1f), V(2.6f, 1.7f, 2.6f)), 2.4f); PutMan(s, 0f, -0.7f); pP.Cut("m_hips"); Put(A, s, 0.32f, 0.1f); Put(B, s, -0.32f, 0.1f); pA.Cut("sit"); pB.Cut("sit"); yield return Settle(26); log.AppendLine((n++ * 0.5f).ToString("0.0", Inv) + " " + name); yield return Shot(name, 0.5f, null, t => { View(s, 0f, 0.95f, 2.1f, 0f, 1.0f, -0.4f, 62f); Focus(0f); });
            }
            Wrecked(16); ManAway(); Away(A); Away(B); yield return Settle(60);
            foreach (var (name, s) in new[] { ("living", Living), ("dining", Dining), ("studyW", StudyW), ("kids", Kids), ("bedroom", Bedroom) }) { Lit(s); yield return Settle(20); log.AppendLine((n++ * 0.5f).ToString("0.0", Inv) + " torn " + name); yield return Shot(name, 0.5f, null, t => { View(s, 0f, 1.35f, 1.9f, 0f, 1.4f, -1f, 70f); Focus(0f); }); }
            Fresh(); Lit(Living); yield return Settle(60); log.AppendLine((n++ * 0.5f).ToString("0.0", Inv) + " daisies"); yield return Shot("daisies", 0.5f, null, t => { Eye(V(-6.4f, 1.3f, 2.4f), V(-9.9f, 1.3f, 2.4f), 62f); Focus(0f); });
            // the props, close
            Away(A); Away(B); Clean(); Lit(Living); var tree = Tree(Living.W(-0.75f, 0f, -0.9f)); Gift(Living.W(-0.4f, 0f, -0.35f), 20f, V(0.3f, 0.22f, 0.26f), Red, Gold); Bowl(Living.W(0.35f, 0f, 0.3f), 90f); var hand = SantaHand(); var list = Card("list1", 0.40f, 0.475f); PutMan(Living, 0.35f, -0.7f); pP.Cut("m_hips"); PaperEars(pP); Magnifier().transform.position = Living.W(0.55f, 0.5f, 0.6f); Phone().transform.position = Living.W(0.1f, 0.3f, 0.8f); Tissue().transform.position = Living.W(-0.2f, 0.7f, 0.6f); Bunting(Living.W(-1.2f, 1.9f, -0.8f), Living.W(1.2f, 1.9f, -0.8f), 7, "T_Living_Fresh"); yield return Settle(20); log.AppendLine((n++ * 0.5f).ToString("0.0", Inv) + " props");
            yield return Shot("props", 0.5f, null, t => { View(Living, 0f, 0.95f, 2.1f, 0f, 0.95f, -0.4f, 62f); InLens(list.transform, 0.10f, -0.36f, 0.8f, -5f, 14f); InLens(hand.transform, 0.27f, -0.32f, 0.72f, 24f, 0f, 180f); Focus(0f); });
        }
    }
}
