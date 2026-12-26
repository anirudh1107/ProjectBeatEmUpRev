using Combat;
using Enemies.Feedback;
using Enemies.States;
using UnityEngine;

namespace Enemies.Melee
{
    /// <summary>
    /// Plays the hits of one combo in order. Animation events switch the hitbox on and off; at each hit's
    /// ComboWindow the next hit follows after a short pause, flashing the warning again. Getting hit interrupts it.
    /// </summary>
    public class MeleeComboState : EnemyState<MeleeEnemy>
    {
        private const float AttackFadeDuration = 0.08f;
        private const float LungeDuration = 0.12f;
        private const float SafetyTimeout = 4f;

        private AttackData[] combo;
        private int index;
        private AttackData attack;
        private bool waitingForNext;
        private float waitTimer;
        private float lungeRemaining;
        private float elapsed;

        public MeleeComboState(MeleeEnemy owner) : base(owner)
        {
        }

        public override bool IsAttacking => true;

        /// <summary>Sets the combo to perform the next time this state is entered.</summary>
        public void Setup(AttackData[] nextCombo)
        {
            combo = nextCombo;
        }

        /// <summary>The combo currently being performed.</summary>
        public AttackData[] CurrentCombo => combo;

        public override void Enter()
        {
            index = 0;
            waitingForNext = false;
            if (combo == null || combo.Length == 0 || combo[0] == null)
            {
                Debug.LogWarning("Melee enemy has no combo assigned.", Owner);
                Machine.ChangeState(Owner.Chase);
                return;
            }

            StartHit();
        }

        public override void Exit()
        {
            Owner.CancelActions();
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            ApplyLunge(deltaTime);

            if (waitingForNext)
            {
                waitTimer -= deltaTime;
                if (waitTimer <= 0f)
                {
                    waitingForNext = false;
                    index++;
                    StartHit();
                }

                return;
            }

            // Safety net in case an event is missing from the clip.
            if (elapsed > SafetyTimeout || Owner.HasAnimationFinished(attack.AnimatorStateHash))
            {
                AdvanceOrFinish();
            }
        }

        public override void OnHitboxOn(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                Owner.Hitbox.Activate(attack);
            }
        }

        public override void OnHitboxOff(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                Owner.Hitbox.Deactivate();
            }
        }

        public override void OnComboWindow(int stateHash)
        {
            if (IsCurrentAttack(stateHash) && !IsLastHit)
            {
                BeginWaitForNext();
            }
        }

        public override void OnActionEnd(int stateHash)
        {
            if (IsCurrentAttack(stateHash) && IsLastHit)
            {
                Finish();
            }
        }

        private bool IsLastHit => index >= combo.Length - 1 || combo[index + 1] == null;

        private bool IsCurrentAttack(int stateHash) => attack != null && stateHash == attack.AnimatorStateHash && !waitingForNext;

        private void StartHit()
        {
            attack = combo[index];
            elapsed = 0f;
            lungeRemaining = attack.LungeDistance;

            Owner.StopMoving();
            Owner.SetAttackSpeed(Owner.MeleeConfig.AttackSpeed);
            Owner.PlayAnimation(attack.AnimatorStateHash, AttackFadeDuration);
        }

        private void BeginWaitForNext()
        {
            Owner.Hitbox.Deactivate();
            waitingForNext = true;
            waitTimer = Owner.MeleeConfig.HitPause;

            if (Owner.Alert != null)
            {
                // Warn about the hit that follows, so a kick after a punch still shows as a kick.
                Owner.Alert.Show(AttackAlert.KindFor(combo[index + 1]), Owner.MeleeConfig.FollowUpAlertDuration);
            }
        }

        private void AdvanceOrFinish()
        {
            if (IsLastHit)
            {
                Finish();
            }
            else
            {
                BeginWaitForNext();
            }
        }

        private void Finish()
        {
            Owner.NextAttackTime = Time.time + Owner.MeleeConfig.AttackCooldown;
            Owner.PlayLocomotion(0.15f);
            Machine.ChangeState(Owner.Chase);
        }

        private void ApplyLunge(float deltaTime)
        {
            if (lungeRemaining <= 0f || attack == null)
            {
                return;
            }

            float speed = attack.LungeDistance / LungeDuration;
            float step = Mathf.Min(lungeRemaining, speed * deltaTime);
            lungeRemaining -= step;
            step = Owner.LimitStepTowardTarget(step);
            Owner.Move(new Vector3(Owner.FacingDirection * step, 0f, 0f));
        }
    }
}
