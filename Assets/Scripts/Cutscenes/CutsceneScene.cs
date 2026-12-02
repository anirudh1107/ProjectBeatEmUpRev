using UnityEngine;

namespace Cutscenes
{
    /// <summary>
    /// One scene of a <see cref="Cutscene"/> (an <see cref="ActionScene"/> or a <see cref="DialogueScene"/>). Scenes
    /// are components on child objects of the cutscene, and play one after another in the order the cutscene lists.
    /// </summary>
    public abstract class CutsceneScene : MonoBehaviour
    {
        /// <summary>True once the scene has finished playing.</summary>
        public bool IsFinished { get; protected set; }

        /// <summary>Starts the scene.</summary>
        public abstract void Play(CutsceneContext context);

        /// <summary>Advances the scene. Called every frame while it plays.</summary>
        public virtual void Tick(float deltaTime)
        {
        }

        /// <summary>Stops the scene early (e.g. when the cutscene is cut short).</summary>
        public virtual void Stop()
        {
            IsFinished = true;
        }
    }
}
