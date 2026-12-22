using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Base class for anything that can be recycled by an <see cref="ObjectPool"/>.
    /// Subclasses override <see cref="OnSpawned"/> and <see cref="OnDespawned"/> to
    /// reset state instead of using Awake/OnDestroy repeatedly.
    /// </summary>
    public abstract class PooledObject : MonoBehaviour
    {
        /// <summary>The pool that owns this instance. Assigned automatically.</summary>
        public ObjectPool Pool { get; private set; }

        /// <summary>True while the object is active in the world.</summary>
        public bool IsSpawned { get; private set; }

        /// <summary>Called by the pool once when this instance is created.</summary>
        internal void BindToPool(ObjectPool pool)
        {
            Pool = pool;
            IsSpawned = false;
        }

        /// <summary>Called by the pool when the object is taken out for reuse.</summary>
        internal void SpawnFromPool()
        {
            IsSpawned = true;
            gameObject.SetActive(true);
            OnSpawned();
        }

        /// <summary>Called by the pool when the object is returned.</summary>
        internal void DespawnToPool()
        {
            if (!IsSpawned) return;
            IsSpawned = false;
            OnDespawned();
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Returns this object to its pool. If it was not created by a pool
        /// (for example, placed by hand in the scene) it is simply deactivated.
        /// </summary>
        public void Despawn()
        {
            if (Pool != null)
            {
                Pool.Release(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>Reset per-run state when taken from the pool.</summary>
        protected virtual void OnSpawned() { }

        /// <summary>Clean up when returned to the pool (stop particles, reset flags...).</summary>
        protected virtual void OnDespawned() { }
    }
}
