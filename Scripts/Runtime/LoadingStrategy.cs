using System.Collections;
using UnityEngine;

namespace Bipolar.SceneManagement
{
    public abstract class LoadingStrategy : ScriptableObject
    {
        private static LoadingStrategy defaultStrategy;
        public static LoadingStrategy Default
        {
            get
            {
                if (defaultStrategy == null)
                {
                    defaultStrategy = CreateInstance<DefaultLoadingStrategy>();
                    defaultStrategy.hideFlags = HideFlags.HideAndDontSave;
                }

                return defaultStrategy;
            }
        }

        public abstract IEnumerator ExecuteCo(LoadingRequest request);

        protected static float CalculateWeightedProgress(float diskProgress, float initializationProgress, float diskWeight, float initializationWeight, bool hasDiskWork)
        {
            float activeDiskWeight = hasDiskWork ? Mathf.Max(0f, diskWeight) : 0f;
            float activeInitWeight = Mathf.Max(0f, initializationWeight);
            float totalWeight = activeDiskWeight + activeInitWeight;

            if (totalWeight <= 0f)
                return Mathf.Clamp01(initializationProgress);

            float weighted = (diskProgress * activeDiskWeight + initializationProgress * activeInitWeight) / totalWeight;
            return Mathf.Clamp01(weighted);
        }
    }

    [CreateAssetMenu(menuName = Paths.Root + "Default Loading Strategy", fileName = nameof(DefaultLoadingStrategy))]
    public class DefaultLoadingStrategy : LoadingStrategy
    {
        [SerializeField, Min(0f)]
        private float diskWeight = 0.5f;

        [SerializeField, Min(0f)]
        private float initializationWeight = 0.5f;

        public override IEnumerator ExecuteCo(LoadingRequest request)
        {
            bool hasDiskWork = request.HasDiskWork;
            float diskProgress = hasDiskWork ? 0f : 1f;
            float initializationProgress = 0f;

            void Report()
            {
                float progress = CalculateWeightedProgress(diskProgress, initializationProgress, diskWeight, initializationWeight, hasDiskWork);
                request.ReportProgress(progress);
            }

            if (hasDiskWork)
            {
                yield return request.LoadAndUnloadScenesCo(p =>
                {
                    diskProgress = p;
                    Report();
                });
            }

            yield return request.UnloadUnusedAssetsCo();

            yield return request.WaitForInitializersCo(p =>
            {
                initializationProgress = p;
                Report();
            });

            request.SetActiveScene(request.ActiveSceneBuildIndex);
        }
    }
}
