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

        public abstract IEnumerator Execute(LoadingRequest request);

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

    [CreateAssetMenu(menuName = Paths.LoadingStrategy + "Default", fileName = nameof(DefaultLoadingStrategy))]
    public class DefaultLoadingStrategy : LoadingStrategy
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

            if (hasLoadWork)
            {
                float loadShare = hasUnloadWork ? 0.5f : 1f;
                yield return request.LoadScenes(p =>
                {
                    diskProgress = p * loadShare;
                    Report();
                });
            }

            // Set active scene before unloading so Unity allows unloading Boot when KeepBootLoaded is false.
            request.SetActiveScene(request.ActiveScene);

            if (hasUnloadWork)
            {
                float unloadOffset = hasLoadWork ? 0.5f : 0f;
                float unloadShare = hasLoadWork ? 0.5f : 1f;
                yield return request.UnloadScenes(p =>
                {
                    diskProgress = unloadOffset + p * unloadShare;
                    Report();
                });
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
