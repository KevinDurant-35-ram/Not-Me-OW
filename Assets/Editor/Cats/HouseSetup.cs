using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Collects the five things of stage 2 into Resources/House/HouseKit.asset. Safe to run again.</summary>
    public static class HouseSetup
    {
        [MenuItem("Tools/60s of Fun/Cats/House - Collect Kit", priority = 106)]
        public static void Go()
        {
            const string At = "Assets/Resources/House/HouseKit.asset", M = "Assets/Art/Models/RetroFlatA/Shared/SM_Shared_"; if (!AssetDatabase.IsValidFolder("Assets/Resources/House")) AssetDatabase.CreateFolder("Assets/Resources", "House");
            var k = AssetDatabase.LoadAssetAtPath<HouseKit>(At); if (k == null) { k = ScriptableObject.CreateInstance<HouseKit>(); AssetDatabase.CreateAsset(k, At); }
            var names = new[] { "WallpaperRoll_A", "NewspaperHat", "PaintRoller", "PaintBucket_M", "WorkLamp" }; k.things = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++) { k.things[i] = AssetDatabase.LoadAssetAtPath<GameObject>(M + names[i] + ".fbx"); if (k.things[i] == null) Debug.LogError("[House] missing " + names[i]); }
            k.toon = k.things[0].GetComponentInChildren<Renderer>().sharedMaterial; EditorUtility.SetDirty(k); AssetDatabase.SaveAssets();
            foreach (var n in new[] { "roll", "hat", "lamp", "home" })
            {
                var t = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/CatsUi/i_" + n + ".png"); if (t == null || t.textureType == TextureImporterType.Sprite && !t.mipmapEnabled) continue;
                t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = true; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp; t.SaveAndReimport();
            }
            const string BigAt = "Assets/Resources/Big/BigKit.asset", R = "Assets/Art/Models/RetroFlatA/"; if (!AssetDatabase.IsValidFolder("Assets/Resources/Big")) AssetDatabase.CreateFolder("Assets/Resources", "Big");
            var b = AssetDatabase.LoadAssetAtPath<BigKit>(BigAt); if (b == null) { b = ScriptableObject.CreateInstance<BigKit>(); AssetDatabase.CreateAsset(b, BigAt); } GameObject G(string p) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(R + p + ".fbx"); if (g == null) Debug.LogError("[Big] missing " + p); return g; }
            b.phone = G("Hall/SM_Hall_Phone"); b.fan = G("Mischief/SM_Mischief_Fan"); b.caster = G("Mischief/SM_Mischief_Caster"); b.stack = G("Shared/SM_Shared_Newspaper_Stack"); b.sheet = G("Shared/SM_Shared_Newspaper_Sheet"); b.ladder = G("Shared/SM_Shared_Stepladder_L"); EditorUtility.SetDirty(b); AssetDatabase.SaveAssets();
            Debug.Log("[House] kit ready");
        }
    }
}
