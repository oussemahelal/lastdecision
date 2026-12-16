using UnityEngine;

namespace LastDecision.Gameplay
{
    public sealed class WorldEventController : MonoBehaviour
    {
        public static WorldEventController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            Refresh();
        }

        public void Refresh()
        {
            var interactables = FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include);

            foreach (var interactable in interactables)
            {
                interactable.RefreshAvailability();
            }
        }
    }
}