using System.Collections.Generic;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>
    /// A story decision: a situation and the options the player can pick.
    /// Read-only at runtime; progress lives in <see cref="StoryService"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "DecisionEvent", menuName = "LastDecision/Decision Event")]
    public sealed class DecisionEventSO : ScriptableObject
    {
        [SerializeField, Tooltip("Stable identifier stored in save files. Do not change after release.")]
        private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea(3, 8)] private string situation;
        [SerializeField] private string location;
        [SerializeField] private DecisionOption[] options = System.Array.Empty<DecisionOption>();

        public string Id => id;
        public string Title => title;
        public string Situation => situation;
        public string Location => location;
        public IReadOnlyList<DecisionOption> Options => options;

        public bool Contains(DecisionOption option)
        {
            foreach (DecisionOption candidate in options)
            {
                if (candidate == option)
                    return true;
            }

            return false;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Decision event '{name}' has no id; it cannot be saved or restored.", this);

            if (options == null || options.Length == 0)
                Debug.LogWarning($"Decision event '{name}' has no options.", this);
        }
    }
}
