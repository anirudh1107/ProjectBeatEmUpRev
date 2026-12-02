using System;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>Walks the actor through the waypoints in order, facing the way it walks.</summary>
    [Serializable]
    public class MoveAction : ActorAction
    {
        private const float GizmoRadius = 0.15f;

        [Tooltip("Points to walk through, in order. Only X and Z are used.")]
        [SerializeField] private Transform[] waypoints = new Transform[0];

        [Tooltip("Walking speed as a multiple of the character's own speed (above 1 to run).")]
        [SerializeField, Min(0.1f)] private float speedScale = 1f;

        public override void Begin(ActorActionRun run)
        {
            run.Step = -1;
            WalkToNext(run);
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            if (run.Actor.IsScriptedMoving)
            {
                return false;
            }

            return !WalkToNext(run);
        }

        public override void Stop(ActorActionRun run)
        {
            run.Actor.ScriptedStop();
        }

        public override Vector3 DrawGizmos(Vector3 from)
        {
            Vector3 current = from;
            foreach (Transform waypoint in waypoints)
            {
                if (waypoint == null)
                {
                    continue;
                }

                Vector3 point = waypoint.position;
                Gizmos.DrawLine(current, point);
                Gizmos.DrawWireSphere(point, GizmoRadius);
                current = point;
            }

            return current;
        }

        /// <summary>Starts walking to the next waypoint. Returns false when there are none left.</summary>
        private bool WalkToNext(ActorActionRun run)
        {
            for (int i = run.Step + 1; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null)
                {
                    continue;
                }

                run.Step = i;
                run.Actor.ScriptedWalkTo(waypoints[i].position, speedScale);
                return true;
            }

            run.Step = waypoints.Length;
            return false;
        }
    }
}
