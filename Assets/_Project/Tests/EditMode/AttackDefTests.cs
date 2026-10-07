using System.Collections.Generic;
using NUnit.Framework;
using Souls.Core;
using Souls.Data;
using UnityEngine;
using UnityEngine.TestTools;

namespace Souls.Tests
{
    /// <summary>Attack timing is pure data, so the rules that decide "was this hit fair" are testable without a scene.</summary>
    public class AttackDefTests
    {
        readonly List<HitWindow> buffer = new List<HitWindow>();
        AttackDef def;

        [SetUp]
        public void SetUp()
        {
            buffer.Clear();
            def = ScriptableObject.CreateInstance<AttackDef>();
            Serialized(def, "cancelFromNormalized", 0.5f);
            Serialized(def, "totalDurationSeconds", 1f);
            Serialized(def, "windows", new[]
            {
                Window("swing", 0.3f, 0.45f),
                Window("recover-tail", 0.7f, 0.8f)
            });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(def);

        [Test]
        public void Window_IsActiveOnlyInsideItsRange()
        {
            Assert.That(AttackDef.TryGetActiveWindows(def, 0.29f, buffer), Is.False);
            Assert.That(AttackDef.TryGetActiveWindows(def, 0.30f, buffer), Is.True);
            Assert.That(AttackDef.TryGetActiveWindows(def, 0.449f, buffer), Is.True);
            Assert.That(AttackDef.TryGetActiveWindows(def, 0.45f, buffer), Is.False,
                "end of the window must be exclusive or the tail frame double-hits");
        }

        [Test]
        public void TwoWindows_CanBeActiveAtOnce()
        {
            Serialized(def, "windows", new[]
            {
                Window("a", 0.2f, 0.4f),
                Window("b", 0.35f, 0.6f)
            });
            Assert.That(AttackDef.TryGetActiveWindows(def, 0.38f, buffer), Is.True);
            Assert.That(buffer.Count, Is.EqualTo(2));
        }

        [Test]
        public void Cancel_IsRefusedBeforeRecoveryBegins()
        {
            Assert.That(def.AllowsCancelAt(0.4f, CombatAction.Roll), Is.False);
            Assert.That(def.AllowsCancelAt(0.5f, CombatAction.Roll), Is.True);
            Assert.That(def.AllowsCancelAt(1f, CombatAction.None), Is.False,
                "no action can be cancelled into nothing");
        }

        [Test]
        public void NullAttack_ProducesNoWindows()
        {
            Assert.That(AttackDef.TryGetActiveWindows(null, 0.5f, buffer), Is.False);
        }

        static HitWindow Window(string label, float from, float to)
        {
            var window = new HitWindow { label = label, startNormalized = from, endNormalized = to, damage = 10f };
            return window;
        }

        static void Serialized(AttackDef target, string field, object value)
        {
            var info = typeof(AttackDef).GetField(field, System.Reflection.BindingFlags.Instance |
                                                          System.Reflection.BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, "AttackDef lost its '" + field + "' field");
            info.SetValue(target, value);
        }
    }
}
