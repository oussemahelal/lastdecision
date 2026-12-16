using LastDecision.Scripts.Core;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace LastDecision.Core
{
    /// <summary>
    /// Opens the main game scene on request, generating it first if it does not exist.
    /// Menu-only: it never runs automatically, so it cannot replace the scene being edited.
    /// </summary>
    public static class AutoSceneCreator
    {
        [MenuItem("LastDecision/Open Main Scene")]
        private static void OpenMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneBootstrap.MainScenePath) == null)
                SceneBootstrap.CreateScene();

            EditorSceneManager.OpenScene(SceneBootstrap.MainScenePath);
        }
    }
}
