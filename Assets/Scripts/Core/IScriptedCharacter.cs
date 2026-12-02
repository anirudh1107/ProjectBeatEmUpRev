using UnityEngine;

namespace Core
{
    /// <summary>
    /// A character that a script (a cutscene) can take over and drive like a puppet: walk to points, turn and play
    /// animations. While scripted, the character ignores input and AI, and can't be hurt.
    /// </summary>
    public interface IScriptedCharacter
    {
        /// <summary>Root transform of the character.</summary>
        Transform Body { get; }

        /// <summary>True while the character is driven by a script.</summary>
        bool IsScripted { get; }

        /// <summary>True while walking towards the point given to <see cref="ScriptedWalkTo"/>.</summary>
        bool IsScriptedMoving { get; }

        /// <summary>True while a one-shot animation from <see cref="ScriptedPlay"/> is still playing.</summary>
        bool IsScriptedAnimationPlaying { get; }

        /// <summary>Takes control: cancels any action in progress and stands idle.</summary>
        void BeginScripted();

        /// <summary>Hands control back to the player or the AI.</summary>
        void EndScripted();

        /// <summary>Walks on the floor towards <paramref name="point"/> at the character's speed times <paramref name="speedScale"/>.</summary>
        void ScriptedWalkTo(Vector3 point, float speedScale);

        /// <summary>Stops walking and stands idle.</summary>
        void ScriptedStop();

        /// <summary>Moves instantly to <paramref name="position"/> (kept on the floor).</summary>
        void ScriptedTeleport(Vector3 position);

        /// <summary>Faces right (1) or left (-1).</summary>
        void ScriptedFace(int direction);

        /// <summary>Plays an animator state once, then returns to idle.</summary>
        void ScriptedPlay(int stateHash, float fadeDuration);
    }
}
