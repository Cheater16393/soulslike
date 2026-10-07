using System;
using System.Collections.Generic;
using Souls.Core;
using Souls.Data;
using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// Sweeps the attack's hit volumes between consecutive physics poses instead of trusting a single
    /// animation event. A fast swing can pass completely through a target inside one tick, so the query
    /// is always a cast from the previous pose to the current one; a stationary pose falls back to an overlap.
    /// Sampling happens on the fixed step, which makes hit registration independent of render frame rate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitboxSweeper : MonoBehaviour
    {
        const int QueryCapacity = 16;
        const float SweepEpsilon = 0.0001f;

        [SerializeField] Transform socket;
        [SerializeField] LayerMask hurtboxLayer = GameLayers.Mask(GameLayers.Hurtbox);
        [SerializeField] float backstabDotThreshold = 0.55f;

        readonly HitRegistration registration = new HitRegistration();
        readonly List<HitWindow> activeWindows = new List<HitWindow>(4);
        readonly RaycastHit[] castResults = new RaycastHit[QueryCapacity];
        readonly Collider[] overlapResults = new Collider[QueryCapacity];

        AttackDef attack;
        bool hasPreviousPose;
        Vector3 previousCenter;
        Quaternion previousRotation;

        public event Action<HitWindow, HealthComponent> HitLanded;

        public bool IsLive => attack != null;
        public AttackDef Attack => attack;
        public int HitsThisAttack => registration.Count;
        public float NormalizedTime { get; set; }

        public void Begin(AttackDef def, Transform weaponSocket = null)
        {
            attack = def;
            if (weaponSocket != null) socket = weaponSocket;
            registration.Reset();
            hasPreviousPose = false;
            NormalizedTime = 0f;
        }

        public void End()
        {
            attack = null;
            hasPreviousPose = false;
        }

        void FixedUpdate()
        {
            if (attack == null) return;
            Sample(attack, NormalizedTime);
        }

        /// <summary>Public for the state machine, editor tools and tests.</summary>
        public void Sample(AttackDef def, float t)
        {
            if (def == null) return;
            Transform root = socket != null ? socket : transform;

            if (!AttackDef.TryGetActiveWindows(def, t, activeWindows))
            {
                hasPreviousPose = false;
                return;
            }

            for (int i = 0; i < activeWindows.Count; i++)
            {
                HitWindow window = activeWindows[i];
                Vector3 center = window.volume.WorldCenter(root);
                Quaternion rotation = window.volume.WorldRotation(root);
                Vector3 start = hasPreviousPose ? previousCenter : center;

                QueryVolume(window, start, center, rotation);

                previousCenter = center;
                previousRotation = rotation;
                hasPreviousPose = true;
            }
        }

        void QueryVolume(HitWindow window, Vector3 start, Vector3 end, Quaternion rotation)
        {
            Vector3 delta = end - start;
            float distance = delta.magnitude;
            int hitCount;

            if (window.volume.shape == HitboxVolume.VolumeShape.Box)
            {
                Vector3 half = window.volume.halfExtents;
                if (distance <= SweepEpsilon)
                {
                    hitCount = Physics.OverlapBoxNonAlloc(end, half, overlapResults, rotation, hurtboxLayer,
                        QueryTriggerInteraction.Collide);
                    for (int i = 0; i < hitCount; i++) TryApply(window, overlapResults[i]);
                    return;
                }
                hitCount = Physics.BoxCastNonAlloc(start, half, delta / distance, castResults, rotation, distance,
                    hurtboxLayer, QueryTriggerInteraction.Collide);
            }
            else
            {
                float radius = window.volume.radius;
                if (distance <= SweepEpsilon)
                {
                    hitCount = Physics.OverlapSphereNonAlloc(end, radius, overlapResults, hurtboxLayer,
                        QueryTriggerInteraction.Collide);
                    for (int i = 0; i < hitCount; i++) TryApply(window, overlapResults[i]);
                    return;
                }
                hitCount = Physics.SphereCastNonAlloc(start, radius, delta / distance, castResults, distance,
                    hurtboxLayer, QueryTriggerInteraction.Collide);
            }

            for (int i = 0; i < hitCount; i++) TryApply(window, castResults[i].collider);
        }

        void TryApply(HitWindow window, Collider collider)
        {
            if (collider == null) return;
            if (!registration.TryRegister(collider, window.label)) return;

            var target = ResolveTarget(collider);
            if (target == null || !target.IsAlive) return;

            Vector3 attackerPosition = socket != null ? socket.root.position : transform.position;
            Vector3 toAttacker = attackerPosition - target.transform.position;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude < SweepEpsilon) return;
            toAttacker.Normalize();

            var info = new DamageInfo
            {
                Amount = window.damage,
                PoiseDamage = window.poiseDamage,
                StaminaDamage = window.staminaDamage,
                Attacker = gameObject,
                Direction = -toAttacker,
                Point = collider.ClosestPoint(attackerPosition),
                Category = window.category,
                IsBackstab = Vector3.Dot(target.transform.forward, toAttacker) < -backstabDotThreshold,
                WindowLabel = window.label
            };

            target.TakeDamage(info);
            HitLanded?.Invoke(window, target);
        }

        HealthComponent ResolveTarget(Collider collider)
        {
            var hurtbox = collider.GetComponentInParent<Hurtbox>();
            var health = hurtbox != null ? hurtbox.Target : collider.GetComponentInParent<HealthComponent>();
            if (health == null) return null;
            if (health.transform.root == transform.root) return null;
            return health;
        }

        void OnDrawGizmosSelected()
        {
            if (attack == null) return;
            if (!AttackDef.TryGetActiveWindows(attack, NormalizedTime, activeWindows)) return;

            Transform root = socket != null ? socket : transform;
            Gizmos.color = Color.red;
            for (int i = 0; i < activeWindows.Count; i++)
            {
                var volume = activeWindows[i].volume;
                Vector3 center = root.TransformPoint(volume.offset);
                if (volume.shape == HitboxVolume.VolumeShape.Box)
                {
                    Gizmos.matrix = Matrix4x4.TRS(center, volume.rotateWithSocket ? root.rotation : Quaternion.identity, Vector3.one);
                    Gizmos.DrawWireCube(Vector3.zero, volume.halfExtents * 2f);
                    Gizmos.matrix = Matrix4x4.identity;
                }
                else
                {
                    Gizmos.DrawWireSphere(center, volume.radius);
                }
            }
        }
    }
}
