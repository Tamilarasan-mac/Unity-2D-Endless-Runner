using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Thin wrapper around the Player Animator. Keeps parameter names as cached hashes
    /// (faster than strings and zero allocations) and exposes simple methods so
    /// <see cref="PlayerController"/> never has to know about Animator internals.
    ///
    /// Animator parameters:
    ///  - Speed (float): 0 = idle, 1 = running
    ///  - Grounded (bool)
    ///  - VerticalSpeed (float): positive while rising, negative while falling
    ///  - Die (trigger)
    ///  - DoubleJump (trigger)
    /// </summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int DieHash = Animator.StringToHash("Die");
        private static readonly int DoubleJumpHash = Animator.StringToHash("DoubleJump");

        [SerializeField] private Animator animator;

        private void Reset()
        {
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
        }

        /// <summary>Updates the locomotion parameters every physics step.</summary>
        public void SetLocomotion(bool grounded, float verticalSpeed, bool running)
        {
            if (animator == null) return;
            animator.SetBool(GroundedHash, grounded);
            animator.SetFloat(VerticalSpeedHash, verticalSpeed);
            animator.SetFloat(SpeedHash, running ? 1f : 0f);
        }

        /// <summary>Plays the death animation.</summary>
        public void PlayDeath()
        {
            if (animator == null) return;
            animator.SetTrigger(DieHash);
        }

        /// <summary>Plays the brief double-jump animation.</summary>
        public void PlayDoubleJump()
        {
            if (animator == null) return;
            animator.SetTrigger(DoubleJumpHash);
        }

        /// <summary>Resets the Animator to its default state (Idle) without reactivating it.</summary>
        public void ResetAnimator()
        {
            if (animator == null) return;
            animator.Rebind();
            animator.Update(0f);
        }
    }
}
