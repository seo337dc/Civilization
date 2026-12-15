using Civ;
using UnityEditor;
using UnityEngine;

namespace CivEditor
{
    /// <summary>
    /// The street surface and the overpass: textured asphalt / paving / concrete, stone curbs, drains, manholes,
    /// worn markings, cracks, potholes and moss as flat decals, and a broken concrete overpass with girders,
    /// hammerhead piers, Jersey barriers, dangling rebar, a hanging girder, a fallen deck slab, ivy and a road sign.
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        static Material mAsphaltT, mPavingT, mConcreteT, mCurbT, mDecalMoss, mDecalCrack, mDecalStain, mDecalPatch, mPaintW, mPaintY,
            mRoadSign, mSignWhite, mRoadSignText;

        // ============================================================ materials

        static void CreateRoadMaterials()
        {
            var asA = SaveTex(AsphaltTexture(1024, out var asH), "AsphaltAlbedo");
            var asN = SaveTex(NormalFromHeight(asH, 1024, 3f), "AsphaltNormal");
            var paA = SaveTex(PavingTexture(512, out var paH), "PavingAlbedo");
            var paN = SaveTex(NormalFromHeight(paH, 512, 4f), "PavingNormal");
            var coA = SaveTex(ConcreteTexture(512, out var coH), "ConcreteAlbedo");
            var coN = SaveTex(NormalFromHeight(coH, 512, 3f), "ConcreteNormal");

            mAsphaltT = TexMat("AsphaltT", asA, asN, Color.white, 6f, 0.1f);
            mPavingT = TexMat("PavingT", paA, paN, Color.white, 2.4f, 0.08f);
            mConcreteT = TexMat("ConcreteT", coA, coN, Color.white, 4f);
            mCurbT = TexMat("CurbT", coA, coN, new Color(1.1f, 1.08f, 1.02f), 2f);

            mDecalMoss = TransparentMat("DecalMoss", SaveTex(MossDecalTexture(256, 3), "DecalMoss"), new Color(1f, 1f, 1f, 1f));
            mDecalCrack = TransparentMat("DecalCrack", SaveTex(CrackDecalTexture(512, 128, 4), "DecalCrack"), new Color(1f, 1f, 1f, 1f));
            mDecalStain = TransparentMat("DecalStain", SaveTex(StainDecalTexture(256, 5), "DecalStain"), new Color(0.05f, 0.045f, 0.04f, 0.8f));
            mDecalPatch = TransparentMat("DecalPatch", SaveTex(PatchDecalTexture(256, 6), "DecalPatch"), new Color(1f, 1f, 1f, 1f));
            var paint = SaveTex(PaintDecalTexture(64, 256, 7), "DecalPaint");
            mPaintW = TransparentMat("PaintWhite", paint, new Color(0.78f, 0.76f, 0.7f, 0.85f));
            mPaintY = TransparentMat("PaintYellow", paint, new Color(0.78f, 0.62f, 0.25f, 0.85f));

            mRoadSign = Mat("RoadSignGreen", new Color(0.09f, 0.26f, 0.17f), 0.25f, 0.1f);
            mSignWhite = Mat("RoadSignWhite", new Color(0.72f, 0.72f, 0.68f), 0.2f);
            mRoadSignText = new Material(Shader.Find("Civ/WorldText"));
            AssetDatabase.CreateAsset(mRoadSignText, $"{Gen}/Materials/RoadSignText.mat");
        }

        // ============================================================ textures

        /// <summary>Tileable Worley: distance to nearest and second-nearest feature point (cells wrap with `period`).</summary>
        static void Worley(float u, float v, int period, int seed, out float f1, out float f2)
        {
            float x = u * period, y = v * period;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            f1 = f2 = 9f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 1);
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) f2 = d;
            }
        }

        static Texture2D AsphaltTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float tone = 0.25f + (Fbm(u, v, 6, 4, 201) - 0.5f) * 0.09f;
                tone *= Mathf.Lerp(0.84f, 1.14f, Fbm(u, v, 2, 3, 202));            // worn / darker lanes
                float agg = Hash(x, y, 203);
                float grain = VNoise(u, v, 256, 204);
                tone += (grain - 0.5f) * 0.05f;
                float h = 0.6f + (grain - 0.5f) * 0.3f;
                if (agg > 0.94f) { tone += 0.09f; h += 0.25f; }                   // exposed light stones
                else if (agg < 0.06f) { tone -= 0.05f; h -= 0.15f; }
                // meandering hairline cracks (open lines from a ridged, domain-warped noise), only in some regions;
                // the big cracks are decals on top
                float warp = (Fbm(u, v, 4, 2, 208) - 0.5f) * 0.25f;
                float ridge = Mathf.Abs(Fbm((u + warp + 1f) % 1f, v, 4, 3, 205) - 0.5f);
                float region = Fbm(u, v, 3, 3, 206);
                float wid = Mathf.Lerp(0f, 0.01f, Mathf.SmoothStep(0.52f, 0.66f, region));
                if (ridge < wid) { tone *= 0.45f; h = 0.2f; }
                else if (ridge < wid * 2.2f) tone *= 0.88f;
                // oil / water stains
                float stain = Fbm(u, v, 4, 3, 207);
                tone *= Mathf.Lerp(1f, 0.72f, Mathf.SmoothStep(0.62f, 0.75f, stain));
                px[y * n + x] = new Color(tone, tone * 0.985f, tone * 0.95f, 1f);
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Square concrete paving slabs (4×4 per tile), uneven and cracked, mossy joints.</summary>
        static Texture2D PavingTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color[n * n];
            height = new float[n * n];
            const int slabs = 4;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float sx = u * slabs, sy = v * slabs;
                int ix = Mathf.FloorToInt(sx), iy = Mathf.FloorToInt(sy);
                float fx = sx - ix, fy = sy - iy;
                float joint = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy));
                float hs = Hash(ix, iy, 301), hs2 = Hash(ix, iy, 302), hs3 = Hash(ix, iy, 303);
                float nz = Fbm(u, v, 16, 3, 304);
                float tone = Mathf.Lerp(0.5f, 0.64f, hs) * (0.9f + nz * 0.2f);
                tone *= Mathf.Lerp(0.8f, 1.05f, Fbm(u, v, 2, 3, 305));
                float h = 0.7f + ((hs2 - 0.5f) * (fx - 0.5f) + (hs3 - 0.5f) * (fy - 0.5f)) * 0.5f + (nz - 0.5f) * 0.15f;
                Color c = new Color(tone, tone * 0.98f, tone * 0.93f);
                if (hs2 > 0.7f)
                {
                    // a crack across this slab
                    float a = hs3 * Mathf.PI, d = Mathf.Abs((fx - 0.5f) * Mathf.Sin(a) - (fy - 0.5f) * Mathf.Cos(a) + (hs - 0.5f) * 0.3f);
                    d += (VNoise(u, v, 64, 306) - 0.5f) * 0.03f;
                    if (d < 0.012f) { c *= 0.35f; h = 0.2f; }
                }
                if (joint < 0.022f)
                {
                    float moss = VNoise(u, v, 32, 307);
                    c = Color.Lerp(new Color(0.12f, 0.12f, 0.1f), new Color(0.2f, 0.26f, 0.1f), moss);
                    h = 0.1f;
                }
                c.a = 1f;
                px[y * n + x] = c;
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Cast-in-place concrete: board-form lines, tie holes, stains.</summary>
        static Texture2D ConcreteTexture(int n, out float[] height)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color[n * n];
            height = new float[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float nz = Fbm(u, v, 8, 5, 401);
                float tone = 0.56f + (nz - 0.5f) * 0.14f;
                float h = 0.7f + (nz - 0.5f) * 0.3f;
                float board = v * 8f;
                float bf = board - Mathf.Floor(board);
                if (bf < 0.012f || bf > 0.988f) { tone *= 0.8f; h -= 0.2f; }
                tone *= 0.97f + 0.06f * Hash(Mathf.FloorToInt(board), 0, 402);    // board-to-board shade
                float tx = u * 4f, ty = v * 4f;
                float dx = tx - Mathf.Floor(tx) - 0.5f, dy = ty - Mathf.Floor(ty) - 0.5f;
                if (dx * dx + dy * dy < 0.0016f) { tone *= 0.45f; h = 0.1f; }    // tie holes
                float streak = VNoise(u, 0.3f, 24, 403) * Fbm(u, v, 3, 2, 404);
                tone *= Mathf.Lerp(1f, 0.7f, Mathf.SmoothStep(0.3f, 0.6f, streak));
                tone *= Mathf.Lerp(0.85f, 1.05f, Fbm(u, v, 2, 3, 405));
                px[y * n + x] = new Color(tone, tone * 0.985f, tone * 0.95f, 1f);
                height[y * n + x] = h;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D NewDecal(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };

        static Texture2D MossDecalTexture(int n, int seed)
        {
            var t = NewDecal(n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float dx = u - 0.5f, dy = v - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float shape = Fbm(u, v, 4, 4, seed) * 1.2f - r * 0.75f;
                float a = Mathf.SmoothStep(0.05f, 0.25f, shape);
                float spot = VNoise(u, v, 48, seed + 5);
                Color c = Color.Lerp(new Color(0.16f, 0.21f, 0.07f), new Color(0.3f, 0.35f, 0.12f), Fbm(u, v, 16, 3, seed + 9));
                if (spot > 0.75f) c = Color.Lerp(c, new Color(0.38f, 0.33f, 0.16f), 0.5f);       // dry brown bits
                c.a = a * (0.75f + spot * 0.25f);
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D CrackDecalTexture(int w, int h, int seed)
        {
            var t = NewDecal(w, h);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.05f, 0.045f, 0.04f, 0f);
            var r = new System.Random(seed);
            void Stamp(float cx, float cy, float rad, float a)
            {
                for (int y = Mathf.FloorToInt(cy - rad - 3); y <= cy + rad + 3; y++)
                for (int x = Mathf.FloorToInt(cx - rad - 3); x <= cx + rad + 3; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float k = d < rad ? a : Mathf.Max(0f, (1f - (d - rad) / 3f)) * a * 0.35f;  // dark core + soft dirty halo
                    ref Color p = ref px[y * w + x];
                    p.a = Mathf.Max(p.a, k);
                }
            }
            void Walk(float x, float y, float dir, float len, float width)
            {
                for (float s = 0; s < len; s += 1f)
                {
                    dir += ((float)r.NextDouble() - 0.5f) * 0.35f;
                    dir = Mathf.Lerp(dir, 0f, 0.02f);
                    x += Mathf.Cos(dir); y += Mathf.Sin(dir);
                    float taper = Mathf.Min(1f, Mathf.Min(s, len - s) / 25f);
                    Stamp(x, y, width * (0.4f + 0.6f * taper), 0.95f);
                    if (r.NextDouble() < 0.012 && width > 1f)
                        Walk(x, y, dir + (r.NextDouble() < 0.5 ? 1f : -1f) * (0.5f + (float)r.NextDouble()), len * 0.3f, width * 0.6f);
                }
            }
            Walk(4f, h * 0.5f, 0f, w - 8f, 2.2f);
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D StainDecalTexture(int n, int seed)
        {
            var t = NewDecal(n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float dx = u - 0.5f, dy = v - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01((Fbm(u, v, 5, 4, seed) - r * 0.6f) * 2.2f);
                px[y * n + x] = new Color(1f, 1f, 1f, a * a);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Repaired asphalt patch: darker, rough-edged rectangle with a pale sealed seam.</summary>
        static Texture2D PatchDecalTexture(int n, int seed)
        {
            var t = NewDecal(n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float jag = (VNoise(u, v, 24, seed) - 0.5f) * 0.05f;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) + jag;
                float tone = 0.16f + (VNoise(u, v, 128, seed + 1) - 0.5f) * 0.05f + (Hash(x, y, seed + 2) > 0.95f ? 0.06f : 0f);
                Color c = new Color(tone, tone * 0.98f, tone * 0.96f, 1f);
                if (edge < 0.03f) c = new Color(0.12f, 0.115f, 0.11f, edge < 0.012f ? 0f : 0.9f);   // tar seam
                else if (edge < 0.05f) c.a = 0.95f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D PaintDecalTexture(int w, int h, int seed)
        {
            var t = NewDecal(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                float wear = Fbm(u, v * 4f % 1f, 4, 4, seed) * 0.6f + VNoise(u, v, 32, seed + 3) * 0.4f;
                float edge = Mathf.Min(u, 1f - u) + (VNoise(u, v, 40, seed + 4) - 0.5f) * 0.12f;
                float a = Mathf.SmoothStep(0.36f, 0.44f, wear) * Mathf.SmoothStep(0.02f, 0.08f, edge) * Mathf.SmoothStep(0f, 0.03f, Mathf.Min(v, 1f - v));
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ============================================================ street surface

        static int decalLayer;

        /// <summary>Flat decal lying on the ground (or sidewalk) at (x, z).</summary>
        static void Decal(Transform g, Material m, float x, float z, float w, float l, float yaw)
        {
            decalLayer = (decalLayer + 1) % 40;
            float y = GroundY(x) + 0.006f + decalLayer * 0.0004f;
            NoShadow(Prim(PrimitiveType.Quad, "Decal", g, new Vector3(x, y, z), new Vector3(w, l, 1f), m, new Vector3(90f, yaw, 0f), false));
        }

        static void BuildRoad(Transform env)
        {
            var g = Group("Ground", env);
            const float z0 = -25f, z1 = 135f;
            Box("Ground", g, new Vector3(0f, -0.5f, 100f), new Vector3(220f, 1f, 320f), mAsphaltT);
            Box("SidewalkL", g, new Vector3(-8.25f, 0.075f, 55f), new Vector3(4.5f, 0.15f, 160f), mPavingT);
            Box("SidewalkR", g, new Vector3(8.25f, 0.075f, 55f), new Vector3(4.5f, 0.15f, 160f), mPavingT);

            foreach (float s in new[] { -1f, 1f })
            {
                // stone curb in short blocks, a few shifted, tilted or gone
                for (float z = z0; z < z1;)
                {
                    float l = R(0.9f, 1.4f);
                    if (!Chance(0.04f))
                    {
                        Vector3 e = Chance(0.1f) ? new Vector3(R(-4f, 4f), R(-4f, 4f), s * R(2f, 9f)) : new Vector3(0f, R(-0.6f, 0.6f), 0f);
                        Box("Curb", g, new Vector3(s * 6.08f, 0.09f, z + l * 0.5f), new Vector3(0.24f, 0.2f, l - 0.02f), mCurbT, e, false);
                    }
                    z += l;
                }
                // gutter grime and moss along the curb line
                for (float z = z0; z < z1; z += R(4f, 9f))
                    Decal(g, Chance(0.5f) ? mDecalMoss : mDecalStain, s * R(5.4f, 5.75f), z, R(0.5f, 1f), R(2f, 5f), R(-4f, 4f));
                // storm drains at the curb
                for (float z = z0 + R(5f, 15f); z < z1; z += R(18f, 28f))
                {
                    Box("DrainFrame", g, new Vector3(s * 5.72f, 0.012f, z), new Vector3(0.48f, 0.024f, 0.95f), mMetalDark, null, false);
                    for (int b = 0; b < 7; b++)
                        Box("DrainBar", g, new Vector3(s * 5.72f, 0.03f, z - 0.39f + b * 0.13f), new Vector3(0.42f, 0.02f, 0.035f), mRust, null, false);
                    Box("DrainHole", g, new Vector3(s * 5.99f, 0.07f, z), new Vector3(0.02f, 0.1f, 0.8f), mInterior, null, false);
                }
                // paving slabs pushed up by roots
                for (int i = 0; i < 6; i++)
                {
                    float z = R(z0 + 2f, z1 - 2f), x = s * R(6.6f, 10f);
                    Box("LiftedSlab", g, new Vector3(x, 0.18f, z), new Vector3(0.6f, 0.08f, 0.6f), mPavingT, new Vector3(R(-14f, 14f), R(-10f, 10f), R(-14f, 14f)), false);
                    Decal(g, mDecalMoss, x + R(-0.4f, 0.4f), z + R(-0.4f, 0.4f), R(0.6f, 1.2f), R(0.6f, 1.2f), R(0f, 360f));
                }
                // edge line (solid, worn, broken)
                for (float z = z0; z < z1; z += 6f)
                    if (!Chance(0.2f)) Decal(g, mPaintW, s * 5.3f, z + 3f, 0.14f, R(4f, 6f), R(-0.5f, 0.5f));
            }

            // centre line: dashed, worn yellow
            for (float z = z0; z < z1; z += 6f)
                if (!Chance(0.2f)) Decal(g, mPaintY, R(-0.04f, 0.04f), z, 0.15f, R(2.4f, 3.1f), R(-1.5f, 1.5f));
            // a faded crosswalk
            for (float x = -4.75f; x <= 4.8f; x += 1.1f)
                if (!Chance(0.12f)) Decal(g, mPaintW, x, 52f, 0.55f, 3.2f, R(-1f, 1f));

            // long cracks across and along the road, repair patches, stains, moss
            for (int i = 0; i < 70; i++)
            {
                float x = R(-5.6f, 5.6f), z = R(z0, z1);
                Decal(g, mDecalCrack, x, z, R(2.5f, 7f), R(0.35f, 0.7f), R(0f, 360f));
            }
            for (int i = 0; i < 18; i++)
                Decal(g, mDecalPatch, R(-4.5f, 4.5f), R(z0, z1), R(1f, 3f), R(1f, 4f), R(-4f, 4f) + (Chance(0.5f) ? 90f : 0f));
            for (int i = 0; i < 40; i++)
                Decal(g, mDecalStain, R(-5.5f, 5.5f), R(z0, z1), R(0.8f, 3f), R(0.8f, 3f), R(0f, 360f));
            for (int i = 0; i < 110; i++)
            {
                float x = Chance(0.35f) ? R(-0.6f, 0.6f) : R(-10.3f, 10.3f);   // moss likes the centre seam too
                Decal(g, mDecalMoss, x, R(z0, z1), R(0.6f, 2.6f), R(0.6f, 2.6f), R(0f, 360f));
            }

            // manholes
            for (int i = 0; i < 6; i++)
            {
                float x = R(-3.5f, 3.5f), z = R(z0 + 5f, z1 - 5f);
                Cyl("ManholeRing", g, new Vector3(x, 0.004f, z), new Vector3(1f, 0.006f, 1f), mConcreteT, null, false);
                Cyl("Manhole", g, new Vector3(x, 0.012f, z), new Vector3(0.74f, 0.01f, 0.74f), Chance(0.5f) ? mMetalDark : mRust, null, false);
            }

            // potholes: dark hollow, crumbled asphalt rim, grit
            for (int i = 0; i < 9; i++)
            {
                float x = R(-5f, 5f), z = R(z0 + 4f, z1 - 4f), rad = R(0.35f, 0.8f);
                Decal(g, mDecalStain, x, z, rad * 2.6f, rad * 2.2f, R(0f, 360f));
                NoShadow(Cyl("PotholeDark", g, new Vector3(x, 0.008f, z), new Vector3(rad * 1.5f, 0.004f, rad * 1.2f), mAsh, new Vector3(0f, R(0f, 180f), 0f), false));
                for (int k = 0; k < 7; k++)
                {
                    float a = R(0f, Mathf.PI * 2f);
                    Box("PotholeRim", g, new Vector3(x + Mathf.Cos(a) * rad * 0.8f, 0.02f, z + Mathf.Sin(a) * rad * 0.65f), new Vector3(R(0.15f, 0.35f), 0.04f, R(0.12f, 0.28f)),
                        mAsphaltT, new Vector3(R(-15f, 15f), R(0f, 360f), R(-15f, 15f)), false);
                }
                for (int k = 0; k < 5; k++)
                    Box("Grit", g, new Vector3(x + R(-rad, rad), 0.015f, z + R(-rad, rad)), Vector3.one * R(0.04f, 0.1f), mConcrete[rng.Next(mConcrete.Length)],
                        new Vector3(R(0f, 360f), R(0f, 360f), 0f), false);
            }

            MergeGroup(g, "Road");
        }

        // ============================================================ overpass

        static void BuildOverpass(Transform env)
        {
            var r = Group("Overpass", env);
            const float z = 95f, yTop = 9.15f, slab = 0.45f, gH = 1.1f, halfW = 3.5f;
            float[] girders = { -2.6f, -0.9f, 0.9f, 2.6f };
            float girderBottom = yTop - slab - gH;

            void Span(float x0, float x1)
            {
                float cx = (x0 + x1) * 0.5f, len = x1 - x0;
                Box("Deck", r, new Vector3(cx, yTop - slab * 0.5f, z), new Vector3(len, slab, halfW * 2f), mConcreteT);
                foreach (float o in girders)
                {
                    Box("GirderWeb", r, new Vector3(cx, yTop - slab - gH * 0.5f, z + o), new Vector3(len, gH, 0.22f), mConcreteT, null, false);
                    Box("GirderFlange", r, new Vector3(cx, girderBottom + 0.07f, z + o), new Vector3(len, 0.14f, 0.55f), mConcreteT, null, false);
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    Box("Fascia", r, new Vector3(cx, yTop - 0.55f, z + s * (halfW - 0.08f)), new Vector3(len, 1.1f, 0.2f), mConcreteT, null, false);
                    Box("Drip", r, new Vector3(cx, yTop + 0.03f, z + s * (halfW + 0.02f)), new Vector3(len, 0.12f, 0.3f), mConcreteT, null, false);
                    // Jersey barrier segments
                    for (float x = x0 + 1.5f; x < x1 - 0.4f; x += 3f)
                    {
                        if (Chance(0.1f)) continue;
                        Vector3 e = Chance(0.12f) ? new Vector3(R(-6f, 6f), R(-8f, 8f), R(-5f, 5f)) : Vector3.zero;
                        float l = Mathf.Min(2.95f, x1 - x + 1.45f);
                        Box("BarrierBase", r, new Vector3(x, yTop + 0.2f, z + s * (halfW - 0.35f)), new Vector3(l, 0.4f, 0.6f), mConcreteT, e, false);
                        Box("BarrierTop", r, new Vector3(x, yTop + 0.68f, z + s * (halfW - 0.3f)), new Vector3(l, 0.56f, 0.26f), mConcreteT, e, false);
                    }
                    // ivy pouring over the edge
                    for (float x = x0 + R(0.5f, 2f); x < x1 - 0.5f; x += R(1.2f, 3.5f))
                    {
                        if (Chance(0.3f)) continue;
                        float w = R(0.9f, 2.4f), h = w * 2f * R(0.8f, 1.3f);
                        Prim(PrimitiveType.Quad, "BridgeIvy", r, new Vector3(x, yTop + 0.4f - h * 0.5f, z + s * (halfW + 0.2f + R(0f, 0.08f))), new Vector3(w, h, 1f), mIvyHang,
                            new Vector3(0f, 0f, 0f), false);
                    }
                    for (int k = 0; k < (int)(len / 4f); k++)
                    {
                        float x = R(x0 + 0.5f, x1 - 0.5f), sz = R(0.7f, 1.4f);
                        Prim(PrimitiveType.Quad, "DeckWeeds", r, new Vector3(x, yTop + sz * 0.4f, z + s * (halfW - 0.9f)), new Vector3(sz * 1.3f, sz, 1f), mIvy,
                            new Vector3(0f, R(-30f, 30f), 0f), false);
                    }
                    // water stains running down the fascia
                    for (float x = x0 + R(0.5f, 2f); x < x1; x += R(2f, 5f))
                        NoShadow(Box("FasciaStreak", r, new Vector3(x, yTop - 1.2f, z + s * (halfW + 0.025f)), new Vector3(R(0.5f, 1.5f), 1.4f, 0.005f), mStreak, null, false));
                }
                Box("DeckMoss", r, new Vector3(cx, yTop + 0.01f, z), new Vector3(len * 0.8f, 0.02f, halfW), mMossDark, null, false);
            }

            Span(-21f, -0.3f);
            Span(3.2f, 21f);

            // hammerhead piers
            foreach (float px in new[] { -8f, 8.2f })
            {
                float capTop = girderBottom, capH = 1f, colTop = capTop - capH;
                Box("PierCap", r, new Vector3(px, capTop - capH * 0.5f, z), new Vector3(1.8f, capH, halfW * 2f + 0.2f), mConcreteT);
                Box("PierCapTaper", r, new Vector3(px, colTop - 0.25f, z), new Vector3(1.5f, 0.5f, 3.2f), mConcreteT, null, false);
                foreach (float o in girders)
                    Box("Bearing", r, new Vector3(px, capTop + 0.04f, z + o), new Vector3(0.5f, 0.08f, 0.5f), mMetalDark, null, false);
                Cyl("Column", r, new Vector3(px, colTop * 0.5f, z), new Vector3(1.35f, colTop * 0.5f, 1.35f), mConcreteT);
                Box("Footing", r, new Vector3(px, GroundY(px) + 0.12f, z), new Vector3(2.2f, 0.24f, 2.2f), mConcreteT, null, false);
                Prim(PrimitiveType.Quad, "PierIvy", r, new Vector3(px, R(1.5f, 3f), z - 0.72f), new Vector3(R(1f, 1.6f), R(2.5f, 4f), 1f), mIvy, null, false);
                NoShadow(Box("PierStreak", r, new Vector3(px, colTop - 1.2f, z - 0.68f), new Vector3(0.9f, 2.2f, 0.005f), mStreak, null, false));
            }

            // broken ends: ragged concrete and rebar hanging into the gap
            foreach (var (xe, dir) in new[] { (-0.3f, 1f), (3.2f, -1f) })
            {
                for (int k = 0; k < 6; k++)
                    Box("BrokenEdge", r, new Vector3(xe + dir * R(-0.3f, 0.15f), yTop - R(0.1f, 0.6f), z + R(-halfW + 0.4f, halfW - 0.4f)),
                        new Vector3(R(0.3f, 0.7f), R(0.3f, 0.6f), R(0.5f, 1.4f)), mConcreteT, new Vector3(R(-20f, 20f), R(-20f, 20f), R(-30f, 30f)), false);
                for (int k = 0; k < 16; k++)
                {
                    float l = R(0.5f, 2.4f), a = R(15f, 70f);
                    float zz = z + R(-halfW + 0.3f, halfW - 0.3f);
                    Vector3 root = new Vector3(xe, yTop - R(0.15f, 0.4f), zz);
                    Vector3 d = new Vector3(dir * Mathf.Cos(a * Mathf.Deg2Rad), -Mathf.Sin(a * Mathf.Deg2Rad), 0f);
                    Box("Rebar", r, root + d * l * 0.5f, new Vector3(l, 0.035f, 0.035f), mRust, new Vector3(R(-8f, 8f), R(-10f, 10f), -dir * a), false);
                }
            }
            // a deck piece still hinged on its rebar, hanging off the right end
            Box("HangingSlab", r, new Vector3(1.45f, yTop - 1.8f, z + 0.6f), new Vector3(4.4f, slab, 4.8f), mConcreteT, new Vector3(R(-4f, 4f), R(-6f, 6f), 40f), false);
            // a girder torn loose from the left end, its far end resting on the road
            Box("FallenGirder", r, new Vector3(1.35f, 3.85f, z - 1.4f), new Vector3(8.2f, 1.1f, 0.3f), mConcreteT, new Vector3(0f, 8f, -68f));
            // the deck slab that fell onto the road
            Box("FallenSlab", r, new Vector3(1.4f, 0.55f, z + 1.2f), new Vector3(4.2f, slab, 5.6f), mConcreteT, new Vector3(R(-6f, 6f), R(-12f, 12f), R(8f, 13f)));
            Rubble(r, new Vector3(1.5f, 0f, z), 3.8f, 18, 0.25f, 1.4f);
            for (int k = 0; k < 4; k++)
                Decal(r, mDecalStain, R(-1f, 4f), z + R(-3f, 3f), R(1.5f, 3f), R(1.5f, 3f), R(0f, 360f));

            // overhead road sign on the near fascia, facing the street the player walks up
            float sx = -4.6f, sy = yTop - 0.45f, sz = z - halfW - 0.32f;
            Box("SignBracketL", r, new Vector3(sx - 1.4f, sy + 0.2f, sz + 0.15f), new Vector3(0.08f, 0.08f, 0.3f), mMetalDark, null, false);
            Box("SignBracketR", r, new Vector3(sx + 1.4f, sy + 0.2f, sz + 0.15f), new Vector3(0.08f, 0.08f, 0.3f), mMetalDark, null, false);
            var signTilt = new Vector3(R(-3f, 3f), 0f, R(-4f, -1f));
            Box("RoadSign", r, new Vector3(sx, sy, sz), new Vector3(3.8f, 1.5f, 0.06f), mRoadSign, signTilt, false);
            Box("RoadSignBorder", r, new Vector3(sx, sy, sz + 0.01f), new Vector3(3.92f, 1.62f, 0.05f), mSignWhite, signTilt, false);
            NoShadow(Box("SignStreak", r, new Vector3(sx + 0.6f, sy - 0.2f, sz - 0.035f), new Vector3(1.2f, 1.1f, 0.005f), mStreak, signTilt, false));
            var txt = new GameObject("RoadSignText");
            txt.transform.SetParent(r, false);
            txt.transform.position = new Vector3(sx - 0.1f, sy + 0.05f, sz - 0.05f);
            txt.transform.rotation = Quaternion.Euler(signTilt);
            var wt = txt.AddComponent<WorldText>();
            wt.text = "도  심\n← 강변로";
            wt.characterSize = 0.05f;
            wt.color = new Color(0.75f, 0.75f, 0.7f);
            wt.material = mRoadSignText;

            // a bent lamp post up on the deck
            foreach (var (lx, bend) in new[] { (-14f, 0f), (12f, 24f) })
            {
                Cyl("DeckLampPole", r, new Vector3(lx, yTop + 2.2f, z - halfW + 0.4f), new Vector3(0.12f, 2.2f, 0.12f), mMetalDark, new Vector3(bend, 0f, bend * 0.5f), false);
            }

            MergeGroup(r, "Overpass");
        }
    }
}
