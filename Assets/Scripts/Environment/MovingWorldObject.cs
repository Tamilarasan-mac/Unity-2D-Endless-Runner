using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Shared behaviour for pooled world objects that travel left with the level
    /// (obstacles and coins). Movement uses a kinematic Rigidbody2D and MovePosition
    /// in FixedUpdate so trigger collisions stay reliable at high speeds.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MovingWorldObject : MonoBehaviour
    {
        [Tooltip("1 = moves with the ground. Use values below 1 for slower, decorative objects.")]
        [SerializeField] private float speedMultiplier = 1f;

        [Tooltip("Despawn once the object is this far behind the camera's left edge.")]
        [SerializeField] private float despawnPadding = 4f;

        private Rigidbody2D _rigidbody;
        private PooledObject _pooledObject;
        private Camera _camera;
        private Transform _cameraTransform;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _pooledObject = GetComponent<PooledObject>();
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;

            // Cache the main camera once to avoid Find calls while spawning.
            if (Camera.main != null)
            {
                _camera = Camera.main;
                _cameraTransform = _camera.transform;
            }
        }

        private void FixedUpdate()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.IsPlaying) return;

            float move = gameManager.CurrentSpeed * speedMultiplier * Time.fixedDeltaTime;
            _rigidbody.MovePosition(_rigidbody.position + Vector2.left * move);

            if (_camera == null) return;

            float halfWidth = _camera.orthographicSize * _camera.aspect;
            float despawnX = _cameraTransform.position.x - halfWidth - despawnPadding;

            if (_rigidbody.position.x < despawnX)
            {
                if (_pooledObject != null)
                {
                    _pooledObject.Despawn();
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
