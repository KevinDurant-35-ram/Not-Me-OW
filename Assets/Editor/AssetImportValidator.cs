using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Import pipeline for the 3D-modeling skill asset pack:
    /// - forces identity-transform FBX import (preserve hierarchy, baked axis conversion, scale 1)
    /// - converts every imported material description into URP/Lit (zero pink meshes), reading
    ///   name tags authored in Blender: __metal __gloss __glass __eye __emit
    /// - validates the manifest + required pivot names before the scene builder runs.
    /// </summary>
    public class AssetImportValidator : AssetPostprocessor
    {
        public const string ModelRoot = "Assets/Art/Models/";

        public static readonly Dictionary<string, string[]> Manifest = new Dictionary<string, string[]>
        {
            { "Pests/Cat_LowPoly.fbx", new[] { "Body", "Head_Pivot", "Tail_Pivot", "Tail_Mid_Pivot", "Tail_Tip_Pivot", "Leg_FL_Pivot", "Leg_FR_Pivot", "Leg_BL_Pivot", "Leg_BR_Pivot", "Ear_L_Pivot", "Ear_R_Pivot", "Eyelid_L_Pivot", "Eyelid_R_Pivot" } },
            { "Pests/Bird_LowPoly.fbx", new[] { "Body", "Head_Pivot", "Wing_L_Pivot", "Wing_R_Pivot", "Wing_L_Tip_Pivot", "Wing_R_Tip_Pivot", "Tail_Pivot", "Leg_L_Pivot", "Leg_R_Pivot", "Eyelid_L_Pivot", "Eyelid_R_Pivot" } },
            { "Pests/Mouse_LowPoly.fbx", new[] { "Body", "Head_Pivot", "Tail_Pivot", "Tail_Mid_Pivot", "Tail_Tip_Pivot", "Ear_L_Pivot", "Ear_R_Pivot", "Eyelid_L_Pivot", "Eyelid_R_Pivot", "Leg_FL_Pivot", "Leg_FR_Pivot", "Leg_BL_Pivot", "Leg_BR_Pivot" } },
            { "Viewmodels/Painter_Hands.fbx", new[] { "Hand_L_Pivot", "Hand_R_Pivot", "Fingers_L_Pivot", "Fingers_R_Pivot", "Thumb_L_Pivot", "Thumb_R_Pivot", "Finger_R_1_Pivot", "Finger_R_4_Tip_Pivot", "Finger_L_2_Tip_Pivot", "Thumb_R_Tip_Pivot", "Watch_Pivot" } },
            { "Viewmodels/Tool_Hammer.fbx", new[] { "Hammer_Head" } },
            { "Viewmodels/Tool_PuttyKnife.fbx", new string[0] },
            { "Viewmodels/Tool_Mop.fbx", new string[0] },
            { "Viewmodels/Gadget_Mallet.fbx", new string[0] },
            { "Viewmodels/Gadget_AirHorn.fbx", new string[0] },
            { "Viewmodels/Gadget_NetLauncher.fbx", new string[0] },
            { "Viewmodels/Gadget_LaserPointer.fbx", new string[0] },
            { "Props/Prop_Nail.fbx", new string[0] },
            { "Props/Prop_NetProjectile.fbx", new[] { "Net_Weights" } },
            { "Viewmodels/Tool_PaintRoller.fbx", new[] { "Roller_Cylinder_Pivot" } },
            { "Viewmodels/Tool_WallpaperBrush.fbx", new string[0] },
            { "Viewmodels/Tool_SprayBottle.fbx", new[] { "Trigger_Pivot" } },
            { "Viewmodels/Tool_PaintBazooka.fbx", new string[0] },
            { "Viewmodels/Tool_Vacuum.fbx", new string[0] },
            { "Viewmodels/Painter_WorkBoot.fbx", new string[0] },
            { "Viewmodels/Painter_MopStick.fbx", new[] { "MopStick_Blade" } },
            { "Props/Prop_GasStove.fbx", new string[0] },
            { "Props/Prop_LaundryBasket.fbx", new[] { "Laundry_Pivot" } },
            { "Props/Prop_LinenCloset.fbx", new[] { "Door_L_Pivot", "Door_R_Pivot" } },
            { "Props/Costume_IceCap.fbx", new string[0] },
            { "Props/Costume_SockHat.fbx", new string[0] },
            { "Props/Prop_VintageWindow.fbx", new[] { "Frame", "Sash_L_Pivot", "Sash_R_Pivot", "Latch_Pivot" } },
            { "Props/Prop_GasStoveAndPot.fbx", new[] { "SoupPot_Pivot", "Lid_Pivot" } },
            { "Props/Prop_WashingMachine.fbx", new[] { "Door_Pivot", "Drum_Pivot" } },
            { "Props/Prop_RetroFridge.fbx", new[] { "Door_Pivot" } },
            { "Props/Prop_VintageToilet.fbx", new[] { "Lid_Pivot", "Lever_Pivot" } },
            { "Props/Prop_ChandelierFan.fbx", new[] { "Blades_Pivot" } },
            { "Props/Prop_FuseBox.fbx", new[] { "Door_Pivot", "BreakerSwitch_Pivot" } },
            { "Props/Prop_SupplyStack.fbx", new string[0] },
            { "Props/Prop_PaintBucket.fbx", new string[0] },
            { "Props/Prop_GlueBucket.fbx", new string[0] },
            { "Props/Prop_Mousetrap.fbx", new[] { "SnapBar_Pivot" } },
            { "Props/Prop_VentGrate.fbx", new string[0] },
            { "Props/Prop_FrontDoor.fbx", new[] { "DoorLeaf_Pivot" } },
            { "Environment/Env_RetroDrapes.fbx", new string[0] },
            { "Environment/Env_LoftBlind.fbx", new string[0] },
            { "Environment/Env_RecordConsole.fbx", new string[0] },
            { "Environment/Env_SunrisePrints.fbx", new string[0] },
            { "Environment/Env_Sofa.fbx", new string[0] },
            { "Environment/Env_CoffeeTable.fbx", new string[0] },
            { "Environment/Env_Bed.fbx", new string[0] },
            { "Environment/Env_Dresser.fbx", new string[0] },
            { "Environment/Env_Stepladder.fbx", new string[0] },
            { "Environment/Env_Radiator.fbx", new string[0] },
            { "Environment/Env_PendantLamp.fbx", new string[0] },
            { "Environment/Env_FramedPicture.fbx", new string[0] },
            { "Environment/Env_Bookshelf.fbx", new string[0] },
            { "Environment/Env_Plant.fbx", new string[0] },
            { "Environment/Env_Rug.fbx", new string[0] },
            { "Environment/Env_KitchenCounter.fbx", new string[0] },
            { "Environment/Env_Bathtub.fbx", new string[0] },
            { "Environment/Env_Armchair.fbx", new string[0] },
            { "Environment/Env_FloorLamp.fbx", new string[0] },
            { "Environment/Env_Boxes.fbx", new string[0] },
            { "Environment/Env_DropCloth.fbx", new string[0] },
            { "Environment/Env_TvStand.fbx", new string[0] },
        };

        public override uint GetVersion() => 6;   // v8: palette material + sf_hidden + texture rules
        public const string ToonShaderName = "SixtyFun/ToonLit";
        public override int GetPostprocessOrder() => 50; // after URP's own material description preprocessor

        /// <summary>Recorded SFX (Kenney CC0, Assets/Resources/Sfx): mono, peak-normalised, decompressed on load
        /// (GetData works for the trailer mixer), low-latency playback.</summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Sfx/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.SetOverrideSampleSettings("Standalone", new AudioImporterSampleSettings { loadType = AudioClipLoadType.DecompressOnLoad, compressionFormat = AudioCompressionFormat.Vorbis, quality = 0.85f, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate });
            var d = ai.defaultSampleSettings;
            d.loadType = AudioClipLoadType.DecompressOnLoad; d.compressionFormat = AudioCompressionFormat.Vorbis; d.quality = 0.85f;
            ai.defaultSampleSettings = d;
            var so = new SerializedObject(ai);
            var norm = so.FindProperty("m_Normalize");
            if (norm != null) { norm.boolValue = false;   // v8: the library is loudness-mastered by Tools/Audio/sfx_forge.py - keep its levels
                so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // ------------------------------------------------------------------ v8 art pipeline: textures + shared palette material
        public const string ArtTextureRoot = "Assets/Art/Textures/";
        public const string PaletteTexturePath = ArtTextureRoot + "T_Palette.png";
        public const string PaletteMaterialPath = "Assets/Art/Materials/M_ToonPalette.mat";

        /// <summary>Standard import settings for every generated art texture (Tools/Textures): sRGB colour maps,
        /// mipmapped, trilinear + aniso for tiling patterns; the palette atlas is uncompressed, clamped, bilinear.</summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtTextureRoot) || assetPath.StartsWith(ArtTextureRoot.TrimEnd('/') + "/Look/")) return;      // the sheets of the new look are large on purpose: CatsHouseLook.Tex sets them up
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = !assetPath.Contains("_Mask") && !assetPath.Contains("_Data");
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = false;
            ti.isReadable = false;
            if (assetPath == PaletteTexturePath)
            {
                ti.maxTextureSize = 512;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapFilter = TextureImporterMipFilter.BoxFilter;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            else
            {
                ti.maxTextureSize = 1024;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 4;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            }
        }

        /// <summary>The one shared toon material every v8 palette mesh uses (atlas + vertex AO + gloss mask).</summary>
        public static Material EnsurePaletteMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (m == null)
            {
                System.IO.Directory.CreateDirectory("Assets/Art/Materials");
                m = new Material(Shader.Find(ToonShaderName)) { name = "M_ToonPalette" };
                AssetDatabase.CreateAsset(m, PaletteMaterialPath);
            }
            ConfigurePaletteMaterial(m, "");
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void ConfigurePaletteMaterial(Material m, string path)
        {
            var toon = Shader.Find(ToonShaderName);
            if (toon != null && m.shader != toon) m.shader = toon;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_ShadowTint", new Color(0.62f, 0.52f, 0.66f));
            m.SetFloat("_Bands", 2f);
            m.SetFloat("_MapGloss", 1f);
            m.SetFloat("_VertexAO", 1f);
            m.SetFloat("_SpecStrength", 0.12f);
            m.SetFloat("_Gloss", 24f);
            m.SetFloat("_RimStrength", 0.32f);
            m.SetFloat("_RimLightGate", 0.8f);
            m.SetFloat("_AccentStrength", 0.9f);
            m.SetColor("_AccentColor", new Color(0.204f, 0.722f, 0.537f));
            m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_OutlineWidth", 1.1f);
            m.SetFloat("_OutlineTintMix", 0.55f);
            m.SetFloat("_OutlineMaxDist", 8f);
            m.enableInstancing = true;
        }

        readonly List<GameObject> pendingHidden = new List<GameObject>();

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelRoot)) return;
            context.DependsOnSourceAsset(PaletteTexturePath);
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.preserveHierarchy = true;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importNormals = ModelImporterNormals.Import;
            mi.isReadable = true; // NavMesh + mesh queries at runtime
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.addCollider = false;
        }

        void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith(ModelRoot)) return;
            BuildMaterial(description, material, assetPath);
        }

        /// <summary>Bakes per-vertex smoothed normals into UV3 so the toon ink outline never splits on hard edges.</summary>
        readonly List<KeyValuePair<GameObject, string>> pendingParents = new List<KeyValuePair<GameObject, string>>();

        /// <summary>Models arrive flat; Blender stores each node's parent in the FBX custom property "sf_parent".</summary>
        void OnPostprocessGameObjectWithUserProperties(GameObject go, string[] names, object[] values)
        {
            if (!assetPath.StartsWith(ModelRoot)) return;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] == "sf_parent" && values[i] is string s && s.Length > 0)
                    pendingParents.Add(new KeyValuePair<GameObject, string>(go, s));
                if (names[i] == "sf_hidden") pendingHidden.Add(go);
            }
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(ModelRoot)) return;
            foreach (var kv in pendingParents)
            {
                if (kv.Key == null) continue;
                var parent = FindDeep(root.transform, kv.Value);
                if (parent != null && parent != kv.Key.transform && !parent.IsChildOf(kv.Key.transform))
                    kv.Key.transform.SetParent(parent, true);
            }
            pendingParents.Clear();
            // v8: expression variants etc. ship hidden; the animator toggles Renderer.enabled
            foreach (var go in pendingHidden)
                if (go != null && go.TryGetComponent<Renderer>(out var hr)) hr.enabled = false;
            pendingHidden.Clear();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) BakeOutlineNormals(mf.sharedMesh);
            // v8: every "M_Palette" slot points at the ONE shared palette material asset (SRP batcher + one look)
            var shared = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (shared != null)
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && mats[i].name.StartsWith("M_Palette")) { mats[i] = shared; changed = true; }
                    if (changed) r.sharedMaterials = mats;
                }
        }

        public static void BakeOutlineNormals(Mesh mesh)
        {
            var verts = mesh.vertices;
            var normals = mesh.normals;
            if (normals == null || normals.Length != verts.Length) return;
            var acc = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 10000f), Mathf.RoundToInt(v.y * 10000f), Mathf.RoundToInt(v.z * 10000f));
            for (int i = 0; i < verts.Length; i++)
            {
                var k = Key(verts[i]);
                acc.TryGetValue(k, out var n);
                acc[k] = n + normals[i];
            }
            var smooth = new List<Vector4>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                var n = acc[Key(verts[i])].normalized;
                smooth.Add(new Vector4(n.x, n.y, n.z, 0f));
            }
            mesh.SetUVs(3, smooth);
        }

        static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit");
        static Shader ToonShader => Shader.Find(ToonShaderName);

        static void BuildMaterial(MaterialDescription d, Material m, string path)
        {
            string n = d.materialName ?? m.name ?? "";
            Color col = Color.white;
            if (d.TryGetProperty("DiffuseColor", out Vector4 dc)) col = new Color(dc.x, dc.y, dc.z, 1f);
            else if (d.TryGetProperty("BaseColor", out Vector4 bc)) col = new Color(bc.x, bc.y, bc.z, 1f);
            var toon = ToonShader;
            if (n.StartsWith("M_Palette") && toon != null) { ConfigurePaletteMaterial(m, path); return; }
            if (n.Contains("__glass") || toon == null)
            {
                var lit = LitShader;
                if (lit == null) return;
                m.shader = lit;
                ApplyTags(m, n, col);
                return;
            }
            m.shader = toon;
            ApplyToon(m, n, col, path);
        }

        /// <summary>Toy-box toon look: per-tag highlight/rim, eye emission slot, bulb glow, outline width per asset family.</summary>
        public static void ApplyToon(Material m, string n, Color col, string path)
        {
            m.SetColor("_BaseColor", col);
            float lum = col.r * 0.3f + col.g * 0.59f + col.b * 0.11f;
            // shadow tint: cool lavender, a little lighter on bright surfaces so whites stay readable
            m.SetColor("_ShadowTint", Color.Lerp(new Color(0.56f, 0.46f, 0.6f), new Color(0.72f, 0.66f, 0.76f), lum));
            m.SetFloat("_SpecStrength", 0.12f);
            m.SetFloat("_Gloss", 24f);
            m.SetFloat("_RimStrength", 0.3f);
            m.SetColor("_EmissionColor", Color.black);
            if (n.Contains("__gloss")) { m.SetFloat("_SpecStrength", 0.5f); m.SetFloat("_Gloss", 48f); }
            if (n.Contains("__metal")) { m.SetFloat("_SpecStrength", 0.85f); m.SetFloat("_Gloss", 22f); m.SetFloat("_RimStrength", 0.55f); }
            if (n.Contains("__eye")) { m.SetFloat("_SpecStrength", 0.3f); m.SetFloat("_RimStrength", 0f); }
            if (n.Contains("__emit")) { m.SetColor("_EmissionColor", col * 1.5f); m.SetFloat("_RimStrength", 0f); }
            float width = 1f;
            if (path.Contains("/Pests/")) width = 1.35f;
            else if (path.Contains("/Viewmodels/")) width = 0.7f;
            else if (path.Contains("/Environment/")) width = 0.9f;
            if (n.Contains("__eye") || n.Contains("Spark") || n.Contains("Pupil")) width *= 0.35f;
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_OutlineTintMix", 0.35f);
        }

        public static void ApplyTags(Material m, string n, Color col)
        {
            float smooth = 0.28f, metal = 0f;
            if (n.Contains("__gloss")) smooth = 0.72f;
            if (n.Contains("__metal")) { smooth = 0.68f; metal = 0.75f; }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.DisableKeyword("_EMISSION");
            if (n.Contains("__eye"))
            {
                m.SetFloat("_Smoothness", 0.85f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black); // driven by blackout at runtime
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (n.Contains("__emit"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 1.6f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (n.Contains("__glass"))
            {
                col.a = 0.32f;
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Smoothness", 0.92f);
                MakeTransparent(m);
            }
        }

        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
        }

        // ------------------------------------------------------------------ validation
        public struct Report
        {
            public int found, missing, pivotErrors, pinkMaterials;
            public string text;
            public bool Ok => missing == 0 && pivotErrors == 0 && pinkMaterials == 0;
        }

        public static Report ValidateAll()
        {
            var r = new Report();
            var sb = new StringBuilder();
            foreach (var kv in Manifest)
            {
                string path = ModelRoot + kv.Key;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { r.missing++; sb.AppendLine("MISSING  " + path + " (primitive fallback will be used)"); continue; }
                r.found++;
                foreach (var pivot in kv.Value)
                {
                    if (FindDeep(go.transform, pivot) == null) { r.pivotErrors++; sb.AppendLine("PIVOT    " + path + " missing '" + pivot + "'"); }
                }
                foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var mat in rend.sharedMaterials)
                    {
                        if (mat == null || mat.shader == null || mat.shader.name.Contains("Error") ||
                            !(mat.shader.name.StartsWith("Universal Render Pipeline") || mat.shader.name == ToonShaderName))
                        {
                            r.pinkMaterials++;
                            sb.AppendLine("MATERIAL " + path + " renderer '" + rend.name + "' uses non-URP shader " + (mat && mat.shader ? mat.shader.name : "<null>"));
                        }
                    }
                }
            }
            sb.Insert(0, string.Format("3D asset pack: {0}/{1} found, {2} pivot errors, {3} non-URP materials\n", r.found, Manifest.Count, r.pivotErrors, r.pinkMaterials));
            r.text = sb.ToString();
            return r;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var f = FindDeep(t.GetChild(i), name); if (f) return f; }
            return null;
        }

        [MenuItem("Tools/60s of Fun/Validate 3D Asset Pack", priority = 20)]
        public static void ValidateMenu()
        {
            AssetDatabase.ImportAsset(ModelRoot.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var r = ValidateAll();
            if (r.Ok) Debug.Log("[60s] " + r.text); else Debug.LogWarning("[60s] " + r.text);
        }
    }
}
