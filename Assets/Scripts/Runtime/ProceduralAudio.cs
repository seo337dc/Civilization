using System;
using UnityEngine;

namespace Civ
{
    /// <summary>Procedural wind, campfire crackle and rain, so the prototype needs no audio assets.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralAudio : MonoBehaviour
    {
        [Range(0f, 1f)] public float windVolume = 0.6f;
        [Range(0f, 1f)] public float fireVolume = 0f;
        [Range(0f, 1f)] public float rainVolume = 0f;

        readonly System.Random rnd = new(7);
        float brown, brown2, hiss, crack, rainLow, drop;
        double gust;
        int sampleRate = 48000;

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
            var src = GetComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 1f;
            src.Play();
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float wv = windVolume, fv = fireVolume, rv = rainVolume;
            for (int i = 0; i < data.Length; i += channels)
            {
                float w = (float)rnd.NextDouble() * 2f - 1f;
                brown = (brown + 0.02f * w) / 1.02f;
                gust += 0.21 / sampleRate;
                float g = 0.55f + 0.45f * (float)(Math.Sin(gust * Math.PI * 2.0) * Math.Sin(gust * 0.37 * Math.PI * 2.0 + 1.0));
                float s = brown * 3.2f * g * wv * 0.35f;

                if (fv > 0.001f)
                {
                    hiss += (w - hiss) * 0.08f;
                    brown2 = (brown2 + 0.05f * w) / 1.05f;
                    if (rnd.NextDouble() < 0.00014) crack = 0.6f + (float)rnd.NextDouble() * 0.4f;
                    crack *= 0.9975f;
                    s += (brown2 * 1.6f + hiss * 0.06f + w * crack * 0.45f) * fv * 0.4f;
                }

                if (rv > 0.001f)
                {
                    // a bright hiss (white noise minus its low end) with single drops ticking through it
                    rainLow += (w - rainLow) * 0.3f;
                    if (rnd.NextDouble() < 0.0009 * rv) drop = 0.5f + (float)rnd.NextDouble() * 0.5f;
                    drop *= 0.985f;
                    s += ((w - rainLow) * 0.22f + w * drop * 0.3f) * rv;
                }

                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }
}
