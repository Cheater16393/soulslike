using UnityEngine;

namespace Souls.Core
{
    public static class SoulsBootstrap
    {
        /// <summary>
        /// Hit windows are sampled on the fixed step, so the logic rate is part of the combat feel and is
        /// pinned in code instead of relying on whoever last touched Project Settings.
        /// </summary>
        public const float LogicHz = 120f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = 1f / LogicHz;
        }
    }
}
