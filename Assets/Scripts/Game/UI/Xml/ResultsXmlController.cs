using BurgerSim.Core.Events;
using BurgerSim.Core.UI;
using UnityEngine;

namespace BurgerSim.Game.UI.Xml
{
    public sealed class ResultsXmlController : MonoBehaviour, IXmlUiController
    {
        public void Initialize(UIHandler uiHandler, string _)
        {
            uiHandler?.SetText("ResultsTitle", "Muszak vege");

            AppEvents.Subscribe("ui.results.retry", OnRetryClicked);
            AppEvents.Subscribe("ui.results.menu", OnMenuClicked);
        }

        public void Teardown()
        {
            AppEvents.Unsubscribe("ui.results.retry", OnRetryClicked);
            AppEvents.Unsubscribe("ui.results.menu", OnMenuClicked);
        }

        private static void OnRetryClicked(AppEventArg _)
        {
            SceneNavigator.LoadFirstAvailable("KitchenGameplay", "Kitchen", "SampleScene");
        }

        private static void OnMenuClicked(AppEventArg _)
        {
            SceneNavigator.LoadFirstAvailable("MainMenu", "MainMenuScene", "SampleScene");
        }
    }
}
