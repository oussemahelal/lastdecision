using LastDecision.Core;
using LastDecision.Scripts.Core;
using LastDecision.Scripts.UI;
using UnityEngine;

namespace LastDecision.Gameplay
{
    public sealed class WorldInteractable : MonoBehaviour
    {
        [SerializeField] private string label = "Decision";
        [SerializeField] private string eventId = "morning";

        private float baseY;
        private Renderer objectRenderer;
        private Collider objectCollider;

        private void Awake()
        {
            objectRenderer = GetComponent<Renderer>();
            objectCollider = GetComponent<Collider>();
        }

        private void Start()
        {
            baseY = transform.position.y;
            RefreshAvailability();
        }

        private void Update()
        {
            if (!IsAvailable())
                return;

            transform.position = new Vector3(
                transform.position.x,
                baseY + Mathf.Sin(Time.time * 2f) * 0.04f,
                transform.position.z
            );

            transform.Rotate(Vector3.up, 20f * Time.deltaTime);
        }

        private bool IsAvailable()
        {
            return GameManager.Instance != null &&
                   GameManager.Instance.CurrentEventId == eventId;
        }

        public void RefreshAvailability()
        {
            bool available = IsAvailable();

            Debug.Log(
                $"REFRESH → {label} | eventId={eventId} | " +
                $"current={GameManager.Instance?.CurrentEventId} | " +
                $"available={available} | renderer={objectRenderer != null} | " +
                $"collider={objectCollider != null}"
            );

            if (objectRenderer != null)
                objectRenderer.enabled = available;

            if (objectCollider != null)
                objectCollider.enabled = available;
        }

        public void Interact()
        {
            if (!IsAvailable())
                return;

            if (GameDatabase.Instance == null)
            {
                Debug.LogError("GameDatabase.Instance is NULL");
                return;
            }

            DecisionEvent decision = GameDatabase.Instance.Get(eventId);

            if (decision == null)
            {
                Debug.LogError($"Decision event not found: {eventId}");
                return;
            }

            Debug.Log($"INTERACTED: {label} → {eventId}");

            DecisionUI.Instance?.ShowEvent(decision);
        }
    }
}