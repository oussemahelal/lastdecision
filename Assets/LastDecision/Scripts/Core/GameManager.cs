using System;
using LastDecision.Core;
using LastDecision.Gameplay;
using LastDecision.Scripts.UI;
using UnityEngine;

namespace LastDecision.Scripts.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public PlayerState Player { get; private set; }
        public string CurrentEventId { get; private set; }
        public DecisionEvent CurrentEvent => GameDatabase.Instance.Get(CurrentEventId);
        public event Action StateChanged;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (WorldEventController.Instance == null)
            {
                new GameObject("WorldEventController")
                    .AddComponent<WorldEventController>();
            }
            var save = SaveSystem.Load();
            Player = save.player ?? new PlayerState();
            CurrentEventId = string.IsNullOrEmpty(save.currentEventId) ? "morning" : save.currentEventId;
            Player.Clamp();
        }

        private void Start()
        {
            RefreshWorld();
            StateChanged?.Invoke();
        }

        public void Choose(DecisionOption option)
        {
            if (option == null) return;

            Player.money += option.money;
            Player.reputation += option.reputation;
            Player.influence += option.influence;
            Player.stress += option.stress;
            Player.energy += option.energy;

            if (option.nextEventId == "morning")
            {
                Player.day++;
                Player.energy = Mathf.Max(Player.energy, 20);
            }

            Player.Clamp();

            CurrentEventId = option.nextEventId;
            
            Debug.Log("========== REFRESH WORLD START ==========");

            var interactables = FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include);

            Debug.Log($"FOUND INTERACTABLES: {interactables.Length}");

            foreach (var interactable in interactables)
            {
                Debug.Log($"REFRESHING: {interactable.name}");
                interactable.RefreshAvailability();
            }

            Debug.Log("========== REFRESH WORLD END ==========");

            SaveSystem.Save(new SaveData
            {
                player = Player,
                currentEventId = CurrentEventId
            });

            StateChanged?.Invoke();

            DecisionUI.Instance?.Hide();

            WorldDirector.Instance?.ReactToDecision(option);

            Debug.Log($"Decision made: {option.title}");
            Debug.Log($"Next event: {CurrentEventId}");
        }
        
        private void RefreshWorld()
        {
            var interactables = FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include);

            Debug.Log($"REFRESH WORLD → CurrentEventId = {CurrentEventId}");

            foreach (var interactable in interactables)
            {
                interactable.RefreshAvailability();
            }
        }

        [ContextMenu("Reset Game")]
        public void NewGame()
        {
            SaveSystem.Delete();

            Player = new PlayerState();
            CurrentEventId = "morning";

            SaveSystem.Save(new SaveData
            {
                player = Player,
                currentEventId = CurrentEventId
            });

            StateChanged?.Invoke();

            Debug.Log("GAME RESET → morning");
        }
    }
}
