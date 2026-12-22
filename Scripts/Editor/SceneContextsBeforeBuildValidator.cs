using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Bipolar.SceneManagement.Editor
{
    internal sealed class SceneContextsBeforeBuildValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            string filter = $"t:{nameof(SceneContext)}";
            var allContextsGuids = AssetDatabase.FindAssets(filter);
            foreach (string guid in allContextsGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sceneContext = AssetDatabase.LoadAssetAtPath<SceneContext>(path);
                if (sceneContext)
                    sceneContext.SerializeScenesIndices();
            }
        }
    }
}
