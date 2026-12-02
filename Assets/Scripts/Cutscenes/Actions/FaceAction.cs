using System;
using Core;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>Turns the actor left, right, or towards another actor. Instant.</summary>
    [Serializable]
    public class FaceAction : ActorAction
    {
        /// <summary>Which way to turn.</summary>
        public enum FaceMode
        {
            Left,
            Right,
            TowardActor
        }

        [SerializeField] private FaceMode mode = FaceMode.TowardActor;

        [Tooltip("Actor to face when the mode is Toward Actor.")]
        [SerializeField] private string targetActorId = "player";

        public override void Begin(ActorActionRun run)
        {
            switch (mode)
            {
                case FaceMode.Left:
                    run.Actor.ScriptedFace(-1);
                    break;
                case FaceMode.Right:
                    run.Actor.ScriptedFace(1);
                    break;
                case FaceMode.TowardActor:
                    IScriptedCharacter target = run.Context.GetActor(targetActorId);
                    if (target != null)
                    {
                        float side = target.Body.position.x - run.Actor.Body.position.x;
                        if (Mathf.Abs(side) > 0.01f)
                        {
                            run.Actor.ScriptedFace(side > 0f ? 1 : -1);
                        }
                    }

                    break;
            }
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return true;
        }
    }
}
