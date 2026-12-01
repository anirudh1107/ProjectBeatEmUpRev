using Player;
using UnityEngine;

namespace Collectables
{
    /// <summary>An experience orb that fills the player's special meter. Left on the floor while the meter is full.</summary>
    public class ExperienceCollectable : Collectable
    {
        [Tooltip("Special meter points added.")]
        [SerializeField, Min(0f)] private float amount = 20f;

        public float Amount => amount;

        protected override bool TryApply(PlayerController player)
        {
            if (!player.TryGetComponent(out SpecialMeter meter) || meter.IsFull)
            {
                return false;
            }

            meter.Add(amount);
            return true;
        }
    }
}
