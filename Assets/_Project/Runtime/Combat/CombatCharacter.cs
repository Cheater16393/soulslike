using Souls.Core;
using UnityEngine;

namespace Souls.Combat
{
    /// <summary>
    /// Everything a state machine needs to reason about a combatant without owning a MonoBehaviour lifecycle.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class CombatCharacter : MonoBehaviour
    {
        [SerializeField] float moveSpeed = LocomotionTuning.WalkSpeed;
        [SerializeField] float runSpeed = LocomotionTuning.RunSpeed;
        [SerializeField] float acceleration = LocomotionTuning.Acceleration;
        [SerializeField] float deceleration = LocomotionTuning.Deceleration;
        [SerializeField] float gravity = -24f;
        [SerializeField] float jumpHeight = 0f;

        protected CharacterController Controller;
        protected Animator Animator;
        protected HitboxSweeper Sweeper;

        HealthComponent health;
        StaminaComponent stamina;

        /// <summary>
        /// Resolved lazily: RequireComponent appends CombatCharacter after the components it depends on, so
        /// its Awake can run after theirs and a cached reference taken in Awake would be null.
        /// </summary>
        public HealthComponent Health => health != null ? health : (health = GetComponent<HealthComponent>());
        public StaminaComponent Stamina => stamina != null ? stamina : (stamina = GetComponent<StaminaComponent>());

        public Transform Socket { get; set; }
        /// <summary>Actual smoothed velocity; the Animator's blend parameter reads this, not the intent.</summary>
        public Vector3 PlanarVelocity { get; private set; }
        Vector3 desiredVelocity;
        public bool IsInvulnerable { get; protected set; }
        public float MoveSpeed => moveSpeed;
        public float RunSpeed => runSpeed;

        float verticalVelocity;

        protected virtual void Awake()
        {
            Controller = GetComponent<CharacterController>();
            Animator = GetComponentInChildren<Animator>();
            Sweeper = GetComponent<HitboxSweeper>();
            if (Socket == null) Socket = transform;
        }

        public void SetInvulnerable(bool value) => IsInvulnerable = value;

        public bool IsGrounded => Controller.isGrounded;

        /// <summary>Horizontal intent in world space; the character ramps toward it over frames.</summary>
        public void DriveMovement(Vector3 intent, bool running)
        {
            desiredVelocity = LocomotionRamp.DesiredVelocity(intent, moveSpeed, runSpeed, running);
        }

        /// <summary>Code-driven dashes (rolls) bypass the ramp; animation-driven movement uses ApplyRootMotion.</summary>
        public void DriveVelocity(Vector3 worldVelocity)
        {
            desiredVelocity = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
            PlanarVelocity = desiredVelocity;
        }

        public void FaceToward(Vector3 worldPoint, float dt)
        {
            Vector3 direction = worldPoint - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;

            float turnSpeed = PlanarVelocity.sqrMagnitude > 0.01f
                ? LocomotionTuning.TurningWhileMoving
                : LocomotionTuning.TurningWhileStanding;

            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * dt);
        }

        public void ApplyGravity(float dt)
        {
            if (Controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * dt;
            }
        }

        public void Move(float dt)
        {
            PlanarVelocity = LocomotionRamp.Approach(PlanarVelocity, desiredVelocity, acceleration, deceleration, dt);
            Vector3 motion = PlanarVelocity + Vector3.up * verticalVelocity;
            Controller.Move(motion * dt);
        }

        /// <summary>Phase 1 hook: real root motion arrives here from OnAnimatorMove once animated attacks exist.</summary>
        public void ApplyRootMotion(Vector3 delta) => Controller.Move(delta);

        public void Teleport(Vector3 position)
        {
            Controller.enabled = false;
            transform.position = position;
            Controller.enabled = true;
            verticalVelocity = 0f;
        }

        /// <summary>Locomotion blending is driven by commanded speed, so idle/walk/run follow the same numbers the controller uses.</summary>
        void LateUpdate() => AnimatorPlayback.SetSpeed(Animator, PlanarVelocity.magnitude);
    }
}
