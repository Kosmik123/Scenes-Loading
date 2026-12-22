using UnityEngine;

namespace Bipolar.SceneManagement
{
    public abstract class SceneInitializer : MonoBehaviour
    {
        public abstract float InitializationProgress { get; }
        public virtual bool IsInitialized => InitializationProgress >= 0.999f;

        protected virtual void Awake()
        {
            SceneLoading.AddInitializer(this);
        }
    }
}
