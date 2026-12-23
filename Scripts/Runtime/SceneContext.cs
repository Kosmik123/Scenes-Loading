using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
#if UNITY_EDITOR
    [System.Serializable]
    public class SceneReference
    {
        public UnityEditor.SceneAsset scene;
        public LocalPhysicsMode localPhysicsMode;
    }
#endif

    [System.Serializable]
    public struct SceneData : System.IEquatable<SceneData>
    {
        [field: SerializeField]
        public int BuildIndex { get; private set; }
        [field: SerializeField]
        public LocalPhysicsMode LocalPhysicsMode { get; private set; }

        public SceneData(int buildIndex, LocalPhysicsMode physicsMode = LocalPhysicsMode.None)
        {
            BuildIndex = buildIndex;
            LocalPhysicsMode = physicsMode;
        }

        public static SceneData FromScene(Scene scene)
        {
            return new SceneData(scene.buildIndex, GetLocalPhysicsMode(scene));
        }

        public static LocalPhysicsMode GetLocalPhysicsMode(Scene scene)
        {
            var mode = LocalPhysicsMode.None;
            if (scene.IsValid() == false || scene.isLoaded == false)
                return mode;

            if (scene.GetPhysicsScene() != Physics.defaultPhysicsScene)
                mode |= LocalPhysicsMode.Physics3D;
            if (scene.GetPhysicsScene2D() != Physics2D.defaultPhysicsScene)
                mode |= LocalPhysicsMode.Physics2D;

            return mode;
        }

        public readonly bool Equals(SceneData other)
        {
            return BuildIndex == other.BuildIndex && LocalPhysicsMode == other.LocalPhysicsMode;
        }

        public readonly override bool Equals(object obj)
        {
            return obj is SceneData other && Equals(other);
        }

        public readonly override int GetHashCode()
        {
            unchecked
            {
                return (BuildIndex * 397) ^ (int)LocalPhysicsMode;
            }
        }

        public static bool operator ==(SceneData left, SceneData right) => left.Equals(right);
        public static bool operator !=(SceneData left, SceneData right) => left.Equals(right) == false;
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
            var addedScenes = new HashSet<SceneData>();
            CollectScenesRecursive(this, result, visited, activePath, addedScenes, this);
        }

        private static void CollectScenesRecursive(
            SceneContext context,
            List<SceneData> result,
            HashSet<SceneContext> visited,
            HashSet<SceneContext> activePath,
            HashSet<SceneData> addedScenes,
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
                    if (addedScenes.Add(sceneData))
                        result.Add(sceneData);
                }
            }

            if (context.includes != null)
            {
                for (int i = 0; i < context.includes.Length; i++)
                    CollectScenesRecursive(context.includes[i], result, visited, activePath, addedScenes, root);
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
                if (reference != null && reference.scene)
                    yield return reference.scene;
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
            var addedScenes = new HashSet<SceneData>();
            for (int i = 0; i < scenes.Length; i++)
            {
                var data = scenes[i];
                if (data == null || data.scene == null)
                {
                    Debug.LogWarning($"Scene reference at index {i} in '{name}' cannot be null.", this);
                    continue;
                }

                int buildIndex = GetSceneIndex(data.scene);
                if (buildIndex == 0)
                {
                    Debug.LogWarning($"Scene '{data.scene.name}' has build index 0 (Boot scene) and is always loaded.", this);
                    continue;
                }

                if (buildIndex < 0)
                {
                    Debug.LogWarning($"Scene '{data.scene.name}' is not added to Build Settings.", this);
                    continue;
                }

                var sceneData = new SceneData(buildIndex, data.localPhysicsMode);
                if (addedScenes.Add(sceneData) == false)
                {
                    Debug.LogWarning($"Duplicate scene '{data.scene.name}' ({data.localPhysicsMode}) in '{name}' was ignored.", this);
                    continue;
                }

                sceneDataList.Add(sceneData);
            }

            scenesData = sceneDataList.ToArray();

            static int GetSceneIndex(UnityEditor.SceneAsset scene)
            {
                string fullPath = UnityEditor.AssetDatabase.GetAssetPath(scene);
                return SceneUtility.GetBuildIndexByScenePath(fullPath);
            }
        }

        internal string GetIncludeErrorAt(int index)
        {
            if (includes == null || index < 0 || index >= includes.Length)
                return null;

            var include = includes[index];
            if (include == null)
                return $"Include at index {index} cannot be null.";

            if (include == this)
                return $"SceneContext '{name}' cannot include itself.";

            for (int i = 0; i < index; i++)
                if (includes[i] == include)
                    return $"Duplicate include '{include.name}'.";

            if (CreatesCycle(include, this, new HashSet<SceneContext>()))
                return $"Circular include detected via '{include.name}'.";

            return null;
        }

        private void ValidateIncludes()
        {
            if (includes == null)
                return;

            for (int i = 0; i < includes.Length; i++)
            {
                string error = GetIncludeErrorAt(i);
                if (string.IsNullOrEmpty(error) == false)
                    Debug.LogError(error, this);
            }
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
