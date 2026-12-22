using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Central place for tag names used by the game. Use these constants instead of
    /// typing raw strings so a typo can never silently break collision detection.
    /// </summary>
    public static class GameTags
    {
        public const string Player = "Player";
        public const string Obstacle = "Obstacle";
        public const string Coin = "Coin";
        public const string Ground = "Ground";
    }

    /// <summary>
    /// Unity layer names. These must exist in Project Settings > Tags and Layers.
    /// </summary>
    public static class GameLayers
    {
        public const string Player = "Player";
        public const string Ground = "Ground";
        public const string Obstacle = "Obstacle";
        public const string Coin = "Coin";
        public const string Background = "Background";

        /// <summary>Cached layer index for the Player layer.</summary>
        public static int PlayerIndex => LayerMask.NameToLayer(Player);

        /// <summary>Cached layer index for the Ground layer.</summary>
        public static int GroundIndex => LayerMask.NameToLayer(Ground);

        /// <summary>Cached layer index for the Obstacle layer.</summary>
        public static int ObstacleIndex => LayerMask.NameToLayer(Obstacle);

        /// <summary>Cached layer index for the Coin layer.</summary>
        public static int CoinIndex => LayerMask.NameToLayer(Coin);

        /// <summary>Layer mask containing only the Ground layer.</summary>
        public static int GroundMask => 1 << GroundIndex;
    }

    /// <summary>
    /// Sorting layer names used by SpriteRenderers. Order in the layer list decides
    /// which sprite draws on top of another.
    /// </summary>
    public static class SortingLayers
    {
        public const string Background = "Background";
        public const string Ground = "Ground";
        public const string World = "World";
        public const string Player = "Player";
        public const string Foreground = "Foreground";
    }

    /// <summary>
    /// All PlayerPrefs keys in one place so save data is easy to find and migrate.
    /// </summary>
    public static class PlayerPrefsKeys
    {
        public const string HighScore = "EndlessRunner.HighScore";
        public const string TotalCoins = "EndlessRunner.TotalCoins";
        public const string MasterVolume = "EndlessRunner.MasterVolume";
        public const string MusicVolume = "EndlessRunner.MusicVolume";
        public const string SfxVolume = "EndlessRunner.SfxVolume";
    }

    /// <summary>
    /// Physics layers used by Physics2D.IgnoreLayerCollision calls at startup.
    /// Only the Player should touch obstacles, coins and the ground.
    /// </summary>
    public static class PhysicsSetup
    {
        private static bool _applied;

        /// <summary>
        /// Applies the collision matrix from code so the game works even if the
        /// Project Settings collision matrix was accidentally reset.
        /// Safe to call multiple times.
        /// </summary>
        public static void Apply()
        {
            if (_applied) return;
            _applied = true;

            int obstacle = GameLayers.ObstacleIndex;
            int coin = GameLayers.CoinIndex;
            int ground = GameLayers.GroundIndex;

            // Obstacles and coins never need to collide with each other or with the
            // ground. Only the player (a Dynamic Rigidbody2D) interacts with them.
            Physics2D.IgnoreLayerCollision(obstacle, obstacle, true);
            Physics2D.IgnoreLayerCollision(coin, coin, true);
            Physics2D.IgnoreLayerCollision(coin, ground, true);
            Physics2D.IgnoreLayerCollision(coin, obstacle, true);
            Physics2D.IgnoreLayerCollision(ground, ground, true);
        }
    }
}
