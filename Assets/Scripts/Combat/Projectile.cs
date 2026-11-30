using UnityEngine;

namespace Combat
{
    /// <summary>
    /// A thrown object that flies straight along its lane (X axis) and spins. Its <see cref="Hitbox"/> is live
    /// for the whole flight; it breaks on anything that stops it (hit or block) and passes through dodges.
    /// </summary>
    [RequireComponent(typeof(Hitbox))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float maxDistance = 14f;
        [SerializeField, Min(0.1f)] private float lifetime = 4f;

        [Tooltip("Spin speed around the lane axis, in degrees per second.")]
        [SerializeField] private float spinSpeed = 720f;

        [Tooltip("Optional visual child that spins. The root stays aligned with the flight direction.")]
        [SerializeField] private Transform spinRoot;

        [Tooltip("Optional effect spawned where the projectile breaks.")]
        [SerializeField] private ParticleSystem breakEffectPrefab;

        private Hitbox hitbox;
        private int direction = 1;
        private float speed;
        private float travelled;
        private float age;

        private void Awake()
        {
            hitbox = GetComponent<Hitbox>();
        }

        private void OnEnable()
        {
            hitbox.TargetHit += OnTargetHit;
        }

        private void OnDisable()
        {
            hitbox.TargetHit -= OnTargetHit;
        }

        /// <summary>Starts the flight along +X (direction 1) or -X (direction -1).</summary>
        public void Launch(AttackData attack, int flightDirection, float flightSpeed)
        {
            direction = flightDirection >= 0 ? 1 : -1;
            speed = flightSpeed;
            transform.rotation = Quaternion.LookRotation(new Vector3(direction, 0f, 0f));
            hitbox.Activate(attack);
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            transform.position += new Vector3(direction * step, 0f, 0f);
            travelled += step;
            age += Time.deltaTime;

            if (spinRoot != null)
            {
                spinRoot.Rotate(Vector3.right, spinSpeed * Time.deltaTime, Space.Self);
            }

            if (travelled >= maxDistance || age >= lifetime)
            {
                Destroy(gameObject);
            }
        }

        private void OnTargetHit(IDamageable target, HitResult result)
        {
            if (result == HitResult.Dodged || result == HitResult.Ignored)
            {
                return;
            }

            Break();
        }

        private void Break()
        {
            hitbox.Deactivate();

            if (breakEffectPrefab != null)
            {
                ParticleSystem effect = Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
                effect.Play();
                Destroy(effect.gameObject, effect.main.duration + effect.main.startLifetime.constantMax);
            }

            Destroy(gameObject);
        }
    }
}
