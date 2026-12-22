using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Enforces the project-level settings the game depends on: tags, physics
    /// layers, sorting layers, player settings (landscape, product name, bundle
    /// id) and the build scene list. Every method is idempotent, so it is safe
    /// to run repeatedly from the setup menu or in batch mode.
    /// </summary>
    public static class ProjectConfigurator
    {
        public const string CompanyName = "EndlessRunner";
        public const string ProductName = "Endless Runner 2D";
        public const string ApplicationId = "com.portfolio.endlessrunner2d";

        private const string TagManagerPath = "ProjectSettings/TagManager.asset";

        // Note: "Player" is one of Unity's built-in tags (Untagged, Respawn, Finish,
        // EditorOnly, MainCamera, Player, GameController) and is always available.
        // It must NOT be added to the custom tags list or Unity logs a duplicate-tag
        // warning on startup.
        private static readonly string[] RequiredTags =
        {
            GameTags.Obstacle,
            GameTags.Coin,
            GameTags.Ground
        };

        private static readonly (int index, string name)[] RequiredLayers =
        {
            (6, GameLayers.Player),
            (7, GameLayers.Ground),
            (8, GameLayers.Obstacle),
            (9, GameLayers.Coin),
            (10, GameLayers.Background)
        };

        private static readonly (string name, int uniqueId)[] RequiredSortingLayers =
        {
            ("Default", 0),
            (SortingLayers.Background, 1001),
            (SortingLayers.Ground, 1002),
            (SortingLayers.World, 1003),
            (SortingLayers.Player, 1004),
            (SortingLayers.Foreground, 1005)
        };

        /// <summary>Applies every project setting. Call after the scene exists.</summary>
        public static void ConfigureAll()
        {
            ConfigureTagManager();
            ConfigurePlayerSettings();
            ConfigureBuildSettings();
        }

        // ------------------------------------------------------------ Tags/Layers

        /// <summary>Adds the game's tags, layers 6-10 and the sorting layer order.</summary>
        public static void ConfigureTagManager()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError($"[EndlessRunner] Could not load {TagManagerPath}.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);

            ConfigureTags(tagManager);
            ConfigureLayers(tagManager);
            ConfigureSortingLayers(tagManager);

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureTags(SerializedObject tagManager)
        {
            SerializedProperty tags = tagManager.FindProperty("tags");
            if (tags == null || !tags.isArray)
            {
                Debug.LogError("[EndlessRunner] 'tags' array not found in TagManager.asset.");
                return;
            }

            // Drop a custom "Player" entry if an older setup added one (built-in tag).
            for (int t = tags.arraySize - 1; t >= 0; t--)
            {
                if (tags.GetArrayElementAtIndex(t).stringValue == GameTags.Player)
                {
                    tags.DeleteArrayElementAtIndex(t);
                }
            }

            for (int i = 0; i < RequiredTags.Length; i++)
            {
                string tag = RequiredTags[i];
                bool exists = false;
                for (int t = 0; t < tags.arraySize; t++)
                {
                    if (tags.GetArrayElementAtIndex(t).stringValue == tag)
                    {
                        exists = true;
                        break;
                    }
                }

                if (exists) continue;

                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        private static void ConfigureLayers(SerializedObject tagManager)
        {
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null || !layers.isArray)
            {
                Debug.LogError("[EndlessRunner] 'layers' array not found in TagManager.asset.");
                return;
            }

            for (int r = 0; r < RequiredLayers.Length; r++)
            {
                int index = RequiredLayers[r].index;
                string layerName = RequiredLayers[r].name;

                if (index >= layers.arraySize)
                {
                    Debug.LogError($"[EndlessRunner] Layer index {index} is outside the TagManager layers array.");
                    continue;
                }

                if (layers.GetArrayElementAtIndex(index).stringValue == layerName) continue;

                // If the name is currently sitting in a different (wrong) slot, clear
                // that slot first so the layer name stays unique.
                for (int i = 0; i < layers.arraySize; i++)
                {
                    if (i != index && layers.GetArrayElementAtIndex(i).stringValue == layerName)
                    {
                        layers.GetArrayElementAtIndex(i).stringValue = string.Empty;
                    }
                }

                layers.GetArrayElementAtIndex(index).stringValue = layerName;
            }
        }

        private static void ConfigureSortingLayers(SerializedObject tagManager)
        {
            SerializedProperty sortingLayers = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayers == null || !sortingLayers.isArray)
            {
                Debug.LogError("[EndlessRunner] 'm_SortingLayers' array not found in TagManager.asset.");
                return;
            }

            var existing = new Dictionary<string, (int uniqueId, bool locked)>();
            var extras = new List<(string name, int uniqueId, bool locked)>();

            for (int i = 0; i < sortingLayers.arraySize; i++)
            {
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
                string name = entry.FindPropertyRelative("name").stringValue;
                if (string.IsNullOrEmpty(name)) continue;

                int uniqueId = entry.FindPropertyRelative("uniqueID").intValue;
                bool locked = entry.FindPropertyRelative("locked").boolValue;
                existing[name] = (uniqueId, locked);
            }

            // Keep any user-added sorting layers after the required ones.
            var requiredNames = new HashSet<string>();
            for (int i = 0; i < RequiredSortingLayers.Length; i++) requiredNames.Add(RequiredSortingLayers[i].name);
            foreach (KeyValuePair<string, (int uniqueId, bool locked)> pair in existing)
            {
                if (!requiredNames.Contains(pair.Key)) extras.Add((pair.Key, pair.Value.uniqueId, pair.Value.locked));
            }

            var usedIds = new HashSet<int>();
            var finalLayers = new List<(string name, int uniqueId, bool locked)>();

            for (int i = 0; i < RequiredSortingLayers.Length; i++)
            {
                string name = RequiredSortingLayers[i].name;
                int uniqueId = RequiredSortingLayers[i].uniqueId;
                bool locked = false;

                // Preserve an existing ID for non-default layers when it does not clash;
                // the Default layer must always keep ID 0.
                if (name != "Default" && existing.TryGetValue(name, out (int uniqueId, bool locked) current) &&
                    current.uniqueId != 0 && usedIds.Add(current.uniqueId))
                {
                    uniqueId = current.uniqueId;
                    locked = current.locked;
                }
                else
                {
                    usedIds.Add(uniqueId);
                }

                finalLayers.Add((name, uniqueId, locked));
            }

            int nextId = 1006;
            for (int i = 0; i < extras.Count; i++)
            {
                int uniqueId = extras[i].uniqueId;
                if (uniqueId == 0 || !usedIds.Add(uniqueId))
                {
                    while (usedIds.Contains(nextId)) nextId++;
                    uniqueId = nextId;
                    usedIds.Add(uniqueId);
                }
                finalLayers.Add((extras[i].name, uniqueId, extras[i].locked));
            }

            sortingLayers.arraySize = finalLayers.Count;
            for (int i = 0; i < finalLayers.Count; i++)
            {
                SerializedProperty entry = sortingLayers.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("name").stringValue = finalLayers[i].name;
                entry.FindPropertyRelative("uniqueID").intValue = finalLayers[i].uniqueId;
                entry.FindPropertyRelative("locked").boolValue = finalLayers[i].locked;
            }
        }

        // ---------------------------------------------------------- Player settings

        /// <summary>Sets product identity, landscape orientation and target identifiers.</summary>
        public static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;

            // Landscape only for phones; desktop windows just use the 1920x1080 default.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Application identifiers (used for Windows registry, Android package name, etc.).
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, ApplicationId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ApplicationId);

            AssetDatabase.SaveAssets();
        }

        // ----------------------------------------------------------- Build settings

        /// <summary>Makes MainScene the one and only scene in the build list.</summary>
        public static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SetupPaths.ScenePath, true)
            };
        }
    }
}
