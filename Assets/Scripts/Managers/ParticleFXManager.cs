using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Plays the one-shot particle bursts used by gameplay (coin pickup, death,
    /// new-best confetti). Each burst is a pre-built ParticleSystem in the scene:
    /// nothing is instantiated at runtime, keeping the effects cheap and GC-free.
    /// </summary>
    public sealed class ParticleFXManager : Singleton<ParticleFXManager>
    {
        [Header("Burst Systems")]
        [Tooltip("Gold sparkle played when a coin is collected.")]
        [SerializeField] private ParticleSystem coinBurst;

        [Tooltip("Green/white burst played when the player dies.")]
        [SerializeField] private ParticleSystem deathBurst;

        [Tooltip("Celebration confetti played for a new high score.")]
        [SerializeField] private ParticleSystem confettiBurst;

        /// <summary>Plays the coin pickup burst at a world position.</summary>
        public void PlayCoinBurst(Vector3 position)
        {
            PlayAt(coinBurst, position);
        }

        /// <summary>Plays the death burst at a world position.</summary>
        public void PlayDeathBurst(Vector3 position)
        {
            PlayAt(deathBurst, position);
        }

        /// <summary>Plays the new-best confetti at a world position.</summary>
        public void PlayConfetti(Vector3 position)
        {
            PlayAt(confettiBurst, position);
        }

        private static void PlayAt(ParticleSystem system, Vector3 position)
        {
            if (system == null) return;

            // Move the emitter, wipe any previous particles, then play from the start.
            system.transform.position = new Vector3(position.x, position.y, 0f);
            system.Clear(true);
            system.Play(true);
        }
    }
}
