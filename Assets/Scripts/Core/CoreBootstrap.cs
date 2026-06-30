using BurgerSim.Core.Config;
using BurgerSim.Core.Input;
using BurgerSim.Core.Services;
using UnityEngine;

namespace BurgerSim.Core
{
    public static class CoreBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var config = new ConfigService();
            config.Load();
            ServiceHost.Register<IConfigService>(config);

            InputHandling.EnsureInitialized();
        }
    }
}
