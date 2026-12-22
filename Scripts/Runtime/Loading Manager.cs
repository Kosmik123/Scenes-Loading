using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
    public delegate void ContextLoadingEventHandler(SceneContext context);

    [AddComponentMenu("")]
    public sealed class LoadingManager : MonoBehaviour
    {
        public static event System.Action OnLoadingStarted;
        public static event System.Action OnLoadingEnded;
        public static event System.Action<float> OnLoadingProgressChanged;

        public static LoadingManager Instance { get; private set; }

        [Header("States")]
        [SerializeField]
#if NAUGHTY_ATTRIBUTES
        [NaughtyAttributes.ReadOnly]
#endif
        private bool isLoading;
        public bool IsLoading => isLoading;

        [SerializeField]
#if NAUGHTY_ATTRIBUTES
        [NaughtyAttributes.ReadOnly]
#endif
        private float progress;
        public static float Progress => Instance.progress;

        [SerializeField]
#if NAUGHTY_ATTRIBUTES
        [NaughtyAttributes.ReadOnly]
#endif
        private SceneContext currentContext;
        public SceneContext CurrentContext => currentContext;

        private readonly List<IInitializer> initializers = new List<IInitializer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateLoadingManager()
        {
            if (Instance == null)
            {
                Debug.Log("Creating LoadingManager");
                new GameObject("Loading Manager").AddComponent<LoadingManager>();
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                isLoading = false;
                progress = 1f;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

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

        private void StartInitialContext()
        {
            if (LoadingSettings.Instance && LoadingSettings.Instance.StartingScenesContext)
            {
                LoadContext(LoadingSettings.Instance.StartingScenesContext, forced: true);
                return;
            }

            isLoading = false;
            progress = 1f;
            OnLoadingEnded?.Invoke();
        }

#if UNITY_EDITOR
        // Play mode started from a scene other than Boot: load the context that scene belongs to.
        private void LoadPlayModeContext()
        {
            var context = PlayModeContext.Get();
            if (context && context.Scenes.Count > 0)
                LoadContext(context, forced: true);
        }
#endif

        public bool IsBootSceneLoaded()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).buildIndex == 0)
                    return true;

            return false;
        }

        public static LoadingOperation LoadContext(SceneContext context, LoadingStrategy overwriteStrategy = null, bool forced = false)
        {
            if (context == null)
            {
                Debug.LogWarning("Cannot load null SceneContext.");
                return LoadingOperation.Completed(null, LoadingResult.InvalidContext);
            }

            if (context.Scenes == null || context.Scenes.Count == 0)
            {
                Debug.LogWarning($"SceneContext '{context.name}' has no valid scenes to load.", context);
                return LoadingOperation.Completed(context, LoadingResult.InvalidContext);
            }

            if (forced == false && Instance.currentContext == context)
                return LoadingOperation.Completed(context, LoadingResult.AlreadyLoaded);

            return Instance.LoadContextInternal(context, overwriteStrategy);
        }

        private LoadingOperation LoadContextInternal(SceneContext context, LoadingStrategy loadingStrategy)
        {
            enabled = true;
            if (isLoading)
            {
                Debug.LogWarning("Loading Manager is already loading a context!", gameObject);
                return LoadingOperation.Completed(context, LoadingResult.Busy);
            }

            if (loadingStrategy == null)
                loadingStrategy = LoadingSettings.Instance.LoadingStrategy;
            if (loadingStrategy == null)
                loadingStrategy = LoadingStrategy.Default;

            isLoading = true;
            currentContext = context;

            var operation = new LoadingOperation(context);
            ReportProgress(0f, operation);
            OnLoadingStarted?.Invoke();

            var scenesToUnload = new List<Scene>();
            var scenesToLoadIndices = new List<int>();
            GetScenesDiff(context, scenesToUnload, scenesToLoadIndices);

            int activeSceneIndex = currentContext.Scenes[0].BuildIndex;
            var request = new LoadingRequest(
                targetContext: context,
                scenesToLoad: scenesToLoadIndices,
                scenesToUnload: scenesToUnload,
                activeSceneBuildIndex: activeSceneIndex,
                isPersistentPredicate: IsPersistentScene,
                initializers: initializers,
                reportProgress: value => ReportProgress(value, operation));

            StartCoroutine(LoadingProcessCo(request, loadingStrategy, operation));

            return operation;
        }

        private static bool IsPersistentScene(Scene scene)
        {
            return scene.buildIndex == 0 && LoadingSettings.Instance.KeepBootLoaded;
        }

        private static void GetScenesDiff(SceneContext newContext, List<Scene> scenesToUnload, List<int> scenesToLoadIndices)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (IsPersistentScene(scene) == false)
                    scenesToUnload.Add(scene);
            }

            for (int i = 0; i < newContext.Scenes.Count; i++)
            {
                var sceneData = newContext.Scenes[i];
                int index = scenesToUnload.FindIndex(s => s.buildIndex == sceneData.BuildIndex);
                if (index >= 0)
                    scenesToUnload.RemoveAt(index);
                else
                    scenesToLoadIndices.Add(sceneData.BuildIndex);
            }
        }

        private IEnumerator LoadingProcessCo(LoadingRequest request, LoadingStrategy strategy, LoadingOperation operation)
        {
            yield return strategy.ExecuteCo(request);

            initializers.Clear();
            ReportProgress(1f, operation);

            isLoading = false;
            operation.Complete(LoadingResult.Loaded);
            OnLoadingEnded?.Invoke();
        }

        private void ReportProgress(float value, LoadingOperation operation)
        {
            progress = Mathf.Clamp01(value);
            operation.SetProgress(progress);
            OnLoadingProgressChanged?.Invoke(progress);
        }

        internal static void AddInitializer(IInitializer initializer)
        {
            Instance.AddInitializerInternal(initializer);
        }

        private void AddInitializerInternal(IInitializer initializer)
        {
            if (isLoading == false || initializer == null)
                return;

            initializers.Add(initializer);
        }
    }

    public static class SceneExtensions
    {
        public static string ToString(this Scene scene)
        {
            return $"Scene: {scene.buildIndex} : {scene.handle}";
        }
    }
}
