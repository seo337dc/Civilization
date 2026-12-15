using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    public class Warmth : MonoBehaviour
    {
        public float max = 100f, value = 100f, decay = 0.28f, regen = 10f;
        public bool Paused = true;
        public float Normalized => value / max;
        PlayerController pc;

        void Awake() => pc = GetComponent<PlayerController>();

        void Update()
        {
            if (Paused) { if (pc) pc.SpeedMultiplier = 1f; return; }
            bool warm = FirePit.IsWarmAt(transform.position);
            value = Mathf.Clamp(value + (warm ? regen : -decay) * Time.deltaTime, 0f, max);
            if (pc) pc.SpeedMultiplier = value <= 0.01f ? 0.55f : 1f;
        }
    }
}
