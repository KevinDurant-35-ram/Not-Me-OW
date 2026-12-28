using System;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Procedural 4x4 particle atlas (512px). White shapes with alpha + soft internal shading so particle colour tints them.
    /// Tiles: 0 puff, 1 paint blob, 2 droplet, 3 bubble, 4 feather, 5 star, 6 twinkle, 7 confetti, 8 shock ring, 9 snowflake,
    /// 10 swirl arc, 11 soft dot, 12 comic burst, 13 splash crown, 14 wisp, 15 chunk.
    /// </summary>
    public static class VfxAtlas
    {
        public const int Tiles = 4, TileSize = 128, Size = Tiles * TileSize;
        public const int Puff = 0, Blob = 1, Droplet = 2, Bubble = 3, Feather = 4, Star = 5, Twinkle = 6, Confetti = 7,
            Ring = 8, Snowflake = 9, Swirl = 10, Dot = 11, Burst = 12, Crown = 13, Wisp = 14, Chunk = 15;

        static Texture2D cached;

        public static Texture2D Get()
        {
            if (cached != null) return cached;
            cached = Build();
            return cached;
        }

        static float Hash(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
        static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            float u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), u), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), u), v);
        }
        static float Aa(float d) => Mathf.Clamp01(0.5f - d * TileSize);             // signed distance (tile units) -> coverage
        static float Soft(float d, float w) => Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, (d + w) / (2f * w)));

        public static Texture2D Build()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "VfxAtlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[Size * Size];
            for (int tile = 0; tile < 16; tile++)
            {
                int tx = tile % Tiles, ty = Tiles - 1 - tile / Tiles; // row 0 = top of the atlas (texture sheet order)
                for (int y = 0; y < TileSize; y++)
                    for (int x = 0; x < TileSize; x++)
                    {
                        float u = (x + 0.5f) / TileSize * 2f - 1f, v = (y + 0.5f) / TileSize * 2f - 1f;
                        px[(ty * TileSize + y) * Size + tx * TileSize + x] = Shade(tile, u, v);
                    }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        static Color W(float a, float shade = 1f) => new Color(shade, shade, shade, Mathf.Clamp01(a));

        static Color Shade(int tile, float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u);
            switch (tile)
            {
                case Puff:
                {
                    float n = Noise(u * 3f + 7f, v * 3f) * 0.35f + Noise(u * 7f, v * 7f + 3f) * 0.15f;
                    float d = r - (0.62f + n * 0.5f);
                    float a = Soft(d, 0.18f);
                    float shade = 0.82f + 0.18f * Mathf.Clamp01(0.5f + v * 0.6f - u * 0.2f);
                    return W(a * 0.95f, shade);
                }
                case Blob:
                {
                    float lobes = 0.55f + 0.12f * Mathf.Sin(ang * 5f + 1.3f) + 0.06f * Mathf.Sin(ang * 9f);
                    float a = Aa((r - lobes) * 0.5f);
                    for (int i = 0; i < 6; i++)
                    {
                        float aa = i * 1.07f + 0.4f, dd = 0.72f + (i % 3) * 0.08f, rr = 0.07f + (i % 2) * 0.04f;
                        float dx = u - Mathf.Cos(aa) * dd, dy = v - Mathf.Sin(aa) * dd;
                        a = Mathf.Max(a, Aa((Mathf.Sqrt(dx * dx + dy * dy) - rr) * 0.5f));
                    }
                    float hl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(-0.2f, 0.22f)) / 0.22f);
                    return W(a, 0.85f + hl * 0.15f);
                }
                case Droplet:
                {
                    float d = Mathf.Sqrt(u * u + (v + 0.25f) * (v + 0.25f)) - 0.42f;
                    float cone = Mathf.Abs(u) - (0.42f * Mathf.Clamp01((0.85f - v) / 1.1f));
                    float sdf = v > -0.25f ? Mathf.Max(cone, v - 0.85f) : d;
                    sdf = Mathf.Min(sdf, d);
                    float hl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(-0.14f, -0.12f)) / 0.14f);
                    return W(Aa(sdf * 0.5f), 0.85f + hl * 0.15f);
                }
                case Bubble:
                {
                    float rim = Soft(Mathf.Abs(r - 0.78f) - 0.05f, 0.05f);
                    float fill = Soft(r - 0.78f, 0.04f) * 0.18f;
                    float hl = Soft(Vector2.Distance(new Vector2(u, v), new Vector2(-0.35f, 0.38f)) - 0.12f, 0.06f);
                    return W(Mathf.Max(rim * 0.9f, Mathf.Max(fill, hl)), 1f);
                }
                case Feather:
                {
                    float cv = v + 0.15f * u * u;
                    float half = 0.32f * Mathf.Sqrt(Mathf.Clamp01(1f - cv * cv)) * (0.8f + 0.2f * Mathf.Sin(cv * 9f));
                    float vane = Aa((Mathf.Abs(u) - half) * 0.5f) * (cv > -0.92f && cv < 0.92f ? 1f : 0f);
                    float barbs = 0.85f + 0.15f * Mathf.Sin((cv + Mathf.Abs(u) * 0.6f) * 40f);
                    float shaft = Aa((Mathf.Abs(u) - 0.025f) * 0.5f) * (cv < 0.95f && cv > -1f ? 1f : 0f);
                    return W(Mathf.Max(vane, shaft), shaft > 0.5f ? 0.7f : barbs);
                }
                case Star:
                {
                    float k = Mathf.Cos(Mathf.Repeat(ang + Mathf.PI / 2f, 2f * Mathf.PI / 5f) - Mathf.PI / 5f);
                    float rr = 0.42f / Mathf.Max(0.35f, Mathf.Lerp(0.55f, 1f, Mathf.Pow(k, 6f)));
                    float star = Aa((r - Mathf.Min(rr, 0.88f)) * 0.5f);
                    float glow = Soft(r - 0.6f, 0.4f) * 0.35f;
                    return W(Mathf.Max(star, glow), 1f);
                }
                case Twinkle:
                {
                    float ax = Mathf.Abs(u), ay = Mathf.Abs(v);
                    float rays = Mathf.Max(Mathf.Clamp01(1f - ax / 0.06f) * Mathf.Clamp01(1f - ay), Mathf.Clamp01(1f - ay / 0.06f) * Mathf.Clamp01(1f - ax));
                    float core = Soft(r - 0.12f, 0.1f);
                    return W(Mathf.Max(rays, core), 1f);
                }
                case Confetti:
                {
                    float qx = Mathf.Abs(u) - 0.5f, qy = Mathf.Abs(v) - 0.3f;
                    float sdf = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - 0.08f;
                    return W(Aa(sdf * 0.5f), 0.88f + 0.12f * (v > 0 ? 1f : 0f));
                }
                case Ring:
                {
                    float a = Soft(Mathf.Abs(r - 0.8f) - 0.06f, 0.1f);
                    return W(a, 1f);
                }
                case Snowflake:
                {
                    float best = 1f;
                    for (int i = 0; i < 6; i++)
                    {
                        float a0 = i * Mathf.PI / 3f;
                        Vector2 dir = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                        Vector2 p = new Vector2(u, v);
                        float along = Mathf.Clamp(Vector2.Dot(p, dir), 0f, 0.85f);
                        best = Mathf.Min(best, (p - dir * along).magnitude - 0.045f);
                        for (int b = 0; b < 2; b++)
                        {
                            Vector2 o = dir * (0.4f + b * 0.2f);
                            foreach (float s in new[] { 1f, -1f })
                            {
                                Vector2 bd = new Vector2(Mathf.Cos(a0 + s * 0.8f), Mathf.Sin(a0 + s * 0.8f));
                                float al = Mathf.Clamp(Vector2.Dot(p - o, bd), 0f, 0.18f);
                                best = Mathf.Min(best, (p - o - bd * al).magnitude - 0.03f);
                            }
                        }
                    }
                    return W(Aa(best * 0.5f), 1f);
                }
                case Swirl:
                {
                    float spiral = Mathf.Abs(Mathf.Repeat(ang / (2f * Mathf.PI) + r * 0.9f, 1f) - 0.5f);
                    float a = Soft(spiral - 0.06f, 0.05f) * Soft(r - 0.85f, 0.1f) * Mathf.Clamp01(r * 3f);
                    return W(a, 1f);
                }
                case Dot:
                    return W(Mathf.Exp(-r * r * 6f), 1f);
                case Burst:
                {
                    float spikes = 0.62f + 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 6f + 0.3f)), 3f) + 0.06f * Mathf.Sin(ang * 17f);
                    float sdf = r - spikes;
                    float a = Aa(sdf * 0.5f);
                    float inner = Aa((r - spikes + 0.12f) * 0.5f);
                    return W(a, Mathf.Lerp(0.55f, 1f, inner));
                }
                case Crown:
                {
                    float a = 0f;
                    for (int i = 0; i < 7; i++)
                    {
                        float x0 = -0.75f + i * 0.25f, h = 0.35f + 0.35f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                        float dx = u - x0, top = v - (-0.6f + h);
                        float col = Mathf.Max(Mathf.Abs(dx) - 0.06f * (1f - Mathf.Clamp01((v + 0.6f) / h)), Mathf.Max(top, -v - 0.6f));
                        a = Mathf.Max(a, Aa(col * 0.5f));
                        a = Mathf.Max(a, Aa((Vector2.Distance(new Vector2(u, v), new Vector2(x0, -0.6f + h + 0.12f)) - 0.07f) * 0.5f));
                    }
                    a = Mathf.Max(a, Aa((Mathf.Abs(v + 0.65f) - 0.08f) * 0.5f) * (Mathf.Abs(u) < 0.9f ? 1f : 0f));
                    return W(a, 0.95f);
                }
                case Wisp:
                {
                    float n = Noise(u * 2.5f + 3f, v * 2.5f + 1f);
                    float sdf = r - (0.55f + n * 0.35f);
                    float hole = Soft(Vector2.Distance(new Vector2(u, v), new Vector2(0.15f, -0.1f)) - 0.2f, 0.2f);
                    return W(Soft(sdf, 0.25f) * (1f - hole * 0.6f) * 0.85f, 0.9f);
                }
                case Chunk:
                {
                    float qx = Mathf.Abs(u) - 0.42f, qy = Mathf.Abs(v) - 0.42f;
                    float sdf = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - 0.18f;
                    float shade = u + v > 0.2f ? 1f : 0.78f;
                    return W(Aa(sdf * 0.5f), shade);
                }
            }
            return W(0f);
        }

        public static Material MakeMaterial(bool additive)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = new Material(sh != null ? sh : Shader.Find("Sprites/Default")) { name = additive ? "VfxAdditive" : "VfxAlpha" };
            ConfigureMaterial(m, additive, Get());
            return m;
        }

        public static void ConfigureMaterial(Material m, bool additive, Texture tex)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
        }
    }
}
