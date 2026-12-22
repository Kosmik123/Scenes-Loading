using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Bipolar.SceneManagement.Core;

namespace Bipolar.SceneManagement
{
    public delegate void ContextLoadingEventHandler(SceneContext context);

    [AddComponentMenu("")]
    public sealed class LoadingManager : MonoBehaviour
    {
        public static event System.Action OnLoadingStarted;
        public static event System.Action OnLoadingEnded;
        public static event System.Action<float> OnLoadingProgressChanged;

        internal static event System.Action OnInstanceCreated;

        private static LoadingManager instance;
        public static LoadingManager Instance => instance;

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
        public static float Progress => instance ? instance.progress : 0f;

        [SerializeField]
#if NAUGHTY_ATTRIBUTES
        [NaughtyAttributes.ReadOnly]
#endif
        private SceneContext currentContext;
        public SceneContext CurrentContext => currentContext;

        private readonly List<AsyncOperation> sceneLoadOperations = new List<AsyncOperation>();
        private readonly List<IInitializer> initializers = new List<IInitializer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateLoadingManager()
        {
            if (instance == null)
            {
                Debug.Log("Creating LoadingManager");
                new GameObject("Loading Manager").AddComponent<LoadingManager>();

            OnInstanceCreated?.Invoke();
            }
        }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                isLoading = false;
                progress = 1f;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (IsInitSceneLoaded() == false)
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
            OnInstanceCreated = null;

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

        public bool IsInitSceneLoaded()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).buildIndex == 0)
                    return true;

            return false;
        }

        public static bool LoadContext(SceneContext context, LoadingStrategy overwriteStrategy = null, bool forced = false)
        {
            if (instance == null)
            {
                Debug.LogError("LoadingManager instance is missing.");
                return false;
            }

            if (context == null)
            {
                Debug.LogWarning("Cannot load null SceneContext.");
                return false;
            }

            if (context.Scenes == null || context.Scenes.Count == 0)
            {
                Debug.LogWarning($"SceneContext '{context.name}' has no valid scenes to load.", context);
                return false;
            }

            if (forced == false && instance.currentContext == context)
                return false;

            return instance.LoadContextInternal(context, overwriteStrategy);
        }

        private bool LoadContextInternal(SceneContext context, LoadingStrategy loadingStrategy)
        {
            enabled = true;
            if (isLoading)
            {
                Debug.LogWarning("Loading Manager is already loading a context!", gameObject);
                return false;
            }

            if (loadingStrategy == null && LoadingSettings.Instance)
                loadingStrategy = LoadingSettings.Instance.LoadingStrategy;
            if (loadingStrategy == null)
                loadingStrategy = LoadingStrategy.Default;

            isLoading = true;
            progress = 0f;
            currentContext = context;

            OnLoadingStarted?.Invoke();
            OnLoadingProgressChanged?.Invoke(progress);

            var scenesToUnload = new List<Scene>();
            var scenesToLoadIndices = new List<int>();
            GetScenesDiff(context, scenesToUnload, scenesToLoadIndices);

            sceneLoadOperations.Clear();
            for (int i = 0; i < scenesToLoadIndices.Count; i++)
            {
                var loadingOperation = SceneManager.LoadSceneAsync(scenesToLoadIndices[i], new LoadSceneParameters(LoadSceneMode.Additive));
                if (loadingOperation != null)
                    sceneLoadOperations.Add(loadingOperation);
            }

            for (int i = 0; i < scenesToUnload.Count; i++)
            {
                var unloadingOperation = SceneManager.UnloadSceneAsync(scenesToUnload[i]);
                if (unloadingOperation != null)
                    sceneLoadOperations.Add(unloadingOperation);
            }

            int activeSceneIndex = currentContext.Scenes[0].BuildIndex;
            StartCoroutine(LoadingProcessCo(activeSceneIndex));

            return true;
        }

        private IEnumerator LoadContextUsingStrategy(SceneContext context, LoadingStrategy strategy)
        {
            progress = 0f;
            isLoading = true;
            OnLoadingStarted?.Invoke();

            currentContext = context;

            foreach (float stepProgress in strategy.LoadContext(context))
            {
                progress = stepProgress;
                yield return null;
            }

            progress = 1f;
            isLoading = false;
            OnLoadingEnded?.Invoke();
        }

        private static void GetScenesDiff(SceneContext newContext, List<Scene> scenesToUnload, List<int> scenesToLoadIndices)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.buildIndex > 0)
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

        private IEnumerator LoadingProcessCo(int activeSceneIndex)
        {
            yield return LoadScenesFromDiskCo();
            yield return Resources.UnloadUnusedAssets();
            yield return InitializeScenesCo();

            initializers.Clear();
            progress = 1f;
            OnLoadingProgressChanged?.Invoke(progress);

            var activeScene = SceneManager.GetSceneByBuildIndex(activeSceneIndex);
            if (activeScene.IsValid() && activeScene.isLoaded)
                SceneManager.SetActiveScene(activeScene);

            isLoading = false;
            OnLoadingEnded?.Invoke();
        }

        private IEnumerator LoadScenesFromDiskCo()
        {
            int operationsCount = sceneLoadOperations.Count;
            if (operationsCount == 0)
            {
                progress = 0.5f;
                OnLoadingProgressChanged?.Invoke(progress);
                yield break;
            }

            bool isDone = false;
            while (isDone == false)
            {
                yield return null;
                isDone = true;

                float totalProgress = 0f;
                for (int i = 0; i < operationsCount; i++)
                {
                    var operation = sceneLoadOperations[i];
                    totalProgress += operation.progress;
                    isDone = isDone && operation.isDone;
                }

                progress = (totalProgress / operationsCount) * 0.5f;
                OnLoadingProgressChanged?.Invoke(progress);
            }
        }

        private IEnumerator InitializeScenesCo()
        {
            // Wait one frame so newly loaded scene objects can register initializers in Awake.
            yield return null;

            if (initializers.Count == 0)
            {
                progress = 1f;
                OnLoadingProgressChanged?.Invoke(progress);
                yield break;
            }

            bool isDone = false;
            while (isDone == false)
            {
                isDone = true;
                float totalProgress = 0f;
                int validCount = 0;

                for (int i = 0; i < initializers.Count; i++)
                {
                    var initializer = initializers[i];
                    if (initializer == null || (initializer is UnityEngine.Object unityObj && unityObj == null))
                        continue;

                    validCount++;
                    totalProgress += Mathf.Clamp01(initializer.InitializationProgress);
                    isDone = isDone && initializer.IsInitialized;
                }

                float normalizedProgress = validCount > 0 ? totalProgress / validCount : 1f;
                progress = 0.5f + normalizedProgress * 0.5f;
                OnLoadingProgressChanged?.Invoke(progress);

                if (isDone == false)
                    yield return null;
            }
        }

        internal static void AddInitializer(IInitializer initializer)
        {
            if (Instance)
            {
                Instance.AddInitializerInternal(initializer);
            }
#if UNITY_EDITOR
            else
            {
                OnInstanceCreated += () => Instance.AddInitializerInternal(initializer);
            }
#endif
        }

        private void AddInitializerInternal(IInitializer initializer)
        {
            if (isLoading == false)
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
