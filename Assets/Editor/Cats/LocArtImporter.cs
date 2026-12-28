using UnityEditor;

namespace SixtyFun.EditorTools
{
    /// <summary>An English sheet is imported exactly like its Russian original: Resources/LookEn/X follows Textures/Look/X, CatsUi/X_en follows CatsUi/X.</summary>
    public class LocArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string from = null, file = System.IO.Path.GetFileName(assetPath);
            if (assetPath.StartsWith("Assets/Resources/LookEn/")) from = (System.IO.File.Exists("Assets/Art/Textures/Look/" + file) ? "Assets/Art/Textures/Look/" : "Assets/Art/Characters/") + file; else if (assetPath.StartsWith("Assets/Resources/CatsUi/") && file.EndsWith("_en.png")) from = assetPath.Replace("_en.png", ".png");
            if (from == null || !(AssetImporter.GetAtPath(from) is TextureImporter ru)) return;
            var me = (TextureImporter)assetImporter; var s = new TextureImporterSettings(); ru.ReadTextureSettings(s); me.SetTextureSettings(s);
            me.SetPlatformTextureSettings(ru.GetDefaultPlatformTextureSettings()); me.SetPlatformTextureSettings(ru.GetPlatformTextureSettings("Standalone")); me.maxTextureSize = ru.maxTextureSize; me.textureCompression = ru.textureCompression;
        }
    }
}
