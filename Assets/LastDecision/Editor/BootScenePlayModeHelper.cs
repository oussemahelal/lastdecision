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
    /// Stays out of the way of the Test Runner, whose PlayMode runs start from its own InitTestScene.
    /// </summary>
    [InitializeOnLoad]
    internal static class BootScenePlayModeHelper
    {
        private const string BootScenePath = "Assets/LastDecision/Scenes/Boot.unity";
        private const string TestRunnerSceneMarker = "InitTestScene";

        static BootScenePlayModeHelper()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
                return;

            string activeScenePath = SceneManager.GetActiveScene().path;
            if (activeScenePath.Contains(TestRunnerSceneMarker))
            {
                EditorSceneManager.playModeStartScene = null;
                SessionState.EraseString(GameRoot.EditorStartSceneKey);
                return;
            }

            var bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath);
            if (bootScene == null)
                Debug.LogError($"BootScenePlayModeHelper: Boot scene not found at {BootScenePath}; services will be missing in play mode.");

            SessionState.SetString(GameRoot.EditorStartSceneKey, activeScenePath);
            EditorSceneManager.playModeStartScene = bootScene;
        }
    }
}
