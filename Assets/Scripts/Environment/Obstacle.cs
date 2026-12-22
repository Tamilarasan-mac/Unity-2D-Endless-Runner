using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Identifies which obstacle prefab was spawned (useful for analytics or SFX).</summary>
    public enum ObstacleType
    {
        Rock,
        Spike,
        Crate,
        TreeStump
    }

    /// <summary>
    /// A pooled obstacle. It does not move itself: <see cref="MovingWorldObject"/> handles
    /// scrolling. This component only listens for the player touching it and starts the
    /// death flow. The collider is a trigger, so the player is never pushed around.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Obstacle : PooledObject
    {
        [Tooltip("Type of this obstacle (for identification / debugging).")]
        [SerializeField] private ObstacleType obstacleType = ObstacleType.Spike;

        /// <summary>Type of this obstacle instance.</summary>
        public ObstacleType Type => obstacleType;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsSpawned) return;

            // Only the player can end the run here.
            if (!other.CompareTag(GameTags.Player)) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.Die();
            }
        }
    }
}
