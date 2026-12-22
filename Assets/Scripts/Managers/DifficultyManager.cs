using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Converts distance travelled into difficulty values. The longer the run,
    /// the faster the world scrolls and the more often obstacles appear.
    /// Everything is exposed in the Inspector so designers can tune the pace
    /// without touching code.
    /// </summary>
    public sealed class DifficultyManager : MonoBehaviour
    {
        [Header("Speed")]
        [Tooltip("World scroll speed at distance 0 (units per second).")]
        [SerializeField] private float baseSpeed = 6f;

        [Tooltip("World scroll speed once the difficulty ramp is complete.")]
        [SerializeField] private float maxSpeed = 14f;

        [Tooltip("Distance in metres over which difficulty ramps from 0 to 1.")]
        [SerializeField] private float rampDistance = 1400f;

        [Header("Obstacle Spawning")]
        [Tooltip("Seconds between obstacle spawns at the start of a run.")]
        [SerializeField] private float baseSpawnInterval = 2.2f;

        [Tooltip("Seconds between obstacle spawns at maximum difficulty.")]
        [SerializeField] private float minSpawnInterval = 0.95f;

        private float _distance;

        /// <summary>0 = start of run, 1 = maximum difficulty. Used to unlock obstacle types.</summary>
        public float NormalizedDifficulty => rampDistance <= 0f ? 1f : Mathf.Clamp01(_distance / rampDistance);

        /// <summary>Current world scroll speed in units per second.</summary>
        public float CurrentSpeed => Mathf.Lerp(baseSpeed, maxSpeed, NormalizedDifficulty);

        /// <summary>Current base delay between obstacle spawns in seconds.</summary>
        public float CurrentSpawnInterval => Mathf.Lerp(baseSpawnInterval, minSpawnInterval, NormalizedDifficulty);

        /// <summary>Feed the latest distance travelled (metres) into the difficulty curve.</summary>
        public void Tick(float distance)
        {
            _distance = Mathf.Max(0f, distance);
        }

        /// <summary>Resets difficulty to the start of a run.</summary>
        public void ResetRun()
        {
            _distance = 0f;
        }
    }
}
