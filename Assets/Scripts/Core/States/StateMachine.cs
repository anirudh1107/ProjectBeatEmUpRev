namespace Core.States
{
    /// <summary>Holds the active state and swaps it, calling Exit on the old state and Enter on the new one.</summary>
    public class StateMachine<TState> where TState : class, IState
    {
        public TState CurrentState { get; private set; }

        public void Initialize(TState startState)
        {
            CurrentState = startState;
            CurrentState.Enter();
        }

        /// <summary>Switches to <paramref name="nextState"/>. Re-entering the current state restarts it.</summary>
        public void ChangeState(TState nextState)
        {
            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void Tick(float deltaTime)
        {
            CurrentState?.Tick(deltaTime);
        }
    }
}
