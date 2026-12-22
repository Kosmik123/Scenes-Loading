using UnityEngine;
using UnityEngine.UI;

namespace Bipolar.SceneManagement.UI
{
    public class LoadingProgressBarSlider : LoadingProgressBar
    {
        [SerializeField]
        private Slider progressBar;

        protected override float CurrentProgress
        {
            get => progressBar ? progressBar.value : 0f;
            set
            {
                if (progressBar)
                    progressBar.value = value;
            }
        }

        private void Reset()
        {
            progressBar = GetComponentInChildren<Slider>();
        }
    }
}
