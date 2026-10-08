namespace Souls.Core
{
    /// <summary>
    /// Single source of truth for ground speeds. The character controller, the Animator blend tree and the
    /// tests all read these numbers, because locomotion only looks right when the clip tempo and the actual
    /// metres-per-second agree — which is the cause of foot sliding.
    /// </summary>
    public static class LocomotionTuning
    {
        public const float WalkSpeed = 2.0f;
        public const float RunSpeed = 5.0f;

        public const float Acceleration = 14f;
        public const float RunAcceleration = 18f;
        public const float Deceleration = 16f;

        public const float TurningWhileMoving = 900f;
        public const float TurningWhileStanding = 420f;
    }
}
