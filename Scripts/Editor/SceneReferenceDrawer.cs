using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement.Editor
{
    [CustomPropertyDrawer(typeof(SceneReference))]
    public class SceneReferenceDrawer : PropertyDrawer
    {
        private const string scenePropertyName = "Scene";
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

            if (property.FindPropertyRelative("LocalPhysicsMode") != null)
                height += physicsPropertyHeight + EditorGUIUtility.standardVerticalSpacing;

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

                DrawSceneValidation(ref rect, sceneAsset);

                rect.height = physicsPropertyHeight;
                var physicsProperty = property.FindPropertyRelative("LocalPhysicsMode");
                if (physicsProperty != null)
                    EditorGUI.PropertyField(rect, physicsProperty);
                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        private void DrawSceneValidation(ref Rect rect, SceneAsset sceneAsset)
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
            }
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
