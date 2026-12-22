using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Controls the runner: auto-running state, jumping, double jump, coyote time,
    /// jump buffering, ground detection, dust feedback and death.
    ///
    /// The player does not move forward in world space. Instead the world scrolls
    /// towards the left (see <see cref="GroundScroller"/>, <see cref="MovingWorldObject"/>),
    /// which is the classic endless-runner approach and keeps the player on screen.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Jump Settings")]
        [Tooltip("Upward speed applied on the first jump.")]
        [SerializeField] private float jumpForce = 11.5f;

        [Tooltip("Upward speed applied on the second (air) jump.")]
        [SerializeField] private float doubleJumpForce = 9.5f;

        [Tooltip("Allow one extra jump while airborne.")]
        [SerializeField] private bool doubleJumpEnabled = true;

        [Tooltip("Gravity multiplier. Higher = snappier, heavier jumps.")]
        [SerializeField] private float gravityScale = 4f;

        [Tooltip("Maximum falling speed so the player never tunnels through the ground.")]
        [SerializeField] private float maxFallSpeed = 24f;

        [Header("Ground Detection")]
        [Tooltip("Small empty child placed at the player's feet.")]
        [SerializeField] private Transform groundCheck;

        [Tooltip("Radius of the ground overlap circle.")]
        [SerializeField] private float groundCheckRadius = 0.14f;

        [Tooltip("Which layers count as ground.")]
        [SerializeField] private LayerMask groundMask;

        [Tooltip("Grace period after leaving the ground where a jump is still allowed.")]
        [SerializeField] private float coyoteTime = 0.1f;

        [Tooltip("How early a jump press is remembered before landing.")]
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Safety")]
        [Tooltip("If the player falls below this Y position, the run ends.")]
        [SerializeField] private float fallDeathY = -8f;

        [Header("References")]
        [SerializeField] private PlayerAnimator playerAnimator;

        [Tooltip("Dust particle system played while running on the ground.")]
        [SerializeField] private ParticleSystem dustParticles;

        // Cached components and state.
        private Rigidbody2D _rigidbody;
        private CapsuleCollider2D _collider;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private float _initialGravityScale;

        private bool _isRunning;
        private bool _isGrounded;
        private bool _isDead;
        private bool _wasGrounded;
        private bool _dustPlaying;

        private int _jumpsUsed;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _lastAirVerticalSpeed;

        /// <summary>True once the player has collided with an obstacle.</summary>
        public bool IsDead => _isDead;

        /// <summary>True while standing on the ground layer.</summary>
        public bool IsGrounded => _isGrounded;

        /// <summary>True while the game is actively running.</summary>
        public bool IsRunning => _isRunning;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CapsuleCollider2D>();

            if (playerAnimator == null) playerAnimator = GetComponent<PlayerAnimator>();

            // Remember where the prefab was placed in the scene so we can reset cleanly.
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _initialGravityScale = gravityScale;

            _rigidbody.gravityScale = gravityScale;
        }

        private void Start()
        {
            if (InputService.Instance != null)
            {
                InputService.Instance.JumpRequested += OnJumpRequested;
            }
        }

        private void OnDestroy()
        {
            if (InputService.Instance != null)
            {
                InputService.Instance.JumpRequested -= OnJumpRequested;
            }
        }

        /// <summary>Starts or stops the running state (called by GameManager).</summary>
        public void SetRunning(bool running)
        {
            _isRunning = running;
        }

        /// <summary>Called by InputService whenever any device requests a jump.</summary>
        private void OnJumpRequested()
        {
            if (_isDead) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            // Buffer the press for a few frames so early presses still register on landing.
            _jumpBufferTimer = jumpBufferTime;
        }

        private void FixedUpdate()
        {
            if (_isDead)
            {
                // Once the Game Over screen is shown, stop the body so it cannot fall forever.
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.GameOver)
                {
                    _rigidbody.linearVelocity = Vector2.zero;
                    _rigidbody.simulated = false;
                }
                return;
            }

            float deltaTime = Time.fixedDeltaTime;

            // --- Timers ---------------------------------------------------------
            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= deltaTime;

            UpdateGroundState();

            if (_isGrounded)
            {
                // Landing resets the jump counter and refreshes coyote time.
                _coyoteTimer = coyoteTime;
                _jumpsUsed = 0;

                if (!_wasGrounded)
                {
                    HandleLanding();
                }
            }
            else
            {
                if (_coyoteTimer > 0f) _coyoteTimer -= deltaTime;
                _lastAirVerticalSpeed = _rigidbody.linearVelocity.y;
            }

            // --- Jump buffering --------------------------------------------------
            if (_jumpBufferTimer > 0f && _isRunning)
            {
                TryJump();
            }

            // --- Terminal velocity ----------------------------------------------
            Vector2 velocity = _rigidbody.linearVelocity;
            if (velocity.y < -maxFallSpeed)
            {
                velocity.y = -maxFallSpeed;
                _rigidbody.linearVelocity = velocity;
            }

            // --- Safety net (falling off the world) -----------------------------
            if (transform.position.y < fallDeathY)
            {
                Die();
            }

            // --- Animation & dust -----------------------------------------------
            playerAnimator.SetLocomotion(_isGrounded, _rigidbody.linearVelocity.y, _isRunning);
            UpdateDust();

            _wasGrounded = _isGrounded;
        }

        /// <summary>Checks for ground with a small overlap circle at the player's feet.</summary>
        private void UpdateGroundState()
        {
            if (groundCheck == null)
            {
                _isGrounded = false;
                return;
            }

            _isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundMask) != null;
        }

        /// <summary>Attempts a ground jump, otherwise an air jump if allowed.</summary>
        private void TryJump()
        {
            bool canGroundJump = _isGrounded || _coyoteTimer > 0f;

            if (canGroundJump)
            {
                PerformJump(jumpForce);
                _jumpsUsed = 1;
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                return;
            }

            if (doubleJumpEnabled && _jumpsUsed < 2)
            {
                PerformJump(doubleJumpForce);
                _jumpsUsed = 2;
                _jumpBufferTimer = 0f;
                playerAnimator.PlayDoubleJump();

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx(SfxId.DoubleJump);
                }
            }
        }

        private void PerformJump(float force)
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.y = force;
            _rigidbody.linearVelocity = velocity;

            _isGrounded = false;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx(SfxId.Jump);
            }

            // A small puff of dust sells the push-off.
            if (dustParticles != null)
            {
                dustParticles.Emit(4);
            }
        }

        /// <summary>Emits a landing puff and sound when hitting the ground hard.</summary>
        private void HandleLanding()
        {
            if (_lastAirVerticalSpeed > -4f) return;

            if (dustParticles != null)
            {
                dustParticles.Emit(8);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx(SfxId.Land, 0.6f);
            }

            _lastAirVerticalSpeed = 0f;
        }

        private void UpdateDust()
        {
            bool shouldPlay = _isRunning && _isGrounded && !_isDead && dustParticles != null;
            if (shouldPlay == _dustPlaying) return;

            _dustPlaying = shouldPlay;

            if (dustParticles == null) return;

            if (shouldPlay)
            {
                dustParticles.Play();
            }
            else
            {
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        /// <summary>
        /// Kills the player: stops input, starts the death animation and lets
        /// GameManager orchestrate the game-over flow. Safe to call multiple times.
        /// </summary>
        public void Die()
        {
            if (_isDead) return;
            _isDead = true;
            _isRunning = false;

            // Disable collisions so a second obstacle cannot re-trigger death.
            if (_collider != null) _collider.enabled = false;

            // A small hop backwards/upwards reads as a hit before the body drops away.
            _rigidbody.gravityScale = 2.5f;
            _rigidbody.linearVelocity = new Vector2(-1.5f, 8f);

            playerAnimator.PlayDeath();

            if (dustParticles != null)
            {
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _dustPlaying = false;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandlePlayerDeath(this);
            }
        }

        /// <summary>Restores the player to its starting state for a new run.</summary>
        public void ResetPlayer()
        {
            _isDead = false;
            _isRunning = false;
            _isGrounded = false;
            _wasGrounded = false;
            _jumpsUsed = 0;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _lastAirVerticalSpeed = 0f;

            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);

            _rigidbody.simulated = true;
            _rigidbody.gravityScale = _initialGravityScale;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;

            if (_collider != null) _collider.enabled = true;

            if (dustParticles != null)
            {
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _dustPlaying = false;
            }

            playerAnimator.ResetAnimator();
            playerAnimator.SetLocomotion(false, 0f, false);
        }

        private void OnDrawGizmosSelected()
        {
            // Visualise the ground check in the Scene view for easy tuning.
            if (groundCheck == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
