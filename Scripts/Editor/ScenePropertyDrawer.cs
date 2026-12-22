using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement.Editor
{
    [CustomPropertyDrawer(typeof(Scene))]
    public class ScenePropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            string sceneName = "None";
            if (TryGetScene(property, out var scene) && scene.IsValid() && string.IsNullOrEmpty(scene.name) == false)
                sceneName = scene.name;

            EditorGUI.LabelField(position, label, new GUIContent(sceneName));
        }

        private bool TryGetScene(SerializedProperty property, out Scene scene)
        {
            scene = default;
            if (fieldInfo == null)
                return false;

            object target = property.serializedObject.targetObject;
            if (target == null)
                return false;

            object value = fieldInfo.GetValue(target);
            if (value is Scene directScene)
            {
                scene = directScene;
                return true;
            }

            if (value is System.Collections.IList list && TryGetArrayIndex(property.propertyPath, out int index))
            {
                if (index >= 0 && index < list.Count && list[index] is Scene listScene)
                {
                    scene = listScene;
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetArrayIndex(string propertyPath, out int index)
        {
            index = -1;
            int openBracket = propertyPath.LastIndexOf('[');
            int closeBracket = propertyPath.LastIndexOf(']');
            if (openBracket < 0 || closeBracket <= openBracket)
                return false;

            string indexText = propertyPath.Substring(openBracket + 1, closeBracket - openBracket - 1);
            return int.TryParse(indexText, out index);
        }
    }
}
