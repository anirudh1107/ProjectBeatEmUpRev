using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>The actor stands still for a while.</summary>
    [Serializable]
    public class WaitAction : ActorAction
    {
        [SerializeField, Min(0f)] private float seconds = 1f;

        public override void Begin(ActorActionRun run)
        {
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return run.Elapsed >= seconds;
        }
    }
}
