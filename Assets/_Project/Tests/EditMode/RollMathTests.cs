using NUnit.Framework;
using Souls.Combat;
using UnityEngine;

namespace Souls.Tests
{
    /// <summary>
    /// The roll is the one move whose travelled distance is a spacing promise to the player: it decides
    /// whether an attack is dodgeable. Distance must therefore survive a clip change and a timestep change.
    /// </summary>
    public class RollMathTests
    {
        const float Distance = 3.2f;
        const float Duration = 1.17f;

        [Test]
        public void Progress_SpansZeroToOne()
        {
            Assert.That(RollState.Progress(0f), Is.EqualTo(0f));
            Assert.That(RollState.Progress(1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(RollState.Progress(2f), Is.EqualTo(1f), "clamped past the end of the clip");
        }

        [Test]
        public void Progress_IsMonotonic()
        {
            float previous = float.NegativeInfinity;
            for (float t = 0f; t <= 1.0001f; t += 0.05f)
            {
                float value = RollState.Progress(t);
                Assert.That(value, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }
        }

        [Test]
        public void Roll_BurstsThenSettles()
        {
            Assert.That(RollState.Progress(0.5f), Is.GreaterThan(0.6f),
                "half the roll time should already have covered most of the ground, or the dodge reads as a slide");
        }

        [Test]
        public void Roll_CoversConfiguredDistanceAtAnyFixedStep(
            [Values(1f / 30f, 1f / 60f, 1f / 120f, 1f / 240f)] float step)
        {
            float travelled = 0f;
            float t = 0f;

            while (t < 1f)
            {
                float next = Mathf.Min(t + step / Duration, 1f);
                travelled += Distance * (RollState.Progress(next) - RollState.Progress(t));
                t = next;
            }

            Assert.That(travelled, Is.EqualTo(Distance).Within(0.001f),
                "a dodge that travels further at low frame rates is a cheat code, not a mechanic");
        }

        [Test]
        public void Roll_DistanceDoesNotDependOnClipLength([Values(0.8f, 1.17f, 2.37f)] float duration)
        {
            float travelled = 0f;
            float t = 0f;
            const float step = 1f / 120f;

            while (t < 1f)
            {
                float next = Mathf.Min(t + step / duration, 1f);
                travelled += Distance * (RollState.Progress(next) - RollState.Progress(t));
                t = next;
            }

            Assert.That(travelled, Is.EqualTo(Distance).Within(0.001f));
        }
    }
}
