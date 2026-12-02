using System;
using System.Collections.Generic;
using Core;
using Cutscenes.Actions;
using UnityEngine;

namespace Cutscenes
{
    /// <summary>One actor's part in an <see cref="ActionScene"/>: a list of actions played in order.</summary>
    [Serializable]
    public class ActorTrack
    {
        [Tooltip("Id of the actor (from the cutscene's actor list) that plays this track.")]
        [SerializeField] private string actorId = "player";

        [Tooltip("Delay before the first action starts, in seconds.")]
        [SerializeField, Min(0f)] private float startDelay;

        [SerializeReference, SubclassPicker] private List<ActorAction> actions = new List<ActorAction>();

        public string ActorId => actorId;

        public float StartDelay => startDelay;

        public IReadOnlyList<ActorAction> Actions => actions;
    }
}
