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

        private static bool IsPersistentScene(Scene scene)
        {
            return scene.buildIndex == 0 && LoadingSettings.Instance.KeepBootLoaded;
        }

        private static void GetScenesDiff(IReadOnlyList<SceneData> targetScenes, List<Scene> scenesToUnload, List<int> scenesToLoadIndices)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (IsPersistentScene(scene) == false)
                    scenesToUnload.Add(scene);
            }

            for (int i = 0; i < targetScenes.Count; i++)
            {
                var sceneData = targetScenes[i];
                int index = scenesToUnload.FindIndex(s => s.buildIndex == sceneData.BuildIndex);
                if (index >= 0)
                    scenesToUnload.RemoveAt(index);
                else
                    scenesToLoadIndices.Add(sceneData.BuildIndex);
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

            IsLoading = false;
            Progress = 1f;
            OnLoadingEnded?.Invoke();
        }

#if UNITY_EDITOR
        // Play mode started from a scene other than Boot: load the context that scene belongs to.
        private static void LoadPlayModeContext()
        {
            var context = PlayModeContext.Get();
            if (context == null)
                return;

            var scenes = new List<SceneData>();
            context.CollectAllScenes(scenes);
            if (scenes.Count > 0)
                Load(context, forced: true);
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
