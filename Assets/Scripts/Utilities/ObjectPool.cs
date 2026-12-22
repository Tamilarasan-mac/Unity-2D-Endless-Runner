using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// A lightweight, allocation-free object pool for <see cref="PooledObject"/> prefabs.
    /// Instead of Instantiate/Destroy during gameplay (which causes garbage collection
    /// spikes on mobile), instances are created once and recycled.
    /// </summary>
    public sealed class ObjectPool : MonoBehaviour
    {
        [Header("Pool Settings")]
        [Tooltip("Prefab that this pool recycles. It must contain a PooledObject component.")]
        [SerializeField] private PooledObject prefab;

        [Tooltip("How many instances are created before the game starts.")]
        [Min(0)]
        [SerializeField] private int initialSize = 8;

        [Tooltip("Maximum instances alive at once (active + inactive).")]
        [Min(1)]
        [SerializeField] private int maxSize = 40;

        // A stack (LIFO) means the object that was just released is the first one
        // handed out again, which keeps recently used instances hot in cache.
        private readonly Stack<PooledObject> _inactive = new Stack<PooledObject>();
        private readonly List<PooledObject> _active = new List<PooledObject>();

        /// <summary>How many objects are currently active in the world.</summary>
        public int ActiveCount => _active.Count;

        /// <summary>How many objects are waiting in the pool.</summary>
        public int InactiveCount => _inactive.Count;

        private void Awake()
        {
            Prewarm(initialSize);
        }

        /// <summary>
        /// Instantiates <paramref name="count"/> objects ahead of time. Doing this at
        /// scene load avoids instantiation hiccups during the first seconds of play.
        /// </summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_inactive.Count + _active.Count >= maxSize) break;

                PooledObject instance = CreateInstance();
                if (instance == null) break;
                _inactive.Push(instance);
            }
        }

        /// <summary>
        /// Takes an object from the pool, places it at the given position and activates it.
        /// Returns null if the pool reached its maximum size.
        /// </summary>
        public PooledObject Get(Vector3 position, Quaternion rotation)
        {
            PooledObject instance = null;

            // Skip any destroyed entries (defensive: e.g. if a pooled object was destroyed).
            while (_inactive.Count > 0 && instance == null)
            {
                PooledObject candidate = _inactive.Pop();
                if (candidate != null) instance = candidate;
            }

            if (instance == null)
            {
                if (_active.Count >= maxSize) return null;
                instance = CreateInstance();
                if (instance == null) return null;
            }

            instance.transform.SetPositionAndRotation(position, rotation);
            _active.Add(instance);
            instance.SpawnFromPool();
            return instance;
        }

        /// <summary>Convenience overload that spawns with no rotation.</summary>
        public PooledObject Get(Vector3 position)
        {
            return Get(position, Quaternion.identity);
        }

        /// <summary>Returns an active object to the pool. Called by PooledObject.Despawn().</summary>
        public void Release(PooledObject instance)
        {
            if (instance == null) return;
            if (!_active.Remove(instance)) return;

            instance.DespawnToPool();
            _inactive.Push(instance);
        }

        /// <summary>Recalls every active object. Used when restarting or returning to the menu.</summary>
        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                PooledObject instance = _active[i];
                _active.RemoveAt(i);
                if (instance == null) continue;
                instance.DespawnToPool();
                _inactive.Push(instance);
            }
        }

        private PooledObject CreateInstance()
        {
            if (prefab == null)
            {
                Debug.LogError($"[ObjectPool] '{name}' has no prefab assigned.", this);
                return null;
            }

            PooledObject instance = Instantiate(prefab, transform);
            instance.name = prefab.name;
            instance.BindToPool(this);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void OnDestroy()
        {
            // Nothing to clean up manually: children are destroyed with this GameObject.
            _inactive.Clear();
            _active.Clear();
        }
    }
}
