using Combat;
using UnityEngine;
using UnityEngine.Events;

namespace Player.Combat
{
    /// <summary>
    /// Counts the hits the player lands in a row without taking a full hit (the HUD combo counter).
    /// Not to be confused with <see cref="ComboTracker"/>, which picks the next attack of a combo route.
    /// Blocks, perfect defends and dodges don't break the count.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class HitComboCounter : MonoBehaviour
    {
        /// <summary>Number of hits landed since the player was last hit.</summary>
        public int Count { get; private set; }

        /// <summary>Raised with the new count after each landed hit.</summary>
        public event UnityAction<int> CountIncreased;

        /// <summary>Raised when a running combo is lost because the player got hit.</summary>
        public event UnityAction ComboBroken;

        private PlayerController player;
        private Hitbox hitbox;

        private void Awake()
        {
            // Fetched directly: PlayerController.Awake may not have run yet when this component is enabled.
            player = GetComponent<PlayerController>();
            hitbox = GetComponent<Hitbox>();
        }

        private void OnEnable()
        {
            hitbox.TargetHit += OnTargetHit;
            player.HitTaken += OnHitTaken;
        }

        private void OnDisable()
        {
            hitbox.TargetHit -= OnTargetHit;
            player.HitTaken -= OnHitTaken;
        }

        /// <summary>Clears the count. Raises <see cref="ComboBroken"/> if a combo was running.</summary>
        public void ResetCount()
        {
            bool hadCombo = Count > 0;
            Count = 0;
            if (hadCombo)
            {
                ComboBroken?.Invoke();
            }
        }

        private void OnTargetHit(IDamageable target, HitResult result)
        {
            if (result != HitResult.Hit)
            {
                return;
            }

            Count++;
            CountIncreased?.Invoke(Count);
        }

        private void OnHitTaken(HitInfo hit)
        {
            ResetCount();
        }
    }
}
