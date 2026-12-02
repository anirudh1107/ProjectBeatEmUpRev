using Core;

namespace Cutscenes.Actions
{
    /// <summary>
    /// Runtime state of one <see cref="ActorAction"/> while it plays on an actor. Actions are shared data, so
    /// anything that changes while an action runs (timers, path progress) lives here instead.
    /// </summary>
    public class ActorActionRun
    {
        public ActorActionRun(string actorId, IScriptedCharacter actor, CutsceneContext context)
        {
            ActorId = actorId;
            Actor = actor;
            Context = context;
        }

        public string ActorId { get; }

        public IScriptedCharacter Actor { get; }

        public CutsceneContext Context { get; }

        /// <summary>Seconds since the action began.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Free counter for the action (e.g. the index of the waypoint being walked to).</summary>
        public int Step { get; set; }

        /// <summary>Free value for the action (e.g. a cached animator state hash).</summary>
        public int Value { get; set; }

        /// <summary>Clears the state before the next action begins.</summary>
        public void Reset()
        {
            Elapsed = 0f;
            Step = 0;
            Value = 0;
        }

        public void AddTime(float deltaTime)
        {
            Elapsed += deltaTime;
        }
    }
}
