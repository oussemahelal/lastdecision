using LastDecision.Controls;
using LastDecision.Gameplay;
using LastDecision.UI;
using TMPro;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace LastDecision.EditorTools
{
    /// <summary>
    /// Builds the PlayerRig prefab: the player character, the Cinemachine third-person camera and the
    /// touch HUD in one prefab, so the references between them survive in every scene that uses it.
    /// </summary>
    public static class PlayerRigBuilder
    {
        public const string PrefabPath = "Assets/LastDecision/Prefabs/PlayerRig.prefab";
        public const string PlayerLayerName = "Player";
        public const string InteractableLayerName = "Interactable";

        private const string ConfigFolder = "Assets/LastDecision/Data/Config";
        private const string MovementConfigPath = ConfigFolder + "/PlayerMovementConfig.asset";
        private const string CameraConfigPath = ConfigFolder + "/CameraConfig.asset";
        private const string PlayerMaterialPath = "Assets/LastDecision/Materials/Player.mat";
        private const string CircleSpritePath = "UI/Skin/Knob.psd";

        private const float CameraTargetHeight = 1.5f;
        private const int HudSortingOrder = -10;

        [MenuItem("LastDecision/Rebuild Player Rig Prefab")]
        public static void BuildFromMenu()
        {
            GameObject prefab = Build();
            if (prefab != null)
                Selection.activeObject = prefab;
        }

        /// <summary>Creates or overwrites the PlayerRig prefab and its config assets.</summary>
        public static GameObject Build()
        {
            int playerLayer = LayerMask.NameToLayer(PlayerLayerName);
            int interactableLayer = LayerMask.NameToLayer(InteractableLayerName);
            if (playerLayer < 0 || interactableLayer < 0)
            {
                Debug.LogError($"PlayerRigBuilder: add the '{PlayerLayerName}' and '{InteractableLayerName}' layers in Tags and Layers first.");
                return null;
            }

            EnsureFolder("Assets/LastDecision", "Prefabs");
            EnsureFolder("Assets/LastDecision", "Materials");
            EnsureFolder("Assets/LastDecision/Data", "Config");

            var movementConfig = LoadOrCreate<PlayerMovementConfigSO>(MovementConfigPath);
            var cameraConfig = LoadOrCreate<CameraConfigSO>(CameraConfigPath);
            Material playerMaterial = LoadOrCreatePlayerMaterial();

            var root = new GameObject("PlayerRig");
            try
            {
                GameObject player = CreatePlayer(root.transform, playerLayer, interactableLayer, playerMaterial, movementConfig, out Transform cameraTarget);
                Camera camera = CreateBrainCamera(root.transform);
                SetObject(player.GetComponent<PlayerMovementController>(), "cameraTransform", camera.transform);

                TouchLookZone lookZone = CreateTouchHud(root.transform);
                CreateFollowCamera(root.transform, cameraTarget, cameraConfig, lookZone, playerLayer, interactableLayer);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                {
                    Debug.LogError($"PlayerRigBuilder: could not save {PrefabPath}.");
                    return null;
                }

                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreatePlayer(Transform parent, int playerLayer, int interactableLayer, Material material,
            PlayerMovementConfigSO movementConfig, out Transform cameraTarget)
        {
            var player = new GameObject("Player") { tag = "Player", layer = playerLayer };
            player.transform.SetParent(parent, false);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.05f;
            // The default (0.001 m) silently drops the small per-frame steps of slow or accelerating movement at high frame rates.
            controller.minMoveDistance = 0f;

            player.AddComponent<PlayerInputController>();
            var movement = player.AddComponent<PlayerMovementController>();
            SetObject(movement, "config", movementConfig);

            var interaction = player.AddComponent<InteractionSystem>();
            var so = new SerializedObject(interaction);
            so.FindProperty("interactableMask").intValue = 1 << interactableLayer;
            so.ApplyModifiedPropertiesWithoutUndo();

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "PlayerVisual";
            visual.layer = playerLayer;
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = material;

            cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.gameObject.layer = playerLayer;
            cameraTarget.SetParent(player.transform, false);
            cameraTarget.localPosition = new Vector3(0f, CameraTargetHeight, 0f);
            return player;
        }

        private static Camera CreateBrainCamera(Transform parent)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 2.5f, -4.5f);
            var camera = go.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            go.AddComponent<AudioListener>();
            go.AddComponent<CinemachineBrain>();
            return camera;
        }

        private static void CreateFollowCamera(Transform parent, Transform target, CameraConfigSO config, TouchLookZone lookZone,
            int playerLayer, int interactableLayer)
        {
            var go = new GameObject("PlayerFollowCamera");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 2.5f, -4.5f);

            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = target;
            LensSettings lens = LensSettings.Default;
            lens.FieldOfView = 60f;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 200f;
            vcam.Lens = lens;

            var orbit = go.AddComponent<CinemachineOrbitalFollow>();
            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbit.Radius = config.distance;
            orbit.TargetOffset = Vector3.zero;
            TrackerSettings tracker = TrackerSettings.Default;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.1f, 0.1f, 0.1f);
            orbit.TrackerSettings = tracker;
            orbit.VerticalAxis.Range = config.pitchRange;
            orbit.VerticalAxis.Center = config.startPitch;
            orbit.VerticalAxis.Value = config.startPitch;
            orbit.HorizontalAxis.Recentering.Enabled = false;
            orbit.VerticalAxis.Recentering.Enabled = false;

            var composer = go.AddComponent<CinemachineRotationComposer>();
            composer.Damping = new Vector2(0.1f, 0.1f);

            var deoccluder = go.AddComponent<CinemachineDeoccluder>();
            int everythingElse = ~((1 << playerLayer) | (1 << interactableLayer) | (1 << LayerMask.NameToLayer("UI"))
                                   | (1 << LayerMask.NameToLayer("Ignore Raycast")));
            deoccluder.CollideAgainst = everythingElse;
            deoccluder.IgnoreTag = "Player";
            deoccluder.MinimumDistanceFromTarget = 0.3f;
            deoccluder.AvoidObstacles = new CinemachineDeoccluder.ObstacleAvoidance
            {
                Enabled = true,
                DistanceLimit = 0f,
                MinimumOcclusionTime = 0f,
                CameraRadius = 0.25f,
                Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward,
                MaximumEffort = 4,
                SmoothingTime = 0f,
                Damping = 0.3f,
                DampingWhenOccluded = 0f
            };

            var look = go.AddComponent<CameraLookController>();
            SetObject(look, "config", config);
            SetObject(look, "touchLookZone", lookZone);
        }

        private static TouchLookZone CreateTouchHud(Transform parent)
        {
            var hudGo = new GameObject("TouchHud");
            hudGo.layer = LayerMask.NameToLayer("UI");
            hudGo.transform.SetParent(parent, false);
            var canvas = hudGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = HudSortingOrder;
            SceneBootstrap.ConfigureCanvasScaler(hudGo.AddComponent<CanvasScaler>());
            hudGo.AddComponent<GraphicRaycaster>();
            var hud = hudGo.AddComponent<GameplayHud>();

            RectTransform controls = CreateRect("Controls", hudGo.transform);
            Stretch(controls);
            SetObject(hud, "controlsRoot", controls.gameObject);

            // First child = drawn and hit-tested first; the stick and button above it take their own touches.
            RectTransform lookRect = CreateRect("LookZone", controls);
            Stretch(lookRect);
            var lookZone = lookRect.gameObject.AddComponent<TouchLookZone>();

            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>(CircleSpritePath);
            CreateMoveStick(controls, circle);
            CreateInteractButton(controls, circle);
            return lookZone;
        }

        private static void CreateMoveStick(Transform parent, Sprite circle)
        {
            RectTransform area = CreateRect("MoveStick", parent);
            Anchor(area, new Vector2(0f, 0f), new Vector2(280f, 280f), new Vector2(380f, 380f));
            var background = area.gameObject.AddComponent<Image>();
            background.sprite = circle;
            background.color = new Color(1f, 1f, 1f, 0.18f);
            background.raycastTarget = false;

            RectTransform knob = CreateRect("Knob", area);
            Anchor(knob, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 190f));
            var knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.sprite = circle;
            knobImage.color = new Color(1f, 1f, 1f, 0.55f);

            var stick = knob.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = 120f;
            stick.behaviour = OnScreenStick.Behaviour.RelativePositionWithStaticOrigin;
            SetControlPath(stick, "<Gamepad>/leftStick");
        }

        private static void CreateInteractButton(Transform parent, Sprite circle)
        {
            RectTransform rect = CreateRect("InteractButton", parent);
            Anchor(rect, new Vector2(1f, 0f), new Vector2(-250f, 250f), new Vector2(230f, 230f));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = circle;
            image.color = new Color(0.95f, 0.7f, 0.2f, 0.8f);

            // Button only gives pressed feedback; the OnScreenButton drives the Interact action.
            var button = rect.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            button.colors = colors;

            var onScreen = rect.gameObject.AddComponent<OnScreenButton>();
            SetControlPath(onScreen, "<Gamepad>/buttonSouth");

            RectTransform labelRect = CreateRect("Label", rect);
            Stretch(labelRect);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = "USE";
            label.fontSize = 46f;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(0.08f, 0.08f, 0.1f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Set through serialization: the property setter would create the virtual device in edit mode.</summary>
        private static void SetControlPath(OnScreenControl control, string path)
        {
            var so = new SerializedObject(control);
            so.FindProperty("m_ControlPath").stringValue = path;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"PlayerRigBuilder: field '{field}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material LoadOrCreatePlayerMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(PlayerMaterialPath);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.18f, 0.45f, 0.75f) };
            AssetDatabase.CreateAsset(material, PlayerMaterialPath);
            return material;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
