using UnityEngine;

namespace LastDecision.Gameplay
{
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "LastDecision/Player Movement Config")]
    public sealed class PlayerMovementConfigSO : ScriptableObject
    {
        [Header("Speed (m/s)")]
        [Min(0f)] public float walkSpeed = 3.5f;
        [Min(0f)] public float runSpeed = 6f;
        [Tooltip("How fast the horizontal speed reaches its target (m/s per second).")]
        [Min(0.01f)] public float acceleration = 20f;

        [Header("Turning")]
        [Tooltip("Higher turns the character to face its movement direction faster.")]
        [Min(0.01f)] public float rotationSharpness = 12f;
        [Tooltip("Stick input smaller than this is ignored.")]
        [Range(0f, 0.5f)] public float inputDeadZone = 0.1f;

        [Header("Gravity")]
        public float gravity = -20f;
        [Tooltip("Downward speed kept while grounded so the controller stays on slopes and steps down cleanly.")]
        public float groundedVerticalSpeed = -2f;
        [Min(0f)] public float maxFallSpeed = 30f;
    }
}
