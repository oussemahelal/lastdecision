using System;
using System.Collections;
using System.IO;
using LastDecision.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastDecision.Tests.PlayMode
{
    /// <summary>Shared helpers for PlayMode tests that run the shipped Boot and Main scenes.</summary>
    internal static class PlayModeTestSupport
    {
        public const string BootScenePath = "Assets/LastDecision/Scenes/Boot.unity";
        public const string MainScenePath = "Assets/LastDecision/Scenes/Main.unity";
        private const float TimeoutSeconds = 15f;

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveService.FileName);
        private static string BackupPath => SavePath + ".playmodetest";

        /// <summary>Never touch the developer's real progress: park any existing save until <see cref="RestoreSave"/>.</summary>
        public static void ParkSave()
        {
            if (File.Exists(BackupPath))
                File.Delete(BackupPath);
            if (File.Exists(SavePath))
                File.Move(SavePath, BackupPath);
        }

        public static IEnumerator ShutdownAndRestoreSave()
        {
            if (GameRoot.Instance != null)
                Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;

            if (File.Exists(SavePath))
                File.Delete(SavePath);
            if (File.Exists(BackupPath))
                File.Move(BackupPath, SavePath);
        }

        public static IEnumerator BootGame()
        {
            // Start from a clean slate: an existing root would make the freshly loaded Boot copy destroy itself.
            if (GameRoot.Instance != null)
            {
                Object.Destroy(GameRoot.Instance.gameObject);
                yield return null;
            }

            SceneManager.LoadScene(BootScenePath, LoadSceneMode.Single);
            yield return WaitFor(() => GameRoot.Instance != null
                                       && GameRoot.Instance.State.Current == GameState.Playing
                                       && SceneManager.GetActiveScene().path == MainScenePath,
                "Boot -> Main");
        }

        public static IEnumerator WaitFor(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"Timed out waiting for {description}. {DescribeGameState()}");
                yield return null;
            }
        }

        public static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        public static GameObject FindPlayer()
        {
            GameObject player = GameObject.FindWithTag("Player");
            Assert.IsNotNull(player, "Player (tagged 'Player') not found in Main.");
            return player;
        }

        /// <summary>Moves a CharacterController-driven object without the controller undoing the move.</summary>
        public static void Teleport(GameObject player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
        }

        private static string DescribeGameState()
        {
            GameRoot root = GameRoot.Instance;
            string rootState = root == null ? "GameRoot: none" : $"GameRoot state: {root.State?.Current.ToString() ?? "not initialized"}";
            return $"{rootState}; active scene: '{SceneManager.GetActiveScene().path}'; loaded scenes: {SceneManager.sceneCount}.";
        }
    }
}
