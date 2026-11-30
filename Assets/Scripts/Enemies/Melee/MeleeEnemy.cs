using Combat;
using Enemies.States;
using UnityEngine;

namespace Enemies.Melee
{
    /// <summary>
    /// Brawler that walks up to the player and throws a random combo: three punches or two kicks.
    /// Each combo is announced by a warning. A perfectly defended hit leaves it dazed.
    /// </summary>
    public class MeleeEnemy : EnemyController
    {
        [SerializeField] private MeleeEnemyConfig config;

        public override EnemyConfig Config => config;

        public MeleeEnemyConfig MeleeConfig => config;

        public MeleeChaseState Chase { get; private set; }

        public MeleeTelegraphState Telegraph { get; private set; }

        public MeleeComboState Combo { get; private set; }

        public override EnemyState DefaultState => Chase;

        /// <summary>Time after which the next combo may start.</summary>
        public float NextAttackTime { get; set; }

        protected override void CreateStates()
        {
            Chase = new MeleeChaseState(this);
            Telegraph = new MeleeTelegraphState(this);
            Combo = new MeleeComboState(this);
        }

        protected override void OnTargetHit(IDamageable target, HitResult result)
        {
            if (result != HitResult.PerfectBlocked || StateMachine.CurrentState != Combo)
            {
                return;
            }

            DazedState.Setup(config.DazeDuration);
            StateMachine.ChangeState(DazedState);
        }
    }
}
