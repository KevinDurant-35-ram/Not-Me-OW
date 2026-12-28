using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// v8 art pass, phase 1: generates Assets/Scenes/ArtStyleBoard.unity - the hero pest (before / v8 A / v8 B + an
    /// expression sheet), a tool, an appliance, a furniture piece and the renovation wall in every state - and renders it
    /// under both map lighting rigs into Recordings/ArtRework/01_StyleBoard/. Rebuilt from code every run.
    /// </summary>
    public static class ArtStyleBoard
    {
        public const string ScenePath = "Assets/Scenes/ArtStyleBoard.unity";
        public const string OutDir = "Recordings/ArtRework/01_StyleBoard";
        const string M = "Assets/Art/Models/";

        // left -> right: the lineup row (style-board prototypes vs. the in-game asset; the v7 originals live in
        // Recordings/ArtRework/00_Before), each entry = model path, x, y, yaw, scale
        static readonly (string path, float x, float y, float yaw, float scale, string label)[] Lineup =
        {
            ("Pests/Cat_LowPoly.fbx", -3.3f, 0f, 200f, 1f, "CAT (GAME)"),
            ("StyleBoard/Cat_v8_A.fbx", -2.6f, 0f, 200f, 1f, "CAT v8 A"),
            ("StyleBoard/Cat_v8_B.fbx", -1.9f, 0f, 200f, 1f, "CAT v8 B"),
            ("StyleBoard/Tool_PaintRoller_v8.fbx", -0.95f, 0.02f, 160f, 1.6f, "ROLLER v8"),
            ("StyleBoard/Prop_WashingMachine_v8.fbx", 0.25f, 0f, 200f, 1f, "WASHER v8"),
            ("StyleBoard/Env_Armchair_v8.fbx", 1.75f, 0f, 205f, 1f, "ARMCHAIR v8"),
            ("Viewmodels/Tool_PaintRoller.fbx", 3.0f, 0.02f, 160f, 1.6f, "ROLLER (GAME)"),
            ("Props/Prop_WashingMachine.fbx", 3.9f, 0f, 200f, 1f, "WASHER (GAME)"),
            ("Environment/Env_Armchair.fbx", 5.2f, 0f, 205f, 1f, "ARMCHAIR (GAME)"),
        };

        static readonly string[] Expressions = { "Neutral", "Smug", "Alarmed", "Offended", "Dizzy" };

        struct Rig { public string id; public Color sun, sky, equator, ground; public float intensity; public Vector3 dir; public string profile; public Color lamp; }

        static Rig[] Rigs()
        {
            var a = SixtySecondsPrototypeBuilder.LightingOf("RetroFlat");
            var b = SixtySecondsPrototypeBuilder.LightingOf("SunnyLoft");
            return new[]
            {
                new Rig { id = "RetroFlat", sun = a.sun, intensity = a.intensity, dir = a.direction, sky = a.sky, equator = a.equator, ground = a.ground, profile = "Assets/Generated/60sOfFun_VolumeProfile_RetroFlat.asset", lamp = new Color(1f, 0.78f, 0.5f) },
                new Rig { id = "SunnyLoft", sun = b.sun, intensity = b.intensity, dir = b.direction, sky = b.sky, equator = b.equator, ground = b.ground, profile = "Assets/Generated/60sOfFun_VolumeProfile_SunnyLoft.asset", lamp = new Color(1f, 0.95f, 0.85f) },
            };
        }

        [MenuItem("Tools/60s of Fun/Art/Build Style Board + Capture", priority = 42)]
        public static void BuildAndCapture()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[StyleBoard] stop Play Mode first"); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("StyleBoard").transform;
            BuildSet(root);
            var placed = new Dictionary<string, GameObject>();
            foreach (var e in Lineup)
            {
                var go = Place(e.path, root, new Vector3(e.x, e.y, 0.4f), e.yaw, e.scale);
                if (go != null)
                {
                    placed[e.label] = go;
                    if (e.path.Contains("_v8")) SetExpression(go, "Neutral");
                    Label(root, e.label, new Vector3(e.x, 0.02f, -0.25f));
                }
            }
            // expression sheet: five v8 B cats far left, facing the camera
            for (int i = 0; i < Expressions.Length; i++)
            {
                var go = Place("StyleBoard/Cat_v8_B.fbx", root, new Vector3(-9.6f + i * 0.5f, 0f, 0.4f), 180f, 1f);
                if (go != null) { SetExpression(go, Expressions[i]); Label(root, Expressions[i].ToUpper(), new Vector3(-9.6f + i * 0.5f, 0.02f, 0.12f)); }
            }
            // pest trio (v7 vs v8) + mouse / bird expression sheets
            (string path, float x, float yaw, string label)[] trio =
            {
                ("Pests/Mouse_LowPoly.fbx", -12.6f, 200f, "MOUSE (GAME)"), ("StyleBoard/Mouse_v8.fbx", -12.2f, 200f, "MOUSE v8"),
                ("Pests/Bird_LowPoly.fbx", -11.7f, 200f, "BIRD (GAME)"), ("StyleBoard/Bird_v8.fbx", -11.2f, 200f, "BIRD v8"),
                ("StyleBoard/Cat_v8_B.fbx", -10.6f, 200f, "CAT v8"),
            };
            foreach (var t in trio)
            {
                var go = Place(t.path, root, new Vector3(t.x, 0f, 0.4f), t.yaw, 1f);
                if (go != null) { if (t.path.Contains("_v8")) SetExpression(go, "Neutral"); Label(root, t.label, new Vector3(t.x, 0.02f, 0.12f)); }
            }
            for (int i = 0; i < Expressions.Length; i++)
            {
                var mo = Place("StyleBoard/Mouse_v8.fbx", root, new Vector3(6.2f + i * 0.22f, 0f, 0.4f), 180f, 1f);
                if (mo != null) SetExpression(mo, Expressions[i]);
                var bi = Place("StyleBoard/Bird_v8.fbx", root, new Vector3(6.0f + i * 0.3f, 0f, 1.2f), 180f, 1f);
                if (bi != null) SetExpression(bi, Expressions[i]);
            }
            BuildWallStates(root);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.85f;
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 1.6f; lamp.shadows = LightShadows.None;
            lamp.transform.position = new Vector3(0f, 2.6f, -1.2f);
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            var cam = new GameObject("BoardCam").AddComponent<Camera>();
            cam.fieldOfView = 34f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.1f, 0.09f);
            var cd = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.renderShadows = true;

            Directory.CreateDirectory(OutDir);
            int shots = 0;
            foreach (var rig in Rigs())
            {
                sun.color = rig.sun; sun.intensity = rig.intensity;
                sun.transform.rotation = Quaternion.LookRotation(rig.dir);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = rig.sky; RenderSettings.ambientEquatorColor = rig.equator; RenderSettings.ambientGroundColor = rig.ground;
                RenderSettings.sun = sun;
                lamp.color = rig.lamp;
                vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(rig.profile);

                shots += Shot(cam, rig.id + "_01_Lineup", new Vector3(1.0f, 1.35f, -5.6f), new Vector3(1.0f, 0.45f, 0.4f), 1600, 900);
                shots += Shot(cam, rig.id + "_02_Cats", new Vector3(-2.55f, 0.55f, -1.55f), new Vector3(-2.6f, 0.22f, 0.4f), 1600, 900);
                shots += Shot(cam, rig.id + "_03_Expressions", new Vector3(-8.6f, 0.4f, -2.25f), new Vector3(-8.6f, 0.24f, 0.4f), 1600, 900);
                shots += Shot(cam, rig.id + "_04_WallStates", new Vector3(10.5f, 1.25f, -3.1f), new Vector3(10.5f, 1.1f, 2.0f), 1600, 900);
                shots += Shot(cam, rig.id + "_05_Props", new Vector3(0.4f, 1.0f, -2.6f), new Vector3(0.4f, 0.45f, 0.4f), 1600, 900);
                shots += Shot(cam, rig.id + "_07_PestTrio", new Vector3(-11.6f, 0.45f, -1.5f), new Vector3(-11.6f, 0.16f, 0.4f), 1600, 900);
                shots += Shot(cam, rig.id + "_08_PestExpressions", new Vector3(6.6f, 0.42f, -1.1f), new Vector3(6.6f, 0.14f, 0.8f), 1600, 900);
                shots += Shot(cam, rig.id + "_06_Readability360p", new Vector3(1.0f, 1.6f, -9.5f), new Vector3(1.0f, 0.4f, 0.4f), 640, 360);
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[StyleBoard] " + shots + " shots -> " + Path.GetFullPath(OutDir));
        }

        // ------------------------------------------------------------------ set dressing (period room palette proposal)
        static Material Toon(string name, Color c, Texture tex = null, Vector2? tiling = null, float outline = 0f)
        {
            var m = new Material(Shader.Find("SixtyFun/ToonLit")) { name = name };
            m.SetColor("_BaseColor", c);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling ?? Vector2.one); }
            m.SetColor("_ShadowTint", new Color(0.66f, 0.56f, 0.68f));
            m.SetFloat("_SpecStrength", 0.05f);
            m.SetFloat("_RimStrength", 0.05f);
            m.SetFloat("_OutlineWidth", outline);
            return m;
        }

        static GameObject Slab(string name, Transform p, Vector3 c, Vector3 s, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(p, false); go.transform.position = c; go.transform.localScale = s;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static void BuildSet(Transform root)
        {
            var oak = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Generated/Textures/clean_oak.png");
            var paper = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Generated/Textures/hall_wallpaper.png");
            Slab("Floor", root, new Vector3(0, -0.05f, 0.5f), new Vector3(26f, 0.1f, 6f), Toon("Floor", Color.white, oak, new Vector2(10f, 2.4f)));
            Slab("WallUpper", root, new Vector3(0, 1.85f, 2.3f), new Vector3(26f, 2.3f, 0.1f), Toon("WallUpper", new Color(0.95f, 0.9f, 0.78f), paper, new Vector2(12f, 1.1f)));
            Slab("WallPanel", root, new Vector3(0, 0.38f, 2.24f), new Vector3(26f, 0.76f, 0.05f), Toon("WallPanel", new Color(0.24f, 0.49f, 0.47f)));
            Slab("Rail", root, new Vector3(0, 0.77f, 2.2f), new Vector3(26f, 0.04f, 0.06f), Toon("Rail", new Color(0.98f, 0.95f, 0.88f)));
            Slab("Skirting", root, new Vector3(0, 0.05f, 2.2f), new Vector3(26f, 0.1f, 0.05f), Toon("Skirting", new Color(0.98f, 0.95f, 0.88f)));
        }

        static void BuildWallStates(Transform root)
        {
            // one wallpaper wall + one paint wall, five panels each: BEFORE / IN PROGRESS / DONE / DAMAGED / TAR
            var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_Reno_Wallpaper.mat");
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_Reno_Paint.mat");
            string[] names = { "BEFORE", "IN PROGRESS", "DONE", "DAMAGED", "TAR" };
            for (int row = 0; row < 2; row++)
            {
                var mat = row == 0 ? paper : paint;
                if (mat == null) continue;
                for (int i = 0; i < 5; i++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                    go.name = "Wall_" + (row == 0 ? "Paper_" : "Paint_") + names[i];
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(8.3f + i * 1.1f, row == 0 ? 1.65f : 0.62f, 2.17f);
                    go.transform.localScale = new Vector3(1.0f, 0.95f, 1f);
                    var r = go.GetComponent<Renderer>();
                    r.sharedMaterial = mat;
                    var mpb = new MaterialPropertyBlock();
                    float clean = i == 0 ? 0f : i == 1 ? 0.55f : 1f;
                    mpb.SetFloat("_CleanProgress", clean);
                    mpb.SetFloat("_ProgressA", i == 0 ? 0f : 1f);
                    mpb.SetFloat("_UseMid", row == 0 ? 1f : 0f);
                    mpb.SetFloat("_WipeModeB", row == 0 ? 1f : 0f);
                    mpb.SetFloat("_Strips", 5f);
                    mpb.SetFloat("_SabotageAmount", i == 3 || i == 4 ? 0.75f : 0f);
                    mpb.SetFloat("_TarMode", i == 4 ? 1f : 0f);
                    mpb.SetVector("_TexScale", new Vector4(1f, 1f, 0, 0));
                    r.SetPropertyBlock(mpb);
                    if (row == 0) Label(root, names[i], new Vector3(8.3f + i * 1.1f, 2.2f, 2.1f), 0.07f, true);
                }
            }
        }

        // ------------------------------------------------------------------ helpers
        static GameObject Place(string rel, Transform parent, Vector3 pos, float yaw, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(M + rel);
            if (prefab == null) { Debug.LogWarning("[StyleBoard] missing " + rel); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static void Label(Transform root, string text, Vector3 pos, float size = 0.045f, bool onWall = false)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = onWall ? Quaternion.identity : Quaternion.Euler(70f, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.characterSize = size * 0.11f; tm.fontSize = 64; tm.color = new Color(0.12f, 0.1f, 0.09f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        /// <summary>Static pose of the v8 face rig for one expression (the runtime animator blends the same nodes).</summary>
        public static void SetExpression(GameObject pest, string expr)
        {
            foreach (var r in pest.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.StartsWith("Mouth_") && n != "Mouth_Pivot") r.enabled = n == "Mouth_" + expr;
                if (n.StartsWith("Pupil_Spiral_")) r.enabled = expr == "Dizzy";
                if (n.StartsWith("Pupil_") && n.EndsWith("_Pivot")) r.enabled = expr != "Dizzy";
            }
            float lid = expr == "Smug" ? 0.55f : expr == "Offended" ? 0.42f : expr == "Dizzy" ? 0.3f : 0f;
            foreach (var side in new[] { "L", "R" })
            {
                float s = side == "L" ? -1f : 1f;
                var lidT = SfUtil.FindDeep(pest.transform, "Eyelid_" + side + "_Pivot");
                if (lidT) lidT.localScale = new Vector3(1f, Mathf.Max(0.001f, lid), 1f);
                var brow = SfUtil.FindDeep(pest.transform, "Brow_" + side + "_Pivot");
                if (brow)
                {
                    float rz = expr == "Offended" ? -s * 22f : expr == "Smug" ? (side == "R" ? 14f : -6f) : expr == "Alarmed" ? s * 10f : expr == "Dizzy" ? s * 18f : 0f;
                    float up = expr == "Alarmed" ? 0.012f : expr == "Offended" ? -0.006f : 0f;
                    brow.localRotation = Quaternion.Euler(0, 0, rz);
                    brow.localPosition += new Vector3(0, up, 0);
                }
                var pupil = SfUtil.FindDeep(pest.transform, "Pupil_" + side + "_Pivot");
                if (pupil)
                {
                    float sc = expr == "Alarmed" ? 0.72f : 1f;
                    pupil.localScale = new Vector3(sc, sc, 1f);
                    if (expr == "Smug") pupil.localPosition += new Vector3(s * -0.004f + 0.006f, 0, 0);
                }
            }
        }

        static int Shot(Camera cam, string name, Vector3 pos, Vector3 look, int w, int h)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            return 1;
        }
    }
}
