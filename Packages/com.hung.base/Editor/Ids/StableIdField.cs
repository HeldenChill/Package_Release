using System;
using Hung.Base;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Hung.Base.Editor
{
    /// <summary>Reusable IMGUI drawer for typed stable identifiers with search and dropdown support.</summary>
    public static class StableIdField
    {
        private const string ValueField = "value";

        private static float ErrorHeight => EditorGUIUtility.singleLineHeight * 2f;

        /// <summary>Gets the height <see cref="Draw{TId}"/> needs for the property.</summary>
        public static float GetHeight<TId>(SerializedProperty property, StableIdEditorRegistry<TId> registry)
            where TId : struct, IStableId, IEquatable<TId>
        {
            float height = EditorGUIUtility.singleLineHeight;
            return IsMissing((TId)property.boxedValue, registry)
                ? height + ErrorHeight + EditorGUIUtility.standardVerticalSpacing
                : height;
        }

        /// <summary>Draws a property field for a typed stable identifier.</summary>
        /// <typeparam name="TId">The identifier struct type; its raw string must serialize as <c>value</c>.</typeparam>
        public static void Draw<TId>(
            Rect position,
            SerializedProperty property,
            GUIContent label,
            StableIdEditorRegistry<TId> registry,
            AdvancedDropdownState state) where TId : struct, IStableId, IEquatable<TId>
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));

            TId current = (TId)property.boxedValue;
            if (IsMissing(current, registry))
            {
                Rect box = position;
                box.height = ErrorHeight;
                EditorGUI.HelpBox(box, $"Missing {typeof(TId).Name} '{current.Value}' in registered definitions.", MessageType.Error);
                position.yMin = box.yMax + EditorGUIUtility.standardVerticalSpacing;
            }

            label = EditorGUI.BeginProperty(position, label, property);
            Rect field = EditorGUI.PrefixLabel(position, label);
            string display = property.hasMultipleDifferentValues ? "-" : current.IsValid ? current.Value : "<none>";
            if (EditorGUI.DropdownButton(field, new GUIContent(display), FocusType.Keyboard))
            {
                // The popup outlives this GUI call; the drawn property iterator does not.
                SerializedProperty target = property.Copy();
                new StableIdAdvancedDropdown<TId>(state, registry.GetOptions(), current, selected =>
                {
                    target.serializedObject.Update();
                    target.FindPropertyRelative(ValueField).stringValue = selected.Value;
                    target.serializedObject.ApplyModifiedProperties();
                }).Show(field);
            }
            EditorGUI.EndProperty();
        }

        private static bool IsMissing<TId>(TId id, StableIdEditorRegistry<TId> registry)
            where TId : struct, IStableId, IEquatable<TId>
        {
            return id.IsValid && registry.IsUnknown(id);
        }
    }
}
