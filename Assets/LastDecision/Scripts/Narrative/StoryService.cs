using System;
using LastDecision.Core;
using UnityEngine;

namespace LastDecision.Narrative
{
    /// <summary>
    /// Owns story progress: player stats, the current decision event and day advancement.
    /// Plain C# so it can be unit-tested; created and owned by <see cref="GameRoot"/>.
    /// </summary>
    public sealed class StoryService
    {
        private readonly StoryConfigSO config;

        public StoryService(StoryConfigSO config)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            StartNewGame();
        }

        /// <summary>Raised whenever stats or the current event change.</summary>
        public event Action StoryChanged;

        /// <summary>Raised when the player asks to make the current decision.</summary>
        public event Action<DecisionEventSO> DecisionRequested;

        /// <summary>Raised after a decision option has been applied.</summary>
        public event Action<DecisionOption> DecisionMade;

        public PlayerState Player { get; private set; }
        public DecisionEventSO CurrentEvent { get; private set; }

        public void StartNewGame()
        {
            Player = config.StartingStats.Copy();
            Player.Clamp();
            CurrentEvent = config.StartEvent;
            StoryChanged?.Invoke();
        }

        public void Restore(SaveData data)
        {
            if (data?.player == null)
                throw new ArgumentException("Save data has no player state.", nameof(data));

            if (!config.TryGetEvent(data.currentEventId, out DecisionEventSO savedEvent))
            {
                Debug.LogWarning($"StoryService: saved event '{data.currentEventId}' does not exist; restarting from '{(config.StartEvent != null ? config.StartEvent.Id : "<none>")}'.");
                savedEvent = config.StartEvent;
            }

            Player = data.player.Copy();
            Player.Clamp();
            CurrentEvent = savedEvent;
            StoryChanged?.Invoke();
        }

        public SaveData CreateSaveData() => new()
        {
            player = Player.Copy(),
            currentEventId = CurrentEvent != null ? CurrentEvent.Id : null
        };

        public bool IsCurrent(DecisionEventSO decisionEvent) =>
            decisionEvent != null && decisionEvent == CurrentEvent;

        public bool RequestDecision(DecisionEventSO decisionEvent)
        {
            if (!IsCurrent(decisionEvent))
                return false;

            DecisionRequested?.Invoke(decisionEvent);
            return true;
        }

        public bool Choose(DecisionOption option)
        {
            if (option == null || CurrentEvent == null || !CurrentEvent.Contains(option))
            {
                Debug.LogWarning($"StoryService: option '{option?.Title}' is not part of the current event '{(CurrentEvent != null ? CurrentEvent.Id : "<none>")}'.");
                return false;
            }

            Player.Apply(option.Effects);

            if (option.AdvancesDay)
            {
                Player.day++;
                Player.energy = Mathf.Max(Player.energy, config.MinimumEnergyOnNewDay);
            }

            Player.Clamp();

            if (option.NextEvent != null)
                CurrentEvent = option.NextEvent;
            else
                Debug.LogError($"StoryService: option '{option.Id}' of event '{CurrentEvent.Id}' has no next event; staying on the current event.");

            DecisionMade?.Invoke(option);
            StoryChanged?.Invoke();
            return true;
        }
    }
}
