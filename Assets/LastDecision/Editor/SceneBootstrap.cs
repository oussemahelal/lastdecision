using LastDecision.Gameplay;
using LastDecision.Narrative;
using LastDecision.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LastDecision.EditorTools
{
    public static class SceneBootstrap
    {
        public const string ScenesFolder = "Assets/LastDecision/Scenes";
        public const string MainScenePath = ScenesFolder + "/Main.unity";
        private const string StoryDataFolder = "Assets/LastDecision/Data/Story";

        [MenuItem("LastDecision/Create 3D Game Scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            bool sceneExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) != null;
            if (sceneExists && !EditorUtility.DisplayDialog(
                    "Regenerate Main Scene",
                    $"{MainScenePath} already exists and will be overwritten. Continue?",
                    "Overwrite",
                    "Cancel"))
                return;

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
                AssetDatabase.CreateFolder("Assets/LastDecision", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.08f, 0.09f, 0.12f);
            RenderSettings.fogDensity = 0.012f;

            CreateEnvironment();
            var player = CreatePlayer();
            CreateCamera(player.transform);
            CreateUI();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            Selection.activeObject = player;
            Debug.Log($"LastDecision 3D scene created at {MainScenePath}");
        }
        
        static void CreateDecisionObjects()
        {
            CreateDecisionObject(
                "Envelope",
                "The Envelope",
                "Morning",
                new Vector3(0, 1.5f, 0)
            );

            CreateDecisionObject(
                "Client",
                "Client",
                "Client",
                new Vector3(5, 1f, 2)
            );

            CreateDecisionObject(
                "Stranger",
                "Stranger",
                "Street",
                new Vector3(0, 1.5f, -2)
            );

            CreateDecisionObject(
                "Bed",
                "Bed",
                "EndDay",
                new Vector3(-5, 1f, 2)
            );
        }

        static GameObject CreateDecisionObject(
            string objectName,
            string label,
            string eventAssetName,
            Vector3 position)
        {
            var obj = CreatePrimitive(
                objectName,
                PrimitiveType.Cube,
                position,
                new Vector3(1f, 0.4f, 1f),
                new Color(.9f, .65f, .15f)
            );

            var interactable = obj.AddComponent<WorldInteractable>();

            string eventPath = $"{StoryDataFolder}/{eventAssetName}.asset";
            var decisionEvent = AssetDatabase.LoadAssetAtPath<DecisionEventSO>(eventPath);
            if (decisionEvent == null)
                Debug.LogError($"SceneBootstrap: decision event asset not found at {eventPath}.", obj);

            var so = new SerializedObject(interactable);
            so.FindProperty("label").stringValue = label;
            so.FindProperty("decisionEvent").objectReferenceValue = decisionEvent;
            so.ApplyModifiedPropertiesWithoutUndo();

            return obj;
        }
        

        static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void CreateEnvironment()
        {
            CreatePrimitive("Ground", PrimitiveType.Cube, new Vector3(0,-0.5f,0), new Vector3(30,1,24), new Color(.16f,.19f,.22f));
            CreatePrimitive("Office", PrimitiveType.Cube, new Vector3(0,2,4), new Vector3(16,5,.6f), new Color(.23f,.25f,.28f));
            CreatePrimitive("LeftWall", PrimitiveType.Cube, new Vector3(-8,2,0), new Vector3(.6f,5,8), new Color(.20f,.22f,.25f));
            CreatePrimitive("RightWall", PrimitiveType.Cube, new Vector3(8,2,0), new Vector3(.6f,5,8), new Color(.20f,.22f,.25f));
            CreatePrimitive("Desk", PrimitiveType.Cube, new Vector3(0,1,0), new Vector3(5,.25f,2), new Color(.28f,.18f,.11f));
            CreatePrimitive("DeskLeg1", PrimitiveType.Cube, new Vector3(-2,0.4f,0), new Vector3(.2f,1.2f,.2f), new Color(.12f,.09f,.07f));
            CreatePrimitive("DeskLeg2", PrimitiveType.Cube, new Vector3(2,0.4f,0), new Vector3(.2f,1.2f,.2f), new Color(.12f,.09f,.07f));
            for (int i=-2;i<=2;i++)
            {
                var b = CreatePrimitive("Bench_"+i,
                    PrimitiveType.Cube,
                    new Vector3(i*2.5f,0.6f,7),
                    new Vector3(1.7f,1.2f,1.1f),
                    new Color(.12f,.14f,.17f));
            }
            CreateDecisionObjects();
            var lightGo = new GameObject("KeyLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(50,-35,0);

            var pointGo = new GameObject("DeskLight");
            var point = pointGo.AddComponent<Light>();
            point.type = LightType.Point;
            point.range = 8;
            point.intensity = 8;
            point.transform.position = new Vector3(0,3,0);

            CreatePrimitive(
                "StreetMarker",
                PrimitiveType.Cylinder,
                new Vector3(0,.05f,3),
                new Vector3(1,.1f,1),
                new Color(.12f,.3f,.22f)
            );
        }

        static GameObject CreatePlayer()
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0,0.1f,-5);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = .35f; cc.center = new Vector3(0,.9f,0);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "PlayerVisual";
            visual.transform.SetParent(player.transform);
            visual.transform.localPosition = new Vector3(0,.9f,0);
            visual.transform.localScale = new Vector3(.7f,.9f,.7f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(.18f,.45f,.75f);
            visual.GetComponent<Renderer>().sharedMaterial = mat;
            player.AddComponent<ThirdPersonController>();
            player.AddComponent<InteractionSystem>();
            return player;
        }

        static void CreateCamera(Transform player)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 62;
            go.AddComponent<AudioListener>();
            var orbit = go.AddComponent<OrbitCamera>();
            orbit.SetTarget(player);
            go.transform.position = player.position + new Vector3(0,4,-7);
        }

        static void CreateUI()
        {
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            var stats = MakeText(canvasGo.transform, "Stats", "DAY 1 | MONEY $1200 | REP 50 | INFL 20 | STRESS 15 | ENERGY 100", 22, new Vector2(.5f,1), new Vector2(0,-35), new Vector2(1000,50));
            var panel = new GameObject("DecisionPanel");
            panel.transform.SetParent(canvasGo.transform, false);
            var image = panel.AddComponent<Image>(); image.color = new Color(.035f,.04f,.055f,.96f);
            var rect = panel.GetComponent<RectTransform>(); rect.anchorMin=new Vector2(.5f,.5f); rect.anchorMax=new Vector2(.5f,.5f); rect.sizeDelta=new Vector2(900,500); rect.anchoredPosition=Vector2.zero;

            var title = MakeText(panel.transform,"Title","Decision",32,new Vector2(.5f,1),new Vector2(0,-45),new Vector2(800,60));
            var loc = MakeText(panel.transform,"Location","Office",18,new Vector2(.5f,1),new Vector2(0,-95),new Vector2(800,35));
            var situation = MakeText(panel.transform,"Situation","",22,new Vector2(.5f,1),new Vector2(0,-150),new Vector2(780,130));
            situation.alignment = TextAlignmentOptions.Center;

            var optionsRoot = new GameObject("Options");
            optionsRoot.transform.SetParent(panel.transform,false);
            var or = optionsRoot.AddComponent<RectTransform>(); or.anchorMin=new Vector2(.5f,0); or.anchorMax=new Vector2(.5f,0); or.sizeDelta=new Vector2(780,180); or.anchoredPosition=new Vector2(0,100);
            var layout = optionsRoot.AddComponent<VerticalLayoutGroup>(); layout.spacing=10; layout.childForceExpandHeight=true; layout.childForceExpandWidth=true;

            var ui = canvasGo.AddComponent<DecisionUI>();
            SetPrivate(ui,"panel",panel);
            SetPrivate(ui,"titleText",title);
            SetPrivate(ui,"situationText",situation);
            SetPrivate(ui,"locationText",loc);
            SetPrivate(ui,"optionsRoot",optionsRoot.transform);
            SetPrivate(ui,"statsText",stats);
        }

        static TMP_Text MakeText(Transform parent,string name,string value,float size,Vector2 anchor,Vector2 pos,Vector2 dims)
        {
            var go = new GameObject(name); go.transform.SetParent(parent,false);
            var t = go.AddComponent<TextMeshProUGUI>(); t.text=value; t.fontSize=size; t.color=Color.white;
            var r=t.rectTransform; r.anchorMin=anchor; r.anchorMax=anchor; r.sizeDelta=dims; r.anchoredPosition=pos;
            return t;
        }

        static void SetPrivate(Object target,string field,object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"SceneBootstrap: field '{field}' not found on {target.GetType().Name}.", target);
                return;
            }

            property.objectReferenceValue = value as Object;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
