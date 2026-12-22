using System;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// One-click setup for the whole project. The menu entries rebuild art, audio,
    /// materials, animations, prefabs and MainScene; the *Batch methods are meant
    /// for command-line use:
    ///
    ///   Unity -batchmode -quit -projectPath &lt;project&gt; \
    ///         -executeMethod EndlessRunner.EditorTools.ProjectSetup.BuildAllBatch
    /// </summary>
    public static class ProjectSetup
    {
        private const string MenuRoot = "Tools/Endless Runner/";

        // --------------------------------------------------------------- Menu

        [MenuItem(MenuRoot + "Rebuild Everything", priority = 0)]
        public static void RebuildEverythingMenu()
        {
            bool success = BuildAll();
            EditorUtility.DisplayDialog(
                "Endless Runner Setup",
                success
                    ? "The project was rebuilt successfully.\n\nOpen Assets/Scenes/MainScene.unity and press Play."
                    : "Setup finished with problems. Check the Console for [EndlessRunner] messages.",
                "OK");
        }

        [MenuItem(MenuRoot + "Regenerate Art Only", priority = 20)]
        public static void RegenerateArtMenu()
        {
            RunStep("Generating pixel art", ArtGenerator.GenerateAll);
            RunStep("Configuring source sprite imports", SpriteImportSettings.ConfigureSourceSprites);
            RunStep("Packing sprite atlases", SpriteAtlasBuilder.BuildAll);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Endless Runner Setup", "Pixel art regenerated, re-imported and packed into the sprite atlases.", "OK");
        }

        [MenuItem(MenuRoot + "Rebuild Sprite Atlases Only", priority = 23)]
        public static void RebuildAtlasesMenu()
        {
            RunStep("Packing sprite atlases", SpriteAtlasBuilder.BuildAll);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Endless Runner Setup", "Sprite atlases recreated and packed.", "OK");
        }

        [MenuItem(MenuRoot + "Regenerate Audio Only", priority = 21)]
        public static void RegenerateAudioMenu()
        {
            RunStep("Generating audio", AudioGenerator.GenerateAll);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Endless Runner Setup", "Music and sound effects regenerated.", "OK");
        }

        [MenuItem(MenuRoot + "Rebuild Scene Only", priority = 22)]
        public static void RebuildSceneMenu()
        {
            RunStep("Building MainScene", SceneBuilder.BuildScene);
            RunStep("Configuring build settings", ProjectConfigurator.ConfigureBuildSettings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool success = ProjectValidator.Validate();
            EditorUtility.DisplayDialog(
                "Endless Runner Setup",
                success ? "MainScene rebuilt and validated." : "MainScene rebuilt, but validation found problems. Check the Console.",
                "OK");
        }

        [MenuItem(MenuRoot + "Validate Project", priority = 40)]
        public static void ValidateMenu()
        {
            bool success = ProjectValidator.Validate();
            EditorUtility.DisplayDialog(
                "Endless Runner Validation",
                success ? "Validation PASSED. Everything is wired correctly." : "Validation FAILED. See the Console for the full list.",
                "OK");
        }

        // ------------------------------------------------------------ Batch API

        /// <summary>Batch-mode entry point: builds everything, then exits with code 0 or 1.</summary>
        public static void BuildAllBatch()
        {
            int exitCode = 1;
            try
            {
                exitCode = BuildAll() ? 0 : 1;
            }
            catch (Exception exception)
            {
                Debug.LogError("[EndlessRunner] Batch setup crashed: " + exception);
                exitCode = 1;
            }
            finally
            {
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(exitCode);
            }
        }

        /// <summary>Batch-mode entry point: validates the existing project and exits with 0 or 1.</summary>
        public static void ValidateBatch()
        {
            int exitCode = 1;
            try
            {
                exitCode = ProjectValidator.Validate() ? 0 : 1;
            }
            catch (Exception exception)
            {
                Debug.LogError("[EndlessRunner] Validation crashed: " + exception);
                exitCode = 1;
            }
            finally
            {
                EditorApplication.Exit(exitCode);
            }
        }

        // ------------------------------------------------------------- Pipeline

        /// <summary>
        /// Runs the full setup pipeline in dependency order. Returns the validator result.
        /// Every step logs its own errors; unexpected exceptions are caught and reported.
        /// </summary>
        public static bool BuildAll()
        {
            try
            {
                // 1. Tags, layers and sorting layers must exist before prefabs/scene are built.
                RunStep("Configuring tags, layers and sorting layers", ProjectConfigurator.ConfigureTagManager);
                RunStep("Configuring player settings", ProjectConfigurator.ConfigurePlayerSettings);

                // 2. Art, source sprite imports and audio (file + import settings).
                RunStep("Generating pixel art", ArtGenerator.GenerateAll);
                RunStep("Configuring source sprite imports", SpriteImportSettings.ConfigureSourceSprites);
                RunStep("Generating audio", AudioGenerator.GenerateAll);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                // 3. Materials, animations and prefabs that reference the art.
                RunStep("Creating materials", MaterialBuilder.CreateAll);
                RunStep("Building animation clips and controllers", AnimationBuilder.BuildAll);
                RunStep("Building prefabs", PrefabBuilder.BuildAll);
                RunStep("Packing sprite atlases", SpriteAtlasBuilder.BuildAll);
                AssetDatabase.SaveAssets();

                // 4. The scene that ties everything together, then build settings.
                RunStep("Building MainScene", SceneBuilder.BuildScene);
                RunStep("Configuring build settings", ProjectConfigurator.ConfigureBuildSettings);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception exception)
            {
                Debug.LogError("[EndlessRunner] Setup pipeline failed: " + exception);
                return false;
            }

            Debug.Log("[EndlessRunner] Build pipeline finished. Running validation...");
            return ProjectValidator.Validate();
        }

        private static void RunStep(string label, Action action)
        {
            Debug.Log($"[EndlessRunner] {label}...");
            action();
        }
    }
}
