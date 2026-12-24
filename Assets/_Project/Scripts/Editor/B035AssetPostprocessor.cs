using UnityEditor;
using UnityEngine;

namespace RetailBaron.EditorTools
{
    /// <summary>
    /// RB-B03.5 merger import postprocessor: ensures all 148 Wave 1 + B03.5 product icons in
    /// Resources/B035Icons/ import as crisp 256px Sprites and all 11 B03.5 audio clips in
    /// Resources/B035Audio/ import as Vorbis (Streaming for loops, DecompressOnLoad for one-shots).
    /// </summary>
    public class B035AssetPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/B035Icons/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 256;
            ti.textureCompression = TextureImporterCompression.Compressed;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/B035Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            bool isLoop = assetPath.Contains("_Loop");
            var s = ai.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.55f;
            s.loadType = isLoop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            ai.defaultSampleSettings = s;
        }
    }
}
