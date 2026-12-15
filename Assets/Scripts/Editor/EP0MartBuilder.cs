using System.Collections.Generic;
using Civ;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>EP.0 supermarket ("대형마트"): right-hand lot past the overpass, x 10.5–34, z 99–122.</summary>
    public static partial class EP1SceneBuilder
    {
        const float MX0 = 10.5f, MX1 = 34f, MZ0 = 99f, MZ1 = 122f, MH = 5f;
        static readonly Vector2[] MartHoles = { new(16.5f, 103.5f), new(22.5f, 108.5f), new(27.5f, 116.5f) };
        const float MartHoleHalf = 1.4f;

        static Material mSignText;
        static Material mTile, mSignRed, mFoil, mShowDark, mSack, mPlasticA, mPlasticB;

        public class MartRefs
        {
            public GameObject entranceGlint;
            public List<Light> lights = new();
            public List<Renderer> beams = new();
        }

        static MartRefs BuildMart(Transform env)
        {
            var refs = new MartRefs();
            mSignText = new Material(Shader.Find("Civ/WorldText"));
            AssetDatabase.CreateAsset(mSignText, $"{Gen}/Materials/SignText.mat");
            mTile = Mat("MartTile", new Color(0.4f, 0.39f, 0.36f), 0.18f);
            mSignRed = Mat("MartSign", new Color(0.42f, 0.14f, 0.11f), 0.1f);
            mFoil = Mat("ChipFoil", new Color(0.75f, 0.25f, 0.16f), 0.7f, 0.6f);
            mShowDark = Mat("ShowcaseDark", new Color(0.07f, 0.07f, 0.075f), 0.4f);
            mSack = Mat("RotSack", new Color(0.3f, 0.28f, 0.25f), 0.02f);
            mPlasticA = Mat("PlasticBlue", new Color(0.2f, 0.32f, 0.45f), 0.3f);
            mPlasticB = Mat("PlasticYellow", new Color(0.62f, 0.5f, 0.18f), 0.3f);

            var g = Group("Supermarket", env);
            float cx = (MX0 + MX1) * 0.5f, cz = (MZ0 + MZ1) * 0.5f, w = MX1 - MX0, len = MZ1 - MZ0;
            const float t = 0.3f;
            float fx = MX0 + t * 0.5f;

            // ---------------------------------------------------------- shell
            Box("Floor", g, new Vector3(cx, 0.02f, cz), new Vector3(w, 0.04f, len), mTile);
            for (int i = 0; i < 26; i++)
                Box("FloorDirt", g, new Vector3(R(MX0 + 0.8f, MX1 - 0.8f), 0.045f + i * 0.0003f, R(MZ0 + 0.8f, MZ1 - 0.8f)),
                    new Vector3(R(0.6f, 2.6f), 0.01f, R(0.6f, 2.6f)), Chance(0.6f) ? mDirt : mMossDark, new Vector3(0f, R(0f, 360f), 0f), false);
            for (int i = 0; i < 40; i++)
                Box("Shard", g, new Vector3(R(MX0 + 0.3f, MX0 + 5f), 0.05f, R(MZ0 + 0.5f, MZ1 - 0.5f)),
                    new Vector3(R(0.06f, 0.22f), 0.012f, R(0.06f, 0.28f)), Chance(0.5f) ? mLens : mTile, new Vector3(0f, R(0f, 360f), 0f), false);

            void F(float z0, float z1, float y0, float y1) =>
                Box("Facade", g, new Vector3(fx, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, y1 - y0, z1 - z0), mConcrete[0]);
            F(MZ0, 100f, 0f, MH);
            F(100f, 104.5f, 0f, 0.9f); F(100f, 104.5f, 3.4f, MH);
            F(104.5f, 105.5f, 0f, MH);
            F(105.5f, 109.5f, 2.8f, MH);
            F(109.5f, 111f, 0f, MH);
            F(111f, 120.5f, 0f, 0.9f); F(111f, 120.5f, 3.4f, MH);
            F(120.5f, MZ1, 0f, MH);
            // what is left of the sliding glass doors
            Box("DoorRail", g, new Vector3(fx - 0.1f, 2.75f, 107.5f), new Vector3(0.12f, 0.12f, 4f), mMetal, null, false);
            Box("GlassDoorL", g, new Vector3(fx - 0.15f, 1.35f, 106.1f), new Vector3(0.04f, 2.6f, 1.0f), mLens, new Vector3(0f, 0f, -3f), false);
            Box("GlassStub", g, new Vector3(fx - 0.15f, 0.35f, 108.8f), new Vector3(0.04f, 0.6f, 1.2f), mLens, new Vector3(0f, 0f, 6f), false);

            Box("BackWall", g, new Vector3(MX1 - t * 0.5f, MH * 0.5f, cz), new Vector3(t, MH, len), mShopWall);
            Box("SideWallS", g, new Vector3(cx, MH * 0.5f, MZ0 + t * 0.5f), new Vector3(w, MH, t), mShopWall);
            Box("SideWallN", g, new Vector3(cx, MH * 0.5f, MZ1 - t * 0.5f), new Vector3(w, MH, t), mShopWall);

            HoledSlab(g, "Ceiling", MH, MH + 0.3f, mShopWall);
            HoledSlab(g, "UpperFloors", MH + 0.3f, MH + 7f, mConcrete[1]);
            Windows(g, 1f, MX0, cz, len, MH + 7f);
            foreach (var h in MartHoles)
            {
                for (int i = 0; i < 4; i++)
                    Box("Rebar", g, new Vector3(h.x + R(-MartHoleHalf, MartHoleHalf), MH - R(0.1f, 0.5f), h.y + (Chance(0.5f) ? -MartHoleHalf : MartHoleHalf)),
                        new Vector3(0.05f, R(0.5f, 1.1f), 0.05f), mRust, new Vector3(R(-30f, 30f), 0f, R(-30f, 30f)), false);
                for (int i = 0; i < 4; i++)
                {
                    float vh = R(1f, 3f);
                    Box("HoleVine", g, new Vector3(h.x + R(-MartHoleHalf, MartHoleHalf), MH - vh * 0.5f, h.y + (Chance(0.5f) ? -MartHoleHalf + 0.05f : MartHoleHalf - 0.05f)),
                        new Vector3(R(0.15f, 0.5f), vh, 0.05f), mVine, null, false);
                }
                Rubble(g, new Vector3(h.x + R(-0.6f, 0.6f), 0.04f, h.y + R(-0.6f, 0.6f)), 0.9f, 6, 0.15f, 0.55f);
            }

            // sign, half swallowed by ivy
            Box("SignBoard", g, new Vector3(MX0 - 0.12f, MH + 1.6f, 110.5f), new Vector3(0.18f, 1.7f, 9.5f), mSignRed, new Vector3(2f, 0f, 0f), false);
            var txt = new GameObject("SignText");
            txt.transform.SetParent(g, false);
            txt.transform.position = new Vector3(MX0 - 0.23f, MH + 1.6f, 110.5f);
            txt.transform.rotation = Quaternion.Euler(0f, 90f, 2f);
            var wt = txt.AddComponent<WorldText>();
            wt.text = "대형마트";
            wt.characterSize = 0.085f;
            wt.color = new Color(0.72f, 0.66f, 0.56f);
            wt.material = mSignText;
            for (int i = 0; i < 7; i++)
            {
                float vh = R(1.2f, 3.4f);
                Box("SignIvy", g, new Vector3(MX0 - 0.26f - i * 0.003f, MH + 2.5f - vh * 0.5f, R(105.8f, 115.2f)), new Vector3(0.06f, vh, R(0.5f, 1.6f)),
                    Chance(0.5f) ? mVine : mLeaf, null, false);
            }
            for (int i = 0; i < 6; i++)
            {
                float vh = R(2f, 5f);
                Box("FacadeIvy", g, new Vector3(MX0 - 0.05f, vh * 0.5f + R(0f, 2f), Chance(0.5f) ? R(99.2f, 100f) : R(120.5f, 121.8f)), new Vector3(0.08f, vh, R(0.5f, 1.2f)), mVine, null, false);
            }

            // ---------------------------------------------------------- checkouts (the drawer is on the middle one)
            foreach (float z in new[] { 102f, 112.5f, 117f })
            {
                Box("Checkout", g, new Vector3(15.3f, 0.5f, z), new Vector3(3f, 1f, 0.8f), mMetalDark);
                Box("CheckoutTop", g, new Vector3(15.3f, 1.02f, z), new Vector3(3.05f, 0.04f, 0.85f), mMetal, null, false);
                Box("Register", g, new Vector3(14.3f, 1.2f, z), new Vector3(0.45f, 0.32f, 0.4f), mMetalDark, new Vector3(0f, R(-15f, 15f), 0f), false);
            }
            var drawerRoot = new GameObject("Drawer");
            drawerRoot.transform.SetParent(g, false);
            drawerRoot.transform.position = new Vector3(14.3f, 0f, 113.2f);
            var drawerOpen = Box("DrawerOpen", drawerRoot.transform, new Vector3(0f, 0.85f, 0.3f), new Vector3(0.42f, 0.12f, 0.45f), mMetal, null, false);
            AddStory(drawerRoot, "drawer", "계산대 서랍 열기", 2.2f, 0f, new Vector3(0f, 1.6f, 0f), null, new[] { drawerOpen });

            // ---------------------------------------------------------- aisles
            foreach (float z in new[] { 103f, 106.5f, 113.5f, 117f })
                Gondola(g, new Vector3(24f, 0f, z), 10f);
            Gondola(g, new Vector3(20.75f, 0f, 110f), 3.5f);     // the broken run …
            var fallen = Group("FallenGondola", g);              // … and its other half, toppled across the aisle
            fallen.localPosition = new Vector3(26.3f, 0.62f, 109.4f);
            fallen.localRotation = Quaternion.Euler(76f, 22f, 0f);
            Box("Body", fallen, Vector3.zero, new Vector3(4.6f, 1.9f, 0.9f), mMetalDark);
            Box("Board", fallen, new Vector3(0f, 0.3f, 0.47f), new Vector3(4.5f, 0.04f, 0.3f), mRust, null, false);
            for (int i = 0; i < 10; i++)
                Box("Spilled", g, new Vector3(R(23.5f, 29f), 0.08f, R(107.4f, 111.6f)), new Vector3(R(0.12f, 0.3f), R(0.06f, 0.16f), R(0.12f, 0.3f)),
                    Chance(0.5f) ? mCardboard : mPlasticA, new Vector3(R(-20f, 20f), R(0f, 360f), R(-20f, 20f)), false);

            // trolleys
            Trolley(g, new Vector3(13f, 0f, 108.5f), 70f, false);
            Trolley(g, new Vector3(18.2f, 0f, 119.6f), 200f, true);
            Trolley(g, new Vector3(7.5f, 0.15f, 103.5f), -30f, false);

            // ---------------------------------------------------------- refrigerated showcase along the back
            Box("Showcase", g, new Vector3(33.15f, 1.15f, 109f), new Vector3(1.1f, 2.3f, 16f), mMetal);
            Box("ShowcaseInside", g, new Vector3(32.58f, 1.1f, 109f), new Vector3(0.02f, 1.8f, 15.6f), mShowDark, null, false);
            for (int i = 0; i < 6; i++)
            {
                float z = 102f + i * 2.6f;
                Box("ShowcaseShelf", g, new Vector3(32.6f, 0.6f + (i % 3) * 0.55f, z + 1.3f), new Vector3(0.05f, 0.03f, 2.4f), mMetal, null, false);
                if (Chance(0.7f))
                    Box("GlassDoor", g, new Vector3(32.2f, 1.1f, z + 0.6f), new Vector3(0.04f, 1.8f, 1.2f), mLens, new Vector3(0f, R(30f, 80f), 0f), false);
                Box("Stain", g, new Vector3(32.56f, R(0.4f, 1.6f), z + R(0.4f, 2f)), new Vector3(0.01f, R(0.2f, 0.5f), R(0.3f, 0.8f)), mBark, null, false);
                Box("Tray", g, new Vector3(32.45f, 0.64f, z + R(0.5f, 2f)), new Vector3(0.25f, 0.03f, 0.35f), mPlasticB, new Vector3(R(-10f, 10f), R(0f, 40f), R(-10f, 10f)), false);
            }
            var showRoot = new GameObject("Showcase_POI");
            showRoot.transform.SetParent(g, false);
            showRoot.transform.position = new Vector3(31.6f, 0f, 107f);
            AddStory(showRoot, "showcase", "살펴보기", 2.6f, 0f, new Vector3(0.3f, 1.9f, 0f), null, null);

            // ---------------------------------------------------------- snack aisle: one bag left hanging
            var snackRoot = new GameObject("ChipBag_POI");
            snackRoot.transform.SetParent(g, false);
            snackRoot.transform.position = new Vector3(18.7f, 0f, 113.9f);
            Box("ChipBag", snackRoot.transform, new Vector3(0.1f, 1.32f, 0f), new Vector3(0.05f, 0.34f, 0.25f), mFoil, new Vector3(0f, 0f, 12f), false);
            Box("ChipPrint", snackRoot.transform, new Vector3(0.07f, 1.32f, 0f), new Vector3(0.01f, 0.14f, 0.16f), mPlasticB, new Vector3(0f, 0f, 12f), false);
            AddStory(snackRoot, "snack", "과자 봉지 집기", 2.2f, 0f, new Vector3(-0.1f, 1.95f, 0f), null, null);

            // ---------------------------------------------------------- grain corner: rotten pallets
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(30.6f + (i % 2) * 1.2f, 0.07f, 100.3f + i * 0.9f);
                Box("Pallet", g, p, new Vector3(1.1f, 0.12f, 0.8f), mBark, new Vector3(R(-6f, 6f), R(-10f, 10f), R(-4f, 4f)));
                for (int k = 0; k < 3; k++)
                    Sphere("RotSack", g, p + new Vector3(R(-0.3f, 0.3f), 0.15f, R(-0.2f, 0.2f)), new Vector3(R(0.5f, 0.8f), R(0.16f, 0.3f), R(0.4f, 0.6f)),
                        Chance(0.3f) ? mMossDark : mSack, new Vector3(0f, R(0f, 360f), 0f), false);
            }
            Box("Mold", g, new Vector3(31f, 0.05f, 101.2f), new Vector3(2.4f, 0.012f, 2.6f), mMossDark, null, false);
            var grainRoot = new GameObject("Grain_POI");
            grainRoot.transform.SetParent(g, false);
            grainRoot.transform.position = new Vector3(30.6f, 0f, 101.4f);
            AddStory(grainRoot, "grain", "살펴보기", 2.6f, 0f, new Vector3(0f, 1.2f, 0f), null, null);

            // ---------------------------------------------------------- cans in the gap under the fallen shelf
            var cansRoot = new GameObject("Cans_POI");
            cansRoot.transform.SetParent(g, false);
            cansRoot.transform.position = new Vector3(24.4f, 0f, 108.4f);
            var canA = Cyl("CanA", cansRoot.transform, new Vector3(0.9f, 0.1f, 0.35f), new Vector3(0.1f, 0.06f, 0.1f), mRust, new Vector3(90f, 30f, 0f), false);
            var canB = Cyl("CanB", cansRoot.transform, new Vector3(1.1f, 0.07f, 0.55f), new Vector3(0.1f, 0.06f, 0.1f), mMetal, null, false);
            AddStory(cansRoot, "cans", "틈으로 손 뻗기", 2.4f, 1.2f, new Vector3(0.9f, 0.55f, 0.4f), new[] { canA, canB }, null);

            // ---------------------------------------------------------- seasoning cabinet with the salt jar
            var saltRoot = new GameObject("Salt_POI");
            saltRoot.transform.SetParent(g, false);
            saltRoot.transform.position = new Vector3(29.9f, 0f, 104.2f);
            var st = saltRoot.transform;
            Box("Cabinet", st, new Vector3(0f, 0.45f, -0.25f), new Vector3(0.8f, 0.9f, 0.5f), mBark);
            var doorClosed = Box("CabinetDoor", st, new Vector3(0f, 0.45f, 0.015f), new Vector3(0.72f, 0.78f, 0.03f), mCardboard, new Vector3(0f, 0f, 2f), false);
            var doorOpen = Box("CabinetDoorOpen", st, new Vector3(-0.62f, 0.45f, 0.2f), new Vector3(0.72f, 0.78f, 0.03f), mCardboard, new Vector3(0f, 75f, 6f), false);
            var jar = Cyl("SaltJar", st, new Vector3(0.05f, 0.2f, -0.2f), new Vector3(0.16f, 0.12f, 0.16f), mLens, null, false);
            Cyl("SaltWhite", jar.transform, new Vector3(0f, -0.15f, 0f), new Vector3(0.85f, 0.7f, 0.85f), mClockFace, null, false);
            AddStory(saltRoot, "salt", "수납장 문 당기기", 2.2f, 1.2f, new Vector3(0f, 1.3f, 0.3f), new[] { doorClosed, jar }, new[] { doorOpen });

            // ---------------------------------------------------------- household goods: collapsed shelf, the knife
            for (int i = 0; i < 3; i++)
                Box("CollapsedShelf", g, new Vector3(20.5f + i * 0.4f, 0.3f + i * 0.15f, 120.2f), new Vector3(2.4f, 0.04f, 0.5f), mMetal,
                    new Vector3(R(-10f, 10f), R(-20f, 20f), R(-25f, 25f)));
            for (int i = 0; i < 14; i++)
                Box("Junk", g, new Vector3(R(19f, 23f), 0.06f, R(118.6f, 121.3f)), new Vector3(R(0.05f, 0.3f), R(0.02f, 0.08f), R(0.05f, 0.3f)),
                    Chance(0.5f) ? mPlasticA : (Chance(0.5f) ? mPlasticB : mRust), new Vector3(0f, R(0f, 360f), 0f), false);
            var knifeRoot = new GameObject("Knife_POI");
            knifeRoot.transform.SetParent(g, false);
            knifeRoot.transform.position = new Vector3(21.4f, 0f, 119.4f);
            var pack = Box("KnifePack", knifeRoot.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.12f, 0.04f, 0.36f), mLens, new Vector3(0f, 30f, 0f), false);
            Box("Blade", pack.transform, new Vector3(0f, 0.6f, 0.15f), new Vector3(0.35f, 0.3f, 0.55f), mMetal, null, false);
            Box("Handle", pack.transform, new Vector3(0f, 0.6f, -0.3f), new Vector3(0.45f, 0.5f, 0.35f), mMetalDark, null, false);
            AddStory(knifeRoot, "knife", "주방칼 꺼내기", 2.2f, 0.8f, new Vector3(0f, 0.9f, 0f), new[] { pack }, null);

            // ---------------------------------------------------------- storage door (back right)
            Box("StorageDoor", g, new Vector3(MX1 - 0.32f, 1.15f, 119.6f), new Vector3(0.06f, 2.3f, 1.3f), mRust, null, false);
            var stoText = new GameObject("StorageText");
            stoText.transform.SetParent(g, false);
            stoText.transform.position = new Vector3(MX1 - 0.36f, 2.55f, 119.6f);
            stoText.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var swt = stoText.AddComponent<WorldText>();
            swt.text = "창고";
            swt.characterSize = 0.035f;
            swt.color = new Color(0.7f, 0.68f, 0.6f);
            swt.material = mSignText;
            var stoRoot = new GameObject("Storage_POI");
            stoRoot.transform.SetParent(g, false);
            stoRoot.transform.position = new Vector3(32.9f, 0f, 119.6f);
            AddStory(stoRoot, "storage", "창고 뒤지기", 2.4f, 1.5f, new Vector3(0.4f, 1.9f, 0f), null, null);

            // ---------------------------------------------------------- light through the broken ceiling
            makeStatic = false;
            foreach (var h in MartHoles)
            {
                var lg = new GameObject("HoleLight");
                lg.transform.SetParent(g, false);
                lg.transform.position = new Vector3(h.x + 0.4f, MH + 3.5f, h.y);
                lg.transform.rotation = Quaternion.Euler(84f, 270f, 0f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 14f;
                l.spotAngle = 46f;
                l.innerSpotAngle = 18f;
                l.intensity = 9f;
                l.color = new Color(1f, 0.93f, 0.8f);
                l.shadows = LightShadows.Soft;
                refs.lights.Add(l);

                var beam = Cyl("LightBeam", g, new Vector3(h.x + 0.15f, MH * 0.5f + 0.4f, h.y), new Vector3(2.3f, MH * 0.5f + 0.4f, 2.3f), mShaft,
                    new Vector3(0f, 0f, -4f), false);
                NoShadow(beam);
                refs.beams.Add(beam.GetComponent<Renderer>());
                var dust = Particles("Dust", g, new Vector3(h.x, 0.3f, h.y), pDust, new Vector2(7f, 11f), new Vector2(0.05f, 0.18f),
                    new Vector2(0.015f, 0.04f), 4f, 1.1f, 60, -0.002f, Grad(Color.white, 0f, 0.8f, 0f), 1f);
                var em = dust.emission;
                em.rateOverTime = 6f;
            }
            var fillGo = new GameObject("EntranceFill");
            fillGo.transform.SetParent(g, false);
            fillGo.transform.position = new Vector3(13.5f, 2.6f, 107.5f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 10f;
            fill.intensity = 1.2f;
            fill.color = new Color(0.7f, 0.78f, 0.9f);
            refs.entranceGlint = Glint(null, new Vector3(MX0 - 0.4f, 2.6f, 107.5f), 0.22f);
            refs.entranceGlint.name = "MartGlint";
            makeStatic = true;
            return refs;
        }

        /// <summary>Ceiling slab between y0 and y1 with square holes cut out (z bands × x runs).</summary>
        static void HoledSlab(Transform g, string name, float y0, float y1, Material m)
        {
            var zs = new List<float> { MZ0, MZ1 };
            foreach (var h in MartHoles) { zs.Add(h.y - MartHoleHalf); zs.Add(h.y + MartHoleHalf); }
            zs.Sort();
            for (int b = 0; b < zs.Count - 1; b++)
            {
                float z0 = zs[b], z1 = zs[b + 1];
                if (z1 - z0 < 0.01f) continue;
                float zm = (z0 + z1) * 0.5f;
                var cuts = new List<Vector2>();
                foreach (var h in MartHoles)
                    if (Mathf.Abs(zm - h.y) < MartHoleHalf) cuts.Add(new Vector2(h.x - MartHoleHalf, h.x + MartHoleHalf));
                cuts.Sort((a, c) => a.x.CompareTo(c.x));
                float x = MX0;
                foreach (var c in cuts)
                {
                    if (c.x - x > 0.01f) Box(name, g, new Vector3((x + c.x) * 0.5f, (y0 + y1) * 0.5f, zm), new Vector3(c.x - x, y1 - y0, z1 - z0), m);
                    x = c.y;
                }
                if (MX1 - x > 0.01f) Box(name, g, new Vector3((x + MX1) * 0.5f, (y0 + y1) * 0.5f, zm), new Vector3(MX1 - x, y1 - y0, z1 - z0), m);
            }
        }

        static void Gondola(Transform parent, Vector3 pos, float length)
        {
            var s = Group("Gondola", parent);
            s.localPosition = pos;
            Box("Spine", s, new Vector3(0f, 0.95f, 0f), new Vector3(length, 1.9f, 0.08f), mMetalDark);
            Box("Base", s, new Vector3(0f, 0.08f, 0f), new Vector3(length, 0.16f, 0.95f), mMetalDark);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.55f + i * 0.5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Box("Shelf", s, new Vector3(0f, y, side * 0.25f), new Vector3(length - 0.1f, 0.03f, 0.42f), Chance(0.3f) ? mRust : mMetal,
                        new Vector3(Chance(0.15f) ? side * R(4f, 12f) : 0f, 0f, 0f), false);
                    int n = rng.Next(0, 4);
                    for (int k = 0; k < n; k++)
                        Box("Leftover", s, new Vector3(R(-length * 0.45f, length * 0.45f), y + 0.08f, side * R(0.12f, 0.35f)), new Vector3(R(0.1f, 0.25f), R(0.08f, 0.2f), R(0.08f, 0.18f)),
                            Chance(0.5f) ? mCardboard : (Chance(0.5f) ? mPlasticA : mPlasticB), new Vector3(R(-15f, 15f), R(0f, 360f), R(-15f, 15f)), false);
                }
            }
        }

        static void Trolley(Transform parent, Vector3 pos, float yaw, bool tipped)
        {
            var c = Group("Trolley", parent);
            c.localPosition = pos;
            c.localRotation = Quaternion.Euler(0f, yaw, tipped ? 80f : 0f) * Quaternion.Euler(0f, 0f, 0f);
            if (tipped) c.localPosition += new Vector3(0f, 0.35f, 0f);
            Box("Basket", c, new Vector3(0f, 0.75f, 0f), new Vector3(0.55f, 0.45f, 0.9f), mRust, null, !tipped);
            Box("Handle", c, new Vector3(0f, 1.05f, -0.5f), new Vector3(0.55f, 0.04f, 0.04f), mMetalDark, null, false);
            Box("Frame", c, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.04f, 0.85f), mMetalDark, null, false);
            foreach (var wp in new[] { new Vector3(-0.2f, 0.07f, 0.35f), new Vector3(0.2f, 0.07f, 0.35f), new Vector3(-0.2f, 0.07f, -0.35f), new Vector3(0.2f, 0.07f, -0.35f) })
                Cyl("Wheel", c, wp, new Vector3(0.12f, 0.02f, 0.12f), mMetalDark, new Vector3(0f, 0f, 90f), false);
        }

        static Examine AddStory(GameObject go, string id, string prompt, float range, float hold, Vector3 glintPos, GameObject[] hide, GameObject[] show)
        {
            var ex = go.AddComponent<Examine>();
            ex.id = id;
            ex.prompt = prompt;
            ex.range = range;
            ex.hold = hold;
            ex.hideOnUse = hide;
            ex.showOnUse = show;
            ex.glint = Glint(go.transform, glintPos, 0.13f);
            go.isStatic = false;
            return ex;
        }
    }
}
