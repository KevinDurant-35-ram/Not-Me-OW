using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// UI Forge v2. Icons that depict game things are RENDERED FROM THE REAL 3D MODELS (toon shader, studio key/fill/rim
    /// lights, 2x supersampled, alpha recovered from a black/white double render), then turned into stickers: thick charcoal
    /// outline + soft drop shadow + optional painted accent (lightning, sparkles, tar, bomb, speed lines).
    /// Abstract glyphs (clock, flag, keys, mouse buttons, stamps, panels) are painted procedurally at 2x.
    /// Writes Assets/Generated/UI/*.png + UiSpriteLibrary.asset, and a contact sheet to Temp/UI_IconSheet.png.
    /// </summary>
    public static class UiForge
    {
        public const string Dir = "Assets/Generated/UI";
        public const string LibraryPath = Dir + "/UiSpriteLibrary.asset";
        const int IconSize = 256;

        class Part { public string model; public Vector3 pos; public float yaw; public float scale = 1f; public string branch; public Color? surface; }
        class Spec { public List<Part> parts = new List<Part>(); public float pitch = 18f; public float fill = 0.86f; public float camYaw; }

        static Spec S(string model, float yaw = 205f, float pitch = 18f, string branch = null) =>
            new Spec { pitch = pitch, parts = { new Part { model = model, yaw = yaw, branch = branch } } };

        static readonly Dictionary<string, Spec> Rendered = new Dictionary<string, Spec>
        {
            { "cat", S("Pests/Cat_LowPoly", 210f, 12f) },
            { "bird", S("Pests/Bird_LowPoly", 210f, 12f) },
            { "mouse", S("Pests/Mouse_LowPoly", 205f, 16f) },
            { "washer", S("Props/Prop_WashingMachine", 205f) },
            { "pot", S("Props/Prop_GasStoveAndPot", 200f, 30f, "SoupPot_Pivot") },
            { "fridge", S("Props/Prop_RetroFridge", 205f, 12f) },
            { "toilet", S("Props/Prop_VintageToilet", 210f, 20f) },
            { "fan", S("Props/Prop_ChandelierFan", 200f, 8f) },
            { "door", S("Props/Prop_FrontDoor", 200f, 8f) },
            { "bazooka", S("Viewmodels/Tool_PaintBazooka", 70f, 12f) },
            { "vacuum", S("Viewmodels/Tool_Vacuum", 70f, 12f) },
            { "roller", S("Viewmodels/Tool_PaintRoller", 215f, 10f) },
            { "spray", S("Viewmodels/Tool_SprayBottle", 205f, 8f) },
            { "brush", S("Viewmodels/Tool_WallpaperBrush", 210f, 12f) },
            { "hammer", S("Viewmodels/Tool_Hammer", 215f, 10f) },
            { "putty", S("Viewmodels/Tool_PuttyKnife", 210f, 10f) },
            { "mop", S("Viewmodels/Tool_Mop", 95f, 8f) },
            { "mallet", S("Viewmodels/Gadget_Mallet", 215f, 10f) },
            { "horn", S("Viewmodels/Gadget_AirHorn", 205f, 10f) },
            { "net", S("Viewmodels/Gadget_NetLauncher", 65f, 12f) },
            { "laser", S("Viewmodels/Gadget_LaserPointer", 65f, 14f) },
            { "nail", S("Props/Prop_Nail", 205f, 14f) },
            { "hand", S("Viewmodels/Painter_Hands", 180f, 5f, "Hand_R_Pivot") },
            { "glue", S("Props/Prop_GlueBucket", 205f, 18f) },
            { "fuse", S("Props/Prop_FuseBox", 195f, 6f) },
            { "window", S("Props/Prop_VintageWindow", 200f, 6f) },
            { "boot", S("Viewmodels/Painter_WorkBoot", 95f, 10f) },
            { "mopstick", S("Viewmodels/Painter_MopStick", 95f, 10f) },
            { "basket", S("Props/Prop_LaundryBasket", 205f, 22f) },
            { "closet", S("Props/Prop_LinenCloset", 205f, 8f) },
            { "supply", S("Props/Prop_SupplyStack", 205f, 24f) },
            { "trap", S("Props/Prop_Mousetrap", 215f, 38f) },
            { "varnish", new Spec { pitch = 22f, parts = { new Part { model = "Props/Prop_PaintBucket", yaw = 200f, surface = new Color(0.95f, 0.72f, 0.28f) } } } },
            { "tar", new Spec { pitch = 22f, parts = { new Part { model = "Props/Prop_PaintBucket", yaw = 200f, surface = new Color(0.07f, 0.07f, 0.08f) } } } },
            { "pigeon_bomb", S("Pests/Bird_LowPoly", 160f, 12f) },
            { "parkour", S("Pests/Cat_LowPoly", 115f, 10f) },
            { "clones", new Spec { pitch = 16f, parts = {
                new Part { model = "Pests/Mouse_LowPoly", yaw = 200f, pos = new Vector3(-0.16f, 0f, 0.05f), scale = 0.9f },
                new Part { model = "Pests/Mouse_LowPoly", yaw = 210f, pos = new Vector3(0.16f, 0f, 0.05f), scale = 0.9f },
                new Part { model = "Pests/Mouse_LowPoly", yaw = 205f, pos = new Vector3(0f, 0f, -0.06f) } } } },
        };

        [MenuItem("Tools/60s of Fun/Forge UI Sprites", priority = 30)]
        public static void ForgeMenu() { var lib = Forge(); Debug.Log("[60s] UiForge wrote " + lib.sprites.Count + " sprites to " + Dir); }

        static bool IsIcon(string n) => UiSpritePainter.Scale(n) > 1.5f;

        public static UiSpriteLibrary Forge()
        {
            Directory.CreateDirectory(Dir);
            var sheet = new List<Texture2D>();
            foreach (var n in UiSpritePainter.Names)
            {
                Texture2D tex = null;
                if (Rendered.TryGetValue(n, out var spec)) tex = RenderIcon(spec);
                if (tex == null) tex = UiSpritePainter.Paint(n);
                if (IsIcon(n))
                {
                    var overlay = UiSpritePainter.PaintOverlay(n);
                    if (overlay != null) { Over(tex, overlay); Object.DestroyImmediate(overlay); }
                    tex = Sticker(tex, n == "arrow_marker" || n == "check" || n == "key" || n.StartsWith("mouse_") ? 3 : 7);
                }
                File.WriteAllBytes(Path.Combine(Dir, n + ".png"), tex.EncodeToPNG());
                if (IsIcon(n)) sheet.Add(tex); else Object.DestroyImmediate(tex);
            }
            WriteContactSheet(sheet);
            foreach (var t in sheet) Object.DestroyImmediate(t);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var n in UiSpritePainter.Names)
            {
                string p = Dir + "/" + n + ".png";
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = UiSpritePainter.Border(n);
                ti.mipmapEnabled = IsIcon(n);
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = 100f;
                ti.SaveAndReimport();
            }
            var lib = AssetDatabase.LoadAssetAtPath<UiSpriteLibrary>(LibraryPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<UiSpriteLibrary>(); AssetDatabase.CreateAsset(lib, LibraryPath); }
            lib.sprites.Clear();
            foreach (var n in UiSpritePainter.Names)
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/" + n + ".png");
                if (s != null) lib.sprites.Add(s);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        // ===================================================================================== 3D icon rendering
        static Texture2D RenderIcon(Spec spec)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var tempMats = new List<Material>();
            try
            {
                var root = new GameObject("IconRoot");
                SceneManager.MoveGameObjectToScene(root, scene);
                foreach (var part in spec.parts)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetImportValidator.ModelRoot + part.model + ".fbx");
                    if (asset == null) return null;
                    var go = (GameObject)Object.Instantiate(asset, root.transform);
                    go.transform.localPosition = part.pos;
                    go.transform.localRotation = Quaternion.Euler(0, part.yaw, 0);
                    go.transform.localScale = Vector3.one * part.scale;
                    var branch = part.branch != null ? SfUtil.FindDeep(go.transform, part.branch) : null;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.transform.name.StartsWith("Eyelid")) r.enabled = false;
                        if (branch != null && !r.transform.IsChildOf(branch)) r.enabled = false;
                        if (part.surface.HasValue && r.transform.name == "Paint_Surface")
                        {
                            var mats = r.sharedMaterials;
                            for (int i = 0; i < mats.Length; i++) { var m = new Material(mats[i]); m.SetColor("_BaseColor", part.surface.Value); mats[i] = m; tempMats.Add(m); }
                            r.sharedMaterials = mats;
                        }
                    }
                }
                Light L(Vector3 euler, Color c, float intensity, bool shadows)
                {
                    var lg = new GameObject("Light");
                    SceneManager.MoveGameObjectToScene(lg, scene);
                    lg.transform.rotation = Quaternion.Euler(euler);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Directional; l.color = c; l.intensity = intensity; l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
                    return l;
                }
                L(new Vector3(38f, -35f, 0f), new Color(1f, 0.93f, 0.82f), 1.6f, false);
                L(new Vector3(15f, 140f, 0f), new Color(0.75f, 0.85f, 1f), 0.55f, false);

                var b = new Bounds();
                bool first = true;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled) continue;
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                if (first) return null;

                var camGo = new GameObject("IconCam");
                SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene;
                cam.cameraType = CameraType.Game;
                cam.fieldOfView = 20f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
                data.renderShadows = false;
                Vector3 dir = Quaternion.Euler(spec.pitch, 0f, 0f) * Vector3.forward;
                float radius = b.extents.magnitude;
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * (1f / spec.fill);
                camGo.transform.position = b.center - dir * dist;
                camGo.transform.rotation = Quaternion.LookRotation(dir);
                cam.nearClipPlane = Mathf.Max(0.005f, dist - radius * 3f);
                cam.farClipPlane = dist + radius * 3f;
                // auto-frame on the projected silhouette (long/thin props would otherwise be tiny)
                var corners = new List<Vector3>();
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled) continue;
                    var rb = r.bounds;
                    for (int i = 0; i < 8; i++)
                        corners.Add(rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                }
                for (int iter = 0; iter < 3; iter++)
                {
                    Vector2 mn = new Vector2(9, 9), mx = new Vector2(-9, -9);
                    foreach (var c in corners) { Vector3 v = cam.WorldToViewportPoint(c); mn = Vector2.Min(mn, v); mx = Vector2.Max(mx, v); }
                    Vector2 size = mx - mn, mid = (mn + mx) * 0.5f;
                    float frustumH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    camGo.transform.position += camGo.transform.right * (mid.x - 0.5f) * frustumH + camGo.transform.up * (mid.y - 0.5f) * frustumH;
                    float k = Mathf.Max(size.x, size.y) / 0.84f;
                    float newDist = dist * k;
                    camGo.transform.position += camGo.transform.forward * (dist - newDist);
                    dist = newDist;
                }
                cam.nearClipPlane = Mathf.Max(0.005f, dist - radius * 3f);
                cam.farClipPlane = dist + radius * 3f;

                int R = IconSize * 2;
                var black = Grab(cam, R, Color.black);
                var white = Grab(cam, R, Color.white);
                var outPx = new Color[IconSize * IconSize];
                for (int y = 0; y < IconSize; y++)
                    for (int x = 0; x < IconSize; x++)
                    {
                        Color acc = Color.clear;
                        for (int sy = 0; sy < 2; sy++)
                            for (int sx = 0; sx < 2; sx++)
                            {
                                int i = (y * 2 + sy) * R + (x * 2 + sx);
                                Color cb = black[i], cw = white[i];
                                float a = Mathf.Clamp01(1f - ((cw.r - cb.r) + (cw.g - cb.g) + (cw.b - cb.b)) / 3f);
                                acc += new Color(cb.r, cb.g, cb.b, a);   // premultiplied
                            }
                        acc /= 4f;
                        Color c = acc.a > 0.001f ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : Color.clear;
                        outPx[y * IconSize + x] = c;
                    }
                var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                tex.SetPixels(outPx);
                tex.Apply();
                return tex;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var m in tempMats) Object.DestroyImmediate(m);
            }
        }

        static Color[] Grab(Camera cam, int size, Color bg)
        {
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.backgroundColor = bg;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            Object.DestroyImmediate(t);
            return px;
        }

        // ===================================================================================== sticker post-process
        static void Over(Texture2D dst, Texture2D src)
        {
            if (src.width != dst.width) return;
            var d = dst.GetPixels(); var s = src.GetPixels();
            for (int i = 0; i < d.Length; i++)
            {
                float a = s[i].a;
                if (a <= 0f) continue;
                float oa = a + d[i].a * (1f - a);
                Color c = (s[i] * a + d[i] * d[i].a * (1f - a)) / Mathf.Max(oa, 1e-5f);
                c.a = oa;
                d[i] = c;
            }
            dst.SetPixels(d); dst.Apply();
        }

        /// <summary>Thick charcoal sticker outline (alpha dilation) + soft offset drop shadow under the art.</summary>
        static Texture2D Sticker(Texture2D src, int outlinePx)
        {
            int W = src.width, H = src.height;
            var s = src.GetPixels();
            var a = new float[W * H];
            for (int i = 0; i < a.Length; i++) a[i] = s[i].a;
            var dil = new float[W * H];
            int r = outlinePx;
            var ox = new List<int>(); var oy = new List<int>(); var ow = new List<float>();
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    float dd = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dd > r + 0.5f) continue;
                    ox.Add(dx); oy.Add(dy); ow.Add(Mathf.Clamp01(r + 0.5f - dd));
                }
            int n = ox.Count;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float m = 0f;
                    for (int k = 0; k < n && m < 0.999f; k++)
                    {
                        int xx = x + ox[k], yy = y + oy[k];
                        if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                        float v = a[yy * W + xx] * ow[k];
                        if (v > m) m = v;
                    }
                    dil[y * W + x] = m;
                }
            var outPx = new Color[W * H];
            Color ink = UiSpritePainter.Charcoal;
            const int sh = 6;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    int sx = x - sh / 2, sy = y + sh;
                    float shadow = (sx >= 0 && sy < H && sy >= 0) ? dil[sy * W + sx] * 0.35f : 0f;
                    Color c = new Color(0, 0, 0, shadow);
                    // outline over shadow
                    float oa = dil[i] + c.a * (1f - dil[i]);
                    Color oc = oa > 0f ? (ink * dil[i] + c * c.a * (1f - dil[i])) / oa : Color.clear; oc.a = oa;
                    // art over outline
                    float aa = s[i].a;
                    float fa = aa + oc.a * (1f - aa);
                    Color fc = fa > 0f ? (s[i] * aa + oc * oc.a * (1f - aa)) / fa : Color.clear; fc.a = fa;
                    outPx[i] = fc;
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(outPx);
            tex.Apply();
            Object.DestroyImmediate(src);
            return tex;
        }

        static void WriteContactSheet(List<Texture2D> icons)
        {
            if (icons.Count == 0) return;
            const int cell = 136, cols = 8;
            int rows = (icons.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGBA32, false);
            var bg = new Color[sheet.width * sheet.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color(0.33f, 0.26f, 0.22f, 1f);
            sheet.SetPixels(bg);
            for (int k = 0; k < icons.Count; k++)
            {
                var t = icons[k];
                int cx = (k % cols) * cell + 4, cy = (rows - 1 - k / cols) * cell + 4;
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        Color c = t.GetPixelBilinear((x + 0.5f) / 128f, (y + 0.5f) / 128f);
                        Color d = sheet.GetPixel(cx + x, cy + y);
                        sheet.SetPixel(cx + x, cy + y, Color.Lerp(d, new Color(c.r, c.g, c.b, 1f), c.a));
                    }
            }
            sheet.Apply();
            Directory.CreateDirectory("Temp");
            File.WriteAllBytes("Temp/UI_IconSheet.png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
