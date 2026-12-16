using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -20f;
        private CharacterController controller;
        private Transform cameraTransform;
        private float verticalVelocity;

        private void Awake() => controller = GetComponent<CharacterController>();

        private void Start()
        {
            cameraTransform = Camera.main != null ? Camera.main.transform : null;
        }

        private void Update()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            Vector3 input = Vector3.zero;
            if (GameRoot.IsGameplayActive)
                input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            input = Vector3.ClampMagnitude(input, 1f);

            Vector3 forward = cameraTransform ? Vector3.Scale(cameraTransform.forward, new Vector3(1,0,1)).normalized : Vector3.forward;
            Vector3 right = cameraTransform ? cameraTransform.right : Vector3.right;
            Vector3 move = (forward * input.z + right * input.x);
            if (move.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), rotationSpeed * Time.deltaTime);
            }

            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((move * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
    }
}
