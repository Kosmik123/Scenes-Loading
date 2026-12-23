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

    [CreateAssetMenu(menuName = Paths.Root + "Scene Context", order = -1)]
    public class SceneContext : ScriptableObject
    {
        [SerializeField]
        private SceneContext[] includes;
        public IReadOnlyList<SceneContext> Includes => includes ?? System.Array.Empty<SceneContext>();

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

        public void CollectAllScenes(List<SceneData> result)
        {
            if (result == null)
                return;

            result.Clear();
            var visited = new HashSet<SceneContext>();
            var activePath = new HashSet<SceneContext>();
            var addedBuildIndices = new HashSet<int>();
            CollectScenesRecursive(this, result, visited, activePath, addedBuildIndices, this);
        }

        private static void CollectScenesRecursive(
            SceneContext context,
            List<SceneData> result,
            HashSet<SceneContext> visited,
            HashSet<SceneContext> activePath,
            HashSet<int> addedBuildIndices,
            SceneContext root)
        {
            if (context == null)
                return;

            if (activePath.Contains(context))
            {
                Debug.LogError($"Circular include detected involving SceneContext '{context.name}'.", root);
                return;
            }

            if (visited.Add(context) == false)
                return;

            activePath.Add(context);

            var ownScenes = context.Scenes;
            if (ownScenes != null)
            {
                for (int i = 0; i < ownScenes.Count; i++)
                {
                    var sceneData = ownScenes[i];
                    if (addedBuildIndices.Add(sceneData.BuildIndex))
                        result.Add(sceneData);
                }
            }

            if (context.includes != null)
            {
                for (int i = 0; i < context.includes.Length; i++)
                    CollectScenesRecursive(context.includes[i], result, visited, activePath, addedBuildIndices, root);
            }

            activePath.Remove(context);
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
            var addedIndices = new HashSet<int>();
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

                if (addedIndices.Add(buildIndex) == false)
                {
                    Debug.LogWarning($"Duplicate scene '{data.Scene.name}' in '{name}' was ignored.", this);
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

        internal void GetIncludeErrors(List<string> errors)
        {
            errors.Clear();
            if (includes == null)
                return;

            var seen = new HashSet<SceneContext>();
            for (int i = 0; i < includes.Length; i++)
            {
                var include = includes[i];
                if (include == null)
                {
                    errors.Add($"Include at index {i} cannot be null.");
                    continue;
                }

                if (include == this)
                {
                    errors.Add($"SceneContext '{name}' cannot include itself (index {i}).");
                    continue;
                }

                if (seen.Add(include) == false)
                {
                    errors.Add($"Duplicate include '{include.name}' at index {i}.");
                    continue;
                }

                if (CreatesCycle(include, this, new HashSet<SceneContext>()))
                    errors.Add($"Circular include detected via '{include.name}' (index {i}).");
            }
        }

        private void ValidateIncludes()
        {
            var errors = new List<string>();
            GetIncludeErrors(errors);
            for (int i = 0; i < errors.Count; i++)
                Debug.LogError(errors[i], this);
        }

        private static bool CreatesCycle(SceneContext current, SceneContext target, HashSet<SceneContext> visited)
        {
            if (current == null || visited.Add(current) == false)
                return false;

            if (current.includes == null)
                return false;

            for (int i = 0; i < current.includes.Length; i++)
            {
                var next = current.includes[i];
                if (next == target)
                    return true;

                if (CreatesCycle(next, target, visited))
                    return true;
            }

            return false;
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

                var allScenes = new List<SceneData>();
                CollectAllScenes(allScenes);

                var scenesToLoadIndices = new List<int>();
                for (int i = 0; i < allScenes.Count; i++)
                {
                    var sceneToLoad = allScenes[i];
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
                SerializeScenesIndices();

            ValidateIncludes();
#endif
        }
        #endregion
    }

    public static class ScenesContextExtensions
    {
        public static LoadingOperation Load(this SceneContext context, LoadingStrategy overwriteStrategy = null, bool forced = false)
        {
            return SceneLoading.Load(context, overwriteStrategy, forced);
        }
    }
}
