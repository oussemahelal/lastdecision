using System;
using LastDecision.Controls;
using LastDecision.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEngine.SceneManagement;
#endif

namespace LastDecision.Core
{
    /// <summary>
    /// Composition root. Lives in the Boot scene, survives scene loads, creates the game services
    /// and wires the reactions between them. This is the only global access point in the game.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameRoot : MonoBehaviour
    {
        /// <summary>SessionState key the editor uses to remember which scene was open when Play was pressed.</summary>
        public const string EditorStartSceneKey = "LastDecision.EditorStartScene";

        [SerializeField] private StoryConfigSO storyConfig;
        [SerializeField, Tooltip("Input actions with a 'Gameplay' map (Move, Look, Sprint, Interact).")]
        private InputActionAsset inputActions;
        [SerializeField, Tooltip("Scene loaded after Boot. Must be in Build Settings.")]
        private string firstScenePath = "Assets/LastDecision/Scenes/Main.unity";

        public static GameRoot Instance { get; private set; }

        private string bootScenePath;

        public GameStateMachine State { get; private set; }
        public SceneLoader Scenes { get; private set; }
        public SaveService Saves { get; private set; }
        public StoryService Story { get; private set; }
        public InputService Input { get; private set; }

        /// <summary>True when the player is free to move, look and interact.</summary>
        public static bool IsGameplayActive => Instance != null && Instance.State.Current == GameState.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            if (storyConfig == null || inputActions == null)
            {
                Debug.LogError("GameRoot: Story Config and Input Actions must be assigned.", this);
                enabled = false;
                return;
            }

            Instance = this;
            // Record before DontDestroyOnLoad: afterwards gameObject.scene is the DontDestroyOnLoad scene (empty path).
            bootScenePath = gameObject.scene.path;
            DontDestroyOnLoad(gameObject);

            State = new GameStateMachine();
            Scenes = new SceneLoader(State);
            Saves = new SaveService(Application.persistentDataPath);
            Story = new StoryService(storyConfig);
            Input = new InputService(inputActions, State);

            if (Saves.TryLoad(out SaveData saveData))
                Story.Restore(saveData);

            Story.DecisionMade += OnDecisionMade;
        }

        private async void Start()
        {
            try
            {
                await Scenes.LoadSceneAsync(ResolveStartScenePath(), destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Play mode stopped or the root was destroyed while loading.
            }
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            Story.DecisionMade -= OnDecisionMade;
            Input.Dispose();
            Instance = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && Instance == this)
                SaveGame();
        }

        public void SaveGame() => Saves.Save(Story.CreateSaveData());

        [ContextMenu("Reset Game")]
        public void ResetGame()
        {
            if (Instance != this)
                return;

            if (State.Current != GameState.Playing)
            {
                Debug.LogWarning($"GameRoot: cannot reset the game while in state {State.Current}.", this);
                return;
            }

            Saves.Delete();
            Story.StartNewGame();
            SaveGame();
        }

        private void OnDecisionMade(DecisionOption option)
        {
            SaveGame();
            State.TryTransitionTo(GameState.Playing);
        }

        private string ResolveStartScenePath()
        {
#if UNITY_EDITOR
            // Pressing Play in any scene starts in Boot (see BootScenePlayModeHelper); continue into the scene being edited.
            string editedScene = UnityEditor.SessionState.GetString(EditorStartSceneKey, string.Empty);
            if (!string.IsNullOrEmpty(editedScene) && editedScene != bootScenePath)
            {
                if (SceneUtility.GetBuildIndexByScenePath(editedScene) >= 0)
                    return editedScene;

                Debug.LogWarning($"GameRoot: '{editedScene}' is not in Build Settings; loading '{firstScenePath}' instead.");
            }
#endif
            return firstScenePath;
        }
    }
}
