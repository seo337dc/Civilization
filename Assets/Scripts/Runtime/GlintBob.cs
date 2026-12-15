using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>Gentle bob + pulse for the glowing hint above collectibles.</summary>
    public class GlintBob : MonoBehaviour
    {
        public float amplitude = 0.08f, speed = 2f, pulse = 0.3f;
        Vector3 basePos, baseScale;
        float phase;

        void Start()
        {
            basePos = transform.localPosition;
            baseScale = transform.localScale;
            phase = UnityEngine.Random.value * 10f;
        }

        void Update()
        {
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * speed * 1.7f + phase) * pulse);
        }
    }
}
