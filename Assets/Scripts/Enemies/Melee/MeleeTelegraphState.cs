using Enemies.Feedback;
using Enemies.States;

namespace Enemies.Melee
{
    /// <summary>Stands still facing the player and shows the attack warning, then starts a random combo.</summary>
    public class MeleeTelegraphState : EnemyState<MeleeEnemy>
    {
        private float timer;

        public MeleeTelegraphState(MeleeEnemy owner) : base(owner)
        {
        }

        public override bool IsAttacking => true;

        public override void Enter()
        {
            timer = Owner.MeleeConfig.TelegraphDuration;
            Owner.StopMoving();
            Owner.FaceTarget();

            if (Owner.Alert != null)
            {
                Owner.Alert.Show(AlertKind.Melee, timer);
            }
        }

        public override void Tick(float deltaTime)
        {
            Owner.StopMoving();
            timer -= deltaTime;

            if (timer <= 0f)
            {
                Owner.Combo.Setup(Owner.MeleeConfig.PickCombo());
                Machine.ChangeState(Owner.Combo);
            }
        }
    }
}
