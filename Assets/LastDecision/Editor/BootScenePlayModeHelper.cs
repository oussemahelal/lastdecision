using LastDecision.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastDecision.EditorTools
{
    /// <summary>
    /// Pressing Play in any scene starts from the Boot scene, so GameRoot and its services always exist.
    /// GameRoot then loads the scene that was open in the editor (see GameRoot.EditorStartSceneKey).
    /// </summary>
    [InitializeOnLoad]
    internal static class BootScenePlayModeHelper
    {
        private const string BootScenePath = "Assets/LastDecision/Scenes/Boot.unity";

        static BootScenePlayModeHelper()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            // The asset database is not guaranteed to be ready inside the static constructor.
            EditorApplication.delayCall += AssignBootScene;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
                return;

            SessionState.SetString(GameRoot.EditorStartSceneKey, SceneManager.GetActiveScene().path);
            AssignBootScene();
        }

        private static void AssignBootScene()
        {
            var bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath);
            if (bootScene == null)
                Debug.LogError($"BootScenePlayModeHelper: Boot scene not found at {BootScenePath}; services will be missing in play mode.");

            EditorSceneManager.playModeStartScene = bootScene;
        }
    }
}
