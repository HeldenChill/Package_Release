using Hung.Base;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Hung.Base.Editor
{
    /// <summary>Property drawer for <see cref="ItemId"/> fields.</summary>
    [CustomPropertyDrawer(typeof(ItemId))]
    public sealed class ItemIdDrawer : PropertyDrawer
    {
        private readonly AdvancedDropdownState dropdownState = new AdvancedDropdownState();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return StableIdField.GetHeight(property, ItemIdEditorRegistry.Shared.Core);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            StableIdField.Draw(position, property, label, ItemIdEditorRegistry.Shared.Core, dropdownState);
        }
    }
}
