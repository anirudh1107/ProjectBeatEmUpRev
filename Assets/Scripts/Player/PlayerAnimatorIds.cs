using UnityEngine;

namespace Player
{
    /// <summary>Hash IDs for the player's animator parameters and states.</summary>
    public static class PlayerAnimatorIds
    {
        // Parameters
        public static readonly int IsWalking = Animator.StringToHash("IsWalking");
        public static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");

        // States (attack states come from AttackData.AnimatorStateHash)
        public static readonly int IdleState = Animator.StringToHash("Idle");
        public static readonly int DefendState = Animator.StringToHash("Defend");
        public static readonly int DefendHitState = Animator.StringToHash("DefendHit");
        public static readonly int PerfectDefendState = Animator.StringToHash("PerfectDefend");
        public static readonly int DodgeState = Animator.StringToHash("Dodge");
        public static readonly int CrouchState = Animator.StringToHash("Crouch");
        public static readonly int HurtState = Animator.StringToHash("Hurt");
        public static readonly int HurtHeavyState = Animator.StringToHash("HurtHeavy");
    }
}
