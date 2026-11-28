using UnityEditor;

namespace CyberArena.Editor
{
    /// <summary>
    /// Enforces mobile-friendly ASTC texture compression and bounded texture resolution
    /// on Android imports to keep VRAM and APK size within mainstream phone budgets.
    /// </summary>
    public sealed class AndroidAssetOptimizationRules : AssetPostprocessor
    {
        private const int DefaultAndroidMaxTextureSize = 1024;

        private void OnPreprocessTexture()
        {
            if (!(assetImporter is TextureImporter importer))
            {
                return;
            }

            var androidSettings = importer.GetPlatformTextureSettings("Android");
            if (!androidSettings.overridden)
            {
                androidSettings.name = "Android";
                androidSettings.overridden = true;
                androidSettings.maxTextureSize = DefaultAndroidMaxTextureSize;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                androidSettings.compressionQuality = 50;
                importer.SetPlatformTextureSettings(androidSettings);
            }
        }
    }
}
