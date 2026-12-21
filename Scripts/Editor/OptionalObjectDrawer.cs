using UnityEditor;
using UnityEngine;

namespace Bipolar.SceneManagement.Editor
{
    [CustomPropertyDrawer(typeof(Optional<>))]
    public class OptionalObjectDrawer : PropertyDrawer
    {
        private const int ToggleWidth = 18;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(rect, label, property);
            var useProperty = property.FindPropertyRelative("use");
            var valueProperty = property.FindPropertyRelative("_value");

            float labelWidth = EditorGUIUtility.labelWidth;
            var labelRect = rect;
            labelRect.width = labelWidth;
            EditorGUI.LabelField(labelRect, label);

            var useRect = rect;
            useRect.x += labelWidth + 2f;
            useRect.width = ToggleWidth;

            EditorGUI.BeginChangeCheck();
            bool valueIsUsed = EditorGUI.Toggle(useRect, useProperty.boolValue);
            useProperty.boolValue = valueIsUsed;
            bool hasChanged = EditorGUI.EndChangeCheck();

            if (valueIsUsed)
            {
                var valueRect = rect;
                float valueRectX = labelWidth + 2f + ToggleWidth + 2f;
                valueRect.x += valueRectX;
                valueRect.height -= 2f;
                valueRect.y += 1f;
                valueRect.width -= valueRectX;

                EditorGUI.BeginChangeCheck();
                EditorGUI.PropertyField(valueRect, valueProperty, GUIContent.none);
                hasChanged |= EditorGUI.EndChangeCheck();
            }

            if (hasChanged)
                property.serializedObject.ApplyModifiedProperties();

            EditorGUI.EndProperty();
        }
    }
}
