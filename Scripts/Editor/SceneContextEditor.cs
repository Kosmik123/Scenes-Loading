using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Bipolar.SceneManagement.Editor
{
    using Editor = UnityEditor.Editor;

    [CustomEditor(typeof(SceneContext))]
    public class SceneContextEditor : Editor
    {
        private readonly List<string> includeErrors = new List<string>();

        private int playModeScenesCount;
        private int totalScenesCount;

        private void OnEnable()
        {
            RefreshPlayModeUsage();
        }

        public override void OnInspectorGUI()
        {
            var settings = LoadingSettings.Instance;
            bool wasStartingContext = settings.StartingScenesContext == target;
            bool wantsToBeStartingContext = EditorGUILayout.Toggle("Is Starting Context", wasStartingContext);
            if (wasStartingContext != wantsToBeStartingContext)
            {
                Undo.RecordObject(settings, "Toggle Starting Context");
                settings.StartingScenesContext = wantsToBeStartingContext ? (SceneContext)target : null;
                EditorUtility.SetDirty(settings);
            }

            base.OnInspectorGUI();
            DrawIncludesValidation();
            DrawPlayModeSection();
        }

        private void DrawIncludesValidation()
        {
            ((SceneContext)target).GetIncludeErrors(includeErrors);
            for (int i = 0; i < includeErrors.Count; i++)
                EditorGUILayout.HelpBox(includeErrors[i], MessageType.Error);
        }

        private void DrawPlayModeSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Playing from a scene", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                $"This context is loaded when pressing Play in {playModeScenesCount} of its {totalScenesCount} scenes.",
                MessageType.None);

            if (GUILayout.Button("Use when playing from its scenes"))
            {
                PlayModeContextSelector.UseContextForItsScenes((SceneContext)target);
                RefreshPlayModeUsage();
            }
        }

        private void RefreshPlayModeUsage()
        {
            playModeScenesCount = PlayModeContextSelector.CountScenesUsingContext((SceneContext)target, out totalScenesCount);
        }
    }
}
