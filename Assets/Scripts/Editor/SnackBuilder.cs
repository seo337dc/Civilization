using Civ;
using UnityEngine;

namespace CivEditor
{
    /// <summary>EP.0 snack aisle: the last chip bag on its hook and the crumbs that spill out of it
    /// (<see cref="SnackBagScene"/>). The bag model is shared with the item card stage. No rng calls here, so the
    /// rest of the mart keeps its layout.</summary>
    public static partial class EP1SceneBuilder
    {
        static Material mSnackFoil, mFoilDark, mSnackPrint, mBiteHole;

        static void EnsureSnackMaterials()
        {
            if (mFoilDark) return;
            mSnackFoil = Mat("SnackFoil", new Color(0.75f, 0.25f, 0.16f), 0.7f, 0.6f);
            mFoilDark = Mat("ChipFoilDark", new Color(0.42f, 0.12f, 0.08f), 0.65f, 0.6f);
            mSnackPrint = MeshTexMat("SnackPrint", SaveTex(SnackPrintTexture(128, 160, 412), "SnackPrint"), null, Color.white, 0.55f);
            mBiteHole = CutoutMat("BiteHole", SaveTex(BiteHoleTexture(96, 413), "BiteHole"), Color.white);
        }

        /// <summary>The empty chip bag, real size, centred on the parent: print and name on -x, the chewed hole on +x.</summary>
        static void ChipBagModel(Transform bag)
        {
            EnsureSnackMaterials();
            var body = MeshGen.RoundedBox("ChipBagBody", new Vector3(0.05f, 0.29f, 0.22f), 0.02f);
            Bank(body);
            MeshObj("Body", bag, body, mSnackFoil, Vector3.zero, Quaternion.identity);
            foreach (float y in new[] { -0.152f, 0.152f })
                Box("Crimp", bag, new Vector3(0f, y, 0f), new Vector3(0.012f, 0.026f, 0.224f), mFoilDark, null, false);
            Box("HangTab", bag, new Vector3(0f, 0.175f, 0f), new Vector3(0.006f, 0.025f, 0.05f), mFoilDark, null, false);
            Prim(PrimitiveType.Quad, "Print", bag, new Vector3(-0.0262f, -0.01f, 0f), new Vector3(0.2f, 0.25f, 1f), mSnackPrint, new Vector3(0f, 90f, 0f), false);
            if (mSignText)
            {
                var tg = new GameObject("Name");
                tg.transform.SetParent(bag, false);
                tg.transform.localPosition = new Vector3(-0.0268f, 0.075f, 0f);
                tg.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                var wt = tg.AddComponent<WorldText>();
                wt.text = "감자칩";
                wt.characterSize = 0.0042f;
                wt.color = new Color(0.98f, 0.9f, 0.62f);
                wt.material = mSignText;
            }
            Prim(PrimitiveType.Quad, "Bite", bag, new Vector3(0.0263f, -0.07f, 0.03f), new Vector3(0.13f, 0.1f, 1f), mBiteHole, new Vector3(0f, -90f, 8f), false);
        }

        static SnackBagScene SnackPoi(Transform g)
        {
            bool prev = makeStatic;
            makeStatic = false;
            var root = new GameObject("ChipBag_POI");
            root.transform.SetParent(g, false);
            root.transform.position = new Vector3(18.7f, 0f, 113.9f);
            var t = root.transform;

            // peg hook sticking out of the gondola end
            Cyl("Hook", t, new Vector3(0.18f, 1.5f, 0f), new Vector3(0.008f, 0.12f, 0.008f), mMetal, new Vector3(0f, 0f, 90f), false);

            var bag = Group("Bag", t);
            bag.localPosition = new Vector3(0.1f, 1.33f, 0f);
            bag.localRotation = Quaternion.Euler(0f, 0f, 8f);
            ChipBagModel(bag);

            // where the empty bag ends up once he lets it drop
            var rest = Group("RestPose", t);
            rest.position = root.transform.position + new Vector3(-0.2f, 0.065f, 0.3f);
            rest.rotation = Quaternion.Euler(0f, 35f, 90f);

            var bits = new Transform[14];
            for (int i = 0; i < bits.Length; i++)
            {
                bool flake = i % 2 == 0;
                float s = 0.012f + (i % 5) * 0.004f;
                var b = flake
                    ? Prim(PrimitiveType.Quad, "Flake", t, Vector3.zero, new Vector3(s * 1.4f, s, 1f), i % 4 == 0 ? mSnackFoil : mFoilDark, null, false)
                    : Box("Crumb", t, Vector3.zero, new Vector3(s * 0.6f, s * 0.35f, s * 0.5f), mBark, null, false);
                bits[i] = b.transform;
            }

            var sc = root.AddComponent<SnackBagScene>();
            sc.bag = bag;
            sc.restPose = rest;
            sc.bits = bits;
            AddStory(root, "snack", "봉지 집기", 2.2f, 0f, new Vector3(-0.1f, 1.95f, 0f), null, null).label = "과자 진열대";
            makeStatic = prev;
            return sc;
        }

        /// <summary>Front of the chip bag: red foil with a vertical sheen, a dark band, a big golden potato chip.</summary>
        static Texture2D SnackPrintTexture(int w, int h, int seed)
        {
            var t = NewTex(w, h);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                Color c = new Color(0.7f, 0.2f, 0.12f) * (0.85f + 0.3f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos((u - 0.35f) * 5f)), 3f));
                if (v > 0.7f && v < 0.92f) c = Color.Lerp(c, new Color(0.18f, 0.08f, 0.06f), 0.8f);           // name band
                float dx = (u - 0.5f) * 1.25f, dy = (v - 0.36f) * h / w * 1.25f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float wob = 0.26f + 0.02f * Mathf.Sin(Mathf.Atan2(dy, dx) * 7f);
                if (r < wob) c = Color.Lerp(new Color(0.95f, 0.75f, 0.32f), new Color(0.8f, 0.55f, 0.2f), r / wob);
                if (r < wob && VNoise(u, v, 18, seed) > 0.72f) c *= 0.85f;                                  // chip bubbles
                if (r > wob && r < wob + 0.05f) c = Color.Lerp(c, new Color(1f, 0.9f, 0.6f), 0.5f);          // burst ring
                if (v < 0.1f && u > 0.2f && u < 0.8f) c = Color.Lerp(c, new Color(0.95f, 0.85f, 0.6f), 0.55f);
                c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.4f), 0.22f * Fbm(u, v, 4, 3, seed + 1));        // faded, scuffed
                c.a = 1f;
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>The hole the rats chewed: a dark ragged opening with torn silver lining around it.</summary>
        static Texture2D BiteHoleTexture(int n, int seed)
        {
            var t = NewTex(n, n);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Atan2(v, u);
                float r = Mathf.Sqrt(u * u + v * v);
                float edge = 0.62f + 0.16f * (VNoise(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f, 9, seed) - 0.5f) * 2f
                             + 0.05f * Mathf.Sin(a * 23f);
                Color c;
                if (r < edge - 0.12f) c = new Color(0.035f, 0.03f, 0.028f, 1f);
                else if (r < edge) c = new Color(0.62f, 0.62f, 0.6f, 1f) * (0.8f + 0.3f * VNoise(u, v, 30, seed + 1));
                else c = new Color(0f, 0f, 0f, 0f);
                c.a = r < edge ? 1f : 0f;
                px[y * n + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
