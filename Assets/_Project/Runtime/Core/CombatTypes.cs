using UnityEngine;

namespace Souls.Core
{
    public enum CombatAction
    {
        None = 0,
        Move,
        Attack,
        Heavy,
        Roll,
        Guard,
        Parry,
        Interact,
        Rest,
        Stagger,
        Dead
    }

    public enum AttackCategory
    {
        Light = 0,
        Heavy,
        Unblockable,
        Projectile
    }

    /// <summary>Mutable payload passed through the damage pipeline. Small on purpose: it is created per hit, not per frame.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public float PoiseDamage;
        public float StaminaDamage;
        public GameObject Attacker;
        public Vector3 Direction;
        public Vector3 Point;
        public AttackCategory Category;
        public bool IsBackstab;
        public string WindowLabel;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        bool IsInvulnerable { get; }
        void TakeDamage(in DamageInfo info);
    }
}
