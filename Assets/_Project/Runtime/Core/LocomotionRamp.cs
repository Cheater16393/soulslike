using UnityEngine;

namespace Souls.Core
{
    /// <summary>
    /// Pure ramping maths for ground movement, kept out of the component so the acceleration curve is
    /// testable without a scene. Instant velocity changes are what make a code-driven character feel like a
    /// shopping trolley, so both ends of the ramp are explicit.
    /// </summary>
    public static class LocomotionRamp
    {
        public static Vector3 Approach(Vector3 current, Vector3 desired, float acceleration,
                                      float deceleration, float dt)
        {
            bool speedingUp = desired.sqrMagnitude > current.sqrMagnitude;
            float rate = speedingUp ? acceleration : deceleration;
            return Vector3.MoveTowards(current, desired, rate * dt);
        }

        public static Vector3 DesiredVelocity(Vector3 intent, float walkSpeed, float runSpeed, bool running)
        {
            Vector3 direction = new Vector3(intent.x, 0f, intent.z);
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            return direction * (running ? runSpeed : walkSpeed);
        }
    }
}
