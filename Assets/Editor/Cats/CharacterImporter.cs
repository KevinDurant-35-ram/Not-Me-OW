using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Import rule for the rigged characters (Assets/Art/Characters, made by Tools/Blender/import_tripo_characters.py).
    /// Separate from AssetImportValidator on purpose: that one strips rigs and clips from Assets/Art/Models.
    /// </summary>
    public class CharacterImporter : AssetPostprocessor
    {
        public const string Root = "Assets/Art/Characters/";
        static readonly HashSet<string> Loops = new HashSet<string>
        {
            // cat
            "Idle", "Walk", "Trot", "Run", "Zoom", "RunLoot", "Drift", "DriftR", "ScratchWall", "ScratchRun", "ScratchRunL", "ScratchFloor", "Innocent", "InnocentLick", "InnocentLoaf", "InnocentTilt", "InnocentOver", "InnocentOverT", "Caught", "HeldFront", "HeldArm",
            "InAppliance", "Dizzy", "Victory", "VictoryT", "Sad", "SadT",
            // painter
            "Stomp", "RollWall", "Wallpaper", "Mop", "ReachUp", "Carry", "Tantrum", "Fumble", "FixFuse", "StuckGlue", "SitDizzy", "BucketWalk", "BucketPull",
            "Triumph", "Despair", "Write",
            "WalkTool", "Hurry", "HurryTool", "Shuffle", "CarryArm", "Hold", "HoldArm",
            // mischief
            "WallTalk", "ScrubWall", "PetCat", "AngerBoil", "AngerGrumble", "AngerHum", "Loaf",
            // micro
            "Argue", "PopWrap", "PhotoAim", "HatGrope", "Dance", "RideHat"
        };

        public override uint GetVersion() => 11;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
            mi.importCameras = mi.importLights = mi.importBlendShapes = false;
            mi.importNormals = ModelImporterNormals.Calculate;      // smooth shading everywhere: the ink outline never splits
            mi.normalSmoothingAngle = 75f;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.optimizeGameObjects = false;                          // face, tail and sockets are driven from code
            mi.importAnimation = true;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.animationRotationError = mi.animationPositionError = mi.animationScaleError = 0.3f;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.name.Substring(c.name.LastIndexOf('|') + 1);
                c.loopTime = Loops.Contains(c.name);
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = false;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = assetPath.Contains("Newspaper") ? 512 : 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
        }

        // ------------------------------------------------------------------ derived assets
        static Material Mat(string name, string tex, float outline)
        {
            string p = Root + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find(AssetImportValidator.ToonShaderName)); AssetDatabase.CreateAsset(m, p); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + tex + ".png"));
            m.SetColor("_BaseColor", new Color(0.94f, 0.94f, 0.94f));
            m.SetColor("_ShadowTint", new Color(0.62f, 0.52f, 0.66f));
            m.SetFloat("_Bands", 2f);
            m.SetFloat("_RampThreshold", 0.46f);
            m.SetFloat("_RampSmooth", 0.06f);
            m.SetFloat("_SpecStrength", 0.14f);
            m.SetFloat("_Gloss", 26f);
            m.SetFloat("_RimStrength", 0.3f);
            m.SetFloat("_RimLightGate", 0.8f);
            m.SetFloat("_VertexAO", 1f);                          // vertex colour B = outline width, painted by the Blender script
            m.SetFloat("_MapGloss", 0f);
            m.SetFloat("_OutlineWidth", outline);
            m.SetFloat("_OutlineTintMix", 0.55f);
            m.SetFloat("_OutlineMaxDist", 8f);
            EditorUtility.SetDirty(m);
            return m;
        }

        [System.Serializable] class GaitFile { public CharacterClips.Gait[] gaits; }

        /// <summary>Materials + one prefab-ready clip set per character. Safe to run repeatedly.</summary>
        public static void BuildDerived()
        {
            Mat("M_Characters", "T_Characters", 1.36f);
            Mat("M_Inspector", "T_Inspector", 1.36f);
            Mat("M_Newspaper", "T_Newspaper", 1.2f);
            RefreshClips();
        }

        /// <summary>After a new FBX: the clip sets and gaits only, the tuned materials stay as they are.</summary>
        [MenuItem("Tools/60s of Fun/Cats/Refresh Character Clips", priority = 104)]
        public static void RefreshClips()
        {
            foreach (var n in new[] { "Painter", "CatGinger", "CatTuxedo" })
            {
                string p = Root + n + "_Clips.asset";
                var set = AssetDatabase.LoadAssetAtPath<CharacterClips>(p);
                if (set == null) { set = ScriptableObject.CreateInstance<CharacterClips>(); AssetDatabase.CreateAsset(set, p); }
                set.clips = AssetDatabase.LoadAllAssetsAtPath(Root + n + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
                set.gaits = JsonUtility.FromJson<GaitFile>(File.ReadAllText(Root + (n == "Painter" ? "PainterGaits.json" : "CatGaits.json"))).gaits;
                EditorUtility.SetDirty(set);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Cats] character clips refreshed");
        }

        public static GameObject Spawn(string fbx, string name, Transform parent, string bodyMaterial = "M_Characters")
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + fbx + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = name;
            var body = AssetDatabase.LoadAssetAtPath<Material>(Root + bodyMaterial + ".mat");
            var news = AssetDatabase.LoadAssetAtPath<Material>(Root + "M_Newspaper.mat");
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.sharedMaterial = r.name == "Painter_Hat" ? news : body;
                r.updateWhenOffscreen = true;                        // poses leave the rest bounds (jumps, falls)
                r.quality = SkinQuality.Bone4;
            }
            var an = go.GetComponent<Animator>();
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var ca = go.AddComponent<CharacterAnimator>();
            ca.set = AssetDatabase.LoadAssetAtPath<CharacterClips>(Root + fbx + "_Clips.asset");
            return go;
        }
    }
}
