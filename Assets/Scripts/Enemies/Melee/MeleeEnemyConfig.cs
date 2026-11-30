using Combat;
using UnityEngine;

namespace Enemies.Melee
{
    /// <summary>Tunable values for the melee brawler: approach, combos, warning time and daze.</summary>
    [CreateAssetMenu(fileName = "MeleeEnemyConfig", menuName = "Enemies/Melee Enemy Config")]
    public class MeleeEnemyConfig : EnemyConfig
    {
        [Header("Approach")]
        [Tooltip("X distance from the player at which the enemy stops to attack.")]
        [SerializeField, Min(0f)] private float attackRange = 1.15f;

        [Tooltip("Max Z (lane) difference from the player before attacking.")]
        [SerializeField, Min(0f)] private float laneTolerance = 0.25f;

        [Tooltip("Random pause once in range before deciding to attack, in seconds.")]
        [SerializeField] private Vector2 thinkPause = new Vector2(0.3f, 0.9f);

        [Tooltip("Minimum time between the end of one combo and the start of the next, in seconds.")]
        [SerializeField, Min(0f)] private float attackCooldown = 1.2f;

        [Header("Combos")]
        [Tooltip("Three hits; the last should be a knockout.")]
        [SerializeField] private AttackData[] punchCombo = new AttackData[3];

        [Tooltip("Two hits; the last should be a knockout.")]
        [SerializeField] private AttackData[] kickCombo = new AttackData[2];

        [Tooltip("Chance of picking the punch combo over the kick combo.")]
        [SerializeField, Range(0f, 1f)] private float punchComboChance = 0.5f;

        [Tooltip("Playback speed of the attack clips.")]
        [SerializeField, Min(0.05f)] private float attackSpeed = 0.9f;

        [Tooltip("Extra pause between combo hits, in seconds.")]
        [SerializeField, Min(0f)] private float hitPause = 0.12f;

        [Header("Warning")]
        [Tooltip("How long the warning shows before the first hit, in seconds.")]
        [SerializeField, Min(0f)] private float telegraphDuration = 0.6f;

        [Tooltip("How long the warning flashes before each follow-up hit, in seconds.")]
        [SerializeField, Min(0f)] private float followUpAlertDuration = 0.3f;

        [Header("Daze")]
        [Tooltip("How long the enemy stays dazed after a perfect defend, in seconds.")]
        [SerializeField, Min(0f)] private float dazeDuration = 2f;

        public float AttackRange => attackRange;

        public float LaneTolerance => laneTolerance;

        public float AttackCooldown => attackCooldown;

        public float AttackSpeed => attackSpeed;

        public float HitPause => hitPause;

        public float TelegraphDuration => telegraphDuration;

        public float FollowUpAlertDuration => followUpAlertDuration;

        public float DazeDuration => dazeDuration;

        public float RandomThinkPause() => Random.Range(Mathf.Min(thinkPause.x, thinkPause.y), Mathf.Max(thinkPause.x, thinkPause.y));

        /// <summary>Picks the punch or kick combo at random.</summary>
        public AttackData[] PickCombo()
        {
            return Random.value < punchComboChance ? punchCombo : kickCombo;
        }
    }
}
