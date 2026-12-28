using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/60sOfFun_Cats_RetroFlat_A.unity from CatsAtticLayout. It erases hand edits in the scene.
    /// The shared builder code is only called, never changed: the old scenes cannot be affected from here.
    /// </summary>
    public static partial class SixtySecondsPrototypeBuilder
    {
        public const string CatsAtticScenePath = "Assets/Scenes/60sOfFun_Cats_RetroFlat_A.unity";

        [MenuItem("Tools/60s of Fun/Cats/Build RetroFlat A", priority = 101)]
        public static void BuildCatsAtticMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildCatsAttic();
        }

        public static void BuildCatsAttic() => BuildCats();
        const string CatsData = "Assets/Data/Cats/", CatsUiDir = "Assets/Art/UI/Cats/", CatsFontDir = "Assets/Art/Fonts/";

        static T CatsAsset<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            Directory.CreateDirectory(CatsData);
            var a = AssetDatabase.LoadAssetAtPath<T>(CatsData + name + ".asset");
            if (a != null) return a;                       // numbers tuned by hand survive a rebuild
            a = ScriptableObject.CreateInstance<T>(); init?.Invoke(a);
            AssetDatabase.CreateAsset(a, CatsData + name + ".asset");
            return a;
        }

        static Sprite[] CatsSprites()
        {
            var list = new List<Sprite>();
            foreach (var f in Directory.GetFiles(CatsUiDir, "*.png"))
            {
                string p = f.Replace('\\', '/');
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                bool panel = Path.GetFileName(p).StartsWith("p_");
                Vector4 border = panel ? Vector4.one * 12f : Vector4.zero;
                if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border)
                {
                    ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.spriteBorder = border;
                    ti.mipmapEnabled = !panel; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed;
                    var s = new TextureImporterSettings(); ti.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(s);
                    ti.SaveAndReimport();
                }
                list.Add(AssetDatabase.LoadAssetAtPath<Sprite>(p));
            }
            return list.ToArray();
        }

        /// <summary>The one-floor flat is gone (22 December 2026); RetroFlat A is the only level.</summary>
        static string BuildCats()
        {
            const string scenePath = CatsAtticScenePath;
            mats.Clear();
            EnsureLayers();
            CharacterImporter.BuildDerived();
            BuildMaterials();
            var config = CatsAsset<CatsConfig>("CatsConfig", null);
            var balance = CatsAsset<GameBalanceConfig>("CatsBalance", b =>
            {
                b.spotFixMultiplier = 1f; b.applianceKoSeconds = 4.5f; b.chandelierKoSeconds = 4.5f; b.puntKoSeconds = 4.5f; b.paintCoatAssist = 0f; b.paintCoatSeconds = 4f;
                b.simpleWallSeconds = 2.7f; b.simpleFloorSeconds = 2.5f; b.gluePuddleLifetime = 14f; b.glueRadius = 0.85f;
            });
            var sprites = CatsSprites();

            MapLayout L = new CatsAtticLayout();
            buildingMap = L.Id; H = L.ceiling;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Generated/60sOfFun_VolumeProfile_" + L.Id + ".asset");
            if (profile == null) profile = BuildVolumeProfile(L);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            models = new ModelHelper();

            // ---------------------------------------------------------------- light, same mood as the old map
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Skybox_" + L.Id + ".mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = L.ambientSky; RenderSettings.ambientEquatorColor = L.ambientEquator; RenderSettings.ambientGroundColor = L.ambientGround;
            RenderSettings.fog = false;
            Light Directional(string n, Color c, float i, Vector3 dir, LightShadows s)
            {
                var l = new GameObject(n).AddComponent<Light>();
                l.type = LightType.Directional; l.color = c; l.intensity = i; l.shadows = s; l.shadowStrength = 0.85f; l.transform.rotation = Quaternion.LookRotation(dir);
                return l;
            }
            var sun = Directional("Sun", L.sunColor, L.sunIntensity, L.sunDirection, LightShadows.Soft); RenderSettings.sun = sun;
            var fill = Directional("Fill", L.fillColor, L.fillIntensity, L.fillDirection, LightShadows.None);
            var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile;

            // ---------------------------------------------------------------- the flat
            apartment = new GameObject("Apartment").transform;
            props = new GameObject("Props").transform; props.SetParent(apartment, false);
            L.Shell();
            var backdrop = BuildWindowBackdrop(L);
            var zones = L.Zones(); L.Rooms();
            var lights = new List<Light>(); var bulbs = new List<Renderer>();
            var refs = L.Props(lights, bulbs);
            var surface = apartment.gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = NavMeshBootstrap.PestAgentTypeId; surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            apartment.gameObject.AddComponent<NavMeshBootstrap>().surface = surface;
            var info = apartment.gameObject.AddComponent<MapInfo>(); info.id = L.Id; info.displayName = "Cats"; info.tutorialMarker = Point(apartment, "Marker", L.tutorialMarker, Quaternion.identity);
            foreach (var t in Object.FindObjectsByType<Mousetrap>(FindObjectsSortMode.None)) Object.DestroyImmediate(t.gameObject);      // no traps: "humiliation, not pain"

            // ---------------------------------------------------------------- toys
            var fuse = GameObject.Find("FuseBox").AddComponent<ToyFuse>(); fuse.reach = 1.15f; fuse.up = 1.9f;
            GameObject.Find("GlueBucket").AddComponent<ToyGlue>();
            foreach (var b in Object.FindObjectsByType<KnockablePaintBucket>(FindObjectsSortMode.None))
            {
                var toy = b.gameObject.AddComponent<ToyBucket>();
                if (b.name == "PaintBucket_Gallery")
                {
                    toy.galleryDrop = true;
                    toy.dropTarget = CatsAtticLayout.BucketLanding;
                }
            }
            var fridge = GameObject.Find("RetroFridge").AddComponent<ToyDoor>(); fridge.leaf = SfUtil.FindDeep(fridge.transform, "Door_Pivot"); fridge.openAngle = 105f;
            var washer = GameObject.Find("WashingMachine").AddComponent<ToyDoor>(); washer.leaf = SfUtil.FindDeep(washer.transform, "Door_Pivot"); washer.openAngle = -110f;
            // the drum glass is nearly opaque: press the passenger against the window so everybody can see who is inside
            var drum = SfUtil.FindDeep(washer.transform, "Drum_Pivot"); var wm = washer.GetComponent<WashingMachine>();
            var wb = SfUtil.RendererBounds(washer.gameObject);
            wm.holdPoint = Point(drum, "DrumHold", new Vector3(drum.position.x, drum.position.y - 0.06f, wb.max.z - 0.02f), drum.rotation);
            {
                ToyVent Mouth(string name, Vector3 p)
                {
                    var g = new GameObject(name);
                    g.transform.SetParent(apartment, false);
                    g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.back));
                    return g.AddComponent<ToyVent>();
                }
                var entry = Mouth("AtticVentEntry", CatsAtticLayout.AtticMouth + Vector3.back * 0.12f);
                entry.exit = Mouth("KitchenVentExit", CatsAtticLayout.KitchenMouth + Vector3.back * 0.12f);
            }
            var door = Object.FindFirstObjectByType<SwingingFrontDoor>(); door.gameObject.AddComponent<ToyFrontDoor>();
            var step = new GameObject("Doorstep"); step.transform.SetParent(apartment, false); step.transform.SetPositionAndRotation(CatsAtticLayout.FrontDoor + new Vector3(0f, 0f, -0.6f), Quaternion.identity);
            var ds = step.AddComponent<Doorstep>(); ds.door = door; ds.holdPoint = Point(step.transform, "Hold", step.transform.position + new Vector3(0f, 0.24f, -0.15f), Quaternion.identity);

            PointLight("Light_Landing", CatsAtticLayout.FrontDoor + new Vector3(0f, 2.4f, -0.6f), Cool, 2.4f, 4.5f, lights);

            // ---------------------------------------------------------------- systems
            var sys = new GameObject("GameSystems");
            sys.AddComponent<SettingsManager>();
            var ms = sys.AddComponent<MatchStateController>(); ms.balance = balance; ms.commandSourceBehaviour = sys.AddComponent<CatMatchInput>(); ms.suppressAutoStart = true; ms.autoAdvanceResults = false;
            sys.AddComponent<AudioManager>();
            var vfx = sys.AddComponent<JuiceVfxPool>(); vfx.alphaMaterial = mats["VfxAlpha"]; vfx.additiveMaterial = mats["VfxAdditive"];
            sys.AddComponent<FeelDirector>(); sys.AddComponent<CatsFeel>(); sys.AddComponent<ClawMarks>(); sys.AddComponent<ToyOutline>();
            var costumes = sys.AddComponent<PestCostumeLibrary>(); costumes.iceCap = models.Asset("Props/Costume_IceCap"); costumes.sockHat = models.Asset("Props/Costume_SockHat");
            var mess = sys.AddComponent<EmergentMessSystem>(); mess.decalMaterial = mats["Decal"]; mess.glueMaterial = mats["Glue"];
            var light = sys.AddComponent<ApartmentLightingController>();
            light.sun = sun; light.fill = fill; light.backdrop = backdrop; light.interiorLights = lights; light.bulbRenderers = bulbs; light.volume = vol; light.fuseSparkPoint = refs.fuseSpark;
            var night = sys.AddComponent<CatNightVision>(); night.sun = sun; night.fill = fill; night.volume = vol;
            var round = sys.AddComponent<CatsRound>(); round.config = config; round.fuse = fuse;
            sys.AddComponent<CatsSmoke>();
            var hud = sys.AddComponent<CatsHud>(); hud.sprites = sprites;
            hud.semi = AssetDatabase.LoadAssetAtPath<Font>(CatsFontDir + "SofiaSansSemiCondensed-SemiBold.ttf"); hud.bold = AssetDatabase.LoadAssetAtPath<Font>(CatsFontDir + "SofiaSansSemiCondensed-ExtraBold.ttf");

            // ---------------------------------------------------------------- actors
            var spawns = new GameObject("Spawns").transform; var actors = new GameObject("Actors").transform;
            var cats = new PlayerCat[2]; var cams = new CatCamera[2];
            var ear = new GameObject("Ear").AddComponent<AudioListener>(); ear.gameObject.AddComponent<SplitListener>();
            for (int i = 0; i < 2; i++)
            {
                Vector3 catStart = L.catSpawn + new Vector3(i * 0.8f, 0f, i * 0.45f);
                var sp = Point(spawns, "CatSpawn" + i, catStart, Quaternion.Euler(0f, L.catYaw, 0f));
                var go = CharacterImporter.Spawn(i == 0 ? "CatGinger" : "CatTuxedo", i == 0 ? "Cat_Ginger" : "Cat_Tuxedo", actors);
                go.transform.SetPositionAndRotation(sp.position, sp.rotation);
                SfUtil.SetLayerRecursive(go, SfLayers.Pest);
                var cc = go.AddComponent<CharacterController>(); cc.radius = 0.15f; cc.height = 0.36f; cc.center = new Vector3(0f, 0.2f, 0f); cc.stepOffset = 0.14f; cc.skinWidth = 0.02f; cc.slopeLimit = 50f; cc.minMoveDistance = 0f;
                var cat = go.AddComponent<PlayerCat>(); cat.slot = i; cat.spawnPoint = sp;
                cat.displayName = i == 0 ? "Рыжий" : "Бордо"; cat.color = i == 0 ? new Color(0.98f, 0.62f, 0.27f) : new Color(0.56f, 0.72f, 0.96f);
                var cg = new GameObject("Camera_P" + (i + 1)); if (i == 0) cg.tag = "MainCamera";
                var cam = cg.AddComponent<Camera>(); cam.nearClipPlane = 0.06f; cam.farClipPlane = 80f; cam.fieldOfView = 62f; cam.rect = new Rect(i * 0.5f, 0f, 0.5f, 1f); cam.depth = i;
                var data = cg.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing; data.renderShadows = true;
                var cc2 = cg.AddComponent<CatCamera>(); cc2.cat = cat; cat.cam = cc2;
                cg.transform.position = sp.position + Vector3.up * 1.5f;
                cats[i] = cat; cams[i] = cc2;
            }
            var pSpawn = Point(spawns, "PainterSpawn", L.painterSpawn, Quaternion.Euler(0f, L.painterYaw, 0f));
            var pg = CharacterImporter.Spawn("Painter", "Painter", actors); pg.transform.SetPositionAndRotation(pSpawn.position, pSpawn.rotation); SfUtil.SetLayerRecursive(pg, 2);
            var body = pg.AddComponent<PainterBody>(); body.rollerPrefab = models.Asset("Viewmodels/Tool_PaintRoller"); body.mopPrefab = models.Asset("Viewmodels/Tool_Mop"); body.sprayPrefab = models.Asset("Viewmodels/Tool_SprayBottle");
            var senses = pg.AddComponent<PainterSenses>(); senses.body = body;
            var work = pg.AddComponent<PainterWork>(); work.body = body;
            var brain = pg.AddComponent<PainterBrain>(); brain.body = body; brain.senses = senses; brain.work = work; brain.spawn = pSpawn;
            var lootGo = new GameObject("RollerLoot"); var loot = lootGo.AddComponent<RollerLoot>();
            var lv = (GameObject)PrefabUtility.InstantiatePrefab(models.Asset("Viewmodels/Tool_PaintRoller"), lootGo.transform); lv.transform.localScale = Vector3.one * 0.6f; loot.visual = lv;

            // ---------------------------------------------------------------- finale set: hallway, looking from the living room to the front door
            var fin = new GameObject("Finale").AddComponent<CatsFinale>();
            var fc = new GameObject("FinaleCamera"); fc.transform.SetParent(fin.transform, false);
            var fcam = fc.AddComponent<Camera>(); fcam.fieldOfView = 40f; fcam.nearClipPlane = 0.06f; fcam.farClipPlane = 80f; fcam.depth = 10; fcam.enabled = false;
            var fd = fc.AddComponent<UniversalAdditionalCameraData>(); fd.renderPostProcessing = true; fd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            fc.transform.position = new Vector3(-2.95f, 1.15f, -1.4f); fc.transform.LookAt(new Vector3(-7.6f, 0.68f, -1.4f));      // down the hall, the front door behind them
            fin.cam = fcam;
            var ig = CharacterImporter.Spawn("Painter", "Inspector", fin.transform, "M_Inspector"); ig.transform.localScale = new Vector3(0.94f, 1.06f, 0.94f); SfUtil.SetLayerRecursive(ig, 2);
            fin.inspector = ig.GetComponent<CharacterAnimator>();
            var clip = Box("Clipboard", fin.transform, Vector3.zero, new Vector3(0.24f, 0.02f, 0.32f), mats["DoorTrim"], false, false); SfUtil.SetLayerRecursive(clip, 2); fin.clipboard = clip;
            fin.inspectorFrom = Point(fin.transform, "InspFrom", new Vector3(-9.05f, 0f, -2.3f), Quaternion.Euler(0f, 72f, 0f));
            fin.inspectorAt = Point(fin.transform, "InspAt", new Vector3(-7.8f, 0f, -1.88f), Quaternion.Euler(0f, 70f, 0f));
            fin.painterAt = Point(fin.transform, "PainterAt", new Vector3(-7.7f, 0f, -0.95f), Quaternion.Euler(0f, 105f, 0f));
            fin.catsAt = new[] { Point(fin.transform, "CatAt0", new Vector3(-6.3f, 0.02f, -1.05f), Quaternion.Euler(0f, 100f, 0f)), Point(fin.transform, "CatAt1", new Vector3(-6.25f, 0.02f, -1.72f), Quaternion.Euler(0f, 80f, 0f)) };
            foreach (var n in new[] { "DropCloth_Hall" }) { var g = GameObject.Find(n); if (g != null) g.transform.position += Vector3.right * 0.1f; }

            round.allCats = cats; round.cameras = cams; round.painter = brain; round.finale = fin;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); list.RemoveAll(s => s.path == scenePath); list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            string log = string.Format("[Cats] scene built: zones={0} toys={1} models={2} fallbacks={3}", zones.Count, Object.FindObjectsByType<CatToy>(FindObjectsSortMode.None).Length, models.loaded, models.fallbacks);
            Debug.Log(log);
            return log;
        }

        /// <summary>Put a prop exactly on whatever is below it.</summary>
        static void SnapDown(Transform t)
        {
            Physics.SyncTransforms();
            if (t.position.y < 0.3f) return;
            var own = t.GetComponent<Collider>(); own.enabled = false;
            if (Physics.Raycast(t.position + Vector3.up * 0.6f, Vector3.down, out var hit, 3f)) t.position = hit.point + Vector3.up * 0.002f;
            else Debug.LogWarning("[Cats] nothing under " + t.name);
            own.enabled = true;
        }
    }
}
