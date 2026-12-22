using System.IO;
using System.Linq;
using Civ;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CivEditor
{
    /// <summary>Preview pictures for checking the look by eye, written to Builds/Screens.
    /// Batch: -executeMethod CivEditor.EP1SceneBuilder.CaptureXxx (the scenes must have been built).</summary>
    public static partial class EP1SceneBuilder
    {
        // ============================================================ tools

        /// <summary>Opens a built scene ready for shots and returns its camera.</summary>
        internal static Camera OpenForCapture(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath);
            Directory.CreateDirectory("Builds/Screens");
            DynamicGI.UpdateEnvironment();
            var cam = Camera.main;
            // the first batch-mode render comes out unlit, so throw one away
            var rt = RenderTexture.GetTemporary(64, 64, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            return cam;
        }

        /// <summary>Renders what the camera sees now to Builds/Screens/name.png.</summary>
        internal static void Shot(Camera cam, string name, int w = 1280, int h = 720) => Sheet(cam, name, w, h, 1, null);

        internal static void ShotAt(Camera cam, Vector3 pos, Vector3 look, string name, Vector3? up = null)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, up ?? Vector3.up));
            Shot(cam, name);
        }

        /// <summary>Several pictures side by side in one file; <paramref name="pose"/> sets up each one.</summary>
        static void Sheet(Camera cam, string name, int w, int h, int count, System.Action<int> pose)
        {
            var sheet = new Texture2D(w * count, h, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            for (int i = 0; i < count; i++)
            {
                pose?.Invoke(i);
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, w, h), i * w, 0);
            }
            sheet.Apply();
            File.WriteAllBytes($"Builds/Screens/{name}.png", sheet.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(sheet);
        }

        /// <summary>A soft front fill so the black silhouette's form reads in the preview (not saved to the scene).</summary>
        static void PreviewFill(Color c, float intensity, Vector3 euler) =>
            AddLight("PreviewFill", null, Vector3.zero, LightType.Directional, c, intensity, 10f).transform.rotation = Quaternion.Euler(euler);

        // ============================================================ EP.1, city, environment test

        public static void CaptureScreens()
        {
            var cam = OpenForCapture(ScenePath);
            Shot(cam, "01_start");
            ShotAt(cam, new Vector3(-4f, 2.2f, 60f), new Vector3(-15.5f, 0.6f, 70f), "02_lot");
            cam.transform.SetPositionAndRotation(new Vector3(1.5f, 1.4f, 14f), Quaternion.Euler(-4f, -2f, 0f));
            Shot(cam, "03_street");
            cam.transform.SetPositionAndRotation(new Vector3(0f, 16f, -12f), Quaternion.Euler(18f, 0f, 0f));
            Shot(cam, "04_overview");
            Debug.Log("[Civ] screenshots written");
        }

        /// <summary>Street views for judging the buildings.</summary>
        public static void CaptureCity()
        {
            var cam = OpenForCapture(EP0Path);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            if (pc) { pc.PreviewGetUp(1f); pc.transform.position = new Vector3(0.5f, 0.05f, 16f); pc.PreviewGetUp(1f); }
            void S(Vector3 pos, Vector3 look, string n) => ShotAt(cam, pos, look, "city_" + n);
            S(new Vector3(0.5f, 1.4f, 11f), new Vector3(0.2f, 2.2f, 30f), "1_street");
            S(new Vector3(-4f, 1.7f, 20f), new Vector3(10.5f, 7f, 30f), "2_right");
            S(new Vector3(4f, 1.7f, 30f), new Vector3(-10.5f, 7f, 42f), "3_left");
            S(new Vector3(6f, 1.6f, 44f), new Vector3(10.5f, 4f, 50f), "4_close");
            S(new Vector3(0f, 2f, 80f), new Vector3(0f, 18f, 180f), "5_towers");
            S(new Vector3(-1.5f, 1.7f, 22f), new Vector3(2.6f, 3f, 30f), "6_treecar");
            Debug.Log("[Civ] city shots captured");
        }

        public static void CaptureEnvTest()
        {
            var cam = OpenForCapture(EnvTestPath);
            void S(Vector3 pos, Vector3 look, string n) => ShotAt(cam, pos, look, "envtest_" + n);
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

        // ============================================================ the survivor

        /// <summary>Contact sheet of the survivor: idle front, idle back, walk, run, jump, sitting.</summary>
        public static void CaptureCharacter()
        {
            var cam = OpenForCapture(ScenePath);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var p = pc.transform;
            p.SetPositionAndRotation(new Vector3(0f, 0f, 6f), Quaternion.identity);
            cam.fieldOfView = 40f;
            PreviewFill(new Color(0.8f, 0.85f, 1f), 0.6f, new Vector3(25f, 160f, 0f));

            void Move(float speed, float phase) => pc.PreviewPose(speed, phase, false);
            void Jump(PlayerController.JumpState state, float value) => pc.PreviewJump(state, value);
            // (pose, camera yaw, distance, look height)
            var shots = new (System.Action pose, float yaw, float dist, float height)[]
            {
                (() => Move(0f, 0f), 35f, 3.0f, 1.0f),
                (() => Move(0f, 0f), 270f, 3.0f, 1.0f),
                (() => Move(0f, 0f), 200f, 3.0f, 1.0f),
                (() => Move(pc.walkSpeed, 0.0f), 270f, 3.0f, 0.95f),    // contact
                (() => Move(pc.walkSpeed, 0.27f), 270f, 3.0f, 0.95f),   // passing
                (() => Move(pc.walkSpeed, 0.4f), 270f, 3.0f, 0.95f),    // push-off
                (() => Move(pc.runSpeed, 0.1f), 270f, 3.2f, 0.95f),
                (() => Jump(PlayerController.JumpState.Windup, 1f), 300f, 3.0f, 0.85f),
                (() => Jump(PlayerController.JumpState.Air, 4f), 300f, 3.0f, 1.0f),     // rising
                (() => Jump(PlayerController.JumpState.Air, -6f), 300f, 3.0f, 1.0f),    // falling
                (() => Jump(PlayerController.JumpState.Land, 0.8f), 300f, 3.0f, 0.8f),
                (() => pc.PreviewPose(0f, 0f, true), 35f, 2.6f, 0.55f), // sitting
            };
            Sheet(cam, "character_sheet", 320, 520, shots.Length, i =>
            {
                var s = shots[i];
                s.pose();
                Vector3 target = p.position + Vector3.up * s.height;
                Vector3 camPos = target + Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward * s.dist + Vector3.up * 0.3f;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos));
            });
            Debug.Log("[Civ] character sheet written");
        }

        /// <summary>Close-ups of both hands (relaxed left, gripping right) for checking finger shapes.</summary>
        public static void CaptureHands()
        {
            var cam = OpenForCapture(ScenePath);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.transform.SetPositionAndRotation(new Vector3(0f, 0f, 6f), Quaternion.identity);
            pc.PreviewPose(0f, 0f, false);
            cam.fieldOfView = 30f;
            PreviewFill(new Color(0.9f, 0.9f, 1f), 1.2f, new Vector3(20f, 120f, 0f));

            Transform Find(string n) => pc.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var shots = new (Transform hand, Vector3 dir, float dist)[]
            {
                (Find("HandL"), new Vector3(-1f, 0.1f, 0.3f), 0.55f),
                (Find("HandL"), new Vector3(-0.3f, 0.1f, 1f), 0.55f),
                (Find("HandR"), new Vector3(0.5f, 0.15f, 1f), 0.7f),
                (Find("HandR"), new Vector3(-0.2f, 0.4f, 1f), 0.7f),
            };
            Sheet(cam, "hands", 400, 400, shots.Length, i =>
            {
                Vector3 target = shots[i].hand.position + Vector3.down * 0.07f;
                Vector3 camPos = target + shots[i].dir.normalized * shots[i].dist;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos));
            });
            Debug.Log("[Civ] hands written");
        }

        public static void CaptureTestScene()
        {
            var cam = OpenForCapture(TestScenePath);
            ShotAt(cam, new Vector3(7f, 4.5f, -6f), new Vector3(0f, 1f, 7f), "character_test");
            Debug.Log("[Civ] test scene shot written");
        }

        /// <summary>Get-up sequence frames from five angles.</summary>
        public static void CaptureGetUp()
        {
            var cam = OpenForCapture(EP0Path);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.SetBackpack(false);
            pc.SetStaff(false);
            Vector3 p = pc.transform.position;
            float[] ts = { 0f, 0.08f, 0.17f, 0.26f, 0.35f, 0.42f, 0.47f, 0.56f, 0.65f, 0.74f, 0.82f, 0.91f };
            for (int i = 0; i < ts.Length; i++)
            {
                pc.PreviewGetUp(ts[i]);
                ShotAt(cam, p + new Vector3(-0.3f, 0.7f, 2.4f), p + new Vector3(-0.3f, 0.3f, 0f), "getup_a" + i);                      // front
                ShotAt(cam, p + new Vector3(-0.3f, 3.2f, 0.25f), p + new Vector3(-0.3f, 0f, 0f), "getup_b" + i, Vector3.forward);      // top
                ShotAt(cam, p + new Vector3(1.7f, 0.9f, 1.35f), p + Vector3.up * 0.4f, "getup_c" + i);   // same angle as the in-game wake-up camera, closer
                ShotAt(cam, p + new Vector3(2.2f, 0.6f, 0.2f), p + new Vector3(0f, 0.35f, 0.2f), "getup_d" + i);                       // side
                ShotAt(cam, p + new Vector3(-2.4f, 0.12f, 0.4f), p + new Vector3(0f, 0.3f, 0.3f), "getup_e" + i);   // ground level: shows anything sinking below the road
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

        // ============================================================ EP.0

        public static void CaptureEP0()
        {
            var cam = OpenForCapture(EP0Path);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.SetBackpack(false);
            pc.SetStaff(false);
            Vector3 p = pc.transform.position;
            void S(Vector3 pos, Vector3 look, string n) => ShotAt(cam, pos, look, "ep0_" + n);

            pc.PreviewGetUp(0f);
            S(p + new Vector3(1.6f, 3.2f, 1.4f), p + Vector3.up * 0.2f, "01_lying");
            Vector3 side = p + new Vector3(2.6f, 1.2f, 1.6f);
            pc.PreviewGetUp(0.35f, -40f);
            S(side, p + Vector3.up * 0.6f, "02_sitting");
            pc.PreviewGetUp(0.65f);
            S(side, p + Vector3.up * 0.7f, "03_kneel");
            pc.PreviewGetUp(0.85f);
            S(side, p + Vector3.up * 0.9f, "04_rising");
            pc.PreviewGetUp(1f);
            S(p + new Vector3(0.8f, 1.8f, -4f), p + new Vector3(0f, 1.6f, 14f), "05_street");

            S(new Vector3(-2f, 1.7f, 26f), new Vector3(2.6f, 2.5f, 30f), "06_treecar");
            S(new Vector3(4.5f, 1.6f, 42f), new Vector3(9.2f, 1.4f, 44f), "07_shelter");
            S(new Vector3(-4f, 2f, 33f), new Vector3(-7.6f, 3.2f, 36f), "08_clock");
            S(new Vector3(-2f, 2f, 62f), new Vector3(-10.5f, 2.2f, 69.6f), "09_shopfront");
            S(new Vector3(-12.2f, 1.7f, 68.4f), new Vector3(HoleC.x, 1.1f, HoleC.y), "10_inside");
            S(new Vector3(HoleC.x + 1.8f, 1.6f, HoleC.y - 1.2f), new Vector3(HoleC.x, 1.25f, HoleC.y + 0.4f), "11_backpack");
            S(new Vector3(4f, 2.2f, 100f), new Vector3(10.5f, 5f, 110f), "12_martfront");
            S(new Vector3(12.5f, 1.7f, 107.5f), new Vector3(26f, 1f, 111f), "13_martinside");
            S(new Vector3(21.5f, 1.5f, 108.2f), new Vector3(25.3f, 0.3f, 108.8f), "14_cans");
            S(new Vector3(27.5f, 1.6f, 105.6f), new Vector3(30.5f, 0.6f, 102.5f), "15_grain_salt");
            S(new Vector3(28f, 1.7f, 112f), new Vector3(33f, 1.2f, 109f), "16_showcase");
            S(new Vector3(18f, 1.6f, 116.2f), new Vector3(21.4f, 0.2f, 119.6f), "17_household");
            Debug.Log("[Civ] EP0 screenshots written");
        }
    }
}
