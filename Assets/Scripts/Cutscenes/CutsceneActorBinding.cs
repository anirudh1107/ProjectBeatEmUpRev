using System;
using UnityEngine;

namespace Cutscenes
{
    /// <summary>Where a cutscene actor comes from.</summary>
    public enum ActorSource
    {
        /// <summary>The player character.</summary>
        Player,

        /// <summary>A character already placed in the scene (it may be inactive until the cutscene starts).</summary>
        SceneCharacter,

        /// <summary>A character prefab spawned when the cutscene starts.</summary>
        SpawnPrefab
    }

    /// <summary>How an actor gets to its start mark when the cutscene starts.</summary>
    public enum ActorArrival
    {
        /// <summary>Walks there (from where it stands, or from its spawn point).</summary>
        WalkToMark,

        /// <summary>Appears on the mark straight away.</summary>
        Teleport
    }

    /// <summary>What happens to an actor when the cutscene ends.</summary>
    public enum ActorEndBehavior
    {
        /// <summary>Control goes back to the player or the AI (an enemy starts fighting).</summary>
        ReturnToGameplay,

        /// <summary>The actor is removed from the scene.</summary>
        Despawn,

        /// <summary>The actor stays where it is, idle and harmless.</summary>
        StayIdle
    }

    /// <summary>
    /// A character taking part in a cutscene: an id that action tracks refer to, where the character comes from,
    /// the mark it moves to when the cutscene starts, and what happens to it afterwards.
    /// </summary>
    [Serializable]
    public class CutsceneActorBinding
    {
        [Tooltip("Name that action tracks use to refer to this actor (e.g. 'player', 'boss').")]
        [SerializeField] private string id = "player";

        [SerializeField] private ActorSource source = ActorSource.Player;

        [Tooltip("Scene character or prefab (not used for the player). Must have a player or enemy controller.")]
        [SerializeField] private GameObject character;

        [Tooltip("Where a spawned prefab appears (e.g. just off screen). Uses the start mark if empty.")]
        [SerializeField] private Transform spawnPoint;

        [Header("Start")]
        [Tooltip("Initial position of the actor. Every actor moves to its mark before the first scene plays.")]
        [SerializeField] private Transform startMark;

        [SerializeField] private CutsceneFacing startFacing = CutsceneFacing.Keep;

        [SerializeField] private ActorArrival arrival = ActorArrival.WalkToMark;

        [Tooltip("Walking speed to the mark, as a multiple of the character's own speed.")]
        [SerializeField, Min(0.1f)] private float arrivalSpeedScale = 1f;

        [Header("End")]
        [Tooltip("What happens to the actor once the cutscene ends. The player always returns to gameplay.")]
        [SerializeField] private ActorEndBehavior onEnd = ActorEndBehavior.ReturnToGameplay;

        public string Id => id;

        public ActorSource Source => source;

        public GameObject Character => character;

        public Transform SpawnPoint => spawnPoint;

        public Transform StartMark => startMark;

        public CutsceneFacing StartFacing => startFacing;

        public ActorArrival Arrival => arrival;

        public float ArrivalSpeedScale => arrivalSpeedScale;

        public ActorEndBehavior OnEnd => source == ActorSource.Player ? ActorEndBehavior.ReturnToGameplay : onEnd;
    }
}
