using Combat;
using Core;
using UnityEngine;

namespace Props
{
    /// <summary>
    /// A sturdy prop, such as a metal barrel. Punches and kicks don't affect it (it has no hurtbox), but a launched
    /// enemy that falls on or flies into its impact zone is knocked back the opposite way and takes some damage.
    /// The impact zone is a trigger child on the Props layer, taller than the prop so a high arc still catches it.
    /// </summary>
    public class KnockbackProp : MonoBehaviour, IImpactReceiver
    {
        [Tooltip("Damage a body takes when it bounces off this prop. Bounce damage never kills.")]
        [SerializeField, Min(0f)] private float bounceDamage = 8f;

        [Tooltip("Visual feedback on the model child.")]
        [SerializeField] private PropWobble wobble;

        [Tooltip("Effect played at the contact point.")]
        [SerializeField] private ParticleSystem impactEffectPrefab;

        public float BounceDamage => bounceDamage;

        /// <summary>Number of bodies that have bounced off this prop.</summary>
        public int ImpactCount { get; private set; }

        public ImpactResponse ReceiveBodyImpact(in BodyImpact impact)
        {
            ImpactCount++;

            if (wobble != null)
            {
                float push = impact.Body.position.x < transform.position.x ? 1f : -1f;
                wobble.Play(push, 1.3f);
            }

            EffectSpawner.Spawn(impactEffectPrefab, impact.Point);
            return ImpactResponse.BounceOff(bounceDamage);
        }
    }
}
