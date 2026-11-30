using Combat;
using Core.States;

namespace Enemies.States
{
    /// <summary>
    /// Base class for enemy behavior states. The <see cref="EnemyController"/> forwards animation events
    /// and incoming hits to the active state.
    /// </summary>
    public abstract class EnemyState : IState
    {
        protected EnemyState(EnemyController enemy)
        {
            Enemy = enemy;
        }

        protected EnemyController Enemy { get; }

        protected StateMachine<EnemyState> Machine => Enemy.StateMachine;

        /// <summary>True while the enemy is committed to an attack (used by super armor).</summary>
        public virtual bool IsAttacking => false;

        public virtual void Enter()
        {
        }

        public virtual void Exit()
        {
        }

        public virtual void Tick(float deltaTime)
        {
        }

        // Animation events (stateHash = animator state that fired the event)
        public virtual void OnHitboxOn(int stateHash)
        {
        }

        public virtual void OnHitboxOff(int stateHash)
        {
        }

        public virtual void OnComboWindow(int stateHash)
        {
        }

        public virtual void OnActionEnd(int stateHash)
        {
        }

        public virtual void OnProjectileRelease(int stateHash)
        {
        }

        /// <summary>Resolves an incoming hit. By default the enemy takes the full hit.</summary>
        public virtual HitResult HandleHit(in HitInfo hit)
        {
            return Enemy.TakeFullHit(hit);
        }
    }

    /// <summary>Enemy state with typed access to its enemy subclass.</summary>
    public abstract class EnemyState<TEnemy> : EnemyState where TEnemy : EnemyController
    {
        protected EnemyState(TEnemy owner) : base(owner)
        {
            Owner = owner;
        }

        protected TEnemy Owner { get; }
    }
}
