using System.Collections.Generic;
using LastDecision.Narrative;
using UnityEditor;
using UnityEngine;

namespace LastDecision.Tests.EditMode
{
    /// <summary>Builds in-memory story assets for tests. Call <see cref="Dispose"/> in TearDown.</summary>
    internal sealed class StoryTestData
    {
        private readonly List<Object> createdAssets = new();

        public DecisionEventSO CreateEvent(string id)
        {
            var decisionEvent = ScriptableObject.CreateInstance<DecisionEventSO>();
            decisionEvent.name = id;
            createdAssets.Add(decisionEvent);

            var serialized = new SerializedObject(decisionEvent);
            serialized.FindProperty("id").stringValue = id;
            serialized.FindProperty("title").stringValue = id;
            serialized.FindProperty("options").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return decisionEvent;
        }

        public void AddOption(DecisionEventSO decisionEvent, string id, StatDelta effects, DecisionEventSO nextEvent, bool advancesDay = false)
        {
            var serialized = new SerializedObject(decisionEvent);
            SerializedProperty options = serialized.FindProperty("options");
            int index = options.arraySize;
            options.arraySize = index + 1;

            SerializedProperty option = options.GetArrayElementAtIndex(index);
            option.FindPropertyRelative("id").stringValue = id;
            option.FindPropertyRelative("title").stringValue = id;
            option.FindPropertyRelative("nextEvent").objectReferenceValue = nextEvent;
            option.FindPropertyRelative("advancesDay").boolValue = advancesDay;

            SerializedProperty delta = option.FindPropertyRelative("effects");
            delta.FindPropertyRelative("money").intValue = effects.Money;
            delta.FindPropertyRelative("reputation").intValue = effects.Reputation;
            delta.FindPropertyRelative("influence").intValue = effects.Influence;
            delta.FindPropertyRelative("stress").intValue = effects.Stress;
            delta.FindPropertyRelative("energy").intValue = effects.Energy;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public StoryConfigSO CreateConfig(DecisionEventSO startEvent, PlayerState startingStats, int minimumEnergyOnNewDay, params DecisionEventSO[] events)
        {
            var config = ScriptableObject.CreateInstance<StoryConfigSO>();
            createdAssets.Add(config);

            var serialized = new SerializedObject(config);
            serialized.FindProperty("startEvent").objectReferenceValue = startEvent;
            serialized.FindProperty("minimumEnergyOnNewDay").intValue = minimumEnergyOnNewDay;

            SerializedProperty eventList = serialized.FindProperty("events");
            eventList.arraySize = events.Length;
            for (int i = 0; i < events.Length; i++)
                eventList.GetArrayElementAtIndex(i).objectReferenceValue = events[i];

            SerializedProperty stats = serialized.FindProperty("startingStats");
            stats.FindPropertyRelative("day").intValue = startingStats.day;
            stats.FindPropertyRelative("money").intValue = startingStats.money;
            stats.FindPropertyRelative("reputation").intValue = startingStats.reputation;
            stats.FindPropertyRelative("influence").intValue = startingStats.influence;
            stats.FindPropertyRelative("stress").intValue = startingStats.stress;
            stats.FindPropertyRelative("energy").intValue = startingStats.energy;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        public void Dispose()
        {
            foreach (Object asset in createdAssets)
                Object.DestroyImmediate(asset);

            createdAssets.Clear();
        }
    }
}
