using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Finishes Assets/Art/Models/RetroFlatA after AssetImportValidator: COL_ children become colliders, Blender custom
    /// properties become PropTags, MT_ material slots point at the shared tiling materials. Other models are not touched.
    /// </summary>
    public class RetroFlatAImporter : AssetPostprocessor
    {
        public const string Models = "Assets/Art/Models/RetroFlatA/", Textures = "Assets/Art/Textures/RetroFlatA/", Materials = "Assets/Art/Materials/RetroFlatA/";
        const string Report = "Temp/RetroFlatA/unity_report.csv";

        // slot -> texture. Swap PaperA / PaperB / DadoA / DadoB per room with the MT_WP_, MT_WT_ and MT_DA_ materials.
        static readonly Dictionary<string, string> Slots = new Dictionary<string, string>
        {
            { "PaperA", "WP_Hall" }, { "PaperB", "WP_Living" }, { "DadoA", "DA_Walnut" }, { "DadoB", "DA_Cream" }, { "Bare", "Bare" }, { "FreshPaint", "FreshPaint" },
            { "Plaster", "Plaster" }, { "PaperBack", "PaperBack" }, { "Parquet", "FL_Parquet" }, { "Lino", "FL_Lino" }, { "SmallTile", "FL_SmallTile" },
            { "CarpetPink", "FL_CarpetPink" }, { "CarpetBlue", "FL_CarpetBlue" }, { "AtticBoards", "FL_Attic" }, { "CeilPlanks", "CL_Planks" },
        };
        static readonly Dictionary<string, Color> Paints = new Dictionary<string, Color>
        {
            { "Yellow", new Color(1f, 0.83f, 0.36f) }, { "Coral", new Color(1f, 0.43f, 0.38f) }, { "Mint", new Color(0.5f, 0.89f, 0.76f) }, { "Teal", new Color(0.18f, 0.5f, 0.52f) }, { "White", new Color(1f, 0.99f, 0.95f) },
        };

        public override int GetPostprocessOrder() => 60;
        public override uint GetVersion() => 3;      // raise after every change to what the importer builds

        readonly Dictionary<GameObject, Dictionary<string, object>> props = new Dictionary<GameObject, Dictionary<string, object>>();

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Textures) || !assetPath.Contains("Decals")) return;
            var ti = (TextureImporter)assetImporter;
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048;
        }

        void OnPostprocessGameObjectWithUserProperties(GameObject go, string[] names, object[] values)
        {
            if (!assetPath.StartsWith(Models)) return;
            var d = props[go] = new Dictionary<string, object>();
            for (int i = 0; i < names.Length; i++) d[names[i]] = values[i];
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Models)) return;
            foreach (var kv in props)
            {
                var go = kv.Key; var d = kv.Value;
                if (go == null) continue;
                string Str(string k) => d.TryGetValue(k, out var v) && v != null ? v.ToString() : "";
                if (Str("rf_alias") != "") go.name = Str("rf_alias");
                if (Str("rf_col") != "") MakeCollider(go, Str("rf_col"));
                if (!d.ContainsKey("mass_class")) continue;
                var t = root.AddComponent<PropTags>();
                string[] List(string k) => Str(k).Split(',').Select(s => s.Trim()).Where(s => s != "").ToArray();
                t.interact = List("interact"); t.variants = List("variants"); t.massClass = Str("mass_class"); t.heightTier = Str("height_tier"); t.room = Str("room");
                int.TryParse(Str("noise_level"), out t.noiseLevel);
            }
            props.Clear();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || !ms[i].name.StartsWith("MT_")) continue;
                    string path = Materials + (ms[i].name == "MT_DECAL" ? "MT_Decal_Yellow" : ms[i].name) + ".mat";
                    context.DependsOnSourceAsset(path);
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m != null) ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }

        static void MakeCollider(GameObject go, string kind)
        {
            var mf = go.GetComponent<MeshFilter>(); var mesh = mf.sharedMesh; var b = mesh.bounds;
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>()); Object.DestroyImmediate(mf);
            if (kind == "box") { var c = go.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; }
            else if (kind == "sphere") { var c = go.AddComponent<SphereCollider>(); c.center = b.center; c.radius = b.extents.y; }
            else if (kind == "capsule") { var c = go.AddComponent<CapsuleCollider>(); int k = b.size.x > b.size.y && b.size.x > b.size.z ? 0 : b.size.z > b.size.y ? 2 : 1; c.direction = k; c.center = b.center; c.height = b.size[k]; c.radius = b.extents[(k + 1) % 3]; }
            else { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; }
        }

        [MenuItem("Tools/60s of Fun/Art/RetroFlat A - Materials + Reimport", priority = 320)]
        public static void Setup()
        {
            Directory.CreateDirectory(Materials);
            AssetDatabase.ImportAsset(Textures.TrimEnd('/'), ImportAssetOptions.ImportRecursive);
            foreach (var kv in Slots) Surface(kv.Key, kv.Value);
            foreach (var f in Directory.GetFiles(Textures, "T_W*.png").Concat(Directory.GetFiles(Textures, "T_DA_*.png"))) { string n = Path.GetFileNameWithoutExtension(f).Substring(2); Surface(n, n); }
            var decal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_Decal.mat");
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "T_Decals_RetroFlatA.png");
            foreach (var kv in Paints)
            {
                var m = Get("MT_Decal_" + kv.Key, decal); m.SetTexture("_BaseMap", sheet); m.SetColor("_BaseColor", kv.Value); EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(Models.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            WriteReport();
        }

        static Material Get(string name, Material template)
        {
            string p = Materials + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null) return m;
            m = new Material(template) { name = name }; AssetDatabase.CreateAsset(m, p); return m;
        }

        /// <summary>Same toon settings as the walls and floors already in the flat, new texture. The UVs are in metres.</summary>
        static void Surface(string slot, string tex)
        {
            var m = Get("MT_" + slot, AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/M_HallWallpaper.mat"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "T_" + tex + ".png")); m.SetTextureScale("_BaseMap", Vector2.one);
            m.enableInstancing = true; EditorUtility.SetDirty(m);
        }

        static string Box(Bounds b) => System.FormattableString.Invariant($"{b.min.x:F3}|{b.min.y:F3}|{b.min.z:F3}|{b.max.x:F3}|{b.max.y:F3}|{b.max.z:F3}");

        /// <summary>Collider bounds in asset space; Collider.bounds is empty on assets that are not in a scene.</summary>
        static Bounds ColliderBounds(GameObject go)
        {
            Bounds all = default; bool any = false;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                var b = c switch
                {
                    BoxCollider x => new Bounds(x.center, x.size), SphereCollider x => new Bounds(x.center, Vector3.one * x.radius * 2f),
                    CapsuleCollider x => new Bounds(x.center, Vector3.one * x.radius * 2f + (x.direction == 0 ? Vector3.right : x.direction == 1 ? Vector3.up : Vector3.forward) * Mathf.Max(0f, x.height - x.radius * 2f)),
                    _ => ((MeshCollider)c).sharedMesh.bounds,
                };
                b.center += c.transform.position;                       // imported nodes have no rotation or scale (checked as strayTransforms)
                if (any) all.Encapsulate(b); else { all = b; any = true; }
            }
            return all;
        }

        /// <summary>What Unity really imported: the numbers in asset_manifest.csv come from here.</summary>
        public static void WriteReport()
        {
            var sb = new StringBuilder("name,tris,w,h,d,colliders,tags,badMaterials,strayTransforms,meshBounds,colBounds\n");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Models.TrimEnd('/') }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                long tris = 0; Bounds b = default; bool any = false; int bad = 0;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    for (int i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3;
                    if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
                    bad += r.sharedMaterials.Count(m => m == null || (m.name.StartsWith("MT_") && !AssetDatabase.GetAssetPath(m).StartsWith(Materials)));
                }
                int stray = go.GetComponentsInChildren<Transform>(true).Count(t => Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.01f || (t.localScale - Vector3.one).sqrMagnitude > 1e-6f);
                var tags = go.GetComponent<PropTags>();
                sb.AppendLine(System.FormattableString.Invariant($"{go.name},{tris},{b.size.x:F3},{b.size.y:F3},{b.size.z:F3},{go.GetComponentsInChildren<Collider>(true).Length},{(tags != null ? tags.interact.Length : -1)},{bad},{stray},{Box(b)},{Box(ColliderBounds(go))}"));
            }
            Directory.CreateDirectory("Temp/RetroFlatA"); File.WriteAllText(Report, sb.ToString()); Debug.Log("[RetroFlat A] " + Report);
        }
    }
}
