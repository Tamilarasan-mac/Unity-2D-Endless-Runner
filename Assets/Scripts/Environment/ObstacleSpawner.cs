using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Spawns pooled obstacles just outside the right edge of the camera.
    /// Spawn timing follows <see cref="DifficultyManager"/>, and obstacle types
    /// unlock gradually as difficulty rises so the player learns one hazard at a time.
    /// </summary>
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        /// <summary>One spawnable obstacle type and when it becomes available.</summary>
        [Serializable]
        public class ObstacleEntry
        {
            [Tooltip("Pool that supplies this obstacle prefab.")]
            public ObjectPool pool;

            [Tooltip("Relative chance of being picked compared to other unlocked entries.")]
            [Min(0f)]
            public float weight = 1f;

            [Tooltip("Normalized difficulty (0..1) at which this obstacle unlocks.")]
            [Range(0f, 1f)]
            public float unlockAt = 0f;
        }

        [Header("References")]
        [SerializeField] private DifficultyManager difficulty;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private ObstacleEntry[] entries;

        [Header("Spawning")]
        [Tooltip("Delay before the first obstacle of a run appears.")]
        [SerializeField] private float startDelay = 1.2f;

        [Tooltip("How far right of the camera edge obstacles are spawned.")]
        [SerializeField] private float spawnAheadDistance = 2.5f;

        [Tooltip("Random multiplier applied to the difficulty spawn interval.")]
        [SerializeField] private Vector2 intervalRandomness = new Vector2(0.85f, 1.15f);

        [Header("Double Obstacles")]
        [Tooltip("Chance per spawn to place a second obstacle behind the first at higher difficulty.")]
        [Range(0f, 1f)]
        [SerializeField] private float doubleObstacleChance = 0.22f;

        [Tooltip("Minimum normalized difficulty before double obstacles can appear.")]
        [Range(0f, 1f)]
        [SerializeField] private float doubleObstacleUnlock = 0.35f;

        [Tooltip("Horizontal gap range between paired obstacles.")]
        [SerializeField] private Vector2 doubleGapRange = new Vector2(1.1f, 1.9f);

        private float _timer;
        private Camera _camera;
        private readonly List<int> _eligibleIndices = new List<int>(8);

        /// <summary>Number of obstacle groups spawned this run (useful for tests/debugging).</summary>
        public int SpawnedCount { get; private set; }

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

            SpawnGroup();

            float interval = difficulty != null ? difficulty.CurrentSpawnInterval : 2f;
            interval *= UnityEngine.Random.Range(intervalRandomness.x, intervalRandomness.y);
            _timer = Mathf.Max(0.35f, interval);
        }

        /// <summary>Releases every active obstacle and restarts the spawn timer.</summary>
        public void ResetSpawner()
        {
            _timer = startDelay;
            SpawnedCount = 0;

            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].pool != null) entries[i].pool.ReleaseAll();
            }
        }

        private void SpawnGroup()
        {
            int first = PickEntry(out ObstacleEntry firstEntry);
            if (first < 0) return;

            float x = GetCameraRightEdge() + spawnAheadDistance;
            firstEntry.pool.Get(new Vector3(x, 0f, 0f));
            SpawnedCount++;

            float normalized = difficulty != null ? difficulty.NormalizedDifficulty : 0f;
            if (normalized < doubleObstacleUnlock) return;
            if (UnityEngine.Random.value > doubleObstacleChance) return;

            int second = PickEntry(out ObstacleEntry secondEntry);
            if (second < 0) return;

            float gap = UnityEngine.Random.Range(doubleGapRange.x, doubleGapRange.y);
            secondEntry.pool.Get(new Vector3(x + gap, 0f, 0f));
        }

        /// <summary>
        /// Directly spawns an obstacle. Index refers to the entries array.
        /// Returns the spawned PooledObject, or null if the pool is full.
        /// </summary>
        public PooledObject SpawnObstacleAt(int entryIndex, float x)
        {
            if (entries == null || entryIndex < 0 || entryIndex >= entries.Length) return null;
            ObjectPool pool = entries[entryIndex].pool;
            if (pool == null) return null;
            SpawnedCount++;
            return pool.Get(new Vector3(x, 0f, 0f));
        }

        /// <summary>Chooses a random unlocked, weighted entry. Returns -1 if none exist.</summary>
        private int PickEntry(out ObstacleEntry chosen)
        {
            chosen = null;
            if (entries == null || entries.Length == 0) return -1;

            float normalized = difficulty != null ? difficulty.NormalizedDifficulty : 0f;

            _eligibleIndices.Clear();
            float totalWeight = 0f;

            for (int i = 0; i < entries.Length; i++)
            {
                ObstacleEntry entry = entries[i];
                if (entry.pool == null) continue;
                if (entry.unlockAt > normalized + 0.0001f) continue;
                if (entry.weight <= 0f) continue;

                _eligibleIndices.Add(i);
                totalWeight += entry.weight;
            }

            if (_eligibleIndices.Count == 0 || totalWeight <= 0f) return -1;

            float roll = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < _eligibleIndices.Count; i++)
            {
                int index = _eligibleIndices[i];
                roll -= entries[index].weight;
                if (roll <= 0f)
                {
                    chosen = entries[index];
                    return index;
                }
            }

            // Floating point safety net: return the last eligible entry.
            int fallback = _eligibleIndices[_eligibleIndices.Count - 1];
            chosen = entries[fallback];
            return fallback;
        }

        private float GetCameraRightEdge()
        {
            if (_camera == null) return 12f;
            return cameraTransform.position.x + _camera.orthographicSize * _camera.aspect;
        }
    }
}
