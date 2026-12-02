using UnityEngine;
using UnityEngine.Events;

namespace Level
{
    /// <summary>
    /// One step of the level's ordered sequence (an <see cref="Encounter"/>, a cutscene...). The
    /// <see cref="LevelDirector"/> begins it when the player reaches its trigger X, and moves on to the next step
    /// once it raises <see cref="Completed"/>. While it runs, a step usually fences the player and camera inside its
    /// bounds (<see cref="LockArea"/>).
    /// </summary>
    public abstract class LevelStep : MonoBehaviour
    {
        private const float DefaultHalfWidth = 9f;
        private const float DefaultDepth = 7f;

        [Tooltip("The step starts when the player reaches this X position.")]
        [SerializeField] private Transform trigger;

        [Tooltip("Area the player and camera are kept inside while the step runs. Only its X extents are used.")]
        [SerializeField] private BoxCollider bounds;

        /// <summary>Raised once when the step is finished and the level can move on.</summary>
        public event UnityAction<LevelStep> Completed;

        /// <summary>True while the step is running.</summary>
        public abstract bool IsActive { get; }

        /// <summary>True once the step has finished.</summary>
        public abstract bool IsCompleted { get; }

        /// <summary>Whether the director shows its "GO" message after this step (fights do, cutscenes don't).</summary>
        public virtual bool ShowsGoMessage => true;

        public float TriggerX => trigger != null ? trigger.position.x : transform.position.x;

        /// <summary>X range of the bounds (min, max).</summary>
        public Vector2 BoundsX
        {
            get
            {
                if (bounds == null)
                {
                    return new Vector2(transform.position.x - DefaultHalfWidth, transform.position.x + DefaultHalfWidth);
                }

                Bounds world = bounds.bounds;
                return new Vector2(world.min.x, world.max.x);
            }
        }

        /// <summary>Depth (Z) of the middle of the bounds.</summary>
        protected float BoundsCenterZ => bounds != null ? bounds.bounds.center.z : transform.position.z;

        /// <summary>Depth (Z) size of the bounds.</summary>
        protected float BoundsDepth => bounds != null ? bounds.bounds.size.z : DefaultDepth;

        protected virtual void Awake()
        {
            if (bounds != null)
            {
                bounds.isTrigger = true;
            }
        }

        /// <summary>Starts the step. Called by the <see cref="LevelDirector"/>.</summary>
        public abstract void Begin(LevelServices levelServices);

        /// <summary>Fences the player into the bounds and locks the camera to them.</summary>
        protected void LockArea(LevelServices services)
        {
            Vector2 range = BoundsX;
            float margin = services.Player.BodyRadius;
            services.Player.SetHorizontalLimits(range.x + margin, range.y - margin);
            if (services.CameraLock != null)
            {
                services.CameraLock.Lock(range.x, range.y);
            }
        }

        /// <summary>Frees the player and camera again.</summary>
        protected void ReleaseArea(LevelServices services)
        {
            services.Player.ClearHorizontalLimits();
            if (services.CameraLock != null)
            {
                services.CameraLock.Unlock();
            }
        }

        protected void RaiseCompleted()
        {
            Completed?.Invoke(this);
        }

        /// <summary>Draws the bounds box and the trigger line.</summary>
        protected void DrawAreaGizmos(Color boundsColor, Color triggerColor)
        {
            Vector2 range = BoundsX;
            float z = BoundsCenterZ;
            float depth = BoundsDepth;

            Gizmos.color = boundsColor;
            Gizmos.DrawWireCube(new Vector3((range.x + range.y) * 0.5f, 1f, z), new Vector3(range.y - range.x, 2f, depth));

            Gizmos.color = triggerColor;
            float triggerX = TriggerX;
            Gizmos.DrawLine(new Vector3(triggerX, 0f, z - depth * 0.5f), new Vector3(triggerX, 0f, z + depth * 0.5f));
            Gizmos.DrawLine(new Vector3(triggerX, 0f, z), new Vector3(triggerX, 2.5f, z));
        }
    }
}
