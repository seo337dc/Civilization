using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>Sprites drawn in code: rings, key caps and the item icons in the bag.</summary>
    public partial class HUD
    {
        static Sprite ringSprite, discSprite, capSprite, glowSprite;
        static readonly Dictionary<string, Sprite> icons = new();

        static Sprite MakeSprite(string name, int n, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(u, v)) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void EnsureSprites()
        {
            if (ringSprite) return;
            float Edge(float d, float w) => 1f - Mathf.SmoothStep(0f, 1f, d / w);
            ringSprite = MakeSprite("Ring", 128, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return Edge(Mathf.Abs(r - 0.84f) - 0.07f, 0.03f);
            });
            discSprite = MakeSprite("Disc", 64, (u, v) => Edge(Mathf.Sqrt(u * u + v * v) - 0.92f, 0.06f));
            glowSprite = MakeSprite("Glow", 128, (u, v) => { float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v)); return (1f - r) * (1f - r); });
            capSprite = MakeSprite("KeyCap", 96, (u, v) =>
            {
                const float rad = 0.32f;
                float qx = Mathf.Max(Mathf.Abs(u) - (0.94f - rad), 0f), qy = Mathf.Max(Mathf.Abs(v) - (0.94f - rad), 0f);
                return Edge(Mathf.Sqrt(qx * qx + qy * qy) - rad, 0.04f);
            });
        }

        // ---------------------------------------------------------------- item icons

        /// <summary>The icon of an item (drawn once, then cached).</summary>
        static Sprite Icon(string id)
        {
            if (icons.TryGetValue(id, out var s)) return s;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Icon_" + id, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = IconPixel(id, u, v);
            }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            icons[id] = s;
            return s;
        }

        static float Seg(float u, float v, float ax, float ay, float bx, float by)
        {
            float px = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float qx = px - dx * h, qy = py - dy * h;
            return Mathf.Sqrt(qx * qx + qy * qy);
        }

        static float Fill(float d, float aa = 0.025f) => 1f - Mathf.SmoothStep(0f, 1f, (d + aa) / (aa * 2f));

        static Color Over(Color under, Color c, float a)
        {
            a = Mathf.Clamp01(a) * c.a;
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return new Color(0, 0, 0, 0);
            var rgb = (new Color(c.r, c.g, c.b) * a + new Color(under.r, under.g, under.b) * under.a * (1f - a)) / outA;
            return new Color(rgb.r, rgb.g, rgb.b, outA);
        }

        static Color IconPixel(string id, float u, float v)
        {
            var o = new Color(0, 0, 0, 0);
            float shade = 0.85f + 0.15f * v;
            switch (id)
            {
                case ItemIds.Stick:
                {
                    var bark = new Color(0.55f, 0.38f, 0.22f) * shade;
                    o = Over(o, bark, Fill(Seg(u, v, -0.7f, -0.6f, 0.72f, 0.55f) - 0.09f));
                    o = Over(o, bark, Fill(Seg(u, v, 0.05f, -0.02f, 0.05f, 0.62f) - 0.055f));
                    o = Over(o, bark, Fill(Seg(u, v, -0.35f, -0.32f, -0.58f, 0.02f) - 0.045f));
                    o = Over(o, new Color(0.78f, 0.62f, 0.42f), Fill(Seg(u, v, 0.64f, 0.48f, 0.72f, 0.55f) - 0.06f));
                    break;
                }
                case ItemIds.Grass:
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float bx = -0.32f + i * 0.08f, tx = bx + Mathf.Sin(i * 2.3f) * 0.45f, ty = 0.5f + Mathf.Cos(i * 1.7f) * 0.3f;
                        var col = Color.Lerp(new Color(0.72f, 0.62f, 0.36f), new Color(0.56f, 0.5f, 0.3f), (i % 3) / 2f);
                        float t = Mathf.InverseLerp(-0.7f, ty, v);
                        o = Over(o, col * (0.8f + 0.25f * t), Fill(Seg(u, v, bx, -0.7f, tx, ty) - Mathf.Lerp(0.04f, 0.012f, t)));
                    }
                    o = Over(o, new Color(0.4f, 0.32f, 0.2f), Fill(Seg(u, v, -0.38f, -0.48f, 0.38f, -0.48f) - 0.05f));
                    break;
                }
                case ItemIds.Stone:
                {
                    float d = Mathf.Sqrt(u * u / 0.62f + (v + 0.1f) * (v + 0.1f) / 0.36f) - 1f;
                    float n = Mathf.Sin(u * 13f) * Mathf.Sin(v * 11f) * 0.05f;
                    var col = new Color(0.52f, 0.52f, 0.5f) * (0.8f + 0.3f * (v + 0.5f) - (u - 0.2f) * 0.1f + n);
                    o = Over(o, col, Fill(d * 0.5f));
                    break;
                }
                case ItemIds.Salt:
                {
                    // round-shouldered bottle with a red cap and a pale label
                    float body = Mathf.Max(Mathf.Abs(u) - 0.36f, Mathf.Abs(v + 0.2f) - 0.5f);
                    float shoulder = Mathf.Sqrt(u * u + (v - 0.28f) * (v - 0.28f)) - 0.36f;
                    float neck = Mathf.Max(Mathf.Abs(u) - 0.16f, Mathf.Abs(v - 0.62f) - 0.1f);
                    float glass = Mathf.Min(Mathf.Min(body, Mathf.Max(shoulder, -(v - 0.28f))), neck);
                    o = Over(o, new Color(0.86f, 0.88f, 0.9f) * (0.82f + 0.2f * Mathf.Cos(u * 2f)), Fill(glass));
                    o = Over(o, new Color(0.72f, 0.2f, 0.16f), Fill(Mathf.Max(Mathf.Abs(u) - 0.2f, Mathf.Abs(v - 0.78f) - 0.09f)));
                    o = Over(o, new Color(0.25f, 0.45f, 0.7f), Fill(Mathf.Max(Mathf.Abs(u) - 0.36f, Mathf.Abs(v + 0.18f) - 0.17f)));
                    o = Over(o, new Color(1f, 1f, 1f, 0.5f), Fill(Seg(u, v, -0.24f, -0.55f, -0.24f, 0.2f) - 0.03f));
                    break;
                }
                case ItemIds.Knife:
                {
                    // diagonal blade with a dark handle and rivets
                    float c = 0.7071f;
                    float a = (u + v) * c, b = (v - u) * c; // a along the knife
                    float blade = Mathf.Max(Mathf.Abs(a - 0.2f) - 0.55f, Mathf.Max(-b - 0.02f, b - Mathf.Lerp(0.2f, 0.02f, Mathf.InverseLerp(-0.3f, 0.75f, a))));
                    o = Over(o, new Color(0.78f, 0.8f, 0.82f) * (0.85f + 0.3f * b), Fill(blade));
                    o = Over(o, new Color(0.95f, 0.96f, 0.98f), Fill(Mathf.Max(Mathf.Abs(a - 0.2f) - 0.5f, Mathf.Abs(b + 0.005f) - 0.012f)));
                    float handle = Mathf.Max(Mathf.Abs(a + 0.62f) - 0.3f, Mathf.Abs(b - 0.07f) - 0.1f);
                    o = Over(o, new Color(0.18f, 0.12f, 0.09f), Fill(handle));
                    for (int i = 0; i < 2; i++)
                        o = Over(o, new Color(0.75f, 0.72f, 0.65f), Fill(Mathf.Sqrt((a + 0.74f - i * 0.24f) * (a + 0.74f - i * 0.24f) + (b - 0.07f) * (b - 0.07f)) - 0.03f));
                    break;
                }
                default:
                    o = Over(o, new Color(0.7f, 0.7f, 0.7f), Fill(Mathf.Sqrt(u * u + v * v) - 0.5f));
                    break;
            }
            return o;
        }
    }
}
