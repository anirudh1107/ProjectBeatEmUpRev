using Combat;
using UnityEngine;

namespace Player.States
{
    /// <summary>The player was hit: plays a hurt reaction, slides back and can't act until the stun ends.</summary>
    public class HitStunState : PlayerState
    {
        private const float HurtFadeDuration = 0.03f;
        private const float KnockbackDuration = 0.15f;

        private float stunDuration;
        private float knockbackDistance;
        private int knockbackDirection;
        private bool isHeavy;
        private float knockbackRemaining;
        private float elapsed;

        public HitStunState(PlayerController player) : base(player)
        {
        }

        /// <summary>Sets the hit to react to the next time this state is entered.</summary>
        public void Setup(in HitInfo hit)
        {
            isHeavy = hit.IsKnockout;
            stunDuration = isHeavy ? Player.Config.KnockoutStunDuration : hit.Attack.HitStunDuration;
            knockbackDistance = hit.Attack.KnockbackDistance;
            knockbackDirection = hit.KnockbackDirection;
        }

        public override void Enter()
        {
            elapsed = 0f;
            knockbackRemaining = knockbackDistance;

            int hurtState = isHeavy ? PlayerAnimatorIds.HurtHeavyState : PlayerAnimatorIds.HurtState;
            Player.PlayAnimation(hurtState, HurtFadeDuration);
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            ApplyKnockback(deltaTime);

            if (elapsed >= stunDuration)
            {
                Machine.ChangeState(Player.Locomotion);
            }
        }

        private void ApplyKnockback(float deltaTime)
        {
            if (knockbackRemaining <= 0f)
            {
                return;
            }

            float speed = knockbackDistance / KnockbackDuration;
            float step = Mathf.Min(knockbackRemaining, speed * deltaTime);
            knockbackRemaining -= step;
            Player.Move(new Vector3(knockbackDirection * step, 0f, 0f));
        }
    }
}
