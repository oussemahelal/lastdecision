using System;
using UnityEngine;

namespace LastDecision.Core
{
    [Serializable]
    public class PlayerState
    {
        public int day = 1;
        public int money = 1200;
        public int reputation = 50;
        public int influence = 20;
        public int stress = 15;
        public int energy = 100;

        public PlayerState Clone() => (PlayerState)MemberwiseClone();

        public void Clamp()
        {
            money = Mathf.Max(0, money);
            reputation = Mathf.Clamp(reputation, 0, 100);
            influence = Mathf.Clamp(influence, 0, 100);
            stress = Mathf.Clamp(stress, 0, 100);
            energy = Mathf.Clamp(energy, 0, 100);
            day = Mathf.Max(1, day);
        }
    }

    [Serializable]
    public class DecisionOption
    {
        public string id;
        public string title;
        [TextArea(2, 5)] public string description;
        public int money;
        public int reputation;
        public int influence;
        public int stress;
        public int energy;
        public string nextEventId;
    }

    [Serializable]
    public class DecisionEvent
    {
        public string id;
        public string title;
        [TextArea(3, 8)] public string situation;
        public string location;
        public DecisionOption[] options;
    }

    [Serializable]
    public class SaveData
    {
        public PlayerState player = new();
        public string currentEventId = "morning";
    }
}
