using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace EndlessRunner
{
    /// <summary>
    /// Centralises all gameplay input. It reads the new Input System devices directly
    /// (keyboard, mouse, touchscreen and gamepad), so no action asset wiring is needed.
    ///
    /// Controls:
    ///  - Keyboard: Space / W / Up Arrow = jump, Esc / P = pause
    ///  - Mouse: Left click = jump
    ///  - Touch: Tap anywhere on the game (not on a UI button) = jump
    ///  - Gamepad: South button (A / Cross) = jump, Start = pause
    ///
    /// Other scripts subscribe to <see cref="JumpRequested"/> and <see cref="PauseRequested"/>.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class InputService : Singleton<InputService>
    {
        /// <summary>Raised when the player asks to jump (any device).</summary>
        public event Action JumpRequested;

        /// <summary>Raised when the player asks to pause or unpause.</summary>
        public event Action PauseRequested;

        /// <summary>
        /// Set to false while a full-screen menu is open if you want to ignore
        /// accidental taps. PlayerController already ignores jumps when not playing.
        /// </summary>
        public bool GameplayInputEnabled { get; set; } = true;

        private void Update()
        {
            ReadKeyboard();
            ReadGamepad();
            ReadMouseAndTouch();
        }

        /// <summary>Lets UI buttons (the on-screen Jump button) trigger the same jump flow.</summary>
        public void RequestJump()
        {
            JumpRequested?.Invoke();
        }

        /// <summary>Lets UI buttons (the Pause button) trigger the same pause flow.</summary>
        public void RequestPause()
        {
            PauseRequested?.Invoke();
        }

        private void ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool jumpPressed =
                keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame;

            if (jumpPressed) RequestJump();

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                RequestPause();
            }
        }

        private void ReadGamepad()
        {
            Gamepad gamepad = Gamepad.current;
            if (gamepad == null) return;

            if (gamepad.buttonSouth.wasPressedThisFrame) RequestJump();
            if (gamepad.startButton.wasPressedThisFrame) RequestPause();
        }

        private void ReadMouseAndTouch()
        {
            if (!GameplayInputEnabled) return;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                // Clicking a UI button must not also make the player jump.
                if (!IsPointerOverUI(-1)) RequestJump();
            }

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) return;

            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (!touch.press.wasPressedThisFrame) continue;

                int touchId = touch.touchId.ReadValue();
                if (IsPointerOverUI(touchId)) continue;

                RequestJump();
            }
        }

        /// <summary>
        /// Returns true when the pointer is over a UI element. The EventSystem needs
        /// the InputSystemUIInputModule to provide this information.
        /// </summary>
        private static bool IsPointerOverUI(int pointerId)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;
            return eventSystem.IsPointerOverGameObject(pointerId);
        }
    }
}
