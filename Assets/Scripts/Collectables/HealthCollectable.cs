using Player;
using UnityEngine;

namespace Collectables
{
    /// <summary>Food that restores the player's health. Left on the floor while the player's health is full.</summary>
    public class HealthCollectable : Collectable
    {
        [SerializeField, Min(0f)] private float healAmount = 10f;

        public float HealAmount => healAmount;

        protected override bool TryApply(PlayerController player)
        {
            return player.Health != null && player.Health.Heal(healAmount) > 0f;
        }
    }
}
