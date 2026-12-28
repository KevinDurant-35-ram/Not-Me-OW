using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Procedural cartoon/vintage-repair UI painter: anti-aliased SDF shapes with bold charcoal outlines in a warm
    /// cream / mustard / mint / coral palette. Used by the editor UiForge (PNG assets) and as a runtime fallback.
    /// </summary>
    public static class UiSpritePainter
    {
        public static readonly Color Charcoal = Hex("2B2A33"), Cream = Hex("FFF4DC"), Mustard = Hex("F2B33D"), Mint = Hex("7FE0C0"),
            Coral = Hex("FF6F61"), Sky = Hex("8EC9FF"), Pink = Hex("FF4FB4"), Ginger = Hex("F28C28"), Blue = Hex("2F6BFF"),
            Grey = Hex("9C9CA8"), White = Color.white, Red = Hex("E23B3B"), Green = Hex("3FB56B"), Teal = Hex("2E6F73"), Steel = Hex("B8C0C8");

        public static readonly string[] Names =
        {
            "panel", "panel_dark", "button", "bar_bg", "bar_fill", "circle", "card_frame", "badge", "ping_arrow", "crosshair", "flag", "star",
            "stamp_pass", "stamp_fail", "alarm_clock", "roller", "spray", "vacuum", "hand", "cat", "bird", "mouse", "washer", "pot",
            "fridge", "toilet", "fan", "door", "bazooka", "varnish", "glue", "fuse", "pigeon_bomb", "parkour", "clones", "tar", "window", "boot",
            "arrow_marker", "key", "mouse_l", "mouse_r", "check", "trap", "supply",
            "brush", "hammer", "putty", "mop", "mallet", "horn", "net", "laser", "nail", "crack", "ring",
            "mopstick", "basket", "closet"   // v9 tone pass (rendered from the new models by UiForge)
        };

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        /// <summary>9-slice border (pixels) for stretchable sprites.</summary>
        public static Vector4 Border(string n)
        {
            switch (n)
            {
                case "panel": case "panel_dark": case "button": return new Vector4(26, 26, 26, 26);
                case "bar_bg": case "bar_fill": return new Vector4(20, 20, 20, 20);
                case "card_frame": return new Vector4(34, 34, 34, 34);
                case "stamp_pass": case "stamp_fail": return new Vector4(40, 40, 40, 40);
                default: return Vector4.zero;
            }
        }

        public static int Size(string n)
        {
            switch (n)
            {
                case "panel": case "panel_dark": case "button": case "bar_bg": case "bar_fill": return 64;
                case "card_frame": case "stamp_pass": case "stamp_fail": return 128;
                case "crosshair": return 64;
                default: return 128;
            }
        }

        static readonly Dictionary<string, Sprite> runtimeCache = new Dictionary<string, Sprite>();

        public static Sprite RuntimeSprite(string n)
        {
            if (runtimeCache.TryGetValue(n, out var s) && s != null) return s;
            var tex = Paint(n);
            var b = Border(n);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
            s.name = n;
            runtimeCache[n] = s;
            return s;
        }

        // ================================================================== painter
        class C2
        {
            public readonly int W, H;
            public readonly Color[] px;
            public readonly float K;
            public C2(int baseSize, float k) { K = k; W = H = Mathf.RoundToInt(baseSize * k); px = new Color[W * H]; }

            void Blend(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                int i = y * W + x;
                Color d = px[i];
                float oa = a * c.a + d.a * (1f - a * c.a);
                if (oa <= 1e-5f) { px[i] = new Color(0, 0, 0, 0); return; }
                Color o = (c * (a * c.a) + d * (d.a * (1f - a * c.a))) / oa;
                o.a = oa;
                px[i] = o;
            }

            public void Shape(float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Color fill, Color outline, float ow)
            {
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - ow - 2) * K)), iy0 = Mathf.Max(0, Mathf.FloorToInt((y0 - ow - 2) * K));
                int ix1 = Mathf.Min(W - 1, Mathf.CeilToInt((x1 + ow + 2) * K)), iy1 = Mathf.Min(H - 1, Mathf.CeilToInt((y1 + ow + 2) * K));
                for (int y = iy0; y <= iy1; y++)
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float d = (sdf((x + 0.5f) / K, (y + 0.5f) / K) - ow * 0.5f) * K;     // authored units -> pixels; outline grows outward by ow/2
                        float a = Mathf.Clamp01(0.5f - d);
                        if (a <= 0f) continue;
                        float o = ow > 0f ? Mathf.Clamp01(d + ow * K + 0.5f) : 0f;
                        Blend(x, y, Color.Lerp(fill, outline, o), a);
                    }
            }

            public void Circle(float cx, float cy, float r, Color fill, Color outline, float ow = 4f) =>
                Shape(cx - r, cy - r, cx + r, cy + r, (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, fill, outline, ow);

            public void Ellipse(float cx, float cy, float rx, float ry, Color fill, Color outline, float ow = 4f) =>
                Shape(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => (Mathf.Sqrt(((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry)) - 1f) * Mathf.Min(rx, ry), fill, outline, ow);

            public void RRect(float x0, float y0, float x1, float y1, float r, Color fill, Color outline, float ow = 4f)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
                Shape(x0, y0, x1, y1, (x, y) =>
                {
                    float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
                    return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                }, fill, outline, ow);
            }

            public void Line(float ax, float ay, float bx, float by, float w, Color col)
            {
                Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by);
                Shape(Mathf.Min(ax, bx) - w, Mathf.Min(ay, by) - w, Mathf.Max(ax, bx) + w, Mathf.Max(ay, by) + w, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y), pa = p - a, ba = b - a;
                    float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-4f, ba.sqrMagnitude));
                    return (pa - ba * h).magnitude - w * 0.5f;
                }, col, col, 0f);
            }

            public void Tri(Vector2 a, Vector2 b, Vector2 c, Color fill, Color outline, float ow = 4f)
            {
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                Shape(x0, y0, x1, y1, (x, y) => TriSdf(new Vector2(x, y), a, b, c), fill, outline, ow);
            }

            static float TriSdf(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
            {
                Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2, v0 = p - p0, v1 = p - p1, v2 = p - p2;
                Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
                Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
                Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
                float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
                Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                                                    new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                                                    new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
                return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
            }

            public Texture2D ToTexture(string name)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                t.SetPixels(px);
                t.Apply();
                return t;
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public static Texture2D Paint(string n)
        {
            int S = Size(n);
            var c = new C2(S, Scale(n));
            Color K = Charcoal;
            switch (n)
            {
                case "panel": c.RRect(3, 3, S - 3, S - 3, 18, Cream, K, 5); break;
                case "panel_dark": c.RRect(3, 3, S - 3, S - 3, 18, new Color(0.17f, 0.16f, 0.2f, 0.92f), Cream, 3); break;
                case "button": c.RRect(3, 2, S - 3, S - 6, 16, Hex("C98B22"), K, 5); c.RRect(3, 7, S - 3, S - 3, 16, Mustard, K, 5); break;
                case "bar_bg": c.RRect(2, 2, S - 2, S - 2, 14, new Color(0.17f, 0.16f, 0.2f, 0.9f), K, 4); break;
                case "bar_fill": c.RRect(2, 2, S - 2, S - 2, 14, White, new Color(0, 0, 0, 0.25f), 0); break;
                case "circle": c.Circle(S / 2f, S / 2f, S / 2f - 6, White, K, 6); break;
                case "badge": c.Circle(S / 2f, S / 2f, S / 2f - 8, Cream, K, 7); break;
                case "ring": c.Circle(S / 2f, S / 2f, S / 2f - 4, new Color(1, 1, 1, 0), White, 9); break;
                case "card_frame":
                    c.RRect(4, 4, S - 4, S - 4, 22, Cream, K, 7);
                    c.RRect(14, S - 44, S - 14, S - 14, 10, White, K, 4);
                    break;
                case "ping_arrow": c.Tri(V(S / 2f, S - 10), V(14, 18), V(S - 14, 18), White, K, 7); break;
                case "crosshair": c.Circle(S / 2f, S / 2f, 9, new Color(1, 1, 1, 0), White, 4); c.Circle(S / 2f, S / 2f, 3, White, K, 2); break;
                case "flag": c.Line(30, 10, 30, 118, 8, K); c.Tri(V(34, 116), V(34, 70), V(110, 93), Coral, K, 6); break;
                case "star":
                    for (int i = 0; i < 5; i++)
                    {
                        float a0 = Mathf.PI / 2 + i * Mathf.PI * 2 / 5;
                        c.Tri(V(64 + Mathf.Cos(a0) * 56, 64 + Mathf.Sin(a0) * 56), V(64 + Mathf.Cos(a0 + 2.2f) * 22, 64 + Mathf.Sin(a0 + 2.2f) * 22), V(64 + Mathf.Cos(a0 - 2.2f) * 22, 64 + Mathf.Sin(a0 - 2.2f) * 22), Mustard, K, 0);
                    }
                    c.Circle(64, 64, 24, Mustard, Mustard, 0);
                    break;
                case "stamp_pass": c.RRect(8, 8, S - 8, S - 8, 26, new Color(0, 0, 0, 0), Green, 12); break;
                case "stamp_fail": c.RRect(8, 8, S - 8, S - 8, 26, new Color(0, 0, 0, 0), Red, 12); break;
                case "alarm_clock":
                    c.Circle(36, 104, 18, Mustard, K, 6); c.Circle(92, 104, 18, Mustard, K, 6);
                    c.Line(36, 24, 24, 8, 9, K); c.Line(92, 24, 104, 8, 9, K);
                    c.Circle(64, 62, 48, Coral, K, 7); c.Circle(64, 62, 36, Cream, K, 4);
                    c.Line(64, 62, 64, 88, 6, K); c.Line(64, 62, 84, 62, 6, K); c.Circle(64, 62, 5, K, K, 0);
                    break;
                case "roller":
                    c.Line(40, 16, 40, 60, 12, Hex("A0683A")); c.Line(40, 60, 64, 84, 6, Steel);
                    c.RRect(24, 78, 110, 112, 14, Mint, K, 6);
                    break;
                case "spray":
                    c.RRect(40, 10, 88, 84, 14, Hex("2E8BFF"), K, 6); c.RRect(50, 82, 92, 104, 6, White, K, 5);
                    c.RRect(88, 92, 112, 100, 3, Red, K, 3); c.Line(62, 84, 54, 66, 6, Red);
                    break;
                case "vacuum":
                    c.Ellipse(44, 40, 34, 26, Red, K, 6); c.Circle(30, 22, 10, K, K, 0); c.Circle(60, 22, 10, K, K, 0);
                    c.Line(70, 50, 100, 98, 8, K); c.RRect(88, 92, 120, 110, 6, Steel, K, 5);
                    break;
                case "hand":
                    c.RRect(32, 14, 96, 76, 18, Mustard, K, 6);
                    for (int i = 0; i < 4; i++) c.RRect(34 + i * 16, 64, 48 + i * 16, 112, 7, Mustard, K, 5);
                    c.RRect(12, 34, 40, 56, 10, Mustard, K, 5);
                    break;
                case "cat":
                    c.Tri(V(22, 70), V(30, 120), V(58, 92), Ginger, K, 6); c.Tri(V(106, 70), V(98, 120), V(70, 92), Ginger, K, 6);
                    c.Circle(64, 62, 46, Ginger, K, 7);
                    c.Ellipse(46, 70, 10, 13, Hex("D7F25C"), K, 4); c.Ellipse(82, 70, 10, 13, Hex("D7F25C"), K, 4);
                    c.Ellipse(46, 70, 3, 9, K, K, 0); c.Ellipse(82, 70, 3, 9, K, K, 0);
                    c.Ellipse(64, 44, 16, 11, Cream, K, 4); c.Tri(V(58, 54), V(70, 54), V(64, 47), Hex("FF7F9E"), K, 2);
                    break;
                case "bird":
                    c.Ellipse(58, 52, 42, 34, Blue, K, 7); c.Ellipse(62, 44, 26, 18, White, K, 0);
                    c.Circle(86, 84, 24, Blue, K, 6); c.Tri(V(106, 90), V(106, 78), V(124, 84), Mustard, K, 4);
                    c.Circle(92, 88, 6, Hex("FF9F1C"), K, 3); c.Ellipse(44, 64, 26, 14, Hex("1C3FA8"), K, 5);
                    break;
                case "mouse":
                    c.Circle(32, 96, 26, Grey, K, 6); c.Circle(96, 96, 26, Grey, K, 6);
                    c.Circle(32, 96, 16, Pink, Pink, 0); c.Circle(96, 96, 16, Pink, Pink, 0);
                    c.Ellipse(64, 56, 38, 34, Grey, K, 7);
                    c.Circle(50, 64, 6, K, K, 0); c.Circle(78, 64, 6, K, K, 0); c.Circle(64, 36, 8, Pink, K, 3);
                    break;
                case "washer":
                    c.RRect(18, 8, 110, 120, 12, White, K, 6); c.Line(18, 98, 110, 98, 4, K);
                    c.Circle(36, 108, 5, Steel, K, 2); c.Circle(64, 52, 32, Sky, K, 7); c.Circle(64, 52, 22, Hex("BFE8F2"), K, 3);
                    break;
                case "pot":
                    c.RRect(20, 14, 108, 76, 14, Steel, K, 6); c.RRect(14, 62, 32, 72, 4, K, K, 0); c.RRect(96, 62, 114, 72, 4, K, K, 0);
                    c.Ellipse(64, 80, 48, 10, Hex("D0D6DC"), K, 5); c.Circle(64, 92, 7, K, K, 0);
                    c.Line(44, 100, 40, 120, 5, White); c.Line(64, 102, 68, 124, 5, White); c.Line(84, 100, 80, 120, 5, White);
                    break;
                case "fridge":
                    c.RRect(28, 6, 100, 122, 18, Hex("9EE0C9"), K, 6); c.Line(28, 76, 100, 76, 4, K); c.Line(40, 86, 40, 110, 7, Steel); c.Line(40, 30, 40, 64, 7, Steel);
                    break;
                case "toilet":
                    c.RRect(66, 64, 112, 116, 8, White, K, 6); c.Ellipse(56, 56, 44, 18, White, K, 6); c.RRect(40, 10, 70, 48, 8, White, K, 6);
                    c.Ellipse(56, 58, 30, 9, Sky, K, 3);
                    break;
                case "fan":
                    c.Line(64, 128, 64, 76, 6, K);
                    c.Ellipse(30, 70, 30, 9, Hex("A0683A"), K, 5); c.Ellipse(98, 70, 30, 9, Hex("A0683A"), K, 5);
                    c.Circle(64, 70, 14, Mustard, K, 5); c.Circle(64, 44, 18, Hex("FFE2A8"), K, 5);
                    c.Line(16, 40, 26, 32, 4, Sky); c.Line(102, 32, 112, 40, 4, Sky);
                    break;
                case "door":
                    c.RRect(28, 4, 100, 124, 6, Teal, K, 6); c.RRect(38, 70, 90, 114, 4, Hex("3F8A8F"), K, 3); c.RRect(38, 14, 90, 60, 4, Hex("3F8A8F"), K, 3);
                    c.Circle(88, 64, 6, Mustard, K, 3);
                    break;
                case "bazooka":
                    c.RRect(8, 44, 96, 84, 18, Mint, K, 6); c.Tri(V(94, 46), V(94, 82), V(122, 64), Mustard, K, 5);
                    c.RRect(30, 20, 50, 46, 4, K, K, 0); c.Circle(52, 92, 10, White, K, 4);
                    c.Circle(118, 90, 6, Mint, Mint, 0); c.Circle(122, 40, 4, Mint, Mint, 0);
                    break;
                case "varnish":
                    c.RRect(26, 10, 102, 92, 12, Hex("C98B22"), K, 6); c.RRect(26, 40, 102, 66, 2, Cream, K, 3); c.Ellipse(64, 94, 38, 8, Steel, K, 4);
                    c.Tri(V(100, 118), V(110, 104), V(120, 118), White, White, 0); c.Tri(V(100, 104), V(110, 118), V(120, 104), White, White, 0);
                    break;
                case "glue":
                    c.RRect(24, 8, 100, 86, 12, Hex("F5D33B"), K, 6); c.Ellipse(62, 86, 38, 9, Hex("FBFBF0"), K, 4);
                    c.Line(70, 84, 96, 122, 9, Hex("A0683A"));
                    c.Ellipse(40, 12, 22, 6, Hex("FBFBF0"), K, 3);
                    break;
                case "fuse":
                    c.RRect(14, 6, 114, 122, 14, new Color(0.17f, 0.16f, 0.2f), K, 6);
                    c.Tri(V(74, 116), V(38, 58), V(66, 62), Mustard, Mustard, 0); c.Tri(V(54, 12), V(90, 70), V(62, 66), Mustard, Mustard, 0);
                    break;
                case "pigeon_bomb":
                    c.Circle(56, 52, 40, K, K, 0); c.Circle(44, 64, 10, new Color(1, 1, 1, 0.35f), new Color(0, 0, 0, 0), 0);
                    c.Line(80, 84, 98, 104, 6, Hex("A0683A")); c.Circle(104, 112, 10, Mustard, Coral, 4);
                    c.Ellipse(100, 40, 20, 8, Blue, K, 3);
                    break;
                case "horn":
                    for (int i = 0; i < 3; i++) { float r = 16 + i * 12; c.Line(104 + r * 0.2f, 96 + r * 0.5f, 104 + r * 0.55f, 96, 5, Mustard); c.Line(104 + r * 0.55f, 96, 104 + r * 0.2f, 96 - r * 0.5f, 5, Mustard); }
                    break;
                case "laser":
                    c.Line(70, 70, 112, 112, 5, Hex("FF4B3E")); c.Circle(112, 112, 9, Hex("FF4B3E"), White, 3);
                    break;
                case "mallet":
                    c.Tri(V(100, 118), V(92, 100), V(110, 104), Mustard, K, 3); c.Tri(V(116, 92), V(100, 90), V(110, 78), Mustard, K, 3);
                    break;
                case "parkour":
                    c.Line(10, 30, 118, 30, 6, K);
                    c.Ellipse(64, 76, 34, 18, Ginger, K, 6); c.Circle(96, 92, 16, Ginger, K, 5);
                    c.Tri(V(88, 104), V(92, 118), V(98, 104), Ginger, K, 3); c.Line(30, 76, 10, 96, 7, Ginger);
                    c.Line(40, 60, 22, 46, 6, Ginger); c.Line(84, 60, 104, 46, 6, Ginger);
                    break;
                case "clones":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 26 + i * 38, y = 46 + (i == 1 ? 22 : 0);
                        c.Circle(x - 13, y + 18, 11, Pink, K, 4); c.Circle(x + 13, y + 18, 11, Pink, K, 4); c.Circle(x, y, 19, Grey, K, 5);
                    }
                    break;
                case "tar":
                    c.Ellipse(64, 74, 48, 36, Hex("141416"), K, 5);
                    c.RRect(30, 26, 44, 74, 7, Hex("141416"), K, 0); c.RRect(62, 14, 76, 74, 7, Hex("141416"), K, 0); c.RRect(88, 34, 100, 74, 6, Hex("141416"), K, 0);
                    c.Ellipse(50, 90, 14, 6, new Color(1, 1, 1, 0.45f), new Color(0, 0, 0, 0), 0);
                    break;
                case "window":
                    c.RRect(14, 8, 114, 120, 6, Cream, K, 6); c.RRect(24, 18, 104, 110, 2, Sky, K, 3); c.Line(64, 18, 64, 110, 6, Cream); c.Line(24, 64, 104, 64, 6, Cream);
                    break;
                case "boot":
                    c.RRect(30, 30, 70, 116, 10, Hex("7A4A2A"), K, 6); c.RRect(30, 14, 118, 50, 14, Hex("7A4A2A"), K, 6); c.RRect(24, 8, 122, 22, 6, K, K, 0);
                    c.Circle(92, 42, 6, Mint, Mint, 0);
                    break;
                case "arrow_marker":
                    c.RRect(44, 52, 84, 120, 12, Mustard, K, 7);
                    c.Tri(V(64, 6), V(16, 62), V(112, 62), Mustard, K, 7);
                    c.RRect(54, 66, 64, 112, 5, Hex("FFE19A"), Hex("FFE19A"), 0);
                    break;
                case "key":
                    c.RRect(8, 4, 120, 112, 22, Hex("C9BFA8"), K, 6);
                    c.RRect(8, 18, 120, 124, 22, Cream, K, 6);
                    c.RRect(22, 88, 106, 108, 10, White, White, 0);
                    break;
                case "mouse_l":
                case "mouse_r":
                {
                    bool left = n == "mouse_l";
                    c.Ellipse(64, 60, 42, 56, Cream, K, 7);
                    c.Ellipse(left ? 43 : 85, 92, 17, 22, Coral, Coral, 0);
                    c.Line(64, 66, 64, 116, 5, K); c.Line(24, 66, 104, 66, 5, K);
                    c.Ellipse(64, 30, 18, 8, White, White, 0);
                    c.Tri(V(left ? 30 : 98, 22), V(left ? 18 : 110, 34), V(left ? 42 : 86, 34), Coral, K, 3);
                    break;
                }
                case "check":
                    c.Circle(64, 64, 56, Green, K, 8);
                    c.Circle(64, 64, 44, Hex("4FCB7E"), Hex("4FCB7E"), 0);
                    c.Line(36, 66, 56, 44, 16, White); c.Line(56, 44, 94, 88, 16, White);
                    break;
                case "trap":
                    c.RRect(14, 30, 114, 74, 10, Hex("E0AE6E"), K, 6);
                    c.Tri(V(70, 70), V(100, 70), V(100, 100), Hex("FFD447"), K, 5);
                    c.Line(26, 74, 26, 110, 6, Steel); c.Line(26, 110, 66, 110, 6, Steel); c.Line(66, 110, 66, 74, 6, Steel);
                    break;
                case "supply":
                    c.RRect(10, 12, 74, 56, 14, Hex("D4AE73"), K, 6); c.RRect(52, 12, 118, 56, 14, Hex("B3B0A8"), K, 6);
                    c.RRect(30, 50, 96, 94, 14, Hex("D4AE73"), K, 6);
                    c.RRect(84, 60, 118, 112, 6, White, K, 5); c.RRect(84, 76, 118, 92, 0, Mint, Mint, 0);
                    break;
                case "crack":
                    c.RRect(10, 10, 118, 118, 16, Hex("EFE6D2"), K, 6);
                    c.Line(30, 104, 52, 76, 9, Charcoal); c.Line(52, 76, 46, 58, 8, Charcoal); c.Line(46, 58, 72, 40, 7, Charcoal); c.Line(72, 40, 96, 22, 6, Charcoal);
                    c.Line(52, 76, 78, 82, 5, Charcoal); c.Line(46, 58, 28, 46, 5, Charcoal);
                    break;
            }
            return c.ToTexture(n);
        }

        /// <summary>1 = authored at native size (9-slice / tiny UI); 2 = 2x supersampled icon (256px).</summary>
        public static float Scale(string n)
        {
            if (Border(n) != Vector4.zero || n == "crosshair" || n == "circle" || n == "ring" || n == "bar_bg" || n == "bar_fill") return 1f;
            return 2f;
        }

        /// <summary>Painted accents composited over 3D-rendered card icons (lightning, sparkles, tar drips, bomb, speed lines).</summary>
        public static Texture2D PaintOverlay(string n)
        {
            var c = new C2(128, 2f);
            Color K = Charcoal;
            bool any = true;
            switch (n)
            {
                case "fuse":
                    c.Tri(V(96, 124), V(64, 70), V(88, 74), Mustard, K, 5); c.Tri(V(78, 30), V(110, 86), V(84, 80), Mustard, K, 5);
                    break;
                case "varnish":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 26 + i * 34, y = 100 - (i % 2) * 18, s = 12 - (i % 2) * 4;
                        c.Tri(V(x, y + s), V(x - s * 0.35f, y), V(x + s * 0.35f, y), White, K, 2); c.Tri(V(x, y - s), V(x - s * 0.35f, y), V(x + s * 0.35f, y), White, K, 2);
                        c.Tri(V(x - s, y), V(x, y + s * 0.35f), V(x, y - s * 0.35f), White, K, 2); c.Tri(V(x + s, y), V(x, y + s * 0.35f), V(x, y - s * 0.35f), White, K, 2);
                    }
                    break;
                case "tar":
                    c.Ellipse(64, 14, 44, 10, Hex("141416"), K, 3);
                    c.Circle(40, 22, 6, new Color(1, 1, 1, 0.5f), new Color(0, 0, 0, 0), 0);
                    break;
                case "pigeon_bomb":
                    c.Circle(34, 34, 24, Hex("26262C"), K, 5); c.Circle(26, 42, 6, new Color(1, 1, 1, 0.5f), new Color(0, 0, 0, 0), 0);
                    c.Line(48, 50, 60, 64, 5, Hex("A0683A")); c.Circle(62, 68, 7, Mustard, Coral, 3);
                    break;
                case "parkour":
                    for (int i = 0; i < 3; i++) c.Line(8, 40 + i * 22, 34 - i * 6, 40 + i * 22, 6, White);
                    break;
                default: any = false; break;
            }
            return any ? c.ToTexture(n + "_overlay") : null;
        }
    }
}
