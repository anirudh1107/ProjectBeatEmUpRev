using Combat;
using Core.States;
using Player.Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Base class for the player's behavior states. The controller forwards input, animation events
    /// and incoming hits to the active state, which decides what they do.
    /// </summary>
    public abstract class PlayerState : IState
    {
        protected PlayerState(PlayerController player)
        {
            Player = player;
        }

        protected PlayerController Player { get; }

        protected PlayerStateMachine Machine => Player.StateMachine;

        public virtual void Enter()
        {
        }

        public virtual void Exit()
        {
        }

        public virtual void Tick(float deltaTime)
        {
        }

        // Input
        public virtual void OnPunch()
        {
        }

        public virtual void OnKick()
        {
        }

        public virtual void OnDefendPressed()
        {
        }

        public virtual void OnDefendReleased()
        {
        }

        /// <summary>The South button was pressed: crouch or dodge, depending on the combat config.</summary>
        public virtual void OnCrouchOrDodgePressed()
        {
        }

        public virtual void OnCrouchOrDodgeReleased()
        {
        }

        public virtual void OnSpecial()
        {
        }

        // Animation events (stateHash = animator state that fired the event)
        public virtual void OnHitboxOn(int stateHash)
        {
        }

        public virtual void OnHitboxOff(int stateHash)
        {
        }

        public virtual void OnComboWindow(int stateHash)
        {
        }

        public virtual void OnActionEnd(int stateHash)
        {
        }

        /// <summary>Resolves an incoming hit. By default the player takes the full hit and is stunned.</summary>
        public virtual HitResult HandleHit(in HitInfo hit)
        {
            return TakeFullHit(hit);
        }

        protected HitResult TakeFullHit(in HitInfo hit)
        {
            return TakeFullHit(hit, 1f);
        }

        /// <summary>Takes the hit in full, with its damage scaled by <paramref name="damageMultiplier"/>.</summary>
        protected HitResult TakeFullHit(in HitInfo hit, float damageMultiplier)
        {
            // A fatal hit switches to the defeated state (through Health.Died) with this hit's knockback.
            Player.Defeated.Setup(hit);
            Player.Health.TakeDamage(hit.Damage * damageMultiplier);
            Player.Combo.Reset();
            Player.NotifyHitTaken(hit);
            if (Player.Health.IsDead)
            {
                return HitResult.Hit;
            }

            Player.HitStun.Setup(hit);
            Machine.ChangeState(Player.HitStun);
            return HitResult.Hit;
        }

        protected void StartAttack(AttackType type)
        {
            AttackData attack = Player.Combo.Next(type, Time.time);
            if (attack == null)
            {
                Debug.LogWarning($"No {type} attack assigned in the player combat config.", Player);
                return;
            }

            Player.Attack.Setup(attack);
            Machine.ChangeState(Player.Attack);
        }

        /// <summary>Crouches or dodges, whichever the South button does (see PlayerCombatConfig.CrouchReplacesDodge).</summary>
        protected bool TryStartCrouchOrDodge()
        {
            if (Player.Config.CrouchReplacesDodge)
            {
                Machine.ChangeState(Player.Crouch);
                return true;
            }

            return TryStartDodge();
        }

        protected bool TryStartDodge()
        {
            if (!Player.Dodge.IsReady)
            {
                return false;
            }

            Machine.ChangeState(Player.Dodge);
            return true;
        }

        /// <summary>
        /// Spends special meter and starts a special: the punch when left or right is held (turning to face it),
        /// otherwise the area special. Returns false, and tells the HUD, when the meter is too low.
        /// </summary>
        protected bool TryStartSpecial()
        {
            PlayerCombatConfig config = Player.Config;
            float direction = Player.MoveDirection.x;
            AttackData special = direction != 0f ? config.SpecialPunch : config.SpecialArea;
            if (special == null)
            {
                Debug.LogWarning("No special attack assigned in the player combat config.", Player);
                return false;
            }

            if (Player.SpecialMeter == null || !Player.SpecialMeter.TrySpend(config.SpecialCost))
            {
                Player.NotifySpecialDenied();
                return false;
            }

            ParticleSystem effect;
            if (direction != 0f)
            {
                Player.SetFacing(direction > 0f ? 1 : -1);
                effect = config.SpecialPunchEffectPrefab;
            }
            else
            {
                effect = config.SpecialAreaEffectPrefab;
            }

            Player.Special.Setup(special, effect);
            Machine.ChangeState(Player.Special);
            return true;
        }

        protected void StartDefend()
        {
            Machine.ChangeState(Player.Defend);
        }
    }
}
