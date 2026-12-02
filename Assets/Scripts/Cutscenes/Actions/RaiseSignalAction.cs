using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>Raises a named signal that other tracks can wait for (see <see cref="WaitForSignalAction"/>). Instant.</summary>
    [Serializable]
    public class RaiseSignalAction : ActorAction
    {
        [SerializeField] private string signal = "hit";

        public override void Begin(ActorActionRun run)
        {
            run.Context.RaiseSignal(signal);
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return true;
        }
    }
}
