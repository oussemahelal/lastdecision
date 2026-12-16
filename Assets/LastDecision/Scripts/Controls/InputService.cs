using System;
using LastDecision.Core;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace LastDecision.Controls
{
    /// <summary>
    /// Owns the game's input actions. The Gameplay map is enabled only while the game is
    /// <see cref="GameState.Playing"/>, so movement, look and interaction cannot fire during
    /// decisions, loading or any other state.
    /// </summary>
    public sealed class InputService : IDisposable
    {
        public const string GameplayMapName = "Gameplay";

        private readonly GameStateMachine state;
        private readonly InputActionAsset actions;
        private readonly InputActionMap gameplay;

        public InputService(InputActionAsset actions, GameStateMachine state)
        {
            if (actions == null)
                throw new ArgumentNullException(nameof(actions));

            this.state = state ?? throw new ArgumentNullException(nameof(state));
            // Work on a private copy: enabling actions stores runtime state (bound devices, phases) on the asset,
            // which must not leak into the shared project asset or outlive this service.
            this.actions = Object.Instantiate(actions);
            gameplay = this.actions.FindActionMap(GameplayMapName, throwIfNotFound: true);
            Move = gameplay.FindAction("Move", throwIfNotFound: true);
            Look = gameplay.FindAction("Look", throwIfNotFound: true);
            Sprint = gameplay.FindAction("Sprint", throwIfNotFound: true);
            Interact = gameplay.FindAction("Interact", throwIfNotFound: true);

            state.StateChanged += OnStateChanged;
            ApplyState(state.Current);
        }

        /// <summary>Vector2 in [-1, 1]: keyboard, gamepad or the on-screen stick.</summary>
        public InputAction Move { get; }

        /// <summary>Vector2 pointer delta in pixels (mouse drag with the right button held).</summary>
        public InputAction Look { get; }

        public InputAction Sprint { get; }
        public InputAction Interact { get; }

        public bool IsGameplayEnabled => gameplay.enabled;

        public void Dispose()
        {
            state.StateChanged -= OnStateChanged;
            if (actions == null)
                return;

            gameplay.Disable();
            Object.Destroy(actions);
        }

        private void OnStateChanged(GameState previous, GameState next) => ApplyState(next);

        private void ApplyState(GameState current)
        {
            if (current == GameState.Playing)
                gameplay.Enable();
            else
                gameplay.Disable();
        }
    }
}
