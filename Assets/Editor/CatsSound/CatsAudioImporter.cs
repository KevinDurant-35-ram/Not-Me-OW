using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Import rules of the cats-mode audio. Levels are mastered by the Python tools: never normalise.</summary>
    public class CatsAudioImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            bool music = assetPath.Contains("/Resources/Music/"), sfx = assetPath.Contains("/Resources/SfxCats/");
            if (!music && !sfx) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = false;
            ai.loadInBackground = false;
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.8f : 0.85f;
            // stems must start together and cues must be instant, so nothing streams from disk
            s.loadType = sfx || assetPath.Contains("/st_") ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
        }
    }
}
