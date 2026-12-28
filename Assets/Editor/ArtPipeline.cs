using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>v8 art pass: one-click setup of the shared art assets (palette material) and re-import of the model pack.</summary>
    public static class ArtPipeline
    {
        [MenuItem("Tools/60s of Fun/Art/Setup Shared Materials + Reimport Models", priority = 41)]
        public static void SetupAndReimport()
        {
            AssetDatabase.ImportAsset(AssetImportValidator.PaletteTexturePath, ImportAssetOptions.ForceUpdate);
            AssetImportValidator.EnsurePaletteMaterial();
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Models" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArtPipeline] palette material ready, models reimported");
        }
    }
}
