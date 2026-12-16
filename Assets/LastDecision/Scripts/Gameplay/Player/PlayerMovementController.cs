using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// Camera-relative walking and running on a <see cref="CharacterController"/>, with gravity,
    /// ground snapping and smooth turning. Slopes and steps use the controller's slope limit and step offset.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputController))]
    [DisallowMultipleComponent]
    public sealed class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfigSO config;
        [SerializeField, Tooltip("Movement is relative to this camera's view. Usually the Cinemachine brain camera.")]
        private Transform cameraTransform;

        private CharacterController controller;
        private PlayerInputController input;
        private Vector3 horizontalVelocity;
        private float verticalSpeed;

        /// <summary>Current horizontal speed in m/s, for animation and footsteps.</summary>
        public float Speed => horizontalVelocity.magnitude;
        public bool IsGrounded => controller.isGrounded;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputController>();

            if (config == null)
            {
                Debug.LogError($"PlayerMovementController '{name}': movement config is not assigned.", this);
                enabled = false;
            }
            else if (cameraTransform == null)
            {
                Debug.LogWarning($"PlayerMovementController '{name}': no camera assigned; moving in world space.", this);
            }
        }

        private void OnDisable()
        {
            horizontalVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 desiredDirection = GetDesiredDirection(input.Move);
            float targetSpeed = input.IsSprinting ? config.runSpeed : config.walkSpeed;
            Vector3 targetVelocity = desiredDirection * targetSpeed;

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, config.acceleration * deltaTime);

            if (desiredDirection.sqrMagnitude > 0f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                float t = 1f - Mathf.Exp(-config.rotationSharpness * deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
            }

            if (controller.isGrounded && verticalSpeed < 0f)
                verticalSpeed = config.groundedVerticalSpeed;
            else
                verticalSpeed = Mathf.Max(verticalSpeed + config.gravity * deltaTime, -config.maxFallSpeed);

            controller.Move((horizontalVelocity + Vector3.up * verticalSpeed) * deltaTime);
        }

        /// <summary>World-space direction scaled by stick tilt (0..1), flattened onto the ground plane.</summary>
        private Vector3 GetDesiredDirection(Vector2 moveInput)
        {
            if (moveInput.sqrMagnitude < config.inputDeadZone * config.inputDeadZone)
                return Vector3.zero;

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.0001f)
                    forward = Vector3.ProjectOnPlane(cameraTransform.up, Vector3.up);
                forward.Normalize();
                right = Vector3.Cross(Vector3.up, forward);
            }

            return Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        }
    }
}
