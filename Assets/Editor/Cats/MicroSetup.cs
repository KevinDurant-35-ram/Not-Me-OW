using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Collects the models of stage 8 into Resources/Micro/MicroKit.asset and writes the new numbers into the open CatsConfig. Safe to run again.</summary>
    public static class MicroSetup
    {
        [MenuItem("Tools/60s of Fun/Cats/Micro - Collect Kit", priority = 108)]
        public static void Go()
        {
            const string At = "Assets/Resources/Micro/MicroKit.asset", R = "Assets/Art/Models/RetroFlatA/"; if (!AssetDatabase.IsValidFolder("Assets/Resources/Micro")) AssetDatabase.CreateFolder("Assets/Resources", "Micro");
            var k = AssetDatabase.LoadAssetAtPath<MicroKit>(At); if (k == null) { k = ScriptableObject.CreateInstance<MicroKit>(); AssetDatabase.CreateAsset(k, At); }
            GameObject G(string p) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(R + p + ".fbx"); if (g == null) Debug.LogError("[Micro] missing " + p); return g; }
            k.carton = G("Mischief/SM_Micro_Carton"); k.camera = G("Mischief/SM_Micro_Camera"); k.crate = G("Mischief/SM_Micro_Crate"); k.mug = G("Shared/SM_Shared_Mug"); k.radio = G("Shared/SM_Shared_Radio"); k.toon = k.radio.GetComponentInChildren<Renderer>().sharedMaterial; EditorUtility.SetDirty(k);
            var c = AssetDatabase.LoadAssetAtPath<CatsConfig>("Assets/Data/Cats/CatsConfig.asset"); var d = ScriptableObject.CreateInstance<CatsConfig>(); var so = new SerializedObject(c); var from = new SerializedObject(d);
            foreach (var n in new[] { "micro", "microFrom", "microThreads", "microChain", "microForget", "microHeal", "microRage", "microAdmire", "riderSeconds", "riderHeight", "photoEvery", "microFar", "microWork", "teaAt", "radioAt", "cartonAt", "wrapAt", "ropeAt" }) so.CopyFromSerializedProperty(from.FindProperty(n));
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(c); Object.DestroyImmediate(d); AssetDatabase.SaveAssets(); CharacterImporter.RefreshClips(); Debug.Log("[Micro] kit ready");
        }
    }
}
