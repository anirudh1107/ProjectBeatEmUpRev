using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Combat
{
    /// <summary>
    /// Attack hit detection. Animation events switch it on and off: while active it checks a box
    /// (taken from the current <see cref="AttackData"/>) for hurtboxes and hits each target at most once.
    /// A target is only hit when it stands in roughly the same lane (Z) as the attacker.
    /// Put it on the character's root so the box flips with the facing rotation.
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        private const int MaxOverlaps = 16;

        [Tooltip("Layers that hold hurtboxes.")]
        [SerializeField] private LayerMask hurtboxLayers = ~0;

        [Tooltip("Max Z (depth) difference between attacker and target for a hit to land.")]
        [SerializeField, Min(0f)] private float laneTolerance = 0.4f;

        public bool IsActive { get; private set; }

        public AttackData CurrentAttack { get; private set; }

        /// <summary>
        /// The character this hitbox belongs to; it is never hit by its own hitbox. Found on the parents by default;
        /// a detached hitbox such as a thrown projectile gets it from <see cref="SetOwner"/>.
        /// </summary>
        public IDamageable Owner => self;

        /// <summary>Raised for every target this hitbox reaches, with how the target resolved it.</summary>
        public event UnityAction<IDamageable, HitResult> TargetHit;

        private readonly Collider[] overlaps = new Collider[MaxOverlaps];
        private readonly HashSet<IDamageable> hitThisActivation = new HashSet<IDamageable>();
        private IDamageable self;

        private void Awake()
        {
            self = GetComponentInParent<IDamageable>();
        }

        /// <summary>Sets the character this hitbox belongs to (e.g. who threw a projectile). Null means no one.</summary>
        public void SetOwner(IDamageable owner)
        {
            self = owner;
        }

        public void Activate(AttackData attack)
        {
            if (attack == null)
            {
                return;
            }

            CurrentAttack = attack;
            IsActive = true;
            hitThisActivation.Clear();
            CheckOverlaps();
        }

        public void Deactivate()
        {
            IsActive = false;
            hitThisActivation.Clear();
        }

        private void Update()
        {
            if (IsActive)
            {
                CheckOverlaps();
            }
        }

        private void CheckOverlaps()
        {
            // Characters move through CharacterControllers outside the physics step; sync so the query sees current poses.
            Physics.SyncTransforms();

            Vector3 center = transform.TransformPoint(CurrentAttack.HitboxOffset);
            Vector3 halfExtents = CurrentAttack.HitboxSize * 0.5f;
            float lane = CurrentAttack.LaneReach > 0f ? CurrentAttack.LaneReach : laneTolerance;
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlaps, transform.rotation,
                hurtboxLayers, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                if (!overlaps[i].TryGetComponent(out Hurtbox hurtbox))
                {
                    continue;
                }

                IDamageable target = hurtbox.Owner;
                if (target == null || target == self || hitThisActivation.Contains(target))
                {
                    continue;
                }

                if (Mathf.Abs(hurtbox.LanePosition - transform.position.z) > lane + hurtbox.LaneHalfDepth)
                {
                    continue;
                }

                hitThisActivation.Add(target);

                HitInfo hit = new HitInfo(transform, CurrentAttack, GetKnockbackDirection(hurtbox.OwnerRoot));
                HitResult result = target.ReceiveHit(hit);
                TargetHit?.Invoke(target, result);
            }
        }

        private int GetKnockbackDirection(Transform target)
        {
            float side = target.position.x - transform.position.x;
            if (Mathf.Abs(side) > 0.01f)
            {
                return side > 0f ? 1 : -1;
            }

            return transform.forward.x >= 0f ? 1 : -1;
        }

        private void OnDrawGizmosSelected()
        {
            if (CurrentAttack == null)
            {
                return;
            }

            Gizmos.color = IsActive ? new Color(1f, 0.2f, 0.2f, 0.6f) : new Color(1f, 0.8f, 0.2f, 0.3f);
            Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(CurrentAttack.HitboxOffset), transform.rotation, Vector3.one);
            Gizmos.DrawCube(Vector3.zero, CurrentAttack.HitboxSize);
        }
    }
}
