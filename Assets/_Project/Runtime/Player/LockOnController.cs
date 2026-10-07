using System.Collections.Generic;
using Souls.Combat;
using Souls.Core;
using UnityEngine;

namespace Souls.Player
{
    /// <summary>
    /// Souls-style targeting: one target at a time, acquired by angle inside a cone, refreshed only while
    /// the current target is valid so strafe inputs never silently swap the lock.
    /// </summary>
    public sealed class LockOnController : MonoBehaviour
    {
        [SerializeField] float maxDistance = 18f;
        [SerializeField] float coneHalfAngle = 38f;
        [SerializeField] float strafeBias = 0.35f;
        [SerializeField] LayerMask targetMask = GameLayers.Mask(GameLayers.Enemy, GameLayers.Hurtbox);

        readonly List<HealthComponent> candidates = new List<HealthComponent>();
        readonly Collider[] results = new Collider[32];

        public HealthComponent Target { get; private set; }

        /// <summary>Used to auto-acquire the attacker that just landed a hit.</summary>
        public void SetTarget(HealthComponent health) => Target = health;
        public bool IsLocked => Target != null && Target.IsAlive;
        public Vector3 AimPoint => IsLocked ? Target.transform.position + Vector3.up * AimHeight : Vector3.zero;
        public float AimHeight = 1.1f;

        public void Toggle(Vector3 viewDirection)
        {
            if (IsLocked) Release();
            else Acquire(viewDirection);
        }

        public void Release() => Target = null;

        public void Acquire(Vector3 viewDirection)
        {
            candidates.Clear();
            int count = Physics.OverlapSphereNonAlloc(transform.position, maxDistance, results, targetMask,
                QueryTriggerInteraction.Collide);

            HealthComponent best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var health = results[i].GetComponentInParent<HealthComponent>();
                if (health == null || !health.IsAlive) continue;
                if (health.transform.root == transform.root) continue;

                Vector3 to = health.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance < 0.01f || distance > maxDistance) continue;

                to.Normalize();
                Vector3 flatView = new Vector3(viewDirection.x, 0f, viewDirection.z);
                if (flatView.sqrMagnitude < 0.0001f) flatView = transform.forward;
                flatView.Normalize();

                float angle = Vector3.Angle(flatView, to);
                if (angle > coneHalfAngle) continue;

                float score = angle + distance * 0.15f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = health;
                }
            }

            Target = best;
        }

        void Update()
        {
            if (Target == null) return;
            if (!Target.IsAlive ||
                Vector3.SqrMagnitude(Target.transform.position - transform.position) > maxDistance * maxDistance)
            {
                Target = null;
            }
        }

        /// <summary>Strafe lock keeps the camera on the far side of the target instead of swapping targets.</summary>
        public Vector3 ConstrainedAim(Vector3 desiredForward)
        {
            if (!IsLocked) return desiredForward;
            Vector3 toTarget = Target.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f) return desiredForward;
            return Vector3.Slerp(desiredForward, toTarget.normalized, strafeBias).normalized;
        }
    }
}
