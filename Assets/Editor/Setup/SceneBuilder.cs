using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Assembles the complete MainScene: camera, parallax background, infinite
    /// ground, player, spawners with pools, particle effects, managers and UI.
    /// Every reference is wired through serialized fields, so the saved scene is
    /// fully playable without any manual Inspector work.
    /// </summary>
    public static class SceneBuilder
    {
        // Player stays left of centre; the world scrolls past it.
        private static readonly Vector3 PlayerStartPosition = new Vector3(-2.5f, 0f, 0f);
        private static readonly Vector3 CameraStartPosition = new Vector3(1f, 2f, -10f);

        private const int GroundChunkCount = 9;
        private const float GroundChunkWidth = 4f;
        private const int ParallaxTileCount = 3;
        private const float ParallaxTileWidth = 32f;

        public static void BuildScene()
        {
            Directory.CreateDirectory(SetupPaths.Absolute("Assets/Scenes"));

            // Everything is rebuilt from scratch, so an empty scene is all we need.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material worldMaterial = LoadMaterial(SetupPaths.WorldMaterialPath);
            Material playerMaterial = LoadMaterial(SetupPaths.PlayerMaterialPath);
            Material backgroundMaterial = LoadMaterial(SetupPaths.BackgroundMaterialPath);
            Material particleMaterial = LoadMaterial(SetupPaths.ParticleMaterialPath);

            // ------------------------------------------------------------ Camera
            Camera camera = BuildCamera(out CameraFollow cameraFollow, out CameraShake cameraShake);
            Transform cameraTransform = camera.transform;

            // ------------------------------------------------------------ Player
            PlayerController player = BuildPlayer();
            Transform playerTransform = player.transform;

            // ------------------------------------------------------- Environment
            GameObject environment = new GameObject("Environment");

            GameObject background = CreateChild("Background", environment.transform, Vector3.zero);
            BuildBackground(background.transform, cameraTransform, backgroundMaterial);

            GroundScroller groundScroller = BuildGround(environment.transform, cameraTransform, worldMaterial);

            GameObject groundColliderGo = new GameObject("GroundCollider");
            groundColliderGo.transform.SetParent(environment.transform, false);
            groundColliderGo.transform.position = new Vector3(0f, -1.5f, 0f);
            groundColliderGo.layer = LayerMask.NameToLayer(GameLayers.Ground);
            BoxCollider2D groundCollider = groundColliderGo.AddComponent<BoxCollider2D>();
            groundCollider.size = new Vector2(80f, 3f); // top surface exactly at y = 0

            BuildPlayerShadow(environment.transform, playerTransform, worldMaterial);

            // Player is a prefab instance at the root of the scene.
            playerTransform.SetParent(null, true);
            var parallaxLayers = new List<ParallaxLayer>();

            // ---------------------------------------------------------- Managers
            GameObject managers = new GameObject("Managers");

            DifficultyManager difficulty = CreateComponent<DifficultyManager>(managers.transform, "DifficultyManager");
            SerializedHelper.SetMany(difficulty,
                ("baseSpeed", 6f),
                ("maxSpeed", 14f),
                ("rampDistance", 1400f),
                ("baseSpawnInterval", 2.2f),
                ("minSpawnInterval", 0.95f));

            ScoreManager scoreManager = CreateComponent<ScoreManager>(managers.transform, "ScoreManager");
            SerializedHelper.SetMany(scoreManager,
                ("pointsPerMetre", 5f),
                ("pointsPerCoin", 25));

            AudioManager audioManager = BuildAudioManager(managers.transform);

            // ---------------------------------------------------------- Spawners
            GameObject spawners = new GameObject("Spawners");

            GameObject rockPrefab = LoadPrefab(SetupPaths.RockPrefabPath);
            GameObject spikePrefab = LoadPrefab(SetupPaths.SpikePrefabPath);
            GameObject cratePrefab = LoadPrefab(SetupPaths.CratePrefabPath);
            GameObject stumpPrefab = LoadPrefab(SetupPaths.TreeStumpPrefabPath);
            GameObject coinPrefab = LoadPrefab(SetupPaths.CoinPrefabPath);

            ObjectPool rockPool = CreatePool(spawners.transform, "ObstaclePool_Rock", rockPrefab, 3, 10);
            ObjectPool spikePool = CreatePool(spawners.transform, "ObstaclePool_Spike", spikePrefab, 3, 10);
            ObjectPool cratePool = CreatePool(spawners.transform, "ObstaclePool_Crate", cratePrefab, 3, 10);
            ObjectPool stumpPool = CreatePool(spawners.transform, "ObstaclePool_TreeStump", stumpPrefab, 3, 10);
            ObjectPool coinPool = CreatePool(spawners.transform, "CoinPool", coinPrefab, 18, 60);

            ObstacleSpawner obstacleSpawner = CreateComponent<ObstacleSpawner>(spawners.transform, "ObstacleSpawner");
            ConfigureObstacleSpawner(obstacleSpawner, difficulty, cameraTransform, rockPool, spikePool, cratePool, stumpPool);

            CoinSpawner coinSpawner = CreateComponent<CoinSpawner>(spawners.transform, "CoinSpawner");
            SerializedHelper.SetMany(coinSpawner,
                ("coinPool", coinPool),
                ("difficulty", difficulty),
                ("cameraTransform", cameraTransform),
                ("startDelay", 1.5f),
                ("minInterval", 1.1f),
                ("maxInterval", 2.3f),
                ("spawnAheadDistance", 3f),
                ("coinSpacing", 0.8f),
                ("lineCoins", 5),
                ("arcCoins", 7),
                ("lineHeight", 1.25f),
                ("arcBaseHeight", 1.25f),
                ("arcPeakHeight", 2.7f),
                ("highLineHeight", 3f));

            // ----------------------------------------------------------- Effects
            GameObject effects = new GameObject("Effects");
            ParticleSystem coinBurst = ParticleBuilder.CreateCoinBurst(effects.transform, "CoinBurstFX", Vector3.zero, particleMaterial);
            ParticleSystem deathBurst = ParticleBuilder.CreateDeathBurst(effects.transform, "DeathBurstFX", Vector3.zero, particleMaterial);
            ParticleSystem confettiBurst = ParticleBuilder.CreateConfetti(effects.transform, "ConfettiFX", Vector3.zero, particleMaterial);

            ParticleFXManager particleFXManager = CreateComponent<ParticleFXManager>(managers.transform, "ParticleFXManager");
            SerializedHelper.SetMany(particleFXManager,
                ("coinBurst", coinBurst),
                ("deathBurst", deathBurst),
                ("confettiBurst", confettiBurst));

            // ------------------------------------------------------------- Input
            CreateComponent<InputService>(managers.transform, "InputService");

            // -------------------------------------------------------- Parallax refs
            // Collect the three ParallaxLayer components under Background (in order).
            ParallaxLayer[] layerArray = background.GetComponentsInChildren<ParallaxLayer>(true);
            System.Array.Sort(layerArray, (a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));

            // -------------------------------------------------------- GameManager
            GameManager gameManager = CreateComponent<GameManager>(managers.transform, "GameManager");
            SerializedHelper.SetMany(gameManager,
                ("scoreManager", scoreManager),
                ("difficultyManager", difficulty),
                ("audioManager", audioManager),
                ("particleFXManager", particleFXManager),
                ("player", player),
                ("groundScroller", groundScroller),
                ("obstacleSpawner", obstacleSpawner),
                ("coinSpawner", coinSpawner),
                ("cameraFollow", cameraFollow),
                ("cameraShake", cameraShake),
                ("targetFrameRate", 60),
                ("gameOverDelay", 1f),
                ("deathShakeTrauma", 0.7f));
            SerializedHelper.SetObjectArray(gameManager, "parallaxLayers", layerArray);

            // ----------------------------------------------------------------- UI
            UIResult ui = UIBuilder.Build();
            UIManager uiManager = ui.canvas.gameObject.AddComponent<UIManager>();
            SerializedHelper.SetMany(uiManager,
                ("gameManager", gameManager),
                ("scoreManager", scoreManager),
                ("audioManager", audioManager),
                ("canvas", ui.canvas),
                ("mainMenuScreen", ui.mainMenuScreen),
                ("hudScreen", ui.hudScreen),
                ("pauseScreen", ui.pauseScreen),
                ("gameOverScreen", ui.gameOverScreen),
                ("settingsScreen", ui.settingsScreen),
                ("hudView", ui.hudView),
                ("pauseButton", ui.pauseButton),
                ("playButton", ui.playButton),
                ("menuSettingsButton", ui.menuSettingsButton),
                ("menuHighScoreText", ui.menuHighScoreText),
                ("menuTotalCoinsText", ui.menuTotalCoinsText),
                ("resumeButton", ui.resumeButton),
                ("pauseRestartButton", ui.pauseRestartButton),
                ("pauseSettingsButton", ui.pauseSettingsButton),
                ("pauseMainMenuButton", ui.pauseMainMenuButton),
                ("pauseScoreText", ui.pauseScoreText),
                ("gameOverScoreText", ui.gameOverScoreText),
                ("gameOverCoinsText", ui.gameOverCoinsText),
                ("gameOverBestText", ui.gameOverBestText),
                ("newBestBadge", ui.newBestBadge),
                ("gameOverRestartButton", ui.gameOverRestartButton),
                ("gameOverMainMenuButton", ui.gameOverMainMenuButton),
                ("settingsView", ui.settingsView),
                ("settingsCloseButton", ui.settingsCloseButton),
                ("touchControlsRoot", ui.touchControlsRoot),
                ("showTouchControlsInEditor", false),
                ("hudRefreshInterval", 0.08f));

            // Re-wire the camera follow target now that everything exists.
            SerializedHelper.SetMany(cameraFollow,
                ("target", playerTransform),
                ("offset", new Vector2(3.5f, 2f)),
                ("deadZone", new Vector2(0.2f, 3f)),
                ("smoothTime", 0.14f),
                ("maxSpeed", 40f),
                ("cameraShake", cameraShake));

            // Save.
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, SetupPaths.ScenePath);
            if (!saved)
            {
                Debug.LogError($"[EndlessRunner] Failed to save scene to {SetupPaths.ScenePath}.");
            }
            else
            {
                Debug.Log($"[EndlessRunner] Scene saved: {SetupPaths.ScenePath}");
            }

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------- Camera

        private static Camera BuildCamera(out CameraFollow cameraFollow, out CameraShake cameraShake)
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = CameraStartPosition;

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.05f, 0.18f, 1f);
            camera.allowHDR = false;
            camera.allowMSAA = false;

            cameraGo.AddComponent<AudioListener>();

            // URP needs its additional camera data on every camera. Using the unlit
            // sprite materials means no 2D lights are required.
            cameraGo.AddComponent<UniversalAdditionalCameraData>();

            cameraShake = cameraGo.AddComponent<CameraShake>();
            SerializedHelper.SetMany(cameraShake,
                ("maxOffset", 0.45f),
                ("maxRotation", 2.5f),
                ("traumaDecay", 1.6f),
                ("frequency", 22f));

            cameraFollow = cameraGo.AddComponent<CameraFollow>();
            SerializedHelper.SetMany(cameraFollow,
                ("offset", new Vector2(3.5f, 2f)),
                ("deadZone", new Vector2(0.2f, 3f)),
                ("smoothTime", 0.14f),
                ("maxSpeed", 40f),
                ("cameraShake", cameraShake));

            return camera;
        }

        // ------------------------------------------------------------- Player

        private static PlayerController BuildPlayer()
        {
            GameObject playerPrefab = LoadPrefab(SetupPaths.PlayerPrefabPath);
            GameObject playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.name = "Player";
            playerGo.transform.position = PlayerStartPosition;
            playerGo.transform.rotation = Quaternion.identity;

            PlayerController player = playerGo.GetComponent<PlayerController>();
            if (player == null)
            {
                Debug.LogError("[EndlessRunner] Player prefab has no PlayerController component.");
            }
            return player;
        }

        private static void BuildPlayerShadow(Transform parent, Transform playerTransform, Material material)
        {
            GameObject shadowGo = new GameObject("PlayerShadow");
            shadowGo.transform.SetParent(parent, false);
            shadowGo.transform.position = new Vector3(playerTransform.position.x, 0.04f, 0f);
            shadowGo.transform.localScale = Vector3.one * 1.15f;

            SpriteRenderer renderer = shadowGo.AddComponent<SpriteRenderer>();
            renderer.sprite = LoadSprite(SetupPaths.ShadowSprite);
            renderer.sharedMaterial = material;
            renderer.color = new Color(0.05f, 0.04f, 0.12f, 0.42f);
            renderer.sortingLayerName = SortingLayers.World;
            renderer.sortingOrder = -2;

            PlayerShadow shadow = shadowGo.AddComponent<PlayerShadow>();
            SerializedHelper.SetMany(shadow,
                ("target", playerTransform),
                ("feetOffset", 0f),
                ("groundY", 0.04f),
                ("fadeHeight", 4.5f),
                ("minScale", 0.55f),
                ("minAlpha", 0.2f));
        }

        // -------------------------------------------------------- Environment

        private static void BuildBackground(Transform backgroundRoot, Transform cameraTransform, Material material)
        {
            // Sky: static, 32 x 18 units, centred on the camera (covers the whole view).
            GameObject skyGo = CreateChild("Sky", backgroundRoot, CameraStartPosition);
            SpriteRenderer skyRenderer = skyGo.AddComponent<SpriteRenderer>();
            skyRenderer.sprite = LoadSprite(SetupPaths.SkyPath);
            skyRenderer.sharedMaterial = material;
            skyRenderer.sortingLayerName = SortingLayers.Background;
            skyRenderer.sortingOrder = 0;

            // Parallax layers, sorted back-to-front. Each layer has three 32-unit
            // tiles: one to the left of centre, one centred, one to the right.
            // Y is measured from the ground line (y = 0), not from the camera centre:
            // Mountains and Trees use a bottom-left pivot with transparent padding, so
            // their tile origin sits on the ground line and the art rises from there.
            // Clouds have ~2 units of empty space below their pixels, so y = 0.9 places
            // them in the sky (visible roughly y = 3..7) without clipping the top edge.
            BuildParallaxLayer(backgroundRoot, cameraTransform, material, "Mountains", SetupPaths.MountainsPath, 0f, 0.12f, 10);
            BuildParallaxLayer(backgroundRoot, cameraTransform, material, "Clouds", SetupPaths.CloudsPath, 0.9f, 0.22f, 20);
            BuildParallaxLayer(backgroundRoot, cameraTransform, material, "Trees", SetupPaths.TreesPath, 0f, 0.5f, 30);
        }

        private static void BuildParallaxLayer(Transform parent, Transform cameraTransform, Material material,
            string name, string spritePath, float y, float speedMultiplier, int sortingOrder)
        {
            GameObject layerGo = new GameObject(name);
            layerGo.transform.SetParent(parent, false);
            layerGo.transform.position = Vector3.zero;

            ParallaxLayer layer = layerGo.AddComponent<ParallaxLayer>();
            Sprite sprite = LoadSprite(spritePath);

            Transform[] tiles = new Transform[ParallaxTileCount];
            for (int i = 0; i < ParallaxTileCount; i++)
            {
                // Sprites use a bottom-left pivot, so x is the left edge of the tile.
                float x = cameraTransform.position.x + (i - 1) * ParallaxTileWidth;
                GameObject tileGo = CreateChild($"{name}_Tile_{i}", layerGo.transform, new Vector3(x, y, 0f));

                SpriteRenderer renderer = tileGo.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = SortingLayers.Background;
                renderer.sortingOrder = sortingOrder;

                tiles[i] = tileGo.transform;
            }

            SerializedHelper.SetMany(layer,
                ("cameraTransform", cameraTransform),
                ("speedMultiplier", speedMultiplier),
                ("tileWidth", ParallaxTileWidth));
            SerializedHelper.SetObjectArray(layer, "tiles", tiles);
        }

        private static GroundScroller BuildGround(Transform parent, Transform cameraTransform, Material material)
        {
            GameObject groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(parent, false);
            groundGo.transform.position = Vector3.zero;

            GroundScroller scroller = groundGo.AddComponent<GroundScroller>();
            Sprite groundSprite = LoadSprite(SetupPaths.GroundTilePath);
            Transform[] chunks = new Transform[GroundChunkCount];

            // Centre the row around the camera's x position.
            float camX = cameraTransform.position.x;
            float firstCenter = camX - GroundChunkCount * GroundChunkWidth * 0.5f + GroundChunkWidth * 0.5f;

            for (int i = 0; i < GroundChunkCount; i++)
            {
                float x = firstCenter + i * GroundChunkWidth;
                GameObject chunk = CreateChild($"GroundChunk_{i}", groundGo.transform, new Vector3(x, 0f, 0f));

                SpriteRenderer renderer = chunk.AddComponent<SpriteRenderer>();
                renderer.sprite = groundSprite;
                renderer.sharedMaterial = material;
                renderer.sortingLayerName = SortingLayers.Ground;
                renderer.sortingOrder = 0;

                chunks[i] = chunk.transform;
            }

            SerializedHelper.SetMany(scroller,
                ("cameraTransform", cameraTransform),
                ("chunkWidth", GroundChunkWidth),
                ("recycleMargin", 2f));
            SerializedHelper.SetObjectArray(scroller, "chunks", chunks);
            return scroller;
        }

        // ----------------------------------------------------------- Audio

        private static AudioManager BuildAudioManager(Transform parent)
        {
            GameObject managerGo = CreateChild("AudioManager", parent, Vector3.zero);
            AudioManager audioManager = managerGo.AddComponent<AudioManager>();

            AudioSource musicSource = CreateAudioSource(managerGo.transform, "MusicSource", true, 0f);
            AudioSource sfxSource = CreateAudioSource(managerGo.transform, "SfxSource", false, 0.8f);

            SerializedHelper.SetMany(audioManager,
                ("musicSource", musicSource),
                ("sfxSource", sfxSource),
                ("menuMusic", LoadAudioClip(SetupPaths.MenuMusicPath)),
                ("gameplayMusic", LoadAudioClip(SetupPaths.GameplayMusicPath)),
                ("jumpClip", LoadAudioClip(SetupPaths.JumpSfxPath)),
                ("doubleJumpClip", LoadAudioClip(SetupPaths.DoubleJumpSfxPath)),
                ("landClip", LoadAudioClip(SetupPaths.LandSfxPath)),
                ("coinClip", LoadAudioClip(SetupPaths.CoinSfxPath)),
                ("hitClip", LoadAudioClip(SetupPaths.HitSfxPath)),
                ("gameOverClip", LoadAudioClip(SetupPaths.GameOverSfxPath)),
                ("buttonClickClip", LoadAudioClip(SetupPaths.ButtonClickSfxPath)),
                ("defaultMasterVolume", 1f),
                ("defaultMusicVolume", 0.55f),
                ("defaultSfxVolume", 0.8f),
                ("crossfadeDuration", 0.35f));

            return audioManager;
        }

        private static AudioSource CreateAudioSource(Transform parent, string name, bool loop, float volume)
        {
            GameObject sourceGo = CreateChild(name, parent, Vector3.zero);
            AudioSource source = sourceGo.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        // ---------------------------------------------------------- Spawners

        private static ObjectPool CreatePool(Transform parent, string name, GameObject prefab, int initialSize, int maxSize)
        {
            PooledObject pooledPrefab = prefab != null ? prefab.GetComponent<PooledObject>() : null;
            if (pooledPrefab == null)
            {
                Debug.LogError($"[EndlessRunner] Pool prefab for '{name}' is missing or has no PooledObject component.");
            }

            GameObject poolGo = CreateChild(name, parent, Vector3.zero);
            ObjectPool pool = poolGo.AddComponent<ObjectPool>();
            SerializedHelper.SetMany(pool,
                ("prefab", pooledPrefab),
                ("initialSize", initialSize),
                ("maxSize", maxSize));
            return pool;
        }

        private static void ConfigureObstacleSpawner(ObstacleSpawner spawner, DifficultyManager difficulty, Transform cameraTransform,
            ObjectPool rockPool, ObjectPool spikePool, ObjectPool cratePool, ObjectPool stumpPool)
        {
            // Entries are in ObstacleType order: Rock, Spike, Crate, TreeStump.
            // Spikes are available immediately; the others unlock as difficulty rises.
            SerializedObject so = new SerializedObject(spawner);
            SerializedProperty entries = so.FindProperty("entries");
            entries.arraySize = 4;
            SetObstacleEntry(entries.GetArrayElementAtIndex((int)ObstacleType.Rock), rockPool, 1.0f, 0.32f);
            SetObstacleEntry(entries.GetArrayElementAtIndex((int)ObstacleType.Spike), spikePool, 1.0f, 0f);
            SetObstacleEntry(entries.GetArrayElementAtIndex((int)ObstacleType.Crate), cratePool, 0.95f, 0.14f);
            SetObstacleEntry(entries.GetArrayElementAtIndex((int)ObstacleType.TreeStump), stumpPool, 0.9f, 0.5f);
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedHelper.SetMany(spawner,
                ("difficulty", difficulty),
                ("cameraTransform", cameraTransform),
                ("startDelay", 1.2f),
                ("spawnAheadDistance", 2.5f),
                ("intervalRandomness", new Vector2(0.85f, 1.15f)),
                ("doubleObstacleChance", 0.22f),
                ("doubleObstacleUnlock", 0.35f),
                ("doubleGapRange", new Vector2(1.1f, 1.9f)));
        }

        private static void SetObstacleEntry(SerializedProperty entry, ObjectPool pool, float weight, float unlockAt)
        {
            entry.FindPropertyRelative("pool").objectReferenceValue = pool;
            entry.FindPropertyRelative("weight").floatValue = weight;
            entry.FindPropertyRelative("unlockAt").floatValue = unlockAt;
        }

        // ---------------------------------------------------------- Utilities

        private static GameObject CreateChild(string name, Transform parent, Vector3 localPosition)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        private static T CreateComponent<T>(Transform parent, string name) where T : Component
        {
            GameObject go = CreateChild(name, parent, Vector3.zero);
            return go.AddComponent<T>();
        }

        private static GameObject LoadPrefab(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogError($"[EndlessRunner] Prefab missing: {assetPath}");
            }
            return prefab;
        }

        private static Sprite LoadSprite(string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogError($"[EndlessRunner] Sprite missing: {assetPath}");
            }
            return sprite;
        }

        private static Material LoadMaterial(string assetPath)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                Debug.LogError($"[EndlessRunner] Material missing: {assetPath}");
            }
            return material;
        }

        private static AudioClip LoadAudioClip(string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                Debug.LogError($"[EndlessRunner] Audio clip missing: {assetPath}");
            }
            return clip;
        }
    }
}
