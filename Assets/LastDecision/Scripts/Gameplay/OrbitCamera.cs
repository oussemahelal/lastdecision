using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// Third-person orbit camera. Keeps a clear line of sight to the player by pulling in
    /// in front of any geometry between the player and the desired camera position.
    /// </summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 7f;
        [SerializeField] private float height = 3.2f;
        [SerializeField] private float sensitivity = 3f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 55f;

        [Header("Framing")]
        [SerializeField, Tooltip("Height above the target's origin that the camera looks at and checks line of sight from.")]
        private float pivotHeight = 1.2f;
        [SerializeField, Tooltip("How quickly the camera catches up with its target position. Higher is snappier.")]
        private float followSharpness = 10f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Tooltip("Radius of the camera's collision probe; keeps the near plane out of walls.")]
        private float collisionRadius = 0.3f;
        [SerializeField, Tooltip("The camera never gets closer to the pivot than this.")]
        private float minDistance = 0.5f;

        private float yaw;
        private float pitch = 18f;

        public void SetTarget(Transform value) => target = value;

        private void Start()
        {
            if (target == null)
            {
                Debug.LogError("OrbitCamera: no target assigned.", this);
                enabled = false;
                return;
            }

            yaw = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (GameRoot.IsGameplayActive && Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = target.position + rotation * new Vector3(0f, 0f, -distance) + Vector3.up * height;

            // Exponential smoothing: the same feel at any frame rate.
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            Vector3 smoothed = Vector3.Lerp(transform.position, desired, blend);

            // Collision is resolved after smoothing so the camera snaps in front of obstacles instead of drifting through them.
            transform.position = ResolveCollision(pivot, smoothed);
            transform.LookAt(pivot);
        }

        private Vector3 ResolveCollision(Vector3 pivot, Vector3 cameraPosition)
        {
            Vector3 offset = cameraPosition - pivot;
            float length = offset.magnitude;
            if (length <= minDistance)
                return cameraPosition;

            Vector3 direction = offset / length;
            // The cast starts inside the player's own collider, which Unity ignores for casts that begin overlapping it.
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit, length, collisionMask, QueryTriggerInteraction.Ignore))
                return pivot + direction * Mathf.Max(hit.distance, minDistance);

            return cameraPosition;
        }
    }
}
