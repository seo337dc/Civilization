using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    public class FireFlicker : MonoBehaviour
    {
        public float baseIntensity = 4f;
        public float jitter = 0.04f;
        Light lightComp;
        Vector3 basePos;

        void Awake()
        {
            lightComp = GetComponent<Light>();
            basePos = transform.localPosition;
        }

        void Update()
        {
            float t = Time.time;
            float n = Mathf.PerlinNoise(t * 7f, 0.3f) * 0.6f + Mathf.PerlinNoise(t * 17f, 2.1f) * 0.4f;
            lightComp.intensity = baseIntensity * (0.75f + 0.5f * n);
            transform.localPosition = basePos + new Vector3(
                (Mathf.PerlinNoise(t * 5f, 7f) - 0.5f) * jitter,
                (Mathf.PerlinNoise(t * 5f, 9f) - 0.5f) * jitter,
                (Mathf.PerlinNoise(t * 5f, 11f) - 0.5f) * jitter);
        }
    }
}
