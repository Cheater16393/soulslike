using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// Crossfades into an Animator state only when that state actually exists, so combat code can ask for
    /// "Roll" or "Parry" before the matching clip has been authored without spraying warnings every frame.
    /// </summary>
    public static class AnimatorPlayback
    {
        public const string Locomotion = "Locomotion";
        public const string Guard = "Guard";
        public const string Impact = "Impact";
        public const string Death = "Death";
        public const string Roll = "Roll";
        public const string SpeedParameter = "Speed";

        static readonly int SpeedId = Animator.StringToHash(SpeedParameter);

        public static bool Play(Animator animator, int layer, string stateName, float fadeSeconds)
        {
            if (animator == null || !animator.isActiveAndEnabled || string.IsNullOrEmpty(stateName)) return false;
            int hash = Animator.StringToHash(stateName);
            if (!animator.HasState(layer, hash)) return false;
            animator.CrossFadeInFixedTime(hash, fadeSeconds, layer);
            return true;
        }

        public static void SetSpeed(Animator animator, float speed)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.SetFloat(SpeedId, speed);
        }
    }
}
