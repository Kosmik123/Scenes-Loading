using UnityEngine;

namespace Bipolar.SceneManagement.UI
{
    public abstract class LoadingProgressBar : MonoBehaviour
    {
        [SerializeField, Min(0.01f)]
        private float fillSpeed = 1f;

        private float targetProgress;

        protected abstract float CurrentProgress { get; set; }

        private void OnEnable()
        {
            targetProgress = LoadingManager.Progress;
            CurrentProgress = targetProgress;
            LoadingManager.OnLoadingProgressChanged += UpdateTargetProgress;
        }

        private void Update()
        {
            CurrentProgress = Mathf.MoveTowards(CurrentProgress, targetProgress, Time.unscaledDeltaTime * fillSpeed);
        }

        private void UpdateTargetProgress(float progress)
        {
            targetProgress = progress;
        }

        private void OnDisable()
        {
            LoadingManager.OnLoadingProgressChanged -= UpdateTargetProgress;
        }
    }
}
