using Civ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
                BeginBuild(50);
                if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                CreateMaterials();
                var sun = BuildMorningLighting();

                BuildStreet(ep0: false, lot: false);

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

                SaveScene(scene, EnvTestPath);
                Debug.Log($"[Civ] environment test scene built in {sw.Elapsed.TotalSeconds:F1}s: {EnvTestPath}");
            }
            finally
            {
                Gen = GenMain;
                makeStatic = true;
            }
        }
    }
}
