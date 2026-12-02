using System.Collections.Generic;
using Core;
using Level;

namespace Cutscenes
{
    /// <summary>
    /// Shared state of a running cutscene: the level's services, the actors by id, and the signals raised so far
    /// (used to sync actions across tracks).
    /// </summary>
    public class CutsceneContext
    {
        private readonly Dictionary<string, IScriptedCharacter> actors = new Dictionary<string, IScriptedCharacter>();
        private readonly HashSet<string> signals = new HashSet<string>();

        public CutsceneContext(LevelServices services)
        {
            Services = services;
        }

        public LevelServices Services { get; }

        public void RegisterActor(string id, IScriptedCharacter actor)
        {
            actors[id] = actor;
        }

        public void RemoveActor(string id)
        {
            actors.Remove(id);
        }

        /// <summary>The actor with the given id, or null if there is none (or it has been removed or destroyed).</summary>
        public IScriptedCharacter GetActor(string id)
        {
            if (string.IsNullOrEmpty(id) || !actors.TryGetValue(id, out IScriptedCharacter actor))
            {
                return null;
            }

            return IsAlive(actor) ? actor : null;
        }

        public void RaiseSignal(string signal)
        {
            if (!string.IsNullOrEmpty(signal))
            {
                signals.Add(signal);
            }
        }

        public bool IsSignalRaised(string signal)
        {
            return !string.IsNullOrEmpty(signal) && signals.Contains(signal);
        }

        /// <summary>False once the actor's object has been destroyed.</summary>
        public static bool IsAlive(IScriptedCharacter actor)
        {
            return actor is UnityEngine.Object unityObject ? unityObject != null : actor != null;
        }
    }
}
