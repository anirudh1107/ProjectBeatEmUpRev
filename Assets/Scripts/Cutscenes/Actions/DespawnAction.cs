using System;
using Enemies;
using UnityEngine;

namespace Cutscenes.Actions
{
    /// <summary>
    /// Removes the actor from the scene (e.g. after it has walked off screen). Not allowed on the player. Later
    /// actions on this actor are skipped. Instant.
    /// </summary>
    [Serializable]
    public class DespawnAction : ActorAction
    {
        public override void Begin(ActorActionRun run)
        {
            if (run.Actor is MonoBehaviour behaviour && behaviour.CompareTag("Player"))
            {
                Debug.LogWarning("The player can't be despawned by a cutscene.", behaviour);
                return;
            }

            run.Context.RemoveActor(run.ActorId);
            if (run.Actor is EnemyController enemy)
            {
                enemy.Despawn();
            }
            else if (run.Actor is MonoBehaviour other)
            {
                other.gameObject.SetActive(false);
            }
        }

        public override bool Tick(ActorActionRun run, float deltaTime)
        {
            return true;
        }
    }
}
