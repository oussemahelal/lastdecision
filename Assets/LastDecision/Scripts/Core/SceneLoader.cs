using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastDecision.Core
{
    /// <summary>
    /// Loads gameplay scenes asynchronously (Single mode) and moves the game through the Loading state.
    /// </summary>
    public sealed class SceneLoader
    {
        private readonly GameStateMachine stateMachine;

        public SceneLoader(GameStateMachine stateMachine)
        {
            this.stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));
        }

        public event Action<string> LoadStarted;
        public event Action<float> LoadProgress;
        public event Action<string> LoadCompleted;

        public bool IsLoading { get; private set; }

        /// <param name="scenePath">Project-relative path of a scene in Build Settings, e.g. Assets/LastDecision/Scenes/Main.unity.</param>
        public async Awaitable LoadSceneAsync(string scenePath, CancellationToken cancellationToken)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"SceneLoader: already loading a scene; ignored request for '{scenePath}'.");
                return;
            }

            if (SceneUtility.GetBuildIndexByScenePath(scenePath) < 0)
            {
                Debug.LogError($"SceneLoader: '{scenePath}' is not in Build Settings.");
                return;
            }

            if (!stateMachine.TryTransitionTo(GameState.Loading))
                return;

            IsLoading = true;
            LoadStarted?.Invoke(scenePath);

            try
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
                while (!operation.isDone)
                {
                    // Unity reports 0..0.9 while loading; activation covers the rest.
                    LoadProgress?.Invoke(Mathf.Clamp01(operation.progress / 0.9f));
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
            }
            finally
            {
                IsLoading = false;
            }

            LoadProgress?.Invoke(1f);
            stateMachine.TryTransitionTo(GameState.Playing);
            LoadCompleted?.Invoke(scenePath);
        }
    }
}
