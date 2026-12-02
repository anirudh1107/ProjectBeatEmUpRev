using System.Collections.Generic;
using Core;
using Cutscenes.Actions;
using UnityEngine;

namespace Cutscenes
{
    /// <summary>
    /// A staged scene: each actor has a track of actions (walk paths, turns, animations, waits). The tracks play at
    /// the same time, each one action after another, and can sync up through signals. The scene ends once every track
    /// is done (or after <see cref="maxDuration"/>, as a safety net).
    /// </summary>
    public class ActionScene : CutsceneScene
    {
        private const int MaxActionsPerFrame = 32;

        [SerializeField] private ActorTrack[] tracks = new ActorTrack[0];

        [Tooltip("Pause after every track is done, before the next scene, in seconds.")]
        [SerializeField, Min(0f)] private float endDelay = 0.2f;

        [Tooltip("The scene ends after this many seconds even if tracks are still running. 0 = no limit.")]
        [SerializeField, Min(0f)] private float maxDuration = 20f;

        private readonly List<TrackRunner> runners = new List<TrackRunner>();
        private float elapsed;
        private float endTimer;

        public IReadOnlyList<ActorTrack> Tracks => tracks;

        public override void Play(CutsceneContext context)
        {
            IsFinished = false;
            elapsed = 0f;
            endTimer = endDelay;
            runners.Clear();

            foreach (ActorTrack track in tracks)
            {
                if (track == null)
                {
                    continue;
                }

                IScriptedCharacter actor = context.GetActor(track.ActorId);
                if (actor == null)
                {
                    Debug.LogWarning($"Action scene '{name}' has a track for unknown actor '{track.ActorId}'.", this);
                    continue;
                }

                runners.Add(new TrackRunner(track, new ActorActionRun(track.ActorId, actor, context)));
            }
        }

        public override void Tick(float deltaTime)
        {
            if (IsFinished)
            {
                return;
            }

            elapsed += deltaTime;
            bool allDone = true;
            foreach (TrackRunner runner in runners)
            {
                runner.Tick(deltaTime);
                allDone &= runner.IsDone;
            }

            if (maxDuration > 0f && elapsed >= maxDuration)
            {
                Debug.LogWarning($"Action scene '{name}' hit its max duration; ending it early.", this);
                Stop();
                return;
            }

            if (allDone)
            {
                endTimer -= deltaTime;
                if (endTimer <= 0f)
                {
                    IsFinished = true;
                }
            }
        }

        public override void Stop()
        {
            foreach (TrackRunner runner in runners)
            {
                runner.Stop();
            }

            IsFinished = true;
        }

        private void OnDrawGizmos()
        {
            Cutscene cutscene = GetComponentInParent<Cutscene>();
            for (int i = 0; i < tracks.Length; i++)
            {
                ActorTrack track = tracks[i];
                if (track == null)
                {
                    continue;
                }

                Gizmos.color = Cutscene.GetActorColor(cutscene, track.ActorId);
                Vector3 from = cutscene != null && cutscene.TryGetStartPosition(track.ActorId, out Vector3 start)
                    ? start
                    : transform.position;

                foreach (ActorAction action in track.Actions)
                {
                    if (action != null)
                    {
                        from = action.DrawGizmos(from);
                    }
                }
            }
        }

        /// <summary>Plays one track's actions in order.</summary>
        private class TrackRunner
        {
            private readonly ActorTrack track;
            private readonly ActorActionRun run;
            private float delay;
            private int index;
            private bool hasBegun;

            public TrackRunner(ActorTrack track, ActorActionRun run)
            {
                this.track = track;
                this.run = run;
                delay = track.StartDelay;
            }

            public bool IsDone { get; private set; }

            public void Tick(float deltaTime)
            {
                if (IsDone)
                {
                    return;
                }

                if (delay > 0f)
                {
                    delay -= deltaTime;
                    return;
                }

                // Instant actions (turns, signals) chain within the same frame.
                for (int i = 0; i < MaxActionsPerFrame; i++)
                {
                    if (!CutsceneContext.IsAlive(run.Actor) || index >= track.Actions.Count)
                    {
                        IsDone = true;
                        return;
                    }

                    ActorAction action = track.Actions[index];
                    if (action == null)
                    {
                        index++;
                        continue;
                    }

                    if (!hasBegun)
                    {
                        run.Reset();
                        action.Begin(run);
                        hasBegun = true;
                    }
                    else
                    {
                        run.AddTime(deltaTime);
                    }

                    if (!CutsceneContext.IsAlive(run.Actor) || !action.Tick(run, deltaTime))
                    {
                        return;
                    }

                    index++;
                    hasBegun = false;
                    deltaTime = 0f;
                }
            }

            public void Stop()
            {
                if (!IsDone && hasBegun && index < track.Actions.Count && CutsceneContext.IsAlive(run.Actor))
                {
                    track.Actions[index]?.Stop(run);
                }

                IsDone = true;
            }
        }
    }
}
