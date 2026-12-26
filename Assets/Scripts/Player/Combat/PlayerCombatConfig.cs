using Combat;
using UnityEngine;

namespace Player.Combat
{
    /// <summary>All tunable values for the player's combat: attacks, combo routes, specials, defend and dodge.</summary>
    [CreateAssetMenu(fileName = "PlayerCombatConfig", menuName = "Combat/Player Combat Config")]
    public class PlayerCombatConfig : ScriptableObject
    {
        [Header("Punch attacks")]
        [SerializeField] private AttackData punchLight;
        [SerializeField] private AttackData punchMedium;
        [SerializeField] private AttackData punchKnockout;

        [Header("Kick attacks")]
        [SerializeField] private AttackData kickLight;
        [SerializeField] private AttackData kickMedium;
        [SerializeField] private AttackData kickKnockout;

        [Header("Combo")]
        [Tooltip("Allowed 3-hit sequences. A press that doesn't continue any route restarts the combo.")]
        [SerializeField] private ComboRoute[] comboRoutes =
        {
            new ComboRoute(AttackType.Punch, AttackType.Punch, AttackType.Punch),
            new ComboRoute(AttackType.Punch, AttackType.Punch, AttackType.Kick),
            new ComboRoute(AttackType.Punch, AttackType.Kick, AttackType.Kick),
            new ComboRoute(AttackType.Kick, AttackType.Kick, AttackType.Kick),
            new ComboRoute(AttackType.Kick, AttackType.Kick, AttackType.Punch),
            new ComboRoute(AttackType.Kick, AttackType.Punch, AttackType.Punch)
        };

        [Tooltip("Time after an attack ends during which the next press still continues the combo, in seconds.")]
        [SerializeField, Min(0f)] private float comboResetTime = 0.35f;

        [Tooltip("On: guard or dodge pressed during a light or medium attack takes effect at once, or as soon as the "
            + "hitbox switches off if it is live. Off: it waits for the attack's combo window. Knockout finishers "
            + "and specials stay committed either way.")]
        [SerializeField] private bool earlyGuardDodgeCancel = true;

        [Header("Special")]
        [Tooltip("Special pressed with no left/right held: hits every enemy around the player.")]
        [SerializeField] private AttackData specialArea;

        [Tooltip("Special pressed while holding forward or back: one heavy punch that throws the enemy far.")]
        [SerializeField] private AttackData specialPunch;

        [Tooltip("Special meter points each special costs.")]
        [SerializeField, Min(0f)] private float specialCost = 40f;

        [Tooltip("Effect played at the player's feet when the area special hits.")]
        [SerializeField] private ParticleSystem specialAreaEffectPrefab;

        [Tooltip("Effect played at the fist when the punch special hits.")]
        [SerializeField] private ParticleSystem specialPunchEffectPrefab;

        [Header("Defend")]
        [Tooltip("A hit landing within this time after pressing defend is a perfect defend, in seconds.")]
        [SerializeField, Min(0f)] private float perfectDefendWindow = 0.25f;

        [Tooltip("Fraction of damage taken while guarding normally.")]
        [SerializeField, Range(0f, 1f)] private float blockDamageMultiplier = 0.25f;

        [Tooltip("Distance the player slides back when a hit is blocked.")]
        [SerializeField, Min(0f)] private float blockPushback = 0.15f;

        [Tooltip("The guard stays up at least this long, even if defend is released sooner, in seconds.")]
        [SerializeField, Min(0f)] private float minimumGuardTime = 0.15f;

        [Header("Crouch")]
        [Tooltip("On: the South button crouches (hold) instead of dodging. Off: it dodges, as before.")]
        [SerializeField] private bool crouchReplacesDodge = true;

        [Tooltip("Height of the top of the player's hurtbox while crouching, in meters. Punches and thrown bottles "
            + "start higher than this, so they miss; kicks start lower, so they hit.")]
        [SerializeField, Min(0.1f)] private float crouchHurtboxTop = 0.75f;

        [Tooltip("Damage multiplier for kicks that hit a crouching player.")]
        [SerializeField, Min(0f)] private float crouchKickDamageMultiplier = 2f;

        [Header("Dodge")]
        [SerializeField, Min(0f)] private float dodgeDistance = 2.2f;
        [SerializeField, Min(0.05f)] private float dodgeDuration = 0.4f;

        [Tooltip("Time after a dodge before the next one, in seconds.")]
        [SerializeField, Min(0f)] private float dodgeCooldown = 0.25f;

        [Tooltip("Depth (Z) distance is scaled by this so lane dodges don't cross the whole floor.")]
        [SerializeField, Range(0f, 1f)] private float dodgeDepthScale = 0.6f;

        [Header("Getting hit")]
        [Tooltip("How long a knockout hit stuns the player, in seconds.")]
        [SerializeField, Min(0f)] private float knockoutStunDuration = 0.8f;

        public ComboRoute[] ComboRoutes => comboRoutes;

        public float ComboResetTime => comboResetTime;

        /// <summary>True when guard and dodge can cancel light and medium attacks before their combo window.</summary>
        public bool EarlyGuardDodgeCancel => earlyGuardDodgeCancel;

        public AttackData SpecialArea => specialArea;

        public AttackData SpecialPunch => specialPunch;

        public float SpecialCost => specialCost;

        public ParticleSystem SpecialAreaEffectPrefab => specialAreaEffectPrefab;

        public ParticleSystem SpecialPunchEffectPrefab => specialPunchEffectPrefab;

        public float PerfectDefendWindow => perfectDefendWindow;

        public float BlockDamageMultiplier => blockDamageMultiplier;

        public float BlockPushback => blockPushback;

        public float MinimumGuardTime => minimumGuardTime;

        public bool CrouchReplacesDodge => crouchReplacesDodge;

        public float CrouchHurtboxTop => crouchHurtboxTop;

        public float CrouchKickDamageMultiplier => crouchKickDamageMultiplier;

        public float DodgeDistance => dodgeDistance;

        public float DodgeDuration => dodgeDuration;

        public float DodgeCooldown => dodgeCooldown;

        public float DodgeDepthScale => dodgeDepthScale;

        public float KnockoutStunDuration => knockoutStunDuration;

        public AttackData GetAttack(AttackType type, AttackStrength strength)
        {
            return (type, strength) switch
            {
                (AttackType.Punch, AttackStrength.Light) => punchLight,
                (AttackType.Punch, AttackStrength.Medium) => punchMedium,
                (AttackType.Punch, AttackStrength.Knockout) => punchKnockout,
                (AttackType.Kick, AttackStrength.Light) => kickLight,
                (AttackType.Kick, AttackStrength.Medium) => kickMedium,
                _ => kickKnockout
            };
        }
    }
}
