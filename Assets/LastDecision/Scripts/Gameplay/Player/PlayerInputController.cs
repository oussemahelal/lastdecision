using System;
using LastDecision.Controls;
using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// Reads the player's gameplay input from <see cref="InputService"/> and exposes it to the
    /// movement and interaction components. Values are zero whenever gameplay input is disabled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInputController : MonoBehaviour
    {
        private InputService input;

        /// <summary>Raised from Update when the interact button was pressed this frame during gameplay.</summary>
        public event Action InteractPressed;

        public Vector2 Move => input != null ? Vector2.ClampMagnitude(input.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool IsSprinting => input != null && input.Sprint.IsPressed();

        private void OnEnable()
        {
            input = GameRoot.Instance != null ? GameRoot.Instance.Input : null;
            if (input == null)
                Debug.LogError($"PlayerInputController '{name}': GameRoot input is missing. Start the game from the Boot scene.", this);
        }

        private void OnDisable() => input = null;

        // Polled rather than subscribed to 'performed': an interaction changes the game state, which disables the
        // gameplay action map, and doing that from inside the Input System's own event processing corrupts its
        // state-monitor iteration (seen with the on-screen button's virtual gamepad).
        private void Update()
        {
            if (input != null && input.Interact.WasPressedThisFrame())
                InteractPressed?.Invoke();
        }
    }
}
