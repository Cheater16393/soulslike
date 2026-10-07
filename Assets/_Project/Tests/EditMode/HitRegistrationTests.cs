using NUnit.Framework;
using Souls.Combat;
using UnityEngine;
using UnityEngine.TestTools;

namespace Souls.Tests
{
    public class HitRegistrationTests
    {
        HitRegistration registration;
        GameObject first;
        GameObject second;

        [SetUp]
        public void SetUp()
        {
            registration = new HitRegistration();
            first = new GameObject("first");
            first.AddComponent<BoxCollider>();
            second = new GameObject("second");
            second.AddComponent<BoxCollider>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void SameTarget_SameWindow_RegistersOnce()
        {
            var collider = first.GetComponent<Collider>();
            Assert.That(registration.TryRegister(collider, "swing"), Is.True);
            Assert.That(registration.TryRegister(collider, "swing"), Is.False);
            Assert.That(registration.Count, Is.EqualTo(1));
        }

        [Test]
        public void DifferentTargets_BothRegister()
        {
            Assert.That(registration.TryRegister(first.GetComponent<Collider>(), "swing"), Is.True);
            Assert.That(registration.TryRegister(second.GetComponent<Collider>(), "swing"), Is.True);
            Assert.That(registration.Count, Is.EqualTo(2));
        }

        [Test]
        public void Reset_AllowsTheNextSwingToHitAgain()
        {
            var collider = first.GetComponent<Collider>();
            registration.TryRegister(collider, "swing");
            registration.Reset();
            Assert.That(registration.TryRegister(collider, "swing"), Is.True);
        }

        [Test]
        public void NullCollider_NeverRegisters()
        {
            Assert.That(registration.TryRegister(null, "swing"), Is.False);
        }
    }
}
