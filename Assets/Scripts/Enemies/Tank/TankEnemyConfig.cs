using Combat;
using UnityEngine;

namespace Enemies.Tank
{
    /// <summary>Tunable values for the tank: lining up at a distance, the charge and its daze.</summary>
    [CreateAssetMenu(fileName = "TankEnemyConfig", menuName = "Enemies/Tank Enemy Config")]
    public class TankEnemyConfig : EnemyConfig
    {
        [Header("Positioning")]
        [Tooltip("X distance from the player the tank lines up at before charging.")]
        [SerializeField, Min(0f)] private float preferredDistance = 6f;

        [Tooltip("The tank won't start a charge closer than this on X.")]
        [SerializeField, Min(0f)] private float minChargeStartDistance = 3.5f;

        [Tooltip("The tank won't start a charge farther than this on X.")]
        [SerializeField, Min(0f)] private float maxChargeStartDistance = 8f;

        [Tooltip("Max Z (lane) difference from the player to start a charge.")]
        [SerializeField, Min(0f)] private float alignTolerance = 0.3f;

        [Tooltip("The tank stays at least this far inside the screen edge to start a charge.")]
        [SerializeField, Min(0f)] private float screenMargin = 1f;

        [Tooltip("Depth (Z) range of the walkable floor the tank keeps to.")]
        [SerializeField] private Vector2 floorDepthRange = new Vector2(0.5f, 6f);

        [Header("Charge")]
        [Tooltip("How long the tank braces (and shows the warning) before charging, in seconds.")]
        [SerializeField, Min(0f)] private float windUpDuration = 0.9f;

        [Tooltip("Charge speed along the lane, in units per second.")]
        [SerializeField, Min(0.1f)] private float chargeSpeed = 9f;

        [Tooltip("Distance after which a charge that hit nothing runs out.")]
        [SerializeField, Min(0f)] private float maxChargeDistance = 12f;

        [Tooltip("Time a charge takes to skid to a stop, in seconds.")]
        [SerializeField, Min(0.01f)] private float skidDuration = 0.3f;

        [Tooltip("Time the tank stands catching its breath after a charge, in seconds.")]
        [SerializeField, Min(0f)] private float recoverDuration = 0.8f;

        [Tooltip("Time after a charge before the next wind-up may start, in seconds.")]
        [SerializeField, Min(0f)] private float chargeCooldown = 3f;

        [Tooltip("The hit dealt to the player by the charge (use a knockout to knock them back).")]
        [SerializeField] private AttackData chargeAttack;

        [Tooltip("Length of the warning line shown along the lane during the wind-up.")]
        [SerializeField, Min(0f)] private float aimLineLength = 8f;

        [Tooltip("Height of the warning line.")]
        [SerializeField, Min(0f)] private float aimLineHeight = 1f;

        [Header("Daze")]
        [Tooltip("How long the tank is dazed after charging into a knockback prop or the edge of the zone, in seconds.")]
        [SerializeField, Min(0f)] private float wallDazeDuration = 2.5f;

        [Tooltip("How long the tank is dazed after the player perfectly defends its charge, in seconds.")]
        [SerializeField, Min(0f)] private float perfectDefendDazeDuration = 1.8f;

        [Tooltip("How long other enemies the charge runs through are dazed, in seconds (no damage; bosses are skipped).")]
        [SerializeField, Min(0f)] private float chargeStunDuration = 1.2f;

        public float PreferredDistance => preferredDistance;

        public float MinChargeStartDistance => minChargeStartDistance;

        public float MaxChargeStartDistance => maxChargeStartDistance;

        public float AlignTolerance => alignTolerance;

        public float ScreenMargin => screenMargin;

        public Vector2 FloorDepthRange => floorDepthRange;

        public float WindUpDuration => windUpDuration;

        public float ChargeSpeed => chargeSpeed;

        public float MaxChargeDistance => maxChargeDistance;

        public float SkidDuration => skidDuration;

        public float RecoverDuration => recoverDuration;

        public float ChargeCooldown => chargeCooldown;

        public AttackData ChargeAttack => chargeAttack;

        public float AimLineLength => aimLineLength;

        public float AimLineHeight => aimLineHeight;

        public float WallDazeDuration => wallDazeDuration;

        public float PerfectDefendDazeDuration => perfectDefendDazeDuration;

        public float ChargeStunDuration => chargeStunDuration;
    }
}
