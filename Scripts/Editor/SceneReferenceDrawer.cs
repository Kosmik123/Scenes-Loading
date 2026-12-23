using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement.Editor
{
    [CustomPropertyDrawer(typeof(SceneReference))]
    public class SceneReferenceDrawer : PropertyDrawer
    {
        private const string scenePropertyName = "scene";
        private const string localPhysicsModePropertyName = "localPhysicsMode";

        private readonly float scenePropertyHeight = EditorGUIUtility.singleLineHeight;
        private readonly float physicsPropertyHeight = EditorGUIUtility.singleLineHeight;
        private const float warningHelpboxHeight = 38;
        private readonly float addSceneToBuildSettingsButtonHeight = 20;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight + 1f;
            if (property.isExpanded == false)
                return height;

            height += scenePropertyHeight + EditorGUIUtility.standardVerticalSpacing;
            var sceneProperty = property.FindPropertyRelative(scenePropertyName);

            if (property.FindPropertyRelative(localPhysicsModePropertyName) != null)
                height += physicsPropertyHeight + EditorGUIUtility.standardVerticalSpacing;

            var sceneAsset = sceneProperty.objectReferenceValue as SceneAsset;
            if (sceneAsset == null)
            {
                height += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
                return height;
            }

            int sceneIndex = GetSceneIndex(sceneAsset);
            if (sceneIndex <= 0)
            {
                height += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
                if (sceneIndex < 0)
                    height += addSceneToBuildSettingsButtonHeight + EditorGUIUtility.standardVerticalSpacing;
            }
            else if (IsDuplicate(property, sceneAsset))
            {
                height += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
            }

            return height;
        }

        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(rect, label, property);

            var sceneProperty = property.FindPropertyRelative(scenePropertyName);
            var sceneAsset = sceneProperty.objectReferenceValue as SceneAsset;
            string title = sceneAsset ? sceneAsset.name : "No scene";

            rect.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, title);
            rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                rect.height = scenePropertyHeight;
                EditorGUI.ObjectField(rect, sceneProperty);
                rect.y += scenePropertyHeight + EditorGUIUtility.standardVerticalSpacing;

                DrawSceneValidation(ref rect, property, sceneAsset);

                rect.height = physicsPropertyHeight;
                var physicsProperty = property.FindPropertyRelative(localPhysicsModePropertyName);
                if (physicsProperty != null)
                    EditorGUI.PropertyField(rect, physicsProperty);
                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        private void DrawSceneValidation(ref Rect rect, SerializedProperty property, SceneAsset sceneAsset)
        {
            if (sceneAsset == null)
            {
                rect.height = warningHelpboxHeight;
                EditorGUI.HelpBox(rect, "Scene is missing.", MessageType.Error);
                rect.y += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
                return;
            }

            int sceneIndex = GetSceneIndex(sceneAsset);
            if (sceneIndex < 0)
            {
                rect.height = warningHelpboxHeight;
                EditorGUI.HelpBox(rect, $"Scene '{sceneAsset.name}' is not added to Build Settings.", MessageType.Error);
                rect.y += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
                rect.height = addSceneToBuildSettingsButtonHeight;

                if (GUI.Button(rect, "Add scene to Build Settings"))
                    AddSceneToBuildSettings(sceneAsset);

                rect.y += addSceneToBuildSettingsButtonHeight + EditorGUIUtility.standardVerticalSpacing;
                return;
            }

            if (sceneIndex == 0)
            {
                rect.height = warningHelpboxHeight;
                EditorGUI.HelpBox(rect, "Scene Build Index = 0. Index 0 is reserved for the Boot scene.", MessageType.Error);
                rect.y += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
                return;
            }

            if (IsDuplicate(property, sceneAsset))
            {
                rect.height = warningHelpboxHeight;
                EditorGUI.HelpBox(rect, $"Duplicate scene '{sceneAsset.name}' with the same LocalPhysicsMode.", MessageType.Warning);
                rect.y += warningHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;
            }
        }

        private static bool IsDuplicate(SerializedProperty property, SceneAsset sceneAsset)
        {
            string path = property.propertyPath;
            int openBracket = path.LastIndexOf('[');
            int closeBracket = path.LastIndexOf(']');
            if (openBracket < 0 || closeBracket <= openBracket)
                return false;

            string indexText = path.Substring(openBracket + 1, closeBracket - openBracket - 1);
            if (int.TryParse(indexText, out int currentIndex) == false || currentIndex <= 0)
                return false;

            int arrayDot = path.LastIndexOf(".Array.data[", System.StringComparison.Ordinal);
            if (arrayDot < 0)
                return false;

            var arrayProperty = property.serializedObject.FindProperty(path.Substring(0, arrayDot));
            if (arrayProperty == null || arrayProperty.isArray == false)
                return false;

            var currentPhysics = property.FindPropertyRelative(localPhysicsModePropertyName);
            int currentPhysicsMask = currentPhysics != null ? currentPhysics.intValue & 3 : 0;

            for (int i = 0; i < currentIndex; i++)
            {
                var other = arrayProperty.GetArrayElementAtIndex(i);
                var otherScene = other.FindPropertyRelative(scenePropertyName)?.objectReferenceValue as SceneAsset;
                if (otherScene != sceneAsset)
                    continue;

                var otherPhysics = other.FindPropertyRelative(localPhysicsModePropertyName);
                int otherPhysicsMask = otherPhysics != null ? otherPhysics.intValue & 3 : 0;
                if (otherPhysicsMask == currentPhysicsMask)
                    return true;
            }

            return false;
        }

        private static void AddSceneToBuildSettings(SceneAsset sceneAsset)
        {
            string scenePath = AssetDatabase.GetAssetPath(sceneAsset);
            var oldScenes = EditorBuildSettings.scenes;
            var newScenes = new EditorBuildSettingsScene[oldScenes.Length + 1];
            System.Array.Copy(oldScenes, newScenes, oldScenes.Length);
            newScenes[oldScenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = newScenes;
        }

        public static int GetSceneIndex(SceneAsset scene)
        {
            string fullPath = AssetDatabase.GetAssetPath(scene);
            return SceneUtility.GetBuildIndexByScenePath(fullPath);
        }
    }
}
