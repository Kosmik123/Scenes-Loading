using UnityEngine;

namespace Bipolar.SceneManagement
{
    public abstract class SceneInitializer : MonoBehaviour, IInitializer
    {
        public abstract float InitializationProgress { get; }

        protected virtual void Awake()
        {
            LoadingManager.AddInitializer(this);
        }
    }
}
