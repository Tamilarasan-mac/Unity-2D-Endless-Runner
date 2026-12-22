using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Keeps a soft blob shadow on the ground under the player. The shadow stays at
    /// ground level while the player jumps, shrinking and fading with height so
    /// jumps read clearly.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class PlayerShadow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Player transform to follow on the X axis.")]
        [SerializeField] private Transform target;

        [Tooltip("Height of the player's feet above its root position.")]
        [SerializeField] private float feetOffset = 0f;

        [Tooltip("World Y of the ground surface.")]
        [SerializeField] private float groundY = 0.03f;

        [Header("Scaling")]
        [Tooltip("Height above the ground at which the shadow is fully faded.")]
        [SerializeField] private float fadeHeight = 4.5f;

        [Tooltip("Horizontal scale multiplier when the player is at max jump height.")]
        [Range(0f, 1f)]
        [SerializeField] private float minScale = 0.55f;

        [Tooltip("Alpha multiplier when the player is at max jump height.")]
        [Range(0f, 1f)]
        [SerializeField] private float minAlpha = 0.2f;

        private SpriteRenderer _renderer;
        private float _baseScale = 1f;
        private float _baseAlpha = 0.4f;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _baseScale = transform.localScale.x;
                _baseAlpha = _renderer.color.a;
            }
        }

        private void OnEnable()
        {
            Snap();
        }

        private void LateUpdate()
        {
            Snap();
        }

        /// <summary>Places the shadow directly under the target at ground level.</summary>
        public void Snap()
        {
            if (target == null) return;

            float height = Mathf.Max(0f, target.position.y + feetOffset - groundY);
            float t = fadeHeight > 0f ? Mathf.Clamp01(height / fadeHeight) : 0f;

            transform.position = new Vector3(target.position.x, groundY, 0f);
            transform.rotation = Quaternion.identity;

            float scale = _baseScale * Mathf.Lerp(1f, minScale, t);
            transform.localScale = new Vector3(scale, scale, 1f);

            if (_renderer != null)
            {
                Color color = _renderer.color;
                color.a = _baseAlpha * Mathf.Lerp(1f, minAlpha, t);
                _renderer.color = color;
            }
        }
    }
}
