using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Bipolar.SceneManagement.Editor
{
    using Editor = UnityEditor.Editor;

    [CustomEditor(typeof(SceneContext))]
    public class SceneContextEditor : Editor
    {
        private const float ErrorHelpboxHeight = 38f;

        private SerializedProperty includesProperty;
        private ReorderableList includesList;
        private int playModeScenesCount;
        private int totalScenesCount;

        private void OnEnable()
        {
            RefreshPlayModeUsage();
            SetupIncludesList();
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

            serializedObject.Update();
            DrawScriptField();
            includesList.DoLayoutList();
            DrawPropertiesExcluding(serializedObject, "m_Script", "includes");
            serializedObject.ApplyModifiedProperties();

            DrawPlayModeSection();
        }

        private void SetupIncludesList()
        {
            includesProperty = serializedObject.FindProperty("includes");
            includesList = new ReorderableList(serializedObject, includesProperty, true, true, true, true)
            {
                drawHeaderCallback = DrawIncludesHeader,
                elementHeightCallback = GetIncludeElementHeight,
                drawElementCallback = DrawIncludeElement,
            };
        }

        private void DrawIncludesHeader(Rect rect)
        {
            EditorGUI.LabelField(rect, includesProperty.displayName);
            HandleIncludesDragAndDrop(rect);
        }

        private void HandleIncludesDragAndDrop(Rect dropArea)
        {
            var currentEvent = Event.current;
            if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform)
                return;

            if (dropArea.Contains(currentEvent.mousePosition) == false)
                return;

            bool hasSceneContext = false;
            for (int i = 0; i < DragAndDrop.objectReferences.Length; i++)
            {
                if (DragAndDrop.objectReferences[i] is SceneContext)
                {
                    hasSceneContext = true;
                    break;
                }
            }

            if (hasSceneContext == false)
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (currentEvent.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                for (int i = 0; i < DragAndDrop.objectReferences.Length; i++)
                {
                    if (DragAndDrop.objectReferences[i] is SceneContext droppedContext)
                    {
                        int newIndex = includesProperty.arraySize;
                        includesProperty.InsertArrayElementAtIndex(newIndex);
                        includesProperty.GetArrayElementAtIndex(newIndex).objectReferenceValue = droppedContext;
                    }
                }
                serializedObject.ApplyModifiedProperties();
            }

            currentEvent.Use();
        }

        private float GetIncludeElementHeight(int index)
        {
            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            string error = ((SceneContext)target).GetIncludeErrorAt(index);
            if (string.IsNullOrEmpty(error) == false)
                height += ErrorHelpboxHeight + EditorGUIUtility.standardVerticalSpacing;

            return height;
        }

        private void DrawIncludeElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            var element = includesProperty.GetArrayElementAtIndex(index);
            var fieldRect = new Rect(rect.x, rect.y + 1f, rect.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(fieldRect, element, new GUIContent($"Element {index}"));

            string error = ((SceneContext)target).GetIncludeErrorAt(index);
            if (string.IsNullOrEmpty(error) == false)
            {
                var helpboxRect = new Rect(
                    rect.x,
                    fieldRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                    rect.width,
                    ErrorHelpboxHeight);
                EditorGUI.HelpBox(helpboxRect, error, MessageType.Error);
            }
        }

        private void DrawScriptField()
        {
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
        }

        private void DrawPlayModeSection()
        {
            EditorGUILayout.Space();
            if (GUILayout.Button("Load Context"))
                ((SceneContext)target).LoadContextInEditor();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                $"Playing from a scene: loads this context in {playModeScenesCount} of its {totalScenesCount} scenes.",
                MessageType.None);
        }

        [MenuItem("CONTEXT/SceneContext/Use when playing from its scenes")]
        private static void UseContextForItsScenesMenuItem(MenuCommand command)
        {
            if (command.context is SceneContext context)
                PlayModeContextSelector.UseContextForItsScenes(context);
        }

        private void RefreshPlayModeUsage()
        {
            playModeScenesCount = PlayModeContextSelector.CountScenesUsingContext((SceneContext)target, out totalScenesCount);
        }
    }
}
