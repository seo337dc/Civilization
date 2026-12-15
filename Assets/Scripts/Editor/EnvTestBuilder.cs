using Civ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>
    /// Environment-only test scene: the street, buildings, skyline, overpass, props and plants, with the survivor to walk
    /// around and a free-fly camera. Uses its own generated-asset folder, so rebuilding it is quick and never touches
    /// the EP.0 / EP.1 scenes. Menu: Civilization/Build Environment Test Scene (Ctrl+Shift+E).
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        public const string EnvTestPath = "Assets/Scenes/EnvTest.unity";
        const string GenEnvTest = "Assets/GeneratedEnvTest";

        [MenuItem("Civilization/Build Environment Test Scene %#e", priority = 0)]
        public static void BuildEnvTestMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildEnvTest();
            EditorSceneManager.OpenScene(EnvTestPath);
        }

        /// <summary>Batch: -executeMethod CivEditor.EP1SceneBuilder.BuildEnvTest</summary>
        public static void BuildEnvTest()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Gen = GenEnvTest;
            try
            {
                rng = new System.Random(50);   // same seed as EP.0 → the same street layout
                makeStatic = true;
                if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
                AssetDatabase.CreateFolder("Assets", "GeneratedEnvTest");
                AssetDatabase.CreateFolder(Gen, "Materials");
                if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                CreateMaterials();
                var sun = BuildMorningLighting();

                var env = new GameObject("Environment").transform;
                ep0Layout = false;
                BuildGround(env);
                BuildBuildings(env);
                BuildSkyline(env);
                BuildBridge(env);
                BuildStreetProps(env);
                BuildVegetation(env);
                BuildBounds(env);

                makeStatic = false;
                var player = BuildPlayer(new Vector3(0f, 0.1f, 6f));
                player.SetStaff(true);
                var warmth = player.GetComponent<Warmth>();
                if (warmth) warmth.Paused = true;
                var cam = BuildCamera(player.transform);

                var hud = new GameObject("EnvTestHUD").AddComponent<EnvTestHUD>();
                hud.player = player;
                hud.cam = cam;
                hud.sun = sun;

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, EnvTestPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Civ] environment test scene built in {sw.Elapsed.TotalSeconds:F1}s: {EnvTestPath}");
            }
            finally
            {
                Gen = GenMain;
                makeStatic = true;
            }
        }

        /// <summary>Batch check: opens the saved test scene from disk and renders one street view.</summary>
        public static void CaptureEnvTest()
        {
            EditorSceneManager.OpenScene(EnvTestPath);
            System.IO.Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            var cam = Camera.main;
            void S(Vector3 pos, Vector3 look, string n) => Shot(cam, pos, Quaternion.LookRotation(look - pos), $"Builds/Screens/envtest_{n}.png");
            S(new Vector3(0.5f, 1.4f, 0f), new Vector3(0f, 6f, 60f), "0_street");
            S(new Vector3(-2f, 1.6f, 20f), new Vector3(-7f, 0f, 27f), "1_sidewalk");
            S(new Vector3(1f, 1.5f, 30f), new Vector3(1f, 0f, 38f), "2_asphalt");
            S(new Vector3(2f, 1.7f, 72f), new Vector3(1f, 6f, 95f), "3_bridge");
            S(new Vector3(-4f, 1.5f, 88f), new Vector3(2f, 5f, 96f), "4_under");
            S(new Vector3(5f, 1.6f, 82f), new Vector3(-4.6f, 8.6f, 91f), "5_sign");
            S(new Vector3(0.2f, 1.5f, 9.5f), new Vector3(-3f, 0.7f, 14f), "6_car");
            S(new Vector3(0.5f, 1.3f, 33.5f), new Vector3(3.6f, 0.8f, 38f), "7_car2");
            S(new Vector3(1.5f, 1.7f, 24f), new Vector3(8.6f, 4.5f, 33f), "8_trees");
            S(new Vector3(4.6f, 0.8f, 44f), new Vector3(9f, 0.3f, 51f), "9_grass");
            S(new Vector3(-1f, 1.6f, 78f), new Vector3(3.8f, 0.8f, 84f), "10_car3");
            Debug.Log("[Civ] envtest shot");
        }
    }
}
