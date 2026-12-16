using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// Opens the nearest available interactable within range when the player presses interact
    /// (E key, gamepad south button or the on-screen button).
    /// </summary>
    [RequireComponent(typeof(PlayerInputController))]
    [DisallowMultipleComponent]
    public sealed class InteractionSystem : MonoBehaviour
    {
        private const int MaxCandidates = 8;

        [SerializeField] private float radius = 2.2f;
        [SerializeField, Tooltip("Height above the player's feet the search is centred on.")]
        private float searchHeight = 0.9f;
        [SerializeField] private LayerMask interactableMask = ~0;

        private readonly Collider[] hits = new Collider[MaxCandidates];
        private PlayerInputController input;

        private void Awake() => input = GetComponent<PlayerInputController>();

        private void OnEnable() => input.InteractPressed += OnInteractPressed;

        private void OnDisable() => input.InteractPressed -= OnInteractPressed;

        private void OnInteractPressed() => TryInteract();

        /// <returns>True if an interaction started.</returns>
        public bool TryInteract()
        {
            Vector3 center = transform.position + Vector3.up * searchHeight;
            int count = Physics.OverlapSphereNonAlloc(center, radius, hits, interactableMask, QueryTriggerInteraction.Collide);

            WorldInteractable nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = hits[i].GetComponentInParent<WorldInteractable>();
                hits[i] = null;
                if (candidate == null || !candidate.IsAvailable)
                    continue;

                float distance = (candidate.transform.position - center).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest != null && nearest.Interact();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * searchHeight, radius);
        }
    }
}
