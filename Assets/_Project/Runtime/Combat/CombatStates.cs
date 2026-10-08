using Souls.Core;
using Souls.Data;
using UnityEngine;

namespace Souls.Combat
{
    /// <summary>Locomotion. ctx.MoveIntent is expected to already be camera-relative world space.</summary>
    public sealed class MoveState : ICombatState
    {
        public CombatAction Id => CombatAction.Move;

        public void Enter(CombatContext ctx) =>
            AnimatorPlayback.Play(ctx.Animator, ctx.AnimatorLayer, AnimatorPlayback.Locomotion, 0.15f);
        public void Exit(CombatContext ctx) { }
        public bool Accepts(CombatContext ctx, CombatAction request) => true;

        public void Tick(CombatContext ctx, float dt)
        {
            CombatCharacter c = ctx.Character;
            Vector3 intent = ctx.MoveIntent;

            if (intent.sqrMagnitude > 0.0001f)
            {
                c.DriveMovement(intent, ctx.WantsRun);
                Vector3 focus = ctx.Target != null ? ctx.Target.position : c.transform.position + intent;
                c.FaceToward(focus, dt);
            }
            else
            {
                c.DriveMovement(Vector3.zero, false);
            }
        }
    }

    /// <summary>
    /// Drives one attack (or one combo step) and feeds normalized time to the sweeper. Works with an
    /// Animator state when one exists and with a plain timer in the graybox phase otherwise.
    /// </summary>
    public sealed class AttackState : ICombatState
    {
        const float FadeTime = 0.08f;

        readonly CombatAction id;
        AttackDef def;
        float t;
        float elapsed;

        public AttackState(CombatAction id)
        {
            this.id = id;
        }

        public CombatAction Id => id;
        public float NormalizedTime => t;

        public void Enter(CombatContext ctx)
        {
            t = 0f;
            elapsed = 0f;
            def = ctx.Attacks.Current;

            if (def == null)
            {
                ctx.Machine.Force(CombatAction.Move);
                return;
            }

            if (ctx.Character.Stamina != null && !ctx.Character.Stamina.TrySpend(def.StaminaCost))
            {
                ctx.Attacks.Current = null;
                ctx.Machine.Force(CombatAction.Stagger);
                return;
            }

            ctx.Sweeper.Begin(def);
            if (ctx.Target != null) ctx.Character.FaceToward(ctx.Target.position, 1f);
            PlayAnimation(ctx);
        }

        public void Tick(CombatContext ctx, float dt)
        {
            if (def == null)
            {
                ctx.Machine.Force(CombatAction.Move);
                return;
            }

            t = ReadNormalized(ctx, dt);
            ctx.Sweeper.NormalizedTime = t;

            if (t < 1f) return;

            AttackDef next = ctx.Attacks.Next;
            bool canContinue = next != null && ctx.Attacks.ComboStep < ctx.Attacks.MaxComboSteps - 1;

            if (!canContinue)
            {
                ctx.Sweeper.End();
                ctx.Attacks.Current = null;
                ctx.Attacks.ComboStep = 0;
                ctx.Machine.Force(CombatAction.Move);
                return;
            }

            ctx.Attacks.Current = next;
            ctx.Attacks.Next = null;
            ctx.Attacks.ComboStep++;
            def = next;
            t = 0f;
            elapsed = 0f;
            ctx.Sweeper.Begin(def);
            if (ctx.Target != null) ctx.Character.FaceToward(ctx.Target.position, 1f);
            PlayAnimation(ctx);
        }

        public void Exit(CombatContext ctx) => ctx.Sweeper.End();

        public bool Accepts(CombatContext ctx, CombatAction request)
        {
            if (def == null) return true;
            if (!def.AllowsCancelAt(t, request)) return false;

            switch (request)
            {
                case CombatAction.Roll:
                case CombatAction.Guard:
                    return true;
                case CombatAction.Attack:
                case CombatAction.Heavy:
                    return ctx.Attacks.ComboStep < ctx.Attacks.MaxComboSteps - 1;
                default:
                    return false;
            }
        }

        void PlayAnimation(CombatContext ctx)
        {
            if (ctx.Animator == null || string.IsNullOrEmpty(def.AnimatorStateName)) return;
            ctx.Animator.CrossFadeInFixedTime(def.AnimatorStateName, FadeTime, ctx.AnimatorLayer);
        }

        float ReadNormalized(CombatContext ctx, float dt)
        {
            if (ctx.Animator != null && ctx.Animator.isActiveAndEnabled && !string.IsNullOrEmpty(def.AnimatorStateName))
            {
                AnimatorStateInfo info = ctx.Animator.GetCurrentAnimatorStateInfo(ctx.AnimatorLayer);
                if (info.length > 0.0001f && info.IsName(def.AnimatorStateName))
                {
                    return info.normalizedTime;
                }
            }
            elapsed += dt;
            return elapsed / def.TotalDurationSeconds;
        }
    }

    /// <summary>
    /// Invulnerability is a time window inside this state, evaluated on the fixed step. The roll is
    /// parameterised by metres travelled rather than speed, because swapping to a longer or shorter clip
    /// must not silently change how far the player escapes.
    /// </summary>
    public sealed class RollState : ICombatState
    {
        readonly float staminaCost;
        readonly float duration;
        readonly float distance;
        readonly float iframesFrom;
        readonly float iframesTo;
        readonly float cancelAfter;

        float t;
        Vector3 direction;

        public RollState(float staminaCost = 25f, float duration = 1.17f, float distance = 3.2f,
                         float iframesFrom = 0.12f, float iframesTo = 0.55f, float cancelAfter = 0.62f)
        {
            this.staminaCost = staminaCost;
            this.duration = Mathf.Max(0.1f, duration);
            this.distance = distance;
            this.iframesFrom = iframesFrom;
            this.iframesTo = iframesTo;
            this.cancelAfter = cancelAfter;
        }

        /// <summary>
        /// Fraction of the roll distance covered at normalised time t for a (1 - t^2) ease-out. Advancing by
        /// this analytic curve instead of integrating a speed keeps the escape distance identical at any fixed
        /// timestep, so a dodge cannot become longer on a weaker machine.
        /// </summary>
        public static float Progress(float normalizedTime)
        {
            float x = Mathf.Clamp01(normalizedTime);
            return 1.5f * x - 0.5f * x * x * x;
        }

        public CombatAction Id => CombatAction.Roll;

        public void Enter(CombatContext ctx)
        {
            t = 0f;
            if (!ctx.Character.Stamina.TrySpend(staminaCost))
            {
                ctx.Machine.Force(CombatAction.Move);
                return;
            }

            Vector3 intent = ctx.MoveIntent;
            direction = intent.sqrMagnitude > 0.02f ? intent.normalized : ctx.Character.transform.forward;
            direction.y = 0f;
            direction.Normalize();
            ctx.Character.FaceToward(ctx.Character.transform.position + direction, 1f);
            AnimatorPlayback.Play(ctx.Animator, ctx.AnimatorLayer, AnimatorPlayback.Roll, 0.06f);
        }

        public void Tick(CombatContext ctx, float dt)
        {
            float previous = t;
            t += dt / duration;
            ctx.Character.SetInvulnerable(t >= iframesFrom && t < iframesTo);

            float delta = distance * (Progress(t) - Progress(previous));
            ctx.Character.DriveVelocity(direction * (dt > 0f ? delta / dt : 0f));

            if (t < 1f) return;
            ctx.Machine.Force(CombatAction.Move);
        }

        public void Exit(CombatContext ctx)
        {
            ctx.Character.SetInvulnerable(false);
            ctx.Character.DriveVelocity(Vector3.zero);
        }

        public bool Accepts(CombatContext ctx, CombatAction request) =>
            t >= cancelAfter && (request == CombatAction.Attack || request == CombatAction.Heavy);
    }

    /// <summary>
    /// Hold-to-block. The opening fraction of the state doubles as the parry window; PlayerCombat resolves
    /// a successful parry against the attacker.
    /// </summary>
    public sealed class GuardState : ICombatState
    {
        public const float ParryWindowNormalized = 0.18f;

        float heldFor;

        public CombatAction Id => CombatAction.Guard;
        public bool ParryWindowOpen => heldFor <= ParryWindowNormalized;

        public void Enter(CombatContext ctx)
        {
            heldFor = 0f;
            ctx.Character.Health.SetBlocking(true);
            ctx.Character.Health.SetParrying(true);
            ctx.Character.Stamina.SetGuardDraining(true);
            AnimatorPlayback.Play(ctx.Animator, ctx.AnimatorLayer, AnimatorPlayback.Guard, 0.1f);
        }

        public void Tick(CombatContext ctx, float dt)
        {
            heldFor += dt;
            ctx.Character.Health.SetParrying(heldFor <= ParryWindowNormalized);

            if (ctx.MoveIntent.sqrMagnitude > 0.0001f)
            {
                ctx.Character.DriveMovement(ctx.MoveIntent * 0.35f, false);
            }
            else
            {
                ctx.Character.DriveMovement(Vector3.zero, false);
            }

            if (ctx.Target != null) ctx.Character.FaceToward(ctx.Target.position, dt);
        }

        public void Exit(CombatContext ctx)
        {
            ctx.Character.Health.SetBlocking(false);
            ctx.Character.Health.SetParrying(false);
            ctx.Character.Stamina.SetGuardDraining(false);
        }

        public bool Accepts(CombatContext ctx, CombatAction request)
        {
            switch (request)
            {
                case CombatAction.Roll:
                case CombatAction.Attack:
                case CombatAction.Heavy:
                    return true;
                default:
                    return false;
            }
        }
    }

    public sealed class StaggerState : ICombatState
    {
        const float Duration = 0.85f;
        float t;

        public CombatAction Id => CombatAction.Stagger;

        public void Enter(CombatContext ctx)
        {
            t = 0f;
            ctx.Character.DriveVelocity(Vector3.zero);
            AnimatorPlayback.Play(ctx.Animator, ctx.AnimatorLayer, AnimatorPlayback.Impact, 0.08f);
        }

        public void Tick(CombatContext ctx, float dt)
        {
            t += dt / Duration;
            ctx.Character.DriveMovement(Vector3.zero, false);
            if (t >= 1f) ctx.Machine.Force(CombatAction.Move);
        }

        public void Exit(CombatContext ctx) { }

        public bool Accepts(CombatContext ctx, CombatAction request) => false;
    }

    public sealed class DeadState : ICombatState
    {
        public CombatAction Id => CombatAction.Dead;

        public void Enter(CombatContext ctx)
        {
            ctx.Character.DriveVelocity(Vector3.zero);
            ctx.Character.SetInvulnerable(false);
            AnimatorPlayback.Play(ctx.Animator, ctx.AnimatorLayer, AnimatorPlayback.Death, 0.12f);
        }

        public void Tick(CombatContext ctx, float dt) => ctx.Character.DriveMovement(Vector3.zero, false);
        public void Exit(CombatContext ctx) { }
        public bool Accepts(CombatContext ctx, CombatAction request) => false;
    }
}
