using UnityEngine;

namespace Core
{
    /// <summary>Spawns one-shot particle effects and cleans them up when they finish.</summary>
    public static class EffectSpawner
    {
        public static void Spawn(ParticleSystem prefab, Vector3 position)
        {
            if (prefab == null)
            {
                return;
            }

            ParticleSystem effect = Object.Instantiate(prefab, position, Quaternion.identity);
            effect.Play();
            Object.Destroy(effect.gameObject, effect.main.duration + effect.main.startLifetime.constantMax);
        }
    }
}
