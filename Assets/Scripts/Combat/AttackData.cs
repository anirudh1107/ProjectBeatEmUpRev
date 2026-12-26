using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Tunable data for one attack: damage, knockback, which animator state plays it and
    /// where its hitbox sits. The hitbox is only live between the clip's HitboxOn / HitboxOff events.
    /// </summary>
    [CreateAssetMenu(fileName = "AttackData", menuName = "Combat/Attack Data")]
    public class AttackData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Punch or kick. Kicks hit a crouching player (low) and deal extra damage to them; punches and "
            + "thrown objects pass over a crouch because their hitboxes are high.")]
        [SerializeField] private AttackType type = AttackType.Punch;
        [SerializeField] private AttackStrength strength = AttackStrength.Light;

        [Header("Damage")]
        [SerializeField, Min(0f)] private float damage = 5f;

        [Tooltip("How long the target is stunned by a normal (non-knockout) hit, in seconds.")]
        [SerializeField, Min(0f)] private float hitStunDuration = 0.35f;

        [Header("Knockback")]
        [Tooltip("Distance the target is pushed along X.")]
        [SerializeField, Min(0f)] private float knockbackDistance = 0.3f;

        [Tooltip("Peak height of the launch arc. Only used by knockout attacks.")]
        [SerializeField, Min(0f)] private float launchHeight;

        [Header("Animation")]
        [Tooltip("Name of the animator state that plays this attack.")]
        [SerializeField] private string animatorStateName = "PunchLight";

        [Tooltip("Playback speed of the attack clip.")]
        [SerializeField, Min(0.05f)] private float animationSpeed = 1f;

        [Tooltip("Distance the attacker steps forward when the attack starts.")]
        [SerializeField, Min(0f)] private float lungeDistance = 0.15f;

        [Header("Hitbox (local space of the attacker's root)")]
        [SerializeField] private Vector3 hitboxOffset = new Vector3(0f, 1.3f, 0.7f);
        [SerializeField] private Vector3 hitboxSize = new Vector3(0.6f, 0.5f, 0.7f);

        [Tooltip("Max Z (depth) difference for this attack to land. 0 uses the hitbox's own lane tolerance.")]
        [SerializeField, Min(0f)] private float laneReach;

        public AttackType Type => type;

        /// <summary>True for kicks: low attacks that hit a crouching player for extra damage.</summary>
        public bool IsKick => type == AttackType.Kick;

        public AttackStrength Strength => strength;

        public float Damage => damage;

        public float HitStunDuration => hitStunDuration;

        public float KnockbackDistance => knockbackDistance;

        public float LaunchHeight => launchHeight;

        public string AnimatorStateName => animatorStateName;

        public int AnimatorStateHash { get; private set; }

        public float AnimationSpeed => animationSpeed;

        public float LungeDistance => lungeDistance;

        public Vector3 HitboxOffset => hitboxOffset;

        public Vector3 HitboxSize => hitboxSize;

        /// <summary>Lane tolerance override for wide attacks; 0 means the hitbox's default.</summary>
        public float LaneReach => laneReach;

        private void OnEnable()
        {
            CacheHash();
        }

        private void OnValidate()
        {
            CacheHash();
        }

        private void CacheHash()
        {
            AnimatorStateHash = Animator.StringToHash(animatorStateName);
        }
    }
}
