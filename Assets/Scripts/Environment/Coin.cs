using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// A pooled collectible coin. When the player overlaps its trigger the coin
    /// awards score, plays a sound and particle burst, then returns to its pool.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Coin : PooledObject
    {
        [Tooltip("How many coins this pickup is worth.")]
        [Min(1)]
        [SerializeField] private int value = 1;

        [Tooltip("Optional animator with a looping Spin state (set by the setup tool).")]
        [SerializeField] private Animator animator;

        private bool _collected;

        /// <summary>How many coins this pickup is worth.</summary>
        public int Value => value;

        /// <summary>Resets state every time the coin is taken from the pool.</summary>
        protected override void OnSpawned()
        {
            _collected = false;

            // Restart the spin animation from frame 0 for consistent visuals.
            if (animator != null)
            {
                animator.Play("Spin", 0, 0f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || !IsSpawned) return;
            if (!other.CompareTag(GameTags.Player)) return;

            _collected = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(value);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx(SfxId.Coin);
            }

            if (ParticleFXManager.Instance != null)
            {
                ParticleFXManager.Instance.PlayCoinBurst(transform.position);
            }

            Despawn();
        }
    }
}
