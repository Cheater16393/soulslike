using System;
using Souls.Combat;
using Souls.Core;
using Souls.Data;
using Souls.Items;
using UnityEngine;

namespace Souls.Player
{
    /// <summary>Wires input to the combat state machine: combo queue, lock-on, roll cancels, parry resolution.</summary>
    [RequireComponent(typeof(CombatCharacter))]
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour, IStaggerable
    {
        [SerializeField] Inventory inventory;
        [SerializeField] SoulsCameraController cameraRig;
        [SerializeField] LockOnController lockOn;
        [SerializeField] float interactRadius = 2.4f;
        [SerializeField] float parryStaggerSeconds = 1.35f;

        [Header("Roll")]
        [SerializeField] float rollStaminaCost = 25f;
        [SerializeField] float rollDuration = 1.17f;
        [SerializeField] float rollDistance = 3.2f;
        [SerializeField] float rollIFrameFrom = 0.12f;
        [SerializeField] float rollIFrameTo = 0.55f;
        [SerializeField] float rollCancelAfter = 0.62f;

        readonly CombatContext context = new CombatContext();
        readonly InputProvider input = new InputProvider();
        readonly Collider[] overlap = new Collider[8];

        CombatStateMachine machine;
        CombatCharacter character;
        Transform viewTransform;

        public event Action Died;

        public CombatAction CurrentState => machine != null ? machine.CurrentId : CombatAction.None;
        public bool IsLockedOn => lockOn != null && lockOn.IsLocked;
        public CombatStateMachine Machine => machine;

        void Awake()
        {
            character = GetComponent<CombatCharacter>();
            viewTransform = cameraRig != null ? cameraRig.transform : Camera.main.transform;

            context.Character = character;
            context.Sweeper = GetComponent<HitboxSweeper>();
            context.Animator = GetComponentInChildren<Animator>();
            context.Attacks = new AttackDefHolder();

            machine = new CombatStateMachine(context);
            machine.Register(new MoveState());
            machine.Register(new AttackState(CombatAction.Attack));
            machine.Register(new AttackState(CombatAction.Heavy));
            machine.Register(new RollState(rollStaminaCost, rollDuration, rollDistance,
                                           rollIFrameFrom, rollIFrameTo, rollCancelAfter));
            machine.Register(new GuardState());
            machine.Register(new StaggerState());
            machine.Register(new DeadState());
            machine.Force(CombatAction.Move);

            character.Health.Damaged += OnDamaged;
            character.Health.Parried += OnParried;
            character.Health.Died += OnDied;
            character.Health.GuardBroken += OnGuardBroken;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            input.Poll();

            context.MoveIntent = CameraRelative(input.Move);
            context.WantsRun = input.RunHeld && context.MoveIntent.sqrMagnitude > 0.02f;
            context.Target = lockOn != null && lockOn.IsLocked ? lockOn.Target.transform : null;

            if (cameraRig != null)
            {
                cameraRig.LockTarget = context.Target;
                cameraRig.LockTargetPosition = context.Target != null ? context.Target.position : character.transform.position;
                cameraRig.Orbit(input.Look);
            }

            HandleRequests();
            machine.Tick(dt);

            character.ApplyGravity(dt);
            character.Move(dt);
        }

        void HandleRequests()
        {
            if (input.LockPressed && lockOn != null)
            {
                if (lockOn.IsLocked) lockOn.Release();
                else lockOn.Acquire(viewTransform.forward);
            }

            if (machine.CurrentId == CombatAction.Guard && !input.GuardHeld)
            {
                machine.Force(CombatAction.Move);
            }

            if (input.AttackPressed) RequestAttack(CombatAction.Attack);
            else if (input.HeavyPressed) RequestAttack(CombatAction.Heavy);
            else if (input.GuardHeld) machine.Request(CombatAction.Guard);

            if (input.RollPressed) machine.Request(CombatAction.Roll);
            if (input.ParryPressed && machine.CurrentId != CombatAction.Guard) machine.Request(CombatAction.Guard);
            if (input.RestPressed) TryRest();
            if (input.InteractPressed) TryInteract();

            if (input.SelectedSlot >= 0 && inventory != null) inventory.Select(input.SelectedSlot);
            if (input.UseItemPressed && inventory != null) inventory.UseSelected();
        }

        void RequestAttack(CombatAction action)
        {
            AttackDef[] combo = inventory != null ? inventory.WeaponCombo : null;
            if (combo == null || combo.Length == 0) return;

            bool midAttack = machine.CurrentId == CombatAction.Attack || machine.CurrentId == CombatAction.Heavy;
            if (midAttack)
            {
                int nextIndex = Mathf.Min(context.Attacks.ComboStep + 1, combo.Length - 1);
                context.Attacks.Next = combo[nextIndex];
                machine.Request(action);
                return;
            }

            context.Attacks.Current = combo[0];
            context.Attacks.Next = null;
            context.Attacks.ComboStep = 0;
            machine.Request(action);
        }

        void TryInteract()
        {
            int count = Physics.OverlapSphereNonAlloc(character.transform.position, interactRadius, overlap,
                GameLayers.Mask(GameLayers.Interactable));
            for (int i = 0; i < count; i++)
            {
                var interactable = overlap[i].GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    interactable.Interact(character);
                    return;
                }
            }
        }

        void TryRest()
        {
            int count = Physics.OverlapSphereNonAlloc(character.transform.position, interactRadius, overlap,
                GameLayers.Mask(GameLayers.Interactable));
            for (int i = 0; i < count; i++)
            {
                if (overlap[i].GetComponentInParent<Progression.Bonfire>() != null)
                {
                    Progression.WorldStateManager.Instance?.RestAtNearestBonfire(character);
                    return;
                }
            }
        }

        Vector3 CameraRelative(Vector2 move)
        {
            if (move.sqrMagnitude < 0.0001f) return Vector3.zero;
            Transform cam = viewTransform;
            Vector3 forward = cam.forward;
            Vector3 right = cam.right;
            forward.y = 0f;
            right.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            right.Normalize();
            Vector3 world = forward * move.y + right * move.x;
            if (lockOn != null && lockOn.IsLocked) world = lockOn.ConstrainedAim(world);
            return Vector3.ClampMagnitude(world, 1f);
        }

        void OnDamaged(DamageInfo info)
        {
            if (lockOn != null && !lockOn.IsLocked && info.Attacker != null)
            {
                lockOn.SetTarget(info.Attacker.GetComponentInParent<HealthComponent>());
            }
        }

        void OnParried(DamageInfo info)
        {
            if (info.Attacker == null) return;
            info.Attacker.GetComponent<HitboxSweeper>()?.End();
            info.Attacker.GetComponentInParent<IStaggerable>()?.ApplyStagger(parryStaggerSeconds);
        }

        void OnGuardBroken() => machine.Force(CombatAction.Stagger);

        void OnDied(GameObject _)
        {
            machine.Force(CombatAction.Dead);
            Died?.Invoke();
        }

        public void ApplyStagger(float duration) => machine.Force(CombatAction.Stagger);

        public void Respawn(Vector3 position)
        {
            character.Health.Revive();
            character.Stamina.Refill();
            character.Teleport(position);
            character.SetInvulnerable(false);
            if (lockOn != null) lockOn.Release();
            machine.Force(CombatAction.Move);
        }
    }
}
