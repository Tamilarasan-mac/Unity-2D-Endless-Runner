using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Base class for scene-wide manager singletons.
    /// The first instance that awakes becomes <see cref="Instance"/>; any duplicate
    /// is destroyed so there is always exactly one manager of each type.
    /// </summary>
    /// <typeparam name="T">Concrete manager type.</typeparam>
    public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
    {
        /// <summary>Global access point. Null before Awake or after the object is destroyed.</summary>
        public static T Instance { get; private set; }

        /// <summary>When true the manager survives scene loads (DontDestroyOnLoad).</summary>
        [SerializeField] private bool persistAcrossScenes = false;

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // A second copy exists (for example after reloading the scene).
                Destroy(gameObject);
                return;
            }

            Instance = (T)this;

            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            OnSingletonAwake();
        }

        /// <summary>Hook for derived managers to cache references after Instance is assigned.</summary>
        protected virtual void OnSingletonAwake() { }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }

    /// <summary>Small helpers around Unity version differences.</summary>
    public static class SceneUtils
    {
        /// <summary>
        /// Finds the first object of type T in the active scene.
        /// Uses the modern API on Unity 2023+/Unity 6 and the legacy API on older versions.
        /// </summary>
        public static T Find<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }
    }
}
