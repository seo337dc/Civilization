using System.IO;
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

        static Material mDirt, mMoss, mMossDark, mGrass, mGrassDry, mVine,
            mRust, mMetal, mMetalDark, mBark, mBlack, mCanvas, mStrap, mStone, mStick, mFar, mAsh, mLens;
        static Material[] mConcrete;
        static Material pFire, pSmoke, pEmber, pRain, mEmberGlow;

        // ============================================================ entry points

        [MenuItem("Civilization/Build EP1 Scene")]
        public static void Build()
        {
            BeginBuild(20261214);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateMaterials();
            ConfigurePipeline();
            var sun = BuildLighting();

            BuildStreet(ep0: false, lot: true);

            makeStatic = false;
            var fire = BuildFirePit(new Vector3(-15.5f, 0f, 70f));
            BuildPickups();
            var player = BuildPlayer(new Vector3(0f, 0.1f, 0f));
            var cam = BuildCamera(player.transform);
            BuildSystems(sun, player, cam, fire);

            ConfigurePlayerSettings();
            SaveScene(scene, ScenePath);
            Debug.Log("[Civ] EP1 scene built: " + ScenePath);

            BuildCharacterTestScene();
            BuildEP0Scene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(EP0Path, true), new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
        }

        /// <summary>Clears the generated folder and every counter, so a build never depends on the one before it.</summary>
        static void BeginBuild(int seed)
        {
            rng = new System.Random(seed);
            makeStatic = true;
            decalLayer = meshCount = 0;
            if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(Gen));
            AssetDatabase.CreateFolder(Gen, "Materials");
        }

        static void SaveScene(UnityEngine.SceneManagement.Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
        }

        static void BuildExe(string[] scenes, string path, string label)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log($"[Civ] {label} RESULT: {report.summary.result} size={report.summary.totalSize}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Civilization/Build Windows Player")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath) || !File.Exists(EP0Path)) Build();
            ConfigurePlayerSettings();
            BuildExe(new[] { EP0Path, ScenePath }, "Builds/Windows/FirstFire.exe", "BUILD");
        }

        // ============================================================ materials

        static void CreateMaterials()
        {
            mDirt = Mat("Dirt", new Color(0.27f, 0.21f, 0.15f), 0.02f);
            mAsh = Mat("Ash", new Color(0.1f, 0.095f, 0.09f), 0.02f);
            mMoss = Mat("Moss", new Color(0.24f, 0.31f, 0.11f), 0.05f);
            mMossDark = Mat("MossDark", new Color(0.16f, 0.22f, 0.08f), 0.05f);
            mGrass = Mat("Grass", new Color(0.34f, 0.42f, 0.14f), 0.05f);
            mGrassDry = Mat("GrassDry", new Color(0.66f, 0.55f, 0.3f), 0.05f);
            mVine = Mat("Vine", new Color(0.18f, 0.27f, 0.09f), 0.1f);
            mRust = Mat("Rust", new Color(0.33f, 0.18f, 0.1f), 0.15f, 0.3f);
            mMetal = Mat("Metal", new Color(0.25f, 0.25f, 0.24f), 0.35f, 0.6f);
            mMetalDark = Mat("MetalDark", new Color(0.08f, 0.08f, 0.08f), 0.3f, 0.4f);
            mBark = Mat("Bark", new Color(0.17f, 0.13f, 0.1f), 0.05f);
            mBlack = Mat("SurvivorBlack", new Color(0.022f, 0.022f, 0.025f), 0.36f);
            mCanvas = Mat("PackCanvas", new Color(0.47f, 0.44f, 0.3f), 0.1f);
            mStrap = Mat("PackStrap", new Color(0.36f, 0.33f, 0.22f), 0.15f);
            mStone = Mat("Stone", new Color(0.46f, 0.45f, 0.43f), 0.15f);
            mStick = Mat("Stick", new Color(0.4f, 0.28f, 0.16f), 0.05f);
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
            CreateCityMaterials();
            CreateRoadMaterials();
            CreatePropMaterials();
            CreateDebrisMaterials();

            var soft = SoftTexture();
            pFire = ParticleMat("FireParticle", soft, new Color(1f, 0.55f, 0.2f, 1f), true);
            pEmber = ParticleMat("EmberParticle", soft, new Color(1f, 0.5f, 0.15f, 1f), true);
            pSmoke = ParticleMat("SmokeParticle", soft, new Color(0.32f, 0.3f, 0.29f, 0.55f), false);
            pRain = ParticleMat("RainParticle", soft, new Color(0.72f, 0.78f, 0.88f, 0.4f), false);
            mEmberGlow = UnlitMat("EmberGlow", new Color(1f, 0.38f, 0.08f));
        }

        // ============================================================ fire pit

        static FirePit BuildFirePit(Vector3 pos)
        {
            var t = Node("FirePit", null, pos);
            var root = t.gameObject;

            Cyl("Clearing", t, new Vector3(0f, 0.025f, 0f), new Vector3(3.4f, 0.01f, 3.4f), mDirt, null, false);

            var marker = Node("Marker", t, Vector3.zero);
            Cyl("OldAsh", marker, new Vector3(0f, 0.04f, 0f), new Vector3(1.1f, 0.005f, 1.1f), mAsh, null, false);

            var built = Node("Built", t, Vector3.zero);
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

            // fireboard beside the ring: the knife cuts a groove along it, the plough stick rubs in that groove
            var board = Node("Fireboard", built, new Vector3(1.0f, 0.03f, 0.1f));
            board.localRotation = Quaternion.Euler(0f, 12f, 0f);
            Box("Plank", board, Vector3.zero, new Vector3(0.62f, 0.045f, 0.16f), mStick, null, false);
            var groove = Box("Groove", board, new Vector3(0f, 0.024f, 0f), new Vector3(0.001f, 0.006f, 0.028f), mBlack, null, false).transform;
            var pivot = Node("PloughPivot", board, new Vector3(0f, 0.03f, 0f));
            var plough = Node("Plough", pivot, Vector3.zero);
            var axis = Quaternion.Euler(0f, 0f, -58f) * Vector3.up;
            Cyl("PloughStick", plough, axis * 0.33f, new Vector3(0.035f, 0.33f, 0.035f), mBark, new Vector3(0f, 0f, -58f), false);

            // the rubbing leaves a little heap of black dust at the end of the groove, and in it the ember
            var ember = Node("Ember", board, new Vector3(0.2f, 0.03f, 0f));
            Sphere("Dust", ember, Vector3.zero, new Vector3(0.07f, 0.025f, 0.06f), mBlack, null, false);
            Sphere("Glow", ember, new Vector3(0f, 0.01f, 0f), new Vector3(0.022f, 0.016f, 0.022f), mEmberGlow, null, false);
            AddLight("EmberLight", ember, new Vector3(0f, 0.08f, 0f), LightType.Point, new Color(1f, 0.4f, 0.12f), 0.35f, 0.8f);

            // the fist of dry grass the ember is tipped into, between the board and the ring
            var nest = Node("Nest", built, new Vector3(0.88f, 0.02f, -0.32f));
            nest.localScale = Vector3.one * 0.6f;   // a fistful, not a clump
            GrassTuft(nest, Vector3.zero, mGrassDry, 3);
            var nestGlow = Sphere("NestGlow", nest, new Vector3(0f, 0.06f, 0f), Vector3.one * 0.03f, mEmberGlow, null, false).transform;
            var nestLight = AddLight("NestLight", nest, new Vector3(0f, 0.25f, 0f), LightType.Point, new Color(1f, 0.45f, 0.15f), 0f, 1.6f);

            // thin twigs laid across the burning grass, inside the teepee
            var kindling = Node("Kindling", t, Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * 180f + R(-12f, 12f);
                Cyl("Twig", kindling, new Vector3(0f, 0.06f + i * 0.012f, 0f), new Vector3(0.018f, 0.2f, 0.018f), mStick,
                    new Vector3(0f, a, 90f + R(-8f, 8f)), false);
            }

            var smoke = Particles("Smoke", t, new Vector3(0f, 0.35f, 0f), pSmoke,
                new Vector2(3f, 5f), new Vector2(0.45f, 0.9f), new Vector2(0.4f, 0.9f), 12f, 0.25f, 300, -0.02f,
                Grad(new Color(0.4f, 0.38f, 0.36f), 0.0f, 0.5f, 0f), 2.8f);
            var fire = Particles("Fire", t, new Vector3(0f, 0.15f, 0f), pFire,
                new Vector2(0.45f, 0.85f), new Vector2(0.6f, 1.2f), new Vector2(0.35f, 0.65f), 9f, 0.22f, 200, -0.15f,
                FireGrad(), 0.25f);
            var embers = Particles("Embers", t, new Vector3(0f, 0.3f, 0f), pEmber,
                new Vector2(1.2f, 2.6f), new Vector2(1.2f, 2.6f), new Vector2(0.03f, 0.065f), 28f, 0.3f, 80, -0.05f,
                Grad(new Color(1f, 0.6f, 0.25f), 1f, 1f, 0f), 0.6f);

            var light = AddLight("FireLight", t, new Vector3(0f, 0.8f, 0f), LightType.Point, new Color(1f, 0.55f, 0.22f), 0f, 11f);
            light.shadows = LightShadows.Soft;
            light.gameObject.AddComponent<FireFlicker>();

            var fp = root.AddComponent<FirePit>();
            fp.marker = marker.gameObject;
            fp.builtVisual = built.gameObject;
            fp.groove = groove;
            fp.plough = plough.gameObject;
            var rub = root.AddComponent<FireRub>();
            rub.ploughPivot = pivot;
            fp.rub = rub;
            fp.blow = root.AddComponent<FireBlow>();
            fp.ember = ember.gameObject;
            fp.nest = nest.gameObject;
            fp.nestGlow = nestGlow;
            fp.nestLight = nestLight;
            fp.kindling = kindling.gameObject;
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

        /// <summary>Rain over the clearing for the last scene: thin streaks falling from a wide box overhead, off until then.</summary>
        static ParticleSystem BuildRain(Vector3 center)
        {
            var go = new GameObject("Rain");
            go.transform.position = center + Vector3.up * 11f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // the box emits along +Z, which now points down
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.1f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 13f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.03f);
            main.startColor = Color.white;
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 26f, 0.1f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1f;
            r.sharedMaterial = pRain;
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

        /// <summary>The object every episode's logic sits on, with its sound and HUD. No warmth meter if warmth is null.</summary>
        static (GameObject sys, HUD hud, ProceduralAudio sound) SystemsRoot(PlayerController player, Warmth warmth)
        {
            var sys = new GameObject("GameSystems");
            var audioGo = new GameObject("ProceduralAudio", typeof(AudioSource));
            audioGo.transform.SetParent(sys.transform, false);
            var hud = sys.AddComponent<HUD>();
            hud.interactor = player.GetComponent<Interactor>();
            hud.warmth = warmth;
            return (sys, hud, audioGo.AddComponent<ProceduralAudio>());
        }

        static void BuildSystems(Light sun, PlayerController player, ThirdPersonCamera cam, FirePit fire)
        {
            var warmth = player.GetComponent<Warmth>();
            var (sys, hud, sound) = SystemsRoot(player, warmth);
            fire.sound = sound;

            var quest = sys.AddComponent<QuestManager>();
            quest.inventory = player.GetComponent<Inventory>();
            sys.AddComponent<CarryOver>().inventory = quest.inventory;   // the bag, the salt, the knife and the record from EP.0
            quest.firePit = fire;
            quest.hud = hud;

            var dir = sys.AddComponent<GameDirector>();
            dir.sun = sun;
            dir.player = player;
            dir.interactor = hud.interactor;
            dir.warmth = warmth;
            dir.cam = cam;
            dir.hud = hud;
            dir.quest = quest;
            dir.firePit = fire;
            dir.sound = sound;
            dir.rain = BuildRain(fire.transform.position);
            quest.director = dir;
            BuildItemStage(sys, player, hud);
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
