using UnityEngine;

namespace Combat
{
    /// <summary>
    /// A thrown object that flies straight along its lane (X axis) and spins. Its <see cref="Hitbox"/> is live
    /// for the whole flight and hits any character on its hurtbox layers except its owner (the thrower); it breaks
    /// on the first one that stops it (hit, block or shield) and passes through dodges and downed bodies.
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

        /// <summary>The character that threw this projectile. Its own throw never hits it.</summary>
        public IDamageable Owner => hitbox.Owner;

        /// <summary>1 when flying along +X, -1 along -X.</summary>
        public int Direction => direction;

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

        /// <summary>
        /// Starts the flight along +X (direction 1) or -X (direction -1). <paramref name="owner"/> is the thrower,
        /// which the projectile never hits.
        /// </summary>
        public void Launch(AttackData attack, int flightDirection, float flightSpeed, IDamageable owner)
        {
            speed = flightSpeed;
            SetOwner(owner);
            SetDirection(flightDirection);
            hitbox.Activate(attack);
        }

        /// <summary>Changes who the projectile belongs to, e.g. if it is ever sent back at its thrower.</summary>
        public void SetOwner(IDamageable owner)
        {
            hitbox.SetOwner(owner);
        }

        /// <summary>Points the flight along +X (1) or -X (-1).</summary>
        public void SetDirection(int flightDirection)
        {
            direction = flightDirection >= 0 ? 1 : -1;
            transform.rotation = Quaternion.LookRotation(new Vector3(direction, 0f, 0f));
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
