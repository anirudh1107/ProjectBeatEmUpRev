using Collectables;
using UnityEngine;

namespace Enemies
{
    /// <summary>Tunable values shared by every enemy type: movement and hit reactions.</summary>
    public abstract class EnemyConfig : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name shown in the UI (e.g. on the boss health bar).")]
        [SerializeField] private string displayName = "Thug";

        [Tooltip("Bosses show a health bar at the top of the screen while alive.")]
        [SerializeField] private bool isBoss;

        [Tooltip("While attacking, light and medium hits deal damage but don't interrupt. Knockout and fatal hits still do.")]
        [SerializeField] private bool superArmor;

        [Header("Reward")]
        [Tooltip("Points the player earns for the hit that defeats this enemy (on top of the damage points).")]
        [SerializeField, Min(0)] private int scoreValue = 100;

        [Header("Drops")]
        [Tooltip("Collectable dropped where the body comes to rest when this enemy dies.")]
        [SerializeField] private DropTable drops = new DropTable();

        [Header("Movement")]
        [Tooltip("Walk speed along the stage (X), in units per second.")]
        [SerializeField, Min(0f)] private float horizontalSpeed = 2.2f;

        [Tooltip("Walk speed into / out of the floor (Z), in units per second.")]
        [SerializeField, Min(0f)] private float depthSpeed = 1.5f;

        [Tooltip("Distance from the goal at which the enemy slows down and stops.")]
        [SerializeField, Min(0.01f)] private float arriveDistance = 0.3f;

        [Header("Spacing")]
        [Tooltip("Enemies closer than this push apart (characters don't collide with each other).")]
        [SerializeField, Min(0f)] private float separationRadius = 1.1f;

        [Tooltip("How hard enemies push apart, as a share of walk speed.")]
        [SerializeField, Min(0f)] private float separationStrength = 1f;

        [Header("Hit reactions")]
        [Tooltip("Time the knockback slide of a normal hit takes, in seconds.")]
        [SerializeField, Min(0.01f)] private float hurtSlideDuration = 0.15f;

        [SerializeField, Min(0.1f)] private float gravity = 25f;

        [Tooltip("Minimum launch height for knockout or fatal hits.")]
        [SerializeField, Min(0f)] private float minimumLaunchHeight = 0.3f;

        [Tooltip("Time spent lying down after being knocked down, in seconds.")]
        [SerializeField, Min(0f)] private float downDuration = 1.1f;

        [SerializeField, Min(0f)] private float getUpDuration = 0.5f;

        [Header("Bounces")]
        [Tooltip("Layers holding prop triggers (knockback zones, breakable hurtboxes) a launched body can crash into.")]
        [SerializeField] private LayerMask impactLayers;

        [Tooltip("Share of the horizontal speed kept after bouncing off a prop or the screen edge.")]
        [SerializeField, Range(0f, 1f)] private float bounceRestitution = 0.75f;

        [Tooltip("Lowest horizontal speed after a bounce, in units per second.")]
        [SerializeField, Min(0f)] private float minBounceSpeed = 3f;

        [Tooltip("How high a bounce pops the body back up.")]
        [SerializeField, Min(0f)] private float bounceLiftHeight = 0.6f;

        [Tooltip("Bounces per launch that pop the body up. Later bounces only turn it around.")]
        [SerializeField, Min(0)] private int maxBounces = 3;

        [Tooltip("Damage taken from bouncing off a screen edge. Bounce damage never kills.")]
        [SerializeField, Min(0f)] private float screenEdgeBounceDamage = 4f;

        [Header("Death")]
        [Tooltip("Time the body stays before it disappears, in seconds.")]
        [SerializeField, Min(0f)] private float corpseDuration = 1.5f;

        [Tooltip("The body blinks during this last part of the corpse time, in seconds.")]
        [SerializeField, Min(0f)] private float blinkDuration = 0.6f;

        public string DisplayName => displayName;

        public bool IsBoss => isBoss;

        public bool SuperArmor => superArmor;

        public int ScoreValue => scoreValue;

        public DropTable Drops => drops;

        public float HorizontalSpeed => horizontalSpeed;

        public float DepthSpeed => depthSpeed;

        public float ArriveDistance => arriveDistance;

        public float SeparationRadius => separationRadius;

        public float SeparationStrength => separationStrength;

        public float HurtSlideDuration => hurtSlideDuration;

        public float Gravity => gravity;

        public float MinimumLaunchHeight => minimumLaunchHeight;

        public float DownDuration => downDuration;

        public float GetUpDuration => getUpDuration;

        public LayerMask ImpactLayers => impactLayers;

        public float BounceRestitution => bounceRestitution;

        public float MinBounceSpeed => minBounceSpeed;

        public float BounceLiftHeight => bounceLiftHeight;

        public int MaxBounces => maxBounces;

        public float ScreenEdgeBounceDamage => screenEdgeBounceDamage;

        public float CorpseDuration => corpseDuration;

        public float BlinkDuration => blinkDuration;
    }
}
