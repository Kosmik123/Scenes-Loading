using UnityEngine;

namespace Bipolar.SceneManagement.UI
{
    public class LoadingScreen : MonoBehaviour
    {
        private void Awake()
        {
            var methodToCall = SceneLoading.IsLoading ? (System.Action)Show : Hide;
            methodToCall.Invoke();
            SceneLoading.OnLoadingStarted += Show;
            SceneLoading.OnLoadingEnded += Hide;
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
            SceneLoading.OnLoadingStarted -= Show;
            SceneLoading.OnLoadingEnded -= Hide;
        }
    }
}
