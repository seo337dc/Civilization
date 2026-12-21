using Civ;
using UnityEditor;
using UnityEngine;

namespace CivEditor
{
    /// <summary>EP.0 knife props: the blister pack under the collapsed shelf, and the flyer on a carton where the
    /// survivor tests the blade (the <see cref="PaperCut"/> close-up).</summary>
    public static partial class EP1SceneBuilder
    {
        static Material mBlister, mFlyerL, mFlyerR, mCutGuide, mCutLine;

        static Material UnlitMat(string name, Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
        }

        static void CreatePaperCutMaterials()
        {
            mBlister = TransparentMat("Blister", null, new Color(0.86f, 0.9f, 0.92f, 0.2f));
            mBlister.SetFloat("_Smoothness", 0.9f);
            var flyer = SaveTex(FlyerTexture(256, 360, 311), "Flyer");
            mFlyerL = MeshTexMat("FlyerLeft", flyer, null, Color.white, 0.04f);
            mFlyerL.SetTextureScale("_BaseMap", new Vector2(0.5f, 1f));
            mFlyerR = MeshTexMat("FlyerRight", flyer, null, Color.white, 0.04f);
            mFlyerR.SetTextureScale("_BaseMap", new Vector2(0.5f, 1f));
            mFlyerR.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0f));
            mCutGuide = UnlitMat("CutGuide", new Color(1f, 0.82f, 0.5f));
            mCutLine = UnlitMat("CutLine", new Color(0.08f, 0.065f, 0.05f));
        }

        /// <summary>Kitchen knife sealed in a clear blister on a printed card, lying in the junk.</summary>
        static GameObject KnifePack(Transform parent)
        {
            CreatePaperCutMaterials();
            var pack = Group("KnifePack", parent);
            pack.localPosition = new Vector3(0f, 0.04f, 0f);
            pack.localRotation = Quaternion.Euler(1.5f, 118f, -2f);
            Box("Card", pack, new Vector3(0f, 0.003f, 0f), new Vector3(0.42f, 0.005f, 0.13f), mCardboard, null, false);
            Box("CardLabel", pack, new Vector3(-0.15f, 0.0058f, 0f), new Vector3(0.09f, 0.001f, 0.11f), mSignRed, null, false);
            var model = Group("Knife", pack);
            model.localPosition = new Vector3(-0.03f, 0.018f, 0f);
            model.localRotation = Quaternion.Euler(90f, 0f, 0f);
            KnifeModel(model);
            NoShadow(Box("Blister", pack, new Vector3(-0.005f, 0.02f, 0f), new Vector3(0.37f, 0.03f, 0.075f), mBlister, null, false));
            return pack.gameObject;
        }

        /// <summary>A closed carton by the knife with an old "알뜰 특가" flyer on top. The flyer is two halves that meet
        /// on the cut line, so it can fall apart once the blade has gone through.</summary>
        static PaperCut PaperPoi(Transform g)
        {
            bool prev = makeStatic;
            makeStatic = false;

            var root = new GameObject("Paper_POI");
            root.transform.SetParent(g, false);
            root.transform.position = new Vector3(23.3f, 0f, 119.3f);
            var t = root.transform;
            const float top = 0.48f;
            Box("Carton", t, new Vector3(0f, (top - 0.04f) * 0.5f + 0.04f, 0f), new Vector3(0.62f, top - 0.04f, 0.52f), mCardboard);
            Box("Tape", t, new Vector3(0f, top + 0.0008f, 0f), new Vector3(0.62f, 0.0015f, 0.06f), mPlasticB, null, false);

            var sheet = Group("Sheet", t);
            sheet.localPosition = new Vector3(0f, top + 0.003f, 0f);
            const float w = 0.3f, len = 0.42f;
            Transform Half(string n, float sx, Material m, string word)
            {
                var h = Prim(PrimitiveType.Quad, n, sheet, new Vector3(sx * w * 0.25f, 0f, 0f), new Vector3(w * 0.5f, len, 1f), m,
                    new Vector3(90f, 0f, 0f), false).transform;
                var tg = new GameObject("Word");
                tg.transform.SetParent(sheet, false);
                tg.transform.localPosition = new Vector3(sx * w * 0.25f, 0.0006f, len * 0.5f - 0.04f);
                tg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tg.transform.SetParent(h, true);
                var wt = tg.AddComponent<WorldText>();
                wt.text = word;
                wt.characterSize = 0.0042f;
                wt.color = new Color(0.93f, 0.88f, 0.76f);
                wt.material = mSignText;
                return h;
            }
            var halfL = Half("HalfL", -1f, mFlyerL, "알뜰");
            var halfR = Half("HalfR", 1f, mFlyerR, "특가");

            // dashed guide along the middle, shown only during the close-up
            var guide = Group("Guide", sheet);
            guide.localPosition = new Vector3(0f, 0.0012f, 0f);
            for (float z = -len * 0.5f + 0.008f; z < len * 0.5f - 0.006f; z += 0.022f)
                NoShadow(Prim(PrimitiveType.Quad, "Dash", guide, new Vector3(0f, 0f, z + 0.006f), new Vector3(0.0032f, 0.012f, 1f), mCutGuide,
                    new Vector3(90f, 0f, 0f), false));

            // the knife used in the close-up: its pivot is the tip of the blade
            var knife = Group("CutKnife", sheet);
            var km = Group("Model", knife);
            km.localPosition = new Vector3(-0.218f, -0.038f, 0f);
            KnifeModel(km);

            var cam = Group("CutCam", sheet);
            cam.localPosition = new Vector3(0f, 0.6f, -0.3f);
            cam.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, 0.03f) - cam.localPosition);
            var stand = Group("Stand", t);
            stand.localPosition = new Vector3(0f, 0.1f, -0.8f);

            var pc = root.AddComponent<PaperCut>();
            pc.sheet = sheet;
            pc.halfL = halfL;
            pc.halfR = halfR;
            pc.knife = knife;
            pc.guide = guide.gameObject;
            pc.camAnchor = cam;
            pc.stand = stand;
            pc.cutMaterial = mCutLine;
            pc.halfLength = len * 0.5f;
            AddStory(root, "paper", "잘라 보기", 2.2f, 0f, new Vector3(0f, 0.95f, 0f), null, null).label = "빛바랜 전단지";
            makeStatic = prev;
            return pc;
        }

        /// <summary>Sun-faded supermarket flyer: a red header band (the words are WorldText on top), a grid of
        /// product pictures with price bursts, small print, a fold crease and water stains.</summary>
        static Texture2D FlyerTexture(int w, int h, int seed)
        {
            var t = NewTex(w, h);
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            var red = new Color(0.62f, 0.2f, 0.16f);
            var yellow = new Color(0.86f, 0.7f, 0.3f);
            Color[] goods = { new(0.7f, 0.3f, 0.2f), new(0.45f, 0.58f, 0.3f), new(0.85f, 0.6f, 0.3f), new(0.55f, 0.35f, 0.25f), new(0.35f, 0.45f, 0.6f), new(0.8f, 0.75f, 0.55f) };
            float aspect = (float)h / w;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                Color c = new Color(0.84f, 0.8f, 0.7f) * (0.9f + 0.12f * Fbm(u, v, 8, 3, seed));
                if (v > 0.82f && v < 0.98f && u > 0.03f && u < 0.97f) c = Color.Lerp(c, red, 0.9f);           // header band
                if (v > 0.8f && v < 0.812f && u > 0.03f && u < 0.97f) c = Color.Lerp(c, yellow, 0.8f);
                // 2 x 3 product cells, each a picture blob, a price burst and two lines of print
                if (v > 0.1f && v < 0.78f)
                {
                    float cu = (u - 0.04f) / 0.46f, cv = (v - 0.1f) / 0.226f;
                    int ci = Mathf.FloorToInt(cu), cj = Mathf.FloorToInt(cv);
                    float fu = cu - ci, fv = cv - cj;
                    if (ci >= 0 && ci < 2 && cj >= 0 && cj < 3)
                    {
                        int k = (ci + cj * 2) % goods.Length;
                        float dx = fu - 0.4f, dy = (fv - 0.6f) * 0.226f * aspect / 0.46f;
                        float blob = dx * dx * (1f + 0.6f * (k % 2)) + dy * dy;
                        if (blob < 0.05f) c = Color.Lerp(c, goods[k] * (0.85f + 0.25f * (0.05f - blob) / 0.05f), 0.85f);
                        float bx = fu - 0.8f, by = (fv - 0.72f) * 0.226f * aspect / 0.46f;
                        float ang = Mathf.Atan2(by, bx);
                        float burst = 0.12f + 0.025f * Mathf.Sin(ang * 9f);
                        if (bx * bx + by * by < burst * burst) c = Color.Lerp(c, red, 0.85f);
                        if (fv > 0.12f && fv < 0.18f && fu > 0.12f && fu < 0.86f && Hash(Mathf.FloorToInt(u * 40f), cj, seed) > 0.2f) c *= 0.55f;
                        if (fv > 0.24f && fv < 0.29f && fu > 0.12f && fu < 0.6f) c *= 0.62f;
                        if (fu < 0.02f || fv < 0.02f) c *= 0.85f;                                              // cell rules
                    }
                }
                float line = v * 60f;
                if (v < 0.07f && v > 0.02f && u > 0.06f && u < 0.94f && line - Mathf.Floor(line) < 0.4f && Hash(Mathf.FloorToInt(u * 30f), Mathf.FloorToInt(line), seed) > 0.3f)
                    c *= 0.6f;
                c = Color.Lerp(c, new Color(0.8f, 0.76f, 0.66f), 0.32f);                                         // sun-faded
                if (Mathf.Abs(v - 0.5f) < 0.004f) c *= 0.85f;                                                    // fold
                float st = Fbm(u, v, 3, 4, seed + 1);
                if (st > 0.58f) c = Color.Lerp(c, new Color(0.5f, 0.42f, 0.3f), Mathf.SmoothStep(0.58f, 0.74f, st) * 0.6f);
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                if (edge < 0.012f) c *= 0.8f;
                c.a = 1f;
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
