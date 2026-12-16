using System;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>Stat changes applied by a decision option.</summary>
    [Serializable]
    public struct StatDelta
    {
        [SerializeField] private int money;
        [SerializeField] private int reputation;
        [SerializeField] private int influence;
        [SerializeField] private int stress;
        [SerializeField] private int energy;

        public StatDelta(int money, int reputation, int influence, int stress, int energy)
        {
            this.money = money;
            this.reputation = reputation;
            this.influence = influence;
            this.stress = stress;
            this.energy = energy;
        }

        public int Money => money;
        public int Reputation => reputation;
        public int Influence => influence;
        public int Stress => stress;
        public int Energy => energy;
    }
}
