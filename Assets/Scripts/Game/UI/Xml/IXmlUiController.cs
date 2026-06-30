using BurgerSim.Core.UI;

namespace BurgerSim.Game.UI.Xml
{
    public interface IXmlUiController
    {
        void Initialize(UIHandler uiHandler, string sceneName);
        void Teardown();
    }
}
