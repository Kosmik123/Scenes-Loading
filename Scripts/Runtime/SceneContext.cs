using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
#if UNITY_EDITOR
    [System.Serializable]
    public class SceneReference
    {
        public UnityEditor.SceneAsset Scene;
        //public LocalPhysicsMode LocalPhysicsMode;
    }
#endif

    [System.Serializable]
    public struct SceneData
    {
        [field: SerializeField]
        public int BuildIndex { get; private set; }
        //[field: SerializeField]
        //public LocalPhysicsMode LocalPhysicsMode { get; private set; }

        public SceneData(int buildIndex, LocalPhysicsMode physicsMode = LocalPhysicsMode.None)
        {
            BuildIndex = buildIndex;
            //LocalPhysicsMode = physicsMode;
        }
    }

    [CreateAssetMenu(menuName = Paths.Root + "Scene Context", order = 2)]
    public class SceneContext : ScriptableObject
    {
        //[SerializeField]
        //private SceneContext baseSceneContext;

#if UNITY_EDITOR
        [SerializeField]
        private SceneReference[] scenes;
#endif
        [SerializeField, HideInInspector]
        private SceneData[] scenesData;
        public IReadOnlyList<SceneData> Scenes
        {
            get
            {
#if UNITY_EDITOR
                int expectedCount = scenes != null ? scenes.Length : 0;
                if (scenesData == null || scenesData.Length != expectedCount)
                    SerializeScenesIndices();
#endif
                return scenesData;
            }
        }

        #region Editor Code
#if UNITY_EDITOR
        internal IEnumerable<UnityEditor.SceneAsset> GetSceneAssets()
        {
            if (scenes == null)
                yield break;

            foreach (var reference in scenes)
                if (reference != null && reference.Scene)
                    yield return reference.Scene;
        }

        [ContextMenu("Validate Scenes")]
        public void SerializeScenesIndices()
        {
            if (scenes == null)
            {
                scenesData = System.Array.Empty<SceneData>();
                return;
            }

            var sceneDataList = new List<SceneData>(scenes.Length);
            for (int i = 0; i < scenes.Length; i++)
            {
                var data = scenes[i];
                if (data == null || data.Scene == null)
                {
                    Debug.LogWarning($"Scene reference at index {i} in '{name}' cannot be null.", this);
                    continue;
                }

                int buildIndex = GetSceneIndex(data.Scene);
                if (buildIndex == 0)
                {
                    Debug.LogWarning($"Scene '{data.Scene.name}' has build index 0 (Boot scene) and is always loaded.", this);
                    continue;
                }

                if (buildIndex < 0)
                {
                    Debug.LogWarning($"Scene '{data.Scene.name}' is not added to Build Settings.", this);
                    continue;
                }

                sceneDataList.Add(new SceneData(buildIndex/*, data.LocalPhysicsMode */));
            }

            scenesData = sceneDataList.ToArray();

            static int GetSceneIndex(UnityEditor.SceneAsset scene)
            {
                string fullPath = UnityEditor.AssetDatabase.GetAssetPath(scene);
                return SceneUtility.GetBuildIndexByScenePath(fullPath);
            }
        }

        private const string LoadContextAssetsMenuItemName = "Assets/Load Context";
        [UnityEditor.MenuItem(LoadContextAssetsMenuItemName)]
        private static void LoadContextFromAssetsWindow()
        {
            if (UnityEditor.Selection.activeObject is SceneContext scenesContext)
            {
                scenesContext.LoadContextInEditor();
            }
        }

        [UnityEditor.MenuItem(LoadContextAssetsMenuItemName, isValidateFunction: true)]
        private static bool LoadContextFromAssetsWindowValidation() => UnityEditor.Selection.activeObject is SceneContext;

        [ContextMenu("Load Context")]
        internal void LoadContextInEditor()
        {
            if (Application.isPlaying)
            {
                this.Load();
            }
            else
            {
                int loadedScenesCount = SceneManager.sceneCount;
                var scenesToUnload = new List<Scene>();
                for (int i = 0; i < loadedScenesCount; i++)
                    scenesToUnload.Add(SceneManager.GetSceneAt(i));

                var scenesToLoadIndices = new List<int>();
                int scenesToLoadCount = Scenes.Count;
                for (int i = 0; i < scenesToLoadCount; i++)
                {
                    var sceneToLoad = Scenes[i];
                    int sceneIndexInUnloaded = scenesToUnload.FindIndex(scene => scene.buildIndex == sceneToLoad.BuildIndex);
                    if (sceneIndexInUnloaded >= 0)
                    {
                        scenesToUnload.RemoveAt(sceneIndexInUnloaded);
                    }
                    else
                    {
                        scenesToLoadIndices.Add(sceneToLoad.BuildIndex);
                    }
                }

                foreach (var sceneIndex in scenesToLoadIndices)
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(sceneIndex);
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                }

                foreach (var scene in scenesToUnload)
                {
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
#endif
        private void OnValidate()
        {
#if UNITY_EDITOR
            if (scenes != null)
            {
                SerializeScenesIndices();
            }
#endif
        }
        #endregion
    }

    public static class ScenesContextExtensions
    {
        public static LoadingOperation Load(this SceneContext context, LoadingStrategy overwriteStrategy = null, bool forced = false)
        {
            return LoadingManager.LoadContext(context, overwriteStrategy, forced);
        }
    }
}
