using UnityEditor;
using UnityEngine;

namespace SixtyFun.Cats.EditorTools
{
    /// <summary>Ставит настройки импорта только картинкам Resources/Fx/T_Fx_*. Остальные файлы проекта не трогает.</summary>
    public class FxImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            int i = assetPath.IndexOf("/Resources/Fx/T_Fx_", System.StringComparison.Ordinal); if (i < 0) return;
            var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.sRGBTexture = !assetPath.EndsWith("T_Fx_Scraps.png"); t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = true;
            t.mipmapEnabled = true; t.streamingMipmaps = false; t.isReadable = false; t.npotScale = TextureImporterNPOTScale.None; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 1; t.maxTextureSize = 2048;
            t.wrapModeU = assetPath.EndsWith("T_Fx_TearEdge.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.wrapModeV = TextureWrapMode.Clamp;
            var p = t.GetPlatformTextureSettings("Standalone"); p.overridden = true; p.maxTextureSize = 2048; p.format = TextureImporterFormat.BC7; p.textureCompression = TextureImporterCompression.CompressedHQ; t.SetPlatformTextureSettings(p);
        }
    }
}
