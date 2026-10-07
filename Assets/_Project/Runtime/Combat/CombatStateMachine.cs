using System;
using System.Collections.Generic;
using Souls.Core;
using UnityEngine;

namespace Souls.Combat
{
    public interface ICombatState
    {
        CombatAction Id { get; }
        void Enter(CombatContext ctx);
        void Tick(CombatContext ctx, float dt);
        void Exit(CombatContext ctx);
        bool Accepts(CombatContext ctx, CombatAction request);
    }

    /// <summary>Shared blackboard the states read and write. Passing it around keeps states as plain classes.</summary>
    public sealed class CombatContext
    {
        public CombatCharacter Character;
        public HitboxSweeper Sweeper;
        public Animator Animator;
        public int AnimatorLayer;
        public Transform Target;
        public Vector3 MoveIntent;
        public bool WantsRun;

        public AttackDefHolder Attacks;
        public CombatStateMachine Machine;
    }

    /// <summary>
    /// Tiny indirection so the state classes do not depend on the data assembly's collections.
    /// </summary>
    public sealed class AttackDefHolder
    {
        public Souls.Data.AttackDef Current;
        public Souls.Data.AttackDef Next;
        public int ComboStep;
        public int MaxComboSteps = 3;
    }

    public sealed class CombatStateMachine
    {
        readonly Dictionary<CombatAction, ICombatState> states = new Dictionary<CombatAction, ICombatState>();
        readonly CombatContext context;

        ICombatState current;
        CombatAction buffered;
        float bufferExpiry;
        bool switchedThisTick;

        public float BufferSeconds { get; set; } = 0.15f;
        public ICombatState Current => current;
        public CombatAction CurrentId => current != null ? current.Id : CombatAction.None;

        public event Action<CombatAction, CombatAction> StateChanged;

        public CombatStateMachine(CombatContext context)
        {
            this.context = context;
            context.Machine = this;
        }

        public void Register(ICombatState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            states[state.Id] = state;
        }

        public bool Request(CombatAction action)
        {
            if (action == CombatAction.None) return false;
            if (current == null) return false;

            if (current.Accepts(context, action))
            {
                Switch(action);
                return true;
            }

            if (action == CombatAction.Attack || action == CombatAction.Heavy ||
                action == CombatAction.Roll || action == CombatAction.Parry)
            {
                buffered = action;
                bufferExpiry = Time.time + BufferSeconds;
            }
            return false;
        }

        /// <summary>Used by states to leave unconditionally (animation finished, death, stagger).</summary>
        public void Force(CombatAction action)
        {
            Switch(action);
        }

        public void Tick(float dt)
        {
            if (current == null) return;
            switchedThisTick = false;

            current.Tick(context, dt);

            if (switchedThisTick) return;

            if (buffered != CombatAction.None)
            {
                if (Time.time > bufferExpiry)
                {
                    buffered = CombatAction.None;
                }
                else if (current != null && current.Accepts(context, buffered))
                {
                    CombatAction action = buffered;
                    buffered = CombatAction.None;
                    Switch(action);
                }
            }
        }

        void Switch(CombatAction action)
        {
            if (!states.TryGetValue(action, out ICombatState next)) return;
            if (next == current) return;

            CombatAction previous = current != null ? current.Id : CombatAction.None;
            current?.Exit(context);
            current = next;
            current.Enter(context);
            switchedThisTick = true;
            StateChanged?.Invoke(previous, action);
        }
    }
}
