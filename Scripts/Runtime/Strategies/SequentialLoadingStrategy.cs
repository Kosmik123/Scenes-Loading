using System.Collections;
using UnityEngine;

namespace Bipolar.SceneManagement
{
    [CreateAssetMenu(menuName = Paths.LoadingStrategy + "Sequential Loading Strategy", fileName = nameof(SequentialLoadingStrategy))]
    public class SequentialLoadingStrategy : LoadingStrategy
    {
        [SerializeField, Min(0f)]
        private float diskWeight = 0.5f;

        [SerializeField, Min(0f)]
        private float initializationWeight = 0.5f;

        public override IEnumerator Execute(LoadingRequest request)
        {
            int loadCount = request.ScenesToLoad.Count;
            int unloadCount = request.ScenesToUnload.Count;
            int totalSteps = loadCount + unloadCount;
            bool hasDiskWork = totalSteps > 0;
            float diskProgress = hasDiskWork ? 0f : 1f;
            float initializationProgress = 0f;

            void Report()
            {
                float progress = CalculateWeightedProgress(diskProgress, initializationProgress, diskWeight, initializationWeight, hasDiskWork);
                request.ReportProgress(progress);
            }

            int completedSteps = 0;
            for (int i = 0; i < loadCount; i++)
            {
                yield return request.LoadScene(request.ScenesToLoad[i], p =>
                {
                    diskProgress = (completedSteps + p) / totalSteps;
                    Report();
                });
                completedSteps++;
            }

            request.SetActiveScene(request.ActiveScene);

            for (int i = 0; i < unloadCount; i++)
            {
                yield return request.UnloadScene(request.ScenesToUnload[i], p =>
                {
                    diskProgress = (completedSteps + p) / totalSteps;
                    Report();
                });
                completedSteps++;
            }

            yield return request.UnloadUnusedAssets();

            yield return request.WaitForInitializers(p =>
            {
                initializationProgress = p;
                Report();
            });
        }
    }
}
