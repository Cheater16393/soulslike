using Souls.Combat;
using Souls.Core;
using Souls.Data;
using Souls.Player;
using Souls.Progression;
using UnityEngine;

namespace Souls.AI
{
    /// <summary>
    /// Graybox adversary: it runs on the same state machine and the same AttackDef data as the player, so
    /// every tuning decision made for the player is exercised against real hit windows.
    /// </summary>
    [RequireComponent(typeof(CombatCharacter))]
    public sealed class DummyEnemyController : MonoBehaviour, IStaggerable, IRespawnable
    {
        [SerializeField] string respawnId;
        [SerializeField] AttackDef attack;
        [SerializeField] float aggroRange = 9f;
        [SerializeField] float attackRange = 2.2f;
        [SerializeField] float attackCooldown = 1.7f;

        CombatCharacter character;
        CombatStateMachine machine;
        CombatContext context;
        PlayerCombat player;
        Vector3 homePosition;
        float cooldown;

        public CombatAction CurrentState => machine.CurrentId;
        public string RespawnId => string.IsNullOrEmpty(respawnId) ? gameObject.name : respawnId;
        public bool IsAlive => character.Health.IsAlive;

        /// <summary>Drives the HUD adversary bar: true once the player is inside the aggro volume.</summary>
        public bool IsEngaged => player != null &&
                                 Vector3.SqrMagnitude(player.transform.position - transform.position) <=
                                 aggroRange * aggroRange;

        void Awake()
        {
            character = GetComponent<CombatCharacter>();
            homePosition = transform.position;

            context = new CombatContext
            {
                Character = character,
                Sweeper = GetComponent<HitboxSweeper>(),
                Animator = GetComponentInChildren<Animator>(),
                Attacks = new AttackDefHolder()
            };

            machine = new CombatStateMachine(context);
            machine.Register(new ChaseState(this));
            machine.Register(new AttackState(CombatAction.Attack));
            machine.Register(new StaggerState());
            machine.Register(new DeadState());
            machine.Force(CombatAction.Move);

            character.Health.Died += OnDied;
            character.Health.Parried += OnParried;
            WorldStateManager.Instance?.Register(this);
        }

        void Start() => player = FindFirstObjectByType<PlayerCombat>();

        void Update()
        {
            float dt = Time.deltaTime;
            cooldown -= dt;
            machine.Tick(dt);
            character.ApplyGravity(dt);
            character.Move(dt);
        }

        /// <summary>Called by ChaseState once the enemy commits to a swing.</summary>
        void BeginAttack()
        {
            cooldown = attackCooldown;
            context.Attacks.Current = attack;
            context.Attacks.Next = null;
            context.Attacks.ComboStep = 0;
            machine.Force(CombatAction.Attack);
        }

        void OnDied(GameObject attacker)
        {
            machine.Force(CombatAction.Dead);
            WorldStateManager.Instance?.AddEssence(120);
        }

        void OnParried(DamageInfo info)
        {
            info.Attacker?.GetComponent<HitboxSweeper>()?.End();
            info.Attacker?.GetComponentInParent<IStaggerable>()?.ApplyStagger(1.35f);
        }

        public void ApplyStagger(float duration) => machine.Force(CombatAction.Stagger);

        public void Respawn()
        {
            character.Health.Revive();
            character.Stamina?.Refill();
            character.Teleport(homePosition);
            character.SetInvulnerable(false);
            machine.Force(CombatAction.Move);
        }

        /// <summary>Chase is registered as the Move slot: the enemy has no free-locomotion state before combat.</summary>
        sealed class ChaseState : ICombatState
        {
            readonly DummyEnemyController owner;

            public ChaseState(DummyEnemyController owner)
            {
                this.owner = owner;
            }

            public CombatAction Id => CombatAction.Move;

            public void Enter(CombatContext ctx) { }
            public void Exit(CombatContext ctx) { }
            public bool Accepts(CombatContext ctx, CombatAction request) => request == CombatAction.Stagger;

            public void Tick(CombatContext ctx, float dt)
            {
                Transform target = owner.player != null ? owner.player.transform : null;
                if (target == null)
                {
                    ctx.Character.DriveMovement(Vector3.zero, false);
                    return;
                }

                Vector3 toPlayer = target.position - ctx.Character.transform.position;
                toPlayer.y = 0f;
                float distance = toPlayer.magnitude;

                if (distance > owner.aggroRange)
                {
                    ctx.Character.DriveMovement(Vector3.zero, false);
                    return;
                }

                ctx.Character.FaceToward(target.position, dt);

                if (distance > owner.attackRange)
                {
                    ctx.Character.DriveMovement(toPlayer.normalized, distance > 4.5f);
                    return;
                }

                ctx.Character.DriveMovement(Vector3.zero, false);
                if (owner.cooldown <= 0f && owner.attack != null) owner.BeginAttack();
            }
        }
    }
}
