using System.Collections.Generic;
using System.IO;
using System.Linq;
using Civ;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CivEditor
{
    /// <summary>
    /// Generates the EP.1 "첫 번째 불" scene entirely from primitives:
    /// ruined overgrown street at sunset, black mannequin survivor, collectibles and the fire pit.
    /// Menu: Civilization/Build EP1 Scene. Batch: -executeMethod CivEditor.EP1SceneBuilder.Build
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        const string GenMain = "Assets/Generated";
        /// <summary>Folder for generated assets; the environment test scene swaps in its own so it never touches the game scenes.</summary>
        static string Gen = GenMain;
        public const string ScenePath = "Assets/Scenes/EP1_FirstFire.unity";
        const int IgnoreRaycast = 2;

        static System.Random rng;
        static bool makeStatic = true;
        /// <summary>EP.0 layout: leaves the right-hand lot z 98–122 empty for the supermarket.</summary>
        static bool ep0Layout;

        static Material mAsphalt, mSidewalk, mDirt, mLine, mCrack, mWindow, mMoss, mMossDark, mGrass, mGrassDry, mVine,
            mRust, mMetal, mMetalDark, mBark, mBlack, mCanvas, mStrap, mStone, mStick, mGlint, mFar, mAsh, mLens, mLeaf;
        static Material[] mConcrete, mCarPaint;
        static Material pFire, pSmoke, pEmber;

        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static bool Chance(float p) => rng.NextDouble() < p;

        // ============================================================ entry points

        [MenuItem("Civilization/Build EP1 Scene")]
        public static void Build()
        {
            rng = new System.Random(20261214);
            makeStatic = true;

            if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
            AssetDatabase.CreateFolder("Assets", "Generated");
            AssetDatabase.CreateFolder(Gen, "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMaterials();
            ConfigurePipeline();
            var sun = BuildLighting();

            var env = new GameObject("Environment").transform;
            BuildGround(env);
            BuildBuildings(env);
            BuildSkyline(env);
            BuildBridge(env);
            BuildStreetProps(env);
            BuildVegetation(env);
            BuildLot(env);
            BuildBounds(env);

            makeStatic = false;
            var fire = BuildFirePit(new Vector3(-15.5f, 0f, 70f));
            BuildPickups();
            var player = BuildPlayer(new Vector3(0f, 0.1f, 0f));
            var cam = BuildCamera(player.transform);
            BuildSystems(sun, player, cam, fire);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Civ] EP1 scene built: " + ScenePath);

            BuildCharacterTestScene();
            BuildEP0Scene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(EP0Path, true), new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
        }

        public const string TestScenePath = "Assets/Scenes/CharacterTest.unity";

        /// <summary>Rebuilds everything (shared generated assets) and opens the character test scene.</summary>
        [MenuItem("Civilization/Build Character Test Scene")]
        public static void BuildAndOpenCharacterTest()
        {
            Build();
            EditorSceneManager.OpenScene(TestScenePath);
        }

        /// <summary>Flat checker ground, neutral daylight, steps / boxes / a ledge for jump + landing tests.</summary>
        static void BuildCharacterTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            makeStatic = true;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_Exposure", 1.1f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            AssetDatabase.CreateAsset(sky, $"{Gen}/Materials/TestSky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.22f);
            RenderSettings.fog = false;
            Lightmapping.lightingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{Gen}/Lighting.lighting");
            var vol = new GameObject("PostProcess").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Gen}/PostProcess.asset");
            vol.weight = 0.5f;

            // checker ground (1 m squares) so foot sliding and stride length are easy to judge
            var checkerTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Checker" };
            checkerTex.SetPixels(new[] { new Color(0.62f, 0.62f, 0.6f), new Color(0.5f, 0.5f, 0.48f), new Color(0.5f, 0.5f, 0.48f), new Color(0.62f, 0.62f, 0.6f) });
            checkerTex.Apply();
            AssetDatabase.CreateAsset(checkerTex, $"{Gen}/Checker.asset");
            var checker = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            checker.SetTexture("_BaseMap", checkerTex);
            checker.SetTextureScale("_BaseMap", new Vector2(40f, 40f));
            checker.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(checker, $"{Gen}/Materials/Checker.mat");
            var block = Mat("TestBlock", new Color(0.72f, 0.7f, 0.66f), 0.1f);

            var env = new GameObject("TestEnvironment").transform;
            Box("Ground", env, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), checker);
            // steps 0.15 / 0.3 / 0.45 m (walkable)
            for (int i = 0; i < 3; i++)
                Box("Step", env, new Vector3(-6f, 0.075f + i * 0.075f, 4f + i * 0.8f), new Vector3(3f, 0.15f + i * 0.15f, 0.8f), block);
            // boxes to jump onto: 0.5 m and 0.8 m
            Box("Box_0.5m", env, new Vector3(3f, 0.25f, 5f), new Vector3(1.6f, 0.5f, 1.6f), block);
            Box("Box_0.8m", env, new Vector3(6f, 0.4f, 5f), new Vector3(1.6f, 0.8f, 1.6f), block);
            // 2 m platform with a ramp: walk up, then drop off the edge to test fall + landing
            Box("Platform_2m", env, new Vector3(0f, 1f, 14f), new Vector3(6f, 2f, 4f), block);
            float rampLen = 6f, angle = Mathf.Atan2(2f, rampLen) * Mathf.Rad2Deg;
            Box("Ramp", env, new Vector3(0f, 1f - 0.1f, 14f - 2f - rampLen * 0.5f + 0.05f), new Vector3(3f, 0.2f, Mathf.Sqrt(rampLen * rampLen + 4f)), block, new Vector3(-angle, 0f, 0f));
            Box("Wall", env, new Vector3(-12f, 1.5f, 10f), new Vector3(0.4f, 3f, 12f), block);

            makeStatic = false;
            var player = BuildPlayer(new Vector3(0f, 0.05f, 0f));
            var cam = BuildCamera(player.transform);
            var warmth = player.GetComponent<Warmth>();
            if (warmth) warmth.Paused = true;
            var hud = new GameObject("CharacterTestHUD").AddComponent<CharacterTestHUD>();
            hud.player = player;
            hud.cam = cam;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TestScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Civ] character test scene built: " + TestScenePath);
        }

        [MenuItem("Civilization/Build Character Test Player")]
        public static void BuildCharacterTestPlayer()
        {
            if (!File.Exists(TestScenePath)) Build();
            string outDir = System.Environment.GetEnvironmentVariable("CIV_TEST_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = "Builds/CharacterTest";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { TestScenePath },
                locationPathName = Path.Combine(outDir, "CharacterTest.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log("[Civ] TEST BUILD RESULT: " + report.summary.result);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Civilization/Build Windows Player")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath) || !File.Exists(EP0Path)) Build();
            ConfigurePlayerSettings();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { EP0Path, ScenePath },
                locationPathName = "Builds/Windows/FirstFire.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Civ] BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Renders a few preview shots of the scene to Builds/Screens (for checking the look).</summary>
        public static void CaptureScreens()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            Directory.CreateDirectory("Builds/Screens");
            var startPos = cam.transform.position;
            var startRot = cam.transform.rotation;
            Shot(cam, startPos, startRot, "Builds/Screens/01_start.png");
            Shot(cam, new Vector3(-4f, 2.2f, 60f), Quaternion.LookRotation(new Vector3(-15.5f, 0.6f, 70f) - new Vector3(-4f, 2.2f, 60f)), "Builds/Screens/02_lot.png");
            Shot(cam, new Vector3(1.5f, 1.4f, 14f), Quaternion.Euler(-4f, -2f, 0f), "Builds/Screens/03_street.png");
            Shot(cam, new Vector3(0f, 16f, -12f), Quaternion.Euler(18f, 0f, 0f), "Builds/Screens/04_overview.png");
            Debug.Log("[Civ] screenshots written");
        }

        /// <summary>Contact sheet of the survivor: idle front, idle back, walk, run, sitting.</summary>
        public static void CaptureCharacter()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var p = pc.transform;
            p.SetPositionAndRotation(new Vector3(0f, 0f, 6f), Quaternion.identity);
            cam.fieldOfView = 40f;
            Directory.CreateDirectory("Builds/Screens");

            // a soft front fill so the silhouette's form reads in the preview (not saved to the scene)
            var fill = new GameObject("PreviewFill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.6f;
            fill.color = new Color(0.8f, 0.85f, 1f);
            fill.transform.rotation = Quaternion.Euler(25f, 160f, 0f);

            // (name, speed, phase, sit, jumpState, jumpValue, camera yaw, distance, look height)
            var shots = new (string name, float speed, float phase, bool sit, PlayerController.JumpState jump, float jv, float yaw, float dist, float height)[]
            {
                ("idle_34", 0f, 0f, false, PlayerController.JumpState.None, 0f, 35f, 3.0f, 1.0f),
                ("idle_side", 0f, 0f, false, PlayerController.JumpState.None, 0f, 270f, 3.0f, 1.0f),
                ("idle_back", 0f, 0f, false, PlayerController.JumpState.None, 0f, 200f, 3.0f, 1.0f),
                ("walk_contact", pc.walkSpeed, 0.0f, false, PlayerController.JumpState.None, 0f, 270f, 3.0f, 0.95f),
                ("walk_pass", pc.walkSpeed, 0.27f, false, PlayerController.JumpState.None, 0f, 270f, 3.0f, 0.95f),
                ("walk_push", pc.walkSpeed, 0.4f, false, PlayerController.JumpState.None, 0f, 270f, 3.0f, 0.95f),
                ("run", pc.runSpeed, 0.1f, false, PlayerController.JumpState.None, 0f, 270f, 3.2f, 0.95f),
                ("jump_windup", 0f, 0f, false, PlayerController.JumpState.Windup, 1f, 300f, 3.0f, 0.85f),
                ("jump_rise", 0f, 0f, false, PlayerController.JumpState.Air, 4f, 300f, 3.0f, 1.0f),
                ("jump_fall", 0f, 0f, false, PlayerController.JumpState.Air, -6f, 300f, 3.0f, 1.0f),
                ("land", 0f, 0f, false, PlayerController.JumpState.Land, 0.8f, 300f, 3.0f, 0.8f),
                ("sit", 0f, 0f, true, PlayerController.JumpState.None, 0f, 35f, 2.6f, 0.55f),
            };
            const int w = 320, h = 520;
            var sheet = new Texture2D(w * shots.Length, h, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            for (int i = 0; i < shots.Length; i++)
            {
                var s = shots[i];
                if (s.jump == PlayerController.JumpState.None) pc.PreviewPose(s.speed, s.phase, s.sit);
                else pc.PreviewJump(s.jump, s.jv);
                Vector3 target = p.position + Vector3.up * s.height;
                Vector3 camPos = target + Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward * s.dist + Vector3.up * 0.3f;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos));
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, w, h), i * w, 0);
            }
            sheet.Apply();
            File.WriteAllBytes("Builds/Screens/character_sheet.png", sheet.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Debug.Log("[Civ] character sheet written");
        }

        /// <summary>Close-ups of both hands (relaxed left, gripping right) for checking finger shapes.</summary>
        public static void CaptureHands()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.transform.SetPositionAndRotation(new Vector3(0f, 0f, 6f), Quaternion.identity);
            pc.PreviewPose(0f, 0f, false);
            cam.fieldOfView = 30f;
            var fill = new GameObject("PreviewFill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 1.2f;
            fill.color = new Color(0.9f, 0.9f, 1f);
            fill.transform.rotation = Quaternion.Euler(20f, 120f, 0f);

            Transform Find(string n) => pc.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var shots = new (Transform hand, Vector3 dir)[]
            {
                (Find("HandL"), new Vector3(-1f, 0.1f, 0.3f)),
                (Find("HandL"), new Vector3(-0.3f, 0.1f, 1f)),
                (Find("HandR"), new Vector3(0.5f, 0.15f, 1f)),
                (Find("HandR"), new Vector3(-0.2f, 0.4f, 1f)),
            };
            const int w = 400, h = 400;
            var sheet = new Texture2D(w * shots.Length, h, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            for (int i = 0; i < shots.Length; i++)
            {
                Vector3 target = shots[i].hand.position + Vector3.down * 0.07f;
                Vector3 camPos = target + shots[i].dir.normalized * (i >= 2 ? 0.7f : 0.55f);
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos));
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, w, h), i * w, 0);
            }
            sheet.Apply();
            Directory.CreateDirectory("Builds/Screens");
            File.WriteAllBytes("Builds/Screens/hands.png", sheet.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Debug.Log("[Civ] hands written");
        }

        public static void CaptureTestScene()
        {
            EditorSceneManager.OpenScene(TestScenePath);
            var cam = Camera.main;
            Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            // the first batch-mode render comes out unlit, so render twice and keep the second
            Shot(cam, new Vector3(7f, 4.5f, -6f), Quaternion.LookRotation(new Vector3(0f, 1f, 7f) - new Vector3(7f, 4.5f, -6f)), "Builds/Screens/character_test.png");
            Shot(cam, new Vector3(7f, 4.5f, -6f), Quaternion.LookRotation(new Vector3(0f, 1f, 7f) - new Vector3(7f, 4.5f, -6f)), "Builds/Screens/character_test2.png");
            Debug.Log("[Civ] test scene shot written");
        }

        static void Shot(Camera cam, Vector3 pos, Quaternion rot, string path)
        {
            cam.transform.SetPositionAndRotation(pos, rot);
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        // ============================================================ materials

        static Material Mat(string name, Color c, float smooth = 0.12f, float metal = 0f, Color? emission = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
        }

        static Material ParticleMat(string name, Texture2D tex, Color c, bool additive)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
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

        static void CreateMaterials()
        {
            mAsphalt = Mat("Asphalt", new Color(0.2f, 0.195f, 0.19f), 0.05f);
            mSidewalk = Mat("Sidewalk", new Color(0.4f, 0.38f, 0.35f), 0.05f);
            mDirt = Mat("Dirt", new Color(0.27f, 0.21f, 0.15f), 0.02f);
            mAsh = Mat("Ash", new Color(0.1f, 0.095f, 0.09f), 0.02f);
            mLine = Mat("LaneLine", new Color(0.55f, 0.52f, 0.42f), 0.05f);
            mCrack = Mat("Crack", new Color(0.08f, 0.075f, 0.07f), 0.02f);
            mWindow = Mat("WindowDark", new Color(0.045f, 0.045f, 0.05f), 0.3f);
            mMoss = Mat("Moss", new Color(0.24f, 0.31f, 0.11f), 0.05f);
            mMossDark = Mat("MossDark", new Color(0.16f, 0.22f, 0.08f), 0.05f);
            mGrass = Mat("Grass", new Color(0.34f, 0.42f, 0.14f), 0.05f);
            mGrassDry = Mat("GrassDry", new Color(0.66f, 0.55f, 0.3f), 0.05f);
            mVine = Mat("Vine", new Color(0.18f, 0.27f, 0.09f), 0.1f);
            mLeaf = Mat("Leaf", new Color(0.22f, 0.32f, 0.1f), 0.08f);
            mRust = Mat("Rust", new Color(0.33f, 0.18f, 0.1f), 0.15f, 0.3f);
            mMetal = Mat("Metal", new Color(0.25f, 0.25f, 0.24f), 0.35f, 0.6f);
            mMetalDark = Mat("MetalDark", new Color(0.08f, 0.08f, 0.08f), 0.3f, 0.4f);
            mBark = Mat("Bark", new Color(0.17f, 0.13f, 0.1f), 0.05f);
            mBlack = Mat("SurvivorBlack", new Color(0.022f, 0.022f, 0.025f), 0.36f);
            mCanvas = Mat("PackCanvas", new Color(0.47f, 0.44f, 0.3f), 0.1f);
            mStrap = Mat("PackStrap", new Color(0.36f, 0.33f, 0.22f), 0.15f);
            mStone = Mat("Stone", new Color(0.46f, 0.45f, 0.43f), 0.15f);
            mStick = Mat("Stick", new Color(0.4f, 0.28f, 0.16f), 0.05f);
            mGlint = Mat("Glint", new Color(1f, 0.9f, 0.7f), 0.5f, 0f, new Color(5f, 3.8f, 2.4f));
            mFar = Mat("FarBuilding", new Color(0.3f, 0.29f, 0.3f), 0.05f);
            mLens = Mat("Lens", new Color(0.12f, 0.1f, 0.06f), 0.7f);
            mConcrete = new[]
            {
                Mat("Concrete0", new Color(0.42f, 0.4f, 0.37f), 0.05f),
                Mat("Concrete1", new Color(0.36f, 0.34f, 0.32f), 0.05f),
                Mat("Concrete2", new Color(0.48f, 0.44f, 0.39f), 0.05f),
                Mat("Concrete3", new Color(0.31f, 0.3f, 0.29f), 0.05f),
                Mat("Brick", new Color(0.38f, 0.24f, 0.18f), 0.05f),
            };
            mCarPaint = new[]
            {
                Mat("CarRust", new Color(0.32f, 0.19f, 0.11f), 0.2f, 0.3f),
                Mat("CarBlue", new Color(0.22f, 0.27f, 0.31f), 0.3f, 0.3f),
                Mat("CarWhite", new Color(0.55f, 0.53f, 0.49f), 0.3f, 0.2f),
                Mat("CarRed", new Color(0.35f, 0.1f, 0.08f), 0.3f, 0.3f),
            };
            CreateCityMaterials();
            CreateRoadMaterials();
            CreatePropMaterials();

            var soft = SoftTexture();
            pFire = ParticleMat("FireParticle", soft, new Color(1f, 0.55f, 0.2f, 1f), true);
            pEmber = ParticleMat("EmberParticle", soft, new Color(1f, 0.5f, 0.15f, 1f), true);
            pSmoke = ParticleMat("SmokeParticle", soft, new Color(0.32f, 0.3f, 0.29f, 0.55f), false);
        }

        // ============================================================ primitives

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m,
            Vector3? euler = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = makeStatic;
            return go;
        }

        static GameObject Box(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3? e = null, bool col = true) =>
            Prim(PrimitiveType.Cube, n, p, pos, s, m, e, col);

        static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3? e = null, bool col = true) =>
            Prim(PrimitiveType.Cylinder, n, p, pos, s, m, e, col);

        static GameObject Sphere(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3? e = null, bool col = true) =>
            Prim(PrimitiveType.Sphere, n, p, pos, s, m, e, col);

        static GameObject Capsule(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3? e = null, bool col = true) =>
            Prim(PrimitiveType.Capsule, n, p, pos, s, m, e, col);

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.gameObject.isStatic = makeStatic;
            return t;
        }

        static GameObject NoShadow(GameObject go)
        {
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static float GroundY(float x)
        {
            float ax = Mathf.Abs(x);
            return ax > 6f && ax < 10.5f ? 0.15f : 0f;
        }

        // ============================================================ pipeline + lighting

        static void ConfigurePipeline()
        {
            var assets = new List<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
            for (int i = 0; i < QualitySettings.count; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q && !assets.Contains(q))
                    assets.Add(q);

            foreach (var a in assets)
            {
                a.shadowDistance = 140f;
                var so = new SerializedObject(a);
                var p = so.FindProperty("m_AdditionalLightShadowsSupported");
                if (p != null) p.boolValue = true;
                var s = so.FindProperty("m_SoftShadowsSupported");
                if (s != null) s.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
            }
        }

        static Light BuildLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.72f, 0.46f);
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(12f, 180f, 0f); // low sun straight down the street → backlit hero

            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.06f);
            sky.SetFloat("_SunSizeConvergence", 4f);
            sky.SetFloat("_AtmosphereThickness", 1.75f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.5f, 0.5f));
            sky.SetColor("_GroundColor", new Color(0.32f, 0.26f, 0.22f));
            sky.SetFloat("_Exposure", 1.2f);
            AssetDatabase.CreateAsset(sky, $"{Gen}/Materials/SunsetSky.mat");

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.76f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.8f, 0.62f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.28f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 230f;
            RenderSettings.fogColor = new Color(0.8f, 0.6f, 0.44f);

            var ls = new LightingSettings { bakedGI = false };
            AssetDatabase.CreateAsset(ls, $"{Gen}/Lighting.lighting");
            Lightmapping.lightingSettings = ls;

            var volGo = new GameObject("PostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, $"{Gen}/PostProcess.asset");

            var tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.75f);
            bloom.threshold.Override(1f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.85f, 0.7f));
            var ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.55f);
            ca.contrast.Override(14f);
            ca.saturation.Override(-10f);
            ca.colorFilter.Override(new Color(1f, 0.94f, 0.86f));
            var st = prof.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.48f, 0.5f, 0.54f));
            st.highlights.Override(new Color(1f, 0.72f, 0.48f));
            st.balance.Override(10f);
            var vg = prof.Add<Vignette>(true);
            vg.intensity.Override(0.32f);
            vg.smoothness.Override(0.45f);
            var fg = prof.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Thin1);
            fg.intensity.Override(0.18f);
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof);
            vol.sharedProfile = prof;

            return sun;
        }

        // ============================================================ ground

        static void BuildGround(Transform env) => BuildRoad(env);

        // ============================================================ buildings

        static void BuildBuildings(Transform env)
        {
            var root = Group("Buildings", env);
            foreach (float side in new[] { -1f, 1f })
            {
                float z = -32f;
                while (z < 140f)
                {
                    float z0 = z, z1 = z + R(10f, 18f);
                    if (side < 0f && z1 > 60f && z0 < 80f)
                    {
                        if (60f - z0 > 4f) RuinBuilding(root, side, z0, 60f, R(14f, 40f));
                        z = 80f;
                        continue;
                    }
                    if (ep0Layout && side > 0f && z1 > 98f && z0 < 122f)
                    {
                        if (98f - z0 > 4f) RuinBuilding(root, side, z0, 98f, R(14f, 40f));
                        z = 122f;
                        continue;
                    }
                    RuinBuilding(root, side, z0, z1, R(14f, 30f));
                    z = z1;
                }
            }
        }

        static void Building(Transform parent, float side, float z0, float z1, float height)
        {
            var b = Group("Building", parent);
            var mat = mConcrete[rng.Next(mConcrete.Length)];
            const float face = 10.5f;
            float depth = R(12f, 18f);
            float xc = side * (face + depth * 0.5f);
            float len = z1 - z0 - 0.4f;
            float zc = (z0 + z1) * 0.5f;
            int cols = len > 14f ? 3 : 2;
            float cw = len / cols;
            float minH = height;

            for (int i = 0; i < cols; i++)
            {
                float h = height * R(0.55f, 1f);
                if (Chance(0.2f)) h *= 0.5f;
                h = Mathf.Max(h, 8f);
                minH = Mathf.Min(minH, h);
                float cz = z0 + 0.2f + cw * (i + 0.5f);
                Box("Block", b, new Vector3(xc, h * 0.5f, cz), new Vector3(depth, h, cw), mat);
                if (Chance(0.6f))
                    Box("BrokenSlab", b, new Vector3(xc - side * R(0f, 2f), h + R(-0.4f, 0.3f), cz + R(-1f, 1f)),
                        new Vector3(depth * R(0.4f, 0.8f), 0.35f, cw * R(0.5f, 0.9f)), mat, new Vector3(R(-12f, 12f), 0f, R(-12f, 12f)), false);
                for (int r = 0; r < rng.Next(0, 4); r++)
                    Box("Rebar", b, new Vector3(side * (face + R(1f, depth - 1f)), h + R(0.4f, 1.4f), cz + R(-cw / 3f, cw / 3f)),
                        new Vector3(0.07f, R(1f, 3f), 0.07f), mRust, new Vector3(R(-25f, 25f), 0f, R(-25f, 25f)), false);
                Windows(b, side, face, cz, cw, h);
            }

            // ground-floor storefront + sagging awning
            if (Chance(0.65f))
            {
                Box("Storefront", b, new Vector3(side * (face - 0.03f), 1.7f, zc), new Vector3(0.12f, 3.2f, len * 0.6f), mWindow, null, false);
                if (Chance(0.6f))
                    Box("Awning", b, new Vector3(side * (face - 0.9f), 3.5f, zc + R(-1f, 1f)), new Vector3(1.8f, 0.07f, len * R(0.3f, 0.6f)),
                        mRust, new Vector3(0f, 0f, side * R(8f, 25f)), false);
            }

            // vines climbing / hanging on the facade
            int vines = rng.Next(2, 7);
            for (int v = 0; v < vines; v++)
            {
                float vh = R(3f, 11f);
                float top = R(vh, Mathf.Max(vh, minH * 0.9f));
                Box("Vine", b, new Vector3(side * (face - 0.09f - v * 0.004f), top - vh * 0.5f, R(z0 + 1f, z1 - 1f)),
                    new Vector3(0.1f, vh, R(0.5f, 2.2f)), Chance(0.5f) ? mVine : mMossDark, null, false);
            }
            // moss creeping at the base
            Box("BaseMoss", b, new Vector3(side * (face - 0.08f), R(0.4f, 1.2f), zc), new Vector3(0.08f, R(0.8f, 2.4f), len * R(0.3f, 0.9f)), mMoss, null, false);
        }

        static void Windows(Transform b, float side, float face, float cz, float cw, float h)
        {
            float x = side * (face - 0.04f);
            for (float y = 4.8f; y < h - 1.6f; y += 3.4f)
            for (float z = cz - cw * 0.5f + 1.4f; z < cz + cw * 0.5f - 1.2f; z += 3f)
            {
                if (Chance(0.12f)) continue;
                Box("Window", b, new Vector3(x, y, z + 0.65f), new Vector3(0.1f, 1.9f, 1.3f), mWindow, null, false);
            }
        }

        static void BuildSkyline(Transform env)
        {
            var root = Group("Skyline", env);
            // gutted high-rises closing off the end of the street and rising behind the blocks
            for (int i = 0; i < 9; i++)
                SkeletonTower(root, new Vector3(R(-34f, 34f), 0f, R(140f, 200f)), R(14f, 24f), R(12f, 20f), R(45f, 95f), mFar);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++)
                    SkeletonTower(root, new Vector3(side * R(40f, 70f), 0f, R(-10f, 150f)), R(14f, 22f), R(12f, 20f), R(40f, 75f), mFar);
            for (int i = 0; i < 30; i++)
            {
                float x = R(-100f, 100f), z = R(150f, 280f), h = R(25f, 95f), w = R(10f, 28f);
                NoShadow(Box("Far", root, new Vector3(x, h * 0.5f, z), new Vector3(w, h, R(10f, 25f)), mFar, null, false));
                if (Chance(0.6f))
                    NoShadow(Box("FarTop", root, new Vector3(x + R(-w / 3f, w / 3f), h + 3f, z), new Vector3(w * R(0.2f, 0.5f), 6f, 8f), mFar,
                        new Vector3(0f, 0f, R(-15f, 15f)), false));
            }
            foreach (float side in new[] { -1f, 1f })
            for (float z = -40f; z < 240f; z += R(12f, 22f))
            {
                float h = R(20f, 70f);
                NoShadow(Box("Backdrop", root, new Vector3(side * R(38f, 75f), h * 0.5f, z), new Vector3(R(12f, 25f), h, R(12f, 20f)), mFar, null, false));
            }
        }

        static void BuildBridge(Transform env) => BuildOverpass(env);

        // ============================================================ props

        static void BuildStreetProps(Transform env)
        {
            var g = Group("Props", env);

            // traffic light reaching over the road (like the reference shot)
            var tl = Group("TrafficLight", g);
            tl.localPosition = new Vector3(6.8f, 0.15f, 22f);
            Cyl("Pole", tl, new Vector3(0f, 3.3f, 0f), new Vector3(0.2f, 3.3f, 0.2f), mMetal);
            Box("Arm", tl, new Vector3(-3f, 6.3f, 0f), new Vector3(6f, 0.16f, 0.16f), mMetal, null, false);
            Box("Signal", tl, new Vector3(-5.4f, 5.55f, 0f), new Vector3(0.48f, 1.25f, 0.42f), mMetalDark, null, false);
            for (int i = 0; i < 3; i++)
                Cyl("Lens", tl, new Vector3(-5.4f, 5.95f - i * 0.4f, -0.22f), new Vector3(0.26f, 0.03f, 0.26f), mLens, new Vector3(90f, 0f, 0f), false);
            for (int i = 0; i < 7; i++)
            {
                float vh = R(0.5f, 2.4f);
                Box("ArmVine", tl, new Vector3(R(-5.8f, -0.3f), 6.25f - vh * 0.5f, R(-0.05f, 0.05f)), new Vector3(R(0.12f, 0.35f), vh, 0.06f), mVine, null, false);
            }
            Box("PoleVine", tl, new Vector3(0f, 1.8f, -0.12f), new Vector3(0.24f, 3.4f, 0.06f), mVine, null, false);

            // bent street lamps
            float[] lampZ = { 6f, 32f, 54f, 86f, 112f };
            for (int i = 0; i < lampZ.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var lamp = Group("StreetLamp", g);
                lamp.localPosition = new Vector3(side * 7f, 0.15f, lampZ[i]);
                lamp.localRotation = Quaternion.Euler(R(-6f, 6f), 0f, side * R(0f, 18f));
                Cyl("Pole", lamp, new Vector3(0f, 3.5f, 0f), new Vector3(0.14f, 3.5f, 0.14f), mMetal);
                Box("Head", lamp, new Vector3(-side * 0.8f, 7f, 0f), new Vector3(1.8f, 0.15f, 0.35f), mMetalDark, null, false);
            }

            // abandoned cars
            Car(g, new Vector3(-3f, 0f, 14f), 18f, 0, false);
            Car(g, new Vector3(3.6f, 0f, 38f), -9f, 1, false);
            Car(g, new Vector3(-2.4f, 0f, 50f), 162f, 2, false);
            Car(g, new Vector3(3.8f, 0f, 84f), 32f, 3, true);
            Car(g, new Vector3(-4.2f, 0f, 104f), 6f, 1, false);
            Car(g, new Vector3(1.8f, 0f, 116f), -25f, 0, false);
            Car(g, new Vector3(4.2f, 0f, 60f), 190f, 2, false);

            // rubble along building bases, in the street and blocking both ends
            for (int i = 0; i < 26; i++)
            {
                float side = Chance(0.5f) ? -1f : 1f;
                float z = R(-12f, 122f);
                if (side < 0f && z > 58f && z < 82f) continue;
                if (ep0Layout && side > 0f && z > 96f && z < 124f) continue;
                Rubble(g, new Vector3(side * R(8.6f, 10.2f), 0.15f, z), R(0.8f, 2f), rng.Next(4, 10), 0.2f, 0.9f);
            }
            for (int i = 0; i < 8; i++)
                Rubble(g, new Vector3(R(-5f, 5f), 0f, R(8f, 120f)), R(0.4f, 1f), rng.Next(2, 6), 0.15f, 0.5f);
            Rubble(g, new Vector3(0f, 0f, 127f), 11f, 70, 0.8f, 3.5f);
            Rubble(g, new Vector3(0f, 0f, -17f), 11f, 60, 0.8f, 3f);

            // the big foreground chunk from the reference shot
            Box("Chunk", g, new Vector3(3.4f, 0.35f, 3.2f), new Vector3(1.6f, 0.9f, 1.2f), mConcrete[0], new Vector3(8f, 30f, -12f));
            Box("FallenSign", g, new Vector3(-4.5f, 0.12f, 27f), new Vector3(2.6f, 0.08f, 1.2f), mRust, new Vector3(4f, 25f, 3f), false);
        }


        static void Rubble(Transform parent, Vector3 center, float radius, int count, float minSize, float maxSize)
        {
            var g = Group("Rubble", parent);
            g.localPosition = center;
            for (int i = 0; i < count; i++)
            {
                float s = R(minSize, maxSize);
                var p = new Vector3(R(-radius, radius), s * R(0.2f, 0.45f), R(-radius * 0.6f, radius * 0.6f));
                Box("Debris", g, p, new Vector3(s * R(0.6f, 1.4f), s * R(0.4f, 0.9f), s * R(0.6f, 1.4f)),
                    mConcrete[rng.Next(mConcrete.Length)], new Vector3(R(-25f, 25f), R(0f, 360f), R(-25f, 25f)), s > 0.7f);
            }
        }

        // ============================================================ vegetation

        static void BuildVegetation(Transform env)
        {
            var g = Group("Vegetation", env);
            // street trees that grew wild in the old tree pits
            var trees = new[] { new Vector2(-8.2f, 11f), new Vector2(8.6f, 33f), new Vector2(-8.4f, 47f), new Vector2(8.3f, 63f), new Vector2(8.2f, 100f), new Vector2(-8.3f, 112f) };
            for (int i = 0; i < trees.Length; i++)
            {
                var t = trees[i];
                var pos = new Vector3(t.x, GroundY(t.x), t.y);
                Tree(g, pos, R(7f, 9.5f), i == 3 ? 1 : 0);
                Decal(g, mDecalMoss, t.x, t.y, 1.6f, 1.6f, R(0f, 360f));
                for (int k = 0; k < 5; k++)
                    GrassTuft(g, pos + new Vector3(R(-0.7f, 0.7f), 0f, R(-0.7f, 0.7f)), Chance(0.3f) ? mGrassDry : mGrass, rng.Next(5, 9));
            }

            for (int i = 0; i < 34; i++)
            {
                float side = Chance(0.5f) ? -1f : 1f;
                float x = side * R(9.4f, 10.2f), z = R(-12f, 122f);
                if (ep0Layout && side > 0f && z > 102f && z < 113f) continue;
                Bush(g, new Vector3(x, GroundY(x), z), R(0.9f, 1.9f));
            }

            // weeds: thick along the building bases and the gutters, scattered through the cracks
            for (int i = 0; i < 260; i++)
            {
                float side = Chance(0.5f) ? -1f : 1f, roll = R(0f, 1f), x;
                if (roll < 0.35f) x = side * R(9.3f, 10.4f);
                else if (roll < 0.65f) x = side * R(5.55f, 6.0f);
                else if (roll < 0.8f) x = side * R(6.2f, 6.6f);
                else x = R(-9f, 9f);
                float z = R(-13f, 122f);
                GrassTuft(g, new Vector3(x, GroundY(x), z), Chance(0.25f) ? mGrassDry : mGrass, rng.Next(4, 9));
            }
            MergeGroup(g, "Vegetation");
        }

        // ============================================================ empty lot (fire pit area)

        static void BuildLot(Transform env)
        {
            var g = Group("EmptyLot", env);
            Box("LotGround", g, new Vector3(-18f, 0.01f, 70f), new Vector3(15f, 0.02f, 20f), mDirt, null, false);
            for (int i = 0; i < 30; i++)
                Box("LotMoss", g, new Vector3(R(-24f, -11f), 0.024f + i * 0.00003f, R(61f, 79f)), new Vector3(R(0.8f, 3f), 0.01f, R(0.8f, 3f)), mMoss,
                    new Vector3(0f, R(0f, 360f), 0f), false);
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(R(-24.5f, -11f), 0.02f, R(60.5f, 79.5f));
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-15.5f, 70f)) < 2.6f) continue;
                GrassTuft(g, p, Chance(0.5f) ? mGrassDry : mGrass, rng.Next(5, 9));
            }

            // broken back wall of the lot
            for (float z = 60.5f; z < 80f; z += 1.6f)
                Box("BackWall", g, new Vector3(-25.2f, R(0.6f, 2.2f), z), new Vector3(0.5f, R(1.2f, 4.4f), 1.6f), mConcrete[4]);
            Rubble(g, new Vector3(-23f, 0f, 63f), 1.5f, 8, 0.3f, 1.1f);
            Rubble(g, new Vector3(-22.5f, 0f, 77f), 1.5f, 8, 0.3f, 1.1f);
            DeadTree(g, new Vector3(-21f, 0f, 74.5f), 6.2f);
            DeadTree(g, new Vector3(-19.5f, 0f, 63.5f), 4.8f);
        }

        static void BuildBounds(Transform env)
        {
            var g = Group("Bounds", env);
            void Wall(Vector3 pos, Vector3 size)
            {
                var w = new GameObject("InvisibleWall");
                w.transform.SetParent(g, false);
                w.transform.localPosition = pos;
                w.isStatic = true;
                w.AddComponent<BoxCollider>().size = size;
            }
            if (ep0Layout)
            {
                Wall(new Vector3(11.2f, 15f, 34.5f), new Vector3(1f, 30f, 129f));
                Wall(new Vector3(11.2f, 15f, 130.5f), new Vector3(1f, 30f, 19f));
            }
            else Wall(new Vector3(11.2f, 15f, 55f), new Vector3(1f, 30f, 170f));
            Wall(new Vector3(-11.2f, 15f, 22.5f), new Vector3(1f, 30f, 75f));
            Wall(new Vector3(-11.2f, 15f, 105.5f), new Vector3(1f, 30f, 51f));
            Wall(new Vector3(-26f, 15f, 70f), new Vector3(1f, 30f, 21f));
            Wall(new Vector3(-18.5f, 15f, 59.6f), new Vector3(15f, 30f, 0.8f));
            Wall(new Vector3(-18.5f, 15f, 80.4f), new Vector3(15f, 30f, 0.8f));
            Wall(new Vector3(0f, 15f, -13.5f), new Vector3(24f, 30f, 1f));
            Wall(new Vector3(0f, 15f, 123f), new Vector3(24f, 30f, 1f));
        }

        // ============================================================ fire pit

        static FirePit BuildFirePit(Vector3 pos)
        {
            var root = new GameObject("FirePit");
            root.transform.position = pos;
            var t = root.transform;

            Cyl("Clearing", t, new Vector3(0f, 0.025f, 0f), new Vector3(3.4f, 0.01f, 3.4f), mDirt, null, false);

            var marker = new GameObject("Marker").transform;
            marker.SetParent(t, false);
            Cyl("OldAsh", marker, new Vector3(0f, 0.04f, 0f), new Vector3(1.1f, 0.005f, 1.1f), mAsh, null, false);
            var glint = Sphere("Glint", marker, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.18f, mGlint, null, false);
            glint.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            glint.AddComponent<GlintBob>();

            var built = new GameObject("Built").transform;
            built.SetParent(t, false);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Sphere("RingStone", built, new Vector3(Mathf.Cos(a) * 0.6f, 0.08f, Mathf.Sin(a) * 0.6f), new Vector3(0.28f, 0.18f, 0.24f), mStone,
                    new Vector3(0f, R(0f, 360f), 0f), false);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                const float tilt = 28f * Mathf.Deg2Rad;
                var dir = new Vector3(-Mathf.Cos(a) * Mathf.Sin(tilt), Mathf.Cos(tilt), -Mathf.Sin(a) * Mathf.Sin(tilt));
                var basePos = new Vector3(Mathf.Cos(a) * 0.36f, 0.02f, Mathf.Sin(a) * 0.36f);
                Cyl("TeepeeStick", built, basePos + dir * 0.42f, new Vector3(0.05f, 0.42f, 0.05f), mStick,
                    Quaternion.FromToRotation(Vector3.up, dir).eulerAngles, false);
            }
            GrassTuft(built, new Vector3(0f, 0.02f, 0f), mGrassDry, 8);

            var smoke = Particles("Smoke", t, new Vector3(0f, 0.35f, 0f), pSmoke,
                new Vector2(3f, 5f), new Vector2(0.45f, 0.9f), new Vector2(0.4f, 0.9f), 12f, 0.25f, 300, -0.02f,
                Grad(new Color(0.4f, 0.38f, 0.36f), 0.0f, 0.5f, 0f), 2.8f);
            var fire = Particles("Fire", t, new Vector3(0f, 0.15f, 0f), pFire,
                new Vector2(0.45f, 0.85f), new Vector2(0.6f, 1.2f), new Vector2(0.35f, 0.65f), 9f, 0.22f, 200, -0.15f,
                FireGrad(), 0.25f);
            var embers = Particles("Embers", t, new Vector3(0f, 0.3f, 0f), pEmber,
                new Vector2(1.2f, 2.6f), new Vector2(1.2f, 2.6f), new Vector2(0.03f, 0.065f), 28f, 0.3f, 80, -0.05f,
                Grad(new Color(1f, 0.6f, 0.25f), 1f, 1f, 0f), 0.6f);

            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(t, false);
            lgo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.22f);
            light.range = 11f;
            light.intensity = 0f;
            light.shadows = LightShadows.Soft;
            lgo.AddComponent<FireFlicker>();

            var fp = root.AddComponent<FirePit>();
            fp.marker = marker.gameObject;
            fp.builtVisual = built.gameObject;
            fp.smoke = smoke;
            fp.fire = fire;
            fp.embers = embers;
            fp.fireLight = light;
            return fp;
        }

        static Gradient Grad(Color c, float a0, float aMid, float a1)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(aMid, 0.25f), new GradientAlphaKey(a1, 1f) });
            return g;
        }

        static Gradient FireGrad()
        {
            var g = new Gradient();
            g.SetKeys(new[]
                {
                    new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f),
                    new GradientColorKey(new Color(1f, 0.5f, 0.12f), 0.45f),
                    new GradientColorKey(new Color(0.6f, 0.12f, 0.03f), 1f),
                },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static ParticleSystem Particles(string name, Transform parent, Vector3 pos, Material mat, Vector2 life, Vector2 speed, Vector2 size,
            float coneAngle, float radius, int max, float gravity, Gradient color, float endSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // cone emits along +Z → world up
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Color.white;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = coneAngle;
            sh.radius = radius;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.6f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        // ============================================================ pickups

        static void BuildPickups()
        {
            var root = new GameObject("Pickups").transform;
            var sticks = new[] { new Vector2(-7.4f, 10.2f), new Vector2(-6.6f, 14.5f), new Vector2(7.9f, 32.4f), new Vector2(2.8f, 26f), new Vector2(-8f, 46.2f), new Vector2(8.6f, 61.6f), new Vector2(-1.6f, 40f), new Vector2(-19f, 73.5f) };
            var grass = new[] { new Vector2(-3.8f, 6.5f), new Vector2(7.8f, 21f), new Vector2(-8.6f, 30f), new Vector2(4f, 47f), new Vector2(-13f, 64f) };
            var stones = new[] { new Vector2(2.4f, 8.5f), new Vector2(-3.2f, 20.5f), new Vector2(6.8f, 44f), new Vector2(-6f, 56f), new Vector2(-21.5f, 66f) };
            foreach (var p in sticks) MakePickup(root, ItemIds.Stick, p);
            foreach (var p in grass) MakePickup(root, ItemIds.Grass, p);
            foreach (var p in stones) MakePickup(root, ItemIds.Stone, p);
        }

        static void MakePickup(Transform root, string id, Vector2 xz)
        {
            float y = xz.x < -10.5f ? 0.02f : GroundY(xz.x);
            var go = new GameObject("Pickup_" + id);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(xz.x, y, xz.y);
            go.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
            var t = go.transform;
            switch (id)
            {
                case ItemIds.Stick:
                    Cyl("Stick", t, new Vector3(0f, 0.05f, 0f), new Vector3(0.06f, 0.45f, 0.06f), mStick, new Vector3(0f, 0f, 88f), false);
                    Cyl("Twig", t, new Vector3(0.14f, 0.07f, 0.08f), new Vector3(0.03f, 0.15f, 0.03f), mStick, new Vector3(0f, 40f, 60f), false);
                    break;
                case ItemIds.Grass:
                    for (int i = 0; i < 9; i++)
                        Box("Blade", t, new Vector3(R(-0.1f, 0.1f), 0.16f, R(-0.1f, 0.1f)), new Vector3(0.035f, 0.34f, 0.035f), mGrassDry,
                            new Vector3(R(-28f, 28f), R(0f, 180f), R(-28f, 28f)), false);
                    break;
                default:
                    Sphere("Stone", t, new Vector3(0f, 0.09f, 0f), new Vector3(0.32f, 0.19f, 0.27f), mStone, null, false);
                    break;
            }
            var glint = Sphere("Glint", t, new Vector3(0f, 0.65f, 0f), Vector3.one * 0.14f, mGlint, null, false);
            glint.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            glint.AddComponent<GlintBob>();
            var p = go.AddComponent<Pickup>();
            p.itemId = id;
        }

        // ============================================================ player + camera + systems

        static PlayerController BuildPlayer(Vector3 pos)
        {
            var player = new GameObject("Player");
            player.transform.position = pos;
            player.layer = IgnoreRaycast;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;

            // faceless black survivor built from procedural meshes
            if (!AssetDatabase.IsValidFolder(Gen + "/Meshes")) AssetDatabase.CreateFolder(Gen, "Meshes");
            var rig = MannequinBuilder.Build(player.transform, $"{Gen}/Meshes", mBlack, mCanvas, mStrap, mBark, IgnoreRaycast);

            var pc = player.AddComponent<PlayerController>();
            pc.model = rig.model;
            pc.hips = rig.hips;
            pc.torso = rig.torso;
            pc.head = rig.head;
            pc.thighL = rig.thighL;
            pc.thighR = rig.thighR;
            pc.kneeL = rig.kneeL;
            pc.kneeR = rig.kneeR;
            pc.ankleL = rig.ankleL;
            pc.ankleR = rig.ankleR;
            pc.shoulderL = rig.shoulderL;
            pc.shoulderR = rig.shoulderR;
            pc.elbowL = rig.elbowL;
            pc.elbowR = rig.elbowR;
            pc.staffRoot = rig.staffRoot;
            pc.backpackGear = rig.backpackGear;
            pc.staffGear = rig.staffGear;
            player.AddComponent<Inventory>();
            player.AddComponent<Interactor>();
            player.AddComponent<Warmth>();
            return pc;
        }

        static ThirdPersonCamera BuildCamera(Transform target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var tpc = go.AddComponent<ThirdPersonCamera>();
            tpc.target = target;
            tpc.yaw = 0f;
            tpc.pitch = 6f;
            var rot = Quaternion.Euler(tpc.pitch, tpc.yaw, 0f);
            go.transform.SetPositionAndRotation(target.position + Vector3.up * tpc.height + rot * Vector3.back * tpc.distance, rot);
            return tpc;
        }

        static void BuildSystems(Light sun, PlayerController player, ThirdPersonCamera cam, FirePit fire)
        {
            var sys = new GameObject("GameSystems");
            var interactor = player.GetComponent<Interactor>();
            var warmth = player.GetComponent<Warmth>();

            var audioGo = new GameObject("ProceduralAudio", typeof(AudioSource));
            audioGo.transform.SetParent(sys.transform, false);
            var sound = audioGo.AddComponent<ProceduralAudio>();
            fire.sound = sound;

            var hud = sys.AddComponent<HUD>();
            hud.interactor = interactor;
            hud.warmth = warmth;

            var quest = sys.AddComponent<QuestManager>();
            quest.inventory = player.GetComponent<Inventory>();
            quest.firePit = fire;
            quest.hud = hud;

            var dir = sys.AddComponent<GameDirector>();
            dir.sun = sun;
            dir.player = player;
            dir.interactor = interactor;
            dir.warmth = warmth;
            dir.cam = cam;
            dir.hud = hud;
            dir.quest = quest;
            dir.firePit = fire;
            dir.sound = sound;
            quest.director = dir;
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "First Fire";
            PlayerSettings.companyName = "FanMadePrototype";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
        }
    }
}
