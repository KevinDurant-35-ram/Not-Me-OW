using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Collects the models of stage 1 into Resources/Mischief/MischiefKit.asset. Safe to run again.</summary>
    public static class MischiefSetup
    {
        [MenuItem("Tools/60s of Fun/Cats/Mischief - Collect Kit", priority = 105)]
        public static void Go()
        {
            const string At = "Assets/Resources/Mischief/MischiefKit.asset", M = "Assets/Art/Models/RetroFlatA/Mischief/SM_Mischief_"; if (!AssetDatabase.IsValidFolder("Assets/Resources/Mischief")) AssetDatabase.CreateFolder("Assets/Resources", "Mischief");
            var k = AssetDatabase.LoadAssetAtPath<MischiefKit>(At); if (k == null) { k = ScriptableObject.CreateInstance<MischiefKit>(); AssetDatabase.CreateAsset(k, At); }
            GameObject G(string p) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (g == null) Debug.LogError("[Mischief] missing " + p); return g; }
            k.doorbell = G(M + "Doorbell.fbx"); k.can = G(M + "PinkCan.fbx"); k.lid = G(M + "PinkCanLid.fbx"); k.roller = G(M + "RollerPink.fbx"); k.hat = G(M + "HatCrumpled.fbx"); k.rag = G(M + "Rag.fbx"); k.tray = G("Assets/Art/Models/RetroFlatA/Shared/SM_Shared_PaintTray.fbx");
            k.toon = k.can != null ? k.can.GetComponentInChildren<Renderer>().sharedMaterial : null; EditorUtility.SetDirty(k); AssetDatabase.SaveAssets(); Debug.Log("[Mischief] kit ready, material " + (k.toon != null ? k.toon.shader.name : "none"));
        }
    }
}
