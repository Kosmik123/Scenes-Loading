using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement.Editor
{
    [CustomPropertyDrawer(typeof(Scene))]
    public class ScenePropertyDrawer : PropertyDrawer
    {
        private const string SceneHandlePropertyName = "m_Handle";
        private static readonly System.Type SceneType = typeof(Scene);
        private static readonly MethodInfo GetNameMethodInfo = SceneType.GetMethod("GetNameInternal", BindingFlags.NonPublic | BindingFlags.Static);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var sceneHandleProperty = property.FindPropertyRelative(SceneHandlePropertyName);
            if (sceneHandleProperty == null)
                return;
            
            var sceneHandleValueProperty = sceneHandleProperty.FindPropertyRelative("m_Value");
            if (sceneHandleValueProperty == null)
                return;

            var sceneHandle = sceneHandleValueProperty.entityIdValue;
            var sceneName = sceneHandle != 0 ? GetNameMethodInfo.Invoke(default, new object[] { sceneHandle }) as string : "None";
            EditorGUI.LabelField(position, sceneName);
        }
    }
}
