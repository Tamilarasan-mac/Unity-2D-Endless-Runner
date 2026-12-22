using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Creates and packs the two Sprite Atlases used to keep draw calls low on
    /// mobile GPUs:
    ///  - GameplayAtlas: background pieces, ground tile, obstacles, coins and the
    ///    Ninja Frog sheets (everything rendered by the world camera).
    ///  - UIAtlas: panels, buttons and icons (everything rendered by the HUD canvas).
    ///
    /// Both atlases have "Include in Build" enabled, so Unity packs them during a
    /// build and late-binds sprite references automatically at runtime.
    /// </summary>
    public static class SpriteAtlasBuilder
    {
        public static void BuildAll()
        {
            AssetDatabase.Refresh();

            string frog = SetupPaths.NinjaFrogFolder;
            BuildAtlas(SetupPaths.GameplayAtlasPath, new[]
            {
                // Generated pixel art.
                SetupPaths.BackgroundFolder,
                SetupPaths.GroundFolder,
                SetupPaths.ObstaclesFolder,
                SetupPaths.CoinsFolder,

                // Source-pack sheets actually used by the game.
                frog + "/Idle (32x32).png",
                frog + "/Run (32x32).png",
                frog + "/Jump (32x32).png",
                frog + "/Fall (32x32).png",
                frog + "/Double Jump (32x32).png",
                frog + "/Hit (32x32).png",
                SetupPaths.SpikesSprite,
                SetupPaths.RockHeadSprite,
                SetupPaths.CrateSprite,
                SetupPaths.ShadowSprite
            });

            BuildAtlas(SetupPaths.UIAtlasPath, new[]
            {
                SetupPaths.UISpritesFolder
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void DeleteAll()
        {
            DeleteAssetIfExists(SetupPaths.GameplayAtlasPath);
            DeleteAssetIfExists(SetupPaths.UIAtlasPath);
        }

        private static void BuildAtlas(string atlasPath, string[] sources)
        {
            DeleteAssetIfExists(atlasPath);
            Directory.CreateDirectory(SetupPaths.Absolute(Path.GetDirectoryName(atlasPath)));

            SpriteAtlas atlas = new SpriteAtlas();
            AssetDatabase.CreateAsset(atlas, atlasPath);

            // Pixel-perfect packing settings: no rotation or trimming (keeps frames
            // aligned), a few pixels of padding so neighbours never bleed.
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = 4,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = false
            });

            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                filterMode = FilterMode.Point,
                anisoLevel = 1
            });

            atlas.SetIncludeInBuild(true);

            var packables = new List<Object>(sources.Length);
            for (int i = 0; i < sources.Length; i++)
            {
                Object packable = AssetDatabase.LoadAssetAtPath<Object>(sources[i]);
                if (packable == null)
                {
                    Debug.LogError($"[EndlessRunner] SpriteAtlas source missing: {sources[i]}");
                    continue;
                }
                packables.Add(packable);
            }

            if (packables.Count > 0)
            {
                atlas.Add(packables.ToArray());
            }

            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();

            // Pack now so the atlas works in Play Mode and the build uses the cached result.
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);
            Debug.Log($"[EndlessRunner] SpriteAtlas '{atlasPath}' packed: {atlas.spriteCount} sprites from {packables.Count} packables.");
        }

        private static void DeleteAssetIfExists(string assetPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }
    }
}
