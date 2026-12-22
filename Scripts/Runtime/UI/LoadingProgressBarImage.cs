using UnityEngine;
using UnityEngine.UI;

namespace Bipolar.SceneManagement.UI
{
    public class LoadingProgressBarImage : LoadingProgressBar
    {
        [SerializeField]
        private Image progressBar;

        protected override float CurrentProgress
        {
            get => progressBar ? progressBar.fillAmount : 0f;
            set
            {
                if (progressBar)
                    progressBar.fillAmount = value;
            }
        }

        private void Reset()
        {
            progressBar = GetComponentInChildren<Image>();
        }
    }
}
