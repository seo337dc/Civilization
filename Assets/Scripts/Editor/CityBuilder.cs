using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>
    /// Ruined, overgrown city blocks in the look of the 문명 shorts: old 4–7 storey brick / plaster / stone buildings with
    /// cornices, deep window openings, shopfronts with hanging signs, fire escapes, balconies, collapsed tops and ivy.
    /// Textures (brick, plaster, stone, ivy) are generated here; every building is merged into one mesh per material.
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        static Material[] mBrickT, mPlasterT, mSignT;
        static Material mStoneT, mFrameT, mFrameWood, mInterior, mGlassOld, mIvy, mIvyHang, mStreak;
        static readonly Dictionary<Material, float> worldUV = new();
        static Object meshBank;
        static int meshCount;

        // ============================================================ materials & textures

        static void CreateCityMaterials()
        {
            worldUV.Clear();
            meshBank = null;

            var brickA = SaveTex(BrickTexture(512, out var brickH), "BrickAlbedo");
            var brickN = SaveTex(NormalFromHeight(brickH, 512, 5f), "BrickNormal");
            var plasterA = SaveTex(PlasterTexture(512, out var plasterH), "PlasterAlbedo");
            var plasterN = SaveTex(NormalFromHeight(plasterH, 512, 4f), "PlasterNormal");
            var stoneA = SaveTex(StoneTexture(256, out var stoneH), "StoneAlbedo");
            var stoneN = SaveTex(NormalFromHeight(stoneH, 256, 3f), "StoneNormal");

            mBrickT = new[]
            {
                TexMat("BrickWall0", brickA, brickN, new Color(1f, 1f, 1f), 1.6f),
                TexMat("BrickWall1", brickA, brickN, new Color(0.78f, 0.74f, 0.72f), 1.6f),
                TexMat("BrickWall2", brickA, brickN, new Color(1f, 0.9f, 0.8f), 1.6f),
            };
            mPlasterT = new[]
            {
                TexMat("Plaster0", plasterA, plasterN, new Color(0.93f, 0.86f, 0.72f), 3f),
                TexMat("Plaster1", plasterA, plasterN, new Color(0.78f, 0.77f, 0.75f), 3f),
                TexMat("Plaster2", plasterA, plasterN, new Color(0.88f, 0.72f, 0.54f), 3f),
            };
            mStoneT = TexMat("StoneTrim", stoneA, stoneN, new Color(0.92f, 0.9f, 0.85f), 1.2f);
            mFrameT = Mat("FramePaint", new Color(0.2f, 0.23f, 0.19f), 0.15f);
            mFrameWood = Mat("FrameWood", new Color(0.3f, 0.22f, 0.15f), 0.08f);
            mInterior = Mat("Interior", new Color(0.018f, 0.017f, 0.017f), 0f);
            mGlassOld = Mat("GlassOld", new Color(0.2f, 0.22f, 0.23f), 0.88f, 0.3f);
            mSignT = new[]
            {
                Mat("SignRed", new Color(0.42f, 0.16f, 0.11f), 0.1f),
                Mat("SignTeal", new Color(0.17f, 0.27f, 0.29f), 0.1f),
                Mat("SignCream", new Color(0.55f, 0.5f, 0.38f), 0.1f),
            };

            mIvy = CutoutMat("Ivy", SaveTex(IvyPatchTexture(512, 512, 1), "IvyPatch"), new Color(0.9f, 1f, 0.85f));
            mIvyHang = CutoutMat("IvyHang", SaveTex(IvyHangTexture(256, 512, 2), "IvyHang"), new Color(0.9f, 1f, 0.85f));
            mStreak = TransparentMat("Streak", SaveTex(StreakTexture(64, 256), "Streak"), new Color(0.1f, 0.085f, 0.07f, 0.55f));
        }

        static Texture2D SaveTex(Texture2D t, string name)
        {
            t.name = name;
            AssetDatabase.CreateAsset(t, $"{Gen}/Tex_{name}.asset");
            return t;
        }

        static Material TexMat(string name, Texture2D albedo, Texture2D normal, Color tint, float tile, float smooth = 0.06f)
        {
            var m = Mat(name, tint, smooth);
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            worldUV[m] = tile;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material CutoutMat(string name, Texture2D tex, Color tint)
        {
            var m = Mat(name, tint, 0.12f);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material TransparentMat(string name, Texture2D tex, Color tint)
        {
            var m = Mat(name, tint, 0.05f);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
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
        static float VNoise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int Wx(int i) => ((i % period) + period) % period;
            float a = Hash(Wx(x0), Wx(y0), seed), b = Hash(Wx(x0 + 1), Wx(y0), seed);
            float c = Hash(Wx(x0), Wx(y0 + 1), seed), d = Hash(Wx(x0 + 1), Wx(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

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

        // ---------- brick

        const int BrickRows = 24, BrickCols = 7;

        /// <summary>Brick pattern at texture coords (0..1); returns colour and height (mortar 0, brick face ~1).</summary>
        static Color BrickSample(float u, float v, out float height)
        {
            float row = v * BrickRows;
            int r = Mathf.FloorToInt(row);
            float fy = row - r;
            float bx = u * BrickCols + ((r & 1) == 1 ? 0.5f : 0f);
            int c = Mathf.FloorToInt(bx);
            float fx = bx - c;
            int cw = ((c % BrickCols) + BrickCols) % BrickCols;
            int rw = ((r % BrickRows) + BrickRows) % BrickRows;

            const float mortY = 0.14f, mortX = 0.045f;
            float ex = Mathf.Min(fx, 1f - fx), ey = Mathf.Min(fy, 1f - fy);
            bool mortar = ey < mortY * 0.5f || ex < mortX * 0.5f;
            float n = VNoise(u, v, 128, 7) * 0.5f + VNoise(u, v, 32, 3) * 0.5f;
            if (mortar)
            {
                height = 0.1f + n * 0.1f;
                float m = 0.5f + n * 0.12f;
                return new Color(m, m * 0.96f, m * 0.9f);
            }
            float h1 = Hash(cw, rw, 11), h2 = Hash(cw, rw, 29), h3 = Hash(cw, rw, 41);
            Color col = Color.Lerp(new Color(0.5f, 0.27f, 0.2f), new Color(0.62f, 0.37f, 0.27f), h1);
            if (h2 < 0.12f) col *= 0.62f;                                   // burnt bricks
            else if (h2 > 0.93f) col = new Color(0.66f, 0.52f, 0.42f);      // pale replacement brick
            if (h3 < 0.06f) col = Color.Lerp(col, new Color(0.35f, 0.33f, 0.3f), 0.5f); // sooty
            col *= 0.86f + n * 0.28f;
            float bevel = Mathf.Clamp01(Mathf.Min(ex / 0.12f, ey / 0.3f));
            height = 0.55f + 0.45f * bevel + (n - 0.5f) * 0.25f;
            col *= 0.82f + 0.18f * bevel;
            return col;
        }

        static Texture2D BrickTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                var c = BrickSample(u, v, out float h);
                float grime = Fbm(u, v, 4, 3, 91);
                c *= Mathf.Lerp(0.78f, 1.08f, grime);
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ---------- plaster (with spalled patches showing brick underneath)

        static Texture2D PlasterTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float base1 = Fbm(u, v, 8, 5, 5);
                float stain = Fbm(u, v, 3, 4, 23);
                float spall = Fbm(u, v, 5, 4, 57);
                float tone = 0.78f + (base1 - 0.5f) * 0.18f;
                tone *= Mathf.Lerp(0.72f, 1.05f, Mathf.SmoothStep(0.25f, 0.75f, stain));
                Color c = new Color(tone, tone * 0.97f, tone * 0.92f);
                float h = 0.75f + (base1 - 0.5f) * 0.3f;
                if (spall > 0.74f)
                {
                    // plaster fallen off: recessed brick
                    var bc = BrickSample(u * 1.875f % 1f, v * 1.875f % 1f, out float bh);
                    float k = Mathf.SmoothStep(0.74f, 0.77f, spall);
                    c = Color.Lerp(c, bc * 0.9f, k);
                    h = Mathf.Lerp(h, bh * 0.35f, k);
                }
                // hairline cracks from a ridged noise
                float cr = Mathf.Abs(VNoise(u, v, 16, 77) - 0.5f) + Mathf.Abs(VNoise(u, v, 32, 78) - 0.5f) * 0.5f;
                if (cr < 0.018f) { c *= 0.55f; h -= 0.25f; }
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ---------- dressed stone (cornices, sills, plinths)

        static Texture2D StoneTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float row = v * 4f;
                int r = Mathf.FloorToInt(row);
                float fy = row - r;
                float bx = u * 2f + ((r & 1) == 1 ? 0.5f : 0f);
                float fx = bx - Mathf.Floor(bx);
                float joint = Mathf.Min(Mathf.Min(fx, 1f - fx) * 2f, Mathf.Min(fy, 1f - fy));
                float nz = Fbm(u, v, 8, 4, 13);
                float tone = 0.72f + (nz - 0.5f) * 0.2f;
                tone *= 0.85f + 0.15f * Hash(Mathf.FloorToInt(bx) & 1, r & 3, 5);
                float h = 0.8f + (nz - 0.5f) * 0.3f;
                if (joint < 0.03f) { tone *= 0.6f; h = 0.2f; }
                float dirt = Fbm(u, v, 2, 3, 31);
                tone *= Mathf.Lerp(0.75f, 1.05f, dirt);
                px[y * n + x] = new Color(tone, tone * 0.98f, tone * 0.93f, 1f);
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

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

        // ---------- ivy / leaves (alpha cut-out)

        static readonly Color[] LeafShades =
        {
            new(0.09f, 0.15f, 0.05f), new(0.13f, 0.21f, 0.07f), new(0.18f, 0.28f, 0.09f),
            new(0.24f, 0.34f, 0.11f), new(0.3f, 0.4f, 0.14f), new(0.36f, 0.44f, 0.17f),
        };

        static void DrawLeaf(Color[] px, int w, int h, float cx, float cy, float len, float wid, float ang, Color col, bool wrapX)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            int r = Mathf.CeilToInt(len);
            for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++)
            {
                if (y < 0 || y >= h) continue;
                for (int x = Mathf.FloorToInt(cx - r); x <= cx + r; x++)
                {
                    int xx = x;
                    if (wrapX) xx = ((x % w) + w) % w; else if (x < 0 || x >= w) continue;
                    float dx = x - cx, dy = y - cy;
                    float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;   // along / across the leaf
                    float t = lx / len;                                       // -1 tip … +1 base
                    if (t < -1f || t > 1f) continue;
                    float half = wid * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (t < 0f ? 1f + t * 0.35f : 1f);
                    if (Mathf.Abs(ly) > half) continue;
                    float shade = 0.85f + 0.3f * (ly / Mathf.Max(half, 0.01f)) * 0.5f + (Mathf.Abs(ly) < 0.6f ? 0.08f : 0f); // midrib
                    var c = col * shade;
                    c.a = 1f;
                    px[y * w + xx] = c;
                }
            }
        }

        /// <summary>Irregular ivy clump with a ragged outline (for climbing patches and shrubs).</summary>
        static Texture2D IvyPatchTexture(int w, int h, int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.12f, 0.18f, 0.06f, 0f);
            // stems
            for (int s = 0; s < 14; s++)
            {
                float x = Rr(0.15f, 0.85f) * w, y = 0f;
                while (y < h * Rr(0.5f, 0.95f))
                {
                    x += Rr(-1.5f, 1.5f); y += 1f;
                    int ix = Mathf.Clamp((int)x, 0, w - 1), iy = Mathf.Clamp((int)y, 0, h - 1);
                    px[iy * w + ix] = new Color(0.2f, 0.15f, 0.1f, 1f);
                }
            }
            for (int layer = 0; layer < LeafShades.Length; layer++)
            {
                int count = 900 - layer * 90;
                for (int i = 0; i < count; i++)
                {
                    float u = Rr(0f, 1f), v = Rr(0f, 1f);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float rag = VNoise(u, v, 6, seed * 13) * 0.22f;
                    if (edge < 0.04f + rag) continue;
                    float len = Rr(7f, 13f), ang = Rr(0f, Mathf.PI * 2f);
                    DrawLeaf(px, w, h, u * w, v * h, len, len * Rr(0.45f, 0.65f), ang, LeafShades[layer] * Rr(0.9f, 1.1f), false);
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Ivy hanging in strands from the top edge, dense at the top and ragged at the bottom.</summary>
        static Texture2D IvyHangTexture(int w, int h, int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.12f, 0.18f, 0.06f, 0f);
            // dense mat along the top (texture v=1 is the top)
            for (int i = 0; i < 700; i++)
            {
                float u = Rr(0.03f, 0.97f), v = 1f - Rr(0f, 0.14f) * Rr(0.3f, 1f);
                float len = Rr(6f, 11f);
                DrawLeaf(px, w, h, u * w, v * h - 4f, len, len * 0.55f, Rr(0f, 6.28f), LeafShades[r.Next(LeafShades.Length)], false);
            }
            for (int s = 0; s < 16; s++)
            {
                float x = Rr(0.06f, 0.94f) * w;
                float y = h - 6f;
                float end = h * (1f - Rr(0.25f, 0.97f));
                float phase = Rr(0f, 6f);
                int k = 0;
                while (y > end)
                {
                    y -= 1f;
                    x += Mathf.Sin(y * 0.05f + phase) * 0.35f;
                    int ix = Mathf.Clamp((int)x, 0, w - 1), iy = Mathf.Clamp((int)y, 0, h - 1);
                    px[iy * w + ix] = new Color(0.18f, 0.14f, 0.09f, 1f);
                    if (++k % 5 == 0)
                    {
                        float side = (k / 5) % 2 == 0 ? 1f : -1f;
                        float len = Rr(5f, 9f) * Mathf.Lerp(0.75f, 1f, (y - end) / Mathf.Max(1f, h - end));
                        DrawLeaf(px, w, h, x + side * len * 0.6f, y - 2f, len, len * 0.55f, side > 0 ? Rr(-0.4f, 0.6f) : Mathf.PI + Rr(-0.6f, 0.4f),
                            LeafShades[r.Next(LeafShades.Length)], false);
                    }
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D StreakTexture(int w, int h)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;        // v=1 top (under the sill)
                float cols = VNoise(u, 0.5f, 12, 5) * 0.7f + VNoise(u, 0.5f, 30, 6) * 0.3f;
                float len = 0.2f + cols * 0.8f;                        // streak length per column
                float a = Mathf.Clamp01((v - (1f - len)) / len);
                a = a * a * Mathf.SmoothStep(0f, 0.12f, Mathf.Min(u, 1f - u));
                px[y * w + x] = new Color(1f, 1f, 1f, a * (0.35f + cols * 0.65f));
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ============================================================ mesh merging

        /// <summary>Merges every renderer under root into one mesh per (material, shadow) pair. Textured materials get
        /// world-space UVs so brick/plaster run continuously across all the pieces. Colliders are kept.</summary>
        static void MergeGroup(Transform root, string label)
        {
            var groups = new Dictionary<(Material, bool), List<CombineInstance>>();
            var kill = new List<GameObject>();
            var toLocal = root.worldToLocalMatrix;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || mr.GetComponent<ParticleSystem>()) continue;
                var key = (mr.sharedMaterial, mr.shadowCastingMode != ShadowCastingMode.Off);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toLocal * mr.transform.localToWorldMatrix });
                if (mr.GetComponent<Collider>()) { Object.DestroyImmediate(mr); Object.DestroyImmediate(mf); }
                else kill.Add(mr.gameObject);
            }
            foreach (var go in kill) if (go && go.transform.childCount == 0) Object.DestroyImmediate(go);

            var toWorld = root.localToWorldMatrix;
            foreach (var kv in groups)
            {
                var (mat, shadows) = kv.Key;
                var mesh = new Mesh { name = $"{label}_{mat.name}_{meshCount++}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                if (worldUV.TryGetValue(mat, out float tile))
                {
                    var v = mesh.vertices;
                    var nrm = mesh.normals;
                    var uv = new Vector2[v.Length];
                    for (int i = 0; i < v.Length; i++)
                    {
                        Vector3 p = toWorld.MultiplyPoint3x4(v[i]);
                        Vector3 nn = toWorld.MultiplyVector(nrm[i]);
                        float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                        if (ax >= ay && ax >= az) uv[i] = new Vector2(p.z * Mathf.Sign(nn.x), p.y) / tile;
                        else if (ay >= az) uv[i] = new Vector2(p.x, p.z) / tile;
                        else uv[i] = new Vector2(-p.x * Mathf.Sign(nn.z), p.y) / tile;
                    }
                    mesh.uv = uv;
                    mesh.RecalculateTangents();
                }
                mesh.RecalculateBounds();
                Bank(mesh);

                var go = new GameObject("M_" + mat.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                go.isStatic = makeStatic;
            }
        }

        // ============================================================ buildings

        /// <summary>One lot along the street: one or two old buildings side by side, facade on the plane x = side·10.5.</summary>
        static void RuinBuilding(Transform parent, float side, float z0, float z1, float height)
        {
            var b = Group("Building", parent);
            float len = z1 - z0;
            if (len > 13f && Chance(0.75f))
            {
                float split = z0 + len * R(0.4f, 0.6f);
                Facade(b, side, z0 + 0.05f, split, height * R(0.8f, 1.1f));
                Facade(b, side, split, z1 - 0.05f, height * R(0.7f, 1.1f));
            }
            else Facade(b, side, z0 + 0.05f, z1 - 0.05f, height);
            MergeGroup(b, "Bldg");
        }

        static void Facade(Transform b, float side, float za, float zb, float targetH)
        {
            const float face = 10.5f;
            float len = zb - za;
            float zc = (za + zb) * 0.5f;
            float depth = R(12f, 18f);
            Vector3 rot = new Vector3(0f, side > 0f ? -90f : 90f, 0f);    // quads facing the street
            float Out(float d) => side * (face - d);                       // x of something standing d metres proud of the wall

            bool brick = Chance(0.55f);
            var wall = brick ? mBrickT[rng.Next(mBrickT.Length)] : mPlasterT[rng.Next(mPlasterT.Length)];
            var trim = Chance(0.7f) ? mStoneT : wall;
            var frame = Chance(0.6f) ? mFrameT : mFrameWood;

            const float groundH = 4.4f;
            float floorH = R(3.2f, 3.6f);
            int floors = Mathf.Clamp(Mathf.RoundToInt((targetH - groundH) / floorH), 2, 11);
            float fullH = groundH + floors * floorH + 0.9f;

            // ---- roofline: columns along the facade, some knocked down by 1–3 floors (ruined top)
            int cols = Mathf.Max(2, Mathf.RoundToInt(len / R(2.5f, 4f)));
            float cw = len / cols;
            var tops = new float[cols];
            bool ruined = Chance(0.6f);
            int lossStart = rng.Next(cols), lossLen = rng.Next(1, Mathf.Max(2, cols / 2 + 1));
            for (int i = 0; i < cols; i++)
            {
                tops[i] = fullH;
                if (ruined && ((i - lossStart + cols) % cols) < lossLen)
                {
                    int lost = rng.Next(1, Mathf.Min(4, floors));
                    tops[i] = groundH + (floors - lost) * floorH + R(-0.8f, 0.6f);
                }
            }
            float TopAt(float z) => tops[Mathf.Clamp(Mathf.FloorToInt((z - za) / cw), 0, cols - 1)];

            for (int i = 0; i < cols; i++)
            {
                float cz = za + cw * (i + 0.5f);
                Box("Mass", b, new Vector3(side * (face + depth * 0.5f), tops[i] * 0.5f, cz), new Vector3(depth, tops[i], cw + 0.01f), wall);
                if (tops[i] < fullH - 0.5f)
                {
                    // exposed floor plates and a stub column where the facade has fallen away
                    for (float y = groundH + floorH; y < fullH - 0.6f; y += floorH)
                    {
                        if (y < tops[i] - 0.2f || Chance(0.45f)) continue;
                        float plate = R(1.5f, depth * 0.7f);
                        Box("Slab", b, new Vector3(side * (face + 0.3f + plate * 0.5f), y, cz + R(-0.3f, 0.3f)), new Vector3(plate, 0.28f, cw * R(0.5f, 0.95f)),
                            mConcrete[1], new Vector3(R(-4f, 4f), 0f, R(-6f, 6f)), false);
                    }
                    if (Chance(0.5f))
                    {
                        float ph = R(1.5f, fullH - tops[i]);
                        Box("StubColumn", b, new Vector3(side * (face + 0.5f), tops[i] + ph * 0.5f, cz + R(-cw / 3f, cw / 3f)), new Vector3(0.55f, ph, 0.55f), wall, null, false);
                    }
                    for (int r = 0; r < rng.Next(1, 5); r++)
                        Box("Rebar", b, new Vector3(side * (face + R(0.2f, 3f)), tops[i] + R(0.2f, 1.2f), cz + R(-cw / 2f, cw / 2f)),
                            new Vector3(0.05f, R(0.8f, 2.2f), 0.05f), mRust, new Vector3(R(-30f, 30f), 0f, R(-30f, 30f)), false);
                    // the jagged broken edge of the wall
                    for (int k = 0; k < 3; k++)
                        Box("Jag", b, new Vector3(side * (face + 0.25f), tops[i] + R(0f, 0.5f), cz + R(-cw / 2f, cw / 2f)),
                            new Vector3(0.5f, R(0.4f, 1.4f), R(0.4f, 1.2f)), wall, new Vector3(R(-10f, 10f), 0f, R(-25f, 25f)), false);
                    Rubble(b, new Vector3(side * (face - 0.6f), 0f, cz), 1.4f, 5, 0.25f, 0.8f);
                }
                else
                {
                    // parapet + heavy cornice with brackets
                    Box("Cornice", b, new Vector3(Out(0.22f), tops[i] - 0.95f, cz), new Vector3(0.45f, 0.42f, cw + 0.02f), trim, null, false);
                    Box("CorniceTop", b, new Vector3(Out(0.3f), tops[i] - 0.72f, cz), new Vector3(0.6f, 0.1f, cw + 0.02f), trim, null, false);
                    for (float dz = -cw * 0.5f + 0.25f; dz < cw * 0.5f - 0.1f; dz += 0.55f)
                        Box("Bracket", b, new Vector3(Out(0.13f), tops[i] - 1.28f, cz + dz), new Vector3(0.26f, 0.26f, 0.14f), trim, null, false);
                }
            }

            // ---- pilasters at the ends
            foreach (float ez in new[] { za + 0.25f, zb - 0.25f })
                Box("Pilaster", b, new Vector3(Out(0.07f), TopAt(ez) * 0.5f, ez), new Vector3(0.14f, TopAt(ez), 0.5f), trim, null, false);

            // ---- ground floor: plinth, shopfronts, sign band, hanging sign
            Box("Plinth", b, new Vector3(Out(0.05f), 0.3f, zc), new Vector3(0.1f, 0.6f, len), mStoneT, null, false);
            int shops = Mathf.Max(1, Mathf.RoundToInt(len / 4.2f));
            float sw = len / shops;
            for (int s = 0; s < shops; s++)
            {
                float sz = za + sw * (s + 0.5f);
                float ow = sw * R(0.62f, 0.78f), oh = R(2.8f, 3.2f);
                Box("ShopDark", b, new Vector3(Out(0.01f), 0.6f + oh * 0.5f, sz), new Vector3(0.04f, oh, ow), mInterior, null, false);
                Box("ShopFrameL", b, new Vector3(Out(0.06f), 0.6f + oh * 0.5f, sz - ow * 0.5f), new Vector3(0.12f, oh, 0.12f), frame, null, false);
                Box("ShopFrameR", b, new Vector3(Out(0.06f), 0.6f + oh * 0.5f, sz + ow * 0.5f), new Vector3(0.12f, oh, 0.12f), frame, null, false);
                Box("ShopFrameT", b, new Vector3(Out(0.06f), 0.6f + oh, sz), new Vector3(0.12f, 0.14f, ow + 0.12f), frame, null, false);
                float roll = Rf();
                if (roll < 0.35f)
                {
                    float down = R(0.6f, oh * 0.8f);   // rusted roller shutter half down
                    Box("Shutter", b, new Vector3(Out(0.04f), 0.6f + oh - down * 0.5f, sz), new Vector3(0.05f, down, ow - 0.1f), mRust, null, false);
                    for (float y = 0.6f + oh - down + 0.1f; y < 0.6f + oh; y += 0.12f)
                        Box("ShutterRib", b, new Vector3(Out(0.07f), y, sz), new Vector3(0.02f, 0.03f, ow - 0.1f), mMetalDark, null, false);
                }
                else if (roll < 0.6f)
                {
                    Box("ShopGlass", b, new Vector3(Out(0.03f), 0.6f + oh * 0.35f, sz + R(-0.3f, 0.3f)), new Vector3(0.02f, oh * R(0.3f, 0.6f), ow * R(0.3f, 0.6f)), mGlassOld,
                        new Vector3(0f, 0f, R(-3f, 3f)), false);
                    Box("Mullion", b, new Vector3(Out(0.05f), 0.6f + oh * 0.5f, sz), new Vector3(0.06f, oh, 0.06f), frame, null, false);
                }
            }
            if (Chance(0.8f))
            {
                var sign = mSignT[rng.Next(mSignT.Length)];
                float slen = len * R(0.55f, 0.85f);
                Box("SignBand", b, new Vector3(Out(0.1f), 4.0f, zc + R(-0.5f, 0.5f)), new Vector3(0.2f, 0.7f, slen), sign, new Vector3(R(-2f, 2f), 0f, 0f), false);
            }
            Box("GroundCornice", b, new Vector3(Out(0.12f), groundH - 0.05f, zc), new Vector3(0.24f, 0.22f, len), trim, null, false);
            if (Chance(0.45f))
            {
                // blade sign hanging from an iron bracket, like old shop signs
                float hz = Chance(0.5f) ? za + 0.8f : zb - 0.8f;
                float hy = groundH + R(0.4f, 1.2f);
                Box("SignArm", b, new Vector3(Out(0.6f), hy + 0.5f, hz), new Vector3(1.2f, 0.05f, 0.05f), mMetalDark, null, false);
                Box("SignBrace", b, new Vector3(Out(0.35f), hy + 0.25f, hz), new Vector3(0.75f, 0.04f, 0.04f), mMetalDark, new Vector3(0f, 0f, side * 35f), false);
                float tilt = R(-6f, 6f);
                Box("BladeSign", b, new Vector3(Out(0.75f), hy - 0.05f, hz), new Vector3(0.8f, 0.95f, 0.06f), mSignT[rng.Next(mSignT.Length)], new Vector3(0f, 0f, tilt), false);
                Box("BladeFrame", b, new Vector3(Out(0.75f), hy - 0.05f, hz), new Vector3(0.88f, 1.03f, 0.04f), mMetalDark, new Vector3(0f, 0f, tilt), false);
                if (Chance(0.6f))
                    NoShadow(Prim(PrimitiveType.Quad, "SignIvy", b, new Vector3(Out(0.65f), hy - 0.4f, hz + 0.05f), new Vector3(R(0.6f, 1.1f), R(1f, 2f), 1f), mIvyHang,
                        new Vector3(0f, 0f, 0f), false));
            }

            // ---- upper floors: belt courses, windows, balconies, fire escape
            bool belts = Chance(0.6f);
            int bays = Mathf.Max(1, Mathf.FloorToInt((len - 0.6f) / R(2.2f, 2.8f)));
            float bw = (len - 0.6f) / bays;
            float ww = bw * R(0.42f, 0.55f), wh = floorH * R(0.5f, 0.6f);
            bool arched = !brick && Chance(0.35f);
            bool fireEscape = floors >= 3 && bays >= 3 && Chance(0.3f);
            int feBay0 = bays >= 3 ? rng.Next(0, bays - 2) : 0;
            bool balconies = !fireEscape && Chance(0.3f);

            for (int f = 0; f < floors; f++)
            {
                float y0 = groundH + f * floorH;
                if (belts && f > 0)
                    for (int i = 0; i < cols; i++)
                        if (y0 < tops[i] - 0.3f)
                            Box("Belt", b, new Vector3(Out(0.06f), y0, za + cw * (i + 0.5f)), new Vector3(0.12f, 0.18f, cw + 0.01f), trim, null, false);

                for (int k = 0; k < bays; k++)
                {
                    float z = za + 0.3f + bw * (k + 0.5f);
                    float yc = y0 + floorH * 0.52f;
                    if (yc + wh * 0.5f + 0.4f > TopAt(z)) continue;
                    Window(b, side, z, yc, ww, wh, frame, trim, arched);
                    if (balconies && f >= 1 && k == bays / 2 && Chance(0.7f))
                        Balcony(b, side, z, y0 + 0.05f, ww + 0.9f);
                }
            }
            if (fireEscape) FireEscape(b, side, za + 0.3f + bw * feBay0, za + 0.3f + bw * (feBay0 + 2), groundH, floorH, floors, TopAt);

            // ---- ivy: climbing curtains from the ground, hanging falls from ledges, shrubs at the base
            int climb = rng.Next(1, 4);
            for (int i = 0; i < climb; i++)
            {
                float iz = R(za + 1f, zb - 1f);
                float ih = R(3f, Mathf.Max(4f, TopAt(iz) * R(0.4f, 0.95f)));
                float iw = R(1.8f, 4f);
                float iy = Chance(0.6f) ? 0f : groundH;
                // a column of overlapping square clumps, thinning toward the top (keeps the leaves unstretched)
                float y = iy;
                int k = 0;
                while (y < iy + ih)
                {
                    float s = iw * Mathf.Lerp(1.15f, 0.6f, (y - iy) / ih) * R(0.85f, 1.1f);
                    Prim(PrimitiveType.Quad, "IvyClimb", b, new Vector3(Out(0.3f + (i * 6 + k % 6) * 0.012f), y + s * 0.5f, iz + R(-0.4f, 0.4f) * s),
                        new Vector3(s, s, 1f), mIvy, rot + new Vector3(0f, 0f, R(-12f, 12f)), false);
                    y += s * 0.62f;
                    k++;
                }
            }
            int hang = rng.Next(2, 6);
            for (int i = 0; i < hang; i++)
            {
                float iz = R(za + 0.6f, zb - 0.6f);
                float top = Chance(0.5f) ? TopAt(iz) - 0.6f : groundH + floorH * rng.Next(0, floors) + 0.1f;
                float iw = R(0.9f, 2.6f);
                float ih = Mathf.Min(iw * 2f * R(0.85f, 1.25f), top - 0.5f);
                Prim(PrimitiveType.Quad, "IvyHang", b, new Vector3(Out(0.42f + i * 0.01f), top - ih * 0.5f, iz), new Vector3(iw, ih, 1f), mIvyHang, rot, false);
            }
            int shrubs = rng.Next(2, 6);
            for (int i = 0; i < shrubs; i++)
            {
                float iz = R(za + 0.5f, zb - 0.5f), s = R(0.8f, 1.8f);
                Vector3 p = new Vector3(Out(R(0.3f, 0.9f)), s * 0.42f, iz);
                Prim(PrimitiveType.Quad, "Shrub", b, p, new Vector3(s * 1.4f, s, 1f), mIvy, rot + new Vector3(0f, R(-30f, 30f), 0f), false);
                Prim(PrimitiveType.Quad, "Shrub", b, p, new Vector3(s * 1.2f, s, 1f), mIvy, new Vector3(0f, R(-30f, 30f), 0f), false);
            }
        }

        static float Rf() => (float)rng.NextDouble();

        /// <summary>Street views for judging the buildings (batch: -executeMethod CivEditor.EP1SceneBuilder.CaptureCity).</summary>
        public static void CaptureCity()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EP0Path);
            var cam = Camera.main;
            System.IO.Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            var pc = Object.FindAnyObjectByType<Civ.PlayerController>();
            if (pc) { pc.PreviewGetUp(1f); pc.transform.position = new Vector3(0.5f, 0.05f, 16f); pc.PreviewGetUp(1f); }
            void S(Vector3 pos, Vector3 look, string n) => Shot(cam, pos, Quaternion.LookRotation(look - pos), $"Builds/Screens/city_{n}.png");
            S(new Vector3(0.5f, 1.2f, 5f), new Vector3(0.5f, 5f, 60f), "0");
            S(new Vector3(0.5f, 1.4f, 11f), new Vector3(0.2f, 2.2f, 30f), "1_street");
            S(new Vector3(-4f, 1.7f, 20f), new Vector3(10.5f, 7f, 30f), "2_right");
            S(new Vector3(4f, 1.7f, 30f), new Vector3(-10.5f, 7f, 42f), "3_left");
            S(new Vector3(6f, 1.6f, 44f), new Vector3(10.5f, 4f, 50f), "4_close");
            S(new Vector3(0f, 2f, 80f), new Vector3(0f, 18f, 180f), "5_towers");
            S(new Vector3(-1.5f, 1.7f, 22f), new Vector3(2.6f, 3f, 30f), "6_treecar");
            Debug.Log("[Civ] city shots captured");
        }

        static void Window(Transform b, float side, float z, float yc, float w, float h, Material frame, Material trim, bool arched)
        {
            const float face = 10.5f;
            float Out(float d) => side * (face - d);
            float roll = Rf();
            float bottom = yc - h * 0.5f, top = yc + h * 0.5f;

            Box("WinDark", b, new Vector3(Out(0.005f), yc, z), new Vector3(0.03f, h, w), mInterior, null, false);
            // reveal: frame around the opening reads as depth
            Box("Sill", b, new Vector3(Out(0.1f), bottom - 0.05f, z), new Vector3(0.2f, 0.1f, w + 0.32f), trim, null, false);
            if (arched) Box("Arch", b, new Vector3(Out(0.07f), top + 0.18f, z), new Vector3(0.14f, 0.36f, w + 0.36f), trim, null, false);
            else Box("Lintel", b, new Vector3(Out(0.08f), top + 0.12f, z), new Vector3(0.16f, 0.24f, w + 0.28f), trim, null, false);
            Box("JambL", b, new Vector3(Out(0.04f), yc, z - w * 0.5f - 0.05f), new Vector3(0.08f, h, 0.1f), trim, null, false);
            Box("JambR", b, new Vector3(Out(0.04f), yc, z + w * 0.5f + 0.05f), new Vector3(0.08f, h, 0.1f), trim, null, false);

            if (roll < 0.25f)
            {
                // old sash frame still in place
                Box("Sash", b, new Vector3(Out(0.03f), yc, z), new Vector3(0.04f, 0.05f, w), frame, null, false);
                Box("SashV", b, new Vector3(Out(0.03f), yc, z), new Vector3(0.04f, h, 0.05f), frame, null, false);
                Box("SashTop", b, new Vector3(Out(0.03f), top - 0.03f, z), new Vector3(0.04f, 0.06f, w), frame, null, false);
                if (Chance(0.5f))
                    Box("Pane", b, new Vector3(Out(0.02f), yc + h * 0.25f, z - w * 0.25f), new Vector3(0.01f, h * 0.45f, w * 0.45f), mGlassOld, null, false);
            }
            else if (roll < 0.37f)
            {
                for (int p = 0; p < 3; p++)
                    Box("Board", b, new Vector3(Out(0.05f), bottom + h * (0.2f + p * 0.3f), z), new Vector3(0.03f, 0.2f, w + 0.15f), mFrameWood,
                        new Vector3(R(-8f, 8f), 0f, 0f), false);
            }
            else if (roll < 0.45f)
            {
                Box("BrokenGlass", b, new Vector3(Out(0.02f), bottom + h * 0.2f, z + R(-0.2f, 0.2f)), new Vector3(0.01f, h * 0.35f, w * 0.6f), mGlassOld,
                    new Vector3(R(-10f, 10f), 0f, 0f), false);
            }
            if (Chance(0.4f))
                NoShadow(Box("Streak", b, new Vector3(Out(0.003f), bottom - 0.1f - 0.9f, z), new Vector3(0.005f, 1.8f, w * 0.9f), mStreak, null, false));
        }

        static void Balcony(Transform b, float side, float z, float y, float w)
        {
            const float face = 10.5f;
            float Out(float d) => side * (face - d);
            bool broken = Chance(0.25f);
            Vector3 tilt = broken ? new Vector3(R(-6f, 6f), 0f, side * R(6f, 14f)) : Vector3.zero;
            Box("BalconySlab", b, new Vector3(Out(0.5f), y, z), new Vector3(1f, 0.14f, w), mStoneT, tilt, false);
            Box("BalconyRail", b, new Vector3(Out(0.95f), y + 0.95f, z), new Vector3(0.05f, 0.05f, w), mMetalDark, tilt, false);
            for (float dz = -w * 0.5f + 0.1f; dz <= w * 0.5f - 0.05f; dz += 0.16f)
                Box("Baluster", b, new Vector3(Out(0.95f), y + 0.5f, z + dz), new Vector3(0.025f, 0.9f, 0.025f), mMetalDark, tilt, false);
            Box("RailSideA", b, new Vector3(Out(0.5f), y + 0.95f, z - w * 0.5f), new Vector3(0.95f, 0.05f, 0.05f), mMetalDark, tilt, false);
            Box("RailSideB", b, new Vector3(Out(0.5f), y + 0.95f, z + w * 0.5f), new Vector3(0.95f, 0.05f, 0.05f), mMetalDark, tilt, false);
        }

        /// <summary>Iron fire escape: a grated landing per floor with railings and zig-zag stairs.</summary>
        static void FireEscape(Transform b, float side, float zA, float zB, float groundH, float floorH, int floors, System.Func<float, float> topAt)
        {
            const float face = 10.5f, dep = 1.25f;
            float Out(float d) => side * (face - d);
            float zc = (zA + zB) * 0.5f, len = zB - zA;
            var iron = Chance(0.6f) ? mRust : mMetalDark;
            for (int f = 1; f < floors; f++)
            {
                float y = groundH + f * floorH - 0.05f;
                if (y + 1.2f > Mathf.Min(topAt(zA), topAt(zB))) break;
                Box("FE_Landing", b, new Vector3(Out(dep * 0.5f), y, zc), new Vector3(dep, 0.05f, len), iron, null, false);
                Box("FE_Rail", b, new Vector3(Out(dep), y + 0.95f, zc), new Vector3(0.04f, 0.04f, len), iron, null, false);
                Box("FE_Mid", b, new Vector3(Out(dep), y + 0.5f, zc), new Vector3(0.03f, 0.03f, len), iron, null, false);
                for (float dz = -len * 0.5f; dz <= len * 0.5f + 0.01f; dz += len / 6f)
                    Box("FE_Post", b, new Vector3(Out(dep), y + 0.48f, zc + dz), new Vector3(0.035f, 0.95f, 0.035f), iron, null, false);
                foreach (float e in new[] { zA, zB })
                    Box("FE_Bracket", b, new Vector3(Out(dep * 0.5f), y - 0.35f, e), new Vector3(dep * 1.1f, 0.05f, 0.05f), iron, new Vector3(0f, 0f, side * -28f), false);
                if (f < floors - 1 && y + floorH + 1.2f <= Mathf.Min(topAt(zA), topAt(zB)))
                {
                    // stair flight between landings, alternating direction
                    float dir = (f & 1) == 0 ? 1f : -1f;
                    float run = len * 0.55f;
                    float ang = Mathf.Atan2(floorH, run) * Mathf.Rad2Deg;
                    var e = new Vector3(dir * ang, 0f, 0f);
                    Box("FE_Stair", b, new Vector3(Out(dep * 0.55f), y + floorH * 0.5f, zc), new Vector3(dep * 0.5f, 0.05f, Mathf.Sqrt(run * run + floorH * floorH)), iron, e, false);
                    Box("FE_StairRail", b, new Vector3(Out(dep * 0.85f), y + floorH * 0.5f + 0.8f, zc), new Vector3(0.035f, 0.035f, Mathf.Sqrt(run * run + floorH * floorH)), iron, e, false);
                }
            }
            // drop ladder
            float ly = groundH + floorH - 0.05f;
            Box("FE_LadderL", b, new Vector3(Out(dep * 0.8f), ly - 1.2f, zB - 0.5f), new Vector3(0.04f, 2.4f, 0.04f), iron, null, false);
            Box("FE_LadderR", b, new Vector3(Out(dep * 0.8f), ly - 1.2f, zB - 0.9f), new Vector3(0.04f, 2.4f, 0.04f), iron, null, false);
            for (float y = ly - 2.3f; y < ly; y += 0.3f)
                Box("FE_Rung", b, new Vector3(Out(dep * 0.8f), y, zB - 0.7f), new Vector3(0.03f, 0.03f, 0.4f), iron, null, false);
        }

        // ============================================================ distant ruins

        /// <summary>Gutted high-rise: column grid, floor plates with bites taken out, scraps of facade and a jagged top.</summary>
        static void SkeletonTower(Transform parent, Vector3 basePos, float w, float d, float h, Material m)
        {
            var t = Group("Tower", parent);
            const float fh = 3.6f;
            int nx = Mathf.Max(2, Mathf.RoundToInt(w / 6f)), nz = Mathf.Max(2, Mathf.RoundToInt(d / 6f));
            var colTop = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float ch = h * R(0.55f, 1f);
                if (i == 0 || j == 0 || i == nx || j == nz) ch = Mathf.Max(ch, h * R(0.7f, 1f));
                colTop[i, j] = ch;
                NoShadow(Box("Col", t, basePos + new Vector3(-w * 0.5f + w * i / nx, ch * 0.5f, -d * 0.5f + d * j / nz), new Vector3(0.9f, ch, 0.9f), m, null, false));
            }
            for (float y = fh; y < h; y += fh)
            {
                float frac = y / h;
                float keep = Mathf.Lerp(1f, 0.35f, frac);
                float pw = w * R(keep * 0.7f, keep), pd = d * R(keep * 0.7f, keep);
                Vector3 off = new Vector3(R(-(w - pw) / 2f, (w - pw) / 2f), 0f, R(-(d - pd) / 2f, (d - pd) / 2f));
                NoShadow(Box("Plate", t, basePos + off + new Vector3(0f, y, 0f), new Vector3(pw, 0.45f, pd), m, new Vector3(R(-1.5f, 1.5f), 0f, R(-1.5f, 1.5f)), false));
                // remaining facade panels with window holes (a spandrel strip per floor on part of the front)
                if (Chance(1f - frac * 0.8f))
                {
                    float sw = w * R(0.3f, 0.9f);
                    NoShadow(Box("Spandrel", t, basePos + new Vector3(R(-(w - sw) / 2f, (w - sw) / 2f), y - 0.6f, -d * 0.5f), new Vector3(sw, 1.3f, 0.3f), m, null, false));
                }
            }
            MergeGroup(t, "Tower");
        }
    }
}
