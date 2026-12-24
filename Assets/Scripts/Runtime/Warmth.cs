using UnityEngine;

namespace Civ
{
    /// <summary>Body heat. Drops faster in the wind and slower behind shelter, comes back by the fire.
    /// Below 30% the legs get heavy (slower walk, down to half speed at 0); the player never dies of it.</summary>
    public class Warmth : MonoBehaviour
    {
        public float max = 100f, value = 100f, decay = 0.22f, regen = 10f;
        [Tooltip("Speed multiplier when completely frozen.")]
        public float frozenSpeed = 0.5f;
        [Tooltip("Breath puffs from the mouth once it gets cold.")]
        public ParticleSystem breath;
        public bool Paused = true;
        public float Normalized => value / max;
        /// <summary>How hard the cold is biting right now (wind, shelter), 1 = normal.</summary>
        public float ColdScale { get; private set; } = 1f;
        PlayerController pc;
        float breathTimer;

        void Awake() => pc = GetComponent<PlayerController>();

        void Update()
        {
            ColdScale = ShelterSpot.ColdScaleAt(transform.position);
            if (Paused) { if (pc) pc.SpeedMultiplier = 1f; return; }
            bool warm = FirePit.IsWarmAt(transform.position);
            value = Mathf.Clamp(value + (warm ? regen : -decay * ColdScale) * Time.deltaTime, 0f, max);
            float n = Normalized;
            if (pc) pc.SpeedMultiplier = Mathf.Lerp(frozenSpeed, 1f, Mathf.InverseLerp(0f, 0.3f, n));

            if (breath && n < 0.6f && !warm)
            {
                breathTimer -= Time.deltaTime;
                if (breathTimer <= 0f)
                {
                    breathTimer = Mathf.Lerp(1.8f, 3.2f, Mathf.InverseLerp(0f, 0.6f, n)) + Random.Range(-0.3f, 0.3f);
                    breath.Emit(Random.Range(5, 8));
                }
            }
        }
    }
}
