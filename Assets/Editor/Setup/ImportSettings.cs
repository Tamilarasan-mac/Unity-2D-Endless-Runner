using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Applies the correct import settings for generated pixel art, source-pack
    /// sprites and generated audio. Pixel art uses Point filtering, no compression
    /// and no mipmaps so sprites stay crisp and mobile-friendly.
    /// </summary>
    public static class SpriteImportSettings
    {
        /// <summary>Imports a PNG as a Single sprite with the given pivot and optional 9-slice border.</summary>
        public static void ConfigureSprite(string assetPath, float pixelsPerUnit, Vector2 pivot, Vector4 border = default)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[EndlessRunner] Could not load TextureImporter for {assetPath}.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = pixelsPerUnit;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            settings.spriteExtrude = 1;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        /// <summary>Imports a PNG as a plain texture (used for the particle dot material).</summary>
        public static void ConfigureTexture(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        /// <summary>Adjusts an existing sprite sheet (source asset pack) without changing its slicing.</summary>
        public static void ConfigureSourceSheet(string assetPath, float pixelsPerUnit)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[EndlessRunner] Source sprite not found: {assetPath}");
                return;
            }

            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = pixelsPerUnit;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        /// <summary>
        /// Applies pixel-perfect settings to the subset of "Pixel Adventure 1" sprites
        /// that the game actually uses. Character frames are 32 PPU (1 unit tall),
        /// traps/props are 16 PPU (1 unit per 16 px).
        /// </summary>
        public static void ConfigureSourceSprites()
        {
            string frog = SetupPaths.NinjaFrogFolder;
            ConfigureSourceSheet(frog + "/Idle (32x32).png", 32f);
            ConfigureSourceSheet(frog + "/Run (32x32).png", 32f);
            ConfigureSourceSheet(frog + "/Jump (32x32).png", 32f);
            ConfigureSourceSheet(frog + "/Fall (32x32).png", 32f);
            ConfigureSourceSheet(frog + "/Double Jump (32x32).png", 32f);
            ConfigureSourceSheet(frog + "/Hit (32x32).png", 32f);

            ConfigureSourceSheet(SetupPaths.SpikesSprite, 16f);
            ConfigureSourceSheet(SetupPaths.RockHeadSprite, 16f);
            ConfigureSourceSheet(SetupPaths.CrateSprite, 16f);
            ConfigureSourceSheet(SetupPaths.ShadowSprite, 16f);
        }
    }

    /// <summary>Import settings for generated music and sound effects.</summary>
    public static class AudioImportSettings
    {
        public static void Configure(string assetPath, bool isMusic)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null)
            {
                Debug.LogError($"[EndlessRunner] Could not load AudioImporter for {assetPath}.");
                return;
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = isMusic ? 0.65f : 1f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !isMusic;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.loadInBackground = isMusic;
            importer.SaveAndReimport();
        }
    }
}
