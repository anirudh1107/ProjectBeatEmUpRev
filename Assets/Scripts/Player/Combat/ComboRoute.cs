using System;
using Combat;
using UnityEngine;

namespace Player.Combat
{
    /// <summary>One allowed 3-hit button sequence, e.g. Punch, Punch, Kick.</summary>
    [Serializable]
    public struct ComboRoute
    {
        public const int Length = 3;

        [SerializeField] private AttackType first;
        [SerializeField] private AttackType second;
        [SerializeField] private AttackType third;

        public ComboRoute(AttackType first, AttackType second, AttackType third)
        {
            this.first = first;
            this.second = second;
            this.third = third;
        }

        public AttackType this[int index] => index switch
        {
            0 => first,
            1 => second,
            2 => third,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>True when the first <paramref name="count"/> entries of <paramref name="sequence"/> match this route.</summary>
        public bool StartsWith(AttackType[] sequence, int count)
        {
            if (count > Length)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                if (this[i] != sequence[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
