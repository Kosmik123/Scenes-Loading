using UnityEngine;

namespace Bipolar.SceneManagement
{
    public sealed class LoadingSettings : ScriptableObject
    {
        public const string AssetName = nameof(LoadingSettings);

        [Space]
        [SerializeField]
        [Tooltip("If not set: default loading strategy will be used.\nIf set: specified loading strategy will be used. ")]
        private Optional<LoadingStrategy> loadingStrategy;
        public LoadingStrategy LoadingStrategy
        {
            get => loadingStrategy;
#if UNITY_EDITOR
            set => loadingStrategy = value;
#endif
        }

        [Tooltip("If enabled, the Boot scene (build index 0) stays loaded while switching contexts.")]
        [SerializeField]
        private bool keepBootLoaded = true;
        public bool KeepBootLoaded
        {
            get => keepBootLoaded;
#if UNITY_EDITOR
            set => keepBootLoaded = value;
#endif
        }

        [SerializeField]
        [Tooltip("If set, scenes from this context (including its Includes) are loaded after Boot and stay loaded while switching contexts.")]
        private Optional<SceneContext> globalScenesContext;
        public SceneContext GlobalScenesContext
        {
            get => globalScenesContext;
#if UNITY_EDITOR
            set => globalScenesContext = value;
#endif
        }

        [SerializeField]
        [Tooltip("If not set: no context will be loaded on game start.\nIf set: starting context will be loaded on game start.")]
        private Optional<SceneContext> startingScenesContext;
        public SceneContext StartingScenesContext
        {
            get => startingScenesContext;
#if UNITY_EDITOR
            set => startingScenesContext = value;
#endif
        }
        
        private static LoadingSettings instance;
        public static LoadingSettings Instance
        {
            get
            {
                EnsureSettingsExist();
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateLoadingSettingsInstance()
        {
            if (Application.isPlaying == false)
                return;

            EnsureSettingsExist();
        }

        private static void EnsureSettingsExist()
        {
            if (instance)
                return;

            instance = Resources.Load<LoadingSettings>(AssetName);
            if (instance == null)
            {
                Debug.Log("No LoadingSettings in Resources. Creating empty settings");
                instance = CreateInstance<LoadingSettings>();
                instance.name = AssetName;
            }
        }

        private void Reset()
        {
#if UNITY_EDITOR
            var loadingStrategiesGuids = UnityEditor.AssetDatabase.FindAssets($"t:{nameof(SceneManagement.LoadingStrategy)}");
            if (loadingStrategiesGuids != null && loadingStrategiesGuids.Length > 0)
            {
                var defaultStrategyPath = UnityEditor.AssetDatabase.GUIDToAssetPath(loadingStrategiesGuids[0]);
                loadingStrategy = UnityEditor.AssetDatabase.LoadAssetAtPath<LoadingStrategy>(defaultStrategyPath);
            }
#endif
        }

        private void OnEnable()
        {
            if (instance == null)
            {
                Debug.Log(AssetName + " loaded");
                instance = this;
            }
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (name != AssetName)
            {
                name = AssetName;
                UnityEditor.AssetDatabase.RenameAsset(UnityEditor.AssetDatabase.GetAssetPath(this), AssetName);
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }
    }
}

