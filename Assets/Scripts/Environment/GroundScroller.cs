using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Infinite ground made from a row of reusable chunks. Every frame each chunk
    /// slides left with the world speed; once a chunk leaves the camera's left side
    /// it is teleported to the right end of the row. Nothing is ever instantiated
    /// or destroyed, so there are no gaps and no garbage collection.
    ///
    /// The physical floor is a single static collider (a separate child object),
    /// so collision never jitters from moving colliders.
    /// </summary>
    public sealed class GroundScroller : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Camera used to calculate the left edge of the view.")]
        [SerializeField] private Transform cameraTransform;

        [Tooltip("Ground chunk transforms, ordered left to right.")]
        [SerializeField] private Transform[] chunks;

        [Header("Settings")]
        [Tooltip("Width of one ground chunk in world units (64 px / 16 PPU = 4).")]
        [SerializeField] private float chunkWidth = 4f;

        [Tooltip("Extra distance behind the camera before a chunk is recycled.")]
        [SerializeField] private float recycleMargin = 2f;

        private Vector3[] _initialPositions;
        private Camera _camera;

        private void Awake()
        {
            if (cameraTransform != null) _camera = cameraTransform.GetComponent<Camera>();

            // Remember the authored layout so a restart can restore it exactly.
            _initialPositions = new Vector3[chunks.Length];
            for (int i = 0; i < chunks.Length; i++)
            {
                _initialPositions[i] = chunks[i].position;
            }
        }

        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.IsPlaying) return;

            float speed = gameManager.CurrentSpeed;
            float delta = speed * Time.deltaTime;
            float leftEdge = GetCameraLeftEdge() - recycleMargin - chunkWidth;
            float totalWidth = chunkWidth * chunks.Length;

            for (int i = 0; i < chunks.Length; i++)
            {
                Transform chunk = chunks[i];

                // Move the chunk left with the world.
                Vector3 position = chunk.position;
                position.x -= delta;

                // Recycle: move it to the right end of the row when it is out of view.
                if (position.x + chunkWidth * 0.5f < leftEdge)
                {
                    position.x += totalWidth;
                }

                chunk.position = position;
            }
        }

        /// <summary>Restores all chunks to their starting positions.</summary>
        public void ResetGround()
        {
            if (_initialPositions == null) return;
            for (int i = 0; i < chunks.Length; i++)
            {
                chunks[i].position = _initialPositions[i];
            }
        }

        private float GetCameraLeftEdge()
        {
            if (_camera == null) return -10f;
            return cameraTransform.position.x - _camera.orthographicSize * _camera.aspect;
        }
    }
}
