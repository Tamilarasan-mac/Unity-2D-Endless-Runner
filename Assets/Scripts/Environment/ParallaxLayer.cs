using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Moves a row of background tiles to create an endless parallax layer.
    /// Each layer has its own speed multiplier: distant layers move slowly,
    /// close layers move quickly, which creates a sense of depth.
    ///
    /// Tiles are recycled to the right end once they leave the view, so the
    /// background can scroll forever without creating new objects.
    /// </summary>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Main camera transform.")]
        [SerializeField] private Transform cameraTransform;

        [Tooltip("Tiles belonging to this layer, laid out left to right.")]
        [SerializeField] private Transform[] tiles;

        [Header("Settings")]
        [Tooltip("0 = static (sky), 1 = moves at full world speed.")]
        [Range(0f, 1.5f)]
        [SerializeField] private float speedMultiplier = 0.25f;

        [Tooltip("Width of a single tile in world units.")]
        [SerializeField] private float tileWidth = 32f;

        [Tooltip("Extra distance behind the camera's left edge before a tile is recycled.")]
        [SerializeField] private float recycleMargin = 2f;

        private Vector3[] _initialPositions;
        private Camera _camera;

        private void Awake()
        {
            if (cameraTransform != null) _camera = cameraTransform.GetComponent<Camera>();

            _initialPositions = new Vector3[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                _initialPositions[i] = tiles[i].position;
            }
        }

        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.IsPlaying) return;

            float delta = gameManager.CurrentSpeed * speedMultiplier * Time.deltaTime;

            // Tiles use a bottom-left pivot, so position.x is their left edge. A tile
            // is recycled once its right edge has fully left the view. With enough
            // tiles to cover the view plus one spare tile this is seamless.
            float recycleX = GetCameraLeftEdge() - recycleMargin;
            float totalWidth = tileWidth * tiles.Length;

            for (int i = 0; i < tiles.Length; i++)
            {
                Transform tile = tiles[i];
                Vector3 position = tile.position;
                position.x -= delta;

                // Recycle to the right once completely off screen.
                if (position.x + tileWidth < recycleX)
                {
                    position.x += totalWidth;
                }

                tile.position = position;
            }
        }

        /// <summary>Restores the authored tile positions.</summary>
        public void ResetLayer()
        {
            if (_initialPositions == null) return;
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].position = _initialPositions[i];
            }
        }

        private float GetCameraLeftEdge()
        {
            if (_camera == null) return -10f;
            return cameraTransform.position.x - _camera.orthographicSize * _camera.aspect;
        }
    }
}
