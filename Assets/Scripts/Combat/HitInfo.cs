using UnityEngine;

namespace Combat
{
    /// <summary>Everything a target needs to know about a hit that reached it.</summary>
    public readonly struct HitInfo
    {
        public HitInfo(Transform attacker, AttackData attack, int knockbackDirection)
        {
            Attacker = attacker;
            Attack = attack;
            KnockbackDirection = knockbackDirection;
        }

        /// <summary>Root transform of the character that made the hit.</summary>
        public Transform Attacker { get; }

        /// <summary>The attack that landed.</summary>
        public AttackData Attack { get; }

        /// <summary>Direction along X the target is pushed: 1 = +X, -1 = -X.</summary>
        public int KnockbackDirection { get; }

        public float Damage => Attack.Damage;

        public bool IsKnockout => Attack.Strength == AttackStrength.Knockout;

        /// <summary>True when the attacker stands on the side the target is facing.</summary>
        public bool IsFrom(Transform target, int targetFacing)
        {
            float side = Attacker.position.x - target.position.x;
            return Mathf.Approximately(side, 0f) || Mathf.Sign(side) == targetFacing;
        }
    }
}
