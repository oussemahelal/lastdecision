using LastDecision.Core;
using LastDecision.Narrative;
using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// A world object that opens a decision. Visible and interactable only while its event is the current story event.
    /// </summary>
    public sealed class WorldInteractable : MonoBehaviour
    {
        [SerializeField] private string label = "Decision";
        [SerializeField] private DecisionEventSO decisionEvent;
        [SerializeField] private float bobAmplitude = 0.04f;
        [SerializeField] private float bobFrequency = 2f;
        [SerializeField] private float spinDegreesPerSecond = 20f;

        private Renderer objectRenderer;
        private Collider objectCollider;
        private StoryService story;
        private float baseY;
        private bool isAvailable;

        public string Label => label;
        public bool IsAvailable => isAvailable;

        private void Awake()
        {
            objectRenderer = GetComponent<Renderer>();
            objectCollider = GetComponent<Collider>();
            baseY = transform.position.y;

            if (decisionEvent == null)
                Debug.LogError($"WorldInteractable '{name}' has no decision event assigned.", this);
        }

        private void OnEnable()
        {
            if (GameRoot.Instance == null)
            {
                Debug.LogError($"WorldInteractable '{name}': GameRoot is missing. Start the game from the Boot scene.", this);
                return;
            }

            story = GameRoot.Instance.Story;
            story.StoryChanged += RefreshAvailability;
            RefreshAvailability();
        }

        private void OnDisable()
        {
            if (story != null)
                story.StoryChanged -= RefreshAvailability;

            story = null;
        }

        private void Update()
        {
            if (!isAvailable)
                return;

            Vector3 position = transform.position;
            position.y = baseY + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.position = position;
            transform.Rotate(Vector3.up, spinDegreesPerSecond * Time.deltaTime);
        }

        /// <returns>True if the decision was opened.</returns>
        public bool Interact()
        {
            if (!isAvailable || !GameRoot.IsGameplayActive)
                return false;

            GameStateMachine state = GameRoot.Instance.State;
            if (!state.TryTransitionTo(GameState.Interacting))
                return false;

            if (!story.RequestDecision(decisionEvent))
            {
                state.TryTransitionTo(GameState.Playing);
                return false;
            }

            return true;
        }

        private void RefreshAvailability()
        {
            isAvailable = story != null && story.IsCurrent(decisionEvent);

            if (objectRenderer != null)
                objectRenderer.enabled = isAvailable;

            if (objectCollider != null)
                objectCollider.enabled = isAvailable;
        }
    }
}
