using LastDecision.Core;
using UnityEngine;

namespace LastDecision.UI
{
    /// <summary>
    /// Shows the touch controls (move stick, look zone, interact button) only while the player is in control.
    /// Hiding the controls also releases any finger held on them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplayHud : MonoBehaviour
    {
        [SerializeField, Tooltip("Parent of the touch controls. Must be a child of this object.")]
        private GameObject controlsRoot;

        private GameStateMachine state;

        private void Awake()
        {
            if (controlsRoot == null || controlsRoot == gameObject)
                Debug.LogError($"GameplayHud '{name}': controls root must be a child object.", this);
        }

        private void OnEnable()
        {
            if (GameRoot.Instance == null)
            {
                Debug.LogError($"GameplayHud '{name}': GameRoot is missing. Start the game from the Boot scene.", this);
                return;
            }

            state = GameRoot.Instance.State;
            state.StateChanged += OnStateChanged;
            Refresh(state.Current);
        }

        private void OnDisable()
        {
            if (state != null)
                state.StateChanged -= OnStateChanged;

            state = null;
        }

        private void OnStateChanged(GameState previous, GameState next) => Refresh(next);

        private void Refresh(GameState current)
        {
            if (controlsRoot != null && controlsRoot != gameObject)
                controlsRoot.SetActive(current == GameState.Playing);
        }
    }
}
