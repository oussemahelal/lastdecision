using LastDecision.Core;
using LastDecision.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LastDecision.Scripts.UI
{
    public sealed class DecisionUI : MonoBehaviour
    {
        public static DecisionUI Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text situationText;
        [SerializeField] private TMP_Text locationText;
        [SerializeField] private Transform optionsRoot;
        [SerializeField] private TMP_Text statsText;

        private void Awake()
        {
            Instance = this;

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

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged += RefreshStats;

            RefreshStats();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.StateChanged -= RefreshStats;
        }

        public void ShowEvent(DecisionEvent data)
        {
            if (data == null || panel == null)
                return;

            panel.SetActive(true);

            if (titleText != null)
                titleText.text = data.title;

            if (situationText != null)
                situationText.text = data.situation;

            if (locationText != null)
                locationText.text = data.location;

            ClearOptions();

            foreach (var option in data.options)
            {
                CreateOptionButton(option);
            }

            RefreshStats();
        }

        private void CreateOptionButton(DecisionOption option)
        {
            GameObject buttonObject = new GameObject(
                "Option_" + option.title,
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
            text.text = option.title;
            text.fontSize = 20;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            button.onClick.AddListener(() =>
            {
                Debug.Log("CHOICE CLICKED: " + option.title);

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.Choose(option);
                }
                else
                {
                    Debug.LogError("GameManager.Instance is NULL!");
                }
            });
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

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        private void RefreshStats()
        {
            if (statsText == null || GameManager.Instance == null)
                return;

            var p = GameManager.Instance.Player;

            statsText.text =
                $"DAY {p.day}   |   MONEY ${p.money}   |   REP {p.reputation}   |   " +
                $"INFL {p.influence}   |   STRESS {p.stress}   |   ENERGY {p.energy}";
        }
    }
}