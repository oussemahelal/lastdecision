using System.Collections.Generic;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>Story content and rules: the starting state and every decision event that can be restored from a save.</summary>
    [CreateAssetMenu(fileName = "StoryConfig", menuName = "LastDecision/Story Config")]
    public sealed class StoryConfigSO : ScriptableObject
    {
        [SerializeField] private DecisionEventSO startEvent;
        [SerializeField, Tooltip("Every event reachable in the story. Used to restore the current event from a save.")]
        private DecisionEventSO[] events = System.Array.Empty<DecisionEventSO>();
        [SerializeField] private PlayerState startingStats = new();
        [SerializeField, Range(PlayerState.StatMin, PlayerState.StatMax)]
        private int minimumEnergyOnNewDay = 20;

        public DecisionEventSO StartEvent => startEvent;
        public IReadOnlyList<DecisionEventSO> Events => events;
        public PlayerState StartingStats => startingStats;
        public int MinimumEnergyOnNewDay => minimumEnergyOnNewDay;

        public bool TryGetEvent(string eventId, out DecisionEventSO decisionEvent)
        {
            if (!string.IsNullOrEmpty(eventId))
            {
                foreach (DecisionEventSO candidate in events)
                {
                    if (candidate != null && candidate.Id == eventId)
                    {
                        decisionEvent = candidate;
                        return true;
                    }
                }
            }

            decisionEvent = null;
            return false;
        }

        private void OnValidate()
        {
            if (startEvent == null)
                Debug.LogWarning($"Story config '{name}' has no start event.", this);

            var seenIds = new HashSet<string>();
            foreach (DecisionEventSO decisionEvent in events)
            {
                if (decisionEvent == null)
                {
                    Debug.LogWarning($"Story config '{name}' has an empty event slot.", this);
                    continue;
                }

                if (!seenIds.Add(decisionEvent.Id))
                    Debug.LogWarning($"Story config '{name}' has duplicate event id '{decisionEvent.Id}'.", this);
            }
        }
    }
}
