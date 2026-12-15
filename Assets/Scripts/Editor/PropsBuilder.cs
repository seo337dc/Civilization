using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>
    /// Abandoned cars (lofted body shell with glass, holes, interior, rust and flat tyres) and plants (branching trees
    /// with leaf-card canopies, bushes, cut-out grass clumps). Partial of EP1SceneBuilder so every scene shares it.
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        static Material[] mCarPaintT, mFoliage;
        static Material mCarRustT, mCarGlass, mCarUnder, mTire, mChrome, mTailLight, mSeat, mBarkT, mGrassC, mGrassDryC;
        static Mesh[] tuftMeshes, tuftDryMeshes;

        // ============================================================ materials & textures

        static void CreatePropMaterials()
        {
            tuftMeshes = null;
            tuftDryMeshes = null;

            Color[] paints =
            {
                new(0.42f, 0.3f, 0.2f),     // faded tan
                new(0.25f, 0.32f, 0.36f),   // dusty blue
                new(0.66f, 0.64f, 0.58f),   // old white
                new(0.45f, 0.13f, 0.1f),    // oxidised red
            };
            mCarPaintT = new Material[paints.Length];
            for (int i = 0; i < paints.Length; i++)
            {
                var a = SaveTex(CarPaintTexture(256, paints[i], 11 + i * 7, 0f, out var h), $"CarPaint{i}");
                var n = SaveTex(NormalFromHeight(h, 256, 2.5f), $"CarPaintN{i}");
                mCarPaintT[i] = TexMat($"CarPaintT{i}", a, n, Color.white, 2.2f, 0.3f);
            }
            var ra = SaveTex(CarPaintTexture(256, new Color(0.3f, 0.2f, 0.13f), 77, 0.45f, out var rh), "CarRust");
            mCarRustT = TexMat("CarRustT", ra, SaveTex(NormalFromHeight(rh, 256, 3f), "CarRustN"), Color.white, 1.4f, 0.12f);
            mCarGlass = Mat("CarGlass", new Color(0.13f, 0.14f, 0.13f), 0.62f, 0.1f);
            mCarUnder = Mat("CarUnder", new Color(0.05f, 0.045f, 0.04f), 0.05f);
            mTire = Mat("Tire", new Color(0.05f, 0.05f, 0.05f), 0.12f);
            mChrome = Mat("ChromeRust", new Color(0.34f, 0.29f, 0.24f), 0.35f, 0.6f);
            mTailLight = Mat("TailLight", new Color(0.32f, 0.05f, 0.04f), 0.6f);
            mSeat = Mat("CarSeat", new Color(0.13f, 0.11f, 0.09f), 0.04f);

            var ba = SaveTex(BarkTexture(256, out var bh), "Bark");
            mBarkT = TexMat("BarkT", ba, SaveTex(NormalFromHeight(bh, 256, 5f), "BarkN"), new Color(0.95f, 0.9f, 0.85f), 1.1f, 0.04f);

            var f0 = SaveTex(FoliageTexture(512, 5), "Foliage0");
            var f1 = SaveTex(FoliageTexture(512, 9), "Foliage1");
            mFoliage = new[]
            {
                CutoutMat("Foliage0", f0, new Color(1f, 1f, 1f)),
                CutoutMat("Foliage1", f1, new Color(0.86f, 1f, 0.72f)),
                CutoutMat("Foliage2", f0, new Color(1.1f, 0.98f, 0.66f)),
                CutoutMat("FoliageDry", f1, new Color(1.25f, 0.85f, 0.45f)),
            };
            mGrassC = CutoutMat("GrassClump", SaveTex(GrassTexture(256, 256, 3, false), "GrassClump"), Color.white);
            mGrassDryC = CutoutMat("GrassClumpDry", SaveTex(GrassTexture(256, 256, 4, true), "GrassClumpDry"), Color.white);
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

        /// <summary>Faded paint with rust blooms, grime runs and more rust low down (v≈0 is ground level in world UVs).</summary>
        static Texture2D CarPaintTexture(int n, Color paint, int seed, float rustBias, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            height = new float[n * n];
            Color gray = new(0.5f, 0.49f, 0.47f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float fade = Fbm(u, v, 4, 4, seed);
                float field = Fbm(u, v, 6, 5, seed + 3);
                float speck = Fbm(u, v, 32, 3, seed + 7);
                float low = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.04f, v));   // rust creeps up from the sills
                float rust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f - rustBias, 0.68f - rustBias, field + (speck - 0.5f) * 0.3f + low * 0.18f));
                float bloom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f - rustBias, 0.6f - rustBias, field + low * 0.18f)) * (1f - rust);

                Color c = Color.Lerp(paint, gray, fade * 0.35f) * (0.86f + fade * 0.26f);
                float run = Mathf.Pow(VNoise2(u, v, 48, 3, seed + 9), 6f) * 0.3f * (0.5f + VNoise2(u, v, 8, 2, seed + 10));           // vertical grime runs
                c *= 1f - run - bloom * 0.25f;
                float rv = Fbm(u, v, 24, 3, seed + 11);
                Color rustC = Color.Lerp(new Color(0.2f, 0.1f, 0.055f), new Color(0.52f, 0.27f, 0.12f), rv);
                c = Color.Lerp(c, rustC, rust);
                c = Color.Lerp(c, new Color(0.36f, 0.2f, 0.1f), bloom * 0.3f);
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = 0.65f + (1f - rust) * 0.15f + rust * (rv - 0.5f) * 0.7f + bloom * 0.06f + speck * 0.05f;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Bark: meandering vertical fissures between plates, with lichen patches.</summary>
        static Texture2D BarkTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float warp = (VNoise2(u, v, 4, 3, 21) - 0.5f) * 0.12f;
                float f = VNoise2(u + warp, v, 9, 2, 31);
                float fiss = Mathf.Pow(1f - Mathf.Abs(f * 2f - 1f), 5f);
                float f2 = VNoise2(u + warp, v, 17, 4, 33);
                fiss = Mathf.Max(fiss, Mathf.Pow(1f - Mathf.Abs(f2 * 2f - 1f), 9f) * 0.7f);
                float detail = Fbm(u, v, 16, 4, 35);
                float h = Mathf.Clamp01(1f - fiss * 0.85f) * (0.8f + detail * 0.2f);
                Color c = Color.Lerp(new Color(0.06f, 0.05f, 0.04f), new Color(0.33f, 0.28f, 0.23f), h);
                float lichen = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.7f, Fbm(u, v, 8, 4, 41))) * h;
                c = Color.Lerp(c, new Color(0.37f, 0.4f, 0.29f), lichen * 0.75f);
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>A round, ragged clump of leaves with twigs; darker toward the bottom and the back layers.</summary>
        static Texture2D FoliageTexture(int n, int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var px = new Color[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.1f, 0.15f, 0.05f, 0f);
            // twigs from the middle outward
            for (int s = 0; s < 14; s++)
            {
                float a = Rr(0f, Mathf.PI * 2f), len = Rr(0.25f, 0.42f);
                for (float d = 0.04f; d < len; d += 0.6f / n)
                {
                    float bend = Mathf.Sin(d * 9f + s) * 0.02f;
                    float xx = 0.5f + Mathf.Cos(a + bend) * d, yy = 0.5f + Mathf.Sin(a + bend) * d;
                    int ix = Mathf.Clamp((int)(xx * n), 0, n - 1), iy = Mathf.Clamp((int)(yy * n), 0, n - 1);
                    px[iy * n + ix] = new Color(0.16f, 0.12f, 0.08f, 1f);
                    if (ix + 1 < n) px[iy * n + ix + 1] = new Color(0.16f, 0.12f, 0.08f, 1f);
                }
            }
            const int layers = 6;
            for (int layer = 0; layer < layers; layer++)
            {
                int count = 620 - layer * 60;
                float layerShade = Mathf.Lerp(0.5f, 1.12f, layer / (float)(layers - 1));
                for (int i = 0; i < count; i++)
                {
                    float a = Rr(0f, Mathf.PI * 2f);
                    float limit = 0.47f * (0.66f + 0.34f * VNoise(a / (Mathf.PI * 2f), 0.5f, 9, seed));
                    float rr = limit * Mathf.Sqrt(Rr(0f, 1f)) * Mathf.Lerp(1f, 0.82f, layer / (float)layers);
                    float xx = 0.5f + Mathf.Cos(a) * rr, yy = 0.5f + Mathf.Sin(a) * rr;
                    float shade = layerShade * (0.78f + 0.3f * yy) * Rr(0.88f, 1.1f);
                    Color col = LeafShades[r.Next(1, LeafShades.Length)] * shade;
                    float len = Rr(13f, 22f) * n / 512f;
                    DrawLeaf(px, n, n, xx * n, yy * n, len, len * Rr(0.38f, 0.55f), Rr(0f, Mathf.PI * 2f), col, false);
                }
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Clump of grass blades rooted along the bottom edge (v = 0), dark at the base and lighter at the tips.</summary>
        static Texture2D GrassTexture(int w, int h, int seed, bool dry)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var px = new Color[w * h];
            Color bg = dry ? new Color(0.45f, 0.38f, 0.22f, 0f) : new Color(0.16f, 0.22f, 0.07f, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            Color baseC = dry ? new Color(0.3f, 0.25f, 0.14f) : new Color(0.08f, 0.13f, 0.04f);
            Color tipC = dry ? new Color(0.78f, 0.68f, 0.44f) : new Color(0.42f, 0.52f, 0.17f);
            for (int b = 0; b < 85; b++)
            {
                float x0 = Rr(0.12f, 0.88f) * w;
                float bh = Mathf.Pow(Rr(0.2f, 1f), 0.7f) * h * 0.97f;
                float lean = Rr(-0.4f, 0.4f) * bh * (Mathf.Abs(x0 / w - 0.5f) * 1.6f + 0.3f) * Mathf.Sign(x0 / w - 0.5f + Rr(-0.15f, 0.15f));
                float w0 = Rr(2.2f, 4.5f) * w / 256f;
                float var = Rr(0.8f, 1.15f);
                Color mix = dry && r.NextDouble() < 0.25f ? new Color(0.5f, 0.55f, 0.3f) : Color.white;
                for (int y = 0; y < bh; y++)
                {
                    float t = y / bh;
                    float xc = x0 + lean * t * t;
                    float half = w0 * Mathf.Pow(1f - t, 0.8f) * 0.5f + 0.35f;
                    for (int x = Mathf.FloorToInt(xc - half); x <= Mathf.CeilToInt(xc + half); x++)
                    {
                        if (x < 0 || x >= w) continue;
                        float edge = Mathf.Abs(x - xc) / Mathf.Max(half, 0.01f);
                        if (edge > 1f) continue;
                        Color c = Color.Lerp(baseC, tipC, Mathf.Pow(t, 0.7f)) * var * (1f - edge * 0.25f);
                        if (mix != Color.white) c = Color.Lerp(c, mix * (0.6f + t * 0.6f), 0.5f);
                        c.a = 1f;
                        px[y * w + x] = c;
                    }
                }
                if (dry && r.NextDouble() < 0.3f)   // seed head
                {
                    float xc = x0 + lean, yc = bh - 6f;
                    for (int y = (int)(yc - 9); y < yc + 5; y++)
                    for (int x = (int)(xc - 3); x <= xc + 3; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h && ((x - xc) * (x - xc) / 6f + (y - yc + 2f) * (y - yc + 2f) / 40f) < 1f)
                            px[y * w + x] = new Color(0.62f, 0.52f, 0.33f, 1f);
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        // ============================================================ mesh helpers

        static void Bank(Mesh mesh)
        {
            if (meshBank == null) { AssetDatabase.CreateAsset(mesh, $"{Gen}/CityMeshes_{System.DateTime.Now.Ticks}.asset"); meshBank = mesh; }
            else AssetDatabase.AddObjectToAsset(mesh, meshBank);
        }

        static GameObject MeshObj(string n, Transform p, Mesh mesh, Material m, Vector3 pos, Quaternion rot, bool shadows = true)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = makeStatic;
            return go;
        }

        /// <summary>Alpha-cut-out cards (quads) with custom normals, used for leaves and grass.</summary>
        sealed class Cards
        {
            readonly List<Vector3> v = new(), n = new();
            readonly List<Vector2> uv = new();
            readonly List<int> t = new();

            public void Add(Vector3 bottomCenter, Vector3 halfRight, Vector3 up, System.Func<Vector3, Vector3> normalAt)
            {
                int i = v.Count;
                Vector3[] p = { bottomCenter - halfRight, bottomCenter + halfRight, bottomCenter + halfRight + up, bottomCenter - halfRight + up };
                foreach (var q in p) { v.Add(q); n.Add(normalAt(q)); }
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
                t.Add(i); t.Add(i + 2); t.Add(i + 1);
                t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>Flat-shaded quad lists per material (for the car shell).</summary>
        sealed class QuadAcc
        {
            public readonly Dictionary<Material, (List<Vector3> v, List<int> t)> byMat = new();

            public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                if (!m) return;
                if (!byMat.TryGetValue(m, out var q)) byMat[m] = q = (new List<Vector3>(), new List<int>());
                int i = q.v.Count;
                q.v.Add(a); q.v.Add(b); q.v.Add(c); q.v.Add(d);
                Vector3 nn = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
                if (Vector3.Dot(nn, outward) >= 0f) { q.t.Add(i); q.t.Add(i + 1); q.t.Add(i + 2); q.t.Add(i); q.t.Add(i + 2); q.t.Add(i + 3); }
                else { q.t.Add(i); q.t.Add(i + 2); q.t.Add(i + 1); q.t.Add(i); q.t.Add(i + 3); q.t.Add(i + 2); }
            }

            public void Emit(Transform parent)
            {
                foreach (var kv in byMat)
                {
                    var mesh = new Mesh { name = "CarShell", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(kv.Value.v);
                    mesh.SetTriangles(kv.Value.t, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    MeshObj("Shell_" + kv.Key.name, parent, mesh, kv.Key, Vector3.zero, Quaternion.identity);
                }
            }
        }

        // ============================================================ cars

        struct CarShape
        {
            public Vector2[] top;                // side silhouette: (z, roof/hood height), rear → front
            public float hw, belt, sill, yb, wheelR, wheelF, wheelB, roofHW, bPillar;
            public Vector2 wind, rear, side;     // z ranges: windscreen, rear window, side windows
        }

        static readonly CarShape[] CarShapes =
        {
            new() // saloon
            {
                top = new Vector2[] { new(-2.22f, 0.6f), new(-2.18f, 0.86f), new(-1.95f, 0.97f), new(-1.1f, 1f), new(-0.5f, 1.42f),
                    new(0.55f, 1.46f), new(1.05f, 1.03f), new(1.95f, 0.92f), new(2.18f, 0.82f), new(2.24f, 0.6f) },
                hw = 0.9f, belt = 0.98f, sill = 0.46f, yb = 0.27f, wheelR = 0.33f, wheelF = 1.38f, wheelB = -1.38f, roofHW = 0.66f, bPillar = 0f,
                wind = new(0.6f, 1f), rear = new(-1.05f, -0.55f), side = new(-1.02f, 1f),
            },
            new() // hatchback
            {
                top = new Vector2[] { new(-1.98f, 0.58f), new(-1.95f, 0.92f), new(-1.85f, 1.32f), new(-1.6f, 1.45f), new(0.4f, 1.47f),
                    new(0.95f, 1.02f), new(1.75f, 0.9f), new(1.95f, 0.8f), new(2f, 0.58f) },
                hw = 0.86f, belt = 0.98f, sill = 0.46f, yb = 0.27f, wheelR = 0.31f, wheelF = 1.28f, wheelB = -1.3f, roofHW = 0.64f, bPillar = -0.25f,
                wind = new(0.46f, 0.92f), rear = new(-1.93f, -1.63f), side = new(-1.62f, 0.92f),
            },
            new() // van / SUV
            {
                top = new Vector2[] { new(-2.3f, 0.62f), new(-2.27f, 1.02f), new(-2.22f, 1.72f), new(-2f, 1.8f), new(0.85f, 1.82f),
                    new(1.4f, 1.2f), new(2.1f, 1.06f), new(2.28f, 0.95f), new(2.32f, 0.64f) },
                hw = 0.95f, belt = 1.12f, sill = 0.52f, yb = 0.34f, wheelR = 0.37f, wheelF = 1.5f, wheelB = -1.5f, roofHW = 0.78f, bPillar = 0.2f,
                wind = new(0.9f, 1.36f), rear = new(-2.27f, -2.17f), side = new(-1.98f, 1.36f),
            },
        };

        static float CarTop(in CarShape s, float z)
        {
            var k = s.top;
            if (z <= k[0].x) return k[0].y;
            for (int i = 0; i < k.Length - 1; i++)
                if (z <= k[i + 1].x) return Mathf.Lerp(k[i].y, k[i + 1].y, Mathf.InverseLerp(k[i].x, k[i + 1].x, z));
            return k[k.Length - 1].y;
        }

        /// <summary>Closed cross-section of the body at z (15 points, right side mirrored), plus greenhouse height.</summary>
        static Vector3[] CarSection(in CarShape s, float z, out float glassH, out float axisY)
        {
            float z0 = s.top[0].x, z1 = s.top[s.top.Length - 1].x;
            float yt = CarTop(s, z);
            float endF = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Min(z - z0, z1 - z) / 0.45f);
            float hw = s.hw * (1f - 0.09f * endF);
            float g = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.belt + 0.02f, s.belt + 0.25f, yt));
            float hwTop = Mathf.Lerp(hw - 0.05f, s.roofHW, g);
            float crown = Mathf.Lerp(0.03f, 0.05f, g);
            float yb = s.yb;
            foreach (float wz in new[] { s.wheelF, s.wheelB })
            {
                float dz = z - wz, ar = s.wheelR + 0.08f;
                if (Mathf.Abs(dz) < ar) yb = Mathf.Max(yb, s.wheelR + Mathf.Sqrt(ar * ar - dz * dz));
            }
            float belt = Mathf.Min(s.belt, yt - 0.05f);
            float sill = Mathf.Min(Mathf.Max(s.sill, yb + 0.03f), belt - 0.02f);
            glassH = yt - belt;
            axisY = (yb + yt) * 0.5f;

            var T0 = new Vector3(hwTop, yt - crown, z);
            var T1 = new Vector3(hwTop * 0.82f, yt - crown * 0.55f, z);
            var T2 = new Vector3(0f, yt, z);
            var B = new Vector3(hw, belt, z);
            var G1 = Vector3.Lerp(B, T0, 0.07f);
            var G2 = Vector3.Lerp(B, T0, 0.88f);
            var S = new Vector3(hw, sill, z);
            var D = new Vector3(hw * 0.95f, yb, z);
            Vector3 M(Vector3 p) => new(-p.x, p.y, p.z);
            return new[] { T0, T1, T2, M(T1), M(T0), M(G2), M(G1), M(B), M(S), M(D), D, S, B, G1, G2 };
        }

        /// <summary>A wrecked car, facing +z in its own frame. Keeps the old signature so the EP.0 POIs still work.</summary>
        static void Car(Transform parent, Vector3 pos, float yaw, int paint, bool tipped)
        {
            var r = new System.Random(rng.Next());
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            bool Ch(float p) => r.NextDouble() < p;
            var s = CarShapes[r.Next(CarShapes.Length)];
            var paintM = mCarPaintT[paint % mCarPaintT.Length];
            var c = Group("Car", parent);

            // tyres: 0 ok, 1 flat, 2 gone (resting on the brake disc). Order: FL FR RL RR (L = -x).
            var state = new int[4];
            var drop = new float[4];
            for (int i = 0; i < 4; i++)
            {
                double q = r.NextDouble();
                state[i] = q < 0.6 ? 0 : q < 0.88 ? 1 : 2;
                drop[i] = state[i] == 0 ? 0f : state[i] == 1 ? 0.07f : 0.15f;
            }
            float dF = (drop[0] + drop[1]) * 0.5f, dB = (drop[2] + drop[3]) * 0.5f, dL = (drop[0] + drop[2]) * 0.5f, dR = (drop[1] + drop[3]) * 0.5f;
            float pitch = Mathf.Atan2(dF - dB, s.wheelF - s.wheelB) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2(dL - dR, s.hw * 1.7f) * Mathf.Rad2Deg + (tipped ? 12f : 0f);
            float lift = -(dF + dB) * 0.5f + (tipped ? s.hw * Mathf.Sin(12f * Mathf.Deg2Rad) * 0.9f : 0f);
            c.localPosition = pos + Vector3.up * lift;
            c.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, roll);

            // windows: null = smashed out (hole)
            Material Glass(float p) => Ch(p) ? null : mCarGlass;
            var windM = Glass(0.15f);
            var rearM = Glass(0.3f);
            var sideM = new[] { Glass(0.45f), Glass(0.45f), Glass(0.45f), Glass(0.45f) };   // L-front, R-front, L-rear, R-rear

            // ---- body shell
            var acc = new QuadAcc();
            float z0 = s.top[0].x, z1 = s.top[s.top.Length - 1].x;
            const int N = 110;
            var secs = new Vector3[N + 1][];
            var gh = new float[N + 1];
            var ax = new float[N + 1];
            for (int k = 0; k <= N; k++) secs[k] = CarSection(s, Mathf.Lerp(z0, z1, k / (float)N), out gh[k], out ax[k]);

            const float inset = 0.035f;
            for (int k = 0; k < N; k++)
            {
                float zm = Mathf.Lerp(z0, z1, (k + 0.5f) / N);
                float g = Mathf.Min(gh[k], gh[k + 1]);
                var axis = new Vector3(0f, (ax[k] + ax[k + 1]) * 0.5f, zm);
                for (int e = 0; e < 15; e++)
                {
                    int e1 = (e + 1) % 15;
                    Material m = paintM, lining = mInterior;
                    bool glassEdge = false;
                    if (e == 1 || e == 2)
                    {
                        if (zm > s.wind.x + inset && zm < s.wind.y - inset) { m = windM; glassEdge = true; }
                        else if (zm > s.rear.x + inset * 0.5f && zm < s.rear.y - inset) { m = rearM; glassEdge = true; }
                    }
                    else if ((e == 5 || e == 13) && g > 0.16f && zm > s.side.x + inset && zm < s.side.y - inset && Mathf.Abs(zm - s.bPillar) > 0.05f)
                    {
                        int idx = (e == 5 ? 0 : 1) + (zm < s.bPillar ? 2 : 0);
                        m = sideM[idx];
                        glassEdge = true;
                    }
                    else if (e == 8 || e == 10) m = mCarRustT;
                    else if (e == 9) { m = mCarUnder; lining = null; }

                    if (glassEdge)
                    {
                        if (m == null) continue;      // smashed: leave a hole to see the cabin
                        lining = mCarGlass;
                    }
                    Vector3 a = secs[k][e], b = secs[k][e1], cc = secs[k + 1][e1], d = secs[k + 1][e];
                    Vector3 mid = (a + b + cc + d) * 0.25f;
                    acc.Quad(m, a, b, cc, d, mid - axis);
                    if (lining) acc.Quad(lining, a, b, cc, d, axis - mid);
                }
            }
            // end caps
            foreach (int k in new[] { 0, N })
            {
                var sec = secs[k];
                var ctr = new Vector3(0f, ax[k], sec[0].z);
                var outward = new Vector3(0f, 0f, k == 0 ? -1f : 1f);
                for (int e = 0; e < 15; e++)
                    acc.Quad(e == 9 ? mCarUnder : paintM, sec[e], sec[(e + 1) % 15], ctr, ctr, outward);
            }
            acc.Emit(c);

            // ---- trim
            float zF = z1, zB = z0, hw = s.hw;
            float bumperDrop = Ch(0.2f) ? Rr(8f, 25f) : 0f;
            Box("BumperF", c, new Vector3(0f, s.yb + 0.12f - bumperDrop * 0.004f, zF - 0.01f), new Vector3(hw * 1.74f, 0.14f, 0.12f), mChrome, new Vector3(0f, 0f, bumperDrop), false);
            Box("BumperR", c, new Vector3(0f, s.yb + 0.14f, zB + 0.01f), new Vector3(hw * 1.74f, 0.14f, 0.12f), mChrome, null, false);
            Box("Grille", c, new Vector3(0f, s.yb + 0.3f, zF + 0.005f), new Vector3(hw * 0.95f, 0.17f, 0.04f), mInterior, null, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                float lampY = CarTop(s, zF - 0.06f) - 0.12f;
                if (!Ch(0.25f)) Box("HeadLamp", c, new Vector3(sx * hw * 0.68f, lampY, zF - 0.03f), new Vector3(0.36f, 0.13f, 0.08f), mGlassOld, null, false);
                else Box("LampHole", c, new Vector3(sx * hw * 0.68f, lampY, zF - 0.03f), new Vector3(0.34f, 0.12f, 0.07f), mInterior, null, false);
                Box("TailLamp", c, new Vector3(sx * hw * 0.7f, CarTop(s, zB + 0.06f) - 0.14f, zB + 0.03f), new Vector3(0.38f, 0.14f, 0.07f), mTailLight, null, false);
                if (!Ch(0.4f))
                    Box("Mirror", c, new Vector3(sx * (hw + 0.07f), s.belt + 0.08f, s.wind.y - 0.08f), new Vector3(0.13f, 0.1f, 0.06f), paintM, new Vector3(0f, sx * 12f, 0f), false);
                // door shut-lines and handles
                float doorH = s.belt - s.sill - 0.04f, doorY = (s.belt + s.sill) * 0.5f;
                foreach (float dz in new[] { s.side.y + 0.02f, s.bPillar, s.side.x + 0.04f })
                    Box("DoorSeam", c, new Vector3(sx * (hw + 0.002f), doorY, dz), new Vector3(0.008f, doorH, 0.014f), mInterior, null, false);
                foreach (float hz in new[] { s.bPillar + 0.14f, s.side.x + 0.2f })
                    Box("Handle", c, new Vector3(sx * (hw + 0.008f), s.belt - 0.09f, hz), new Vector3(0.016f, 0.03f, 0.15f), mChrome, null, false);
            }
            Box("PlateF", c, new Vector3(0f, s.yb + 0.15f, zF + 0.055f), new Vector3(0.48f, 0.11f, 0.01f), mSignT[2], new Vector3(0f, 0f, bumperDrop), false);
            Box("PlateR", c, new Vector3(0f, s.yb + 0.36f, zB - 0.005f), new Vector3(0.48f, 0.11f, 0.01f), mSignT[2], null, false);

            // ---- cabin (seen through the smashed windows)
            float floorY = s.sill + 0.02f;
            Box("Floor", c, new Vector3(0f, floorY, (s.side.x + s.side.y) * 0.5f), new Vector3(hw * 1.8f, 0.04f, s.side.y - s.side.x), mInterior, null, false);
            Box("Dash", c, new Vector3(0f, s.belt - 0.04f, s.wind.y - 0.18f), new Vector3(hw * 1.78f, 0.22f, 0.4f), mInterior, null, false);
            Cyl("Steering", c, new Vector3(-0.38f, s.belt + 0.06f, s.wind.y - 0.45f), new Vector3(0.36f, 0.015f, 0.36f), mTire, new Vector3(60f, 0f, 0f), false);
            foreach (float sx in new[] { -0.38f, 0.38f })
            {
                Box("Seat", c, new Vector3(sx, floorY + 0.16f, s.bPillar + 0.32f), new Vector3(0.5f, 0.14f, 0.48f), mSeat, null, false);
                Box("SeatBack", c, new Vector3(sx, floorY + 0.5f, s.bPillar + 0.05f), new Vector3(0.5f, 0.62f, 0.13f), mSeat, new Vector3(-12f, 0f, 0f), false);
            }
            if (s.bPillar - s.side.x > 0.7f)
            {
                Box("RearSeat", c, new Vector3(0f, floorY + 0.16f, s.side.x + 0.45f), new Vector3(hw * 1.6f, 0.14f, 0.5f), mSeat, null, false);
                Box("RearBack", c, new Vector3(0f, floorY + 0.48f, s.side.x + 0.14f), new Vector3(hw * 1.6f, 0.58f, 0.13f), mSeat, new Vector3(-14f, 0f, 0f), false);
            }

            // ---- wheels
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, wz = i < 2 ? s.wheelF : s.wheelB, R = s.wheelR;
                float wx = sx * (hw - 0.13f);
                if (state[i] == 2)
                {
                    Cyl("BrakeDisc", c, new Vector3(wx, R, wz), new Vector3(R * 1.15f, 0.03f, R * 1.15f), mRust, new Vector3(0f, 0f, 90f), false);
                    continue;
                }
                float d = drop[i];
                float cy = R + d * 0.5f, halfH = R - d * 0.5f;
                Cyl("Tyre", c, new Vector3(wx, cy, wz), new Vector3(halfH * 2f, 0.11f, R * 2f), mTire, new Vector3(0f, 0f, 90f), false);
                Cyl("Rim", c, new Vector3(wx + sx * 0.012f, R + d * 0.15f, wz), new Vector3(R * 1.15f, 0.105f, R * 1.15f), mChrome, new Vector3(0f, 0f, 90f), false);
                Cyl("Hub", c, new Vector3(wx + sx * 0.03f, R + d * 0.15f, wz), new Vector3(R * 0.45f, 0.1f, R * 0.45f), mRust, new Vector3(0f, 0f, 90f), false);
            }

            // ---- nature taking it back
            float roofZ = (s.wind.x + s.rear.y) * 0.5f;
            if (Ch(0.75f))
                Prim(PrimitiveType.Quad, "RoofMoss", c, new Vector3(Rr(-0.1f, 0.1f), CarTop(s, roofZ) + 0.012f, roofZ), new Vector3(Rr(0.7f, 1.1f), Rr(0.9f, 1.5f), 1f),
                    mDecalMoss, new Vector3(90f, Rr(0f, 360f), 0f), false);
            if (Ch(0.6f))
            {
                float hz = (s.wind.y + zF) * 0.5f;
                Prim(PrimitiveType.Quad, "HoodMoss", c, new Vector3(Rr(-0.3f, 0.3f), CarTop(s, hz) + 0.015f, hz), new Vector3(Rr(0.5f, 0.9f), Rr(0.5f, 0.9f), 1f),
                    mDecalMoss, new Vector3(90f, Rr(0f, 360f), 0f), false);
            }
            int tufts = r.Next(2, 6);
            for (int i = 0; i < tufts; i++)
            {
                float sx = Ch(0.5f) ? -1f : 1f;
                var p = new Vector3(sx * (hw + Rr(0.05f, 0.35f)), -lift, Ch(0.5f) ? s.wheelF + Rr(-0.4f, 0.4f) : s.wheelB + Rr(-0.4f, 0.4f));
                GrassTuft(c, p, Ch(0.3f) ? mGrassDry : mGrass, r.Next(4, 8));
            }

            var col = c.gameObject.AddComponent<BoxCollider>();
            float roofTop = 0f;
            foreach (var k in s.top) roofTop = Mathf.Max(roofTop, k.y);
            col.center = new Vector3(0f, (s.yb + roofTop) * 0.5f, (z0 + z1) * 0.5f);
            col.size = new Vector3(hw * 2f, roofTop - s.yb, z1 - z0);
            MergeGroup(c, "Car");
        }

        // ============================================================ trees, bushes, grass

        static void Limb(Transform t, Vector3 origin, Vector3 dir, float len, float r0, float r1)
        {
            var mesh = MeshGen.Taper("Limb", len, r0, r1);
            MeshObj("Limb", t, mesh, mBarkT, origin, Quaternion.FromToRotation(Vector3.down, dir.normalized));
        }

        static Vector3 RandDir(System.Random r, float elevMin, float elevMax, float yaw)
        {
            float elev = Mathf.Lerp(elevMin, elevMax, (float)r.NextDouble());
            return Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(elev, 0f, 0f) * Vector3.up;
        }

        /// <summary>Branching tree. kind 0 = full canopy, 1 = thin canopy, 2 = dead (bare branches). Not merged — the caller merges.</summary>
        static Transform Tree(Transform parent, Vector3 pos, float h, int kind, float trunkR = 0f)
        {
            var r = new System.Random(rng.Next());
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var t = Group("Tree", parent);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, Rr(0f, 360f), 0f);

            float r0 = trunkR > 0f ? trunkR : h * Rr(0.03f, 0.042f);
            var lean = new Vector3(Rr(-0.1f, 0.1f), 1f, Rr(-0.1f, 0.1f)).normalized;
            float trunkLen = h * Rr(0.48f, 0.58f);
            Limb(t, Vector3.zero, lean, trunkLen, r0 * 1.1f, r0 * 0.62f);
            Vector3 top = lean * trunkLen;
            var leader = (lean + new Vector3(Rr(-0.25f, 0.25f), 0f, Rr(-0.25f, 0.25f))).normalized;
            float leaderLen = h - trunkLen - h * 0.12f;
            Limb(t, top - lean * 0.1f, leader, leaderLen, r0 * 0.62f, r0 * 0.2f);
            // root flare
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * 360f + Rr(-20f, 20f);
                Limb(t, Vector3.up * r0 * 1.6f, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.55f, 1f), r0 * 2.4f, r0 * 0.6f, r0 * 0.2f);
            }

            var tips = new List<Vector3> { top - lean * 0.1f + leader * leaderLen };
            int nb = r.Next(4, 7);
            for (int i = 0; i < nb; i++)
            {
                float hh = Rr(0.7f, 1f) * trunkLen;
                Vector3 o = lean * hh;
                var dir = RandDir(r, 35f, 65f, i / (float)nb * 360f + Rr(-25f, 25f));
                float len = h * Rr(0.26f, 0.38f);
                float br = r0 * Rr(0.42f, 0.55f);
                Limb(t, o, dir, len, br, br * 0.3f);
                tips.Add(o + dir * len);
                int subs = kind == 2 ? 3 : 2;
                for (int k = 0; k < subs; k++)
                {
                    Vector3 so = o + dir * len * Rr(0.4f, 0.8f);
                    var sd = (dir + RandDir(r, 50f, 100f, Rr(0f, 360f)) * 0.9f).normalized;
                    float sl = len * Rr(0.35f, 0.55f);
                    Limb(t, so, sd, sl, br * 0.45f, br * 0.15f);
                    tips.Add(so + sd * sl);
                }
            }

            var cap = t.gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, trunkLen * 0.5f, 0f);
            cap.radius = r0 * 1.1f;
            cap.height = trunkLen;
            if (kind == 2) return t;

            // canopy: crossed leaf cards around the branch tips; normals point out of the crown so it shades like a volume
            Vector3 cc = Vector3.zero;
            foreach (var p in tips) cc += p;
            cc /= tips.Count;
            cc.y -= h * 0.05f;
            var cards = new Cards();
            Vector3 NormalAt(Vector3 p) => ((p - cc).normalized + Vector3.up * 0.45f).normalized;
            int per = kind == 0 ? 4 : 3;
            float sz = kind == 0 ? 1f : 0.75f;
            foreach (var tip in tips)
            {
                int clusters = kind == 0 ? 4 : 2;
                for (int q = 0; q < clusters; q++)
                {
                    float size = h * Rr(0.12f, 0.19f) * sz;
                    Vector3 center = tip + new Vector3(Rr(-1f, 1f), Rr(-0.3f, 0.9f), Rr(-1f, 1f)) * size * 1.1f;
                    for (int k = 0; k < per; k++)
                    {
                        var rot = Quaternion.Euler(Rr(-40f, 40f), Rr(0f, 360f), Rr(-25f, 25f));
                        Vector3 up = rot * Vector3.up * size, hr = rot * Vector3.right * size * 0.5f;
                        Vector3 jitter = new Vector3(Rr(-1f, 1f), Rr(-0.6f, 0.6f), Rr(-1f, 1f)) * size * 0.25f;
                        cards.Add(center + jitter - up * 0.5f, hr, up, NormalAt);
                    }
                }
            }
            if (kind == 0)   // fill the middle of the crown
                for (int k = 0; k < 16; k++)
                {
                    float size = h * Rr(0.15f, 0.22f);
                    var rot = Quaternion.Euler(Rr(-30f, 30f), Rr(0f, 360f), Rr(-20f, 20f));
                    Vector3 up = rot * Vector3.up * size, hr = rot * Vector3.right * size * 0.5f;
                    Vector3 p = cc + new Vector3(Rr(-1f, 1f), Rr(-0.3f, 0.8f), Rr(-1f, 1f)) * h * 0.18f;
                    cards.Add(p - up * 0.5f, hr, up, NormalAt);
                }
            var fm = kind == 0 ? mFoliage[r.Next(3)] : mFoliage[Rr(0f, 1f) < 0.5f ? 3 : 2];
            MeshObj("Foliage", t, cards.ToMesh("Foliage"), fm, Vector3.zero, Quaternion.identity);
            return t;
        }

        /// <summary>Bare or nearly bare tree, merged on its own (used in the empty lot).</summary>
        static Transform DeadTree(Transform parent, Vector3 pos, float h)
        {
            var t = Tree(parent, pos, h * 1.15f, Chance(0.5f) ? 2 : 1);
            MergeGroup(t, "DeadTree");
            return t;
        }

        static void Bush(Transform parent, Vector3 pos, float size)
        {
            var r = new System.Random(rng.Next());
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var b = Group("Bush", parent);
            b.localPosition = pos;
            var cards = new Cards();
            var cc = new Vector3(0f, size * 0.1f, 0f);
            Vector3 NormalAt(Vector3 p) => ((p - cc).normalized + Vector3.up * 0.6f).normalized;
            int n = r.Next(7, 11);
            for (int k = 0; k < n; k++)
            {
                float s = size * Rr(0.6f, 0.95f);
                var rot = Quaternion.Euler(Rr(-25f, 25f), Rr(0f, 360f), Rr(-15f, 15f));
                Vector3 up = rot * Vector3.up * s * 0.8f, hr = rot * Vector3.right * s * 0.5f;
                Vector3 p = new Vector3(Rr(-0.45f, 0.45f) * size, Rr(-0.05f, 0.1f) * size, Rr(-0.45f, 0.45f) * size);
                cards.Add(p, hr, up, NormalAt);
            }
            MeshObj("BushLeaves", b, cards.ToMesh("Bush"), mFoliage[r.Next(mFoliage.Length - 1)], Vector3.zero, Quaternion.identity);
        }

        static Mesh[] TuftMeshes(bool dry)
        {
            ref Mesh[] arr = ref dry ? ref tuftDryMeshes : ref tuftMeshes;
            if (arr != null) return arr;
            var r = new System.Random(dry ? 202 : 101);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            arr = new Mesh[6];
            for (int i = 0; i < arr.Length; i++)
            {
                var cards = new Cards();
                int n = 3;
                float a0 = Rr(0f, 180f);
                for (int k = 0; k < n; k++)
                {
                    float w = Rr(0.45f, 0.75f), h = Rr(0.32f, 0.6f);
                    var rot = Quaternion.Euler(0f, a0 + k * 180f / n + Rr(-12f, 12f), 0f);
                    Vector3 off = new Vector3(Rr(-0.06f, 0.06f), 0f, Rr(-0.06f, 0.06f));
                    cards.Add(off, rot * Vector3.right * w * 0.5f, rot * Quaternion.Euler(Rr(-10f, 10f), 0f, 0f) * Vector3.up * h,
                        p => (Vector3.up * 0.85f + new Vector3(p.x, 0f, p.z).normalized * 0.35f).normalized);
                }
                arr[i] = cards.ToMesh($"Tuft{(dry ? "Dry" : "")}{i}");
                Bank(arr[i]);
            }
            return arr;
        }

        /// <summary>Clump of cut-out grass (shared banked meshes). `m` picks green or dry; `blades` scales the clump.</summary>
        static void GrassTuft(Transform parent, Vector3 pos, Material m, int blades)
        {
            bool dry = m == mGrassDry;
            var arr = TuftMeshes(dry);
            var go = MeshObj("Tuft", parent, arr[rng.Next(arr.Length)], dry ? mGrassDryC : mGrassC, pos, Quaternion.Euler(0f, R(0f, 360f), 0f), false);
            float s = R(0.8f, 1.15f) * (0.7f + blades * 0.06f);
            go.transform.localScale = new Vector3(s, s * R(0.8f, 1.25f), s);
        }
    }
}
