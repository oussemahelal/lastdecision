using System;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>
    /// The player's story stats. Serialized as-is into the save file, so field names are part of the save format.
    /// </summary>
    [Serializable]
    public sealed class PlayerState
    {
        public const int StatMin = 0;
        public const int StatMax = 100;

        public int day = 1;
        public int money = 1200;
        public int reputation = 50;
        public int influence = 20;
        public int stress = 15;
        public int energy = 100;

        public PlayerState Copy() => new()
        {
            day = day,
            money = money,
            reputation = reputation,
            influence = influence,
            stress = stress,
            energy = energy
        };

        public void Apply(StatDelta delta)
        {
            money += delta.Money;
            reputation += delta.Reputation;
            influence += delta.Influence;
            stress += delta.Stress;
            energy += delta.Energy;
        }

        public void Clamp()
        {
            day = Mathf.Max(1, day);
            money = Mathf.Max(0, money);
            reputation = Mathf.Clamp(reputation, StatMin, StatMax);
            influence = Mathf.Clamp(influence, StatMin, StatMax);
            stress = Mathf.Clamp(stress, StatMin, StatMax);
            energy = Mathf.Clamp(energy, StatMin, StatMax);
        }
    }
}
