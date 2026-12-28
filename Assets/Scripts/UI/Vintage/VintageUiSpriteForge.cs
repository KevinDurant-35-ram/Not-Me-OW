using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 crisp procedural sprites for the vintage HUD: signed-distance shapes rasterised once at runtime with 1px
    /// anti-aliasing, flat fills and a solid 4px ink outline on every shape (no gradients, no blur). Hard drop shadows
    /// come from VintageUiStyleSheet.HardShadow, so the sprites stay clean 9-slices.
    /// Icons: boot, spray, mallet, horn, squash, ring, spring, pinball, clock, cat, bird, mouse, star, lock, check, roller.
    /// Chrome: panel, pill, keycap, track, fill, badge, disc, ring_thin, dot, arrow, flag, grain, speedlines, rim.
    /// </summary>
    public static class VintageUiSpriteForge
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        public static int Generated => cache.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { cache.Clear(); }

        static Color Ink => VintageUiStyleSheet.Ink;
        static Color Cream => VintageUiStyleSheet.Cream;
        static Color Ver => VintageUiStyleSheet.Vermilion;
        static Color Mint => VintageUiStyleSheet.Mint;
        static Color Mus => VintageUiStyleSheet.Mustard;
        static readonly Color Wood = new Color32(0xC0, 0x84, 0x4E, 0xFF);
        static readonly Color Leather = new Color32(0x8A, 0x55, 0x33, 0xFF);
        static readonly Color Grey = new Color32(0x9A, 0x96, 0x8E, 0xFF);
        static readonly Color Ginger = new Color32(0xE8, 0x8A, 0x3A, 0xFF);
        static readonly Color Pink = new Color32(0xF2, 0xA3, 0xA0, 0xFF);

        // ================================================================== shapes (unit space, y up)
        abstract class Shp
        {
            public Color fill = Color.white;
            public float ink = 1f;          // outline in units of the sprite's base ink width (0 = none)
            public abstract float D(Vector2 p);
        }
        class Circ : Shp { public Vector2 c; public float r; public override float D(Vector2 p) => (p - c).magnitude - r; }
        class Ring : Shp { public Vector2 c; public float r, w; public override float D(Vector2 p) => Mathf.Abs((p - c).magnitude - r) - w; }
        class Box : Shp
        {
            public Vector2 c, h; public float r, rot;
            public override float D(Vector2 p)
            {
                Vector2 q = p - c;
                if (rot != 0f) { float a = -rot * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a); q = new Vector2(q.x * cs - q.y * sn, q.x * sn + q.y * cs); }
                Vector2 d = new Vector2(Mathf.Abs(q.x) - h.x + r, Mathf.Abs(q.y) - h.y + r);
                return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
            }
        }
        class Cap : Shp
        {
            public Vector2 a, b; public float r;
            public override float D(Vector2 p)
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
                return (pa - ba * h).magnitude - r;
            }
        }
        class Poly : Shp
        {
            public Vector2[] v;
            public override float D(Vector2 p)
            {
                float d = Vector2.Dot(p - v[0], p - v[0]);
                float s = 1f;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
                {
                    Vector2 e = v[j] - v[i], w = p - v[i];
                    Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                    d = Mathf.Min(d, Vector2.Dot(b, b));
                    bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            }
        }

        static Circ C(float x, float y, float r, Color f, float ink = 1f) => new Circ { c = new Vector2(x, y), r = r, fill = f, ink = ink };
        static Box B(float x, float y, float hx, float hy, float r, Color f, float rot = 0f, float ink = 1f) => new Box { c = new Vector2(x, y), h = new Vector2(hx, hy), r = r, fill = f, rot = rot, ink = ink };
        static Cap K(float ax, float ay, float bx, float by, float r, Color f, float ink = 1f) => new Cap { a = new Vector2(ax, ay), b = new Vector2(bx, by), r = r, fill = f, ink = ink };
        static Poly P(Color f, float ink, params float[] xy)
        {
            var v = new Vector2[xy.Length / 2];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new Poly { v = v, fill = f, ink = ink };
        }
        static Ring R(float x, float y, float r, float w, Color f, float ink = 1f) => new Ring { c = new Vector2(x, y), r = r, w = w, fill = f, ink = ink };

        /// <summary>Painter's-order raster: each shape gets its own ink outline, later shapes cover earlier ones.</summary>
        static Texture2D Raster(string name, int size, float inkPx, List<Shp> shapes)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Vintage_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float pxu = 1f / size;
            float inkU = inkPx * pxu;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * pxu, (y + 0.5f) * pxu);
                    Color acc = new Color(0, 0, 0, 0);
                    for (int i = 0; i < shapes.Count; i++)
                    {
                        var s = shapes[i];
                        float d = s.D(p);
                        float cover = Mathf.Clamp01(0.5f - d / pxu);
                        if (cover <= 0f) continue;
                        float iw = inkU * s.ink;
                        float inner = iw > 0f ? Mathf.Clamp01(0.5f - (d + iw) / pxu) : 1f;
                        Color c = Color.Lerp(Ink, s.fill, inner);
                        c.a *= cover;
                        // "over" composite
                        float a = c.a + acc.a * (1f - c.a);
                        if (a > 1e-5f)
                        {
                            acc = new Color((c.r * c.a + acc.r * acc.a * (1f - c.a)) / a, (c.g * c.a + acc.g * acc.a * (1f - c.a)) / a, (c.b * c.a + acc.b * acc.a * (1f - c.a)) / a, a);
                        }
                    }
                    px[y * size + x] = acc;
                }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        static Sprite Make(string name, Texture2D t, Vector4 border = default)
        {
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = "Vintage_" + name;
            return s;
        }

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var sp) && sp != null) return sp;
            sp = Build(name);
            cache[name] = sp;
            return sp;
        }

        /// <summary>Forge everything up front (avoids first-use hitches mid-shift).</summary>
        public static void Prewarm()
        {
            foreach (var n in new[] { "panel", "pill", "keycap", "track", "fill", "badge", "disc", "ring_thin", "ring_bold", "dot", "arrow", "flag", "grain", "speedlines", "rim",
                                       "boot", "mopstick", "spray", "mallet", "horn", "squash", "ring", "spring", "pinball", "clock", "clock_face", "cat", "bird", "mouse", "star", "lock", "check", "roller" })
                Get(name: n);
        }

        static Sprite Build(string n)
        {
            var L = new List<Shp>();
            switch (n)
            {
                // ---------------------------------------------------------- chrome (9-slice)
                case "panel": L.Add(B(0.5f, 0.5f, 0.47f, 0.47f, 0.2f, Cream)); return Make(n, Raster(n, 64, 4f, L), new Vector4(20, 20, 20, 20));
                case "pill": L.Add(B(0.5f, 0.5f, 0.47f, 0.47f, 0.47f, Cream)); return Make(n, Raster(n, 64, 4f, L), new Vector4(30, 30, 30, 30));
                case "keycap":
                    L.Add(B(0.5f, 0.5f, 0.46f, 0.46f, 0.22f, Ink, 0f, 0f));
                    L.Add(B(0.5f, 0.56f, 0.36f, 0.3f, 0.16f, new Color32(0x3A, 0x33, 0x2E, 0xFF), 0f, 0f));
                    return Make(n, Raster(n, 64, 4f, L), new Vector4(20, 20, 20, 20));
                case "track": L.Add(B(0.5f, 0.5f, 0.47f, 0.47f, 0.47f, CreamDim)); return Make(n, Raster(n, 64, 4f, L), new Vector4(30, 30, 30, 30));
                case "fill": L.Add(B(0.5f, 0.5f, 0.47f, 0.47f, 0.47f, Color.white, 0f, 0f)); return Make(n, Raster(n, 64, 4f, L), new Vector4(30, 30, 30, 30));
                case "rim":
                {
                    var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Vintage_rim" };
                    var px = new Color[64 * 64];
                    for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                    {
                        int e = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(y, 63 - y));
                        px[y * 64 + x] = e < 10 ? Color.white : new Color(1, 1, 1, 0);
                    }
                    t.SetPixels(px); t.Apply();
                    return Make(n, t, new Vector4(24, 24, 24, 24));
                }
                // ---------------------------------------------------------- chrome (simple)
                case "badge": L.Add(C(0.5f, 0.5f, 0.46f, Cream)); return Make(n, Raster(n, 128, 6f, L));
                case "disc": L.Add(C(0.5f, 0.5f, 0.48f, Color.white, 0f)); return Make(n, Raster(n, 128, 6f, L));
                case "ring_thin": L.Add(R(0.5f, 0.5f, 0.44f, 0.035f, Color.white, 0f)); return Make(n, Raster(n, 128, 6f, L));
                // v7.5 timer rings (pip raid clock, 4s carry ring): bold, ink-outlined, tinted at runtime
                case "ring_bold": L.Add(R(0.5f, 0.5f, 0.4f, 0.075f, Color.white)); return Make(n, Raster(n, 128, 6f, L));
                case "dot": L.Add(C(0.5f, 0.5f, 0.3f, Cream)); return Make(n, Raster(n, 32, 3f, L));
                case "arrow": L.Add(P(Cream, 1f, 0.5f, 0.95f, 0.9f, 0.2f, 0.5f, 0.38f, 0.1f, 0.2f)); return Make(n, Raster(n, 64, 4f, L));
                case "flag":
                    L.Add(B(0.3f, 0.5f, 0.045f, 0.46f, 0.04f, Ink, 0f, 0f));
                    L.Add(P(Ver, 1f, 0.34f, 0.95f, 0.92f, 0.78f, 0.34f, 0.6f));
                    return Make(n, Raster(n, 64, 4f, L));
                case "grain":
                {
                    var t = new Texture2D(256, 256, TextureFormat.RGBA32, false) { name = "Vintage_grain", wrapMode = TextureWrapMode.Repeat };
                    var px = new Color[256 * 256];
                    var rng = new System.Random(7);
                    for (int i = 0; i < px.Length; i++)
                    {
                        float v = (float)rng.NextDouble();
                        float fiber = Mathf.PerlinNoise((i % 256) * 0.9f, (i / 256) * 0.08f);
                        float k = 0.035f * (v - 0.5f) + 0.03f * (fiber - 0.5f);
                        px[i] = new Color(Cream.r + k, Cream.g + k, Cream.b + k * 1.2f, 1f);
                    }
                    t.SetPixels(px); t.Apply();
                    return Make(n, t);
                }
                case "speedlines":
                {
                    const int S = 256;
                    var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "Vintage_speedlines" };
                    var px = new Color[S * S];
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                        float r = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                        float a = Mathf.Atan2(v, u) / (2f * Mathf.PI) + 0.5f;
                        float line = Mathf.Repeat(a * 48f + Mathf.Sin(a * 211f) * 0.3f, 1f);
                        bool on = line < 0.12f && r > 0.78f - 0.1f * Mathf.Sin(a * 97f);
                        px[y * S + x] = on ? new Color(1, 1, 1, Mathf.Clamp01((r - 0.7f) * 4f)) : new Color(1, 1, 1, 0);
                    }
                    t.SetPixels(px); t.Apply();
                    return Make(n, t);
                }

                // ---------------------------------------------------------- icons (128px, 6px ink)
                case "mopstick":   // v9 tone pass: the F slap-shot stick (taped handle + cloth-wrapped blade)
                    L.Add(K(0.74f, 0.9f, 0.36f, 0.27f, 0.055f, Wood));
                    L.Add(K(0.74f, 0.9f, 0.64f, 0.73f, 0.062f, Mint));
                    L.Add(B(0.3f, 0.2f, 0.25f, 0.085f, 0.06f, Cream, -14f));
                    L.Add(B(0.31f, 0.15f, 0.22f, 0.028f, 0.02f, Ver, -14f));
                    break;
                case "boot":
                    L.Add(B(0.42f, 0.6f, 0.16f, 0.27f, 0.07f, Leather));
                    L.Add(B(0.52f, 0.3f, 0.34f, 0.12f, 0.1f, Leather));
                    L.Add(C(0.78f, 0.33f, 0.11f, Mus));
                    L.Add(B(0.52f, 0.16f, 0.37f, 0.05f, 0.03f, Ink, 0f, 0f));
                    L.Add(B(0.42f, 0.82f, 0.18f, 0.06f, 0.03f, Mus));
                    L.Add(K(0.36f, 0.62f, 0.5f, 0.62f, 0.018f, Cream, 0f)); L.Add(K(0.36f, 0.5f, 0.5f, 0.5f, 0.018f, Cream, 0f));
                    break;
                case "spray":
                    L.Add(B(0.45f, 0.36f, 0.2f, 0.28f, 0.08f, Mint));
                    L.Add(B(0.45f, 0.68f, 0.1f, 0.06f, 0.02f, Cream));
                    L.Add(B(0.5f, 0.8f, 0.2f, 0.08f, 0.05f, Ver));
                    L.Add(B(0.74f, 0.82f, 0.08f, 0.035f, 0.02f, Ver));
                    L.Add(B(0.33f, 0.66f, 0.04f, 0.1f, 0.02f, Ver, -20f));
                    L.Add(B(0.45f, 0.36f, 0.12f, 0.06f, 0.03f, Cream));
                    break;
                case "mallet":
                    L.Add(K(0.3f, 0.18f, 0.55f, 0.6f, 0.06f, Wood));
                    L.Add(B(0.62f, 0.7f, 0.25f, 0.15f, 0.07f, Ver, -30f));
                    L.Add(B(0.43f, 0.81f, 0.06f, 0.14f, 0.04f, Cream, -30f));
                    L.Add(B(0.81f, 0.59f, 0.06f, 0.14f, 0.04f, Cream, -30f));
                    break;
                case "horn":
                    L.Add(B(0.32f, 0.45f, 0.14f, 0.26f, 0.06f, Ver));
                    L.Add(B(0.32f, 0.77f, 0.09f, 0.06f, 0.03f, Ink, 0f, 0f));
                    L.Add(P(Mus, 1f, 0.44f, 0.56f, 0.9f, 0.82f, 0.9f, 0.18f, 0.44f, 0.4f));
                    L.Add(B(0.32f, 0.45f, 0.08f, 0.12f, 0.03f, Cream));
                    break;
                case "squash":
                    L.Add(B(0.5f, 0.2f, 0.4f, 0.08f, 0.08f, Ginger));
                    L.Add(K(0.66f, 0.42f, 0.84f, 0.8f, 0.05f, Wood));
                    L.Add(B(0.5f, 0.48f, 0.24f, 0.11f, 0.06f, Ver, 10f));
                    L.Add(P(Mus, 1f, 0.12f, 0.38f, 0.2f, 0.32f, 0.08f, 0.28f));
                    break;
                case "ring":
                    L.Add(R(0.4f, 0.5f, 0.38f, 0.035f, Mus));
                    L.Add(R(0.4f, 0.5f, 0.24f, 0.035f, Mus));
                    L.Add(B(0.3f, 0.5f, 0.12f, 0.2f, 0.05f, Ver));
                    L.Add(P(Mus, 1f, 0.4f, 0.58f, 0.66f, 0.72f, 0.66f, 0.28f, 0.4f, 0.42f));
                    break;
                case "spring":
                    for (int i = 0; i < 4; i++) L.Add(B(0.5f, 0.32f + i * 0.13f, 0.26f, 0.04f, 0.04f, Mint, i % 2 == 0 ? 12f : -12f));
                    L.Add(B(0.5f, 0.15f, 0.36f, 0.07f, 0.04f, Ink, 0f, 0f));
                    L.Add(B(0.5f, 0.86f, 0.3f, 0.07f, 0.05f, Leather));
                    break;
                case "pinball":
                    L.Add(K(0.12f, 0.2f, 0.5f, 0.55f, 0.03f, Mint, 0f));
                    L.Add(K(0.5f, 0.55f, 0.88f, 0.25f, 0.03f, Mint, 0f));
                    L.Add(B(0.92f, 0.5f, 0.04f, 0.4f, 0.03f, Ink, 0f, 0f));
                    L.Add(C(0.5f, 0.6f, 0.17f, Ver));
                    L.Add(C(0.45f, 0.66f, 0.05f, Cream, 0f));
                    break;
                case "clock_face":
                    L.Add(C(0.26f, 0.84f, 0.12f, Ver)); L.Add(C(0.74f, 0.84f, 0.12f, Ver));
                    L.Add(K(0.22f, 0.12f, 0.3f, 0.2f, 0.04f, Ink, 0f)); L.Add(K(0.78f, 0.12f, 0.7f, 0.2f, 0.04f, Ink, 0f));
                    L.Add(C(0.5f, 0.5f, 0.39f, Cream));
                    break;
                case "clock":
                    L.Add(C(0.26f, 0.84f, 0.12f, Ver)); L.Add(C(0.74f, 0.84f, 0.12f, Ver));
                    L.Add(K(0.22f, 0.12f, 0.3f, 0.2f, 0.04f, Ink, 0f)); L.Add(K(0.78f, 0.12f, 0.7f, 0.2f, 0.04f, Ink, 0f));
                    L.Add(C(0.5f, 0.5f, 0.38f, Cream));
                    L.Add(K(0.5f, 0.5f, 0.5f, 0.74f, 0.035f, Ink, 0f)); L.Add(K(0.5f, 0.5f, 0.66f, 0.42f, 0.035f, Ink, 0f));
                    L.Add(C(0.5f, 0.5f, 0.05f, Ver, 0f));
                    break;
                case "cat":
                    L.Add(P(Ginger, 1f, 0.16f, 0.6f, 0.22f, 0.95f, 0.46f, 0.74f)); L.Add(P(Ginger, 1f, 0.84f, 0.6f, 0.78f, 0.95f, 0.54f, 0.74f));
                    L.Add(C(0.5f, 0.46f, 0.36f, Ginger));
                    L.Add(C(0.36f, 0.5f, 0.06f, Ink, 0f)); L.Add(C(0.64f, 0.5f, 0.06f, Ink, 0f));
                    L.Add(P(Pink, 0f, 0.45f, 0.38f, 0.55f, 0.38f, 0.5f, 0.32f));
                    L.Add(K(0.06f, 0.36f, 0.3f, 0.34f, 0.012f, Ink, 0f)); L.Add(K(0.94f, 0.36f, 0.7f, 0.34f, 0.012f, Ink, 0f));
                    break;
                case "bird":
                    L.Add(C(0.48f, 0.48f, 0.36f, Grey));
                    L.Add(P(Mus, 1f, 0.8f, 0.56f, 0.98f, 0.46f, 0.8f, 0.38f));
                    L.Add(C(0.58f, 0.58f, 0.08f, Cream)); L.Add(C(0.6f, 0.58f, 0.04f, Ink, 0f));
                    L.Add(B(0.36f, 0.3f, 0.16f, 0.05f, 0.05f, new Color32(0x5E, 0x9E, 0x8A, 0xFF), 0f, 0f));
                    break;
                case "mouse":
                    L.Add(C(0.24f, 0.74f, 0.2f, Grey)); L.Add(C(0.76f, 0.74f, 0.2f, Grey));
                    L.Add(C(0.24f, 0.74f, 0.11f, Pink, 0f)); L.Add(C(0.76f, 0.74f, 0.11f, Pink, 0f));
                    L.Add(C(0.5f, 0.42f, 0.3f, Grey));
                    L.Add(C(0.4f, 0.46f, 0.05f, Ink, 0f)); L.Add(C(0.6f, 0.46f, 0.05f, Ink, 0f));
                    L.Add(C(0.5f, 0.3f, 0.06f, Pink));
                    break;
                case "star":
                {
                    var pts = new float[20];
                    for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2f + i * Mathf.PI / 5f; float r = i % 2 == 0 ? 0.46f : 0.2f; pts[i * 2] = 0.5f + Mathf.Cos(a) * r; pts[i * 2 + 1] = 0.5f + Mathf.Sin(a) * r; }
                    L.Add(P(Mus, 1f, pts));
                    break;
                }
                case "lock":
                    L.Add(R(0.5f, 0.62f, 0.17f, 0.05f, CreamDim));
                    L.Add(B(0.5f, 0.38f, 0.28f, 0.22f, 0.06f, CreamDim));
                    L.Add(C(0.5f, 0.4f, 0.06f, Ink, 0f));
                    break;
                case "check":
                    L.Add(K(0.2f, 0.5f, 0.42f, 0.28f, 0.08f, Mint));
                    L.Add(K(0.42f, 0.28f, 0.82f, 0.74f, 0.08f, Mint));
                    break;
                case "roller":
                    L.Add(K(0.5f, 0.12f, 0.5f, 0.45f, 0.05f, Wood));
                    L.Add(K(0.5f, 0.45f, 0.5f, 0.62f, 0.02f, Ink, 0f));
                    L.Add(B(0.5f, 0.72f, 0.36f, 0.12f, 0.1f, Mint));
                    break;
                default:
                    L.Add(C(0.5f, 0.5f, 0.4f, Mus));
                    break;
            }
            return Make(n, Raster(n, 128, 6f, L));
        }

        static Color CreamDim => VintageUiStyleSheet.CreamDim;
    }
}
