using System.Reflection;
using NUnit.Framework;
using Souls.Combat;
using Souls.Core;
using Souls.Data;
using UnityEngine;

namespace Souls.Tests
{
    /// <summary>
    /// The behaviour that decides whether combat feels fair: a swing must land exactly once, must not be
    /// able to tunnel through a target between two samples, and must respect i-frames and backstab rules.
    /// </summary>
    public class HitboxSweeperTests
    {
        const float SwingDamage = 25f;
        const float MaxHealth = 100f;

        GameObject attackerGo;
        GameObject targetGo;
        Transform socket;
        HitboxSweeper sweeper;
        HealthComponent targetHealth;
        CombatCharacter targetCharacter;
        AttackDef attack;

        [SetUp]
        public void SetUp()
        {
            Time.fixedDeltaTime = 1f / 120f;

            attackerGo = new GameObject("Attacker");
            attackerGo.layer = GameLayers.Player;
            attackerGo.AddComponent<CharacterController>();
            attackerGo.AddComponent<CombatCharacter>();
            socket = new GameObject("Socket").transform;
            socket.SetParent(attackerGo.transform, false);
            socket.localPosition = Vector3.zero;

            sweeper = attackerGo.AddComponent<HitboxSweeper>();
            Set(sweeper, "socket", socket);

            targetGo = new GameObject("Target");
            targetGo.layer = GameLayers.Enemy;
            targetGo.transform.position = new Vector3(0f, 0f, 2f);
            // Facing the attacker by default so only the dedicated test exercises the backstab rule.
            targetGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            targetGo.AddComponent<CharacterController>();
            targetCharacter = targetGo.AddComponent<CombatCharacter>();
            targetHealth = targetGo.AddComponent<HealthComponent>();
            Set(targetHealth, "maxHealth", MaxHealth);
            targetHealth.Revive();

            GameObject hurtboxGo = new GameObject("Hurtbox Torso");
            hurtboxGo.transform.SetParent(targetGo.transform, false);
            hurtboxGo.transform.localPosition = new Vector3(0f, 1f, 0f);
            var hurtCollider = hurtboxGo.AddComponent<BoxCollider>();
            hurtCollider.size = new Vector3(1f, 2f, 1f);
            hurtboxGo.AddComponent<Hurtbox>();

            attack = ScriptableObject.CreateInstance<AttackDef>();
            var window = new HitWindow
            {
                label = "swing",
                startNormalized = 0.3f,
                endNormalized = 0.5f,
                damage = SwingDamage
            };
            window.volume.offset = new Vector3(0f, 1f, 0.9f);
            window.volume.halfExtents = new Vector3(0.4f, 0.5f, 0.6f);
            Set(attack, "windows", new[] { window });
            Set(attack, "cancelFromNormalized", 0.5f);
            Set(attack, "totalDurationSeconds", 1f);

            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(attackerGo);
            Object.DestroyImmediate(targetGo);
            Object.DestroyImmediate(attack);
        }

        [Test]
        public void FullSwing_LandsExactlyOnce()
        {
            sweeper.Begin(attack);
            for (float z = -0.5f; z <= 3.5f; z += 0.1f)
            {
                SweepTo(z, 0.4f);
            }

            Assert.That(sweeper.HitsThisAttack, Is.EqualTo(1));
            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth - SwingDamage));
        }

        [Test]
        public void TargetBetweenTwoSamples_IsStillHit()
        {
            sweeper.Begin(attack);

            // Both endpoints leave the volume clear of the target; only the sweep between them connects.
            SweepTo(-0.5f, 0.3f);
            Assert.That(sweeper.HitsThisAttack, Is.EqualTo(0), "the first pose should not be touching yet");
            SweepTo(2.6f, 0.45f);

            Assert.That(sweeper.HitsThisAttack, Is.EqualTo(1),
                "a discrete overlap test at each pose would tunnel straight through this swing");
            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth - SwingDamage));
        }

        [Test]
        public void OutsideTheWindow_NothingIsLive()
        {
            sweeper.Begin(attack);
            SweepTo(0.5f, 0.2f);
            SweepTo(3.0f, 0.6f);

            Assert.That(sweeper.HitsThisAttack, Is.EqualTo(0));
            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth));
        }

        [Test]
        public void InvulnerableTarget_TakesNoDamage()
        {
            targetCharacter.SetInvulnerable(true);
            sweeper.Begin(attack);
            SweepTo(1.1f, 0.4f);

            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth));
        }

        [Test]
        public void TurnedAwayTarget_IsABackstab()
        {
            targetGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            Physics.SyncTransforms();

            sweeper.Begin(attack);
            SweepTo(1.1f, 0.4f);

            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth - SwingDamage * 3f),
                "backstab multiplier is 3x");
        }

        [Test]
        public void SecondSwing_CanHitTheSameTargetAgain()
        {
            sweeper.Begin(attack);
            SweepTo(1.1f, 0.4f);
            sweeper.End();

            sweeper.Begin(attack);
            SweepTo(1.1f, 0.4f);

            Assert.That(targetHealth.Current, Is.EqualTo(MaxHealth - SwingDamage * 2f));
        }

        void SweepTo(float socketZ, float normalizedTime)
        {
            socket.position = new Vector3(0f, 0f, socketZ);
            Physics.SyncTransforms();
            sweeper.Sample(attack, normalizedTime);
        }

        static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, target.GetType().Name + " lost its '" + field + "' field");
            info.SetValue(target, value);
        }
    }
}
