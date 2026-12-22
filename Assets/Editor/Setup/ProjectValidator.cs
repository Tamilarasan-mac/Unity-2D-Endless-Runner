using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Read-only health check for the generated project. It inspects the TagManager,
    /// imported/generated assets, the prefabs and every serialized reference in
    /// MainScene, then reports one PASSED or FAILED summary line (with a list of
    /// every problem). Run it from Tools > Endless Runner > Validate Project or
    /// from the command line with -executeMethod EndlessRunner.EditorTools.ProjectSetup.ValidateBatch.
    /// </summary>
    public static class ProjectValidator
    {
        private static readonly List<string> Failures = new List<string>(64);
        private static readonly HashSet<string> PublicTags = new HashSet<string>();
        private static bool _layersOk;
        private static int _layerPlayer = -1;
        private static int _layerGround = -1;
        private static int _layerObstacle = -1;
        private static int _layerCoin = -1;
        private static int _layerBackground = -1;

        /// <summary>Runs every check. Returns true only when nothing failed.</summary>
        public static bool Validate()
        {
            Failures.Clear();
            PublicTags.Clear();
            _layersOk = false;

            ValidateTagManager();
            ValidateProjectSettings();
            ValidateBuildSettings();
            ValidateGeneratedAssets();
            ValidatePrefabs();

            Scene scene = default;
            bool openedByValidator = false;
            try
            {
                if (TryGetScene(out scene, out openedByValidator))
                {
                    ValidateScene(scene);
                }
            }
            finally
            {
                if (openedByValidator && scene.IsValid())
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            if (Failures.Count == 0)
            {
                Debug.Log("[EndlessRunner] Validation PASSED - scene, prefabs, animations, UI, audio and project settings are fully wired.");
                return true;
            }

            Debug.LogError($"[EndlessRunner] Validation FAILED with {Failures.Count} problem(s):\n - " + string.Join("\n - ", Failures));
            return false;
        }

        // ------------------------------------------------------------- Reporting

        private static void Check(bool condition, string message)
        {
            if (!condition) Fail(message);
        }

        private static void Fail(string message)
        {
            if (Failures.Count < 120) Failures.Add(message);
        }

        private static string Describe(UnityEngine.Object target)
        {
            return target == null ? "<null>" : $"{target.GetType().Name} '{target.name}'";
        }

        // -------------------------------------------------- Serialized field read

        private static SerializedProperty Prop(UnityEngine.Object target, string field)
        {
            if (target == null) return null;
            SerializedProperty property = new SerializedObject(target).FindProperty(field);
            if (property == null) Fail($"{Describe(target)} has no serialized field '{field}'.");
            return property;
        }

        private static UnityEngine.Object Ref(UnityEngine.Object target, string field, string purpose = null)
        {
            SerializedProperty property = Prop(target, field);
            UnityEngine.Object value = property != null && property.propertyType == SerializedPropertyType.ObjectReference
                ? property.objectReferenceValue
                : null;

            if (value == null)
            {
                string suffix = string.IsNullOrEmpty(purpose) ? string.Empty : $" ({purpose})";
                Fail($"{Describe(target)}.{field} is not assigned{suffix}.");
            }
            return value;
        }

        private static T RefAs<T>(UnityEngine.Object target, string field, string purpose = null) where T : UnityEngine.Object
        {
            UnityEngine.Object value = Ref(target, field, purpose);
            if (value == null) return null;

            T typed = value as T;
            if (typed == null)
            {
                Fail($"{Describe(target)}.{field} should be {typeof(T).Name} but is {value.GetType().Name}.");
            }
            return typed;
        }

        private static void RequireRef(UnityEngine.Object target, string field, string purpose = null)
        {
            Ref(target, field, purpose);
        }

        private static float Float(UnityEngine.Object target, string field)
        {
            SerializedProperty property = Prop(target, field);
            if (property == null) return float.NaN;
            if (property.propertyType != SerializedPropertyType.Float)
            {
                Fail($"{Describe(target)}.{field} is not a float.");
                return float.NaN;
            }
            return property.floatValue;
        }

        private static int Int(UnityEngine.Object target, string field)
        {
            SerializedProperty property = Prop(target, field);
            if (property == null) return int.MinValue;
            if (property.propertyType != SerializedPropertyType.Integer)
            {
                Fail($"{Describe(target)}.{field} is not an integer.");
                return int.MinValue;
            }
            return property.intValue;
        }

        private static bool Bool(UnityEngine.Object target, string field)
        {
            SerializedProperty property = Prop(target, field);
            if (property == null) return false;
            if (property.propertyType != SerializedPropertyType.Boolean)
            {
                Fail($"{Describe(target)}.{field} is not a boolean.");
                return false;
            }
            return property.boolValue;
        }

        private static UnityEngine.Object[] RefArray(UnityEngine.Object target, string field, int expectedLength = -1)
        {
            SerializedProperty property = Prop(target, field);
            if (property == null || !property.isArray)
            {
                Fail($"{Describe(target)}.{field} is not an array.");
                return new UnityEngine.Object[0];
            }

            if (expectedLength >= 0 && property.arraySize != expectedLength)
            {
                Fail($"{Describe(target)}.{field} should have {expectedLength} entries but has {property.arraySize}.");
            }

            var values = new UnityEngine.Object[property.arraySize];
            for (int i = 0; i < property.arraySize; i++)
            {
                values[i] = property.GetArrayElementAtIndex(i).objectReferenceValue;
                if (values[i] == null)
                {
                    Fail($"{Describe(target)}.{field}[{i}] is not assigned.");
                }
            }
            return values;
        }

        private static bool SafeTagEquals(GameObject go, string tag)
        {
            if (go == null) return false;
            try
            {
                return go.tag == tag;
            }
            catch
            {
                return false;
            }
        }

        // --------------------------------------------------------- Tag / layers

        private static void ValidateTagManager()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Fail("ProjectSettings/TagManager.asset could not be loaded.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);

            SerializedProperty tags = tagManager.FindProperty("tags");
            if (tags != null && tags.isArray)
            {
                for (int i = 0; i < tags.arraySize; i++)
                {
                    PublicTags.Add(tags.GetArrayElementAtIndex(i).stringValue);
                }
            }

            // "Player" is a Unity built-in tag and does not need to appear in the custom list.
            string[] requiredTags = { GameTags.Obstacle, GameTags.Coin, GameTags.Ground };
            for (int i = 0; i < requiredTags.Length; i++)
            {
                Check(PublicTags.Contains(requiredTags[i]), $"Tag '{requiredTags[i]}' is missing from Project Settings > Tags and Layers.");
            }
            Check(!PublicTags.Contains(GameTags.Player), "Custom tag 'Player' duplicates a built-in tag; remove it from the custom tags list.");

            _layerPlayer = LayerMask.NameToLayer(GameLayers.Player);
            _layerGround = LayerMask.NameToLayer(GameLayers.Ground);
            _layerObstacle = LayerMask.NameToLayer(GameLayers.Obstacle);
            _layerCoin = LayerMask.NameToLayer(GameLayers.Coin);
            _layerBackground = LayerMask.NameToLayer(GameLayers.Background);

            Check(_layerPlayer == 6, $"Layer 6 must be '{GameLayers.Player}' (found '{LayerMask.LayerToName(6)}').");
            Check(_layerGround == 7, $"Layer 7 must be '{GameLayers.Ground}' (found '{LayerMask.LayerToName(7)}').");
            Check(_layerObstacle == 8, $"Layer 8 must be '{GameLayers.Obstacle}' (found '{LayerMask.LayerToName(8)}').");
            Check(_layerCoin == 9, $"Layer 9 must be '{GameLayers.Coin}' (found '{LayerMask.LayerToName(9)}').");
            Check(_layerBackground == 10, $"Layer 10 must be '{GameLayers.Background}' (found '{LayerMask.LayerToName(10)}').");
            _layersOk = _layerPlayer >= 0 && _layerGround >= 0 && _layerObstacle >= 0 && _layerCoin >= 0 && _layerBackground >= 0;

            SortingLayer[] layers = SortingLayer.layers;
            int defaultIndex = -1, backgroundIndex = -1, groundIndex = -1, worldIndex = -1, playerIndex = -1, foregroundIndex = -1;
            for (int i = 0; i < layers.Length; i++)
            {
                switch (layers[i].name)
                {
                    case "Default": defaultIndex = i; break;
                    case SortingLayers.Background: backgroundIndex = i; break;
                    case SortingLayers.Ground: groundIndex = i; break;
                    case SortingLayers.World: worldIndex = i; break;
                    case SortingLayers.Player: playerIndex = i; break;
                    case SortingLayers.Foreground: foregroundIndex = i; break;
                }
            }

            Check(defaultIndex == 0, "Sorting layer 'Default' must be first.");
            Check(backgroundIndex > 0, $"Sorting layer '{SortingLayers.Background}' is missing.");
            Check(groundIndex > backgroundIndex, $"Sorting layer '{SortingLayers.Ground}' is missing or not after Background.");
            Check(worldIndex > groundIndex, $"Sorting layer '{SortingLayers.World}' is missing or not after Ground.");
            Check(playerIndex > worldIndex, $"Sorting layer '{SortingLayers.Player}' is missing or not after World.");
            Check(foregroundIndex > playerIndex, $"Sorting layer '{SortingLayers.Foreground}' is missing or not after Player.");
        }

        // ------------------------------------------------------- Project settings

        private static void ValidateProjectSettings()
        {
            Check(PlayerSettings.productName == ProjectConfigurator.ProductName,
                $"PlayerSettings.productName should be '{ProjectConfigurator.ProductName}' (found '{PlayerSettings.productName}').");
            Check(PlayerSettings.defaultInterfaceOrientation == UIOrientation.LandscapeLeft,
                "Default orientation should be LandscapeLeft.");
            Check(!PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown,
                "Portrait orientation should be disabled for this landscape game.");
            Check(PlayerSettings.defaultScreenWidth == 1920 && PlayerSettings.defaultScreenHeight == 1080,
                "Default desktop resolution should be 1920x1080.");
        }

        private static void ValidateBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Check(scenes != null && scenes.Length >= 1, "Build Settings has no scenes - MainScene must be added.");
            if (scenes == null || scenes.Length == 0) return;

            Check(scenes[0].path == SetupPaths.ScenePath && scenes[0].enabled,
                $"First build scene should be '{SetupPaths.ScenePath}' and enabled (found '{scenes[0].path}', enabled={scenes[0].enabled}).");
        }

        // -------------------------------------------------------- Generated assets

        private static void ValidateGeneratedAssets()
        {
            // --- Sprites ---
            string[] spritePaths =
            {
                SetupPaths.SkyPath, SetupPaths.MountainsPath, SetupPaths.CloudsPath, SetupPaths.TreesPath,
                SetupPaths.GroundTilePath, SetupPaths.TreeStumpPath,
                SetupPaths.PanelPath, SetupPaths.ButtonPath,
                SetupPaths.CoinIconPath, SetupPaths.PauseIconPath, SetupPaths.PlayIconPath,
                SetupPaths.HomeIconPath, SetupPaths.RestartIconPath, SetupPaths.JumpIconPath
            };

            for (int i = 0; i < spritePaths.Length; i++) RequireSprite(spritePaths[i]);
            for (int i = 0; i < 8; i++) RequireSprite(SetupPaths.CoinFramePath(i));

            Texture2D particleTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(SetupPaths.ParticleDotPath);
            Check(particleTexture != null, $"Particle texture missing: {SetupPaths.ParticleDotPath}");

            // --- Audio ---
            string[] audioPaths =
            {
                SetupPaths.MenuMusicPath, SetupPaths.GameplayMusicPath,
                SetupPaths.JumpSfxPath, SetupPaths.DoubleJumpSfxPath, SetupPaths.LandSfxPath,
                SetupPaths.CoinSfxPath, SetupPaths.HitSfxPath, SetupPaths.GameOverSfxPath,
                SetupPaths.ButtonClickSfxPath
            };

            for (int i = 0; i < audioPaths.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPaths[i]);
                Check(clip != null, $"Audio clip missing: {audioPaths[i]}");
            }

            // --- Animation clips ---
            RequireClip(SetupPaths.PlayerIdleClipPath, true);
            RequireClip(SetupPaths.PlayerRunClipPath, true);
            RequireClip(SetupPaths.PlayerJumpClipPath, false);
            RequireClip(SetupPaths.PlayerFallClipPath, false);
            RequireClip(SetupPaths.PlayerDoubleJumpClipPath, false);
            RequireClip(SetupPaths.PlayerDieClipPath, false);
            RequireClip(SetupPaths.CoinSpinClipPath, true);

            // --- Animator controllers ---
            AnimatorController playerController = AssetDatabase.LoadAssetAtPath<AnimatorController>(SetupPaths.PlayerControllerPath);
            Check(playerController != null, $"Player animator controller missing: {SetupPaths.PlayerControllerPath}");
            if (playerController != null)
            {
                RequireParameter(playerController, "Speed", AnimatorControllerParameterType.Float);
                RequireParameter(playerController, "Grounded", AnimatorControllerParameterType.Bool);
                RequireParameter(playerController, "VerticalSpeed", AnimatorControllerParameterType.Float);
                RequireParameter(playerController, "Die", AnimatorControllerParameterType.Trigger);
                RequireParameter(playerController, "DoubleJump", AnimatorControllerParameterType.Trigger);

                AnimatorStateMachine machine = playerController.layers[0].stateMachine;
                Check(machine.defaultState != null && machine.defaultState.name == "Idle", "Player controller default state should be 'Idle'.");

                HashSet<string> stateNames = new HashSet<string>();
                for (int i = 0; i < machine.states.Length; i++)
                {
                    if (machine.states[i].state != null) stateNames.Add(machine.states[i].state.name);
                }

                string[] expectedStates = { "Idle", "Run", "Jump", "Fall", "DoubleJump", "Die" };
                for (int i = 0; i < expectedStates.Length; i++)
                {
                    Check(stateNames.Contains(expectedStates[i]), $"Player controller is missing state '{expectedStates[i]}'.");
                }
            }

            AnimatorController coinController = AssetDatabase.LoadAssetAtPath<AnimatorController>(SetupPaths.CoinControllerPath);
            Check(coinController != null, $"Coin animator controller missing: {SetupPaths.CoinControllerPath}");
            if (coinController != null)
            {
                AnimatorStateMachine machine = coinController.layers[0].stateMachine;
                Check(machine.defaultState != null && machine.defaultState.name == "Spin", "Coin controller default state should be 'Spin'.");
            }

            // --- Materials ---
            Material world = RequireMaterial(SetupPaths.WorldMaterialPath, false);
            RequireMaterial(SetupPaths.PlayerMaterialPath, false);
            RequireMaterial(SetupPaths.BackgroundMaterialPath, false);
            RequireMaterial(SetupPaths.ParticleMaterialPath, true);

            PhysicsMaterial2D frictionless = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(SetupPaths.ZeroFrictionMaterialPath);
            Check(frictionless != null, $"Physics material missing: {SetupPaths.ZeroFrictionMaterialPath}");

            // Keep the variable used so the compiler does not warn about an unused local.
            Check(world == null || world.shader.name == "Sprites/Default", $"{SetupPaths.WorldMaterialPath} should use the 'Sprites/Default' shader.");

            // --- Sprite atlases ---
            ValidateAtlas(SetupPaths.GameplayAtlasPath);
            ValidateAtlas(SetupPaths.UIAtlasPath);
        }

        private static void ValidateAtlas(string path)
        {
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                Fail($"Sprite atlas missing: {path}");
                return;
            }

            Check(atlas.IsIncludeInBuild(), $"Sprite atlas {path} should have 'Include in Build' enabled.");
            UnityEngine.Object[] packables = atlas.GetPackables();
            Check(packables != null && packables.Length > 0, $"Sprite atlas {path} has no packables assigned.");
            Check(atlas.spriteCount > 0, $"Sprite atlas {path} has no packed sprites (packing failed?).");
        }

        private static void RequireSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Check(sprite != null, $"Sprite missing or not imported as a Sprite: {path}");
        }

        private static void RequireClip(string path, bool expectLoop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                Fail($"Animation clip missing: {path}");
                return;
            }

            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            bool hasSpriteKeys = false;
            for (int i = 0; i < bindings.Length; i++)
            {
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[i]);
                if (keys == null || keys.Length == 0) continue;
                if (bindings[i].type == typeof(SpriteRenderer) && bindings[i].propertyName == "m_Sprite")
                {
                    hasSpriteKeys = keys[0].value is Sprite;
                }
            }

            Check(hasSpriteKeys, $"Animation clip {path} has no SpriteRenderer sprite keyframes.");
            Check(clip.length > 0f, $"Animation clip {path} has zero length.");

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            Check(settings.loopTime == expectLoop, $"Animation clip {path} loopTime should be {expectLoop}.");
        }

        private static void RequireParameter(AnimatorController controller, string parameterName, AnimatorControllerParameterType type)
        {
            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == parameterName)
                {
                    Check(parameters[i].type == type, $"Animator parameter '{parameterName}' should be {type} but is {parameters[i].type}.");
                    return;
                }
            }
            Fail($"Animator controller {controller.name} is missing parameter '{parameterName}'.");
        }

        private static Material RequireMaterial(string path, bool expectTexture)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Fail($"Material missing: {path}");
                return null;
            }

            Check(material.shader != null && material.shader.name == "Sprites/Default", $"Material {path} should use the unlit 'Sprites/Default' shader.");
            Check(material.enableInstancing, $"Material {path} should have GPU instancing enabled.");
            if (expectTexture)
            {
                Check(material.mainTexture != null, $"Material {path} should reference the particle dot texture.");
            }
            return material;
        }

        // ---------------------------------------------------------------- Prefabs

        private static void ValidatePrefabs()
        {
            Material worldMaterial = AssetDatabase.LoadAssetAtPath<Material>(SetupPaths.WorldMaterialPath);
            Material playerMaterial = AssetDatabase.LoadAssetAtPath<Material>(SetupPaths.PlayerMaterialPath);
            RuntimeAnimatorController playerController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SetupPaths.PlayerControllerPath);
            RuntimeAnimatorController coinController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SetupPaths.CoinControllerPath);

            // --- Player prefab ---
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetupPaths.PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Fail($"Prefab missing: {SetupPaths.PlayerPrefabPath}");
            }
            else
            {
                Check(SafeTagEquals(playerPrefab, GameTags.Player), "Player prefab must be tagged 'Player'.");
                Check(playerPrefab.layer == _layerPlayer, "Player prefab must be on the Player layer.");

                Rigidbody2D body = playerPrefab.GetComponent<Rigidbody2D>();
                Check(body != null && body.bodyType == RigidbodyType2D.Dynamic, "Player prefab needs a Dynamic Rigidbody2D.");
                if (body != null)
                {
                    Check(Mathf.Approximately(body.gravityScale, 4f), "Player Rigidbody2D gravityScale should be 4.");
                    Check(body.freezeRotation, "Player Rigidbody2D should freeze rotation.");
                }

                CapsuleCollider2D capsule = playerPrefab.GetComponent<CapsuleCollider2D>();
                Check(capsule != null && !capsule.isTrigger, "Player prefab needs a non-trigger CapsuleCollider2D.");
                if (capsule != null)
                {
                    Check(capsule.sharedMaterial != null && capsule.sharedMaterial.friction == 0f,
                        "Player capsule should use the frictionless physics material.");
                }

                Check(playerPrefab.GetComponent<AudioSource>() != null, "Player prefab needs an AudioSource.");
                PlayerAnimator playerAnimator = playerPrefab.GetComponent<PlayerAnimator>();
                PlayerController playerControllerComponent = playerPrefab.GetComponent<PlayerController>();
                Check(playerAnimator != null, "Player prefab is missing PlayerAnimator.");
                Check(playerControllerComponent != null, "Player prefab is missing PlayerController.");

                Transform visual = playerPrefab.transform.Find("Visual");
                Check(visual != null, "Player prefab is missing the 'Visual' child.");
                if (visual != null)
                {
                    SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
                    Check(renderer != null && renderer.sprite != null, "Player Visual needs a SpriteRenderer with a sprite.");
                    if (renderer != null)
                    {
                        Check(renderer.sharedMaterial == playerMaterial, "Player Visual should use PlayerSprite.mat.");
                        Check(renderer.sortingLayerName == SortingLayers.Player, "Player Visual should be on the Player sorting layer.");
                    }

                    Animator animator = visual.GetComponent<Animator>();
                    Check(animator != null && animator.runtimeAnimatorController == playerController,
                        "Player Visual needs an Animator using Player.controller.");
                    if (playerAnimator != null)
                    {
                        SerializedProperty animatorRef = new SerializedObject(playerAnimator).FindProperty("animator");
                        Check(animatorRef != null && animatorRef.objectReferenceValue == animator,
                            "PlayerAnimator.animator should reference the Visual child's Animator.");
                    }
                }

                Transform groundCheck = playerPrefab.transform.Find("GroundCheck");
                Check(groundCheck != null && Mathf.Abs(groundCheck.localPosition.y - 0.03f) < 0.02f,
                    "Player prefab needs a 'GroundCheck' child near the feet (local y ~0.03).");

                Transform dust = playerPrefab.transform.Find("DustParticles");
                ParticleSystem dustSystem = dust != null ? dust.GetComponent<ParticleSystem>() : null;
                Check(dustSystem != null, "Player prefab needs a 'DustParticles' child with a ParticleSystem.");
                if (dustSystem != null)
                {
                    ParticleSystemRenderer dustRenderer = dustSystem.GetComponent<ParticleSystemRenderer>();
                    Check(dustRenderer != null && dustRenderer.sharedMaterial != null, "DustParticles needs a material.");
                    Check(!dustSystem.main.playOnAwake && dustSystem.main.loop, "DustParticles should be a looping system that waits for gameplay code.");
                }

                if (playerControllerComponent != null)
                {
                    if (groundCheck != null)
                    {
                        SerializedProperty groundCheckRef = new SerializedObject(playerControllerComponent).FindProperty("groundCheck");
                        Check(groundCheckRef != null && groundCheckRef.objectReferenceValue == groundCheck,
                            "PlayerController.groundCheck should reference the GroundCheck child.");
                    }

                    SerializedProperty mask = new SerializedObject(playerControllerComponent).FindProperty("groundMask");
                    Check(mask != null && _layerGround >= 0 && (mask.intValue & (1 << _layerGround)) != 0,
                        "PlayerController.groundMask should include the Ground layer.");
                    Check(Bool(playerControllerComponent, "doubleJumpEnabled"), "PlayerController.doubleJumpEnabled should be true.");
                }
            }

            // --- Coin prefab ---
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetupPaths.CoinPrefabPath);
            if (coinPrefab == null)
            {
                Fail($"Prefab missing: {SetupPaths.CoinPrefabPath}");
            }
            else
            {
                Check(SafeTagEquals(coinPrefab, GameTags.Coin), "Coin prefab must be tagged 'Coin'.");
                Check(coinPrefab.layer == _layerCoin, "Coin prefab must be on the Coin layer.");
                Coin coin = coinPrefab.GetComponent<Coin>();
                Check(coin != null && coin.Value == 1, "Coin prefab needs a Coin component with value 1.");
                Check(coinPrefab.GetComponent<MovingWorldObject>() != null, "Coin prefab needs MovingWorldObject.");
                Rigidbody2D body = coinPrefab.GetComponent<Rigidbody2D>();
                Check(body != null && body.bodyType == RigidbodyType2D.Kinematic, "Coin prefab needs a Kinematic Rigidbody2D.");
                BoxCollider2D box = coinPrefab.GetComponent<BoxCollider2D>();
                Check(box != null && box.isTrigger, "Coin prefab needs a trigger BoxCollider2D.");

                Transform visual = coinPrefab.transform.Find("Visual");
                Check(visual != null, "Coin prefab is missing the 'Visual' child.");
                if (visual != null)
                {
                    SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
                    Check(renderer != null && renderer.sprite != null && renderer.sharedMaterial == worldMaterial,
                        "Coin Visual needs a SpriteRenderer using WorldSprite.mat.");
                    if (renderer != null) Check(renderer.sortingLayerName == SortingLayers.World, "Coin Visual should be on the World sorting layer.");
                    Animator animator = visual.GetComponent<Animator>();
                    Check(animator != null && animator.runtimeAnimatorController == coinController,
                        "Coin Visual needs an Animator using Coin.controller.");
                    if (coin != null)
                    {
                        SerializedProperty animatorRef = new SerializedObject(coin).FindProperty("animator");
                        Check(animatorRef != null && animatorRef.objectReferenceValue == animator,
                            "Coin.animator should reference the Visual child's Animator.");
                    }
                }
            }

            // --- Obstacle prefabs ---
            ValidateObstaclePrefab(SetupPaths.RockPrefabPath, ObstacleType.Rock, worldMaterial);
            ValidateObstaclePrefab(SetupPaths.SpikePrefabPath, ObstacleType.Spike, worldMaterial);
            ValidateObstaclePrefab(SetupPaths.CratePrefabPath, ObstacleType.Crate, worldMaterial);
            ValidateObstaclePrefab(SetupPaths.TreeStumpPrefabPath, ObstacleType.TreeStump, worldMaterial);
        }

        private static void ValidateObstaclePrefab(string path, ObstacleType expectedType, Material worldMaterial)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Fail($"Prefab missing: {path}");
                return;
            }

            Check(SafeTagEquals(prefab, GameTags.Obstacle), $"{prefab.name} prefab must be tagged 'Obstacle'.");
            Check(prefab.layer == _layerObstacle, $"{prefab.name} prefab must be on the Obstacle layer.");

            Obstacle obstacle = prefab.GetComponent<Obstacle>();
            Check(obstacle != null && obstacle.Type == expectedType, $"{prefab.name} prefab needs Obstacle.obstacleType = {expectedType}.");
            Check(prefab.GetComponent<MovingWorldObject>() != null, $"{prefab.name} prefab needs MovingWorldObject.");

            Rigidbody2D body = prefab.GetComponent<Rigidbody2D>();
            Check(body != null && body.bodyType == RigidbodyType2D.Kinematic, $"{prefab.name} prefab needs a Kinematic Rigidbody2D.");

            BoxCollider2D box = prefab.GetComponent<BoxCollider2D>();
            Check(box != null && box.isTrigger, $"{prefab.name} prefab needs a trigger BoxCollider2D.");

            Transform visual = prefab.transform.Find("Visual");
            SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            Check(renderer != null && renderer.sprite != null && renderer.sharedMaterial == worldMaterial,
                $"{prefab.name} Visual needs a SpriteRenderer using WorldSprite.mat.");
            if (renderer != null) Check(renderer.sortingLayerName == SortingLayers.World, $"{prefab.name} Visual should be on the World sorting layer.");
        }

        // ------------------------------------------------------------------ Scene

        private static bool TryGetScene(out Scene scene, out bool openedByValidator)
        {
            openedByValidator = false;
            scene = SceneManager.GetActiveScene();

            if (scene.path == SetupPaths.ScenePath) return true;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.path == SetupPaths.ScenePath)
                {
                    scene = loaded;
                    return true;
                }
            }

            if (!File.Exists(SetupPaths.Absolute(SetupPaths.ScenePath)))
            {
                Fail($"Scene file missing: {SetupPaths.ScenePath}");
                return false;
            }

            scene = EditorSceneManager.OpenScene(SetupPaths.ScenePath, OpenSceneMode.Additive);
            openedByValidator = true;
            if (!scene.IsValid())
            {
                Fail($"Could not open scene: {SetupPaths.ScenePath}");
                return false;
            }
            return true;
        }

        private static T FindFirst<T>() where T : Component
        {
            return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        private static GameObject FindGameObject(string name)
        {
            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null && transforms[i].name == name) return transforms[i].gameObject;
            }
            return null;
        }

        private static void ValidateScene(Scene scene)
        {
            // --- Camera ---------------------------------------------------------
            Camera camera = FindFirst<Camera>();
            Check(camera != null, "Scene has no Camera.");
            CameraFollow cameraFollow = null;
            CameraShake cameraShake = null;

            if (camera != null)
            {
                Check(camera.CompareTag("MainCamera"), "The camera must be tagged 'MainCamera'.");
                Check(camera.orthographic && Mathf.Approximately(camera.orthographicSize, 5f), "Camera should be orthographic with size 5.");
                Check(camera.GetComponent<UniversalAdditionalCameraData>() != null, "Main Camera is missing UniversalAdditionalCameraData (required by URP).");
                Check(camera.GetComponent<AudioListener>() != null, "Main Camera needs an AudioListener.");
                cameraFollow = camera.GetComponent<CameraFollow>();
                cameraShake = camera.GetComponent<CameraShake>();
                Check(cameraFollow != null, "Main Camera is missing CameraFollow.");
                Check(cameraShake != null, "Main Camera is missing CameraShake.");
                Check(camera.transform.position == new Vector3(1f, 2f, -10f), "Main Camera should start at (1, 2, -10).");
            }

            // --- Player ---------------------------------------------------------
            PlayerController player = FindFirst<PlayerController>();
            Check(player != null, "Scene has no PlayerController (place Player.prefab in the scene).");
            Transform playerTransform = player != null ? player.transform : null;

            if (player != null)
            {
                Check(player.CompareTag(GameTags.Player), "Scene Player must be tagged 'Player'.");
                Check(player.gameObject.layer == _layerPlayer, "Scene Player must be on the Player layer.");
                Check(player.IsRunning == false && player.IsDead == false, "Scene Player should be idle before the game starts.");
                Check(Mathf.Abs(playerTransform.position.x + 2.5f) < 0.05f && Mathf.Abs(playerTransform.position.y) < 0.05f,
                    $"Scene Player should start at (-2.5, 0, 0) (found {playerTransform.position}).");

                SerializedProperty groundMask = Prop(player, "groundMask");
                bool maskValid = groundMask != null &&
                                 (groundMask.propertyType == SerializedPropertyType.Integer ||
                                  groundMask.propertyType == SerializedPropertyType.LayerMask) &&
                                 groundMask.intValue != 0;
                Check(maskValid, "PlayerController.groundMask should include the Ground layer.");
                RequireRef(player, "playerAnimator", "PlayerAnimator");
                RequireRef(player, "dustParticles", "run dust particle system");

                float jumpForce = Float(player, "jumpForce");
                float gravityScale = Float(player, "gravityScale");
                Check(jumpForce > 1f && gravityScale > 0f, "Player jumpForce and gravityScale should be positive.");
            }

            if (cameraFollow != null)
            {
                SerializedProperty target = new SerializedObject(cameraFollow).FindProperty("target");
                Check(target != null && target.objectReferenceValue == playerTransform, "CameraFollow.target should reference the scene Player.");
                RequireRef(cameraFollow, "cameraShake", "CameraShake");
            }

            // --- Player shadow ---------------------------------------------------
            PlayerShadow shadow = FindFirst<PlayerShadow>();
            Check(shadow != null, "Scene has no PlayerShadow object.");
            if (shadow != null)
            {
                SerializedProperty target = new SerializedObject(shadow).FindProperty("target");
                Check(target != null && target.objectReferenceValue == playerTransform, "PlayerShadow.target should reference the scene Player.");
                SpriteRenderer shadowRenderer = shadow.GetComponent<SpriteRenderer>();
                Check(shadowRenderer != null && shadowRenderer.sprite != null && shadowRenderer.sharedMaterial != null,
                    "PlayerShadow needs a SpriteRenderer with sprite and material.");
                if (shadowRenderer != null) Check(shadowRenderer.sortingLayerName == SortingLayers.World, "PlayerShadow should be on the World sorting layer.");
            }

            // --- Ground ----------------------------------------------------------
            GroundScroller groundScroller = FindFirst<GroundScroller>();
            Check(groundScroller != null, "Scene has no GroundScroller (Ground object).");
            if (groundScroller != null)
            {
                UnityEngine.Object cameraRef = Ref(groundScroller, "cameraTransform", "Main Camera transform");
                Check(camera == null || cameraRef == camera.transform, "GroundScroller.cameraTransform should be the Main Camera transform.");

                UnityEngine.Object[] chunks = RefArray(groundScroller, "chunks", 9);
                for (int i = 0; i < chunks.Length; i++)
                {
                    Transform chunk = chunks[i] as Transform;
                    if (chunk == null) continue;
                    SpriteRenderer renderer = chunk.GetComponent<SpriteRenderer>();
                    Check(renderer != null && renderer.sprite != null, $"Ground chunk {chunk.name} needs a SpriteRenderer with the ground sprite.");
                    if (renderer != null) Check(renderer.sortingLayerName == SortingLayers.Ground, $"Ground chunk {chunk.name} should be on the Ground sorting layer.");
                }
            }

            GameObject groundColliderGo = FindGameObject("GroundCollider");
            Check(groundColliderGo != null, "Scene is missing the static 'GroundCollider' object.");
            if (groundColliderGo != null)
            {
                Check(groundColliderGo.layer == _layerGround, "GroundCollider must be on the Ground layer.");
                BoxCollider2D floor = groundColliderGo.GetComponent<BoxCollider2D>();
                Check(floor != null, "GroundCollider needs a BoxCollider2D.");
                if (floor != null)
                {
                    float topY = floor.transform.position.y + floor.offset.y + floor.size.y * 0.5f;
                    Check(Mathf.Abs(topY) < 0.01f, $"GroundCollider top surface must sit at y = 0 (found {topY:0.###}).");
                }
                Check(groundColliderGo.GetComponent<Rigidbody2D>() == null, "GroundCollider should stay static (no Rigidbody2D).");
            }

            // --- Background ------------------------------------------------------
            GameObject skyGo = FindGameObject("Sky");
            Check(skyGo != null, "Scene is missing the 'Sky' background object.");
            if (skyGo != null)
            {
                SpriteRenderer skyRenderer = skyGo.GetComponent<SpriteRenderer>();
                Check(skyRenderer != null && skyRenderer.sprite != null && skyRenderer.sharedMaterial != null,
                    "Sky needs a SpriteRenderer with sprite and material.");
                if (skyRenderer != null)
                {
                    Check(skyRenderer.sortingLayerName == SortingLayers.Background, "Sky should be on the Background sorting layer.");
                    Check(Mathf.Abs(skyRenderer.sprite.bounds.size.x - 32f) < 0.01f && Mathf.Abs(skyRenderer.sprite.bounds.size.y - 18f) < 0.01f,
                        "Sky sprite should be 32 x 18 world units (512x288 px at 16 PPU).");
                }
            }

            ParallaxLayer[] parallax = Object.FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Include);
            Check(parallax.Length == 3, $"Scene should have 3 ParallaxLayer objects (Mountains, Clouds, Trees) but found {parallax.Length}.");
            for (int i = 0; i < parallax.Length; i++)
            {
                ParallaxLayer layer = parallax[i];
                UnityEngine.Object cameraRef = Ref(layer, "cameraTransform", "Main Camera transform");
                Check(camera == null || cameraRef == camera.transform, $"{layer.name}: cameraTransform should be the Main Camera transform.");
                UnityEngine.Object[] tiles = RefArray(layer, "tiles", 3);
                for (int t = 0; t < tiles.Length; t++)
                {
                    Transform tile = tiles[t] as Transform;
                    if (tile == null) continue;
                    SpriteRenderer renderer = tile.GetComponent<SpriteRenderer>();
                    Check(renderer != null && renderer.sprite != null, $"{layer.name} tile {tile.name} needs a SpriteRenderer with a sprite.");
                }
                float tileWidth = Float(layer, "tileWidth");
                Check(Mathf.Approximately(tileWidth, 32f), $"{layer.name}: tileWidth should be 32 world units.");

                // Parallax Y is relative to the ground line (y = 0), not the camera centre.
                // Mountains/Trees must be rooted at the ground line; Clouds sit above it in
                // the sky. Values near y = 4 float above the ground and clip the top edge.
                if (tiles.Length > 0 && tiles[0] is Transform firstTile)
                {
                    float y = firstTile.position.y;
                    if (layer.name == "Mountains" || layer.name == "Trees")
                        Check(y >= -0.5f && y <= 0.5f, $"{layer.name} tiles should be rooted at the ground line (y ≈ 0) but are at y = {y}.");
                    else if (layer.name == "Clouds")
                        Check(y > 0.25f && y < 1.75f, $"Clouds tiles should sit in the sky just above the ground line (y ≈ 0.9) but are at y = {y}.");
                }
            }

            // --- Systems / managers ----------------------------------------------
            GameManager gameManager = FindFirst<GameManager>();
            ScoreManager scoreManager = FindFirst<ScoreManager>();
            DifficultyManager difficultyManager = FindFirst<DifficultyManager>();
            AudioManager audioManager = FindFirst<AudioManager>();
            ParticleFXManager particleFXManager = FindFirst<ParticleFXManager>();
            InputService inputService = FindFirst<InputService>();
            ObstacleSpawner obstacleSpawner = FindFirst<ObstacleSpawner>();
            CoinSpawner coinSpawner = FindFirst<CoinSpawner>();

            Check(gameManager != null, "Scene is missing GameManager.");
            Check(scoreManager != null, "Scene is missing ScoreManager.");
            Check(difficultyManager != null, "Scene is missing DifficultyManager.");
            Check(audioManager != null, "Scene is missing AudioManager.");
            Check(particleFXManager != null, "Scene is missing ParticleFXManager.");
            Check(inputService != null, "Scene is missing InputService.");
            Check(obstacleSpawner != null, "Scene is missing ObstacleSpawner.");
            Check(coinSpawner != null, "Scene is missing CoinSpawner.");

            if (scoreManager != null)
            {
                Check(Mathf.Approximately(Float(scoreManager, "pointsPerMetre"), 5f), "ScoreManager.pointsPerMetre should be 5.");
                Check(Int(scoreManager, "pointsPerCoin") == 25, "ScoreManager.pointsPerCoin should be 25.");
            }

            if (difficultyManager != null)
            {
                Check(Mathf.Approximately(Float(difficultyManager, "baseSpeed"), 6f), "DifficultyManager.baseSpeed should be 6.");
                Check(Mathf.Approximately(Float(difficultyManager, "maxSpeed"), 14f), "DifficultyManager.maxSpeed should be 14.");
                Check(Mathf.Approximately(Float(difficultyManager, "rampDistance"), 1400f), "DifficultyManager.rampDistance should be 1400.");
                Check(Mathf.Approximately(Float(difficultyManager, "baseSpawnInterval"), 2.2f), "DifficultyManager.baseSpawnInterval should be 2.2.");
                Check(Mathf.Approximately(Float(difficultyManager, "minSpawnInterval"), 0.95f), "DifficultyManager.minSpawnInterval should be 0.95.");
            }

            if (audioManager != null)
            {
                AudioSource musicSource = RefAs<AudioSource>(audioManager, "musicSource", "music AudioSource");
                RefAs<AudioSource>(audioManager, "sfxSource", "SFX AudioSource");
                Check(musicSource != null && musicSource.playOnAwake == false, "Music AudioSource should not play on awake (AudioManager controls it).");
                string[] musicFields = { "menuMusic", "gameplayMusic" };
                for (int i = 0; i < musicFields.Length; i++) RefAs<AudioClip>(audioManager, musicFields[i], "music clip");
                string[] sfxFields = { "jumpClip", "doubleJumpClip", "landClip", "coinClip", "hitClip", "gameOverClip", "buttonClickClip" };
                for (int i = 0; i < sfxFields.Length; i++) RefAs<AudioClip>(audioManager, sfxFields[i], "SFX clip");
            }

            if (particleFXManager != null)
            {
                string[] burstFields = { "coinBurst", "deathBurst", "confettiBurst" };
                for (int i = 0; i < burstFields.Length; i++)
                {
                    ParticleSystem burst = RefAs<ParticleSystem>(particleFXManager, burstFields[i], "particle burst");
                    if (burst == null) continue;
                    ParticleSystem.MainModule main = burst.main;
                    Check(!main.playOnAwake && !main.loop, $"{burst.name} should be a one-shot burst with playOnAwake disabled.");
                    ParticleSystemRenderer renderer = burst.GetComponent<ParticleSystemRenderer>();
                    Check(renderer != null && renderer.sharedMaterial != null, $"{burst.name} needs a ParticleSystemRenderer with a material.");
                }
            }

            if (gameManager != null)
            {
                Check(Ref(gameManager, "scoreManager", "ScoreManager") == scoreManager, "GameManager.scoreManager is not wired.");
                Check(Ref(gameManager, "difficultyManager", "DifficultyManager") == difficultyManager, "GameManager.difficultyManager is not wired.");
                Check(Ref(gameManager, "audioManager", "AudioManager") == audioManager, "GameManager.audioManager is not wired.");
                Check(Ref(gameManager, "particleFXManager", "ParticleFXManager") == particleFXManager, "GameManager.particleFXManager is not wired.");
                Check(Ref(gameManager, "player", "Scene Player") == player, "GameManager.player is not wired.");
                Check(Ref(gameManager, "groundScroller", "GroundScroller") == groundScroller, "GameManager.groundScroller is not wired.");
                Check(Ref(gameManager, "obstacleSpawner", "ObstacleSpawner") == obstacleSpawner, "GameManager.obstacleSpawner is not wired.");
                Check(Ref(gameManager, "coinSpawner", "CoinSpawner") == coinSpawner, "GameManager.coinSpawner is not wired.");
                Check(Ref(gameManager, "cameraFollow", "CameraFollow") == cameraFollow, "GameManager.cameraFollow is not wired.");
                Check(Ref(gameManager, "cameraShake", "CameraShake") == cameraShake, "GameManager.cameraShake is not wired.");

                UnityEngine.Object[] layers = RefArray(gameManager, "parallaxLayers", 3);
                HashSet<UnityEngine.Object> layerSet = new HashSet<UnityEngine.Object>();
                for (int i = 0; i < layers.Length; i++) if (layers[i] != null) layerSet.Add(layers[i]);
                for (int i = 0; i < parallax.Length; i++) Check(layerSet.Contains(parallax[i]), $"GameManager.parallaxLayers is missing {parallax[i].name}.");

                Check(Int(gameManager, "targetFrameRate") > 0, "GameManager.targetFrameRate should be positive.");
                Check(Float(gameManager, "gameOverDelay") > 0f, "GameManager.gameOverDelay should be positive.");
            }

            // --- Spawners / pools -------------------------------------------------
            ObjectPool coinPool = null;
            ObjectPool[] pools = Object.FindObjectsByType<ObjectPool>(FindObjectsInactive.Include);
            Dictionary<string, ObjectPool> poolsByName = new Dictionary<string, ObjectPool>();
            for (int i = 0; i < pools.Length; i++)
            {
                poolsByName[pools[i].name] = pools[i];
                PooledObject prefab = ReadPoolPrefab(pools[i]);
                Check(prefab != null, $"ObjectPool '{pools[i].name}' has no prefab assigned.");
                int initial = Int(pools[i], "initialSize");
                int max = Int(pools[i], "maxSize");
                Check(initial >= 0 && max >= 1 && initial <= max, $"ObjectPool '{pools[i].name}' has invalid initialSize/maxSize ({initial}/{max}).");
            }

            poolsByName.TryGetValue("CoinPool", out coinPool);
            Check(coinPool != null, "Scene is missing the 'CoinPool' ObjectPool.");
            if (coinPool != null)
            {
                PooledObject prefab = ReadPoolPrefab(coinPool);
                Check(prefab != null && prefab.GetComponent<Coin>() != null, "CoinPool.prefab should be the Coin prefab.");
            }

            if (obstacleSpawner != null)
            {
                Check(Ref(obstacleSpawner, "difficulty", "DifficultyManager") == difficultyManager, "ObstacleSpawner.difficulty is not wired.");
                UnityEngine.Object cameraRef = Ref(obstacleSpawner, "cameraTransform", "Main Camera transform");
                Check(camera == null || cameraRef == camera.transform, "ObstacleSpawner.cameraTransform should be the Main Camera transform.");

                SerializedProperty entries = new SerializedObject(obstacleSpawner).FindProperty("entries");
                if (entries == null || !entries.isArray || entries.arraySize != 4)
                {
                    Fail("ObstacleSpawner.entries should contain exactly 4 entries (Rock, Spike, Crate, TreeStump).");
                }
                else
                {
                    bool anyUnlockedAtStart = false;
                    for (int i = 0; i < entries.arraySize; i++)
                    {
                        SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                        ObjectPool pool = entry.FindPropertyRelative("pool").objectReferenceValue as ObjectPool;
                        float weight = entry.FindPropertyRelative("weight").floatValue;
                        float unlockAt = entry.FindPropertyRelative("unlockAt").floatValue;

                        Check(pool != null, $"ObstacleSpawner.entries[{i}].pool is not assigned.");
                        Check(weight > 0f, $"ObstacleSpawner.entries[{i}].weight should be positive.");
                        Check(unlockAt >= 0f && unlockAt <= 1f, $"ObstacleSpawner.entries[{i}].unlockAt should be within 0..1.");
                        if (unlockAt <= 0f) anyUnlockedAtStart = true;

                        if (pool == null) continue;
                        PooledObject prefab = ReadPoolPrefab(pool);
                        Obstacle obstacle = prefab != null ? prefab.GetComponent<Obstacle>() : null;
                        Check(obstacle != null && (int)obstacle.Type == i,
                            $"ObstacleSpawner.entries[{i}] should use the {(ObstacleType)i} prefab (found {(prefab != null ? prefab.name : "none")}).");
                    }
                    Check(anyUnlockedAtStart, "At least one obstacle entry must have unlockAt = 0 so obstacles can spawn from the start.");
                }
            }

            if (coinSpawner != null)
            {
                Check(Ref(coinSpawner, "coinPool", "CoinPool") == coinPool, "CoinSpawner.coinPool should reference the CoinPool.");
                Check(Ref(coinSpawner, "difficulty", "DifficultyManager") == difficultyManager, "CoinSpawner.difficulty is not wired.");
                UnityEngine.Object cameraRef = Ref(coinSpawner, "cameraTransform", "Main Camera transform");
                Check(camera == null || cameraRef == camera.transform, "CoinSpawner.cameraTransform should be the Main Camera transform.");
                Check(Int(coinSpawner, "lineCoins") >= 1 && Int(coinSpawner, "arcCoins") >= 3, "CoinSpawner pattern sizes look invalid.");
            }

            // --- UI ----------------------------------------------------------------
            ValidateUI(camera);
        }

        private static PooledObject ReadPoolPrefab(ObjectPool pool)
        {
            SerializedProperty prefab = new SerializedObject(pool).FindProperty("prefab");
            return prefab != null ? prefab.objectReferenceValue as PooledObject : null;
        }

        private static void ValidateUI(Camera camera)
        {
            UIManager ui = FindFirst<UIManager>();
            Check(ui != null, "Scene is missing UIManager (on the Canvas).");
            if (ui == null) return;

            EventSystem eventSystem = FindFirst<EventSystem>();
            Check(eventSystem != null, "Scene is missing an EventSystem.");
            if (eventSystem != null)
            {
                Check(eventSystem.GetComponent<InputSystemUIInputModule>() != null,
                    "EventSystem needs the InputSystemUIInputModule (new Input System UI).");
            }

            Canvas canvas = RefAs<Canvas>(ui, "canvas", "UI Canvas");
            if (canvas != null)
            {
                Check(canvas.renderMode == RenderMode.ScreenSpaceOverlay, "Canvas should use Screen Space - Overlay.");
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                Check(scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                      scaler.referenceResolution == new Vector2(1920f, 1080f),
                    "CanvasScaler should use Scale With Screen Size at 1920x1080.");
                Check(canvas.GetComponent<GraphicRaycaster>() != null, "Canvas needs a GraphicRaycaster.");
                Check(canvas.GetComponentInChildren<SafeAreaFitter>(true) != null, "Canvas is missing the SafeAreaFitter root.");
            }

            Check(Ref(ui, "gameManager", "GameManager") == FindFirst<GameManager>(), "UIManager.gameManager is not wired.");
            Check(Ref(ui, "scoreManager", "ScoreManager") == FindFirst<ScoreManager>(), "UIManager.scoreManager is not wired.");
            Check(Ref(ui, "audioManager", "AudioManager") == FindFirst<AudioManager>(), "UIManager.audioManager is not wired.");

            UIScreen mainMenu = RefAs<UIScreen>(ui, "mainMenuScreen", "Main Menu screen");
            UIScreen hud = RefAs<UIScreen>(ui, "hudScreen", "HUD screen");
            UIScreen pause = RefAs<UIScreen>(ui, "pauseScreen", "Pause screen");
            UIScreen gameOver = RefAs<UIScreen>(ui, "gameOverScreen", "Game Over screen");
            UIScreen settings = RefAs<UIScreen>(ui, "settingsScreen", "Settings screen");

            ValidateScreen(mainMenu, true, "Main Menu");
            ValidateScreen(hud, false, "HUD");
            ValidateScreen(pause, false, "Pause");
            ValidateScreen(gameOver, false, "Game Over");
            ValidateScreen(settings, false, "Settings");

            // HUD view.
            HUDView hudView = RefAs<HUDView>(ui, "hudView", "HUDView component");
            if (hudView != null)
            {
                RequireRef(hudView, "scoreText", "score label");
                RequireRef(hudView, "distanceText", "distance label");
                RequireRef(hudView, "coinsText", "coins label");
                RequireRef(hudView, "highScoreText", "best score label");
            }

            // Settings view.
            SettingsView settingsView = RefAs<SettingsView>(ui, "settingsView", "SettingsView component");
            if (settingsView != null)
            {
                Slider masterSlider = RefAs<Slider>(settingsView, "masterSlider", "master volume slider");
                Slider musicSlider = RefAs<Slider>(settingsView, "musicSlider", "music volume slider");
                Slider sfxSlider = RefAs<Slider>(settingsView, "sfxSlider", "SFX volume slider");
                RequireRef(settingsView, "masterValueText", "master percentage label");
                RequireRef(settingsView, "musicValueText", "music percentage label");
                RequireRef(settingsView, "sfxValueText", "SFX percentage label");

                ValidateSlider(masterSlider, "masterSlider");
                ValidateSlider(musicSlider, "musicSlider");
                ValidateSlider(sfxSlider, "sfxSlider");
            }

            // Labels and buttons.
            string[] textFields =
            {
                "menuHighScoreText", "menuTotalCoinsText", "pauseScoreText",
                "gameOverScoreText", "gameOverCoinsText", "gameOverBestText"
            };
            for (int i = 0; i < textFields.Length; i++) RefAs<Text>(ui, textFields[i], "UI label");

            string[] buttonFields =
            {
                "pauseButton", "playButton", "menuSettingsButton", "resumeButton", "pauseRestartButton",
                "pauseSettingsButton", "pauseMainMenuButton", "gameOverRestartButton", "gameOverMainMenuButton",
                "settingsCloseButton"
            };
            for (int i = 0; i < buttonFields.Length; i++) RefAs<Button>(ui, buttonFields[i], "UI button");

            RefAs<GameObject>(ui, "newBestBadge", "new best badge");
            RefAs<GameObject>(ui, "touchControlsRoot", "touch controls root");

            if (canvas != null)
            {
                Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
                Check(buttons.Length >= 10, $"Canvas should contain at least 10 buttons but has {buttons.Length}.");
                for (int i = 0; i < buttons.Length; i++)
                {
                    Check(buttons[i].GetComponent<ButtonPunch>() != null, $"Button '{buttons[i].name}' is missing ButtonPunch.");
                    Check(buttons[i].targetGraphic != null, $"Button '{buttons[i].name}' has no targetGraphic.");
                }

                JumpButton jumpButton = canvas.GetComponentInChildren<JumpButton>(true);
                Check(jumpButton != null && jumpButton.GetComponent<ButtonPunch>() != null,
                    "Canvas is missing the on-screen Jump button (JumpButton + ButtonPunch).");
                Check(canvas.GetComponentInChildren<HUDView>(true) != null, "HUDView should live under the Canvas.");
                Check(canvas.GetComponentInChildren<SettingsView>(true) != null, "SettingsView should live under the Canvas.");
            }

            if (camera != null)
            {
                // The camera renders the UI in overlay mode; no extra wiring is needed.
            }
        }

        private static void ValidateSlider(Slider slider, string label)
        {
            if (slider == null) return;
            Check(slider.fillRect != null, $"{label}: Slider.fillRect is not assigned.");
            Check(slider.handleRect != null, $"{label}: Slider.handleRect is not assigned.");
            Check(slider.targetGraphic != null, $"{label}: Slider.targetGraphic is not assigned.");
            Check(slider.direction == Slider.Direction.LeftToRight, $"{label}: Slider direction should be LeftToRight.");
            Check(Mathf.Approximately(slider.minValue, 0f) && Mathf.Approximately(slider.maxValue, 1f), $"{label}: Slider range should be 0..1.");
        }

        private static void ValidateScreen(UIScreen screen, bool shouldStartVisible, string label)
        {
            if (screen == null) return;

            CanvasGroup group = RefAs<CanvasGroup>(screen, "canvasGroup", "CanvasGroup");
            UnityEngine.Object scaleTarget = Ref(screen, "scaleTarget", "animated panel");
            if (scaleTarget != null) Check(scaleTarget is RectTransform, $"{label} screen scaleTarget should be a RectTransform.");

            float duration = Float(screen, "duration");
            Check(duration >= 0f, $"{label} screen duration should not be negative.");

            if (group != null)
            {
                if (shouldStartVisible)
                {
                    Check(group.alpha > 0.99f, $"{label} screen should start visible (CanvasGroup alpha 1).");
                }
                else
                {
                    Check(group.alpha < 0.01f, $"{label} screen should start hidden (CanvasGroup alpha 0).");
                }
            }

            string expectedName = screen.gameObject.name;
            Check(!string.IsNullOrEmpty(expectedName), $"{label} screen object needs a name.");
        }
    }
}
