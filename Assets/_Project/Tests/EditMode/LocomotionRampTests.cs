using NUnit.Framework;
using Souls.Core;
using UnityEngine;

namespace Souls.Tests
{
    /// <summary>
    /// Locomotion is code-driven, so the ramp is the only thing standing between "walking" and "a box
    /// teleporting". These check the curve, not the component.
    /// </summary>
    public class LocomotionRampTests
    {
        const float Dt = 1f / 120f;

        [Test]
        public void Intent_IsFlattenedAndSpeedSelected()
        {
            Vector3 walk = LocomotionRamp.DesiredVelocity(new Vector3(0f, 0f, 1f), 2f, 5f, false);
            Vector3 run = LocomotionRamp.DesiredVelocity(new Vector3(0f, 0f, 1f), 2f, 5f, true);

            Assert.That(walk.magnitude, Is.EqualTo(2f).Within(0.001f));
            Assert.That(run.magnitude, Is.EqualTo(5f).Within(0.001f));
            Assert.That(walk.y, Is.EqualTo(0f), "vertical intent must never leak into ground movement");
        }

        [Test]
        public void DiagonalIntent_IsNotFasterThanCardinal()
        {
            Vector3 diagonal = LocomotionRamp.DesiredVelocity(new Vector3(1f, 0f, 1f), 2f, 5f, true);
            Assert.That(diagonal.magnitude, Is.EqualTo(5f).Within(0.001f),
                "running diagonally at 1.41x speed would break every spacing decision the player makes");
        }

        [Test]
        public void Ramp_ReachesTargetSpeedAndStaysThere()
        {
            Vector3 current = Vector3.zero;
            Vector3 desired = Vector3.forward * LocomotionTuning.RunSpeed;

            for (int frame = 0; frame < 120; frame++)
            {
                current = LocomotionRamp.Approach(current, desired, LocomotionTuning.Acceleration,
                                                  LocomotionTuning.Deceleration, Dt);
            }

            Assert.That(current.magnitude, Is.EqualTo(LocomotionTuning.RunSpeed).Within(0.001f));
        }

        [Test]
        public void Ramp_NeverOvershoots()
        {
            Vector3 current = Vector3.zero;
            Vector3 desired = Vector3.forward * LocomotionTuning.WalkSpeed;
            float peak = 0f;

            for (int frame = 0; frame < 240; frame++)
            {
                current = LocomotionRamp.Approach(current, desired, LocomotionTuning.Acceleration,
                                                  LocomotionTuning.Deceleration, Dt);
                peak = Mathf.Max(peak, current.magnitude);
            }

            Assert.That(peak, Is.LessThanOrEqualTo(LocomotionTuning.WalkSpeed + 0.001f));
        }

        [Test]
        public void Release_BringsCharacterToStopInFiniteTime()
        {
            Vector3 current = Vector3.forward * LocomotionTuning.RunSpeed;
            Vector3 stopped = Vector3.zero;

            for (int frame = 0; frame < 240; frame++)
            {
                current = LocomotionRamp.Approach(current, stopped, LocomotionTuning.Acceleration,
                                                  LocomotionTuning.Deceleration, Dt);
            }

            Assert.That(current.magnitude, Is.EqualTo(0f));
        }

        [Test]
        public void TurnAround_PassesThroughZeroInsteadOfTeleportingSpeed()
        {
            Vector3 current = Vector3.forward * LocomotionTuning.WalkSpeed;
            Vector3 desired = Vector3.back * LocomotionTuning.WalkSpeed;

            Vector3 next = LocomotionRamp.Approach(current, desired, LocomotionTuning.Acceleration,
                                                   LocomotionTuning.Deceleration, Dt);

            Assert.That(next.magnitude, Is.LessThan(current.magnitude),
                "reversing must decelerate through zero, not flip the velocity vector in one frame");
        }
    }
}
