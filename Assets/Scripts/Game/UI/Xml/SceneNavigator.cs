using UnityEngine;
using UnityEngine.SceneManagement;

namespace BurgerSim.Game.UI.Xml
{
    public static class SceneNavigator
    {
        public static bool LoadFirstAvailable(params string[] sceneNames)
        {
            if (sceneNames == null || sceneNames.Length == 0)
                return false;

            for (var i = 0; i < sceneNames.Length; i++)
            {
                var sceneName = sceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneName))
                    continue;

                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                    continue;

                SceneManager.LoadScene(sceneName);
                return true;
            }

#if UNITY_EDITOR
            for (var i = 0; i < sceneNames.Length; i++)
            {
                var sceneName = sceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneName))
                    continue;

                var scenePath = TryFindSceneAssetPath(sceneName);
                if (string.IsNullOrWhiteSpace(scenePath))
                    continue;

                var loadParams = new LoadSceneParameters(LoadSceneMode.Single);
                if (Application.isPlaying)
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scenePath, loadParams);
                else
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

                Debug.LogWarning($"[BurgerSim.UI] Loaded scene '{scenePath}' via editor fallback because it is not in Build Settings.");
                return true;
            }
#endif

            Debug.LogWarning("[BurgerSim.UI] No target scene from requested candidates is included in Build Settings.");
            return false;
        }

#if UNITY_EDITOR
        private static string TryFindSceneAssetPath(string sceneName)
        {
            var normalizedTarget = sceneName.Trim().ToLowerInvariant();
            var guidList = UnityEditor.AssetDatabase.FindAssets("t:Scene " + sceneName);

            for (var i = 0; i < guidList.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guidList[i]);
                if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".unity"))
                    continue;

                var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(fileName, sceneName, System.StringComparison.OrdinalIgnoreCase) ||
                    fileName.ToLowerInvariant().Contains(normalizedTarget))
                {
                    return path;
                }
            }

            return null;
        }
#endif
    }
}
