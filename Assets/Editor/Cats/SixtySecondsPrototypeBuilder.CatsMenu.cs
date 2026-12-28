using System.Collections.Generic;
using System.Linq;
using SixtyFun.Cats;
using SixtyFun.Cats.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/60sOfFun_Cats_Menu.unity: the house front with the painter and the two cats.
    /// House front on z = 0, outside towards -z, floor at y = 0, ground at y = -0.45. Touches no other scene.
    /// </summary>
    public static partial class SixtySecondsPrototypeBuilder
    {
        public const string CatsMenuScenePath = "Assets/Scenes/60sOfFun_Cats_Menu.unity";
        const float MenuGround = -0.45f;

        [MenuItem("Tools/60s of Fun/Cats/Build Menu Scene", priority = 102)]
        public static void BuildCatsMenuSceneMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildCatsMenuScene();
        }

        public static void BuildCatsMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapLayout mood = new RetroFlat();

            // ---------------------------------------------------------------- light: same evening as the flat
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Skybox_RetroFlat.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.ambientSky; RenderSettings.ambientEquatorColor = mood.ambientEquator; RenderSettings.ambientGroundColor = mood.ambientGround;
            RenderSettings.fog = false;
            Light Sun(string n, Color c, float i, Vector3 dir, LightShadows s)
            {
                var l = new GameObject(n).AddComponent<Light>();
                l.type = LightType.Directional; l.color = c; l.intensity = i; l.shadows = s; l.shadowStrength = 0.85f; l.transform.rotation = Quaternion.LookRotation(dir);
                return l;
            }
            RenderSettings.sun = Sun("Sun", mood.sunColor, mood.sunIntensity, new Vector3(0.62f, -0.5f, 0.6f), LightShadows.Soft);
            Sun("Fill", mood.fillColor, mood.fillIntensity, mood.fillDirection, LightShadows.None);
            var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Generated/60sOfFun_VolumeProfile_RetroFlat.asset");

            // ---------------------------------------------------------------- sunset ring
            var sky = new GameObject("SunsetBackdrop"); sky.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/60sOfFun_BackdropRing.asset");
            var skyR = sky.AddComponent<MeshRenderer>(); skyR.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Backdrop_RetroFlat.mat");
            skyR.shadowCastingMode = ShadowCastingMode.Off; skyR.receiveShadows = false;
            sky.transform.SetPositionAndRotation(new Vector3(0f, -5f, -6f), Quaternion.Euler(0f, MenuSkyYaw, 0f));

            BuildMenuHouse(); BuildMenuGarden();

            // ---------------------------------------------------------------- actors
            var actors = new GameObject("Actors").transform;
            MenuActor Actor(string fbx, Vector3 pos, float yaw, string clip, Mood m, float scale = 1f)
            {
                var go = CharacterImporter.Spawn(fbx, fbx, actors);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); go.transform.localScale = Vector3.one * scale;
                var a = go.AddComponent<MenuActor>(); a.idle = clip; a.mood = m;
                return a;
            }
            var painter = Actor("Painter", new Vector3(1.75f, MenuGround, -0.58f), 30f, "RollWall", Mood.Calm);
            painter.toolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Viewmodels/Tool_PaintRoller.fbx");
            var ginger = Actor("CatGinger", new Vector3(3.15f, MenuGround + 1.92f, -0.95f), 205f, "Innocent", Mood.Smug, MenuCatScale);
            var tuxedo = Actor("CatTuxedo", new Vector3(0.6f, MenuGround, -5.0f), 184f, "Innocent", Mood.Innocent, MenuCatScale);

            // ---------------------------------------------------------------- camera
            var cg = new GameObject("MenuCamera") { tag = "MainCamera" };
            var cam = cg.AddComponent<Camera>(); cam.fieldOfView = 28.5f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 90f;
            var data = cg.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderShadows = true;
            cg.AddComponent<AudioListener>();
            cg.transform.position = new Vector3(0.44f, 1.45f, -13.5f); cg.transform.LookAt(new Vector3(0.44f, 1.53f, 0f));

            // ---------------------------------------------------------------- the show and the menu
            Transform Part(string root, string end) => GameObject.Find(root).GetComponentsInChildren<Transform>(true).First(t => t.name.EndsWith(end) && !t.name.StartsWith("COL_"));
            var sys = new GameObject("MenuSystems"); sys.AddComponent<SettingsManager>(); sys.AddComponent<AudioManager>();
            var st = sys.AddComponent<MenuStage>();
            st.painter = painter; st.cats = new[] { ginger, tuxedo }; st.cam = cam;
            st.doorLeaf = Part("FrontDoor", "DoorLeaf_Pivot"); st.mailFlap = Part("Mailbox", "_Flap"); st.mailFlag = Part("Mailbox", "_Flag"); st.van = GameObject.Find("Van").transform;
            st.bucket = GameObject.Find("WorkBucket").transform; st.strip = GameObject.Find("Strip_3").transform;
            st.wallPaws = new[] { GameObject.Find("WallPaw_1").transform, GameObject.Find("WallPaw_2").transform };
            st.smear = GameObject.Find("SideSmear").transform; st.splash = GameObject.Find("BucketSplash").transform; st.lamps = GameObject.Find("Lamps");
            st.props = new[] { GameObject.Find("FrontDoor"), GameObject.Find("Mailbox"), GameObject.Find("Van"), GameObject.Find("FenceEnd") };
            var menu = sys.AddComponent<CatsMenu>(); menu.stage = st; menu.sprites = CatsSprites();
            menu.semi = AssetDatabase.LoadAssetAtPath<Font>(CatsFontDir + "SofiaSansSemiCondensed-SemiBold.ttf"); menu.bold = AssetDatabase.LoadAssetAtPath<Font>(CatsFontDir + "SofiaSansSemiCondensed-ExtraBold.ttf");
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); es.transform.SetParent(sys.transform, false);
            es.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;

            EditorSceneManager.SaveScene(scene, CatsMenuScenePath);
            // first in the list, all other scenes stay as they are
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); list.RemoveAll(s => s.path == CatsMenuScenePath); list.Insert(0, new EditorBuildSettingsScene(CatsMenuScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Cats] menu scene built");
        }

        static Material MenuFlat(string name, Color c)
        {
            string p = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); return m;
        }

        static void MenuShape(PrimitiveType t, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = size;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        const float MenuCatScale = 1.5f, MenuSkyYaw = -38f;

        static GameObject MenuPut(string rel, Vector3 pos, float yaw, Transform parent, params string[] slots)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(RetroFlatAImporter.Models + rel + ".fbx");
            if (src == null) { Debug.LogWarning("[Cats] menu: missing " + rel); return new GameObject(rel); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (slots.Length > 0)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var s = r.sharedMaterials;
                    for (int k = 0; k < s.Length; k++)
                        foreach (var pair in slots)
                        {
                            var kv = pair.Split('=');
                            if (s[k] != null && s[k].name == "MT_" + kv[0]) { s[k] = AssetDatabase.LoadAssetAtPath<Material>(RetroFlatAImporter.Materials + "MT_" + kv[1] + ".mat"); break; }
                        }
                    r.sharedMaterials = s;
                }
            return go;
        }

        static void BuildMenuHouse()
        {
            var house = new GameObject("House").transform;
            string[] w = { "PaperB=WP_Facade", "DadoB=DA_Stone", "PaperA=WP_Facade", "DadoA=DA_Stone" };
            const string E = "Exterior/SM_Exterior_", K = "Kit/Kit_";
            const float eaves = 2.83f, pitch = 30f * Mathf.Deg2Rad, back = 3.55f;
            // a strip of wall, the door, the wall he paints, plain wall, window
            MenuPut(K + "Wall_05m_Papered", new Vector3(-1.25f, 0f, 0f), 0f, house, w);
            MenuPut(E + "Foundation_2m", new Vector3(-1.25f, 0f, 0f), 0f, house).transform.localScale = new Vector3(0.25f, 1f, 1f);
            for (int i = 0; i < 4; i++)
            {
                float x = 2f * i; string bay = i == 0 ? "Door" : i == 3 ? "Window" : "Papered";
                MenuPut(K + "Wall_2m_" + bay, new Vector3(x, 0f, 0f), 0f, house, w);
                MenuPut(E + "Foundation_2m", new Vector3(x, 0f, 0f), 0f, house);
                if (bay != "Window") continue;
                MenuPut(K + "Window_Sash", new Vector3(x, 0.9f, 0f), 0f, house); MenuPut(K + "Trim_Casing_Window", new Vector3(x, 0f, -0.075f), 180f, house);
                MenuPut(E + "WindowBox", new Vector3(x, 0.86f, -0.1f), 180f, house);
            }
            // the front is 8.5 m long, so five 2 m roof pieces are pressed to 1.7 m
            float y0 = eaves - 0.4f * Mathf.Tan(pitch); var press = new Vector3(0.85f, 1f, 1f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.65f + 1.7f * i;
                foreach (float up in new[] { 0f, 2.28f })
                {
                    var t = MenuPut(E + "Roof_Tiles_2m", new Vector3(x, y0 + up * Mathf.Sin(pitch), -0.4f + up * Mathf.Cos(pitch)), 0f, house).transform;
                    t.rotation = Quaternion.Euler(-30f, 0f, 0f); t.localScale = press;
                }
                MenuPut(E + "Roof_Ridge_2m", new Vector3(x, eaves + back * Mathf.Tan(pitch) + 0.17f, back), 0f, house).transform.localScale = press;
                MenuPut(E + "Roof_Eaves_2m", new Vector3(x, y0 + 0.03f, -0.4f), 180f, house).transform.localScale = press;
            }
            foreach (float side in new[] { -1.575f, 7.075f })
            {
                float yaw = side < 0f ? -90f : 90f;
                for (int j = 0; j < 4; j++) { MenuPut(K + "Wall_2m_Papered", new Vector3(side, 0f, 0.925f + 2f * j), yaw, house, w); MenuPut(E + "Foundation_2m", new Vector3(side, 0f, 0.925f + 2f * j), yaw, house); }
                MenuPut(E + "Roof_Gable", new Vector3(side, eaves, back), yaw, house);
            }
            MenuPut(E + "CornerBoard", new Vector3(7.15f, 0f, -0.075f), 90f, house); MenuPut(E + "CornerBoard", new Vector3(-1.65f, 0f, -0.075f), 180f, house);
            MenuPut(E + "FrontDoor", Vector3.zero, 0f, house).name = "FrontDoor";
            // a dark hallway behind the door: the cats run into it
            MenuShape(PrimitiveType.Quad, "Hallway", house, new Vector3(0f, 1.2f, 0.75f), Quaternion.identity, new Vector3(1.9f, 2.5f, 1f), MenuFlat("M_Menu_Dark", CatsUi.Charcoal));
            MenuPut(E + "Porch", new Vector3(0f, 0f, -0.075f), 180f, house); MenuPut(E + "PorchCanopy", new Vector3(0f, 0f, -0.075f), 180f, house);
            MenuPut(E + "Chimney", new Vector3(3.6f, 3.8f, 2.2f), 0f, house);
        }

        static void BuildMenuGarden()
        {
            var g = new GameObject("Garden").transform; const string E = "Exterior/SM_Exterior_"; const float y = MenuGround;
            for (int i = 0; i < 26; i++) for (int j = 0; j < 14; j++) MenuPut(E + "Lawn_2m", new Vector3(-25f + 2f * i, y, -9f + 2f * j), 0f, g);
            for (int j = 0; j < 4; j++) MenuPut(E + "Path_2m", new Vector3(0f, y + 0.02f, -3.1f - 2f * j), 0f, g);
            var end = new GameObject("FenceEnd").transform; end.SetParent(g, false);
            for (int i = 0; i < 6; i++) MenuPut(E + "Fence_2m", new Vector3(-13.1f + 2f * i, y, -4.6f), 180f, i == 5 ? end : g);
            MenuPut(E + "Fence_Post", new Vector3(-2.05f, y, -4.6f), 0f, end);
            MenuPut(E + "Mailbox", new Vector3(-0.72f, y, -4.3f), 200f, g).name = "Mailbox";
            var van = MenuPut(E + "Van", new Vector3(4.17f, y, -2.6f), 206f, g); van.name = "Van";
            var lamps = new GameObject("Lamps").transform; lamps.SetParent(van.transform, false); var on = MenuFlat("M_Menu_Lamp", CatsUi.Amber * 2.4f);
            foreach (float x in new[] { -0.551f, 0.551f }) MenuShape(PrimitiveType.Cylinder, "Lamp", lamps, new Vector3(x, 0.683f, 1.775f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.23f, 0.012f, 0.23f), on);
            MenuPut(E + "Bush_B", new Vector3(-2.6f, y, -0.4f), 0f, g); MenuPut(E + "Bush_A", new Vector3(-1.9f, y, -0.95f), 160f, g);

            // his work: a scaffold for the cat, a bucket, strips of fresh paint
            MenuPut("Exterior/SM_Exterior_Scaffold", new Vector3(3.85f, y, -0.95f), 180f, g);
            MenuPut("Shared/SM_Shared_PaintBucket_L", new Vector3(2.35f, y, -1.75f), 30f, g).name = "WorkBucket";
            void Strip(string name, float x, float h, float w, float len, float tilt)
            {
                var s = MenuPut("Decals/DEC_SmearA", new Vector3(x, h, -0.1f), 0f, g, "Decal_Yellow=Decal_Mint"); s.name = name;
                s.transform.rotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f + tilt, 0f); s.transform.localScale = new Vector3(len / 0.7f, 1f, w / 0.5f);
            }
            Strip("Strip_1", 1.45f, 1.65f, 0.85f, 1.7f, 0f); Strip("Strip_2", 1.95f, 1.65f, 0.85f, 1.75f, 1f); Strip("Strip_3", 2.5f, 1.6f, 0.7f, 1.8f, -10f);
            // the evidence: a paw on the wet strip, mint prints from the wall to the innocent one
            void Print(string dec, string name, Vector3 pos, Quaternion rot, float size, string paint)
            {
                var d = MenuPut("Decals/DEC_" + dec, pos, 0f, g, "Decal_Yellow=Decal_" + paint); d.name = name;
                d.transform.rotation = rot; d.transform.localScale = Vector3.one * size;
            }
            var wall = Quaternion.Euler(-90f, 0f, 0f);
            Print("Paw", "WallPaw_1", new Vector3(2.52f, 2.0f, -0.115f), wall * Quaternion.Euler(0f, 20f, 0f), 2.4f, "White");
            Print("Paw", "WallPaw_2", new Vector3(2.35f, 1.62f, -0.115f), wall * Quaternion.Euler(0f, -14f, 0f), 2.4f, "White");
            // shown by MenuStage when it is their turn
            Print("SmearB", "SideSmear", new Vector3(2.78f, 1.35f, -0.112f), wall * Quaternion.Euler(0f, 24f, 0f), 1f, "Mint");
            Print("Splash", "BucketSplash", new Vector3(2.0f, y + 0.02f, -2.1f), Quaternion.identity, 1f, "Mint");
            Vector3 from = new Vector3(2.5f, y + 0.015f, -2.2f), to = new Vector3(0.75f, y + 0.015f, -4.7f); var dir = Quaternion.LookRotation(to - from);
            for (int i = 0; i < 4; i++) Print("PawTrail", "PawTrail_" + i, Vector3.Lerp(from, to, (i + 0.5f) / 4f), dir, 1f, "Mint");
        }
    }
}
