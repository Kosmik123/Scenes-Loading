using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
    public static class SceneLoading
    {
        public static event System.Action OnLoadingStarted;
        public static event System.Action OnLoadingEnded;
        public static event System.Action<float> OnLoadingProgressChanged;

        private static readonly List<SceneInitializer> initializers = new List<SceneInitializer>();
        private static readonly List<SceneData> globalScenesBuffer = new List<SceneData>();
        private static readonly HashSet<int> globalSceneIndices = new HashSet<int>();

        private static Runner runner;

        public static bool IsLoading { get; private set; }
        public static float Progress { get; private set; } = 1f;
        public static SceneContext CurrentContext { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (runner)
                return;

            var runnerObject = new GameObject("Scene Loading Runner");
            Object.DontDestroyOnLoad(runnerObject);
            runner = runnerObject.AddComponent<Runner>();
        }

        public static bool IsBootSceneLoaded()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).buildIndex == 0)
                    return true;

            return false;
        }

        public static LoadingOperation Load(SceneContext context, LoadingStrategy overwriteStrategy = null, bool forced = false)
        {
            if (context == null)
            {
                Debug.LogWarning("Cannot load null SceneContext.");
                return LoadingOperation.Completed(null, LoadingResult.InvalidContext);
            }

            var resolvedScenes = new List<SceneData>();
            context.CollectAllScenes(resolvedScenes);
            if (resolvedScenes.Count == 0)
            {
                Debug.LogWarning($"SceneContext '{context.name}' has no valid scenes to load.", context);
                return LoadingOperation.Completed(context, LoadingResult.InvalidContext);
            }

            if (forced == false && CurrentContext == context)
                return LoadingOperation.Completed(context, LoadingResult.AlreadyLoaded);

            if (IsLoading)
            {
                Debug.LogWarning("SceneLoading is already loading a context!");
                return LoadingOperation.Completed(context, LoadingResult.Busy);
            }

            var loadingStrategy = ResolveStrategy(overwriteStrategy);

            IsLoading = true;
            CurrentContext = context;

            var operation = new LoadingOperation(context);
            ReportProgress(0f, operation);
            OnLoadingStarted?.Invoke();

            var scenesToUnload = new List<Scene>();
            var scenesToLoadIndices = new List<int>();
            RefreshGlobalScenesCache();
            GetScenesDiff(resolvedScenes, scenesToUnload, scenesToLoadIndices);

            int activeSceneIndex = resolvedScenes[0].BuildIndex;
            var request = new LoadingRequest(
                targetContext: context,
                scenesToLoad: scenesToLoadIndices,
                scenesToUnload: scenesToUnload,
                activeSceneBuildIndex: activeSceneIndex,
                isPersistentPredicate: IsPersistentScene,
                initializers: initializers,
                reportProgress: value => ReportProgress(value, operation));

            runner.StartCoroutine(LoadingProcessCo(request, loadingStrategy, operation));

            return operation;
        }

        internal static void AddInitializer(SceneInitializer initializer)
        {
            if (IsLoading == false || initializer == null)
                return;

            initializers.Add(initializer);
        }

        private static LoadingStrategy ResolveStrategy(LoadingStrategy overwriteStrategy)
        {
            if (overwriteStrategy)
                return overwriteStrategy;

            var settingsStrategy = LoadingSettings.Instance.LoadingStrategy;
            return settingsStrategy ? settingsStrategy : LoadingStrategy.Default;
        }

        private static void RefreshGlobalScenesCache()
        {
            globalScenesBuffer.Clear();
            globalSceneIndices.Clear();

            var globalContext = LoadingSettings.Instance.GlobalScenesContext;
            if (globalContext == null)
                return;

            globalContext.CollectAllScenes(globalScenesBuffer);
            for (int i = 0; i < globalScenesBuffer.Count; i++)
                globalSceneIndices.Add(globalScenesBuffer[i].BuildIndex);
        }

        private static bool IsPersistentScene(Scene scene)
        {
            if (scene.buildIndex == 0 && LoadingSettings.Instance.KeepBootLoaded)
                return true;

            return globalSceneIndices.Contains(scene.buildIndex);
        }

        private static void GetScenesDiff(IReadOnlyList<SceneData> targetScenes, List<Scene> scenesToUnload, List<int> scenesToLoadIndices)
        {
            var loadedIndices = new HashSet<int>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                loadedIndices.Add(scene.buildIndex);
                if (IsPersistentScene(scene) == false)
                    scenesToUnload.Add(scene);
            }

            var requestedIndices = new HashSet<int>();
            AddMissingScenes(targetScenes, scenesToUnload, scenesToLoadIndices, loadedIndices, requestedIndices);
            AddMissingScenes(globalScenesBuffer, scenesToUnload, scenesToLoadIndices, loadedIndices, requestedIndices);
        }

        private static void AddMissingScenes(
            IReadOnlyList<SceneData> scenes,
            List<Scene> scenesToUnload,
            List<int> scenesToLoadIndices,
            HashSet<int> loadedIndices,
            HashSet<int> requestedIndices)
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                int buildIndex = scenes[i].BuildIndex;
                int unloadIndex = scenesToUnload.FindIndex(s => s.buildIndex == buildIndex);
                if (unloadIndex >= 0)
                {
                    scenesToUnload.RemoveAt(unloadIndex);
                    continue;
                }

                if (loadedIndices.Contains(buildIndex) == false && requestedIndices.Add(buildIndex))
                    scenesToLoadIndices.Add(buildIndex);
            }
        }

        private static IEnumerator LoadingProcessCo(LoadingRequest request, LoadingStrategy strategy, LoadingOperation operation)
        {
            yield return strategy.Execute(request);

            initializers.Clear();
            ReportProgress(1f, operation);

            IsLoading = false;
            operation.Complete(LoadingResult.Loaded);
            OnLoadingEnded?.Invoke();
        }

        private static void ReportProgress(float value, LoadingOperation operation)
        {
            Progress = Mathf.Clamp01(value);
            operation.SetProgress(Progress);
            OnLoadingProgressChanged?.Invoke(Progress);
        }

        private static void StartInitialContext()
        {
            if (LoadingSettings.Instance.StartingScenesContext)
            {
                Load(LoadingSettings.Instance.StartingScenesContext, forced: true);
                return;
            }

            if (LoadingSettings.Instance.GlobalScenesContext)
            {
                Load(LoadingSettings.Instance.GlobalScenesContext, forced: true);
                return;
            }

            IsLoading = false;
            Progress = 1f;
            OnLoadingEnded?.Invoke();
        }

#if UNITY_EDITOR
        // Play mode started from a scene other than Boot: load the context that scene belongs to.
        private static void LoadPlayModeContext()
        {
            var context = PlayModeContext.Get();
            if (context)
            {
                var scenes = new List<SceneData>();
                context.CollectAllScenes(scenes);
                if (scenes.Count > 0)
                {
                    Load(context, forced: true);
                    return;
                }
            }

            // No context for the open scene: keep it loaded and only add missing global scenes.
            LoadMissingGlobalScenesOnly();
        }

        private static void LoadMissingGlobalScenesOnly()
        {
            RefreshGlobalScenesCache();
            if (globalScenesBuffer.Count == 0)
                return;

            var loadedIndices = new HashSet<int>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                loadedIndices.Add(SceneManager.GetSceneAt(i).buildIndex);

            for (int i = 0; i < globalScenesBuffer.Count; i++)
            {
                int buildIndex = globalScenesBuffer[i].BuildIndex;
                if (loadedIndices.Contains(buildIndex) == false)
                    SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Additive);
            }
        }
#endif

        private sealed class Runner : MonoBehaviour
        {
            private void Start()
            {
                if (IsBootSceneLoaded() == false)
                {
                    SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive).completed += operation =>
                    {
#if UNITY_EDITOR
                        LoadPlayModeContext();
#endif
                    };
                }
                else if (SceneManager.sceneCount == 1)
                {
                    StartInitialContext();
                }
            }
        }
    }
}
