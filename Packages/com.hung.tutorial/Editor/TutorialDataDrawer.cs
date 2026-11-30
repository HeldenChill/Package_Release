using System.Collections.Generic;
using Hung.Base;
using UnityEditor;
using UnityEngine;

namespace Hung.Tutorial.EditorTools
{
    /// <summary>Shows only the fields that apply to the selected action or loading type.</summary>
    [CustomPropertyDrawer(typeof(TutorialDataSO.ActionData))]
    [CustomPropertyDrawer(typeof(TutorialDataSO.LoadingData))]
    public sealed class TutorialDataDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (property.isExpanded)
                foreach (SerializedProperty child in VisibleChildren(property))
                    height += EditorGUI.GetPropertyHeight(child, true) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Rect row = position;
            row.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);
            if (!property.isExpanded) return;

            EditorGUI.indentLevel++;
            foreach (SerializedProperty child in VisibleChildren(property))
            {
                row.y = row.yMax + EditorGUIUtility.standardVerticalSpacing;
                row.height = EditorGUI.GetPropertyHeight(child, true);
                EditorGUI.PropertyField(row, child, true);
            }
            EditorGUI.indentLevel--;
        }

        private static IEnumerable<SerializedProperty> VisibleChildren(SerializedProperty property)
        {
            int type = property.FindPropertyRelative("Type").intValue;
            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            for (bool enter = true; child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end); enter = false)
                if (IsShown(child.name, type)) yield return child.Copy();
        }

        private static bool IsShown(string field, int type)
        {
            switch (field)
            {
                case nameof(TutorialDataSO.ActionData.Action):
                case nameof(TutorialDataSO.ActionData.Ease):
                    return type == (int)TUTORIAL_ACTION.HAND;
                case nameof(TutorialDataSO.ActionData.Description):
                    return type == (int)TUTORIAL_ACTION.SHOW_VIDEO;
                case nameof(TutorialDataSO.ActionData.Padding):
                case nameof(TutorialDataSO.ActionData.Offset):
                    return type == (int)TUTORIAL_ACTION.CALL_OUT;
                case "contentItemId":
                    return type == (int)TUTORIAL_ACTION.SHOW_CONTENT;
                case nameof(TutorialDataSO.ActionData.ContentString):
                    return type == (int)TUTORIAL_ACTION.SHOW_CONTENT_STRING;
                case nameof(TutorialDataSO.ActionData.Conditions):
                case nameof(TutorialDataSO.ActionData.AdvanceSteps):
                    return type == (int)TUTORIAL_ACTION.BRANCH;
                case nameof(TutorialDataSO.LoadingData.Video):
                case nameof(TutorialDataSO.LoadingData.VideoName):
                    return type == (int)TUTORIAL_LOADING.PREPARE_VIDEO;
                default:
                    return true;
            }
        }
    }
}
