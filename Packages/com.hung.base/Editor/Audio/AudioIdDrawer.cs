using Hung.Base;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Hung.Base.Editor
{
    /// <summary>Property drawer for <see cref="AudioId"/> fields.</summary>
    [CustomPropertyDrawer(typeof(AudioId))]
    public sealed class AudioIdDrawer : PropertyDrawer
    {
        private readonly AdvancedDropdownState dropdownState = new AdvancedDropdownState();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return StableIdField.GetHeight(property, StableIdEditorRegistry<AudioId>.Shared);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            StableIdField.Draw(position, property, label, StableIdEditorRegistry<AudioId>.Shared, dropdownState);
        }
    }
}
