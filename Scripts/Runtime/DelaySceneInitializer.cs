using UnityEngine;

namespace Bipolar.SceneManagement
{
    public class DelaySceneInitializer : SceneInitializer
    {
        [SerializeField, Min(0f)]
        private float loadingDuration = 1f;

        private float timer;

        public override float InitializationProgress => loadingDuration > 0f ? Mathf.Clamp01(timer / loadingDuration) : 1f;

        private void Update()
        {
            timer += Time.deltaTime;
        }
    }
}
