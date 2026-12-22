using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Spawns collectible coins in a few readable patterns (ground line, jump arc,
    /// high line). Coins are taken from a single <see cref="ObjectPool"/> so no
    /// Instantiate or Destroy calls happen during gameplay.
    /// </summary>
    public sealed class CoinSpawner : MonoBehaviour
    {
        private enum CoinPattern
        {
            GroundLine,
            JumpArc,
            HighLine
        }

        [Header("References")]
        [SerializeField] private ObjectPool coinPool;
        [SerializeField] private DifficultyManager difficulty;
        [SerializeField] private Transform cameraTransform;

        [Header("Timing")]
        [Tooltip("Delay before the first coin pattern of a run.")]
        [SerializeField] private float startDelay = 1.5f;

        [Tooltip("Minimum seconds between coin patterns.")]
        [SerializeField] private float minInterval = 1.1f;

        [Tooltip("Maximum seconds between coin patterns.")]
        [SerializeField] private float maxInterval = 2.3f;

        [Tooltip("How far right of the camera edge coins are spawned.")]
        [SerializeField] private float spawnAheadDistance = 3f;

        [Header("Patterns")]
        [Tooltip("Horizontal distance between coins in a pattern.")]
        [SerializeField] private float coinSpacing = 0.8f;

        [Tooltip("Number of coins in a straight line.")]
        [SerializeField] private int lineCoins = 5;

        [Tooltip("Number of coins in a jump arc.")]
        [SerializeField] private int arcCoins = 7;

        [Tooltip("Height of a ground line (collectable by simply running through).")]
        [SerializeField] private float lineHeight = 1.25f;

        [Tooltip("Lowest height of an arc.")]
        [SerializeField] private float arcBaseHeight = 1.25f;

        [Tooltip("Highest point of an arc.")]
        [SerializeField] private float arcPeakHeight = 2.7f;

        [Tooltip("Height of a high line (needs a double jump).")]
        [SerializeField] private float highLineHeight = 3f;

        private float _timer;
        private Camera _camera;

        private void Awake()
        {
            if (cameraTransform != null) _camera = cameraTransform.GetComponent<Camera>();
            _timer = startDelay;
        }

        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.IsPlaying) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            SpawnPattern();

            // Coin patterns become slightly more frequent as difficulty rises.
            float t = difficulty != null ? difficulty.NormalizedDifficulty : 0f;
            float min = Mathf.Lerp(minInterval, minInterval * 0.75f, t);
            float max = Mathf.Lerp(maxInterval, maxInterval * 0.75f, t);
            _timer = Random.Range(min, max);
        }

        /// <summary>Releases all active coins and restarts the spawn timer.</summary>
        public void ResetSpawner()
        {
            _timer = startDelay;
            if (coinPool != null) coinPool.ReleaseAll();
        }

        private void SpawnPattern()
        {
            if (coinPool == null) return;

            float baseX = GetCameraRightEdge() + spawnAheadDistance;
            CoinPattern pattern = (CoinPattern)Random.Range(0, 3);

            switch (pattern)
            {
                case CoinPattern.GroundLine:
                    SpawnLine(baseX, lineHeight, lineCoins);
                    break;

                case CoinPattern.JumpArc:
                    SpawnArc(baseX);
                    break;

                case CoinPattern.HighLine:
                    SpawnLine(baseX, highLineHeight, Mathf.Max(3, lineCoins - 1));
                    break;
            }
        }

        private void SpawnLine(float startX, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnCoin(startX + i * coinSpacing, y);
            }
        }

        private void SpawnArc(float startX)
        {
            int count = Mathf.Max(3, arcCoins);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);           // 0..1 across the arc
                float arch = Mathf.Sin(t * Mathf.PI);        // 0 -> 1 -> 0
                float y = Mathf.Lerp(arcBaseHeight, arcPeakHeight, arch);
                SpawnCoin(startX + i * coinSpacing, y);
            }
        }

        private void SpawnCoin(float x, float y)
        {
            coinPool.Get(new Vector3(x, y, 0f));
        }

        private float GetCameraRightEdge()
        {
            if (_camera == null) return 12f;
            return cameraTransform.position.x + _camera.orthographicSize * _camera.aspect;
        }
    }
}
