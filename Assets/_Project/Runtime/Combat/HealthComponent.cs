using System;
using Souls.Core;
using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// Health + poise (posture). Invulnerability is a flag owned by the character's current state,
    /// never a collider toggle, so i-frames stay frame-rate independent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 100f;
        [SerializeField] float maxPoise = 100f;
        [SerializeField] float poiseRecoveryDelay = 2f;
        [SerializeField] float poiseRecoveryRate = 25f;
        [SerializeField] float backstabMultiplier = 3f;
        [SerializeField] float guardDamageMultiplier = 0.2f;

        [SerializeField] CombatCharacter owner;

        public event Action<DamageInfo> Damaged;
        public event Action<GameObject> Died;
        public event Action GuardBroken;
        public event Action<DamageInfo> Parried;

        public float MaxHealth => maxHealth;
        public float MaxPoise => maxPoise;
        public float Current { get; private set; }
        public float Poise { get; private set; }
        public bool IsAlive => Current > 0f;

        /// <summary>Lazily resolved: the owning CombatCharacter may Awake after this component.</summary>
        public bool IsInvulnerable
        {
            get
            {
                if (owner == null) owner = GetComponentInParent<CombatCharacter>();
                return owner != null && owner.IsInvulnerable;
            }
        }

        public bool IsBlocking { get; private set; }
        public bool IsParrying { get; private set; }

        float lastPoiseChangeTime = float.NegativeInfinity;

        void Awake()
        {
            Current = maxHealth;
            Poise = maxPoise;
        }

        public void SetBlocking(bool blocking) => IsBlocking = blocking;

        public void SetParrying(bool parrying) => IsParrying = parrying;

        public void TakeDamage(in DamageInfo raw)
        {
            if (!IsAlive || IsInvulnerable) return;

            var info = raw;

            if (IsParrying && info.Category != AttackCategory.Unblockable && info.Attacker != null)
            {
                Parried?.Invoke(info);
                return;
            }

            if (info.IsBackstab) info.Amount *= backstabMultiplier;
            if (IsBlocking && info.Category != AttackCategory.Unblockable)
            {
                info.Amount *= guardDamageMultiplier;
                AddPoise(info.PoiseDamage);
            }

            Current = Mathf.Max(0f, Current - info.Amount);
            Damaged?.Invoke(info);

            if (Current <= 0f) Died?.Invoke(info.Attacker);
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }

        public void Revive()
        {
            Current = maxHealth;
            Poise = maxPoise;
            lastPoiseChangeTime = float.NegativeInfinity;
        }

        public void AddPoise(float amount)
        {
            if (amount <= 0f) return;
            Poise = Mathf.Max(0f, Poise - amount);
            lastPoiseChangeTime = Time.time;
            if (Poise <= 0f)
            {
                GuardBroken?.Invoke();
                Poise = maxPoise * 0.35f;
            }
        }

        void Update()
        {
            if (Poise >= maxPoise) return;
            if (Time.time - lastPoiseChangeTime < poiseRecoveryDelay) return;
            Poise = Mathf.Min(maxPoise, Poise + poiseRecoveryRate * Time.deltaTime);
        }

        public float HealthPercent => maxHealth > 0f ? Current / maxHealth : 0f;
        public float PoisePercent => maxPoise > 0f ? Poise / maxPoise : 0f;
    }
}
