using System.IO;
using Civ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>Test scene for the character alone: checker ground, steps, boxes, a ramp and a ledge.</summary>
    public static partial class EP1SceneBuilder
    {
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

            var sun = SunLight(new Color(1f, 0.96f, 0.9f), 1.6f, new Vector3(42f, -35f, 0f));
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_Exposure", 1.1f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            AssetDatabase.CreateAsset(sky, $"{Gen}/Materials/TestSky.mat");
            SetSky(sun, sky, new Color(0.62f, 0.66f, 0.72f), new Color(0.5f, 0.5f, 0.5f), new Color(0.25f, 0.24f, 0.22f));
            RenderSettings.fog = false;
            Lightmapping.lightingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{Gen}/Lighting.lighting");
            AddVolume(AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Gen}/PostProcess.asset")).weight = 0.5f;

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

            SaveScene(scene, TestScenePath);
            Debug.Log("[Civ] character test scene built: " + TestScenePath);
        }

        [MenuItem("Civilization/Build Character Test Player")]
        public static void BuildCharacterTestPlayer()
        {
            if (!File.Exists(TestScenePath)) Build();
            string outDir = System.Environment.GetEnvironmentVariable("CIV_TEST_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = "Builds/CharacterTest";
            BuildExe(new[] { TestScenePath }, Path.Combine(outDir, "CharacterTest.exe"), "TEST BUILD");
        }
    }
}
