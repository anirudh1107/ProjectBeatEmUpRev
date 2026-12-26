using Combat;
using Enemies.Feedback;
using Enemies.States;

namespace Enemies.Melee
{
    /// <summary>
    /// Picks a random combo, then stands still facing the player and shows the warning for its first attack (a kick
    /// warning looks different from a punch one), then starts the combo.
    /// </summary>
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

            AttackData[] combo = Owner.MeleeConfig.PickCombo();
            Owner.Combo.Setup(combo);

            if (Owner.Alert != null)
            {
                AttackData first = combo != null && combo.Length > 0 ? combo[0] : null;
                Owner.Alert.Show(AttackAlert.KindFor(first), timer);
            }
        }

        public override void Tick(float deltaTime)
        {
            Owner.StopMoving();
            timer -= deltaTime;

            if (timer <= 0f)
            {
                Machine.ChangeState(Owner.Combo);
            }
        }
    }
}
