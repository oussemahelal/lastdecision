using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Gameplay
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 7f;
        [SerializeField] private float height = 3.2f;
        [SerializeField] private float sensitivity = 3f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 55f;
        private float yaw;
        private float pitch = 18f;

        public void SetTarget(Transform value) => target = value;

        private void Start()
        {
            if (target == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null) target = player.transform;
            }
            yaw = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (GameRoot.IsGameplayActive && Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 desired = target.position + rotation * new Vector3(0, 0, -distance) + Vector3.up * height;
            transform.position = Vector3.Lerp(transform.position, desired, 10f * Time.deltaTime);
            transform.LookAt(target.position + Vector3.up * 1.2f);
        }
    }
}
