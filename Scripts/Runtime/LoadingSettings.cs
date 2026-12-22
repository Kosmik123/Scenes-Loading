using UnityEngine;

namespace Bipolar.SceneManagement
{
    [CreateAssetMenu(menuName = Paths.Root + AssetName, fileName = AssetName)]
    public sealed class LoadingSettings : ScriptableObject
    {
        public const string AssetName = nameof(LoadingSettings);

        [Space]
        [SerializeField]
        [Tooltip("If not set: default loading strategy will be used.\nIf set: specified loading strategy will be used. ")]
        private Optional<LoadingStrategy> loadingStrategy;
        public LoadingStrategy LoadingStrategy => loadingStrategy;

        [Tooltip("If enabled, the Boot scene (build index 0) stays loaded while switching contexts.")]
        [SerializeField]
        private bool keepBootLoaded = true;
        public bool KeepBootLoaded => keepBootLoaded;

        // TODO: Implement
        //[SerializeField]
        //[Tooltip("If not set: Boot scene will be always loaded.\nIf set: global context scenes will be always loaded.")]
        //private Optional<SceneContext> globalScenesContext;
        //public SceneContext GlobalScenesContext => globalScenesContext; 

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
            else if (instance != this)
            {
                if (Application.isPlaying)
                    Destroy(this);
                else
                    DestroyImmediate(this);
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

