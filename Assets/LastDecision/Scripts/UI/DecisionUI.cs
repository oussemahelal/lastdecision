using LastDecision.Core;
using LastDecision.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LastDecision.UI
{
    public sealed class DecisionUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text situationText;
        [SerializeField] private TMP_Text locationText;
        [SerializeField] private Transform optionsRoot;
        [SerializeField] private TMP_Text statsText;

        private StoryService story;

        private void Awake()
        {
            if (EventSystem.current == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<InputSystemUIInputModule>();
            }
            else
            {
                var eventSystem = EventSystem.current;

                var oldModule = eventSystem.GetComponent<StandaloneInputModule>();
                if (oldModule != null)
                    Destroy(oldModule);

                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (panel != null)
                panel.SetActive(false);

            if (optionsRoot != null)
            {
                var layout = optionsRoot.GetComponent<VerticalLayoutGroup>();

                if (layout == null)
                    layout = optionsRoot.gameObject.AddComponent<VerticalLayoutGroup>();

                layout.spacing = 12;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
            }
        }

        private void OnEnable()
        {
            if (GameRoot.Instance == null)
            {
                Debug.LogError("DecisionUI: GameRoot is missing. Start the game from the Boot scene.", this);
                return;
            }

            story = GameRoot.Instance.Story;
            story.DecisionRequested += ShowEvent;
            story.DecisionMade += OnDecisionMade;
            story.StoryChanged += RefreshStats;
            RefreshStats();
        }

        private void OnDisable()
        {
            if (story == null)
                return;

            story.DecisionRequested -= ShowEvent;
            story.DecisionMade -= OnDecisionMade;
            story.StoryChanged -= RefreshStats;
            story = null;
        }

        private void OnDecisionMade(DecisionOption option) => Hide();

        private void ShowEvent(DecisionEventSO data)
        {
            if (data == null || panel == null)
                return;

            panel.SetActive(true);

            if (titleText != null)
                titleText.text = data.Title;

            if (situationText != null)
                situationText.text = data.Situation;

            if (locationText != null)
                locationText.text = data.Location;

            ClearOptions();

            foreach (DecisionOption option in data.Options)
            {
                CreateOptionButton(option);
            }

            RefreshStats();
        }

        private void CreateOptionButton(DecisionOption option)
        {
            GameObject buttonObject = new GameObject(
                "Option_" + option.Id,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button)
            );

            buttonObject.transform.SetParent(optionsRoot, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0, 65);

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.12f, 0.15f, 1f);

            var button = buttonObject.GetComponent<Button>();

            GameObject textObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(TextMeshProUGUI)
            );

            textObject.transform.SetParent(buttonObject.transform, false);

            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(20, 5);
            textRect.offsetMax = new Vector2(-20, -5);

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = option.Title;
            text.fontSize = 20;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            button.onClick.AddListener(() => story?.Choose(option));
        }

        private void ClearOptions()
        {
            if (optionsRoot == null)
                return;

            for (int i = optionsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(optionsRoot.GetChild(i).gameObject);
            }
        }

        private void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        private void RefreshStats()
        {
            if (statsText == null || story == null)
                return;

            PlayerState p = story.Player;

            statsText.text =
                $"DAY {p.day}   |   MONEY ${p.money}   |   REP {p.reputation}   |   " +
                $"INFL {p.influence}   |   STRESS {p.stress}   |   ENERGY {p.energy}";
        }
    }
}