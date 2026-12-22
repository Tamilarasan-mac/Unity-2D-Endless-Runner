using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Trauma-based camera shake. Each shake adds "trauma" (0..1) which decays over
    /// time; the offset is the squared trauma multiplied by Perlin noise so small
    /// shakes stay subtle and big hits feel punchy.
    /// </summary>
    [DefaultExecutionOrder(-50)] // Runs before CameraFollow so the offset can be applied.
    public sealed class CameraShake : MonoBehaviour
    {
        [Header("Shake Settings")]
        [Tooltip("Maximum positional offset in world units at full trauma.")]
        [SerializeField] private float maxOffset = 0.45f;

        [Tooltip("Maximum roll rotation in degrees at full trauma.")]
        [SerializeField] private float maxRotation = 2.5f;

        [Tooltip("How fast trauma disappears (per second).")]
        [SerializeField] private float traumaDecay = 1.6f;

        [Tooltip("How quickly the noise changes while shaking.")]
        [SerializeField] private float frequency = 22f;

        private float _trauma;
        private float _seed;

        /// <summary>Position offset to add to the camera this frame.</summary>
        public Vector3 Offset { get; private set; }

        /// <summary>Roll angle to apply to the camera this frame.</summary>
        public float Roll { get; private set; }

        private void Awake()
        {
            _seed = Random.value * 100f;
        }

        /// <summary>Adds trauma. 0.3 = light bump, 1 = full hit. Clamped to 1.</summary>
        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>Convenience wrapper for a one-off shake.</summary>
        public void Shake(float amount)
        {
            AddTrauma(amount);
        }

        /// <summary>Immediately removes any active shake (used on restart).</summary>
        public void ResetShake()
        {
            _trauma = 0f;
            Offset = Vector3.zero;
            Roll = 0f;
        }

        private void LateUpdate()
        {
            if (_trauma <= 0f)
            {
                Offset = Vector3.zero;
                Roll = 0f;
                return;
            }

            // Keep decaying even when timeScale is 0 so shakes never get stuck while paused.
            _trauma = Mathf.Max(0f, _trauma - traumaDecay * Time.unscaledDeltaTime);

            float shake = _trauma * _trauma; // Quadratic falloff feels more natural.
            float time = Time.unscaledTime * frequency;

            float x = (Mathf.PerlinNoise(_seed, time) * 2f - 1f) * maxOffset * shake;
            float y = (Mathf.PerlinNoise(_seed + 13.7f, time) * 2f - 1f) * maxOffset * shake;
            float roll = (Mathf.PerlinNoise(_seed + 31.1f, time) * 2f - 1f) * maxRotation * shake;

            Offset = new Vector3(x, y, 0f);
            Roll = roll;
        }
    }
}
