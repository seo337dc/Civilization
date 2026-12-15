using System.IO;
using Civ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CivEditor
{
    /// <summary>
    /// EP.0 "깨어남": the same dead city on a misty morning. The survivor wakes on the road,
    /// finds traces of fifty empty years, and an abandoned shop with a backpack on the counter.
    /// Built as part of <see cref="EP1SceneBuilder.Build"/> (generated assets are shared).
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        public const string EP0Path = "Assets/Scenes/EP0_Awakening.unity";

        // shop lot on the left side of the street (gap left by BuildBuildings)
        const float ShopX0 = -10.5f, ShopX1 = -24f, ShopZ0 = 60.2f, ShopZ1 = 79.8f, ShopH = 4.2f;
        static readonly Vector2 HoleC = new(-20.5f, 75.5f);  // collapsed ceiling, light pours in above the counter
        const float HoleHalf = 1.5f;

        static Material mShopFloor, mShopWall, mCardboard, mPoster, mPosterOld, mClockFace, mShaft, pDust;

        [MenuItem("Civilization/Build EP0 Scene")]
        public static void BuildAndOpenEP0()
        {
            Build();
            EditorSceneManager.OpenScene(EP0Path);
        }

        static void BuildEP0Scene()
        {
            rng = new System.Random(50);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            makeStatic = true;

            mShopFloor = Mat("ShopFloor", new Color(0.26f, 0.25f, 0.23f), 0.08f);
            mShopWall = Mat("ShopWall", new Color(0.36f, 0.35f, 0.33f), 0.04f);
            mCardboard = Mat("Cardboard", new Color(0.4f, 0.31f, 0.2f), 0.04f);
            mPoster = Mat("Poster", new Color(0.74f, 0.71f, 0.6f), 0.05f);
            mPosterOld = Mat("PosterOld", new Color(0.6f, 0.58f, 0.5f), 0.05f);
            mClockFace = Mat("ClockFace", new Color(0.66f, 0.64f, 0.56f), 0.2f);
            mShaft = ParticleMat("LightShaft", null, new Color(1f, 0.9f, 0.72f, 0.05f), true);
            pDust = ParticleMat("DustParticle", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Gen}/SoftParticle.asset"), new Color(1f, 0.93f, 0.8f, 0.7f), true);

            var sun = BuildMorningLighting();

            var env = new GameObject("Environment").transform;
            ep0Layout = true;
            BuildGround(env);
            BuildBuildings(env);
            BuildSkyline(env);
            BuildBridge(env);
            BuildStreetProps(env);
            BuildVegetation(env);
            BuildBounds(env);
            BuildShop(env);
            var mart = BuildMart(env);
            ep0Layout = false;

            var pois = new GameObject("PointsOfInterest").transform;
            TreeCar(pois, new Vector3(2.6f, 0f, 30f));
            BusShelter(pois, new Vector3(8.6f, 0.15f, 44f));
            StreetClock(pois, new Vector3(-7.6f, 0.15f, 36f));

            makeStatic = false;
            var doorGlint = Glint(null, new Vector3(-10.1f, 2.5f, 69.6f), 0.2f);
            doorGlint.name = "DoorGlint";

            var player = BuildPlayer(new Vector3(0f, 0.1f, 6f));
            BuildBackpackProp(player);
            var cam = BuildCamera(player.transform);

            var sys = new GameObject("GameSystems");
            var audioGo = new GameObject("ProceduralAudio", typeof(AudioSource));
            audioGo.transform.SetParent(sys.transform, false);
            audioGo.AddComponent<ProceduralAudio>();
            var hud = sys.AddComponent<HUD>();
            hud.interactor = player.GetComponent<Interactor>();
            hud.warmth = null;
            var dir = sys.AddComponent<EP0Director>();
            dir.player = player;
            dir.interactor = player.GetComponent<Interactor>();
            dir.cam = cam;
            dir.hud = hud;
            dir.doorGlint = doorGlint;
            dir.sun = sun;
            dir.martGlint = mart.entranceGlint;
            dir.martLights = mart.lights.ToArray();
            dir.martBeams = mart.beams.ToArray();
            dir.shopMin = new Vector2(ShopX1 + 0.2f, ShopZ0);
            dir.shopMax = new Vector2(ShopX0 - 0.4f, ShopZ1);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, EP0Path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Civ] EP0 scene built: " + EP0Path);
        }

        // ============================================================ lighting: cold misty morning

        static Light BuildMorningLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.74f);
            sun.intensity = 2.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sunGo.transform.rotation = Quaternion.Euler(24f, 205f, 0f); // low morning sun, lights the shop facade

            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 1.05f);
            sky.SetColor("_SkyTint", new Color(0.52f, 0.56f, 0.6f));
            sky.SetColor("_GroundColor", new Color(0.36f, 0.35f, 0.33f));
            sky.SetFloat("_Exposure", 1.15f);
            AssetDatabase.CreateAsset(sky, $"{Gen}/Materials/MorningSky.mat");

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.74f, 0.79f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.58f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.25f, 0.23f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 270f;
            RenderSettings.fogColor = new Color(0.72f, 0.75f, 0.78f);

            var ls = new LightingSettings { bakedGI = false };
            AssetDatabase.CreateAsset(ls, $"{Gen}/Lighting_EP0.lighting");
            Lightmapping.lightingSettings = ls;

            var vol = new GameObject("PostProcess").AddComponent<Volume>();
            vol.isGlobal = true;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, $"{Gen}/PostProcess_EP0.asset");
            prof.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(1f);
            bloom.scatter.Override(0.75f);
            var ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.7f);
            ca.contrast.Override(12f);
            ca.saturation.Override(-20f);
            ca.colorFilter.Override(new Color(0.95f, 0.98f, 1f));
            var st = prof.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.45f, 0.52f, 0.58f));
            st.highlights.Override(new Color(1f, 0.9f, 0.78f));
            var vg = prof.Add<Vignette>(true);
            vg.intensity.Override(0.3f);
            vg.smoothness.Override(0.45f);
            var fg = prof.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Thin1);
            fg.intensity.Override(0.2f);
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof);
            vol.sharedProfile = prof;
            return sun;
        }

        // ============================================================ the abandoned shop

        static void BuildShop(Transform env)
        {
            var g = Group("AbandonedShop", env);
            float cx = (ShopX0 + ShopX1) * 0.5f, cz = (ShopZ0 + ShopZ1) * 0.5f;
            float w = ShopX0 - ShopX1, len = ShopZ1 - ShopZ0;
            const float t = 0.3f;
            float fx = ShopX0 - t * 0.5f;   // facade centre plane

            // floor + dirt drifted in
            Box("Floor", g, new Vector3(cx, 0.02f, cz), new Vector3(w, 0.04f, len), mShopFloor);
            for (int i = 0; i < 14; i++)
                Box("FloorDirt", g, new Vector3(R(ShopX1 + 1f, ShopX0 - 0.5f), 0.045f + i * 0.0003f, R(ShopZ0 + 1f, ShopZ1 - 1f)),
                    new Vector3(R(0.6f, 2.2f), 0.01f, R(0.6f, 2.2f)), Chance(0.6f) ? mDirt : mMossDark, new Vector3(0f, R(0f, 360f), 0f), false);

            // street facade: door 68–71.2, two broken shop windows
            void F(float z0, float z1, float y0, float y1) =>
                Box("Facade", g, new Vector3(fx, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(t, y1 - y0, z1 - z0), mShopWall);
            F(ShopZ0, 62f, 0f, ShopH);
            F(62f, 66.5f, 0f, 0.9f); F(62f, 66.5f, 2.6f, ShopH);
            F(66.5f, 68f, 0f, ShopH);
            F(68f, 71.2f, 2.7f, ShopH);
            F(71.2f, 73f, 0f, ShopH);
            F(73f, 78f, 0f, 0.9f); F(73f, 78f, 2.6f, ShopH);
            F(78f, ShopZ1, 0f, ShopH);
            Box("DoorFrameTop", g, new Vector3(fx + 0.17f, 2.72f, 69.6f), new Vector3(0.06f, 0.1f, 3.3f), mMetalDark, null, false);
            Box("SignBoard", g, new Vector3(ShopX0 + 0.08f, 3.35f, cz), new Vector3(0.12f, 0.9f, 10f), mRust, new Vector3(0f, 0f, -4f), false);
            // the old door, fallen half open
            Box("Door", g, new Vector3(ShopX0 - 0.9f, 1.25f, 71.0f), new Vector3(0.06f, 2.5f, 1.4f), mMetalDark, new Vector3(0f, 62f, 0f));
            // glass shards under the windows
            for (int i = 0; i < 10; i++)
                Box("Shard", g, new Vector3(ShopX0 + R(-1.2f, 0.8f), 0.06f, Chance(0.5f) ? R(62.2f, 66.3f) : R(73.2f, 77.8f)),
                    new Vector3(R(0.08f, 0.25f), 0.012f, R(0.08f, 0.3f)), mLens, new Vector3(0f, R(0f, 360f), 0f), false);

            // back + side walls
            Box("BackWall", g, new Vector3(ShopX1 + t * 0.5f, ShopH * 0.5f, cz), new Vector3(t, ShopH, len), mShopWall);
            Box("SideWallS", g, new Vector3(cx, ShopH * 0.5f, ShopZ0 + t * 0.5f), new Vector3(w, ShopH, t), mShopWall);
            Box("SideWallN", g, new Vector3(cx, ShopH * 0.5f, ShopZ1 - t * 0.5f), new Vector3(w, ShopH, t), mShopWall);

            // ceiling + upper floors, both with a collapsed hole above the counter
            float hx0 = HoleC.x - HoleHalf, hx1 = HoleC.x + HoleHalf, hz0 = HoleC.y - HoleHalf, hz1 = HoleC.y + HoleHalf;
            void Slab(string n, float y0, float y1, Material m)
            {
                void S(float x0, float x1, float z0, float z1) =>
                    Box(n, g, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
                S(hx1, ShopX0, ShopZ0, ShopZ1);
                S(ShopX1, hx0, ShopZ0, ShopZ1);
                S(hx0, hx1, ShopZ0, hz0);
                S(hx0, hx1, hz1, ShopZ1);
            }
            Slab("Ceiling", ShopH, ShopH + 0.3f, mShopWall);
            float upper = 11f;
            Slab("UpperFloors", ShopH + 0.3f, ShopH + upper, mConcrete[2]);
            Windows(g, -1f, -ShopX0, cz, len, ShopH + upper);
            // broken edge + rebar around the hole, hanging debris
            for (int i = 0; i < 6; i++)
                Box("Rebar", g, new Vector3(R(hx0, hx1), ShopH - R(0.1f, 0.5f), Chance(0.5f) ? hz0 : hz1), new Vector3(0.05f, R(0.5f, 1.1f), 0.05f), mRust,
                    new Vector3(R(-30f, 30f), 0f, R(-30f, 30f)), false);
            Box("HangingSlab", g, new Vector3(hx0 + 0.2f, ShopH - 0.6f, HoleC.y), new Vector3(0.25f, 1.3f, 2.2f), mShopWall, new Vector3(0f, 0f, -28f), false);
            for (int i = 0; i < 6; i++)
            {
                float vh = R(0.8f, 2.6f);
                Box("HoleVine", g, new Vector3(R(hx0, hx1), ShopH - vh * 0.5f, Chance(0.5f) ? hz0 + 0.05f : hz1 - 0.05f), new Vector3(R(0.15f, 0.5f), vh, 0.05f), mVine, null, false);
            }

            // shelves along the back and south walls
            foreach (float z in new[] { 62.4f, 65.4f })
                Shelf(g, new Vector3(ShopX1 + 0.6f, 0f, z), 90f, Chance(0.5f));
            Shelf(g, new Vector3(-14f, 0f, ShopZ0 + 0.6f), 0f, true);
            Shelf(g, new Vector3(-17f, 0f, ShopZ0 + 0.6f), 0f, false);
            // a fallen shelf in the middle of the floor
            var fallen = Group("FallenShelf", g);
            fallen.localPosition = new Vector3(-17.2f, 0.28f, 66.2f);
            fallen.localRotation = Quaternion.Euler(0f, 24f, 84f);
            Box("Frame", fallen, new Vector3(0f, 0f, 0f), new Vector3(2f, 0.45f, 0.5f), mMetalDark);
            for (int i = 0; i < 6; i++)
                Cyl("Can", g, new Vector3(R(-18.8f, -15.8f), 0.07f, R(64.8f, 67.6f)), new Vector3(0.1f, 0.06f, 0.1f), Chance(0.5f) ? mRust : mMetal,
                    new Vector3(90f, R(0f, 360f), 0f), false);

            // counter under the light, register on it
            var counter = Group("Counter", g);
            counter.localPosition = new Vector3(HoleC.x, 0f, HoleC.y);
            Box("CounterBody", counter, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 3.6f), mBark);
            Box("CounterTop", counter, new Vector3(0f, 1.025f, 0f), new Vector3(1.05f, 0.05f, 3.8f), mMetalDark);
            Box("Register", counter, new Vector3(0f, 1.2f, -1.2f), new Vector3(0.45f, 0.3f, 0.4f), mMetalDark, new Vector3(0f, 15f, 0f), false);
            Box("CounterMoss", counter, new Vector3(0.46f, 0.4f, 0.6f), new Vector3(0.02f, 0.7f, 1.4f), mMoss, null, false);

            // boxes, rubble, plants that crept in
            for (int i = 0; i < 9; i++)
            {
                float s = R(0.35f, 0.7f);
                var p = new Vector3(R(ShopX1 + 0.8f, -12f), s * 0.5f, R(ShopZ0 + 0.8f, ShopZ1 - 0.8f));
                if (Mathf.Abs(p.z - 69.6f) < 2.2f && p.x > -16f) continue;                       // keep the doorway clear
                if (Mathf.Abs(p.x - HoleC.x) < 1.4f && Mathf.Abs(p.z - HoleC.y) < 2.4f) continue;   // and the counter
                Box("Cardboard", g, p, new Vector3(s, s * R(0.7f, 1f), s * R(0.8f, 1.2f)), mCardboard, new Vector3(0f, R(0f, 360f), R(-6f, 6f)), s > 0.5f);
            }
            Rubble(g, new Vector3(-22.5f, 0.04f, 78.3f), 0.8f, 6, 0.2f, 0.6f);
            Rubble(g, new Vector3(-12.2f, 0.04f, 61.4f), 0.7f, 5, 0.2f, 0.5f);
            for (int i = 0; i < 12; i++)
            {
                var p = new Vector3(R(-16f, -11f), 0.04f, R(ShopZ0 + 0.6f, ShopZ1 - 0.6f));
                GrassTuft(g, p, Chance(0.5f) ? mGrassDry : mGrass, rng.Next(3, 7));
            }
            for (int i = 0; i < 5; i++)
            {
                float vh = R(1.2f, 3.4f);
                Box("WallVine", g, new Vector3(ShopX1 + 0.33f, ShopH - vh * 0.5f, R(ShopZ0 + 1f, ShopZ1 - 1f)), new Vector3(0.05f, vh, R(0.4f, 1.3f)), mVine, null, false);
            }

            // light: sun through the hole + a dim cold fill from the door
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

            // keep the invisible lot walls out of the shop's way: the shop walls have colliders already
        }

        static void Shelf(Transform parent, Vector3 pos, float yaw, bool stocked)
        {
            var s = Group("Shelf", parent);
            s.localPosition = pos;
            s.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box("Back", s, new Vector3(0f, 1f, -0.22f), new Vector3(2.2f, 2f, 0.04f), mMetalDark);
            foreach (float x in new[] { -1.08f, 1.08f })
                Box("Side", s, new Vector3(x, 1f, 0f), new Vector3(0.04f, 2f, 0.48f), mMetalDark, null, false);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.15f + i * 0.55f;
                Box("Board", s, new Vector3(0f, y, 0f), new Vector3(2.16f, 0.03f, 0.46f), Chance(0.3f) ? mRust : mMetal, new Vector3(0f, 0f, Chance(0.2f) ? R(-8f, 8f) : 0f), false);
                if (!stocked && i > 0) continue;
                int n = rng.Next(0, 5);
                for (int k = 0; k < n; k++)
                    Cyl("Can", s, new Vector3(R(-0.95f, 0.95f), y + 0.08f, R(-0.12f, 0.12f)), new Vector3(0.1f, 0.065f, 0.1f), Chance(0.5f) ? mRust : mCardboard, null, false);
            }
        }

        // ============================================================ traces of fifty years

        static GameObject Glint(Transform parent, Vector3 pos, float size)
        {
            bool prev = makeStatic;
            makeStatic = false;
            var gl = Sphere("Glint", parent, pos, Vector3.one * size, mGlint, null, false);
            NoShadow(gl);
            gl.AddComponent<GlintBob>();
            makeStatic = prev;
            return gl;
        }

        static Examine AddExamine(GameObject go, float range, Vector3 glintPos, params string[] lines)
        {
            var ex = go.AddComponent<Examine>();
            ex.lines = lines;
            ex.range = range;
            ex.focusOffset = Vector3.zero;
            ex.glint = Glint(go.transform, glintPos, 0.16f);
            go.isStatic = false;
            return ex;
        }

        static void TreeCar(Transform parent, Vector3 pos)
        {
            var root = new GameObject("POI_TreeThroughCar");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            var t = root.transform;
            Car(t, Vector3.zero, 12f, 1, false);
            // the trunk grew up through the cabin and split the roof
            var tree = Group("TreeThroughCar", t);
            Tree(tree, new Vector3(0f, 0f, -0.2f), 10.5f, 0, 0.42f);
            var tearM = mCarPaintT[1];
            Box("RoofTear", tree, new Vector3(0.55f, 1.55f, -0.3f), new Vector3(0.6f, 0.04f, 1.3f), tearM, new Vector3(0f, 12f, -35f), false);
            Box("RoofTear", tree, new Vector3(-0.55f, 1.55f, -0.1f), new Vector3(0.6f, 0.04f, 1.1f), tearM, new Vector3(0f, 12f, 38f), false);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * 360f + R(-20f, 20f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Limb(tree, new Vector3(0f, 0.25f, -0.2f), dir + Vector3.down * 0.25f, R(1.6f, 2.4f), 0.17f, 0.05f);
            }
            for (int i = 0; i < 6; i++)
                GrassTuft(tree, new Vector3(R(-1.6f, 1.6f), 0f, R(-2.6f, 2.4f)), Chance(0.4f) ? mGrassDry : mGrass, rng.Next(5, 9));
            MergeGroup(tree, "TreeCar");
            AddExamine(root, 3.4f, new Vector3(0f, 2.3f, 1.6f),
                "나무가 자동차 지붕을 뚫고 자랐다.",
                "이만큼 자라려면… 몇십 년은 걸렸을 텐데.");
        }

        static void BusShelter(Transform parent, Vector3 pos)
        {
            var root = new GameObject("POI_BusShelter");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            var t = root.transform;
            Box("Roof", t, new Vector3(0.1f, 2.55f, 0f), new Vector3(1.7f, 0.1f, 3.8f), mRust, new Vector3(0f, 0f, -3f));
            foreach (float z in new[] { -1.75f, 1.75f })
            {
                Cyl("Post", t, new Vector3(0.7f, 1.25f, z), new Vector3(0.09f, 1.25f, 0.09f), mMetal);
                Box("SidePanel", t, new Vector3(0.25f, 1.3f, z), new Vector3(0.9f, 1.6f, 0.04f), mMetalDark, null, false);
            }
            Box("BackPanel", t, new Vector3(0.72f, 1.3f, 0f), new Vector3(0.05f, 1.9f, 3.5f), mMetalDark);
            Box("Bench", t, new Vector3(0.45f, 0.48f, 0f), new Vector3(0.45f, 0.06f, 2.6f), mRust, new Vector3(0f, 0f, 4f), false);
            Box("BusSign", t, new Vector3(-0.6f, 2.9f, 1.85f), new Vector3(0.05f, 0.55f, 0.55f), mMetal, new Vector3(0f, 0f, 9f), false);
            Cyl("SignPole", t, new Vector3(-0.6f, 1.6f, 1.85f), new Vector3(0.06f, 1.6f, 0.06f), mMetal, new Vector3(0f, 0f, 4f), false);
            // missing-person flyers layered on the back panel, sun-bleached
            for (int i = 0; i < 16; i++)
            {
                float z = R(-1.55f, 1.55f), y = R(0.85f, 2.05f);
                var fly = Group("Flyer", t);
                fly.localPosition = new Vector3(0.69f - i * 0.0015f, y, z);
                fly.localRotation = Quaternion.Euler(R(-9f, 9f), 0f, 0f);
                Box("Paper", fly, Vector3.zero, new Vector3(0.006f, 0.36f, 0.26f), Chance(0.5f) ? mPoster : mPosterOld, null, false);
                Box("Photo", fly, new Vector3(-0.004f, 0.06f, 0f), new Vector3(0.004f, 0.13f, 0.11f), mFar, null, false);
                Box("Text", fly, new Vector3(-0.004f, -0.1f, 0f), new Vector3(0.004f, 0.025f, 0.18f), mFar, null, false);
                if (Chance(0.4f)) Box("Torn", fly, new Vector3(-0.004f, R(-0.15f, 0.1f), R(-0.08f, 0.08f)), new Vector3(0.005f, R(0.05f, 0.12f), R(0.05f, 0.1f)), mMetalDark, new Vector3(R(0f, 40f), 0f, 0f), false);
            }
            for (int i = 0; i < 4; i++)
            {
                float vh = R(0.8f, 2.2f);
                Box("Vine", t, new Vector3(0.76f, 2.5f - vh * 0.5f, R(-1.8f, 1.8f)), new Vector3(0.05f, vh, R(0.3f, 0.7f)), mVine, null, false);
            }
            GrassTuft(t, new Vector3(0.2f, 0f, -1.2f), mGrass, 6);
            GrassTuft(t, new Vector3(0.5f, 0f, 1.3f), mGrassDry, 5);
            AddExamine(root, 3.2f, new Vector3(-0.2f, 2.1f, 0f),
                "'사람을 찾습니다'… 빛바랜 전단이 겹겹이 붙어 있다.",
                "글씨는 거의 지워졌다. 다들… 어디로 간 거지?");
        }

        static void StreetClock(Transform parent, Vector3 pos)
        {
            var root = new GameObject("POI_StreetClock");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var t = root.transform;
            Cyl("Base", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.2f, 0.45f), mMetalDark);
            Cyl("Pole", t, new Vector3(0f, 1.7f, 0f), new Vector3(0.14f, 1.5f, 0.14f), mMetalDark);
            Cyl("Housing", t, new Vector3(0f, 3.55f, 0f), new Vector3(0.95f, 0.14f, 0.95f), mRust, new Vector3(0f, 0f, 90f));
            foreach (float s in new[] { 1f, -1f })
            {
                Cyl("Face", t, new Vector3(s * 0.145f, 3.55f, 0f), new Vector3(0.8f, 0.005f, 0.8f), mClockFace, new Vector3(0f, 0f, 90f), false);
                // stopped at 4:43, hands rusted in place
                var hh = Group("HourHand", t);
                hh.localPosition = new Vector3(s * 0.155f, 3.55f, 0f);
                hh.localRotation = Quaternion.Euler(-s * (4f / 12f * 360f + 21f), 0f, 0f);
                Box("H", hh, new Vector3(0f, 0.11f, 0f), new Vector3(0.01f, 0.22f, 0.035f), mMetalDark, null, false);
                var mh = Group("MinuteHand", t);
                mh.localPosition = new Vector3(s * 0.16f, 3.55f, 0f);
                mh.localRotation = Quaternion.Euler(-s * (43f / 60f * 360f), 0f, 0f);
                Box("M", mh, new Vector3(0f, 0.16f, 0f), new Vector3(0.01f, 0.32f, 0.025f), mMetalDark, null, false);
                Box("Stain", t, new Vector3(s * 0.15f, 3.42f, R(-0.15f, 0.15f)), new Vector3(0.005f, R(0.2f, 0.4f), R(0.05f, 0.12f)), mRust, null, false);
            }
            Box("PoleVine", t, new Vector3(0.15f, 1.5f, 0f), new Vector3(0.05f, 2.4f, 0.22f), mVine, null, false);
            GrassTuft(t, new Vector3(0.3f, 0f, 0.2f), mGrass, 6);
            AddExamine(root, 3f, new Vector3(0.6f, 2.2f, 0f),
                "시계가 멈춰 있다.",
                "바늘은 녹슬어 움직이지 않는다. 언제부터 멈춰 있었을까.");
        }

        // ============================================================ the backpack

        static void BuildBackpackProp(PlayerController player)
        {
            var src = player.backpackGear ? player.backpackGear.transform.Find("Backpack") : null;
            if (src == null) { Debug.LogError("[Civ] backpack node missing on the player rig"); return; }

            var prop = Object.Instantiate(src.gameObject);
            prop.name = "Backpack_Prop";
            foreach (var tr in prop.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 0;
            prop.transform.SetParent(null, false);
            prop.transform.position = new Vector3(HoleC.x, 1.05f + 0.205f, HoleC.y + 0.4f);
            prop.transform.rotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(-10f, 0f, 0f); // pocket faces the door, leaning back
            prop.isStatic = false;
            prop.AddComponent<BackpackPickup>();
            var gl = Glint(prop.transform, Vector3.zero, 0.15f);
            gl.transform.position = prop.transform.position + Vector3.up * 0.65f;
        }

        // ============================================================ preview shots

        /// <summary>Get-up sequence frames from two angles (batch: -executeMethod CivEditor.EP1SceneBuilder.CaptureGetUp).</summary>
        public static void CaptureGetUp()
        {
            EditorSceneManager.OpenScene(EP0Path);
            var cam = Camera.main;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            pc.SetBackpack(false);
            pc.SetStaff(false);
            Vector3 p = pc.transform.position;
            float[] ts = { 0f, 0.08f, 0.17f, 0.26f, 0.35f, 0.42f, 0.47f, 0.56f, 0.65f, 0.74f, 0.82f, 0.91f };
            Vector3 front = p + new Vector3(-0.3f, 0.7f, 2.4f);
            Vector3 top = p + new Vector3(-0.3f, 3.2f, 0.25f);
            pc.PreviewGetUp(0f);
            Shot(cam, front, Quaternion.LookRotation(p + Vector3.up * 0.3f - front), "Builds/Screens/getup_warm.png");
            for (int i = 0; i < ts.Length; i++)
            {
                pc.PreviewGetUp(ts[i]);
                Shot(cam, front, Quaternion.LookRotation(p + new Vector3(-0.3f, 0.3f, 0f) - front), $"Builds/Screens/getup_a{i}.png");
                Shot(cam, top, Quaternion.LookRotation(p + new Vector3(-0.3f, 0f, 0f) - top, Vector3.forward), $"Builds/Screens/getup_b{i}.png");
                Vector3 intro = p + new Vector3(1.7f, 0.9f, 1.35f);   // same angle as the in-game wake-up camera, closer
                Shot(cam, intro, Quaternion.LookRotation(p + Vector3.up * 0.4f - intro), $"Builds/Screens/getup_c{i}.png");
                Vector3 side = p + new Vector3(2.2f, 0.6f, 0.2f);
                Shot(cam, side, Quaternion.LookRotation(p + new Vector3(0f, 0.35f, 0.2f) - side), $"Builds/Screens/getup_d{i}.png");
                Vector3 low = p + new Vector3(-2.4f, 0.12f, 0.4f);    // ground-level, other side: shows anything sinking below the road
                Shot(cam, low, Quaternion.LookRotation(p + new Vector3(0f, 0.3f, 0.3f) - low), $"Builds/Screens/getup_e{i}.png");
            }
            Debug.Log("[Civ] get-up frames captured");
        }

        /// <summary>Logs how far the body sinks below the road during the get-up, both snapped and with in-game smoothing.</summary>
        public static void AnalyzeGetUp()
        {
            EditorSceneManager.OpenScene(EP0Path);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var cc = pc.GetComponent<CharacterController>();
            pc.SetBackpack(false);
            pc.SetStaff(false);
            Vector3 p = pc.transform.position;

            cc.enabled = false;
            Physics.SyncTransforms();
            float groundY = Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 10f) ? hit.point.y : float.NaN;
            cc.enabled = true;
            Debug.Log($"[Civ] transformY={p.y:F3} groundY={groundY:F3} ({hit.collider?.name}) skin={cc.skinWidth:F3}");

            var filters = pc.GetComponentsInChildren<MeshFilter>(false);
            float MinY(out string part)
            {
                float m = float.MaxValue; part = "";
                foreach (var mf in filters)
                {
                    if (!mf.gameObject.activeInHierarchy || !mf.sharedMesh) continue;
                    var M = mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        float y = M.MultiplyPoint3x4(v).y;
                        if (y < m) { m = y; part = mf.name; }
                    }
                }
                return m - groundY;
            }
            float HipY() => pc.hips.position.y - groundY;

            foreach (bool raw in new[] { true, false })
            {
                PlayerController.DisableGroundLift = raw;
                var sb = new System.Text.StringBuilder($"[Civ] snapped {(raw ? "RAW (no lift)" : "FINAL")} (t: lowest above road | hip height)\n");
                for (int i = 0; i <= 100; i += 2)
                {
                    float t = i / 100f;
                    pc.PreviewGetUp(t);
                    float m = MinY(out var part);
                    sb.AppendLine($"  t={t:F2} {m * 100f,7:F1}cm {part,-14} hip {HipY() * 100f,5:F1}cm{(m < -0.005f ? "   <-- BELOW" : "")}");
                }
                Debug.Log(sb.ToString());
            }
            PlayerController.DisableGroundLift = false;

            // in-game: Intro tween 0→0.35 (2.4s), look-arounds, 0.35→1 (2.8s), smoothing at 60 fps
            var sb2 = new System.Text.StringBuilder("[Civ] smoothed FINAL\n");
            pc.PreviewGetUp(0f);
            const float dt = 1f / 60f;
            float time = 0f, worst = 1f; string worstAt = "";
            void Run(float from, float to, float secs)
            {
                for (float s = 0f; s < secs; s += dt, time += dt)
                {
                    float t = secs > 0.01f && from != to ? Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, s / secs)) : to;
                    pc.StepGetUp(t, dt);
                    float m = MinY(out var part);
                    if (m < worst) { worst = m; worstAt = $"time {time:F2}s t={t:F2} {part}"; }
                    if (Mathf.Repeat(time, 0.25f) < dt) sb2.AppendLine($"  {time,5:F2}s t={t:F2} {m * 100f,7:F1}cm {part,-14} hip {HipY() * 100f,5:F1}cm{(m < -0.005f ? "   <-- BELOW" : "")}");
                }
            }
            Run(0f, 0f, 0.5f);
            Run(0f, 0.35f, 2.4f);
            Run(0.35f, 0.35f, 2f);
            Run(0.35f, 1f, 2.8f);
            Run(1f, 1f, 0.5f);
            sb2.AppendLine($"  worst {worst * 100f:F1}cm at {worstAt}");
            Debug.Log(sb2.ToString());
        }

        public static void CaptureEP0()
        {
            EditorSceneManager.OpenScene(EP0Path);
            var cam = Camera.main;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            pc.SetBackpack(false);
            pc.SetStaff(false);
            Vector3 p = pc.transform.position;

            void Pose(float t, float yaw) => pc.PreviewGetUp(t, yaw);
            Pose(0f, 0f);
            Shot(cam, p + new Vector3(1.6f, 3.2f, 1.4f), Quaternion.LookRotation(p + Vector3.up * 0.2f - (p + new Vector3(1.6f, 3.2f, 1.4f))), "Builds/Screens/ep0_00.png");
            Shot(cam, p + new Vector3(1.6f, 3.2f, 1.4f), Quaternion.LookRotation(p + Vector3.up * 0.2f - (p + new Vector3(1.6f, 3.2f, 1.4f))), "Builds/Screens/ep0_01_lying.png");
            Vector3 side = p + new Vector3(2.6f, 1.2f, 1.6f);
            Pose(0.35f, -40f);
            Shot(cam, side, Quaternion.LookRotation(p + Vector3.up * 0.6f - side), "Builds/Screens/ep0_02_sitting.png");
            Pose(0.65f, 0f);
            Shot(cam, side, Quaternion.LookRotation(p + Vector3.up * 0.7f - side), "Builds/Screens/ep0_03_kneel.png");
            Pose(0.85f, 0f);
            Shot(cam, side, Quaternion.LookRotation(p + Vector3.up * 0.9f - side), "Builds/Screens/ep0_04_rising.png");
            Pose(1f, 0f);
            Vector3 street = p + new Vector3(0.8f, 1.8f, -4f);
            Shot(cam, street, Quaternion.LookRotation(p + new Vector3(0f, 1.6f, 14f) - street), "Builds/Screens/ep0_05_street.png");

            Vector3 c1 = new(-2f, 1.7f, 26f);
            Shot(cam, c1, Quaternion.LookRotation(new Vector3(2.6f, 2.5f, 30f) - c1), "Builds/Screens/ep0_06_treecar.png");
            Vector3 c2 = new(4.5f, 1.6f, 42f);
            Shot(cam, c2, Quaternion.LookRotation(new Vector3(9.2f, 1.4f, 44f) - c2), "Builds/Screens/ep0_07_shelter.png");
            Vector3 c3 = new(-4f, 2f, 33f);
            Shot(cam, c3, Quaternion.LookRotation(new Vector3(-7.6f, 3.2f, 36f) - c3), "Builds/Screens/ep0_08_clock.png");
            Vector3 c4 = new(-2f, 2f, 62f);
            Shot(cam, c4, Quaternion.LookRotation(new Vector3(-10.5f, 2.2f, 69.6f) - c4), "Builds/Screens/ep0_09_shopfront.png");
            Vector3 c5 = new(-12.2f, 1.7f, 68.4f);
            Shot(cam, c5, Quaternion.LookRotation(new Vector3(HoleC.x, 1.1f, HoleC.y) - c5), "Builds/Screens/ep0_10_inside.png");
            Vector3 c6 = new(HoleC.x + 1.8f, 1.6f, HoleC.y - 1.2f);
            Shot(cam, c6, Quaternion.LookRotation(new Vector3(HoleC.x, 1.25f, HoleC.y + 0.4f) - c6), "Builds/Screens/ep0_11_backpack.png");
            Vector3 m1 = new(4f, 2.2f, 100f);
            Shot(cam, m1, Quaternion.LookRotation(new Vector3(10.5f, 5f, 110f) - m1), "Builds/Screens/ep0_12_martfront.png");
            Vector3 m2 = new(12.5f, 1.7f, 107.5f);
            Shot(cam, m2, Quaternion.LookRotation(new Vector3(26f, 1f, 111f) - m2), "Builds/Screens/ep0_13_martinside.png");
            Vector3 m3 = new(21.5f, 1.5f, 108.2f);
            Shot(cam, m3, Quaternion.LookRotation(new Vector3(25.3f, 0.3f, 108.8f) - m3), "Builds/Screens/ep0_14_cans.png");
            Vector3 m4 = new(27.5f, 1.6f, 105.6f);
            Shot(cam, m4, Quaternion.LookRotation(new Vector3(30.5f, 0.6f, 102.5f) - m4), "Builds/Screens/ep0_15_grain_salt.png");
            Vector3 m5 = new(28f, 1.7f, 112f);
            Shot(cam, m5, Quaternion.LookRotation(new Vector3(33f, 1.2f, 109f) - m5), "Builds/Screens/ep0_16_showcase.png");
            Vector3 m6 = new(18f, 1.6f, 116.2f);
            Shot(cam, m6, Quaternion.LookRotation(new Vector3(21.4f, 0.2f, 119.6f) - m6), "Builds/Screens/ep0_17_household.png");
            Debug.Log("[Civ] EP0 screenshots written");
        }
    }
}
