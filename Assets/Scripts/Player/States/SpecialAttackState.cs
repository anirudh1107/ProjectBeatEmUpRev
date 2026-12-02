using Combat;
using Core;
using UnityEngine;

namespace Player.States
{
    /// <summary>
    /// Performs a special attack paid for with the special meter (see <see cref="PlayerState.TryStartSpecial"/>).
    /// Animation events switch the hitbox on and off like a normal attack, and an effect plays when it goes live.
    /// The player can't be hit and ignores input until the special finishes.
    /// </summary>
    public class SpecialAttackState : PlayerState
    {
        private const float AttackFadeDuration = 0.05f;
        private const float LungeDuration = 0.15f;
        private const float SafetyTimeout = 4f;

        private AttackData attack;
        private ParticleSystem effectPrefab;
        private float lungeRemaining;
        private float elapsed;

        public SpecialAttackState(PlayerController player) : base(player)
        {
        }

        public AttackData CurrentAttack => attack;

        /// <summary>Sets the special to perform the next time this state is entered.</summary>
        public void Setup(AttackData nextAttack, ParticleSystem effect)
        {
            attack = nextAttack;
            effectPrefab = effect;
        }

        public override void Enter()
        {
            lungeRemaining = attack.LungeDistance;
            elapsed = 0f;

            Player.Combo.Reset();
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

        public override void OnHitboxOn(int stateHash)
        {
            if (!IsCurrentAttack(stateHash))
            {
                return;
            }

            Player.Hitbox.Activate(attack);
            EffectSpawner.Spawn(effectPrefab, EffectPosition);
        }

        public override void OnHitboxOff(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                Player.Hitbox.Deactivate();
            }
        }

        public override void OnActionEnd(int stateHash)
        {
            if (IsCurrentAttack(stateHash))
            {
                Finish();
            }
        }

        /// <summary>Specials are invulnerable from start to finish.</summary>
        public override HitResult HandleHit(in HitInfo hit)
        {
            return HitResult.Ignored;
        }

        /// <summary>On the floor below the hitbox's center; the effect prefab sets its own height.</summary>
        private Vector3 EffectPosition
        {
            get
            {
                Vector3 offset = attack.HitboxOffset;
                offset.y = 0f;
                return Player.transform.TransformPoint(offset);
            }
        }

        private bool IsCurrentAttack(int stateHash)
        {
            return stateHash == attack.AnimatorStateHash;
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
