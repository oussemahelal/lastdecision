using System;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>One choice inside a <see cref="DecisionEventSO"/>.</summary>
    [Serializable]
    public sealed class DecisionOption
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField] private StatDelta effects;
        [SerializeField, Tooltip("Event that becomes current after this choice.")]
        private DecisionEventSO nextEvent;
        [SerializeField, Tooltip("Ends the current day: increments the day counter and restores minimum energy.")]
        private bool advancesDay;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public StatDelta Effects => effects;
        public DecisionEventSO NextEvent => nextEvent;
        public bool AdvancesDay => advancesDay;
    }
}
