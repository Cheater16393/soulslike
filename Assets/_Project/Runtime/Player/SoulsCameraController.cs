using Souls.Core;
using UnityEngine;

namespace Souls.Player
{
    /// <summary>
    /// Third-person orbit camera with a spring arm. Written by hand rather than assembled from Cinemachine
    /// because the souls camera has to bias its pivot toward the lock-on target and shorten the arm instead
    /// of clipping through geometry.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoulsCameraController : MonoBehaviour
    {
        [SerializeField] Transform follow;
        [SerializeField] float pivotHeight = 1.55f;
        [SerializeField] float distance = 5.2f;
        /// <summary>Looks slightly above the pivot so the character sits in the lower third of the frame.</summary>
        [SerializeField] float framingBias = 0.34f;
        [SerializeField] float minDistance = 0.7f;
        [SerializeField] float armRadius = 0.22f;
        [SerializeField] float armPadding = 0.28f;
        [SerializeField] float pitchMin = -32f;
        [SerializeField] float pitchMax = 68f;
        [SerializeField] float sensitivity = 0.12f;
        [SerializeField] float positionDamping = 14f;
        [SerializeField] float distanceDamping = 18f;
        [SerializeField] float lockOnPivotBias = 0.42f;
        [SerializeField] float lockOnYawAssist = 6f;
        [SerializeField] LayerMask collisionMask = GameLayers.Mask(
            GameLayers.Default, GameLayers.Ground, GameLayers.CameraBlock);

        readonly RaycastHit[] castResults = new RaycastHit[8];

        float yaw;
        float pitch = 12f;
        float currentDistance;
        Vector3 smoothedPivot;
        bool initialized;

        public float Yaw => yaw;
        public Vector3 Pivot => smoothedPivot;
        public Transform LockTarget { get; set; }
        public Vector3 LockTargetPosition { get; set; }

        void Awake()
        {
            if (follow == null) follow = transform.parent != null ? transform.parent : transform;
            currentDistance = distance;
        }

        public void Orbit(Vector2 lookDelta)
        {
            yaw += lookDelta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - lookDelta.y * sensitivity, pitchMin, pitchMax);
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 targetPivot = follow.position + Vector3.up * pivotHeight;

            if (LockTarget != null)
            {
                Vector3 towardLock = LockTargetPosition + Vector3.up * pivotHeight;
                targetPivot = Vector3.Lerp(targetPivot, towardLock, lockOnPivotBias);

                Vector3 behind = follow.position - LockTargetPosition;
                behind.y = 0f;
                if (behind.sqrMagnitude > 0.01f)
                {
                    float wanted = Quaternion.LookRotation(behind.normalized).eulerAngles.y;
                    yaw = Mathf.LerpAngle(yaw, wanted, lockOnYawAssist * dt);
                }
            }

            if (!initialized)
            {
                smoothedPivot = targetPivot;
                initialized = true;
            }
            smoothedPivot = Vector3.Lerp(smoothedPivot, targetPivot, positionDamping * dt);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * Vector3.back * distance;
            Vector3 desired = smoothedPivot + offset;

            float armLength = ResolveArm(offset);
            currentDistance = Mathf.Lerp(currentDistance, armLength, distanceDamping * dt);
            transform.position = smoothedPivot + offset.normalized * currentDistance;
            Vector3 aimPoint = smoothedPivot + Vector3.up * framingBias;
            transform.rotation = Quaternion.LookRotation(aimPoint - transform.position, Vector3.up);
        }

        float ResolveArm(Vector3 offset)
        {
            float wanted = offset.magnitude;
            Vector3 direction = offset.normalized;
            int count = Physics.SphereCastNonAlloc(smoothedPivot, armRadius, direction, castResults, wanted,
                collisionMask, QueryTriggerInteraction.Ignore);

            float closest = wanted;
            for (int i = 0; i < count; i++)
            {
                float hitDistance = castResults[i].distance;
                if (hitDistance <= 0f) continue;
                if (castResults[i].transform.root == transform.root) continue;
                closest = Mathf.Min(closest, hitDistance);
            }

            return Mathf.Clamp(closest - armPadding, minDistance, wanted);
        }

        void OnDrawGizmosSelected()
        {
            if (follow == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(follow.position + Vector3.up * pivotHeight, 0.12f);
        }
    }
}
