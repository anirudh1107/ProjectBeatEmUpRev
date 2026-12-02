using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>Holds the track until another track raises the named signal (see <see cref="RaiseSignalAction"/>).</summary>
    [Serializable]
    public class WaitForSignalAction : ActorAction
    {
        [SerializeField] private string signal = "hit";

        public override void Begin(ActorActionRun run)
        {
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return run.Context.IsSignalRaised(signal);
        }
    }
}
