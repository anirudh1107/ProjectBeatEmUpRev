using UnityEngine;

namespace Combat
{
    /// <summary>Something a knocked-back body can crash into, such as a prop.</summary>
    public interface IImpactReceiver
    {
        /// <summary>Handles a body flying into this object and says how the body should react.</summary>
        ImpactResponse ReceiveBodyImpact(in BodyImpact impact);
    }

    /// <summary>A knocked-back body touching an <see cref="IImpactReceiver"/>.</summary>
    public readonly struct BodyImpact
    {
        public BodyImpact(Transform body, Vector3 velocity, Vector3 point)
        {
            Body = body;
            Velocity = velocity;
            Point = point;
        }

        /// <summary>Root transform of the flying character.</summary>
        public Transform Body { get; }

        /// <summary>The body's velocity at the moment of impact.</summary>
        public Vector3 Velocity { get; }

        /// <summary>Approximate contact point, for effects.</summary>
        public Vector3 Point { get; }
    }

    /// <summary>How a body reacts to an impact.</summary>
    public readonly struct ImpactResponse
    {
        private ImpactResponse(bool bounce, float bounceDamage)
        {
            Bounce = bounce;
            BounceDamage = bounceDamage;
        }

        /// <summary>The body keeps flying unchanged.</summary>
        public static ImpactResponse None => new ImpactResponse(false, 0f);

        /// <summary>True if the body is knocked back away from the object.</summary>
        public bool Bounce { get; }

        /// <summary>Damage dealt to the body by the bounce (never fatal).</summary>
        public float BounceDamage { get; }

        /// <summary>The body bounces away from the object and takes <paramref name="damage"/>.</summary>
        public static ImpactResponse BounceOff(float damage) => new ImpactResponse(true, damage);
    }
}
