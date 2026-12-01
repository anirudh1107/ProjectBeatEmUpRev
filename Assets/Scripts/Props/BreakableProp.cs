using Collectables;
using Combat;
using Core;
using UnityEngine;
using UnityEngine.Events;

namespace Props
{
    /// <summary>
    /// A prop the player can punch and kick until it breaks, such as a cardboard box. Each hit wobbles it and
    /// throws off chips; when its health runs out it bursts, spawns its optional drop and is removed.
    /// Launched enemies that crash into it smash it too. Hits on it don't count for score or combos.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class BreakableProp : MonoBehaviour, IDamageable, IImpactReceiver
    {
        [Header("References")]
        [Tooltip("Visual feedback on the model child.")]
        [SerializeField] private PropWobble wobble;

        [Tooltip("Collider that blocks characters while the prop stands.")]
        [SerializeField] private Collider solidCollider;

        [Tooltip("Hurtbox the player's attacks hit. Found in children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;

        [Header("Effects")]
        [Tooltip("Small effect played on each hit.")]
        [SerializeField] private ParticleSystem hitEffectPrefab;

        [Tooltip("Effect played when the prop breaks.")]
        [SerializeField] private ParticleSystem breakEffectPrefab;

        [Tooltip("Height of the effects above the prop's base. Effects with a floor collision plane expect 0.")]
        [SerializeField] private float effectHeight;

        [Header("Breaking")]
        [Tooltip("Damage taken when a launched body crashes into it. High enough to break it means bodies smash it.")]
        [SerializeField, Min(0f)] private float bodyImpactDamage = 999f;

        [Tooltip("Optional collectable dropped when the prop breaks (e.g. health).")]
        [SerializeField] private Collectable dropPrefab;

        /// <summary>Raised once, when the prop breaks.</summary>
        public event UnityAction<BreakableProp> Broken;

        public Health Health { get; private set; }

        public bool IsBroken { get; private set; }

        private int lastHitDirection = 1;

        private void Awake()
        {
            Health = GetComponent<Health>();

            if (hurtbox == null)
            {
                hurtbox = GetComponentInChildren<Hurtbox>();
            }
        }

        public HitResult ReceiveHit(in HitInfo hit)
        {
            if (IsBroken)
            {
                return HitResult.Ignored;
            }

            TakeDamage(hit.Damage, hit.KnockbackDirection, hit.IsKnockout ? 1.5f : 1f);
            return HitResult.PropHit;
        }

        public ImpactResponse ReceiveBodyImpact(in BodyImpact impact)
        {
            if (!IsBroken)
            {
                float direction = Mathf.Sign(impact.Velocity.x);
                TakeDamage(bodyImpactDamage, direction, 1.5f);
            }

            return ImpactResponse.None;
        }

        private void TakeDamage(float damage, float direction, float intensity)
        {
            lastHitDirection = direction >= 0f ? 1 : -1;
            Health.TakeDamage(damage);

            if (Health.IsDead)
            {
                Break();
                return;
            }

            if (wobble != null)
            {
                wobble.Play(direction, intensity);
            }

            EffectSpawner.Spawn(hitEffectPrefab, EffectPosition);
        }

        private Vector3 EffectPosition => transform.position + Vector3.up * effectHeight;

        private void Break()
        {
            if (IsBroken)
            {
                return;
            }

            IsBroken = true;

            if (solidCollider != null)
            {
                solidCollider.enabled = false;
            }

            if (hurtbox != null)
            {
                hurtbox.gameObject.SetActive(false);
            }

            EffectSpawner.Spawn(breakEffectPrefab, EffectPosition);

            if (dropPrefab != null)
            {
                // Hops out the way the hit pushed, like the debris.
                Collectable drop = Instantiate(dropPrefab, transform.position, Quaternion.identity);
                drop.Drop(transform.position, lastHitDirection);
            }

            Broken?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
