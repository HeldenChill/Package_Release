using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hung.Base.Editor.Tests
{
    public sealed class SerializedDictionaryHolder : ScriptableObject
    {
        public SerializedDictionary<ItemId, int> Map = new();
    }

    public sealed class SerializedDictionaryTests
    {
        private SerializedDictionaryHolder holder;

        [SetUp]
        public void SetUp() => holder = ScriptableObject.CreateInstance<SerializedDictionaryHolder>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(holder);

        [Test]
        public void RoundTrips_ThroughUnitySerialization()
        {
            holder.Map.Value[ItemId.Parse("base.gold")] = 5;
            SerializedDictionaryHolder copy = Object.Instantiate(holder);
            try { Assert.That(copy.Map.Value[ItemId.Parse("base.gold")], Is.EqualTo(5)); }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void DuplicateInspectorRow_SurvivesUntilFixed()
        {
            holder.Map.Value[ItemId.Parse("base.gold")] = 5;
            var so = new SerializedObject(holder);
            SerializedProperty entries = so.FindProperty("Map.entries");
            entries.arraySize = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Update();
            Assert.That(entries.arraySize, Is.EqualTo(2));
            Assert.That(holder.Map.Value.Count, Is.EqualTo(1));
        }
    }
}
