using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Trigger collider that hitboxes look for. Put it on the Hurtbox layer; it forwards hits
    /// to the <see cref="IDamageable"/> on its parents.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour
    {
        [Tooltip("Root transform of the owner. Its Z is the lane used for lane checks. Defaults to the IDamageable's transform.")]
        [SerializeField] private Transform ownerRoot;

        [Tooltip("Extra lane tolerance for deep objects: about half their Z depth. 0 for characters.")]
        [SerializeField, Min(0f)] private float laneHalfDepth;

        public IDamageable Owner { get; private set; }

        public Transform OwnerRoot => ownerRoot;

        /// <summary>Added to the attacker's lane tolerance, so a deep object can be hit along its whole depth.</summary>
        public float LaneHalfDepth => laneHalfDepth;

        /// <summary>The owner's depth on the stage (Z), used to check that attacker and target share a lane.</summary>
        public float LanePosition => ownerRoot.position.z;

        private void Awake()
        {
            Owner = GetComponentInParent<IDamageable>();

            if (ownerRoot == null)
            {
                ownerRoot = Owner is Component component ? component.transform : transform;
            }

            GetComponent<Collider>().isTrigger = true;
        }
    }
}
