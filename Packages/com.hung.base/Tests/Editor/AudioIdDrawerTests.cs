using Hung.Base;
using Hung.Base.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hung.Base.Editor.Tests
{
    public sealed class IdHolder : ScriptableObject
    {
        public AudioId Sound;
        public ItemId Item;
    }

    public sealed class AudioIdDrawerTests
    {
        [TestCase("Sound")]
        [TestCase("Item")]
        public void PropertyDrawers_AreResolvedByUnity(string path)
        {
            var holder = ScriptableObject.CreateInstance<IdHolder>();
            try
            {
                SerializedProperty property = new SerializedObject(holder).FindProperty(path);
                property.isExpanded = true;
                float oneLine = EditorGUIUtility.singleLineHeight;
                Assert.That(EditorGUI.GetPropertyHeight(property, true), Is.EqualTo(oneLine),
                    "Default struct drawing would add a child row.");

                property.FindPropertyRelative("value").stringValue = "zz.missing_id";
                Assert.That(EditorGUI.GetPropertyHeight(property, true), Is.GreaterThan(oneLine * 2f),
                    "Unknown ids reserve room for the error box.");
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }
    }
}
