using System.IO;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Builds the player, coin and four obstacle prefabs from the imported sprites
    /// and controllers. Every prefab is fully wired here, so prefab assets can be
    /// dropped into any scene without manual Inspector work.
    /// </summary>
    public static class PrefabBuilder
    {
        private const string ObstaclesFolder = "Assets/Prefabs/Obstacles";

        public static void BuildAll()
        {
            Directory.CreateDirectory(SetupPaths.Absolute("Assets/Prefabs"));
            Directory.CreateDirectory(SetupPaths.Absolute(ObstaclesFolder));

            BuildPlayerPrefab();
            BuildCoinPrefab();

            Material worldMaterial = LoadMaterial(SetupPaths.WorldMaterialPath);

            // Rock (boulder from the pixel pack, scaled down to runner-friendly size).
            BuildObstaclePrefab(
                "Rock", SetupPaths.RockPrefabPath, SetupPaths.RockHeadSprite, worldMaterial,
                visualScale: 0.6f, visualY: 0.6f,
                colliderSize: new Vector2(1.0f, 0.95f), colliderOffsetY: 0.5f,
                ObstacleType.Rock);

            // Spikes sit flat on the ground.
            BuildObstaclePrefab(
                "Spike", SetupPaths.SpikePrefabPath, SetupPaths.SpikesSprite, worldMaterial,
                visualScale: 1f, visualY: 0.5f,
                colliderSize: new Vector2(0.8f, 0.26f), colliderOffsetY: 0.15f,
                ObstacleType.Spike);

            // Crate.
            BuildObstaclePrefab(
                "Crate", SetupPaths.CratePrefabPath, SetupPaths.CrateSprite, worldMaterial,
                visualScale: 1f, visualY: 0.625f,
                colliderSize: new Vector2(1.05f, 1.05f), colliderOffsetY: 0.55f,
                ObstacleType.Crate);

            // Tree stump (generated pixel art).
            BuildObstaclePrefab(
                "TreeStump", SetupPaths.TreeStumpPrefabPath, SetupPaths.TreeStumpPath, worldMaterial,
                visualScale: 1f, visualY: 0.5f,
                colliderSize: new Vector2(0.95f, 0.6f), colliderOffsetY: 0.32f,
                ObstacleType.TreeStump);

            AssetDatabase.SaveAssets();
        }

        // ----------------------------------------------------------------- Player

        private static void BuildPlayerPrefab()
        {
            Material playerMaterial = LoadMaterial(SetupPaths.PlayerMaterialPath);
            Material particleMaterial = LoadMaterial(SetupPaths.ParticleMaterialPath);
            PhysicsMaterial2D frictionless = LoadOrCreateZeroFrictionMaterial();

            Sprite[] idleFrames = AnimationBuilder.LoadSprites(SetupPaths.NinjaFrogFolder + "/Idle (32x32).png");
            Sprite firstFrame = idleFrames.Length > 0 ? idleFrames[0] : null;

            int playerLayer = LayerMask.NameToLayer(GameLayers.Player);
            int groundLayer = LayerMask.NameToLayer(GameLayers.Ground);

            GameObject root = new GameObject("Player");
            root.tag = GameTags.Player;
            root.layer = playerLayer;

            // --- Physics -------------------------------------------------------
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            CapsuleCollider2D capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.56f, 0.9f);
            capsule.offset = new Vector2(0f, 0.47f);
            capsule.sharedMaterial = frictionless;

            AudioSource audioSource = root.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;

            // --- Visual child (sprite + Animator) ------------------------------
            // Source frames are 32x32 at 32 PPU = 1 unit; content touches the bottom
            // edge of the frame. Placing the child at y = 0.5 puts the feet at y = 0.
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);

            SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = firstFrame;
            spriteRenderer.sharedMaterial = playerMaterial;
            spriteRenderer.sortingLayerName = SortingLayers.Player;
            spriteRenderer.sortingOrder = 0;

            Animator animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SetupPaths.PlayerControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;

            // --- Ground check at the feet --------------------------------------
            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(root.transform, false);
            groundCheck.transform.localPosition = new Vector3(0f, 0.03f, 0f);

            // --- Run dust ------------------------------------------------------
            ParticleSystem dust = ParticleBuilder.CreateDust(
                root.transform, "DustParticles", new Vector3(-0.32f, 0.07f, 0f), particleMaterial);

            // --- Behaviour components ------------------------------------------
            PlayerAnimator playerAnimator = root.AddComponent<PlayerAnimator>();
            SerializedHelper.Set(playerAnimator, "animator", animator);

            PlayerController controller = root.AddComponent<PlayerController>();
            SerializedHelper.SetMany(controller,
                ("jumpForce", 11.5f),
                ("doubleJumpForce", 9.5f),
                ("doubleJumpEnabled", true),
                ("gravityScale", 4f),
                ("maxFallSpeed", 24f),
                ("groundCheck", groundCheck.transform),
                ("groundCheckRadius", 0.14f),
                ("groundMask", (LayerMask)(1 << groundLayer)),
                ("coyoteTime", 0.1f),
                ("jumpBufferTime", 0.12f),
                ("fallDeathY", -8f),
                ("playerAnimator", playerAnimator),
                ("dustParticles", dust));

            SaveAndCleanup(root, SetupPaths.PlayerPrefabPath);
        }

        // ------------------------------------------------------------------ Coin

        private static void BuildCoinPrefab()
        {
            Material worldMaterial = LoadMaterial(SetupPaths.WorldMaterialPath);
            Sprite firstFrame = AssetDatabase.LoadAssetAtPath<Sprite>(SetupPaths.CoinFramePath(0));

            int coinLayer = LayerMask.NameToLayer(GameLayers.Coin);

            GameObject root = new GameObject("Coin");
            root.tag = GameTags.Coin;
            root.layer = coinLayer;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * 0.68f;

            SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = firstFrame;
            spriteRenderer.sharedMaterial = worldMaterial;
            spriteRenderer.sortingLayerName = SortingLayers.World;
            spriteRenderer.sortingOrder = 6;

            Animator animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SetupPaths.CoinControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(0.62f, 0.62f);
            trigger.offset = Vector2.zero;
            trigger.isTrigger = true;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;

            root.AddComponent<MovingWorldObject>();

            Coin coin = root.AddComponent<Coin>();
            SerializedHelper.SetMany(coin,
                ("value", 1),
                ("animator", animator));

            SaveAndCleanup(root, SetupPaths.CoinPrefabPath);
        }

        // ------------------------------------------------------------- Obstacles

        private static void BuildObstaclePrefab(string prefabName, string prefabPath, string spritePath, Material material,
            float visualScale, float visualY, Vector2 colliderSize, float colliderOffsetY, ObstacleType type)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null)
            {
                Debug.LogError($"[EndlessRunner] Obstacle sprite missing: {spritePath}");
            }

            int obstacleLayer = LayerMask.NameToLayer(GameLayers.Obstacle);

            GameObject root = new GameObject(prefabName);
            root.tag = GameTags.Obstacle;
            root.layer = obstacleLayer;

            // Visual child keeps the root origin at the obstacle's ground contact point.
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, visualY, 0f);
            visual.transform.localScale = Vector3.one * visualScale;

            SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = material;
            spriteRenderer.sortingLayerName = SortingLayers.World;
            spriteRenderer.sortingOrder = 4;

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.size = colliderSize;
            trigger.offset = new Vector2(0f, colliderOffsetY);
            trigger.isTrigger = true;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;

            root.AddComponent<MovingWorldObject>();

            Obstacle obstacle = root.AddComponent<Obstacle>();
            SerializedHelper.Set(obstacle, "obstacleType", type);

            SaveAndCleanup(root, prefabPath);
        }

        // -------------------------------------------------------------- Utilities

        private static GameObject SaveAndCleanup(GameObject root, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[EndlessRunner] Failed to save prefab at {prefabPath}.");
            }
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material LoadMaterial(string assetPath)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                Debug.LogError($"[EndlessRunner] Material missing: {assetPath}. Run materials generation first.");
            }
            return material;
        }

        private static PhysicsMaterial2D LoadOrCreateZeroFrictionMaterial()
        {
            PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(SetupPaths.ZeroFrictionMaterialPath);
            if (material == null)
            {
                material = new PhysicsMaterial2D("ZeroFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
                AssetDatabase.CreateAsset(material, SetupPaths.ZeroFrictionMaterialPath);
            }

            return material;
        }
    }
}
