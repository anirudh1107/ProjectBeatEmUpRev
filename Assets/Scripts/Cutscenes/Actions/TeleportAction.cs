using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>Moves the actor instantly to a point (kept on the floor). Instant.</summary>
    [Serializable]
    public class TeleportAction : ActorAction
    {
        private const float GizmoSize = 0.3f;

        [SerializeField] private Transform point;

        public override void Begin(ActorActionRun run)
        {
            if (point != null)
            {
                run.Actor.ScriptedTeleport(point.position);
            }
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return true;
        }

        public override Vector3 DrawGizmos(Vector3 from)
        {
            if (point == null)
            {
                return from;
            }

            Gizmos.DrawWireCube(point.position, Vector3.one * GizmoSize);
            return point.position;
        }
    }
}
