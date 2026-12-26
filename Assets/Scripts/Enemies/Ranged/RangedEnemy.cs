using Combat;
using Enemies.States;
using UnityEngine;

namespace Enemies.Ranged
{
    /// <summary>
    /// Bottle thrower. Keeps its distance in the player's lane, then aims (standing still, open to attack)
    /// and throws a bottle that flies straight along the lane.
    /// </summary>
    public class RangedEnemy : EnemyController
    {
        [SerializeField] private RangedEnemyConfig config;

        [Tooltip("Where the projectile leaves from. Uses the model's right hand if left empty.")]
        [SerializeField] private Transform throwPoint;

        public override EnemyConfig Config => config;

        public RangedEnemyConfig RangedConfig => config;

        public RangedRepositionState Reposition { get; private set; }

        public RangedAimState Aim { get; private set; }

        public RangedThrowState Throw { get; private set; }

        public override EnemyState DefaultState => Reposition;

        /// <summary>Time after which the next aim may start.</summary>
        public float NextThrowTime { get; set; }

        protected override void Awake()
        {
            base.Awake();

            if (throwPoint == null && Animator != null && Animator.isHuman)
            {
                throwPoint = Animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }

        protected override void CreateStates()
        {
            Reposition = new RangedRepositionState(this);
            Aim = new RangedAimState(this);
            Throw = new RangedThrowState(this);
        }

        /// <summary>Start point of the aim line and projectile: in this enemy's lane, at throw height.</summary>
        public Vector3 GetLaunchPoint()
        {
            Vector3 position = transform.position;
            float x = throwPoint != null ? throwPoint.position.x : position.x + FacingDirection * 0.4f;
            return new Vector3(x, position.y + config.ThrowHeight, position.z);
        }

        /// <summary>Throws the projectile along the lane in the facing direction.</summary>
        public void LaunchProjectile()
        {
            if (config.ProjectilePrefab == null)
            {
                Debug.LogWarning("Ranged enemy has no projectile prefab.", this);
                return;
            }

            Projectile projectile = Instantiate(config.ProjectilePrefab, GetLaunchPoint(), Quaternion.identity);
            projectile.Launch(config.ProjectileAttack, FacingDirection, config.ProjectileSpeed, this);
        }
    }
}
