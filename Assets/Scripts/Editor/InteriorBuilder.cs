using System.Collections.Generic;
using Civ;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>Debris, litter and the two enterable buildings of EP.0 (corner shop + supermarket):
    /// storefronts in the street style, textured interiors, cartons, shelves, ivy.</summary>
    public static partial class EP1SceneBuilder
    {
        // shared by EP.1 and EP.0 (rubble, litter)
        static Material mRubbleConc0, mRubbleConc1, mRubbleBrick, mPaper, mBottleGreen, mBottleBrown, mBagWhite;
        static Material[] mCanLabel;
        static Mesh[] chunkMeshes;
        // EP.0 interiors
        static Material mWainscot, mCeilingTileT, mMartWallT, mMartFloorT, mPosterA, mPosterB, mTube, mLaminate, mWoodDark;

        // ============================================================ materials

        /// <summary>Called from CreateMaterials, after the city/road materials exist.</summary>
        static void CreateDebrisMaterials()
        {
            var coA = (Texture2D)mConcreteT.GetTexture("_BaseMap");
            var coN = (Texture2D)mConcreteT.GetTexture("_BumpMap");
            var brA = (Texture2D)mBrickT[0].GetTexture("_BaseMap");
            var brN = (Texture2D)mBrickT[0].GetTexture("_BumpMap");
            mRubbleConc0 = MeshTexMat("RubbleConcrete0", coA, coN, new Color(0.92f, 0.9f, 0.86f));
            mRubbleConc1 = MeshTexMat("RubbleConcrete1", coA, coN, new Color(0.66f, 0.64f, 0.6f));
            mRubbleBrick = MeshTexMat("RubbleBrick", brA, brN, new Color(0.95f, 0.9f, 0.86f));

            mPaper = MeshTexMat("LitterPaper", SaveTex(PaperTexture(128, 91), "Paper"), null, Color.white, 0.05f);
            mCanLabel = new[]
            {
                MeshTexMat("CanLabelRed", SaveTex(LabelTexture(128, new Color(0.55f, 0.16f, 0.12f), 92), "CanLabelRed"), null, Color.white, 0.35f),
                MeshTexMat("CanLabelGreen", SaveTex(LabelTexture(128, new Color(0.2f, 0.38f, 0.22f), 93), "CanLabelGreen"), null, Color.white, 0.35f),
                MeshTexMat("CanLabelBlue", SaveTex(LabelTexture(128, new Color(0.18f, 0.28f, 0.48f), 94), "CanLabelBlue"), null, Color.white, 0.35f),
                MeshTexMat("CanLabelYellow", SaveTex(LabelTexture(128, new Color(0.7f, 0.55f, 0.16f), 95), "CanLabelYellow"), null, Color.white, 0.35f),
            };
            mBottleGreen = Mat("BottleGreen", new Color(0.12f, 0.26f, 0.15f), 0.88f, 0.1f);
            mBottleBrown = Mat("BottleBrown", new Color(0.26f, 0.14f, 0.06f), 0.88f, 0.1f);
            mBagWhite = Mat("PlasticBag", new Color(0.62f, 0.62f, 0.58f), 0.45f);

            chunkMeshes = new Mesh[8];
            for (int i = 0; i < chunkMeshes.Length; i++)
            {
                chunkMeshes[i] = ChunkMesh(1000 + i);
                Bank(chunkMeshes[i]);
            }
        }

        /// <summary>EP.0 only: shop / supermarket surfaces.</summary>
        static void CreateInteriorMaterials()
        {
            var tileA = SaveTex(FloorTileTexture(512, 8, new Color(0.56f, 0.53f, 0.48f), new Color(0.44f, 0.42f, 0.4f), 201, out var tileH), "ShopTileAlbedo");
            var tileN = SaveTex(NormalFromHeight(tileH, 512, 4f), "ShopTileNormal");
            mShopFloor = TexMat("ShopFloorT", tileA, tileN, Color.white, 2.4f, 0.22f);
            var mtA = SaveTex(FloorTileTexture(512, 6, new Color(0.7f, 0.68f, 0.62f), new Color(0.62f, 0.6f, 0.56f), 202, out var mtH), "MartTileAlbedo");
            var mtN = SaveTex(NormalFromHeight(mtH, 512, 4f), "MartTileNormal");
            mMartFloorT = TexMat("MartFloorT", mtA, mtN, Color.white, 3.6f, 0.3f);

            var wA = SaveTex(PeelWallTexture(512, new Color(0.62f, 0.66f, 0.6f), 203, out var wH), "ShopWallAlbedo");
            var wN = SaveTex(NormalFromHeight(wH, 512, 3f), "ShopWallNormal");
            mShopWall = TexMat("ShopWallT", wA, wN, Color.white, 3f);
            var mwA = SaveTex(PeelWallTexture(512, new Color(0.78f, 0.77f, 0.72f), 204, out var mwH), "MartWallAlbedo");
            var mwN = SaveTex(NormalFromHeight(mwH, 512, 3f), "MartWallNormal");
            mMartWallT = TexMat("MartWallT", mwA, mwN, Color.white, 3f);
            mWainscot = TexMat("Wainscot", wA, wN, new Color(0.48f, 0.62f, 0.6f), 3f, 0.2f);

            var ceA = SaveTex(CeilingTileTexture(512, 205, out var ceH), "CeilingTileAlbedo");
            var ceN = SaveTex(NormalFromHeight(ceH, 512, 3f), "CeilingTileNormal");
            mCeilingTileT = TexMat("CeilingTileT", ceA, ceN, Color.white, 2.4f);

            mCardboard = MeshTexMat("CardboardT", SaveTex(CardboardTexture(256, 206), "Cardboard"), null, Color.white, 0.04f);
            mPosterA = CutoutMat("PosterA", SaveTex(PosterTexture(128, 180, 207, new Color(0.7f, 0.62f, 0.46f), new Color(0.6f, 0.2f, 0.15f)), "PosterA"), Color.white);
            mPosterB = CutoutMat("PosterB", SaveTex(PosterTexture(128, 180, 208, new Color(0.56f, 0.62f, 0.64f), new Color(0.15f, 0.3f, 0.45f)), "PosterB"), Color.white);
            mTube = Mat("FluoTube", new Color(0.78f, 0.78f, 0.74f), 0.5f);
            mLaminate = Mat("Laminate", new Color(0.55f, 0.5f, 0.42f), 0.3f);
            mWoodDark = Mat("WoodDark", new Color(0.22f, 0.15f, 0.1f), 0.12f);
            mSignText = new Material(Shader.Find("Civ/WorldText"));
            AssetDatabase.CreateAsset(mSignText, $"{Gen}/Materials/SignText.mat");
        }

        static Material MeshTexMat(string name, Texture2D albedo, Texture2D normal, Color tint, float smooth = 0.05f)
        {
            var m = Mat(name, tint, smooth);
            m.SetTexture("_BaseMap", albedo);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ============================================================ textures

        static Texture2D NewTex(int w, int h, bool mips = true) =>
            new Texture2D(w, h, TextureFormat.RGBA32, mips) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };

        /// <summary>Square floor tiles with dark grout, per-tile tone, cracks, a few missing tiles and drifted dirt.</summary>
        static Texture2D FloorTileTexture(int n, int tiles, Color a, Color b, int seed, out float[] height)
        {
            var t = NewTex(n, n);
            var px = new Color[n * n];
            height = new float[n * n];
            float cell = n / (float)tiles;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float tx = u * tiles, ty = v * tiles;
                int ix = Mathf.FloorToInt(tx), iy = Mathf.FloorToInt(ty);
                float fx = tx - ix, fy = ty - iy;
                float edgePx = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy)) * cell;
                float th = Hash(ix % tiles, iy % tiles, seed);
                float fine = Fbm(u, v, 32, 3, seed + 1);
                Color c = Color.Lerp(a, b, th) * (0.9f + 0.16f * fine);
                float h = 0.8f + (fine - 0.5f) * 0.1f;
                if (VNoise(u, v, 160, seed + 2) > 0.78f) c *= 0.82f;                       // terrazzo grit
                bool missing = Hash(ix % tiles, iy % tiles, seed + 3) < 0.05f;
                if (missing)
                {
                    float m = Fbm(u, v, 16, 4, seed + 4);
                    c = new Color(0.25f, 0.24f, 0.22f) * (0.8f + 0.4f * m);
                    h = 0.35f + m * 0.1f;
                }
                float cr = Mathf.Abs(VNoise(u, v, 12, seed + 5) - 0.5f) + Mathf.Abs(VNoise(u, v, 24, seed + 6) - 0.5f) * 0.5f;
                if (cr < 0.012f && !missing) { c *= 0.5f; h -= 0.3f; }
                if (edgePx < 1.6f && !missing) { c = new Color(0.2f, 0.19f, 0.17f); h = 0.45f; }
                else if (edgePx < 3f && !missing) c *= 0.9f;                                 // bevel
                float dirt = Fbm(u, v, 3, 4, seed + 7);
                c *= Mathf.Lerp(0.55f, 1.05f, Mathf.SmoothStep(0.25f, 0.7f, dirt));
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Old painted plaster: the paint has flaked off in patches, rain has run down it, mildew in places.</summary>
        static Texture2D PeelWallTexture(int n, Color paint, int seed, out float[] height)
        {
            var t = NewTex(n, n);
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float pl = Fbm(u, v, 16, 4, seed);
                Color plaster = Color.Lerp(paint, new Color(0.6f, 0.58f, 0.53f), 0.6f) * (0.9f + 0.15f * pl);
                float cover = Fbm(u, v, 12, 4, seed + 1);
                Color c;
                float h;
                if (cover < 0.3f) { c = plaster; h = 0.55f + pl * 0.1f; }
                else
                {
                    c = paint * (0.9f + 0.14f * Fbm(u, v, 12, 3, seed + 2));
                    h = 0.8f;
                    if (cover < 0.315f) { c *= 1.06f; h = 0.9f; }                                // lifted paint edge
                }
                float streak = VNoise(u, 0.5f, 40, seed + 3) * Fbm(u, v, 2, 3, seed + 4);
                c *= Mathf.Lerp(1f, 0.68f, Mathf.SmoothStep(0.25f, 0.55f, streak));
                float mold = Fbm(u, v, 6, 4, seed + 5);
                if (mold > 0.68f) c = Color.Lerp(c, new Color(0.3f, 0.33f, 0.24f), Mathf.SmoothStep(0.68f, 0.85f, mold) * 0.45f);
                float cr = Mathf.Abs(VNoise(u, v, 10, seed + 6) - 0.5f) + Mathf.Abs(VNoise(u, v, 20, seed + 7) - 0.5f) * 0.5f;
                if (cr < 0.01f) { c *= 0.55f; h -= 0.25f; }
                c *= Mathf.Lerp(0.78f, 1.04f, Fbm(u, v, 2, 3, seed + 8));
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Suspended ceiling: 60 cm fibre tiles on a metal T-grid, brown water rings, a few tiles gone.</summary>
        static Texture2D CeilingTileTexture(int n, int seed, out float[] height)
        {
            var t = NewTex(n, n);
            var px = new Color[n * n];
            height = new float[n * n];
            const int tiles = 4;
            float cell = n / (float)tiles;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float tx = u * tiles, ty = v * tiles;
                int ix = Mathf.FloorToInt(tx), iy = Mathf.FloorToInt(ty);
                float fx = tx - ix, fy = ty - iy;
                float edgePx = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy)) * cell;
                float fib = VNoise(u, v, 128, seed);
                Color c = new Color(0.72f, 0.7f, 0.64f) * (0.9f + 0.12f * fib);
                float h = 0.7f + fib * 0.1f;
                if (VNoise(u, v, 96, seed + 1) > 0.75f) c *= 0.85f;                          // fissures
                float ring = Fbm(u, v, 4, 4, seed + 2);
                if (ring > 0.64f)
                {
                    float k = Mathf.SmoothStep(0.64f, 0.78f, ring);
                    c = Color.Lerp(c, new Color(0.5f, 0.42f, 0.3f), k * 0.35f);
                    if (Mathf.Abs(ring - 0.67f) < 0.008f) c *= 0.75f;                           // tide line
                }
                if (Hash(ix, iy, seed + 3) < 0.12f) { c = new Color(0.03f, 0.03f, 0.03f); h = 0.1f; }
                if (edgePx < 3f) { c = new Color(0.6f, 0.59f, 0.56f) * (0.8f + 0.2f * Fbm(u, v, 8, 2, seed + 4)); h = 0.95f; }
                c *= Mathf.Lerp(0.7f, 1.02f, Fbm(u, v, 2, 3, seed + 5));
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>One face of a carton (Unity cubes repeat it on all six): kraft board, a tape strip, faded print, dirty edges.</summary>
        static Texture2D CardboardTexture(int n, int seed)
        {
            var t = NewTex(n, n);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float fiber = VNoise(u * 0.25f, v, 160, seed) * 0.5f + Fbm(u, v, 16, 3, seed + 1) * 0.5f;
                Color c = new Color(0.56f, 0.42f, 0.27f) * (0.88f + 0.2f * fiber);
                // flute ridges showing through
                c *= 0.97f + 0.03f * Mathf.Sin(v * 220f);
                // faded print: a box outline and two arrows
                bool print = false;
                if (u > 0.12f && u < 0.36f && v > 0.56f && v < 0.84f)
                {
                    float bx = Mathf.Min(u - 0.12f, 0.36f - u), by = Mathf.Min(v - 0.56f, 0.84f - v);
                    if (Mathf.Min(bx, by) < 0.012f) print = true;
                    for (int k = 0; k < 2; k++)
                    {
                        float ax = 0.19f + k * 0.1f;
                        if (Mathf.Abs(u - ax) < 0.01f && v > 0.62f && v < 0.74f) print = true;
                        if (v > 0.74f && v < 0.8f && Mathf.Abs(u - ax) < (0.8f - v) * 0.6f) print = true;
                    }
                }
                if (u > 0.66f && u < 0.9f && (Mathf.Abs(v - 0.3f) < 0.012f || Mathf.Abs(v - 0.25f) < 0.008f || Mathf.Abs(v - 0.21f) < 0.008f)) print = true;
                if (print) c = Color.Lerp(c, new Color(0.18f, 0.12f, 0.08f), 0.55f + 0.2f * Fbm(u, v, 8, 2, seed + 2));
                // packing tape down the middle
                float tape = Mathf.Abs(u - 0.5f);
                if (tape < 0.075f)
                {
                    c = Color.Lerp(c, new Color(0.68f, 0.56f, 0.38f), 0.75f);
                    c *= 0.95f + 0.08f * Mathf.Sin(v * 90f + VNoise(u, v, 16, seed + 3) * 6f);
                    if (tape > 0.068f) c *= 0.75f;
                }
                // water stains and grubby edges
                float st = Fbm(u, v, 3, 4, seed + 4);
                if (st > 0.62f) c *= Mathf.Lerp(1f, 0.72f, Mathf.SmoothStep(0.62f, 0.7f, st));
                float e = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                c *= Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 0.07f, e));
                c.a = 1f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Wraps around a can (u = around, v = along): metal rims, a faded coloured label, rust spots.</summary>
        static Texture2D LabelTexture(int n, Color band, int seed)
        {
            var t = NewTex(n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                Color c;
                if (v < 0.1f || v > 0.9f) c = new Color(0.55f, 0.55f, 0.53f) * (0.85f + 0.2f * Mathf.Sin(v * 120f));
                else
                {
                    c = band * (0.85f + 0.2f * Fbm(u, v, 8, 3, seed));
                    if (Mathf.Abs(v - 0.5f) < 0.12f) c = new Color(0.78f, 0.74f, 0.64f);
                    if (Mathf.Abs(v - 0.5f) < 0.045f && Hash(Mathf.FloorToInt(u * 40f), 0, seed) > 0.35f && u > 0.2f && u < 0.55f) c *= 0.35f;
                    c = Color.Lerp(c, new Color(0.7f, 0.68f, 0.6f), 0.3f);                          // sun-faded
                }
                float rust = Fbm(u, v, 6, 4, seed + 1);
                if (rust > 0.66f) c = Color.Lerp(c, new Color(0.35f, 0.18f, 0.08f), Mathf.SmoothStep(0.66f, 0.76f, rust));
                c.a = 1f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D PaperTexture(int n, int seed)
        {
            var t = NewTex(n, n);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                Color c = new Color(0.78f, 0.75f, 0.66f) * (0.88f + 0.14f * Fbm(u, v, 8, 3, seed));
                float line = v * 18f;
                if (u > 0.12f && u < 0.88f && v < 0.85f && line - Mathf.Floor(line) < 0.28f && Hash(Mathf.FloorToInt(u * 14f), Mathf.FloorToInt(line), seed) > 0.25f)
                    c *= 0.6f;
                if (v > 0.88f && u > 0.12f && u < 0.6f) c *= 0.55f;
                if (Mathf.Abs(u - 0.5f) < 0.006f || Mathf.Abs(v - 0.33f) < 0.006f) c *= 0.82f;   // fold creases
                float st = Fbm(u, v, 3, 3, seed + 1);
                if (st > 0.6f) c = Color.Lerp(c, new Color(0.45f, 0.38f, 0.26f), Mathf.SmoothStep(0.6f, 0.75f, st) * 0.7f);
                c.a = 1f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Sun-bleached shop poster: a round motif, headline bars, small print, a torn corner (alpha cut).</summary>
        static Texture2D PosterTexture(int w, int h, int seed, Color bg, Color accent)
        {
            var t = NewTex(w, h);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                Color c = bg * (0.9f + 0.12f * Fbm(u, v, 6, 3, seed));
                float dx = u - 0.5f, dy = (v - 0.58f) * h / w;
                if (dx * dx + dy * dy < 0.07f) c = Color.Lerp(c, accent, 0.75f);
                if (v > 0.84f && v < 0.92f && u > 0.12f && u < 0.88f) c = Color.Lerp(c, accent * 0.6f, 0.85f);
                float line = v * 30f;
                if (v < 0.3f && u > 0.12f && u < 0.88f && line - Mathf.Floor(line) < 0.35f && Hash(Mathf.FloorToInt(u * 18f), Mathf.FloorToInt(line), seed) > 0.3f)
                    c *= 0.55f;
                c = Color.Lerp(c, new Color(0.75f, 0.72f, 0.64f), 0.3f);                       // faded
                float st = Fbm(u, v, 3, 4, seed + 1);
                if (st > 0.6f) c = Color.Lerp(c, new Color(0.4f, 0.32f, 0.2f), Mathf.SmoothStep(0.6f, 0.75f, st) * 0.6f);
                float a = 1f;
                // torn bottom-right corner and ragged edges
                float tear = (1f - u) + v - 0.32f + (VNoise(u, v, 24, seed + 2) - 0.5f) * 0.08f;
                if (tear < 0f) a = 0f;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                if (edge < 0.02f + VNoise(u, v, 40, seed + 3) * 0.02f) a = 0f;
                c.a = a;
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ============================================================ debris

        /// <summary>A broken lump of concrete: a rounded, wobbly cube with one to three flat fracture faces, flat shaded.</summary>
        static Mesh ChunkMesh(int seed)
        {
            var r = new System.Random(seed);
            float Rr(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var ph = new Vector3[3];
            var fr = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                ph[k] = new Vector3(Rr(0f, 6.3f), Rr(0f, 6.3f), Rr(0f, 6.3f));
                fr[k] = new Vector3(Rr(3f, 7f), Rr(3f, 7f), Rr(3f, 7f));
            }
            int cuts = r.Next(1, 4);
            var cutN = new Vector3[cuts];
            var cutD = new float[cuts];
            for (int k = 0; k < cuts; k++)
            {
                cutN[k] = new Vector3(Rr(-1f, 1f), Rr(-1f, 1f), Rr(-1f, 1f)).normalized;
                cutD[k] = Rr(0.2f, 0.4f);
            }
            Vector3 Shape(Vector3 p)
            {
                var q = Vector3.Lerp(p, p.normalized * 0.62f, 0.3f);
                float wob = 0f;
                for (int k = 0; k < 3; k++)
                    wob += Mathf.Sin(q.x * fr[k].x + ph[k].x) * Mathf.Sin(q.y * fr[k].y + ph[k].y) * Mathf.Sin(q.z * fr[k].z + ph[k].z);
                q *= 1f + wob * 0.09f;
                for (int k = 0; k < cuts; k++)
                {
                    float d = Vector3.Dot(q, cutN[k]) - cutD[k];
                    if (d > 0f) q -= cutN[k] * d;
                }
                return q;
            }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var nn = Vector3.Cross(b - a, c - a);
                if (nn.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(nn, a + b + c) < 0f) { (b, c) = (c, b); nn = -nn; }
                nn.Normalize();
                float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                Vector2 P(Vector3 p) => (ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * 0.4f;
                int i0 = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(nn); norms.Add(nn); norms.Add(nn);
                uvs.Add(P(a)); uvs.Add(P(b)); uvs.Add(P(c));
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            }

            const int N = 3;
            Vector3[] axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in axes)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                u = Vector3.Cross(v, n);
                var grid = new Vector3[N + 1, N + 1];
                for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                    grid[i, j] = Shape(n * 0.5f + u * (i / (float)N - 0.5f) + v * (j / (float)N - 0.5f));
                for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    Tri(grid[i, j], grid[i + 1, j], grid[i + 1, j + 1]);
                    Tri(grid[i, j], grid[i + 1, j + 1], grid[i, j + 1]);
                }
            }
            var mesh = new Mesh { name = "Chunk" + seed };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>A heap of broken concrete (some brick), gravel around it and a dust stain under it.
        /// Anything bigger than a fist is solid, so the hero walks around it instead of through it.</summary>
        static void Rubble(Transform parent, Vector3 center, float radius, int count, float minSize, float maxSize)
        {
            var g = Group("Rubble", parent);
            g.localPosition = center;
            for (int i = 0; i < count; i++)
            {
                float s = R(minSize, maxSize);
                var sc = new Vector3(s * R(0.75f, 1.35f), s * R(0.45f, 0.85f), s * R(0.75f, 1.35f));
                var p = new Vector3(R(-radius, radius), sc.y * R(0.22f, 0.4f), R(-radius * 0.6f, radius * 0.6f));
                var mesh = chunkMeshes[rng.Next(chunkMeshes.Length)];
                var mat = Chance(0.18f) ? mRubbleBrick : (Chance(0.5f) ? mRubbleConc0 : mRubbleConc1);
                var go = MeshObj("Debris", g, mesh, mat, p, Quaternion.Euler(R(-18f, 18f), R(0f, 360f), R(-18f, 18f)), s > 0.3f);
                go.transform.localScale = sc;
                if (s > 0.25f)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.convex = true;
                }
                if (s > 0.9f && Chance(0.4f))
                {
                    // rebar bent out of a big slab piece
                    var a = p + new Vector3(R(-0.2f, 0.2f), sc.y * 0.3f, R(-0.2f, 0.2f));
                    float l = R(0.5f, 1.2f), tilt = R(15f, 60f), yaw = R(0f, 360f);
                    var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                    var dir = q * Vector3.up;
                    Cyl("Rebar", g, a + dir * l * 0.5f, new Vector3(0.022f, l * 0.5f, 0.022f), mRust, q.eulerAngles, false);
                    float l2 = R(0.2f, 0.5f);
                    var q2 = q * Quaternion.Euler(R(30f, 70f), 0f, 0f);
                    Cyl("Rebar", g, a + dir * l + q2 * Vector3.up * l2 * 0.5f, new Vector3(0.022f, l2 * 0.5f, 0.022f), mRust, q2.eulerAngles, false);
                }
            }
            // gravel and grit
            int grit = count + 3;
            for (int i = 0; i < grit; i++)
            {
                float s = R(0.05f, 0.14f);
                var p = new Vector3(R(-radius * 1.3f, radius * 1.3f), s * 0.25f, R(-radius, radius));
                var go = MeshObj("Grit", g, chunkMeshes[rng.Next(chunkMeshes.Length)], Chance(0.5f) ? mRubbleConc0 : mRubbleConc1, p,
                    Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)), false);
                go.transform.localScale = new Vector3(s, s * 0.7f, s);
            }
        }

        /// <summary>Paper, cans, bottles and plastic bags. Too small to block anyone, so no colliders.</summary>
        static void Litter(Transform parent, Vector3 center, float radius, int count)
        {
            var g = Group("Litter", parent);
            g.localPosition = center;
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(R(-radius, radius), 0f, R(-radius, radius));
                float roll = Rf(), yaw = R(0f, 360f);
                if (roll < 0.32f)
                    NoShadow(Prim(PrimitiveType.Quad, "Paper", g, p + Vector3.up * (0.006f + i * 0.0004f), new Vector3(R(0.18f, 0.3f), R(0.22f, 0.36f), 1f), mPaper,
                        new Vector3(90f + R(-4f, 4f), yaw, 0f), false));
                else if (roll < 0.45f)
                    Sphere("PaperBall", g, p + Vector3.up * 0.04f, new Vector3(R(0.07f, 0.11f), R(0.06f, 0.09f), R(0.07f, 0.11f)), mPaper, new Vector3(R(0f, 360f), yaw, 0f), false);
                else if (roll < 0.7f)
                {
                    bool crushed = Chance(0.35f);
                    var sc = crushed ? new Vector3(0.07f, 0.035f, 0.05f) : new Vector3(0.066f, 0.06f, 0.066f);
                    Cyl("Can", g, p + Vector3.up * (crushed ? 0.025f : 0.033f), sc, mCanLabel[rng.Next(mCanLabel.Length)], new Vector3(90f, yaw, 0f), false);
                }
                else if (roll < 0.85f)
                {
                    var mat = Chance(0.5f) ? mBottleGreen : mBottleBrown;
                    var q = Quaternion.Euler(90f, yaw, 0f);
                    var axis = q * Vector3.up;
                    var body = p + Vector3.up * 0.038f;
                    Cyl("Bottle", g, body, new Vector3(0.075f, 0.1f, 0.075f), mat, q.eulerAngles, false);
                    Cyl("BottleNeck", g, body + axis * 0.14f + Vector3.down * 0.012f, new Vector3(0.03f, 0.045f, 0.03f), mat, q.eulerAngles, false);
                }
                else
                    Sphere("Bag", g, p + Vector3.up * 0.03f, new Vector3(R(0.25f, 0.4f), 0.05f, R(0.2f, 0.32f)), mBagWhite, new Vector3(R(-5f, 5f), yaw, R(-5f, 5f)), false);
            }
        }

        /// <summary>Taped carton standing on the floor. Open ones have their flaps flopped outward and a dark inside.</summary>
        static Transform Carton(Transform parent, Vector3 floorPos, Vector3 size, float yaw, bool open)
        {
            var c = Group("Carton", parent);
            c.localPosition = floorPos;
            c.localRotation = Quaternion.Euler(R(-2f, 2f), yaw, R(-2f, 2f));
            Box("Body", c, new Vector3(0f, size.y * 0.5f, 0f), size, mCardboard);
            if (!open) return c;
            NoShadow(Box("Inside", c, new Vector3(0f, size.y + 0.002f, 0f), new Vector3(size.x * 0.94f, 0.002f, size.z * 0.94f), mInterior, null, false));
            foreach (float sx in new[] { -1f, 1f })
            {
                float fw = size.x * 0.5f, a = R(-35f, 25f);
                var d = new Vector3(sx * Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f);
                Box("Flap", c, new Vector3(sx * size.x * 0.5f, size.y, 0f) + d * fw * 0.5f, new Vector3(fw, 0.008f, size.z * 0.97f), mCardboard, new Vector3(0f, 0f, sx * a), false);
            }
            foreach (float sz in new[] { -1f, 1f })
            {
                if (Chance(0.3f)) continue;   // torn off
                float fw = size.z * 0.5f, b = R(-20f, 50f);
                var d = new Vector3(0f, Mathf.Sin(b * Mathf.Deg2Rad), sz * Mathf.Cos(b * Mathf.Deg2Rad));
                Box("Flap", c, new Vector3(0f, size.y, sz * size.z * 0.5f) + d * fw * 0.5f, new Vector3(size.x * 0.97f, 0.008f, fw), mCardboard, new Vector3(-sz * b, 0f, 0f), false);
            }
            return c;
        }

        static void FloorDecal(Transform g, Material m, float x, float y, float z, float w, float l, float yaw)
        {
            decalLayer = (decalLayer + 1) % 40;
            NoShadow(Prim(PrimitiveType.Quad, "Decal", g, new Vector3(x, y + 0.004f + decalLayer * 0.0004f, z), new Vector3(w, l, 1f), m, new Vector3(90f, yaw, 0f), false));
        }

        // ============================================================ storefront

        struct Opening
        {
            public float z0, z1, y0, y1;
            public bool door;
            public Opening(float z0, float z1, float y0, float y1, bool door = false) { this.z0 = z0; this.z1 = z1; this.y0 = y0; this.y1 = y1; this.door = door; }
        }

        /// <summary>Ground-floor shopfront plus the floors above it, on the facade plane x = side·10.5, in the same
        /// language as the street buildings: plinth, pilasters, framed openings, sign band, cornices, sash windows, ivy.
        /// Wall pieces go to <paramref name="shell"/> (merged later), trim to its own merged group.</summary>
        static void Storefront(Transform g, Transform shell, float side, float za, float zb, float groundH, float topH, Opening[] ops,
            Material wall, Material liner, string sign, float signY, float signH, float signZ0, float signZ1, float signChar, bool awning)
        {
            const float face = 10.5f, t = 0.3f;
            float Out(float d) => side * (face - d);
            float In(float d) => side * (face + d);
            var front = Group("Storefront", g);
            var rot = new Vector3(0f, side > 0f ? -90f : 90f, 0f);
            var trim = mStoneT;
            var frame = mFrameT;

            // ---- wall with holes: street skin + interior lining
            var zs = new List<float> { za, zb };
            foreach (var o in ops) { zs.Add(o.z0); zs.Add(o.z1); }
            zs.Sort();
            void Piece(float a, float b, float y0, float y1)
            {
                if (b - a < 0.01f || y1 - y0 < 0.01f) return;
                Box("Wall", shell, new Vector3(In((t - 0.02f) * 0.5f), (y0 + y1) * 0.5f, (a + b) * 0.5f), new Vector3(t - 0.02f, y1 - y0, b - a), wall);
                Box("Lining", shell, new Vector3(In(t - 0.01f), (y0 + y1) * 0.5f, (a + b) * 0.5f), new Vector3(0.02f, y1 - y0, b - a), liner, null, false);
            }
            var solid = new List<Vector2>();
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1], mid = (a + b) * 0.5f;
                if (b - a < 0.01f) continue;
                bool hit = false;
                foreach (var o in ops)
                {
                    if (mid <= o.z0 || mid >= o.z1) continue;
                    Piece(a, b, 0f, o.y0);
                    Piece(a, b, o.y1, groundH);
                    hit = true;
                }
                if (!hit) { Piece(a, b, 0f, groundH); solid.Add(new Vector2(a, b)); }
            }

            // ---- plinth (not across the door), pilasters on the solid piers
            for (int i = 0; i < zs.Count - 1; i++)
            {
                float a = zs[i], b = zs[i + 1], mid = (a + b) * 0.5f;
                bool door = false;
                foreach (var o in ops) if (o.door && mid > o.z0 && mid < o.z1) door = true;
                if (!door && b - a > 0.01f) Box("Plinth", front, new Vector3(Out(0.04f), 0.27f, mid), new Vector3(0.08f, 0.54f, b - a), trim, null, false);
            }
            foreach (var s in solid)
            {
                if (s.y - s.x < 0.6f) continue;
                Box("Pilaster", front, new Vector3(Out(0.07f), groundH * 0.5f, (s.x + s.y) * 0.5f), new Vector3(0.14f, groundH, Mathf.Min(0.5f, s.y - s.x - 0.1f)), trim, null, false);
            }

            // ---- openings: frames, sills, mullions, the glass that is left
            foreach (var o in ops)
            {
                float w = o.z1 - o.z0, h = o.y1 - o.y0, zc = (o.z0 + o.z1) * 0.5f, yc = (o.y0 + o.y1) * 0.5f;
                var fm = o.door ? mMetalDark : frame;
                Box("FrameL", front, new Vector3(In(0.06f), yc, o.z0 + 0.05f), new Vector3(0.12f, h, 0.1f), fm, null, false);
                Box("FrameR", front, new Vector3(In(0.06f), yc, o.z1 - 0.05f), new Vector3(0.12f, h, 0.1f), fm, null, false);
                Box("FrameT", front, new Vector3(In(0.06f), o.y1 - 0.05f, zc), new Vector3(0.12f, 0.1f, w), fm, null, false);
                Box("Lintel", front, new Vector3(Out(0.06f), o.y1 + 0.1f, zc), new Vector3(0.12f, 0.2f, w + 0.3f), trim, null, false);
                if (o.door)
                {
                    Box("Threshold", front, new Vector3(Out(0.1f), 0.03f, zc), new Vector3(0.5f, 0.06f, w), trim, null, false);
                    continue;
                }
                Box("Sill", front, new Vector3(Out(0.08f), o.y0 - 0.04f, zc), new Vector3(0.36f, 0.08f, w + 0.2f), trim, null, false);
                Box("FrameB", front, new Vector3(In(0.06f), o.y0 + 0.04f, zc), new Vector3(0.12f, 0.08f, w), frame, null, false);
                float transom = o.y1 - 0.5f;
                Box("Transom", front, new Vector3(In(0.06f), transom, zc), new Vector3(0.1f, 0.07f, w), frame, null, false);
                int panes = Mathf.Max(1, Mathf.RoundToInt(w / 1.6f));
                float pw = w / panes;
                for (int k = 1; k < panes; k++)
                    Box("Mullion", front, new Vector3(In(0.06f), yc, o.z0 + pw * k), new Vector3(0.1f, h, 0.07f), frame, null, false);
                for (int k = 0; k < panes; k++)
                {
                    if (Chance(0.35f)) continue;
                    // jagged shards still stuck in the frame corners
                    float pz0 = o.z0 + pw * k, pz1 = pz0 + pw;
                    int shards = rng.Next(1, 4);
                    for (int sIdx = 0; sIdx < shards; sIdx++)
                    {
                        bool left = Chance(0.5f), low = Chance(0.6f);
                        float sh = R(0.25f, 0.7f), sw = R(0.12f, 0.4f);
                        float zz = left ? pz0 + 0.08f + sw * 0.4f : pz1 - 0.08f - sw * 0.4f;
                        float yy = low ? o.y0 + 0.1f + sh * 0.4f : transom - 0.05f - sh * 0.4f;
                        Box("Shard", front, new Vector3(In(0.06f), yy, zz), new Vector3(0.01f, sh, sw), mGlassOld, new Vector3(R(-35f, 35f), 0f, 0f), false);
                    }
                    if (Chance(0.5f))
                        Box("TransomGlass", front, new Vector3(In(0.06f), (transom + o.y1) * 0.5f, (pz0 + pz1) * 0.5f), new Vector3(0.01f, 0.38f, pw - 0.12f), mGlassOld, null, false);
                }
            }

            // ---- sign band with lettering
            if (!string.IsNullOrEmpty(sign))
            {
                float sl = signZ1 - signZ0, sz = (signZ0 + signZ1) * 0.5f, tilt = R(-1.5f, 1.5f);
                var signMat = side > 0f ? mSignT[0] : mSignT[1];
                Box("SignBand", front, new Vector3(Out(0.08f), signY, sz), new Vector3(0.12f, signH, sl), signMat, new Vector3(tilt, 0f, 0f), false);
                Box("SignRimT", front, new Vector3(Out(0.15f), signY + signH * 0.5f, sz), new Vector3(0.06f, 0.06f, sl + 0.06f), mMetalDark, new Vector3(tilt, 0f, 0f), false);
                Box("SignRimB", front, new Vector3(Out(0.15f), signY - signH * 0.5f, sz), new Vector3(0.06f, 0.06f, sl + 0.06f), mMetalDark, new Vector3(tilt, 0f, 0f), false);
                NoShadow(Box("SignStreak", front, new Vector3(Out(0.145f), signY - signH * 0.1f, sz + sl * 0.2f), new Vector3(0.005f, signH * 0.8f, sl * 0.3f), mStreak, null, false));
                var txt = new GameObject("SignText");
                txt.transform.SetParent(g, false);
                txt.transform.position = new Vector3(Out(0.15f), signY, sz);
                txt.transform.rotation = Quaternion.Euler(0f, side > 0f ? 90f : -90f, side * tilt);
                var wt = txt.AddComponent<WorldText>();
                wt.text = sign;
                wt.characterSize = signChar;
                wt.color = new Color(0.78f, 0.72f, 0.6f);
                wt.material = mSignText;
            }

            // ---- torn awning over the first window
            if (awning && ops.Length > 0)
            {
                var o = ops[0];
                float aw = o.z1 - o.z0 + 0.4f, az = (o.z0 + o.z1) * 0.5f, ay = o.y1 + 0.3f;
                foreach (float dz in new[] { -aw * 0.5f, aw * 0.5f })
                    Box("AwningArm", front, new Vector3(Out(0.55f), ay - 0.2f, az + dz), new Vector3(1.1f, 0.04f, 0.04f), mRust, new Vector3(0f, 0f, side * 18f), false);
                Box("AwningBar", front, new Vector3(Out(1.05f), ay - 0.38f, az), new Vector3(0.05f, 0.05f, aw), mRust, null, false);
                for (float z = az - aw * 0.5f + 0.15f; z < az + aw * 0.5f; z += R(0.22f, 0.4f))
                {
                    if (Chance(0.25f)) continue;
                    float l = R(0.25f, 1.15f);
                    var q = Quaternion.Euler(0f, 0f, side * 18f);
                    var down = q * new Vector3(Out(1f) - Out(0f), 0f, 0f).normalized;
                    var top = new Vector3(Out(0.05f), ay, z);
                    Box("Canvas", front, top + down * l * 0.5f + Vector3.down * 0.02f, new Vector3(l, 0.012f, R(0.12f, 0.3f)), mCanvas, new Vector3(R(-6f, 6f), 0f, side * 18f), false);
                }
            }

            // ---- cornice at the shop top, upper floors with sash windows, roof cornice
            float len = zb - za, zc2 = (za + zb) * 0.5f;
            Box("GroundCornice", front, new Vector3(Out(0.12f), groundH - 0.05f, zc2), new Vector3(0.24f, 0.22f, len), trim, null, false);
            foreach (float ez in new[] { za + 0.25f, zb - 0.25f })
                Box("CornerPilaster", front, new Vector3(Out(0.07f), topH * 0.5f, ez), new Vector3(0.14f, topH, 0.5f), trim, null, false);
            const float floorH = 3.4f;
            int floors = Mathf.Max(1, Mathf.FloorToInt((topH - groundH - 0.8f) / floorH));
            int bays = Mathf.Max(1, Mathf.FloorToInt((len - 0.6f) / 2.6f));
            float bw = (len - 0.6f) / bays, ww = bw * 0.48f, wh = floorH * 0.55f;
            for (int f = 0; f < floors; f++)
            {
                float y0 = groundH + f * floorH;
                if (f > 0) Box("Belt", front, new Vector3(Out(0.06f), y0, zc2), new Vector3(0.12f, 0.18f, len), trim, null, false);
                for (int k = 0; k < bays; k++)
                {
                    float z = za + 0.3f + bw * (k + 0.5f), yc = y0 + floorH * 0.52f;
                    bool underSign = !string.IsNullOrEmpty(sign) && z + ww * 0.5f > signZ0 - 0.3f && z - ww * 0.5f < signZ1 + 0.3f
                                     && yc - wh * 0.5f < signY + signH * 0.5f + 0.3f && yc + wh * 0.5f > signY - signH * 0.5f - 0.3f;
                    if (underSign) continue;
                    Window(front, side, z, yc, ww, wh, frame, trim, false);
                }
            }
            Box("Cornice", front, new Vector3(Out(0.22f), topH - 0.4f, zc2), new Vector3(0.45f, 0.42f, len), trim, null, false);
            Box("CorniceTop", front, new Vector3(Out(0.3f), topH - 0.17f, zc2), new Vector3(0.6f, 0.1f, len), trim, null, false);
            for (float dz = -len * 0.5f + 0.3f; dz < len * 0.5f - 0.1f; dz += 0.6f)
                Box("Bracket", front, new Vector3(Out(0.13f), topH - 0.73f, zc2 + dz), new Vector3(0.26f, 0.26f, 0.14f), trim, null, false);

            // ---- ivy: climbing up the solid piers, falls from the cornices, shrubs at the base
            int climbs = 0;
            foreach (var s in solid)
            {
                if (s.y - s.x < 0.8f || climbs >= 3 || Chance(0.35f)) continue;
                climbs++;
                float iz = (s.x + s.y) * 0.5f, ih = R(3f, topH * 0.8f), iw = Mathf.Min(R(1.6f, 3f), s.y - s.x + 1.2f);
                float y = 0f;
                int k = 0;
                while (y < ih)
                {
                    float sq = iw * Mathf.Lerp(1.1f, 0.55f, y / ih) * R(0.85f, 1.1f);
                    Prim(PrimitiveType.Quad, "IvyClimb", front, new Vector3(Out(0.3f + (climbs * 6 + k % 6) * 0.012f), y + sq * 0.5f, iz + R(-0.25f, 0.25f) * sq),
                        new Vector3(sq, sq, 1f), mIvy, rot + new Vector3(0f, 0f, R(-12f, 12f)), false);
                    y += sq * 0.62f;
                    k++;
                }
            }
            int hangs = rng.Next(3, 6);
            for (int i = 0; i < hangs; i++)
            {
                float iz = R(za + 0.6f, zb - 0.6f);
                float top = Chance(0.55f) ? groundH - 0.1f : topH - 0.6f;
                float iw = R(0.8f, 2.2f), ih = Mathf.Min(iw * 2f * R(0.8f, 1.2f), Chance(0.5f) ? 1.4f : 2.6f);
                Prim(PrimitiveType.Quad, "IvyHang", front, new Vector3(Out(0.4f + i * 0.01f), top - ih * 0.5f, iz), new Vector3(iw, ih, 1f), mIvyHang, rot, false);
            }
            int shrubs = rng.Next(2, 5);
            for (int i = 0; i < shrubs; i++)
            {
                float iz = R(za + 0.5f, zb - 0.5f), s = R(0.7f, 1.4f);
                bool atDoor = false;
                foreach (var o in ops) if (o.door && iz > o.z0 - 0.6f && iz < o.z1 + 0.6f) atDoor = true;
                if (atDoor) continue;
                var p = new Vector3(Out(R(0.3f, 0.7f)), s * 0.42f, iz);
                Prim(PrimitiveType.Quad, "Shrub", front, p, new Vector3(s * 1.4f, s, 1f), mIvy, rot + new Vector3(0f, R(-30f, 30f), 0f), false);
                Prim(PrimitiveType.Quad, "Shrub", front, p, new Vector3(s * 1.2f, s, 1f), mIvy, new Vector3(0f, R(-30f, 30f), 0f), false);
            }
            MergeGroup(front, "Storefront");
        }

        // ============================================================ the corner shop

        static void BuildShop(Transform env)
        {
            var g = Group("AbandonedShop", env);
            var shell = Group("Shell", g);
            var props = Group("Props", g);
            float cx = (ShopX0 + ShopX1) * 0.5f, cz = (ShopZ0 + ShopZ1) * 0.5f;
            float w = ShopX0 - ShopX1, len = ShopZ1 - ShopZ0;
            const float t = 0.3f, fy = 0.04f;

            // ---- shell: tiled floor, painted walls, concrete ceiling, the storefront and the floors above it
            Box("Floor", shell, new Vector3(cx, 0.02f, cz), new Vector3(w, 0.04f, len), mShopFloor);
            // brick outside, painted plaster lining inside
            Box("BackWall", shell, new Vector3(ShopX1 + t * 0.5f, ShopH * 0.5f, cz), new Vector3(t, ShopH, len), mBrickT[2]);
            Box("SideWallS", shell, new Vector3(cx, ShopH * 0.5f, ShopZ0 + t * 0.5f), new Vector3(w, ShopH, t), mBrickT[2]);
            Box("SideWallN", shell, new Vector3(cx, ShopH * 0.5f, ShopZ1 - t * 0.5f), new Vector3(w, ShopH, t), mBrickT[2]);
            Box("LiningE", shell, new Vector3(ShopX1 + t + 0.005f, ShopH * 0.5f, cz), new Vector3(0.01f, ShopH, len - 2f * t), mShopWall, null, false);
            Box("LiningS", shell, new Vector3(cx - t * 0.5f, ShopH * 0.5f, ShopZ0 + t + 0.005f), new Vector3(w - t, ShopH, 0.01f), mShopWall, null, false);
            Box("LiningN", shell, new Vector3(cx - t * 0.5f, ShopH * 0.5f, ShopZ1 - t - 0.005f), new Vector3(w - t, ShopH, 0.01f), mShopWall, null, false);
            // old two-tone paint: a darker band up to the chair rail
            float bx = ShopX1 + t + 0.01f, inLen = len - 2f * t;
            Box("Wainscot", shell, new Vector3(bx, 0.55f, cz), new Vector3(0.02f, 1.02f, inLen), mWainscot, null, false);
            Box("WainscotS", shell, new Vector3(cx - t * 0.5f, 0.55f, ShopZ0 + t + 0.01f), new Vector3(w - t, 1.02f, 0.02f), mWainscot, null, false);
            Box("WainscotN", shell, new Vector3(cx - t * 0.5f, 0.55f, ShopZ1 - t - 0.01f), new Vector3(w - t, 1.02f, 0.02f), mWainscot, null, false);
            Box("Rail", props, new Vector3(bx + 0.02f, 1.07f, cz), new Vector3(0.04f, 0.05f, inLen), mWoodDark, null, false);
            Box("RailS", props, new Vector3(cx - t * 0.5f, 1.07f, ShopZ0 + t + 0.02f), new Vector3(w - t, 0.05f, 0.04f), mWoodDark, null, false);
            Box("RailN", props, new Vector3(cx - t * 0.5f, 1.07f, ShopZ1 - t - 0.02f), new Vector3(w - t, 0.05f, 0.04f), mWoodDark, null, false);

            Storefront(g, shell, -1f, ShopZ0, ShopZ1, ShopH, ShopH + 11f, new[]
            {
                new Opening(62f, 66.5f, 0.9f, 2.6f),
                new Opening(68f, 71.2f, 0f, 2.7f, true),
                new Opening(73f, 78f, 0.9f, 2.6f),
            }, mBrickT[2], mShopWall, "행복슈퍼", 3.45f, 0.8f, 63.2f, 76.4f, 0.042f, true);

            float hx0 = HoleC.x - HoleHalf, hx1 = HoleC.x + HoleHalf, hz0 = HoleC.y - HoleHalf, hz1 = HoleC.y + HoleHalf;
            void Slab(string n, float y0, float y1, Material m)
            {
                void S(float x0, float x1, float z0, float z1) =>
                    Box(n, shell, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
                S(hx1, ShopX0, ShopZ0, ShopZ1);
                S(ShopX1, hx0, ShopZ0, ShopZ1);
                S(hx0, hx1, ShopZ0, hz0);
                S(hx0, hx1, hz1, ShopZ1);
            }
            Slab("Ceiling", ShopH, ShopH + 0.3f, mConcreteT);
            Slab("UpperFloors", ShopH + 0.3f, ShopH + 11f, mBrickT[2]);

            // ---- the collapsed hole: rebar, a hanging slab, ivy falling through
            for (int i = 0; i < 7; i++)
                Box("Rebar", props, new Vector3(R(hx0, hx1), ShopH - R(0.1f, 0.5f), Chance(0.5f) ? hz0 : hz1), new Vector3(0.03f, R(0.5f, 1.1f), 0.03f), mRust,
                    new Vector3(R(-30f, 30f), 0f, R(-30f, 30f)), false);
            var hanging = MeshObj("HangingSlab", props, chunkMeshes[2], mRubbleConc1, new Vector3(hx0 + 0.25f, ShopH - 0.55f, HoleC.y), Quaternion.Euler(0f, 0f, -28f));
            hanging.transform.localScale = new Vector3(0.3f, 1.3f, 2.1f);
            for (int i = 0; i < 6; i++)
            {
                float vh = R(1f, 2.6f), vw = R(0.6f, 1.3f);
                bool zEdge = Chance(0.6f);
                var p = zEdge ? new Vector3(R(hx0 + 0.3f, hx1 - 0.3f), ShopH - vh * 0.5f + 0.2f, Chance(0.5f) ? hz0 + 0.03f : hz1 - 0.03f)
                              : new Vector3(Chance(0.5f) ? hx0 + 0.03f : hx1 - 0.03f, ShopH - vh * 0.5f + 0.2f, R(hz0 + 0.3f, hz1 - 0.3f));
                Prim(PrimitiveType.Quad, "HoleIvy", props, p, new Vector3(vw, vh, 1f), mIvyHang, new Vector3(0f, zEdge ? 0f : 90f, 0f), false);
            }

            // ---- ivy that crept in along the back wall and from the windows
            for (int c = 0; c < 2; c++)
            {
                float iz = c == 0 ? R(73f, 78f) : R(61.5f, 64f), y = 0f, ih = R(2.2f, 3.8f);
                int k = 0;
                while (y < ih)
                {
                    float sq = R(1.2f, 1.8f) * Mathf.Lerp(1f, 0.6f, y / ih);
                    Prim(PrimitiveType.Quad, "WallIvy", props, new Vector3(ShopX1 + t + 0.04f + k * 0.008f, y + sq * 0.5f, iz + R(-0.3f, 0.3f)), new Vector3(sq, sq, 1f), mIvy,
                        new Vector3(0f, 90f, R(-12f, 12f)), false);
                    y += sq * 0.6f;
                    k++;
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float iz = Chance(0.5f) ? R(62.2f, 66.3f) : R(73.2f, 77.8f), ih = R(0.8f, 1.6f);
                Prim(PrimitiveType.Quad, "WindowIvy", props, new Vector3(ShopX0 - t - 0.05f - i * 0.01f, ShopH - 0.3f - ih * 0.5f, iz), new Vector3(R(0.6f, 1.2f), ih, 1f), mIvyHang,
                    new Vector3(0f, 90f, 0f), false);
            }

            // ---- floor: dirt blown in from the door, moss where the rain gets in
            for (int i = 0; i < 6; i++) FloorDecal(props, mDecalStain, R(-15f, -11f), fy, R(66f, 73f), R(0.6f, 1.3f), R(0.6f, 1.3f), R(0f, 360f));
            for (int i = 0; i < 5; i++) FloorDecal(props, mDecalMoss, HoleC.x + R(-2f, 2f), fy, HoleC.y + R(-2.2f, 2.2f), R(1f, 2f), R(1f, 2f), R(0f, 360f));
            for (int i = 0; i < 5; i++) FloorDecal(props, mDecalPatch, R(ShopX1 + 1f, -12f), fy, R(ShopZ0 + 1f, ShopZ1 - 1f), R(0.8f, 1.8f), R(0.8f, 1.8f), R(0f, 360f));
            for (int i = 0; i < 3; i++) FloorDecal(props, mDecalCrack, R(-20f, -13f), fy, R(62f, 78f), R(0.6f, 1.2f), R(2f, 3.5f), R(0f, 360f));
            for (int i = 0; i < 14; i++)
                Box("Shard", props, new Vector3(ShopX0 - R(0.2f, 1.6f), 0.048f, Chance(0.5f) ? R(62.2f, 66.3f) : R(73.2f, 77.8f)),
                    new Vector3(R(0.06f, 0.2f), 0.006f, R(0.06f, 0.24f)), mGlassOld, new Vector3(0f, R(0f, 360f), 0f), false);

            // ---- old fluorescent fittings, one hanging by a single wire
            for (int i = 0; i < 4; i++)
            {
                var fp = new Vector3(i < 2 ? -14f : -18f, ShopH - 0.32f, i % 2 == 0 ? 64.5f : 71f);
                bool dangling = i == 2;
                var fix = Group("Fitting", props);
                fix.localPosition = fp;
                fix.localRotation = dangling ? Quaternion.Euler(38f, 0f, 6f) : Quaternion.identity;
                if (dangling) fix.localPosition += new Vector3(0f, -0.55f, -0.4f);
                Box("Housing", fix, Vector3.zero, new Vector3(0.26f, 0.07f, 1.26f), mMetal, null, false);
                foreach (float dx in new[] { -0.06f, 0.06f })
                    if (!(dangling && dx > 0f))
                        Cyl("Tube", fix, new Vector3(dx, -0.055f, 0f), new Vector3(0.028f, 0.6f, 0.028f), mTube, new Vector3(90f, 0f, 0f), false);
                if (!dangling)
                    foreach (float dz in new[] { -0.5f, 0.5f })
                        Box("Rod", props, fp + new Vector3(0f, 0.17f, dz), new Vector3(0.012f, 0.3f, 0.012f), mMetalDark, null, false);
                else
                    Box("Wire", props, new Vector3(fp.x, ShopH - 0.4f, fp.z + 0.55f), new Vector3(0.008f, 0.75f, 0.008f), mBlack, null, false);
            }

            // ---- posters and a calendar
            Prim(PrimitiveType.Quad, "Poster", props, new Vector3(-15.2f, 1.85f, ShopZ1 - t - 0.03f), new Vector3(0.62f, 0.87f, 1f), mPosterA, new Vector3(0f, 0f, 2f), false);
            Prim(PrimitiveType.Quad, "Poster", props, new Vector3(-13.6f, 1.75f, ShopZ0 + t + 0.03f), new Vector3(0.62f, 0.87f, 1f), mPosterB, new Vector3(0f, 180f, -3f), false);
            Prim(PrimitiveType.Quad, "Calendar", props, new Vector3(ShopX1 + t + 0.03f, 1.75f, 77.6f), new Vector3(0.4f, 0.56f, 1f), mPosterB, new Vector3(0f, -90f, 1f), false);

            // ---- shelves along the back and south walls, one toppled into the aisle
            foreach (float z in new[] { 62.4f, 65.4f })
                Shelf(props, new Vector3(ShopX1 + 0.6f, 0f, z), 90f, Chance(0.5f));
            Shelf(props, new Vector3(-14f, 0f, ShopZ0 + 0.6f), 0f, true);
            Shelf(props, new Vector3(-17f, 0f, ShopZ0 + 0.6f), 0f, false);
            var fallen = Group("FallenShelf", props);
            fallen.localPosition = new Vector3(-17.2f, 0.28f, 66.2f);
            fallen.localRotation = Quaternion.Euler(0f, 24f, 84f);
            Box("Frame", fallen, Vector3.zero, new Vector3(2f, 0.45f, 0.5f), mMetal);
            foreach (float dx in new[] { -0.98f, 0.98f })
                Box("Upright", fallen, new Vector3(dx, 0f, 0f), new Vector3(0.04f, 0.5f, 0.52f), mMetalDark, null, false);
            for (int i = 0; i < 8; i++)
                Cyl("Can", props, new Vector3(R(-18.8f, -15.8f), 0.07f, R(64.8f, 67.6f)), new Vector3(0.1f, 0.06f, 0.1f), mCanLabel[rng.Next(mCanLabel.Length)],
                    new Vector3(90f, R(0f, 360f), 0f), false);

            // ---- the counter under the light, with the till
            ShopCounter(props);

            // ---- cartons, rubble, weeds, litter
            int placed = 0;
            for (int i = 0; i < 30 && placed < 10; i++)
            {
                float s = R(0.38f, 0.65f);
                var p = new Vector3(R(ShopX1 + 0.8f, -12f), fy, R(ShopZ0 + 0.8f, ShopZ1 - 0.8f));
                if (Mathf.Abs(p.z - 69.6f) < 2.2f && p.x > -16.5f) continue;                       // keep the doorway clear
                if (Mathf.Abs(p.x - HoleC.x) < 1.6f && Mathf.Abs(p.z - HoleC.y) < 2.6f) continue;   // and the counter
                if (p.z < ShopZ0 + 1.4f && p.x > -18.5f) continue;                                  // and the south shelves
                if (p.x < ShopX1 + 1.4f && p.z < 66.8f) continue;                                   // and the back shelves
                var c = Carton(props, p, new Vector3(s * R(0.9f, 1.25f), s * R(0.65f, 0.95f), s), R(0f, 360f), Chance(0.4f));
                if (Chance(0.35f))
                {
                    float s2 = s * R(0.6f, 0.85f);
                    Carton(c, new Vector3(R(-0.05f, 0.05f), s * 0.8f, R(-0.05f, 0.05f)), new Vector3(s2, s2 * 0.75f, s2 * 0.9f), R(-25f, 25f), false);
                }
                placed++;
            }
            for (int i = 0; i < 4; i++)
                Box("FlatCarton", props, new Vector3(R(-21f, -13f), fy + 0.006f + i * 0.002f, R(61.5f, 78f)), new Vector3(R(0.5f, 0.9f), 0.006f, R(0.4f, 0.7f)), mCardboard,
                    new Vector3(0f, R(0f, 360f), 0f), false);
            Rubble(props, new Vector3(-22.5f, fy, 78.3f), 0.8f, 6, 0.2f, 0.6f);
            Rubble(props, new Vector3(-12.2f, fy, 61.4f), 0.7f, 5, 0.2f, 0.5f);
            Rubble(props, new Vector3(HoleC.x - 1.6f, fy, HoleC.y - 2.4f), 0.6f, 4, 0.15f, 0.45f);
            Litter(props, new Vector3(-15.5f, fy, 70f), 3.5f, 16);
            Litter(props, new Vector3(-20f, fy, 64f), 2f, 8);
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector3(R(-16f, -11f), fy, R(ShopZ0 + 0.6f, ShopZ1 - 0.6f));
                GrassTuft(props, p, Chance(0.5f) ? mGrassDry : mGrass, rng.Next(3, 7));
            }
            for (int i = 0; i < 6; i++)
                GrassTuft(props, new Vector3(HoleC.x + R(-1.8f, 1.8f), fy, HoleC.y + R(-2.4f, 2.4f)), mGrass, rng.Next(4, 8));

            // ---- light: sun through the hole + a dim cold fill from the door
            makeStatic = false;
            var shaftGo = new GameObject("HoleLight");
            shaftGo.transform.SetParent(g, false);
            shaftGo.transform.position = new Vector3(HoleC.x + 0.4f, ShopH + 3.5f, HoleC.y - 0.3f);
            shaftGo.transform.rotation = Quaternion.Euler(84f, 0f, 0f);
            var spot = shaftGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 12f;
            spot.spotAngle = 48f;
            spot.innerSpotAngle = 20f;
            spot.intensity = 9f;
            spot.color = new Color(1f, 0.9f, 0.74f);
            spot.shadows = LightShadows.Soft;

            var fillGo = new GameObject("DoorFill");
            fillGo.transform.SetParent(g, false);
            fillGo.transform.position = new Vector3(-13f, 2.4f, 69.6f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 9f;
            fill.intensity = 1.2f;
            fill.color = new Color(0.7f, 0.78f, 0.9f);
            fill.shadows = LightShadows.None;

            var beam = Cyl("LightBeam", g, new Vector3(HoleC.x + 0.15f, ShopH * 0.5f + 0.4f, HoleC.y - 0.1f), new Vector3(2.4f, ShopH * 0.5f + 0.4f, 2.4f), mShaft,
                new Vector3(4f, 0f, 0f), false);
            NoShadow(beam).GetComponent<Renderer>().receiveShadows = false;
            var dust = Particles("Dust", g, new Vector3(HoleC.x, 0.3f, HoleC.y), pDust, new Vector2(7f, 11f), new Vector2(0.05f, 0.18f),
                new Vector2(0.015f, 0.04f), 4f, 1.1f, 80, -0.002f, Grad(Color.white, 0f, 0.8f, 0f), 1f);
            var em = dust.emission;
            em.rateOverTime = 8f;
            makeStatic = true;

            MergeGroup(shell, "ShopShell");
        }

        /// <summary>Wooden shop counter: panelled front toward the door, laminate top (its surface stays at y 1.05, the
        /// backpack sits on it), the till with its drawer pulled out, a fallen stool.</summary>
        static void ShopCounter(Transform parent)
        {
            var c = Group("Counter", parent);
            c.localPosition = new Vector3(HoleC.x, 0f, HoleC.y);
            Box("CounterBody", c, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 3.6f), mFrameWood);
            Box("Kick", c, new Vector3(0.43f, 0.06f, 0f), new Vector3(0.06f, 0.12f, 3.6f), mWoodDark, null, false);
            for (float z = -1.62f; z <= 1.63f; z += 0.54f)
                Box("Panel", c, new Vector3(0.462f, 0.56f, z), new Vector3(0.025f, 0.7f, 0.44f), mWoodDark, null, false);
            Box("CounterTop", c, new Vector3(0f, 1.025f, 0f), new Vector3(1.05f, 0.05f, 3.8f), mLaminate);
            Box("TopEdge", c, new Vector3(0.53f, 1.02f, 0f), new Vector3(0.03f, 0.06f, 3.8f), mMetal, null, false);
            // till
            var till = Group("Till", c);
            till.localPosition = new Vector3(-0.05f, 1.05f, -1.2f);
            till.localRotation = Quaternion.Euler(0f, 15f, 0f);
            Box("Base", till, new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.16f, 0.42f), mMetalDark, null, false);
            Box("Keys", till, new Vector3(0.08f, 0.17f, 0f), new Vector3(0.24f, 0.03f, 0.36f), mBlack, new Vector3(0f, 0f, 12f), false);
            Box("Display", till, new Vector3(-0.12f, 0.3f, 0f), new Vector3(0.05f, 0.16f, 0.3f), mMetalDark, new Vector3(0f, 0f, -12f), false);
            Box("Screen", till, new Vector3(-0.095f, 0.3f, 0f), new Vector3(0.005f, 0.1f, 0.24f), mLens, new Vector3(0f, 0f, -12f), false);
            Box("Drawer", till, new Vector3(0.22f, 0.04f, 0f), new Vector3(0.22f, 0.07f, 0.36f), mMetal, null, false);
            // dusty things left on the counter
            Carton(c, new Vector3(-0.1f, 1.05f, 1.35f), new Vector3(0.32f, 0.22f, 0.26f), 12f, true);
            Cyl("Jar", c, new Vector3(0.2f, 1.13f, -0.55f), new Vector3(0.12f, 0.08f, 0.12f), mLens, null, false);
            NoShadow(Prim(PrimitiveType.Quad, "Receipt", c, new Vector3(0.15f, 1.053f, -0.3f), new Vector3(0.1f, 0.24f, 1f), mPaper, new Vector3(90f, 20f, 0f), false));
            // ivy climbing the front panel
            Prim(PrimitiveType.Quad, "CounterIvy", c, new Vector3(0.49f, 0.42f, 0.6f), new Vector3(1.1f, 0.85f, 1f), mIvy, new Vector3(0f, 90f, 4f), false);
            // stool knocked over behind it
            var stool = Group("Stool", c);
            stool.localPosition = new Vector3(-1.1f, 0.2f, 0.9f);
            stool.localRotation = Quaternion.Euler(0f, 40f, 88f);
            Cyl("Seat", stool, new Vector3(0f, 0.33f, 0f), new Vector3(0.36f, 0.025f, 0.36f), mWoodDark, null, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                Cyl("Leg", stool, new Vector3(Mathf.Cos(a) * 0.12f, 0f, Mathf.Sin(a) * 0.12f), new Vector3(0.025f, 0.33f, 0.025f), mMetalDark, null, false);
            }
        }

        /// <summary>Metal shop shelving: kick plate, uprights, boards with price rails; what is left on them stands in facings.</summary>
        static void Shelf(Transform parent, Vector3 pos, float yaw, bool stocked)
        {
            var s = Group("Shelf", parent);
            s.localPosition = pos;
            s.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var col = s.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1f, -0.02f);
            col.size = new Vector3(2.2f, 2f, 0.5f);
            Box("Back", s, new Vector3(0f, 1f, -0.22f), new Vector3(2.2f, 2f, 0.03f), mMetal, null, false);
            Box("Kick", s, new Vector3(0f, 0.06f, 0f), new Vector3(2.16f, 0.12f, 0.46f), mMetalDark, null, false);
            foreach (float x in new[] { -1.08f, 1.08f })
            {
                Box("Upright", s, new Vector3(x, 1f, -0.2f), new Vector3(0.05f, 2f, 0.05f), mMetalDark, null, false);
                Box("Side", s, new Vector3(x, 1f, 0f), new Vector3(0.03f, 2f, 0.46f), mMetalDark, null, false);
            }
            for (int i = 0; i < 4; i++)
            {
                float y = 0.15f + i * 0.52f;
                bool sag = Chance(0.15f);
                var tilt = new Vector3(0f, 0f, sag ? R(-8f, 8f) : 0f);
                Box("Board", s, new Vector3(0f, y, 0f), new Vector3(2.12f, 0.025f, 0.44f), Chance(0.3f) ? mRust : mMetal, tilt, false);
                Box("PriceRail", s, new Vector3(0f, y - 0.005f, 0.225f), new Vector3(2.12f, 0.04f, 0.012f), mPaper, tilt, false);
                if (sag || (!stocked && i > 0)) continue;
                // one product type per stretch, standing in a row
                float x = -0.95f;
                while (x < 0.95f)
                {
                    float run = R(0.3f, 0.8f);
                    int kind = rng.Next(4);
                    if (kind == 3) { x += run; continue; }                           // empty gap
                    for (float px = x; px < Mathf.Min(x + run, 0.95f); )
                    {
                        if (kind == 0)
                        {
                            Cyl("Can", s, new Vector3(px + 0.04f, y + 0.07f, R(-0.06f, 0.08f)), new Vector3(0.08f, 0.055f, 0.08f), mCanLabel[rng.Next(mCanLabel.Length)], null, false);
                            px += 0.095f;
                        }
                        else if (kind == 1)
                        {
                            Box("Pack", s, new Vector3(px + 0.07f, y + 0.12f, R(-0.04f, 0.06f)), new Vector3(0.14f, 0.22f, 0.07f), mCardboard, new Vector3(Chance(0.2f) ? R(-20f, 20f) : 0f, 0f, 0f), false);
                            px += 0.16f;
                        }
                        else
                        {
                            Cyl("Bottle", s, new Vector3(px + 0.04f, y + 0.12f, R(-0.04f, 0.06f)), new Vector3(0.07f, 0.1f, 0.07f), Chance(0.5f) ? mBottleGreen : mBottleBrown, null, false);
                            px += 0.09f;
                        }
                        if (Chance(0.25f)) px += 0.12f;                                    // gaps where things were taken
                    }
                    x += run + 0.05f;
                }
            }
        }
    }
}
