using UnityEngine;

namespace ReflectionOfAmber.Scripts.GlobalProject
{
    internal static class FrameRateSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }
    }
}
