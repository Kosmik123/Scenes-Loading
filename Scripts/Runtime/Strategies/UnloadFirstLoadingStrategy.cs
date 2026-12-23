using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bipolar.SceneManagement
{
    [CreateAssetMenu(menuName = Paths.LoadingStrategy + "Unload First Loading Strategy", fileName = nameof(UnloadFirstLoadingStrategy))]
    public class UnloadFirstLoadingStrategy : LoadingStrategy
    {
        [SerializeField, Min(0f)]
        private float diskWeight = 0.5f;

        [SerializeField, Min(0f)]
        private float initializationWeight = 0.5f;

        public override IEnumerator Execute(LoadingRequest request)
        {
            bool hasLoadWork = request.ScenesToLoad.Count > 0;
            bool hasUnloadWork = request.ScenesToUnload.Count > 0;
            bool hasDiskWork = hasLoadWork || hasUnloadWork;
            float diskProgress = hasDiskWork ? 0f : 1f;
            float initializationProgress = 0f;

            void Report()
            {
                float progress = CalculateWeightedProgress(diskProgress, initializationProgress, diskWeight, initializationWeight, hasDiskWork);
                request.ReportProgress(progress);
            }

            float loadShare = hasUnloadWork ? 0.5f : 1f;
            float unloadShare = hasLoadWork ? 0.5f : 1f;

            bool needsFallbackSceneFirst = hasUnloadWork && hasLoadWork && WillUnloadAllLoadedScenes(request);
            if (needsFallbackSceneFirst)
            {
                // Unity cannot unload the last loaded scene, so load one new scene first.
                var firstScene = request.ScenesToLoad[0];
                yield return request.LoadScene(firstScene, p =>
                {
                    diskProgress = p * (loadShare / request.ScenesToLoad.Count);
                    Report();
                });

                request.SetActiveScene(firstScene);

                yield return request.UnloadScenes(p =>
                {
                    diskProgress = (loadShare / request.ScenesToLoad.Count) + p * unloadShare;
                    Report();
                });

                yield return request.UnloadUnusedAssets();

                float baseProgress = (loadShare / request.ScenesToLoad.Count) + unloadShare;
                float perSceneShare = loadShare / request.ScenesToLoad.Count;
                for (int i = 1; i < request.ScenesToLoad.Count; i++)
                {
                    int stepIndex = i - 1;
                    yield return request.LoadScene(request.ScenesToLoad[i], p =>
                    {
                        diskProgress = baseProgress + (stepIndex + p) * perSceneShare;
                        Report();
                    });
                }
            }
            else
            {
                if (hasUnloadWork)
                {
                    yield return request.UnloadScenes(p =>
                    {
                        diskProgress = p * unloadShare;
                        Report();
                    });
                }

                yield return request.UnloadUnusedAssets();

                if (hasLoadWork)
                {
                    float loadOffset = hasUnloadWork ? unloadShare : 0f;
                    yield return request.LoadScenes(p =>
                    {
                        diskProgress = loadOffset + p * loadShare;
                        Report();
                    });
                }
            }

            request.SetActiveScene(request.ActiveScene);

            yield return request.WaitForInitializers(p =>
            {
                initializationProgress = p;
                Report();
            });
        }

        private static bool WillUnloadAllLoadedScenes(LoadingRequest request)
        {
            int loadedCount = SceneManager.sceneCount;
            int unloadCount = 0;

            for (int i = 0; i < request.ScenesToUnload.Count; i++)
            {
                var scene = request.ScenesToUnload[i];
                if (request.IsPersistent(scene) == false && scene.IsValid() && scene.isLoaded)
                    unloadCount++;
            }

            return unloadCount >= loadedCount;
        }
    }
}
