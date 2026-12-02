using System.Collections.Generic;
using Core;
using Enemies;
using Level;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Cutscenes
{
    /// <summary>
    /// A scripted story moment in the level's sequence. When the player reaches its trigger, it fences the player and
    /// camera into its bounds, takes control of its actors, moves each one to its start mark, then plays its scenes
    /// (action scenes and dialogues) one after another. At the end the actors are released or removed and the level
    /// moves on.
    /// </summary>
    public class Cutscene : LevelStep
    {
        private enum Phase
        {
            Waiting,
            Setup,
            Playing,
            Completed
        }

        private static readonly Color[] ActorColors =
        {
            new Color(0.3f, 0.8f, 1f),
            new Color(1f, 0.45f, 0.3f),
            new Color(0.5f, 1f, 0.4f),
            new Color(1f, 0.8f, 0.2f),
            new Color(0.85f, 0.45f, 1f),
            new Color(1f, 0.5f, 0.75f)
        };

        private const float MarkGizmoRadius = 0.35f;

        [Tooltip("Characters taking part, with their start marks.")]
        [SerializeField] private CutsceneActorBinding[] actors = new CutsceneActorBinding[0];

        [Tooltip("Scenes played in order once every actor is on its mark.")]
        [SerializeField] private CutsceneScene[] scenes = new CutsceneScene[0];

        [Tooltip("Actors still walking to their marks after this long are placed on them, in seconds.")]
        [SerializeField, Min(0.5f)] private float setupTimeout = 6f;

        [Tooltip("Pause once every actor is on its mark, before the first scene, in seconds.")]
        [SerializeField, Min(0f)] private float setupHold = 0.3f;

        public override bool IsActive => phase == Phase.Setup || phase == Phase.Playing;

        public override bool IsCompleted => phase == Phase.Completed;

        public override bool ShowsGoMessage => false;

        /// <summary>Index of the scene playing, or -1 before the first.</summary>
        public int CurrentSceneIndex { get; private set; } = -1;

        public IReadOnlyList<CutsceneScene> Scenes => scenes;

        private readonly List<IScriptedCharacter> resolved = new List<IScriptedCharacter>();
        private Phase phase = Phase.Waiting;
        private LevelServices services;
        private CutsceneContext context;
        private float timer;
        private bool actorsArrived;

        public override void Begin(LevelServices levelServices)
        {
            if (phase != Phase.Waiting)
            {
                return;
            }

            services = levelServices;
            context = new CutsceneContext(services);
            LockArea(services);
            if (services.Letterbox != null)
            {
                services.Letterbox.Show();
            }

            ResolveActors();
            SendActorsToMarks();

            phase = Phase.Setup;
            timer = 0f;
            actorsArrived = false;
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.Setup:
                    TickSetup(Time.deltaTime);
                    break;
                case Phase.Playing:
                    TickScenes(Time.deltaTime);
                    break;
            }
        }

        private void ResolveActors()
        {
            resolved.Clear();
            foreach (CutsceneActorBinding binding in actors)
            {
                IScriptedCharacter actor = binding != null ? ResolveActor(binding) : null;
                resolved.Add(actor);
                if (actor == null)
                {
                    continue;
                }

                actor.BeginScripted();
                context.RegisterActor(binding.Id, actor);
            }
        }

        private IScriptedCharacter ResolveActor(CutsceneActorBinding binding)
        {
            switch (binding.Source)
            {
                case ActorSource.Player:
                    return services.Player;

                case ActorSource.SceneCharacter:
                    if (binding.Character == null)
                    {
                        break;
                    }

                    binding.Character.SetActive(true);
                    return binding.Character.GetComponent<IScriptedCharacter>();

                case ActorSource.SpawnPrefab:
                    if (binding.Character == null)
                    {
                        break;
                    }

                    Transform point = binding.SpawnPoint != null ? binding.SpawnPoint : binding.StartMark;
                    Vector3 position = point != null ? point.position : transform.position;
                    GameObject spawned = Instantiate(binding.Character, position, Quaternion.identity);
                    if (spawned.TryGetComponent(out EnemyController enemy))
                    {
                        enemy.Initialize(services.Player.transform);
                    }

                    return spawned.GetComponent<IScriptedCharacter>();
            }

            Debug.LogWarning($"Cutscene '{name}': actor '{binding.Id}' has no usable character.", this);
            return null;
        }

        private void SendActorsToMarks()
        {
            for (int i = 0; i < actors.Length; i++)
            {
                IScriptedCharacter actor = resolved[i];
                CutsceneActorBinding binding = actors[i];
                if (actor == null || binding.StartMark == null)
                {
                    continue;
                }

                if (binding.Arrival == ActorArrival.Teleport)
                {
                    actor.ScriptedTeleport(binding.StartMark.position);
                }
                else
                {
                    actor.ScriptedWalkTo(binding.StartMark.position, binding.ArrivalSpeedScale);
                }
            }
        }

        private void TickSetup(float deltaTime)
        {
            timer += deltaTime;

            if (!actorsArrived)
            {
                bool allArrived = true;
                foreach (IScriptedCharacter actor in resolved)
                {
                    if (CutsceneContext.IsAlive(actor) && actor.IsScriptedMoving)
                    {
                        allArrived = false;
                    }
                }

                if (!allArrived && timer < setupTimeout)
                {
                    return;
                }

                if (!allArrived)
                {
                    PlaceStragglersOnMarks();
                }

                FaceActorsOnMarks();
                actorsArrived = true;
                timer = 0f;
            }

            if (timer >= setupHold)
            {
                phase = Phase.Playing;
                CurrentSceneIndex = -1;
                StartNextScene();
            }
        }

        private void PlaceStragglersOnMarks()
        {
            for (int i = 0; i < actors.Length; i++)
            {
                IScriptedCharacter actor = resolved[i];
                if (CutsceneContext.IsAlive(actor) && actor.IsScriptedMoving && actors[i].StartMark != null)
                {
                    actor.ScriptedStop();
                    actor.ScriptedTeleport(actors[i].StartMark.position);
                }
            }
        }

        private void FaceActorsOnMarks()
        {
            for (int i = 0; i < actors.Length; i++)
            {
                IScriptedCharacter actor = resolved[i];
                if (!CutsceneContext.IsAlive(actor))
                {
                    continue;
                }

                switch (actors[i].StartFacing)
                {
                    case CutsceneFacing.Left:
                        actor.ScriptedFace(-1);
                        break;
                    case CutsceneFacing.Right:
                        actor.ScriptedFace(1);
                        break;
                }
            }
        }

        private void TickScenes(float deltaTime)
        {
            CutsceneScene scene = CurrentSceneIndex < scenes.Length ? scenes[CurrentSceneIndex] : null;
            if (scene != null && !scene.IsFinished)
            {
                scene.Tick(deltaTime);
                if (!scene.IsFinished)
                {
                    return;
                }
            }

            StartNextScene();
        }

        private void StartNextScene()
        {
            // Skips empty slots and scenes that finish straight away.
            while (++CurrentSceneIndex < scenes.Length)
            {
                CutsceneScene scene = scenes[CurrentSceneIndex];
                if (scene == null)
                {
                    continue;
                }

                scene.Play(context);
                if (!scene.IsFinished)
                {
                    return;
                }
            }

            Finish();
        }

        private void Finish()
        {
            phase = Phase.Completed;

            for (int i = 0; i < actors.Length; i++)
            {
                IScriptedCharacter actor = resolved[i];
                if (CutsceneContext.IsAlive(actor))
                {
                    ReleaseActor(actor, actors[i].OnEnd);
                }
            }

            resolved.Clear();
            if (services.Letterbox != null)
            {
                services.Letterbox.Hide();
            }

            ReleaseArea(services);
            RaiseCompleted();
        }

        private static void ReleaseActor(IScriptedCharacter actor, ActorEndBehavior behavior)
        {
            switch (behavior)
            {
                case ActorEndBehavior.ReturnToGameplay:
                    actor.EndScripted();
                    break;
                case ActorEndBehavior.Despawn:
                    if (actor is EnemyController enemy)
                    {
                        enemy.Despawn();
                    }
                    else if (actor is MonoBehaviour behaviour)
                    {
                        behaviour.gameObject.SetActive(false);
                    }

                    break;
                case ActorEndBehavior.StayIdle:
                    actor.ScriptedStop();
                    break;
            }
        }

        /// <summary>Start mark position of the actor with the given id.</summary>
        public bool TryGetStartPosition(string actorId, out Vector3 position)
        {
            foreach (CutsceneActorBinding binding in actors)
            {
                if (binding != null && binding.Id == actorId && binding.StartMark != null)
                {
                    position = binding.StartMark.position;
                    return true;
                }
            }

            position = Vector3.zero;
            return false;
        }

        /// <summary>Gizmo color used for an actor (by its order in the cutscene's actor list).</summary>
        public static Color GetActorColor(Cutscene cutscene, string actorId)
        {
            int index = 0;
            if (cutscene != null)
            {
                for (int i = 0; i < cutscene.actors.Length; i++)
                {
                    if (cutscene.actors[i] != null && cutscene.actors[i].Id == actorId)
                    {
                        index = i;
                        break;
                    }
                }
            }

            return ActorColors[index % ActorColors.Length];
        }

        private void OnDrawGizmos()
        {
            DrawAreaGizmos(IsCompleted ? new Color(0.3f, 1f, 0.4f, 0.4f) : new Color(0.2f, 0.9f, 1f, 0.6f),
                new Color(1f, 0.3f, 0.9f, 0.9f));

            foreach (CutsceneActorBinding binding in actors)
            {
                if (binding == null)
                {
                    continue;
                }

                Color color = GetActorColor(this, binding.Id);
                Gizmos.color = color;

                if (binding.SpawnPoint != null && binding.StartMark != null)
                {
                    Gizmos.DrawWireCube(binding.SpawnPoint.position, Vector3.one * 0.25f);
                    Gizmos.DrawLine(binding.SpawnPoint.position, binding.StartMark.position);
                }

                if (binding.StartMark == null)
                {
                    continue;
                }

                Vector3 mark = binding.StartMark.position;
                Gizmos.DrawWireSphere(mark, MarkGizmoRadius);
                int facing = binding.StartFacing == CutsceneFacing.Left ? -1 : binding.StartFacing == CutsceneFacing.Right ? 1 : 0;
                if (facing != 0)
                {
                    Vector3 tip = mark + new Vector3(facing * 0.7f, 0f, 0f);
                    Gizmos.DrawLine(mark, tip);
                    Gizmos.DrawLine(tip, tip + new Vector3(-facing * 0.2f, 0f, 0.15f));
                    Gizmos.DrawLine(tip, tip + new Vector3(-facing * 0.2f, 0f, -0.15f));
                }

#if UNITY_EDITOR
                GUIStyle style = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = color } };
                Handles.Label(mark + Vector3.up * 2.2f, binding.Id, style);
#endif
            }
        }
    }
}
