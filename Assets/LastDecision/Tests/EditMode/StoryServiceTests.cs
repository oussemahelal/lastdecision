using System.Text.RegularExpressions;
using LastDecision.Core;
using LastDecision.Narrative;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastDecision.Tests.EditMode
{
    public sealed class StoryServiceTests
    {
        private StoryTestData data;
        private DecisionEventSO morning;
        private DecisionEventSO evening;
        private StoryConfigSO config;

        [SetUp]
        public void SetUp()
        {
            data = new StoryTestData();
            morning = data.CreateEvent("morning");
            evening = data.CreateEvent("evening");
            data.AddOption(morning, "work", new StatDelta(500, -8, 5, 12, -10), evening);
            data.AddOption(evening, "sleep", new StatDelta(0, 0, 0, -12, 30), morning, advancesDay: true);

            var start = new PlayerState { day = 1, money = 1200, reputation = 50, influence = 20, stress = 15, energy = 100 };
            config = data.CreateConfig(morning, start, 20, morning, evening);
        }

        [TearDown]
        public void TearDown() => data.Dispose();

        [Test]
        public void NewGame_UsesStartingStatsAndStartEvent()
        {
            var story = new StoryService(config);

            Assert.AreSame(morning, story.CurrentEvent);
            Assert.AreEqual(1200, story.Player.money);
            Assert.AreEqual(1, story.Player.day);
        }

        [Test]
        public void NewGame_DoesNotShareStateWithConfig()
        {
            var story = new StoryService(config);
            story.Player.money = 1;

            Assert.AreEqual(1200, config.StartingStats.money);
        }

        [Test]
        public void Choose_AppliesEffectsAndMovesToNextEvent()
        {
            var story = new StoryService(config);
            int changes = 0;
            story.StoryChanged += () => changes++;

            bool accepted = story.Choose(morning.Options[0]);

            Assert.IsTrue(accepted);
            Assert.AreSame(evening, story.CurrentEvent);
            Assert.AreEqual(1700, story.Player.money);
            Assert.AreEqual(42, story.Player.reputation);
            Assert.AreEqual(25, story.Player.influence);
            Assert.AreEqual(27, story.Player.stress);
            Assert.AreEqual(90, story.Player.energy);
            Assert.AreEqual(1, story.Player.day);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void Choose_AdvancingDay_IncrementsDayAndRestoresMinimumEnergy()
        {
            var story = new StoryService(config);
            story.Choose(morning.Options[0]);
            story.Player.energy = 0;

            story.Choose(evening.Options[0]);

            Assert.AreEqual(2, story.Player.day);
            // 0 + 30 from the option, then raised to at least the configured minimum (20): stays 30.
            Assert.AreEqual(30, story.Player.energy);
            Assert.AreSame(morning, story.CurrentEvent);
        }

        [Test]
        public void Choose_AdvancingDay_EnforcesMinimumEnergy()
        {
            var lowEnergyEvening = data.CreateEvent("lowEvening");
            data.AddOption(lowEnergyEvening, "collapse", new StatDelta(0, 0, 0, 0, -50), morning, advancesDay: true);
            var start = new PlayerState { energy = 10 };
            var lowConfig = data.CreateConfig(lowEnergyEvening, start, 20, lowEnergyEvening, morning);
            var story = new StoryService(lowConfig);

            story.Choose(lowEnergyEvening.Options[0]);

            Assert.AreEqual(20, story.Player.energy);
        }

        [Test]
        public void Choose_StatsAreClamped()
        {
            var story = new StoryService(config);
            story.Player.reputation = 3;
            story.Player.money = 0;

            story.Choose(morning.Options[0]);

            Assert.AreEqual(0, story.Player.reputation);
            Assert.GreaterOrEqual(story.Player.money, 0);
        }

        [Test]
        public void Choose_OptionFromAnotherEvent_IsRejected()
        {
            var story = new StoryService(config);
            LogAssert.Expect(LogType.Warning, new Regex("is not part of the current event"));

            bool accepted = story.Choose(evening.Options[0]);

            Assert.IsFalse(accepted);
            Assert.AreSame(morning, story.CurrentEvent);
            Assert.AreEqual(1, story.Player.day);
        }

        [Test]
        public void RequestDecision_OnlyForCurrentEvent()
        {
            var story = new StoryService(config);
            DecisionEventSO requested = null;
            story.DecisionRequested += e => requested = e;

            Assert.IsFalse(story.RequestDecision(evening));
            Assert.IsNull(requested);

            Assert.IsTrue(story.RequestDecision(morning));
            Assert.AreSame(morning, requested);
        }

        [Test]
        public void SaveData_RoundTrip_RestoresStatsAndEvent()
        {
            var story = new StoryService(config);
            story.Choose(morning.Options[0]);
            SaveData save = story.CreateSaveData();

            var restored = new StoryService(config);
            restored.Restore(save);

            Assert.AreSame(evening, restored.CurrentEvent);
            Assert.AreEqual(story.Player.money, restored.Player.money);
            Assert.AreEqual(story.Player.stress, restored.Player.stress);
        }

        [Test]
        public void Restore_UnknownEvent_FallsBackToStartEvent()
        {
            var story = new StoryService(config);
            LogAssert.Expect(LogType.Warning, new Regex("does not exist"));

            story.Restore(new SaveData { player = new PlayerState { money = 5 }, currentEventId = "deleted-event" });

            Assert.AreSame(morning, story.CurrentEvent);
            Assert.AreEqual(5, story.Player.money);
        }
    }
}
