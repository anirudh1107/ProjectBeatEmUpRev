using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>
    /// One step of an actor's track in an <see cref="ActionScene"/>: walk somewhere, wait, turn, play an
    /// animation... Actions in a track run one after another. Add new kinds by deriving from this class; they show up
    /// in the track's type dropdown automatically.
    /// </summary>
    [Serializable]
    public abstract class ActorAction
    {
        /// <summary>Starts the action on <see cref="ActorActionRun.Actor"/>.</summary>
        public abstract void Begin(ActorActionRun run);

        /// <summary>Advances the action. Returns true once it's done.</summary>
        public abstract bool Tick(ActorActionRun run, float deltaTime);

        /// <summary>Called if the scene stops while this action is still running.</summary>
        public virtual void Stop(ActorActionRun run)
        {
        }

        /// <summary>
        /// Draws the action's scene gizmos, starting from where the actor would be (<paramref name="from"/>), and
        /// returns where the actor ends up.
        /// </summary>
        public virtual Vector3 DrawGizmos(Vector3 from)
        {
            return from;
        }
    }
}
