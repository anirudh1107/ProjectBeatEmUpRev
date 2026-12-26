using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Performs one attack of a combo. Animation events switch the hitbox on and off. Presses made
    /// during the attack are buffered and carried out when the clip's ComboWindow event fires,
    /// which keeps chained attacks responsive without cutting the hit short.
    /// With <see cref="Combat.PlayerCombatConfig.EarlyGuardDodgeCancel"/> on, guard, crouch and dodge cancel a light or
    /// medium attack straight away, or as soon as its hitbox switches off. Knockout finishers stay committed.
    /// </summary>
    public class AttackState : PlayerState
    {
        private const float AttackFadeDuration = 0.05f;
        private const float LungeDuration = 0.12f;
        private const float SafetyTimeout = 4f;

        private enum BufferedAction
        {
            None,
            Punch,
            Kick,
            Defend,
            Dodge,
            Crouch,
            Special
        }

        private AttackData attack;
        private BufferedAction bufferedAction;
        private bool comboWindowOpen;
        private bool hitboxLive;
        private float lungeRemaining;
        private float elapsed;

        public AttackState(PlayerController player) : base(player)
        {
        }

        public AttackData CurrentAttack => attack;

        /// <summary>Sets the attack to perform the next time this state is entered.</summary>
        public void Setup(AttackData nextAttack)
        {
            attack = nextAttack;
        }

        public override void Enter()
        {
            bufferedAction = BufferedAction.None;
            comboWindowOpen = false;
            hitboxLive = false;
            lungeRemaining = attack.LungeDistance;
            elapsed = 0f;

            Player.SetAttackSpeed(attack.AnimationSpeed);
            Player.PlayAnimation(attack.AnimatorStateHash, AttackFadeDuration);
        }

        public override void Exit()
        {
            Player.Hitbox.Deactivate();
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            ApplyLunge(deltaTime);

            // Safety net in case the ActionEnd event is missing from the clip.
            if (elapsed > SafetyTimeout || Player.HasAnimationFinished(attack.AnimatorStateHash))
            {
                Finish();
            }
        }

        public override void OnPunch() => Buffer(BufferedAction.Punch);

        public override void OnKick() => Buffer(BufferedAction.Kick);

        public override void OnDefendPressed() => Buffer(BufferedAction.Defend);

        public override void OnCrouchOrDodgePressed() =>
            Buffer(Player.Config.CrouchReplacesDodge ? BufferedAction.Crouch : BufferedAction.Dodge);

        /// <summary>A crouch let go of before it could start is dropped; the attack carries on.</summary>
        public override void OnCrouchOrDodgeReleased()
        {
            if (bufferedAction == BufferedAction.Crouch)
            {
                bufferedAction = BufferedAction.None;
            }
        }

        public override void OnSpecial() => Buffer(BufferedAction.Special);

        public override void OnHitboxOn(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                hitboxLive = true;
                Player.Hitbox.Activate(attack);
            }
        }

        public override void OnHitboxOff(int stateHash)
        {
            if (!IsCurrentAttack(stateHash))
            {
                return;
            }

            hitboxLive = false;
            Player.Hitbox.Deactivate();

            // A guard or dodge pressed while the hit was live cancels the rest of the attack now.
            if (IsGuardOrDodge(bufferedAction) && CanCancelEarly)
            {
                RunBufferedAction();
            }
        }

        public override void OnComboWindow(int stateHash)
        {
            if (!IsCurrentAttack(stateHash))
            {
                return;
            }

            comboWindowOpen = true;
            RunBufferedAction();
        }

        public override void OnActionEnd(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                Finish();
            }
        }

        public override HitResult HandleHit(in HitInfo hit)
        {
            return TakeFullHit(hit);
        }

        private bool IsCurrentAttack(int stateHash)
        {
            return stateHash == attack.AnimatorStateHash;
        }

        /// <summary>True when guard, crouch and dodge may cut this attack short: the setting is on and it isn't a finisher.</summary>
        private bool CanCancelEarly => Player.Config.EarlyGuardDodgeCancel && attack.Strength != AttackStrength.Knockout;

        private static bool IsGuardOrDodge(BufferedAction action)
        {
            return action == BufferedAction.Defend || action == BufferedAction.Dodge || action == BufferedAction.Crouch;
        }

        private void Buffer(BufferedAction action)
        {
            bool isAttack = action == BufferedAction.Punch || action == BufferedAction.Kick;
            if (isAttack && attack.Strength == AttackStrength.Knockout)
            {
                // The knockout ends the combo; ignore mashing until it finishes.
                return;
            }

            bufferedAction = action;

            // Guard, crouch and dodge cancel at once outside the hitbox's active frames (OnHitboxOff covers the rest).
            bool cancelNow = IsGuardOrDodge(action) && CanCancelEarly && !hitboxLive;
            if (comboWindowOpen || cancelNow)
            {
                RunBufferedAction();
            }
        }

        private void RunBufferedAction()
        {
            BufferedAction action = bufferedAction;
            bufferedAction = BufferedAction.None;

            switch (action)
            {
                case BufferedAction.Punch:
                    StartAttack(AttackType.Punch);
                    break;
                case BufferedAction.Kick:
                    StartAttack(AttackType.Kick);
                    break;
                case BufferedAction.Defend:
                    Player.Combo.MarkAttackEnded(Time.time);
                    StartDefend();
                    break;
                case BufferedAction.Dodge:
                    // A dodge still on cooldown doesn't start: the attack, and its combo, carry on untouched.
                    if (Player.Dodge.IsReady)
                    {
                        Player.Combo.MarkAttackEnded(Time.time);
                        TryStartDodge();
                    }

                    break;
                case BufferedAction.Crouch:
                    Player.Combo.MarkAttackEnded(Time.time);
                    Machine.ChangeState(Player.Crouch);
                    break;
                case BufferedAction.Special:
                    Player.Combo.MarkAttackEnded(Time.time);
                    TryStartSpecial();
                    break;
            }
        }

        private void ApplyLunge(float deltaTime)
        {
            if (lungeRemaining <= 0f)
            {
                return;
            }

            float speed = attack.LungeDistance / LungeDuration;
            float step = Mathf.Min(lungeRemaining, speed * deltaTime);
            lungeRemaining -= step;
            step = Player.LimitStepTowardEnemies(step);
            Player.Move(new Vector3(Player.FacingDirection * step, 0f, 0f));
        }

        private void Finish()
        {
            Player.Combo.MarkAttackEnded(Time.time);
            Machine.ChangeState(Player.Locomotion);
        }
    }
}
