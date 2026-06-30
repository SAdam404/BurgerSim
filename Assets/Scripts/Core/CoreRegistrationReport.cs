using BurgerSim.Core.Config;
using BurgerSim.Core.Services;
using UnityEngine;

namespace BurgerSim.Core
{
    public static class CoreRegistrationReport
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Report()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var configRegistered = ServiceHost.TryGet<IConfigService>(out _);
            Debug.Log($"[BurgerSim.Core] Startup check. Config service registered: {configRegistered}");
#endif
        }
    }
}
