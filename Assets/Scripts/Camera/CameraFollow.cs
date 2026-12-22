using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Smoothly follows a target with an offset and a rectangular dead zone.
    /// The dead zone lets the camera sit still while the player makes small
    /// movements (like a jump), avoiding distracting vertical bobbing.
    /// Optionally applies a <see cref="CameraShake"/> offset on top.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform to follow (normally the Player).")]
        [SerializeField] private Transform target;

        [Tooltip("World-space offset from the target. X keeps the player left of centre.")]
        [SerializeField] private Vector2 offset = new Vector2(3.5f, 1.5f);

        [Tooltip("Size of the still area around the desired point. Widen Y to ignore jumps.")]
        [SerializeField] private Vector2 deadZone = new Vector2(0.2f, 0.9f);

        [Tooltip("Approximate time it takes to catch up. Smaller = snappier.")]
        [Min(0.01f)]
        [SerializeField] private float smoothTime = 0.14f;

        [Tooltip("Maximum follow speed in units per second (0 = unlimited).")]
        [SerializeField] private float maxSpeed = 40f;

        [Header("References")]
        [Tooltip("Optional shaker applied on top of the follow position.")]
        [SerializeField] private CameraShake cameraShake;

        private Vector3 _anchor;       // The dead-zone centre in world space.
        private Vector3 _velocity;     // SmoothDamp velocity (internal).
        private float _fixedZ;

        /// <summary>The camera position before shake is applied.</summary>
        public Vector3 BasePosition => _anchor;

        private void Awake()
        {
            _fixedZ = transform.position.z;
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target != null)
            {
                GameManager gameManager = GameManager.Instance;

                // Only chase the target while the run is active. During pause, death and
                // game over the camera holds its position (shake still decays below).
                if (gameManager == null || gameManager.State == GameState.Playing)
                {
                    Vector3 targetPoint = target.position + (Vector3)offset;
                    targetPoint.z = _fixedZ;

                    // Move the dead-zone anchor only when the target leaves the zone.
                    Vector3 desired = _anchor;
                    if (targetPoint.x > _anchor.x + deadZone.x) desired.x = targetPoint.x - deadZone.x;
                    else if (targetPoint.x < _anchor.x - deadZone.x) desired.x = targetPoint.x + deadZone.x;

                    if (targetPoint.y > _anchor.y + deadZone.y) desired.y = targetPoint.y - deadZone.y;
                    else if (targetPoint.y < _anchor.y - deadZone.y) desired.y = targetPoint.y + deadZone.y;

                    _anchor = Vector3.SmoothDamp(_anchor, desired, ref _velocity, smoothTime, maxSpeed, Time.deltaTime);
                    _anchor.z = _fixedZ;
                }
            }

            Vector3 shakeOffset = cameraShake != null ? cameraShake.Offset : Vector3.zero;
            transform.position = _anchor + shakeOffset;

            if (cameraShake != null)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, cameraShake.Roll);
            }
        }

        /// <summary>Jumps straight to the desired position (used on start and restart).</summary>
        public void SnapToTarget()
        {
            if (target == null) return;

            _anchor = target.position + (Vector3)offset;
            _anchor.z = _fixedZ;
            _velocity = Vector3.zero;
            transform.position = _anchor;
            transform.rotation = Quaternion.identity;

            if (cameraShake != null)
            {
                cameraShake.ResetShake();
            }
        }
    }
}
