using Enemies.States;
using UnityEngine;

namespace Enemies.Mage
{
    /// <summary>
    /// Support caster that never attacks. It shields one ally at a time, making it immune to hits until the mage is
    /// defeated, and keeps its distance from the player. A tether line shows which enemy it protects.
    /// </summary>
    public class MageEnemy : EnemyController
    {
        private const float TetherHeightFactor = 0.6f;

        [SerializeField] private MageEnemyConfig config;

        [Tooltip("Line drawn from the mage to its shielded ally.")]
        [SerializeField] private LineRenderer tether;

        [Tooltip("Where the tether and cast effect start. Uses the model's right hand if left empty.")]
        [SerializeField] private Transform castPoint;

        public override EnemyConfig Config => config;

        public MageEnemyConfig MageConfig => config;

        public MageSupportState Support { get; private set; }

        public MageCastState Cast { get; private set; }

        public override EnemyState DefaultState => Support;

        /// <summary>The ally this mage shields, or null.</summary>
        public EnemyController Ward { get; private set; }

        /// <summary>Time after which the next cast may start.</summary>
        public float NextCastTime { get; set; }

        /// <summary>Where the tether and cast effect start.</summary>
        public Vector3 CastPoint => castPoint != null ? castPoint.position : transform.position + Vector3.up * 1.3f;

        protected override void Awake()
        {
            base.Awake();

            if (castPoint == null && Animator != null && Animator.isHuman)
            {
                castPoint = Animator.GetBoneTransform(HumanBodyBones.RightHand);
            }

            HideTether();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.Died += OnDied;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Health.Died -= OnDied;
            ReleaseWard();
        }

        protected override void CreateStates()
        {
            Support = new MageSupportState(this);
            Cast = new MageCastState(this);
        }

        /// <summary>The nearest ally that can be shielded: alive, on its feet, not a mage and not already shielded.</summary>
        public EnemyController FindWardCandidate()
        {
            EnemyController best = null;
            float bestDistance = float.PositiveInfinity;
            Vector3 position = transform.position;

            foreach (EnemyController enemy in Active)
            {
                if (!CanShield(enemy))
                {
                    continue;
                }

                float distance = (enemy.transform.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = enemy;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public bool CanShield(EnemyController enemy)
        {
            // A defeated mage shields no one.
            return !Health.IsDead && enemy != null && enemy != this && !(enemy is MageEnemy) && enemy.isActiveAndEnabled
                && !enemy.Health.IsDead && !enemy.IsShielded && !enemy.IsLaunched;
        }

        /// <summary>Shields <paramref name="ally"/> until this mage is defeated.</summary>
        public void ShieldWard(EnemyController ally)
        {
            ReleaseWard();
            Ward = ally;
            Ward.SetShield(this, config.ShieldPrefab);
            Ward.Despawned += OnWardDespawned;
            Ward.Health.Died += OnWardDied;
        }

        /// <summary>Takes the shield off the current ward, if any.</summary>
        public void ReleaseWard()
        {
            if (Ward == null)
            {
                return;
            }

            Ward.Despawned -= OnWardDespawned;
            Ward.Health.Died -= OnWardDied;
            Ward.ClearShield(this);
            Ward = null;
            HideTether();
        }

        /// <summary>Draws the tether to <paramref name="to"/>; <paramref name="reach"/> (0-1) grows it while casting.</summary>
        public void ShowTether(EnemyController to, float reach)
        {
            if (tether == null || to == null)
            {
                return;
            }

            Vector3 from = CastPoint;
            Vector3 end = to.transform.position + Vector3.up * (to.BodyHeight * TetherHeightFactor);
            tether.positionCount = 2;
            tether.SetPosition(0, from);
            tether.SetPosition(1, Vector3.Lerp(from, end, Mathf.Clamp01(reach)));
            tether.enabled = true;
        }

        public void HideTether()
        {
            if (tether != null)
            {
                tether.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (Ward != null)
            {
                ShowTether(Ward, 1f);
            }
        }

        private void OnDied()
        {
            ReleaseWard();
        }

        private void OnWardDied()
        {
            ReleaseWard();
            NextCastTime = Time.time + config.RecastDelay;
        }

        private void OnWardDespawned(EnemyController ward)
        {
            ReleaseWard();
        }
    }
}
