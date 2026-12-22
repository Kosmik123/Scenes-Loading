using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bipolar.SceneManagement.Editor
{
    internal sealed class LoadingSettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/Bipolar/Scene Management";
        private const string DefaultAssetPath = "Assets/Resources/" + LoadingSettings.AssetName + ".asset";

        private UnityEditor.Editor cachedEditor;

        private LoadingSettingsProvider(string path, SettingsScope scope)
            : base(path, scope)
        { }

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new LoadingSettingsProvider(SettingsPath, SettingsScope.Project)
            {
                keywords = new[] { "Bipolar", "Scene", "Loading", "Boot", "Context", "Strategy" },
            };
        }

        public override void OnGUI(string searchContext)
        {
            var settings = GetOrCreateSettingsAsset();
            if (settings == null)
                return;

            EditorGUILayout.Space();
            UnityEditor.Editor.CreateCachedEditor(settings, null, ref cachedEditor);
            if (cachedEditor)
                cachedEditor.OnInspectorGUI();

            EditorGUILayout.Space();
            if (GUILayout.Button("Ping Asset", GUILayout.Width(120f)))
                EditorGUIUtility.PingObject(settings);
        }

        public override void OnDeactivate()
        {
            if (cachedEditor)
                Object.DestroyImmediate(cachedEditor);
        }

        private static LoadingSettings GetOrCreateSettingsAsset()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(LoadingSettings)}");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<LoadingSettings>(path);
            }

            string directory = Path.GetDirectoryName(DefaultAssetPath);
            if (string.IsNullOrEmpty(directory) == false && Directory.Exists(directory) == false)
                Directory.CreateDirectory(directory);

            var settings = ScriptableObject.CreateInstance<LoadingSettings>();
            AssetDatabase.CreateAsset(settings, DefaultAssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }

    internal sealed class LoadingSettingsDuplicateValidator : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (HasAssetPath(importedAssets) == false && HasAssetPath(movedAssets) == false)
                return;

            var guids = AssetDatabase.FindAssets($"t:{nameof(LoadingSettings)}");
            if (guids.Length <= 1)
                return;

            var paths = new string[guids.Length];
            for (int i = 0; i < guids.Length; i++)
                paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);

            Debug.LogError(
                $"Multiple {nameof(LoadingSettings)} assets found ({paths.Length}). Keep only one in Resources:\n- " +
                string.Join("\n- ", paths));
        }

        private static bool HasAssetPath(string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
                if (paths[i].EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }
    }
}
