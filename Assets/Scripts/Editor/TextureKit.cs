using UnityEditor;
using UnityEngine;

namespace CivEditor
{
    /// <summary>Tools for textures drawn in code: tileable noise, the per-pixel painter, normal maps from a height field.</summary>
    public static partial class EP1SceneBuilder
    {
        /// <summary>Colour of one texel; u and v are its centre in 0..1.</summary>
        delegate Color Texel(int x, int y, float u, float v);
        /// <summary>Same, for surfaces that also need a height field (for the normal map).</summary>
        delegate Color TexelWithHeight(int x, int y, float u, float v, out float height);

        /// <summary>Tiling texture.</summary>
        static Texture2D NewTex(int w, int h, int aniso = 4) =>
            new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = aniso };

        /// <summary>Texture that stops at its edges: decals, posters, leaf cards.</summary>
        static Texture2D NewDecal(int w, int h, int aniso = 4) =>
            new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = aniso };

        static Texture2D FillTex(Texture2D t, Color[] px)
        {
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D PaintTex(Texture2D t, Texel texel)
        {
            int w = t.width, h = t.height;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = texel(x, y, (x + 0.5f) / w, (y + 0.5f) / h);
            return FillTex(t, px);
        }

        static Texture2D PaintTex(Texture2D t, out float[] height, TexelWithHeight texel)
        {
            int w = t.width, h = t.height;
            var px = new Color[w * h];
            height = new float[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = texel(x, y, (x + 0.5f) / w, (y + 0.5f) / h, out height[y * w + x]);
            return FillTex(t, px);
        }

        static Texture2D SaveTex(Texture2D t, string name)
        {
            t.name = name;
            AssetDatabase.CreateAsset(t, $"{Gen}/Tex_{name}.asset");
            return t;
        }

        /// <summary>Saves a painted surface and the normal map made from its height field.</summary>
        static (Texture2D albedo, Texture2D normal) SaveSurface(string name, Texture2D albedo, float[] height, float strength) =>
            (SaveTex(albedo, name + "Albedo"), SaveTex(NormalFromHeight(height, albedo.width, strength), name + "Normal"));

        /// <summary>Tangent-space normal map from a wrapping height field. Encoded (x, y, z, 1) so it unpacks as RGB or AG.</summary>
        static Texture2D NormalFromHeight(float[] h, int n, float strength)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            float H(int x, int y) => h[((y + n) % n) * n + ((x + n) % n)];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (H(x + 1, y) - H(x - 1, y)) * strength;
                float dy = (H(x, y + 1) - H(x, y - 1)) * strength;
                var nv = new Vector3(-dx, -dy, 1f).normalized;
                px[y * n + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D SoftTexture()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftParticle" };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            AssetDatabase.CreateAsset(t, $"{Gen}/SoftParticle.asset");
            return t;
        }

        // ---------- tileable noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Value noise on a lattice of `period` cells that wraps (so textures tile). u,v in [0,1).</summary>
        static float VNoise(float u, float v, int period, int seed) => VNoise2(u, v, period, period, seed);

        static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                s += VNoise(u, v, p, seed + o * 17) * amp;
                norm += amp;
                amp *= 0.5f;
                p *= 2;
            }
            return s / norm;
        }

        /// <summary>Tileable value noise with separate lattice periods on u and v (for stretched patterns).</summary>
        static float VNoise2(float u, float v, int px, int py, int seed)
        {
            float x = u * px, y = v * py;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int Wx(int i) => ((i % px) + px) % px;
            int Wy(int i) => ((i % py) + py) % py;
            float a = Hash(Wx(x0), Wy(y0), seed), b = Hash(Wx(x0 + 1), Wy(y0), seed);
            float c = Hash(Wx(x0), Wy(y0 + 1), seed), d = Hash(Wx(x0 + 1), Wy(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
    }
}
