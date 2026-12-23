using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
    public sealed class LoadingRequest
    {
        private readonly Func<Scene, bool> isPersistentPredicate;
        private readonly IReadOnlyList<SceneInitializer> initializers;
        private readonly Action<float> reportProgress;

        public SceneContext TargetContext { get; }
        public IReadOnlyList<SceneData> ScenesToLoad { get; }
        public IReadOnlyList<Scene> ScenesToUnload { get; }
        public SceneData ActiveScene { get; }
        public int ActiveSceneBuildIndex => ActiveScene.BuildIndex;

        public bool HasDiskWork => ScenesToLoad.Count > 0 || ScenesToUnload.Count > 0;

        internal LoadingRequest(
            SceneContext targetContext,
            IReadOnlyList<SceneData> scenesToLoad,
            IReadOnlyList<Scene> scenesToUnload,
            SceneData activeScene,
            Func<Scene, bool> isPersistentPredicate,
            IReadOnlyList<SceneInitializer> initializers,
            Action<float> reportProgress)
        {
            TargetContext = targetContext;
            ScenesToLoad = scenesToLoad;
            ScenesToUnload = scenesToUnload;
            ActiveScene = activeScene;
            this.isPersistentPredicate = isPersistentPredicate;
            this.initializers = initializers;
            this.reportProgress = reportProgress;
        }

        public bool IsPersistent(Scene scene)
        {
            return isPersistentPredicate != null && isPersistentPredicate(scene);
        }

        public IEnumerator LoadScenes(Action<float> onProgress = null)
        {
            var operations = StartLoadOperations();
            yield return WaitForOperationsCo(operations, onProgress);
        }

        public IEnumerator LoadScene(SceneData sceneData, Action<float> onProgress = null)
        {
            var operation = SceneManager.LoadSceneAsync(
                sceneData.BuildIndex,
                new LoadSceneParameters(LoadSceneMode.Additive, sceneData.LocalPhysicsMode));

            if (operation == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            yield return WaitForOperationsCo(new List<AsyncOperation> { operation }, onProgress);
        }

        public IEnumerator UnloadScenes(Action<float> onProgress = null)
        {
            var operations = StartUnloadOperations();
            yield return WaitForOperationsCo(operations, onProgress);
        }

        public IEnumerator UnloadScene(Scene scene, Action<float> onProgress = null)
        {
            if (IsPersistent(scene) || scene.IsValid() == false || scene.isLoaded == false)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation == null)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            yield return WaitForOperationsCo(new List<AsyncOperation> { operation }, onProgress);
        }

        public IEnumerator LoadAndUnloadScenes(Action<float> onProgress = null)
        {
            var operations = StartLoadOperations();
            operations.AddRange(StartUnloadOperations());
            yield return WaitForOperationsCo(operations, onProgress);
        }

        public IEnumerator UnloadUnusedAssets()
        {
            yield return Resources.UnloadUnusedAssets();
        }

        public IEnumerator WaitForInitializers(Action<float> onProgress = null)
        {
            // Wait one frame so newly loaded scene objects can register initializers in Awake.
            yield return null;

            if (initializers == null || initializers.Count == 0)
            {
                onProgress?.Invoke(1f);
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
                    if (initializer == null)
                        continue;

                    validCount++;
                    totalProgress += Mathf.Clamp01(initializer.InitializationProgress);
                    isDone = isDone && initializer.IsInitialized;
                }

                float normalizedProgress = validCount > 0 ? totalProgress / validCount : 1f;
                onProgress?.Invoke(normalizedProgress);

                if (isDone == false)
                    yield return null;
            }
        }

        public void SetActiveScene(SceneData sceneData)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidate = SceneManager.GetSceneAt(i);
                if (candidate.IsValid() && candidate.isLoaded && SceneData.FromScene(candidate) == sceneData)
                {
                    SceneManager.SetActiveScene(candidate);
                    return;
                }
            }

            SetActiveScene(sceneData.BuildIndex);
        }

        public void SetActiveScene(int buildIndex)
        {
            var scene = SceneManager.GetSceneByBuildIndex(buildIndex);
            if (scene.IsValid() && scene.isLoaded)
                SceneManager.SetActiveScene(scene);
        }

        public void ReportProgress(float progress)
        {
            reportProgress?.Invoke(Mathf.Clamp01(progress));
        }

        private List<AsyncOperation> StartLoadOperations()
        {
            var operations = new List<AsyncOperation>(ScenesToLoad.Count);
            for (int i = 0; i < ScenesToLoad.Count; i++)
            {
                var sceneData = ScenesToLoad[i];
                var operation = SceneManager.LoadSceneAsync(
                    sceneData.BuildIndex,
                    new LoadSceneParameters(LoadSceneMode.Additive, sceneData.LocalPhysicsMode));
                if (operation != null)
                    operations.Add(operation);
            }
            return operations;
        }

        private List<AsyncOperation> StartUnloadOperations()
        {
            var operations = new List<AsyncOperation>(ScenesToUnload.Count);
            for (int i = 0; i < ScenesToUnload.Count; i++)
            {
                var scene = ScenesToUnload[i];
                if (IsPersistent(scene) || scene.IsValid() == false || scene.isLoaded == false)
                    continue;

                var operation = SceneManager.UnloadSceneAsync(scene);
                if (operation != null)
                    operations.Add(operation);
            }
            return operations;
        }

        private static IEnumerator WaitForOperationsCo(List<AsyncOperation> operations, Action<float> onProgress)
        {
            int count = operations.Count;
            if (count == 0)
            {
                onProgress?.Invoke(1f);
                yield break;
            }

            bool isDone = false;
            while (isDone == false)
            {
                yield return null;
                isDone = true;

                float totalProgress = 0f;
                for (int i = 0; i < count; i++)
                {
                    var operation = operations[i];
                    totalProgress += operation.progress;
                    isDone = isDone && operation.isDone;
                }

                onProgress?.Invoke(totalProgress / count);
            }
        }
    }
}
