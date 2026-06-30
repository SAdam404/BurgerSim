using BurgerSim.Core.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BurgerSim.Game.UI.Xml
{
    [DefaultExecutionOrder(-8000)]
    public sealed class XmlUiManager : MonoBehaviour
    {
        private const string MainMenuResource = "UI/main_menu";
        private const string KitchenResource = "UI/kitchen_gameplay";
        private const string ResultsResource = "UI/results";

        private static XmlUiManager _instance;

        [SerializeField] private UIHandler uiHandler;
        [SerializeField] private bool verboseLogging;

        private MonoBehaviour _activeController;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            if (uiHandler == null)
                uiHandler = GetComponent<UIHandler>();

            if (uiHandler == null)
                uiHandler = gameObject.AddComponent<UIHandler>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BuildForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ClearActiveController();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode _)
        {
            BuildForScene(scene.name);
        }

        private void BuildForScene(string sceneName)
        {
            if (uiHandler == null)
                return;

            var resourcePath = ResolveResourcePath(sceneName);
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                uiHandler.ClearGeneratedUi();
                ClearActiveController();
                return;
            }

            var htmlAsset = Resources.Load<TextAsset>(resourcePath);
            if (htmlAsset == null)
            {
                Debug.LogWarning($"[BurgerSim.UI] Missing XML TextAsset in Resources/{resourcePath}");
                return;
            }

            uiHandler.ChangeHtml(htmlAsset, true);
            AttachController(sceneName);

            if (verboseLogging)
                Debug.Log($"[BurgerSim.UI] Built XML UI '{resourcePath}' for scene '{sceneName}'.");
        }

        private static string ResolveResourcePath(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return null;

            var normalized = sceneName.Trim().ToLowerInvariant();
            if (normalized.Contains("mainmenu") || normalized == "samplescene")
                return MainMenuResource;

            if (normalized.Contains("kitchen"))
                return KitchenResource;

            if (normalized.Contains("result"))
                return ResultsResource;

            return null;
        }

        private void AttachController(string sceneName)
        {
            ClearActiveController();

            if (string.IsNullOrWhiteSpace(sceneName))
                return;

            var normalized = sceneName.Trim().ToLowerInvariant();
            if (normalized.Contains("mainmenu") || normalized == "samplescene")
            {
                _activeController = gameObject.AddComponent<MainMenuXmlController>();
            }
            else if (normalized.Contains("kitchen"))
            {
                _activeController = gameObject.AddComponent<KitchenXmlController>();
            }
            else if (normalized.Contains("result"))
            {
                _activeController = gameObject.AddComponent<ResultsXmlController>();
            }

            if (_activeController is IXmlUiController controller)
                controller.Initialize(uiHandler, sceneName);
        }

        private void ClearActiveController()
        {
            if (!(_activeController is IXmlUiController controller))
                return;

            controller.Teardown();
            Destroy(_activeController);
            _activeController = null;
        }
    }
}
