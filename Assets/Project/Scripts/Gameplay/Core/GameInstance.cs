using UnityEngine;

namespace Idle.Gameplay
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class GameInstance
    {
        public static GameInstance Instance { get; private set; }

        private GameInstance()
        {
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Instance = new GameInstance();
        }
    }
}
