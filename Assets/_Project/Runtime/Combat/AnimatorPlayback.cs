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
        public const string SpeedXParameter = "SpeedX";
        public const string SpeedZParameter = "SpeedZ";

        static readonly int SpeedId = Animator.StringToHash(SpeedParameter);
        static readonly int SpeedXId = Animator.StringToHash(SpeedXParameter);
        static readonly int SpeedZId = Animator.StringToHash(SpeedZParameter);

        public static bool Play(Animator animator, int layer, string stateName, float fadeSeconds)
        {
            if (animator == null || !animator.isActiveAndEnabled || string.IsNullOrEmpty(stateName)) return false;
            int hash = Animator.StringToHash(stateName);
            if (!animator.HasState(layer, hash)) return false;
            animator.CrossFadeInFixedTime(hash, fadeSeconds, layer);
            return true;
        }

        /// <summary>
        /// Directional blending needs velocity in the character's own space: a sideways step and a forward
        /// step have the same magnitude and must not play the same clip.
        /// </summary>
        public static void SetLocomotion(Animator animator, Vector3 worldVelocity, Transform orientation)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;

            Vector3 local = orientation != null
                ? orientation.InverseTransformDirection(new Vector3(worldVelocity.x, 0f, worldVelocity.z))
                : worldVelocity;

            animator.SetFloat(SpeedXId, local.x);
            animator.SetFloat(SpeedZId, local.z);
            animator.SetFloat(SpeedId, local.magnitude);
        }
    }
}
