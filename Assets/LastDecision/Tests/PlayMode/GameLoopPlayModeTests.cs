using System;
using System.Collections;
using System.IO;
using LastDecision.Core;
using LastDecision.Gameplay;
using LastDecision.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastDecision.Tests.PlayMode
{
    /// <summary>
    /// End-to-end check of the shipped scenes: Boot loads Main, the decision loop runs through a full day,
    /// the HUD updates, and a restart restores the saved progress.
    /// </summary>
    public sealed class GameLoopPlayModeTests
    {
        private const string BootScenePath = "Assets/LastDecision/Scenes/Boot.unity";
        private const string MainScenePath = "Assets/LastDecision/Scenes/Main.unity";
        private const float TimeoutSeconds = 15f;

        private string savePath;
        private string backupPath;

        [SetUp]
        public void SetUp()
        {
            // Never touch the developer's real progress: park any existing save and restore it afterwards.
            savePath = Path.Combine(Application.persistentDataPath, SaveService.FileName);
            backupPath = savePath + ".playmodetest";
            if (File.Exists(backupPath))
                File.Delete(backupPath);
            if (File.Exists(savePath))
                File.Move(savePath, backupPath);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameRoot.Instance != null)
                Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;

            if (File.Exists(savePath))
                File.Delete(savePath);
            if (File.Exists(backupPath))
                File.Move(backupPath, savePath);
        }

        [UnityTest]
        public IEnumerator Boot_LoadsMainWithoutMissingScripts()
        {
            yield return BootGame();

            Assert.AreEqual(MainScenePath, SceneManager.GetActiveScene().path);
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current);
            AssertNoMissingScripts(SceneManager.GetActiveScene());
            AssertNoMissingScripts(GameRoot.Instance.gameObject.scene);
        }

        [UnityTest]
        public IEnumerator FullDay_UpdatesStatsAdvancesDayAndRestoresAfterRestart()
        {
            yield return BootGame();
            GameRoot.Instance.ResetGame();
            yield return null;

            // Option 0 of each event: take (+500 money, -8 rep, +5 infl, +12 stress, -10 energy),
            // protect (+3, +6, +10), help (+6, +4, -3, -20), sleep (-12 stress, +30 energy, next day).
            string[] expectedEvents = { "morning", "client", "street", "endday" };
            foreach (string eventId in expectedEvents)
            {
                Assert.AreEqual(eventId, GameRoot.Instance.Story.CurrentEvent.Id);
                yield return MakeFirstChoice();
            }

            var player = GameRoot.Instance.Story.Player;
            Assert.AreEqual(2, player.day);
            Assert.AreEqual(1700, player.money);
            Assert.AreEqual(51, player.reputation);
            Assert.AreEqual(35, player.influence);
            Assert.AreEqual(22, player.stress);
            Assert.AreEqual(100, player.energy);
            Assert.AreEqual("morning", GameRoot.Instance.Story.CurrentEvent.Id);

            string stats = FindStatsText().text;
            StringAssert.Contains("DAY 2", stats);
            StringAssert.Contains("MONEY $1700", stats);

            Assert.IsTrue(File.Exists(savePath), "Decisions should write the save file.");

            // Restart: tear down the persistent root and boot again from disk.
            Object.Destroy(GameRoot.Instance.gameObject);
            yield return null;
            yield return BootGame();

            var restored = GameRoot.Instance.Story.Player;
            Assert.AreEqual(2, restored.day);
            Assert.AreEqual(1700, restored.money);
            Assert.AreEqual(22, restored.stress);
            Assert.AreEqual("morning", GameRoot.Instance.Story.CurrentEvent.Id);
        }

        [UnityTest]
        public IEnumerator OpenDecision_BlocksASecondInteraction()
        {
            yield return BootGame();
            GameRoot.Instance.ResetGame();
            yield return null;

            WorldInteractable trigger = FindAvailableTrigger();
            Assert.IsTrue(trigger.Interact());
            Assert.AreEqual(GameState.Interacting, GameRoot.Instance.State.Current);
            Assert.IsFalse(GameRoot.IsGameplayActive);
            Assert.IsFalse(trigger.Interact(), "A second interaction must be rejected while a decision is open.");

            yield return ClickFirstOption();
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current);
        }

        private static IEnumerator BootGame()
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

        private static IEnumerator MakeFirstChoice()
        {
            WorldInteractable trigger = FindAvailableTrigger();
            Assert.IsTrue(trigger.Interact(), $"Interacting with {trigger.name} should open its decision.");
            Assert.AreEqual(GameState.Interacting, GameRoot.Instance.State.Current);
            yield return ClickFirstOption();
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.State.Current);
            // Option buttons are destroyed at the end of the frame; let that happen before the next decision.
            yield return null;
        }

        private static IEnumerator ClickFirstOption()
        {
            yield return null;
            var ui = Object.FindAnyObjectByType<DecisionUI>();
            Assert.IsNotNull(ui, "DecisionUI should be in the scene.");
            Button[] buttons = ui.GetComponentsInChildren<Button>(false);
            Assert.IsNotEmpty(buttons, "The decision panel should show option buttons.");
            buttons[0].onClick.Invoke();
        }

        private static WorldInteractable FindAvailableTrigger()
        {
            foreach (WorldInteractable trigger in Object.FindObjectsByType<WorldInteractable>(FindObjectsInactive.Exclude))
            {
                if (GameRoot.Instance.Story.IsCurrent(GetEvent(trigger)))
                    return trigger;
            }

            Assert.Fail($"No interactable for current event '{GameRoot.Instance.Story.CurrentEvent.Id}'.");
            return null;
        }

        private static Narrative.DecisionEventSO GetEvent(WorldInteractable trigger)
        {
            // The field is private by design; tests read it the same way the scene does.
            var field = typeof(WorldInteractable).GetField("decisionEvent",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (Narrative.DecisionEventSO)field.GetValue(trigger);
        }

        private static TMP_Text FindStatsText()
        {
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
            {
                if (text.name == "Stats")
                    return text;
            }

            Assert.Fail("Stats text not found.");
            return null;
        }

        private static void AssertNoMissingScripts(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    foreach (Component component in child.GetComponents<Component>())
                        Assert.IsNotNull(component, $"Missing script on '{child.name}' in {scene.path}.");
                }
            }
        }

        private static string DescribeGameState()
        {
            GameRoot root = GameRoot.Instance;
            string rootState = root == null ? "GameRoot: none" : $"GameRoot state: {root.State?.Current.ToString() ?? "not initialized"}";
            return $"{rootState}; active scene: '{SceneManager.GetActiveScene().path}'; loaded scenes: {SceneManager.sceneCount}.";
        }

        private static IEnumerator WaitFor(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"Timed out waiting for {description}. {DescribeGameState()}");
                yield return null;
            }
        }
    }
}
