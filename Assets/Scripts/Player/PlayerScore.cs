using Combat;
using Enemies;
using UnityEngine;
using UnityEngine.Events;

namespace Player
{
    /// <summary>
    /// The player's points. Every landed hit is worth its damage times <see cref="PointsPerDamage"/>,
    /// and the hit that kills an enemy adds that enemy's <see cref="EnemyConfig.ScoreValue"/>.
    /// </summary>
    [RequireComponent(typeof(Hitbox))]
    public class PlayerScore : MonoBehaviour
    {
        [Tooltip("Points earned per point of damage dealt.")]
        [SerializeField, Min(0f)] private float pointsPerDamage = 10f;

        public int Points { get; private set; }

        public float PointsPerDamage => pointsPerDamage;

        /// <summary>Raised with the new total whenever points are added.</summary>
        public event UnityAction<int> PointsChanged;

        private Hitbox hitbox;

        private void Awake()
        {
            hitbox = GetComponent<Hitbox>();
        }

        private void OnEnable()
        {
            hitbox.TargetHit += OnTargetHit;
        }

        private void OnDisable()
        {
            hitbox.TargetHit -= OnTargetHit;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Points += amount;
            PointsChanged?.Invoke(Points);
        }

        private void OnTargetHit(IDamageable target, HitResult result)
        {
            if (result != HitResult.Hit)
            {
                return;
            }

            int earned = 0;
            AttackData attack = hitbox.CurrentAttack;
            if (attack != null)
            {
                earned += Mathf.RoundToInt(attack.Damage * pointsPerDamage);
            }

            // Dead enemies ignore further hits, so the kill bonus is only awarded once.
            if (target is EnemyController enemy && enemy.Health.IsDead)
            {
                earned += enemy.Config.ScoreValue;
            }

            Add(earned);
        }
    }
}
