using Core;
using Player;
using UnityEngine;
using UnityEngine.Events;

namespace Collectables
{
    /// <summary>
    /// A pickup lying on the floor. It pops out in a short arc when dropped, then bobs and spins until the player
    /// walks over it in the same lane. Subclasses decide what collecting does (<see cref="TryApply"/>); a refused
    /// pickup (e.g. health while already full) stays on the floor.
    /// </summary>
    public abstract class Collectable : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        private enum Phase
        {
            Dropping,
            Idle,
            Collecting
        }

        [Header("Pickup")]
        [Tooltip("Max X distance from the player for it to be collected.")]
        [SerializeField, Min(0f)] private float pickupRadius = 0.6f;

        [Tooltip("Max Z (depth) distance from the player for it to be collected.")]
        [SerializeField, Min(0f)] private float laneTolerance = 0.5f;

        [Header("Drop")]
        [Tooltip("Height of the hop when it's dropped.")]
        [SerializeField, Min(0f)] private float popHeight = 0.8f;

        [Tooltip("How far along X the hop carries it.")]
        [SerializeField, Min(0f)] private float popDistance = 0.5f;

        [SerializeField, Min(0.01f)] private float popDuration = 0.45f;

        [Header("Idle")]
        [Tooltip("Visual child that bobs and spins. The root stays on the floor.")]
        [SerializeField] private Transform visual;

        [SerializeField, Min(0f)] private float bobHeight = 0.06f;

        [Tooltip("Bobs per second.")]
        [SerializeField, Min(0f)] private float bobSpeed = 1.5f;

        [Tooltip("Spin around Y, in degrees per second.")]
        [SerializeField] private float spinSpeed = 90f;

        [Tooltip("Seconds before it disappears if not collected. 0 keeps it until collected.")]
        [SerializeField, Min(0f)] private float lifetime;

        [Tooltip("It blinks during this last part of its lifetime, in seconds.")]
        [SerializeField, Min(0f)] private float blinkDuration = 1.5f;

        [Header("Feedback")]
        [SerializeField] private ParticleSystem pickupEffectPrefab;

        [Tooltip("Time the collect animation (pop and vanish) takes, in seconds.")]
        [SerializeField, Min(0.01f)] private float collectDuration = 0.2f;

        /// <summary>Raised once, when the player collects it.</summary>
        public event UnityAction<Collectable> Collected;

        /// <summary>True while it lies on the floor and can be picked up.</summary>
        public bool CanBeCollected => phase == Phase.Idle;

        public bool IsCollected => phase == Phase.Collecting;

        protected PlayerController Player { get; private set; }

        private Phase phase = Phase.Idle;
        private Vector3 dropStart;
        private Vector3 dropEnd;
        private Vector3 visualRestPosition;
        private Quaternion visualRestRotation;
        private Vector3 visualRestScale;
        private Renderer[] renderers;
        private float timer;
        private float age;

        protected virtual void Awake()
        {
            GameObject playerObject = GameObject.FindWithTag(PlayerTag);
            if (playerObject != null)
            {
                Player = playerObject.GetComponent<PlayerController>();
            }

            if (visual == null)
            {
                visual = transform;
            }

            visualRestPosition = visual.localPosition;
            visualRestRotation = visual.localRotation;
            visualRestScale = visual.localScale;
            renderers = GetComponentsInChildren<Renderer>();
        }

        /// <summary>
        /// Pops the collectable out from <paramref name="floorPosition"/>, hopping along X in <paramref name="direction"/>
        /// (1 = +X, -1 = -X) and landing on the floor. While the player is fenced into an encounter, it lands inside it.
        /// </summary>
        public void Drop(Vector3 floorPosition, int direction)
        {
            dropStart = floorPosition;
            dropEnd = floorPosition + Vector3.right * ((direction >= 0 ? 1f : -1f) * popDistance);

            if (Player != null && Player.HasHorizontalLimits)
            {
                dropEnd.x = Mathf.Clamp(dropEnd.x, Player.HorizontalLimits.x, Player.HorizontalLimits.y);
            }

            transform.position = dropStart;
            timer = 0f;
            phase = Phase.Dropping;
        }

        /// <summary>Applies the pickup to the player. Returns false to refuse it (it then stays on the floor).</summary>
        protected abstract bool TryApply(PlayerController player);

        private void Update()
        {
            switch (phase)
            {
                case Phase.Dropping:
                    TickDrop();
                    break;
                case Phase.Idle:
                    TickIdle();
                    break;
                case Phase.Collecting:
                    TickCollect();
                    break;
            }
        }

        private void TickDrop()
        {
            timer += Time.deltaTime;
            age += Time.deltaTime;
            float t = Mathf.Clamp01(timer / popDuration);
            Vector3 position = Vector3.Lerp(dropStart, dropEnd, t);
            position.y += 4f * popHeight * t * (1f - t);
            transform.position = position;
            Animate();

            if (t >= 1f)
            {
                phase = Phase.Idle;
            }
        }

        private void TickIdle()
        {
            age += Time.deltaTime;
            Animate();

            if (lifetime > 0f)
            {
                float remaining = lifetime - age;
                if (remaining <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }

                bool visible = remaining > blinkDuration || Mathf.Repeat(remaining, 0.16f) > 0.08f;
                SetVisible(visible);
            }

            TryCollect();
        }

        private void TickCollect()
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / collectDuration);
            float scale = (1f + 0.6f * Mathf.Sin(t * Mathf.PI)) * (1f - t);
            visual.localScale = visualRestScale * scale;
            visual.localPosition = visualRestPosition + Vector3.up * (0.6f * t);

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void Animate()
        {
            float bob = Mathf.Sin(age * bobSpeed * Mathf.PI * 2f) * bobHeight;
            visual.localPosition = visualRestPosition + Vector3.up * (bobHeight + bob);
            visual.localRotation = Quaternion.Euler(0f, spinSpeed * age, 0f) * visualRestRotation;
        }

        private void TryCollect()
        {
            if (Player == null)
            {
                return;
            }

            Vector3 offset = Player.transform.position - transform.position;
            if (Mathf.Abs(offset.x) > pickupRadius || Mathf.Abs(offset.z) > laneTolerance)
            {
                return;
            }

            if (!TryApply(Player))
            {
                return;
            }

            SetVisible(true);
            EffectSpawner.Spawn(pickupEffectPrefab, transform.position);
            timer = 0f;
            phase = Phase.Collecting;
            Collected?.Invoke(this);
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer meshRenderer in renderers)
            {
                if (meshRenderer != null)
                {
                    meshRenderer.enabled = visible;
                }
            }
        }
    }
}
