using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Tools > 60s of Fun > Build Full Vertical Slice. Idempotent one-click builder:
    /// layers, procedural surface textures, materials, UI forge, modifier cards, balance asset, URP volumes, and BOTH
    /// playable maps (Retro Flat + Sunny Loft: geometry, 3D-modeling assets, appliances, props, pests, painter + camera
    /// stack, lighting rig, game systems), each saved to its own scene, plus menu preview shots of every map.
    /// Map layouts live in MapLayouts.cs (same partial class).
    /// </summary>
    public static partial class SixtySecondsPrototypeBuilder
    {
        public static string ScenePath => ScenePathFor(MapId.RetroFlat);
        public static string ScenePathLoft => ScenePathFor(MapId.SunnyLoft);
        public static string ScenePathFor(MapId id) => "Assets/Scenes/" + MapCatalog.SceneNames[(int)id] + ".unity";
        const string LegacyScenePath = "Assets/Scenes/60sOfFun_VerticalSlice.unity";
        const string TexDir = "Assets/Generated/Textures";
        const string MatDir = "Assets/Generated/Materials";
        const float T = 0.15f;
        static float H = 3.1f;
        static MapId buildingMap;

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Transform apartment, props;
        static ModelHelper models;

        [MenuItem("Tools/60s of Fun/Build Full Vertical Slice", priority = 0)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            mats.Clear();
            EnsureLayers();
            PlayerSettings.runInBackground = true;
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            var report = AssetImportValidator.ValidateAll();
            log.AppendLine(report.text);
            GenerateTextures();
            BuildMaterials();
            var lib = UiForge.Forge();
            var cards = ModifierCardGenerator.Generate(lib);
            var balance = ModifierCardGenerator.EnsureBalance();

            // the single-scene build of earlier versions is superseded by one scene per map
            if (File.Exists(LegacyScenePath)) AssetDatabase.DeleteAsset(LegacyScenePath);
            var layouts = new MapLayout[] { new RetroFlat(), new SunnyLoft() };
            var paths = new List<string>();
            foreach (var layout in layouts)
            {
                log.AppendLine(BuildScene(layout, lib, cards, balance));
                paths.Add(layout.ScenePath);
            }
            SetBuildScenes(paths);
            foreach (var layout in layouts) CaptureMapPreview(layout, lib);
            EditorSceneManager.OpenScene(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[60s] Build Full Vertical Slice complete.\n" + log);
            return log.ToString();
        }

        static string BuildScene(MapLayout L, UiSpriteLibrary lib, List<ModifierCardSO> cards, GameBalanceConfig balance)
        {
            buildingMap = L.Id;
            H = L.ceiling;
            var profile = BuildVolumeProfile(L);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            models = new ModelHelper();

            // ---------------------------------------------------------------- lighting & environment
            var sky = Mat("Skybox_" + L.Id, () =>
            {
                var m = new Material(Shader.Find("Skybox/Procedural"));
                m.SetFloat("_SunSize", 0.06f); m.SetFloat("_AtmosphereThickness", L.atmosphere);
                m.SetColor("_SkyTint", L.skyTint); m.SetColor("_GroundColor", L.groundColor);
                m.SetFloat("_Exposure", L.skyExposure);
                return m;
            });
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = L.ambientSky;
            RenderSettings.ambientEquatorColor = L.ambientEquator;
            RenderSettings.ambientGroundColor = L.ambientGround;
            RenderSettings.fog = false;

            var sunGo = new GameObject("Sun_" + L.Id);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = L.sunColor;
            sun.intensity = L.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.LookRotation(L.sunDirection);
            RenderSettings.sun = sun;

            // v8 5.6: shadowless counter-light so the shadow side of pests/props is tinted, not muddy
            Light fill = null;
            if (L.fillIntensity > 0f)
            {
                var fillGo = new GameObject("Fill_" + L.Id);
                fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.color = L.fillColor;
                fill.intensity = L.fillIntensity;
                fill.shadows = LightShadows.None;
                fillGo.transform.rotation = Quaternion.LookRotation(L.fillDirection);
            }

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // ---------------------------------------------------------------- apartment
            apartment = new GameObject("Apartment").transform;
            props = new GameObject("Props").transform;
            props.SetParent(apartment, false);
            L.Shell();
            var backdrop = BuildWindowBackdrop(L);
            var zones = L.Zones();
            var rooms = L.Rooms();
            var lights = new List<Light>();
            var bulbs = new List<Renderer>();
            var refs = L.Props(lights, bulbs);
            var surface = apartment.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavMeshBootstrap.PestAgentTypeId;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            apartment.gameObject.AddComponent<NavMeshBootstrap>().surface = surface;
            var info = apartment.gameObject.AddComponent<MapInfo>();
            info.id = L.Id;
            info.displayName = MapCatalog.Names[(int)L.Id];
            info.tutorialMarker = Point(apartment, "TutorialMarker", L.tutorialMarker, Quaternion.identity);

            // ---------------------------------------------------------------- systems
            var sys = new GameObject("GameSystems");
            var input = sys.AddComponent<LocalPainterInput>();
            sys.AddComponent<SettingsManager>();
            var ms = sys.AddComponent<MatchStateController>();
            ms.balance = balance;
            ms.cardPool = cards;
            var tree = sys.AddComponent<UpgradeTreeController>();
            tree.nodes = ModifierCardGenerator.EnsureUpgradeNodes();
            ms.commandSourceBehaviour = input;
            sys.AddComponent<AudioManager>();
            var vfx = sys.AddComponent<JuiceVfxPool>();
            vfx.alphaMaterial = mats["VfxAlpha"];
            vfx.additiveMaterial = mats["VfxAdditive"];
            sys.AddComponent<FeelDirector>();
            // v9 tone pass: what pests wear / carry after a gag (ice cap, laundry sock, the stolen roller)
            var costumes = sys.AddComponent<PestCostumeLibrary>();
            costumes.iceCap = models.Asset("Props/Costume_IceCap");
            costumes.sockHat = models.Asset("Props/Costume_SockHat");
            costumes.stolenRoller = models.Asset("Viewmodels/Tool_PaintRoller");
            var mess = sys.AddComponent<EmergentMessSystem>();
            mess.decalMaterial = mats["Decal"];
            mess.glueMaterial = mats["Glue"];
            var coord = sys.AddComponent<PestCoordinator>();
            sys.AddComponent<TutorialController>();
            sys.AddComponent<TrailerCaptureTools>();
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(sys.transform, false);

            // ---------------------------------------------------------------- painter + URP camera stack
            var spawns = new GameObject("Spawns").transform;
            var painterSpawn = Point(spawns, "PainterSpawn", L.painterSpawn, Quaternion.Euler(0, L.painterYaw, 0));
            var painter = BuildPainter(input, out var mainCam, out var headlamp);
            painter.transform.SetPositionAndRotation(L.painterSpawn, Quaternion.Euler(0, L.painterYaw, 0));
            painter.orbitCenter = L.orbitCenter;
            ms.painter = painter;
            ms.painterSpawn = painterSpawn;

            var lighting = sys.AddComponent<ApartmentLightingController>();
            lighting.sun = sun;
            lighting.interiorLights = lights;
            lighting.bulbRenderers = bulbs;
            lighting.headlamp = headlamp;
            lighting.volume = vol;
            lighting.fuseSparkPoint = refs.fuseSpark;
            lighting.fill = fill;
            lighting.backdrop = backdrop;

            var ui = sys.AddComponent<StylizedUiController>();
            ui.library = lib;
            ui.worldCamera = mainCam;

            // ---------------------------------------------------------------- pests
            var pestRoot = new GameObject("Pests").transform;
            var cat = BuildPest<CatPestAI>(pestRoot, "Pests/Cat_LowPoly", "Cat", Point(spawns, "CatSpawn", L.catSpawn, Quaternion.Euler(0, L.catYaw, 0)), 1f, coord);
            cat.perchPoints = refs.perches.ToArray();
            BuildPest<BirdPestAI>(pestRoot, "Pests/Bird_LowPoly", "Bird", Point(spawns, "BirdSpawn", L.birdSpawn, Quaternion.Euler(0, L.birdYaw, 0)), 1f, coord);
            var mouse = BuildPest<MousePestAI>(pestRoot, "Pests/Mouse_LowPoly", "Mouse", Point(spawns, "MouseSpawn", refs.vents[0].position, refs.vents[0].rotation), 1f, coord);
            mouse.ventPoints = refs.vents.ToArray();
            for (int i = 0; i < 2; i++)
            {
                var d = BuildPest<MousePestAI>(pestRoot, "Pests/Mouse_LowPoly", "DecoyMouse_" + (i + 1), Point(spawns, "DecoySpawn" + i, refs.vents[(i + 1) % refs.vents.Count].position, Quaternion.identity), 0.78f, coord);
                d.isDecoy = true;
                d.ventPoints = refs.vents.ToArray();
            }

            // ---------------------------------------------------------------- save
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, L.ScenePath);
            return string.Format("Scene saved: {0} | zones={1} rooms={2} lights={3} cards={4} models={5}/{6} (fallbacks={7})",
                L.ScenePath, zones.Count, rooms.Count, lights.Count, cards.Count, models.loaded, models.loaded + models.fallbacks, models.fallbacks);
        }

        /// <summary>Renders a menu thumbnail of every map (interior hero angle) into the UI sprite library.</summary>
        static void CaptureMapPreview(MapLayout L, UiSpriteLibrary lib)
        {
            EditorSceneManager.OpenScene(L.ScenePath);
            var go = new GameObject("__PreviewCam");
            var cam = go.AddComponent<Camera>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.fieldOfView = 68f; cam.nearClipPlane = 0.05f;
            cam.cullingMask = ~(1 << SfLayers.Viewmodel);
            go.transform.position = L.previewEye;
            go.transform.LookAt(L.previewLook);
            const int W = 640, Hh = 360;
            var rt = RenderTexture.GetTemporary(W, Hh, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, Hh, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, Hh), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(go);
            string name = MapCatalog.PreviewSprites[(int)L.Id];
            string path = UiForge.Dir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            lib = AssetDatabase.LoadAssetAtPath<UiSpriteLibrary>(UiForge.LibraryPath); // re-fetch: scene switches unload the old handle
            lib.sprites.RemoveAll(s => s == null || s.name == name);
            if (sprite != null) lib.sprites.Add(sprite);
            EditorUtility.SetDirty(lib);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        // =========================================================================================== layers
        public static void EnsureLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            foreach (var name in new[] { SfLayers.ViewmodelName, SfLayers.PestName })
            {
                bool exists = false;
                for (int i = 8; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).stringValue == name) exists = true;
                if (exists) continue;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    var sp = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(sp.stringValue)) { sp.stringValue = name; break; }
                }
            }
            tm.ApplyModifiedProperties();
        }

        static void SetBuildScenes(List<string> paths)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => paths.Contains(s.path) || s.path == LegacyScenePath || !File.Exists(s.path));
            for (int i = paths.Count - 1; i >= 0; i--) list.Insert(0, new EditorBuildSettingsScene(paths[i], true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // =========================================================================================== textures
        static float Hash(int x, int y, int s) { unchecked { int h = x * 374761393 + y * 668265263 + s * 982451653; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
        static float VNoise(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, s), Hash(xi + 1, yi, s), u), Mathf.Lerp(Hash(xi, yi + 1, s), Hash(xi + 1, yi + 1, s), u), v);
        }
        static float Fbm(float x, float y, int s) => VNoise(x, y, s) * 0.55f + VNoise(x * 2.1f, y * 2.1f, s + 1) * 0.28f + VNoise(x * 4.3f, y * 4.3f, s + 2) * 0.17f;
        static float TileNoise(float u, float v, float freq, int s)
        {
            // seamless by blending wrapped samples
            float a = Fbm(u * freq, v * freq, s), b = Fbm((u - 1) * freq, v * freq, s), c = Fbm(u * freq, (v - 1) * freq, s), d = Fbm((u - 1) * freq, (v - 1) * freq, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        delegate Color PixelFn(float u, float v);

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * h).magnitude;
        }

        static void WriteTex(string name, int size, PixelFn fn, bool alpha = false)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = fn((x + 0.5f) / size, (y + 0.5f) / size);
            t.SetPixels(px);
            t.Apply();
            string p = TexDir + "/" + name + ".png";
            File.WriteAllBytes(p, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = alpha;
            ti.anisoLevel = 4;
            ti.SaveAndReimport();
        }

        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + n + ".png");

        static void GenerateTextures()
        {
            const int S = 256;
            WriteTex("old_plaster", S, (u, v) =>
            {
                float n = TileNoise(u, v, 6, 1), stain = TileNoise(u, v, 2, 9);
                Color c = Color.Lerp(new Color(0.8f, 0.73f, 0.6f), new Color(0.66f, 0.58f, 0.46f), n);
                c = Color.Lerp(c, new Color(0.55f, 0.48f, 0.36f), Mathf.Clamp01((stain - 0.62f) * 4f));
                // sparse hairline cracks only where a low-frequency mask allows them
                float crack = Mathf.Abs(TileNoise(u, v, 4, 3) - 0.5f);
                if (crack < 0.006f && TileNoise(u, v, 1.5f, 77) > 0.62f) c *= 0.6f;
                return c;
            });
            WriteTex("wall_plaster", S, (u, v) =>
            {
                float n = TileNoise(u, v, 5, 81);
                return Color.Lerp(new Color(0.97f, 0.93f, 0.84f), new Color(0.9f, 0.85f, 0.75f), n);
            });
            WriteTex("old_wallpaper", S, (u, v) =>
            {
                float stripe = Mathf.Repeat(u * 8f, 1f) < 0.5f ? 1f : 0f;
                Color baseC = Color.Lerp(new Color(0.84f, 0.72f, 0.66f), new Color(0.76f, 0.62f, 0.58f), stripe);
                float n = TileNoise(u, v, 5, 4);
                baseC *= 0.9f + n * 0.15f;
                float peel = TileNoise(u, v, 3, 7);
                if (peel > 0.66f) baseC = Color.Lerp(new Color(0.78f, 0.74f, 0.64f), new Color(0.6f, 0.55f, 0.45f), TileNoise(u, v, 12, 8));
                float damp = TileNoise(u, v, 1.5f, 12);
                return Color.Lerp(baseC, new Color(0.55f, 0.48f, 0.38f), Mathf.Clamp01((damp - 0.6f) * 3f));
            });
            WriteTex("old_boards", S, (u, v) =>
            {
                float plank = Mathf.Floor(v * 5f);
                float off = Hash((int)plank, 0, 3);
                float grain = TileNoise(Mathf.Repeat(u + off, 1f), v, 18, 5);
                Color c = Color.Lerp(new Color(0.55f, 0.52f, 0.48f), new Color(0.42f, 0.4f, 0.37f), grain);
                c *= 0.85f + Hash((int)plank, 1, 4) * 0.2f;
                if (Mathf.Repeat(v * 5f, 1f) < 0.035f) c *= 0.4f;
                return c;
            });
            WriteTex("old_tiles", S, (u, v) =>
            {
                float gx = Mathf.Repeat(u * 4f, 1f), gy = Mathf.Repeat(v * 4f, 1f);
                bool grout = gx < 0.04f || gy < 0.04f;
                float n = TileNoise(u, v, 8, 6);
                Color c = grout ? new Color(0.25f, 0.23f, 0.2f) : Color.Lerp(new Color(0.7f, 0.68f, 0.6f), new Color(0.55f, 0.52f, 0.45f), n);
                if (Mathf.Abs(TileNoise(u, v, 3, 2) - 0.5f) < 0.006f && TileNoise(u, v, 1.5f, 78) > 0.6f) c *= 0.55f;
                return c;
            });
            WriteTex("clean_paint", S, (u, v) =>
            {
                float stipple = TileNoise(u, v, 40, 10);
                return Color.white * (0.93f + stipple * 0.07f);
            });
            WriteTex("clean_wallpaper", S, (u, v) =>
            {
                float x = Mathf.Repeat(u * 4f, 1f) - 0.5f, y = Mathf.Repeat(v * 4f, 1f) - 0.5f;
                float diamond = Mathf.Abs(x) + Mathf.Abs(y);
                Color cream = new Color(1f, 0.95f, 0.84f), teal = new Color(0.25f, 0.62f, 0.6f), mustard = new Color(0.95f, 0.7f, 0.24f);
                if (diamond < 0.2f) return mustard;
                if (diamond < 0.26f) return teal;
                if (Mathf.Abs(diamond - 0.45f) < 0.025f) return teal * 0.9f;
                return cream;
            });
            WriteTex("clean_oak", S, (u, v) =>
            {
                float plank = Mathf.Floor(v * 4f);
                float off = Hash((int)plank, 2, 8);
                float grain = TileNoise(Mathf.Repeat(u + off, 1f), v, 14, 11);
                Color c = Color.Lerp(new Color(0.7f, 0.54f, 0.4f), new Color(0.58f, 0.43f, 0.31f), grain); // v8: one step less saturated
                if (Mathf.Repeat(v * 4f, 1f) < 0.025f) c *= 0.6f;
                return c;
            });
            WriteTex("clean_tile", S, (u, v) =>
            {
                int gx = (int)(u * 4f), gy = (int)(v * 4f);
                float fx = Mathf.Repeat(u * 4f, 1f), fy = Mathf.Repeat(v * 4f, 1f);
                if (fx < 0.03f || fy < 0.03f) return new Color(0.85f, 0.83f, 0.78f);
                return (gx + gy) % 2 == 0 ? new Color(0.5f, 0.86f, 0.74f) : new Color(1f, 0.96f, 0.88f);
            });
            WriteTex("sabotage", S, (u, v) =>
            {
                float mud = TileNoise(u, v, 5, 21);
                Color c = Color.Lerp(new Color(0.56f, 0.36f, 0.24f), new Color(0.44f, 0.27f, 0.18f), mud);  // v8: readable cartoon mud
                for (int k = 0; k < 3; k++)
                {
                    float cx = 0.3f + k * 0.12f;
                    float claw = Mathf.Abs(Mathf.Repeat(u + v * 0.35f, 0.5f) - cx * 0.5f - 0.1f);
                    if (claw < 0.012f) c = new Color(0.3f, 0.15f, 0.12f);
                }
                float paw = TileNoise(u, v, 9, 23);
                if (paw > 0.72f) c = Color.Lerp(c, new Color(0.34f, 0.2f, 0.14f), 0.7f);
                c.a = Mathf.Clamp01(0.55f + mud * 0.6f);
                return c;
            }, true);
            WriteTex("hall_wallpaper", S, (u, v) =>
            {
                float x = Mathf.Repeat(u * 6f, 1f) - 0.5f, y = Mathf.Repeat(v * 6f + (Mathf.Floor(u * 6f) % 2) * 0.5f, 1f) - 0.5f;
                float d = Mathf.Sqrt(x * x + y * y);
                Color c = new Color(0.93f, 0.86f, 0.72f) * (0.95f + TileNoise(u, v, 10, 30) * 0.08f);
                if (d < 0.09f) c = new Color(0.36f, 0.62f, 0.58f);
                if (Mathf.Repeat(u * 12f, 1f) < 0.04f) c *= 0.94f;
                return c;
            });
            WriteTex("parquet", S, (u, v) =>
            {
                int bx = (int)(u * 4f), by = (int)(v * 8f);
                bool flip = ((bx + by) % 2) == 0;
                float g = TileNoise(flip ? u : v, flip ? v : u, 16, 40 + bx);
                Color c = Color.Lerp(new Color(0.6f, 0.46f, 0.34f), new Color(0.48f, 0.36f, 0.26f), g); // v8 palette shift
                c *= 0.9f + Hash(bx, by, 41) * 0.18f;
                if (Mathf.Repeat(u * 4f, 1f) < 0.02f || Mathf.Repeat(v * 8f, 1f) < 0.04f) c *= 0.65f;
                return c;
            });
            WriteTex("bath_tiles", S, (u, v) =>
            {
                float fx = Mathf.Repeat(u * 8f, 1f), fy = Mathf.Repeat(v * 8f, 1f);
                if (fx < 0.05f || fy < 0.05f) return new Color(0.7f, 0.72f, 0.74f);
                return new Color(0.94f, 0.96f, 0.97f) * (0.97f + TileNoise(u, v, 20, 50) * 0.04f);
            });
            // branching plaster crack (alpha) for putty work spots
            WriteTex("crack", S, (u, v) =>
            {
                float best = 1f;
                Vector2 p = new Vector2(u, v);
                Vector2[] pts = { new Vector2(0.08f, 0.55f), new Vector2(0.3f, 0.46f), new Vector2(0.48f, 0.6f), new Vector2(0.7f, 0.42f), new Vector2(0.93f, 0.5f) };
                for (int i = 0; i < pts.Length - 1; i++) best = Mathf.Min(best, SegDist(p, pts[i], pts[i + 1]) - 0.012f * (1f - Mathf.Abs(u - 0.5f)));
                best = Mathf.Min(best, SegDist(p, new Vector2(0.48f, 0.6f), new Vector2(0.55f, 0.85f)) - 0.006f);
                best = Mathf.Min(best, SegDist(p, new Vector2(0.3f, 0.46f), new Vector2(0.22f, 0.2f)) - 0.006f);
                best = Mathf.Min(best, SegDist(p, new Vector2(0.7f, 0.42f), new Vector2(0.78f, 0.18f)) - 0.005f);
                float a = Mathf.Clamp01(0.5f - best * 256f);
                float halo = Mathf.Clamp01(1f - best / 0.06f) * 0.25f;
                return new Color(1f, 1f, 1f, Mathf.Max(a, halo));
            }, true);
            WriteTex("concrete", S, (u, v) => Color.Lerp(new Color(0.55f, 0.54f, 0.52f), new Color(0.42f, 0.41f, 0.4f), TileNoise(u, v, 8, 60)));
            WriteTex("ceiling", S, (u, v) => new Color(0.96f, 0.93f, 0.86f) * (0.96f + TileNoise(u, v, 6, 70) * 0.05f));
            // ---- Sunny Loft
            WriteTex("white_brick", S, (u, v) =>
            {
                float row = Mathf.Floor(v * 8f);
                float bu = Mathf.Repeat(u * 4f + (row % 2f) * 0.5f, 1f), bv = Mathf.Repeat(v * 8f, 1f);
                bool mortar = bu < 0.04f || bv < 0.08f;
                float n = TileNoise(u, v, 12, 90);
                Color c = mortar ? new Color(0.84f, 0.82f, 0.78f) : Color.Lerp(new Color(0.98f, 0.97f, 0.94f), new Color(0.9f, 0.88f, 0.84f), n);
                c *= 0.97f + Hash((int)(u * 4f + (row % 2f) * 0.5f), (int)row, 91) * 0.05f;
                return c;
            });
            WriteTex("herringbone", S, (u, v) =>
            {
                float x = u * 8f, y = v * 8f;
                int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
                bool dir = ((cx + cy) & 1) == 0;
                float along = dir ? Mathf.Repeat(x + y * 0.5f, 1f) : Mathf.Repeat(y + x * 0.5f, 1f);
                float g = TileNoise(dir ? u : v, dir ? v : u, 22, 92 + (cx & 3));
                Color c = Color.Lerp(new Color(0.8f, 0.67f, 0.52f), new Color(0.68f, 0.56f, 0.43f), g); // v8 palette shift
                c *= 0.92f + Hash(cx, cy, 93) * 0.14f;
                if (along < 0.04f || Mathf.Repeat(dir ? y : x, 1f) < 0.05f) c *= 0.72f;
                return c;
            });
            WriteTex("lawn", S, (u, v) => Color.Lerp(new Color(0.42f, 0.7f, 0.33f), new Color(0.3f, 0.56f, 0.26f), TileNoise(u, v, 10, 94)));
            WriteTex("loft_facade", S, (u, v) =>
            {
                float row = Mathf.Floor(v * 10f);
                float bu = Mathf.Repeat(u * 5f + (row % 2f) * 0.5f, 1f), bv = Mathf.Repeat(v * 10f, 1f);
                Color c = Color.Lerp(new Color(0.72f, 0.36f, 0.26f), new Color(0.6f, 0.28f, 0.2f), TileNoise(u, v, 9, 95));
                if (bu < 0.04f || bv < 0.08f) c = new Color(0.82f, 0.78f, 0.72f);
                return c;
            });
        }

        // =========================================================================================== materials
        static Material Mat(string name, System.Func<Material> make)
        {
            if (mats.TryGetValue(name, out var m) && m != null) return m;
            string p = MatDir + "/M_" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(p);
            var fresh = make();
            fresh.name = "M_" + name;
            if (existing != null)
            {
                existing.shader = fresh.shader;
                existing.CopyPropertiesFromMaterial(fresh);
                existing.shaderKeywords = fresh.shaderKeywords;
                existing.renderQueue = fresh.renderQueue;
                existing.SetShaderPassEnabled("SRPDefaultUnlit", fresh.GetShaderPassEnabled("SRPDefaultUnlit"));
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
                m = existing;
            }
            else { AssetDatabase.CreateAsset(fresh, p); m = fresh; }
            mats[name] = m;
            return m;
        }

        static Material Lit(string name, Color c, string tex = null, float smooth = 0.25f, Vector2? tiling = null)
        {
            // v8: room surfaces use the same cel shader as the props (2 bands, warm shadow tint, no outline pass -
            // big planes do not get an inverted hull, which also keeps the draw-call count of the shell unchanged)
            return Mat(name, () =>
            {
                var m = new Material(Shader.Find(AssetImportValidator.ToonShaderName));
                // the cel ramp adds full light + 0.85 ambient on top of the albedo (URP/Lit was energy conserving):
                // pre-darken so white brick / tiles / plaster do not clip to pure white under the loft sun
                m.SetColor("_BaseColor", new Color(c.r * 0.76f, c.g * 0.76f, c.b * 0.74f, c.a));
                m.SetFloat("_Bands", 2f);
                m.SetColor("_ShadowTint", new Color(0.72f, 0.62f, 0.66f));
                m.SetFloat("_RampThreshold", 0.45f);
                m.SetFloat("_RampSmooth", 0.12f);
                m.SetFloat("_SpecStrength", smooth * 0.35f);
                m.SetFloat("_Gloss", Mathf.Lerp(12f, 80f, smooth));
                m.SetFloat("_RimStrength", 0f);
                m.SetFloat("_OutlineWidth", 0f);
                m.SetShaderPassEnabled("SRPDefaultUnlit", false);
                if (tex != null) { m.SetTexture("_BaseMap", Tex(tex)); m.mainTextureScale = tiling ?? Vector2.one; m.SetTextureScale("_BaseMap", tiling ?? Vector2.one); }
                return m;
            });
        }

        static Material Reno(string name, string oldTex, string cleanTex, float cleanSmooth, int stripes)
        {
            return Mat(name, () =>
            {
                var m = new Material(Shader.Find("SixtyFun/RenovationSurface"));
                m.SetTexture("_OldTex", Tex(oldTex));
                m.SetTexture("_CleanTex", Tex(cleanTex));
                m.SetTexture("_SabotageTex", Tex("sabotage"));
                m.SetTexture("_MidTex", Tex("clean_paint"));
                m.SetFloat("_CleanSmoothness", cleanSmooth);
                m.SetFloat("_WipeStripes", stripes);
                return m;
            });
        }

        static void BuildMaterials()
        {
            Reno("Reno_Paint", "old_plaster", "clean_paint", 0.62f, 7);
            Reno("Reno_Wallpaper", "old_wallpaper", "clean_wallpaper", 0.35f, 5);
            Reno("Reno_Wood", "old_boards", "clean_oak", 0.7f, 6);
            Reno("Reno_Tile", "old_tiles", "clean_tile", 0.78f, 6);
            Lit("WallPlaster", new Color(1f, 0.97f, 0.9f), "wall_plaster", 0.15f, new Vector2(1.5f, 1.5f));
            Lit("HallWallpaper", Color.white, "hall_wallpaper", 0.2f, new Vector2(2f, 2f));
            Lit("BathTiles", Color.white, "bath_tiles", 0.65f, new Vector2(2f, 2f));
            Lit("Parquet", Color.white, "parquet", 0.5f, new Vector2(2f, 2f));
            Lit("Ceiling", Color.white, "ceiling", 0.05f, new Vector2(4f, 4f));
            Lit("Concrete", Color.white, "concrete", 0.1f, new Vector2(2f, 2f));
            Lit("Baseboard", new Color(0.95f, 0.92f, 0.84f), null, 0.55f);
            Lit("DoorTrim", new Color(0.97f, 0.94f, 0.86f), null, 0.5f);
            Lit("Facade", new Color(0.78f, 0.62f, 0.5f), "old_plaster", 0.1f, new Vector2(3f, 3f));
            Lit("FacadeWindow", new Color(0.35f, 0.45f, 0.55f), null, 0.85f);
            Lit("PaintYellow", new Color(1f, 0.83f, 0.36f), null, 0.75f);
            Lit("PaintCoral", new Color(1f, 0.43f, 0.38f), null, 0.75f);
            Lit("Debris", new Color(0.79f, 0.65f, 0.42f), null, 0.1f);
            Lit("LoftBrick", Color.white, "white_brick", 0.1f, new Vector2(1.5f, 1.5f));
            Lit("LoftPlaster", new Color(0.98f, 0.98f, 0.96f), "wall_plaster", 0.12f, new Vector2(1.5f, 1.5f));
            Lit("Herringbone", Color.white, "herringbone", 0.55f, new Vector2(1.5f, 1.5f));
            Lit("Lawn", Color.white, "lawn", 0.05f, new Vector2(20f, 20f));
            Lit("Street", new Color(0.36f, 0.3f, 0.31f), null, 0.05f); // v8 5.6: street below the RetroFlat windows
            Lit("LoftFacade", Color.white, "loft_facade", 0.1f, new Vector2(4f, 4f));
            Lit("TreeTrunk", new Color(0.45f, 0.3f, 0.2f), null, 0.1f);
            Lit("TreeLeaves", new Color(0.36f, 0.66f, 0.32f), null, 0.15f);
            Lit("TreeLeavesLight", new Color(0.55f, 0.78f, 0.36f), null, 0.15f);
            Lit("LoftTrim", new Color(0.18f, 0.2f, 0.24f), null, 0.4f);
            Mat("Crack", () => { var m = EmergentMessSystem.MakeTransparentUnlit("Crack"); m.SetTexture("_BaseMap", Tex("crack")); m.mainTexture = Tex("crack"); m.SetColor("_BaseColor", new Color(0.25f, 0.18f, 0.12f, 0.95f)); return m; });
            Mat("Putty", () => { var m = new Material(Shader.Find("SixtyFun/ToonLit")); m.SetColor("_BaseColor", new Color(0.99f, 0.96f, 0.88f)); m.SetFloat("_OutlineWidth", 0.4f); m.SetFloat("_SpecStrength", 0.4f); return m; });
            var atlas = VfxAtlasAsset();
            Mat("VfxAlpha", () => { var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); VfxAtlas.ConfigureMaterial(m, false, atlas); return m; });
            Mat("VfxAdditive", () => { var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); VfxAtlas.ConfigureMaterial(m, true, atlas); return m; });
            Mat("Decal", () => EmergentMessSystem.MakeTransparentUnlit("Decal"));
            Mat("Glue", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(1f, 0.96f, 0.78f));
                m.SetFloat("_Smoothness", 0.95f);
                return m;
            });
            AssetDatabase.SaveAssets();
        }

        /// <summary>Writes the procedural 4x4 particle atlas as a real texture asset (mipmapped, clamp).</summary>
        static Texture2D VfxAtlasAsset()
        {
            string p = TexDir + "/vfx_atlas.png";
            var tex = VfxAtlas.Build();
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static Texture2D JuiceVfxPoolTexture()
        {
            string p = TexDir + "/soft_dot.png";
            if (!File.Exists(p))
            {
                File.WriteAllBytes(p, JuiceVfxPool.SoftDot().EncodeToPNG());
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        // ------------------------------------------------------------------ v8 5.6 painted window backdrop
        // Must match Tools/Textures/backdrops.py (Y0/Y1 of the panorama mapping).
        const float BackdropRadius = 36f, BackdropY0 = -4f, BackdropY1 = 26f;
        const string BackdropTexDir = "Assets/Art/Textures/Backdrops";

        /// <summary>
        /// Inward-facing unlit cylinder around the apartment carrying the painted panorama from
        /// Tools/Textures/backdrops.py, so every window shows a toon city instead of the procedural sky.
        /// No collider, no shadows, one draw call. Returns its renderer (dimmed during blackouts).
        /// </summary>
        static Renderer BuildWindowBackdrop(MapLayout L)
        {
            string texPath = BackdropTexDir + "/T_Backdrop_" + L.Id + ".png";
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[60s] missing backdrop " + texPath + " (run Tools/Textures/backdrops.py)"); return null; }
            if (ti.wrapModeU != TextureWrapMode.Repeat || ti.wrapModeV != TextureWrapMode.Clamp || ti.maxTextureSize != 2048)
            {
                ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true; ti.sRGBTexture = true; ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = Mat("Backdrop_" + L.Id, () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
                m.SetColor("_BaseColor", Color.white);
                m.SetTextureScale("_BaseMap", new Vector2(2f, 1f)); // panorama twice around the ring
                return m;
            });

            string meshPath = "Assets/Generated/60sOfFun_BackdropRing.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                const int seg = 64;
                mesh = new Mesh { name = "BackdropRing" };
                var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[seg * 6];
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg, x = Mathf.Cos(a) * BackdropRadius, z = Mathf.Sin(a) * BackdropRadius;
                    v[i * 2] = new Vector3(x, BackdropY0, z); v[i * 2 + 1] = new Vector3(x, BackdropY1, z);
                    uv[i * 2] = new Vector2(1f - (float)i / seg, 0f); uv[i * 2 + 1] = new Vector2(1f - (float)i / seg, 1f);
                }
                for (int i = 0; i < seg; i++)
                {   // wound to face the centre
                    int b = i * 2, t = i * 6;
                    tri[t] = b; tri[t + 1] = b + 2; tri[t + 2] = b + 1;
                    tri[t + 3] = b + 2; tri[t + 4] = b + 3; tri[t + 5] = b + 1;
                }
                mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            var go = new GameObject("WindowBackdrop_" + L.Id);
            go.transform.SetParent(apartment, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return r;
        }

        static VolumeProfile BuildVolumeProfile(MapLayout L)
        {
            string p = "Assets/Generated/60sOfFun_VolumeProfile_" + L.Id + ".asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(p) != null) AssetDatabase.DeleteAsset(p);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, p);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.6f); bloom.clamp.Override(6f); bloom.tint.Override(L.bloomTint);
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(L.postExposure); ca.contrast.Override(10f); ca.saturation.Override(L.saturation); ca.colorFilter.Override(L.colorFilter);
            var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(L.temperature);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f); vig.color.Override(L.vignetteColor);
            foreach (var c in prof.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, prof); }
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();
            return prof;
        }

        // =========================================================================================== geometry helpers
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material m, bool isStatic = true, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        struct Opening { public float center, width, bottom, top; public Opening(float c, float w, float b, float t) { center = c; width = w; bottom = b; top = t; } }

        /// <summary>Wall along a->b (XZ) with door/window/arch openings (u measured from a). Adds baseboards on both faces.</summary>
        static void Wall(string name, Vector3 a, Vector3 b, Material m, bool baseboards = true, params Opening[] ops)
        {
            var parent = new GameObject(name).transform;
            parent.SetParent(apartment, false);
            Vector3 dir = (b - a); float len = dir.magnitude; dir /= len;
            Vector3 normal = Vector3.Cross(Vector3.up, dir);
            var list = new List<Opening>(ops);
            list.Sort((x, y) => x.center.CompareTo(y.center));
            float cursor = 0f;
            int k = 0;
            void Seg(float u0, float u1, float y0, float y1)
            {
                if (u1 - u0 < 0.01f || y1 - y0 < 0.01f) return;
                Vector3 c = a + dir * ((u0 + u1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
                var go = Box(name + "_" + (k++), parent, c, new Vector3(u1 - u0 + (u0 <= 0.001f || u1 >= len - 0.001f ? T : 0f), y1 - y0, T), m);
                go.transform.rotation = Quaternion.LookRotation(normal);
                go.transform.localScale = new Vector3(u1 - u0 + 0.0f, y1 - y0, T);
            }
            void Base(float u0, float u1)
            {
                if (!baseboards || u1 - u0 < 0.05f) return;
                foreach (float side in new[] { 1f, -1f })
                {
                    // 0.08 deep, front face 0.05 proud of the wall surface (back face buried in the wall => no coplanar faces)
                    Vector3 c = a + dir * ((u0 + u1) * 0.5f) + normal * side * (T * 0.5f + 0.01f) + Vector3.up * 0.06f;
                    var bb = Box(name + "_Baseboard", parent, c, Vector3.one, mats["Baseboard"]);
                    bb.transform.rotation = Quaternion.LookRotation(normal);
                    bb.transform.localScale = new Vector3(u1 - u0, 0.12f, 0.08f);
                    Object.DestroyImmediate(bb.GetComponent<Collider>());
                }
            }
            foreach (var o in list)
            {
                float u0 = o.center - o.width * 0.5f, u1 = o.center + o.width * 0.5f;
                Seg(cursor - (cursor <= 0.001f ? T * 0.5f : 0f), u0, 0f, H);
                Base(cursor, u0);
                Seg(u0, u1, o.top, H);
                if (o.bottom > 0.01f) Seg(u0, u1, 0f, o.bottom);
                // trim around openings, proud by 0.05
                if (o.bottom < 0.01f)
                {
                    foreach (float side in new[] { 1f, -1f })
                    {
                        var trim = Box(name + "_Trim", parent, a + dir * o.center + normal * side * (T * 0.5f + 0.01f) + Vector3.up * (o.top + 0.05f), Vector3.one, mats["DoorTrim"], true, false);
                        trim.transform.rotation = Quaternion.LookRotation(normal);
                        trim.transform.localScale = new Vector3(o.width + 0.2f, 0.1f, 0.08f);
                        foreach (float edge in new[] { u0 - 0.045f, u1 + 0.045f })
                        {
                            var jamb = Box(name + "_Casing", parent, a + dir * edge + normal * side * (T * 0.5f + 0.01f)
                                + Vector3.up * (o.top * 0.5f), new Vector3(0.09f, o.top, 0.08f), mats["DoorTrim"], true, false);
                            jamb.transform.rotation = trim.transform.rotation;
                        }
                    }
                }
                cursor = u1;
            }
            Seg(cursor, len + T * 0.5f, 0f, H);
            Base(cursor, len);
            if (buildingMap == MapId.RetroFlat && baseboards)
            {
                var cornice = Box(name + "_Cornice", parent, (a + b) * 0.5f + Vector3.up * (H - 0.055f),
                    new Vector3(len, 0.11f, T + 0.09f), mats["DoorTrim"], true, false);
                cornice.transform.rotation = Quaternion.LookRotation(normal);
            }
        }

        static void Floor(string name, float x0, float x1, float z0, float z1, Material m)
        {
            var go = Box(name, apartment, new Vector3((x0 + x1) * 0.5f, -0.05f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.1f, z1 - z0), m);
            go.transform.localScale = new Vector3(x1 - x0, 0.1f, z1 - z0);
        }

        static Transform Point(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos, rot);
            return t;
        }

        // =========================================================================================== zones
        static RenovationZone Zone(string id, RoomId room, ZoneSurface s, Vector3 surfacePoint, Vector3 normal, float w, float h, bool clean, Color tint, Vector3[] spots = null)
        {
            var z = ZoneBox(id, room, s, surfacePoint, normal, w, h, clean, tint);
            z.weight = w * h;
            z.strips = Mathf.Max(3, Mathf.RoundToInt(w / 0.55f));
            if (spots != null) foreach (var p in spots) Spot(z, p, normal, s == ZoneSurface.WoodFloor ? SpotKind.Nail : SpotKind.Crack);
            return z;
        }

        /// <summary>Nail (floor) or crack (wall) work point bound to a zone. No collider: aim-assisted by distance.</summary>
        static WorkSpot Spot(RenovationZone z, Vector3 p, Vector3 normal, SpotKind kind)
        {
            var go = new GameObject((kind == SpotKind.Nail ? "Nail_" : "Crack_") + z.zoneId);
            go.transform.SetParent(apartment, false);
            var ws = go.AddComponent<WorkSpot>();
            ws.kind = kind;
            ws.zone = z;
            ws.surfaceNormal = normal;
            if (kind == SpotKind.Nail)
            {
                go.transform.position = new Vector3(p.x, 0f, p.z);
                go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                var nail = models.Spawn("Props/Prop_Nail", "NailVisual", go.transform);
                nail.transform.localPosition = new Vector3(0f, 0.045f, 0f);
                nail.transform.localScale = Vector3.one * 1.4f;
                ws.nailVisual = nail.transform;
            }
            else
            {
                go.transform.position = p + normal * 0.062f;
                go.transform.rotation = Quaternion.LookRotation(normal);
                var crack = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(crack.GetComponent<Collider>());
                crack.name = "CrackDecal";
                crack.transform.SetParent(go.transform, false);
                crack.transform.localRotation = Quaternion.Euler(0, 180f, Random.Range(-25f, 25f));
                crack.transform.localScale = new Vector3(0.36f, 0.28f, 1f);
                var cr = crack.GetComponent<Renderer>();
                cr.sharedMaterial = mats["Crack"];
                cr.shadowCastingMode = ShadowCastingMode.Off;
                ws.crackRenderer = cr;
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(blob.GetComponent<Collider>());
                blob.name = "PuttyPatch";
                blob.transform.SetParent(go.transform, false);
                blob.transform.localPosition = new Vector3(0, 0, 0.004f);
                blob.transform.localScale = new Vector3(0.34f, 0.26f, 0.03f);
                blob.GetComponent<Renderer>().sharedMaterial = mats["Putty"];
                ws.puttyBlob = blob.transform;
            }
            return ws;
        }

        // Each finish occupies the inward-facing triangles of the structural wall itself.
        static GameObject FindWallFace(string id, Vector3 point, Vector3 normal)
        {
            foreach (Transform wall in apartment)
            {
                if (!wall.name.StartsWith("Wall_")) continue;
                foreach (Transform section in wall)
                {
                    if (!section.TryGetComponent<BoxCollider>(out _) || section.GetComponent<RenovationZone>()) continue;
                    Vector3 local = section.InverseTransformPoint(point);
                    if (Mathf.Abs(local.x) < 0.5f && Mathf.Abs(local.y) < 0.5f &&
                        Mathf.Abs(Mathf.Abs(local.z) - 0.5f) < 0.04f &&
                        Vector3.Dot(section.forward * Mathf.Sign(local.z), normal) > 0.99f)
                        return section.gameObject;
                }
            }
            throw new System.InvalidOperationException("Missing structural wall for " + id);
        }

        static Mesh FinishMesh(Mesh source)
        {
            const string path = "Assets/Generated/RenovatableWall.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = Object.Instantiate(source);
            mesh.name = "RenovatableWall";
            var front = new List<int>();
            var shell = new List<int>();
            var indices = mesh.triangles;
            var normals = mesh.normals;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var face = normals[indices[i]].z > 0.99f ? front : shell;
                face.Add(indices[i]);
                face.Add(indices[i + 1]);
                face.Add(indices[i + 2]);
            }
            mesh.subMeshCount = 2;
            mesh.SetTriangles(front, 0);
            mesh.SetTriangles(shell, 1);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static RenovationZone ZoneBox(string id, RoomId room, ZoneSurface s, Vector3 surfacePoint, Vector3 normal, float w, float h, bool clean, Color tint)
        {
            Material m = s == ZoneSurface.Wallpaper ? mats["Reno_Wallpaper"] : s == ZoneSurface.WoodFloor ? mats["Reno_Wood"] : s == ZoneSurface.TileFloor ? mats["Reno_Tile"] : mats["Reno_Paint"];
            bool floor = s == ZoneSurface.WoodFloor || s == ZoneSurface.TileFloor;
            GameObject go;
            if (floor)
            {
                go = Box("Zone_" + id, apartment, surfacePoint + Vector3.down * 0.05f, new Vector3(w, 0.1f, h), m, false);
            }
            else
            {
                go = FindWallFace(id, surfacePoint, normal);
                var filter = go.GetComponent<MeshFilter>();
                var renderer = go.GetComponent<Renderer>();
                filter.sharedMesh = FinishMesh(filter.sharedMesh);
                renderer.sharedMaterials = new[] { m, renderer.sharedMaterial };
                go.transform.rotation = Quaternion.LookRotation(normal);
                go.name = "Zone_" + id;
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                w = go.transform.localScale.x;
                h = go.transform.localScale.y;
            }
            var z = go.AddComponent<RenovationZone>();
            z.zoneId = id; z.room = room; z.surface = s; z.startsClean = clean; z.cleanTint = tint;
            z.texScale = floor ? new Vector2(w / 1.6f, h / 1.6f) : new Vector2(w / 1.2f, h / 1.2f);
            return z;
        }

        // =========================================================================================== props

        static GameObject Place(string model, string name, Vector3 pos, float yaw, bool collider = true, Transform parent = null)
        {
            var go = models.Spawn(model, name, parent ?? props);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (collider) FitBox(go);
            return go;
        }

        static BoxCollider FitBox(GameObject go, Transform onto = null)
        {
            onto = onto ?? go.transform;
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var local = renderer.localBounds;
                var toCollider = onto.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
                        (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
                    var p = toCollider.MultiplyPoint3x4(corner);
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                    else bounds.Encapsulate(p);
                }
            }
            var bc = onto.gameObject.AddComponent<BoxCollider>();
            bc.center = bounds.center;
            bc.size = bounds.size;
            return bc;
        }

        static Light PointLight(string name, Vector3 pos, Color c, float intensity, float range, List<Light> lights)
        {
            var go = new GameObject(name);
            go.transform.SetParent(apartment, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            lights.Add(l);
            return l;
        }

        static void CollectBulbs(GameObject go, List<Renderer> bulbs)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains("__emit")) { bulbs.Add(r); break; }
        }

        // =========================================================================================== painter
        static PainterController BuildPainter(LocalPainterInput input, out Camera mainCam, out Light headlamp)
        {
            var root = new GameObject("Painter");
            root.layer = 2; // Ignore Raycast: aim rays / sweeps never hit the Painter's own capsule (looking down at floors, traps, pests)
            root.transform.SetPositionAndRotation(new Vector3(0.2f, 0f, -0.1f), Quaternion.Euler(0, -90f, 0));
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
            var head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0, 1.65f, 0);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(head, false);
            mainCam = camGo.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.05f; mainCam.farClipPlane = 120f; mainCam.fieldOfView = 85f;
            mainCam.cullingMask = ~(1 << SfLayers.Viewmodel);
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;

            var vmGo = new GameObject("ViewmodelCamera");
            vmGo.transform.SetParent(camGo.transform, false);
            var vmCam = vmGo.AddComponent<Camera>();
            vmCam.cullingMask = 1 << SfLayers.Viewmodel;
            vmCam.nearClipPlane = 0.01f; vmCam.farClipPlane = 10f; vmCam.fieldOfView = 62f;
            var vmData = vmGo.AddComponent<UniversalAdditionalCameraData>();
            vmData.renderType = CameraRenderType.Overlay;
            vmData.renderShadows = false;
            data.cameraStack.Add(vmCam);

            var hl = new GameObject("Headlamp");
            hl.transform.SetParent(camGo.transform, false);
            hl.transform.localPosition = new Vector3(0.1f, 0.1f, 0f);
            headlamp = hl.AddComponent<Light>();
            headlamp.type = LightType.Spot; headlamp.spotAngle = 55f; headlamp.innerSpotAngle = 30f; headlamp.range = 14f; headlamp.intensity = 6f;
            headlamp.color = new Color(1f, 0.95f, 0.82f); headlamp.shadows = LightShadows.None; headlamp.enabled = false;
            headlamp.cullingMask = ~(1 << SfLayers.Viewmodel); // never blow out the gloves / tools

            var vmRoot = new GameObject("ViewmodelRoot");
            vmRoot.transform.SetParent(camGo.transform, false);
            vmRoot.layer = SfLayers.Viewmodel;
            var rig = vmRoot.AddComponent<PainterViewmodelRig>();
            rig.handsPrefab = models.Asset("Viewmodels/Painter_Hands");
            rig.rollerPrefab = models.Asset("Viewmodels/Tool_PaintRoller");
            rig.brushPrefab = models.Asset("Viewmodels/Tool_WallpaperBrush");
            rig.sprayPrefab = models.Asset("Viewmodels/Tool_SprayBottle");
            rig.bazookaPrefab = models.Asset("Viewmodels/Tool_PaintBazooka");
            rig.vacuumPrefab = models.Asset("Viewmodels/Tool_Vacuum");
            rig.bootPrefab = models.Asset("Viewmodels/Painter_MopStick");   // v9 tone pass: F = mop-stick slap shot
            rig.hammerPrefab = models.Asset("Viewmodels/Tool_Hammer");
            rig.puttyPrefab = models.Asset("Viewmodels/Tool_PuttyKnife");
            rig.mopPrefab = models.Asset("Viewmodels/Tool_Mop");
            rig.malletPrefab = models.Asset("Viewmodels/Gadget_Mallet");
            rig.hornPrefab = models.Asset("Viewmodels/Gadget_AirHorn");
            rig.netLauncherPrefab = models.Asset("Viewmodels/Gadget_NetLauncher");
            rig.laserPrefab = models.Asset("Viewmodels/Gadget_LaserPointer");

            var pc = root.AddComponent<PainterController>();
            pc.Cam = mainCam; pc.head = head; pc.headlamp = headlamp; pc.commandSource = input;
            rig.painter = pc;
            var grab = root.AddComponent<PestGrabSystem>();
            grab.painter = pc; grab.viewmodel = rig;
            var tools = root.AddComponent<PainterToolSystem>();
            tools.Painter = pc; tools.Grab = grab; tools.Viewmodel = rig;
            var gadgets = root.AddComponent<PainterGadgets>();
            gadgets.Tools = tools; gadgets.Viewmodel = rig;
            gadgets.netPrefab = models.Asset("Props/Prop_NetProjectile");
            tools.Gadgets = gadgets;
            var kick = root.AddComponent<BootKickController>();   // v7 Heavy Work Boot
            kick.painter = pc; kick.tools = tools; kick.grab = grab; kick.viewmodel = rig;
            root.AddComponent<CinematicCameraRig>();
            return pc;
        }

        // =========================================================================================== pests
        static T BuildPest<T>(Transform parent, string model, string name, Transform spawn, float scale, PestCoordinator coord) where T : PestBaseAI
        {
            var go = models.Spawn(model, name, parent);
            go.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            go.transform.localScale = Vector3.one * scale;
            SfUtil.SetLayerRecursive(go, SfLayers.Pest);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            if (typeof(T) == typeof(BirdPestAI))
            {
                var sc = go.AddComponent<SphereCollider>(); sc.center = new Vector3(0, 0.17f, 0); sc.radius = 0.2f;
            }
            else
            {
                var b = SfUtil.RendererBounds(go);
                var cc = go.AddComponent<CapsuleCollider>();
                cc.direction = 2;
                cc.center = go.transform.InverseTransformPoint(b.center);
                Vector3 s = go.transform.InverseTransformVector(b.size);
                cc.radius = Mathf.Abs(s.y) * 0.5f;
                cc.height = Mathf.Max(Mathf.Abs(s.z), cc.radius * 2f);
            }
            if (typeof(T) != typeof(BirdPestAI))
            {
                // serialized disabled: the runtime assigns the small-pest agent type before enabling (no "not on NavMesh" spam)
                var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
                agent.enabled = false;
            }
            go.AddComponent<PestProceduralAnimator>();
            go.AddComponent<PaintCoatedState>();
            var ai = go.AddComponent<T>();
            ai.spawnPoint = spawn;
            ai.commandSourceBehaviour = coord;
            return ai;
        }

        // =========================================================================================== model binding
        /// <summary>Spawns validated 3D-modeling FBX assets; falls back to a null-safe primitive stand-in with the same pivot names.</summary>
        class ModelHelper
        {
            public int loaded, fallbacks;

            public GameObject Asset(string rel) => AssetDatabase.LoadAssetAtPath<GameObject>(AssetImportValidator.ModelRoot + rel + ".fbx");

            public GameObject Spawn(string rel, string name, Transform parent)
            {
                var asset = Asset(rel);
                GameObject go;
                if (asset != null)
                {
                    go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                    loaded++;
                }
                else
                {
                    go = new GameObject(name + "_Fallback");
                    go.transform.SetParent(parent, false);
                    var prim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(prim.GetComponent<Collider>());
                    prim.transform.SetParent(go.transform, false);
                    prim.transform.localPosition = new Vector3(0, 0.25f, 0);
                    prim.transform.localScale = Vector3.one * 0.5f;
                    if (AssetImportValidator.Manifest.TryGetValue(rel + ".fbx", out var pivots))
                        foreach (var p in pivots) new GameObject(p).transform.SetParent(go.transform, false);
                    fallbacks++;
                    Debug.LogWarning("[60s] Missing model " + rel + " - primitive fallback used.");
                }
                go.name = name;
                return go;
            }
        }
    }
}
