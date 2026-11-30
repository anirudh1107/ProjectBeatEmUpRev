using Combat;
using UnityEngine;

namespace Enemies.Ranged
{
    /// <summary>Tunable values for the bottle thrower: positioning, aiming and the thrown projectile.</summary>
    [CreateAssetMenu(fileName = "RangedEnemyConfig", menuName = "Enemies/Ranged Enemy Config")]
    public class RangedEnemyConfig : EnemyConfig
    {
        [Header("Positioning")]
        [Tooltip("X distance from the player the enemy tries to keep.")]
        [SerializeField, Min(0f)] private float preferredDistance = 6f;

        [Tooltip("The enemy backs away when the player gets closer than this on X.")]
        [SerializeField, Min(0f)] private float minDistance = 3.5f;

        [Tooltip("Max X distance at which the enemy will throw.")]
        [SerializeField, Min(0f)] private float maxThrowDistance = 8f;

        [Tooltip("Max Z (lane) difference from the player to start aiming.")]
        [SerializeField, Min(0f)] private float alignTolerance = 0.25f;

        [Tooltip("The enemy stays at least this far inside the screen edge to throw.")]
        [SerializeField, Min(0f)] private float screenMargin = 1f;

        [Tooltip("Depth (Z) range of the walkable floor the enemy keeps to.")]
        [SerializeField] private Vector2 floorDepthRange = new Vector2(0.5f, 6f);

        [Header("Aim and throw")]
        [Tooltip("How long the enemy aims (and can't move) before throwing, in seconds.")]
        [SerializeField, Min(0f)] private float aimDuration = 0.9f;

        [Tooltip("Time between the end of one throw and the next aim, in seconds.")]
        [SerializeField, Min(0f)] private float throwCooldown = 2.5f;

        [Tooltip("Time into the throw clip that is held as the aiming pose, in seconds.")]
        [SerializeField, Min(0f)] private float windUpTime = 0.3f;

        [Tooltip("Height of the aim line and the thrown projectile.")]
        [SerializeField, Min(0f)] private float throwHeight = 1.3f;

        [Header("Projectile")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private AttackData projectileAttack;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 9f;

        [Tooltip("Length of the aim line.")]
        [SerializeField, Min(0f)] private float aimLineLength = 10f;

        public float PreferredDistance => preferredDistance;

        public float MinDistance => minDistance;

        public float MaxThrowDistance => maxThrowDistance;

        public float AlignTolerance => alignTolerance;

        public float ScreenMargin => screenMargin;

        public Vector2 FloorDepthRange => floorDepthRange;

        public float AimDuration => aimDuration;

        public float ThrowCooldown => throwCooldown;

        public float WindUpTime => windUpTime;

        public float ThrowHeight => throwHeight;

        public Projectile ProjectilePrefab => projectilePrefab;

        public AttackData ProjectileAttack => projectileAttack;

        public float ProjectileSpeed => projectileSpeed;

        public float AimLineLength => aimLineLength;
    }
}
