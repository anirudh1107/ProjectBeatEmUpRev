namespace Core.States
{
    /// <summary>One behavior state run by a <see cref="StateMachine{TState}"/>.</summary>
    public interface IState
    {
        void Enter();

        void Exit();

        void Tick(float deltaTime);
    }
}
