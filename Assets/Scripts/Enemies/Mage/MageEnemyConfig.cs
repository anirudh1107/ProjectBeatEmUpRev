using Enemies.Feedback;
using UnityEngine;

namespace Enemies.Mage
{
    /// <summary>Tunable values for the mage: keeping away from the player, casting and the shield it gives allies.</summary>
    [CreateAssetMenu(fileName = "MageEnemyConfig", menuName = "Enemies/Mage Enemy Config")]
    public class MageEnemyConfig : EnemyConfig
    {
        [Header("Positioning")]
        [Tooltip("The mage backs away when the player gets closer than this on X.")]
        [SerializeField, Min(0f)] private float fleeDistance = 3f;

        [Tooltip("How far behind its shielded ally (on the side away from the player) the mage stands.")]
        [SerializeField, Min(0f)] private float wardOffset = 2.2f;

        [Tooltip("The mage stays at least this far inside the screen edge.")]
        [SerializeField, Min(0f)] private float screenMargin = 1f;

        [Tooltip("Depth (Z) range of the walkable floor the mage keeps to.")]
        [SerializeField] private Vector2 floorDepthRange = new Vector2(0.5f, 6f);

        [Header("Cast")]
        [Tooltip("Max distance to an ally for the mage to start shielding it.")]
        [SerializeField, Min(0f)] private float castRange = 6f;

        [Tooltip("How long the cast takes; hitting the mage during it cancels the shield, in seconds.")]
        [SerializeField, Min(0f)] private float castDuration = 1.2f;

        [Tooltip("Time after a cancelled cast or a lost ally before the mage casts again, in seconds.")]
        [SerializeField, Min(0f)] private float recastDelay = 1.5f;

        [Header("Shield")]
        [Tooltip("Bubble put around the shielded ally.")]
        [SerializeField] private ShieldBubble shieldPrefab;

        [Tooltip("Effect played at the mage's hands while casting.")]
        [SerializeField] private ParticleSystem castEffectPrefab;

        public float FleeDistance => fleeDistance;

        public float WardOffset => wardOffset;

        public float ScreenMargin => screenMargin;

        public Vector2 FloorDepthRange => floorDepthRange;

        public float CastRange => castRange;

        public float CastDuration => castDuration;

        public float RecastDelay => recastDelay;

        public ShieldBubble ShieldPrefab => shieldPrefab;

        public ParticleSystem CastEffectPrefab => castEffectPrefab;
    }
}
