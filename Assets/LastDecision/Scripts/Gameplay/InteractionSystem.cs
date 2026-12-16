using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Gameplay
{
    public sealed class InteractionSystem : MonoBehaviour
    {
        [SerializeField] private float radius = 2.2f;
        [SerializeField] private LayerMask interactableMask = ~0;

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.E) || !GameRoot.IsGameplayActive)
                return;

            Collider[] hits = Physics.OverlapSphere(transform.position, radius, interactableMask);
            foreach (Collider hit in hits)
            {
                var interactable = hit.GetComponentInParent<WorldInteractable>();
                if (interactable != null && interactable.Interact())
                    return;
            }
        }
    }
}
