using UnityEngine;

namespace Bipolar.SceneManagement.UI
{
    public class LoadingScreen : MonoBehaviour
    {
        private void Awake()
        {
            if (LoadingManager.Instance)
            {
                var methodToCall = LoadingManager.Instance.IsLoading ? (System.Action)Show : Hide;
                methodToCall.Invoke();
            }
            LoadingManager.OnLoadingStarted += Show;
            LoadingManager.OnLoadingEnded += Hide;
        }

        private void Show() 
        {
            gameObject.SetActive(true);    
        }

        private void Hide() 
        {
            gameObject.SetActive(false);    
        }

        private void OnDestroy()
        {
            LoadingManager.OnLoadingStarted -= Show;
            LoadingManager.OnLoadingEnded -= Hide;
        }
    }
}
