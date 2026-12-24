using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>
    /// Builds the faceless black survivor from procedural meshes: one smooth torso, tapered limbs with
    /// rounded joints (so bends stay seamless), mitten hands, a big round head and a canvas backpack.
    /// Height ≈ 1.88 m, feet at y = 0.
    /// </summary>
    public static class MannequinBuilder
    {
        public class Rig
        {
            public Transform model, hips, torso, head, thighL, thighR, kneeL, kneeR, ankleL, ankleR, shoulderL, shoulderR, elbowL, elbowR, staffRoot;
            public GameObject backpackGear, staffGear;
        }

        const float HipHeight = 0.88f;
        static string meshDir;
        static readonly Dictionary<string, Mesh> cache = new();

        public static Rig Build(Transform parent, string meshFolder, Material body, Material canvas, Material strap, Material wood, int layer)
        {
            meshDir = meshFolder;
            cache.Clear();
            var rig = new Rig();

            rig.model = Node("Model", parent, Vector3.zero);
            rig.hips = Node("Hips", rig.model, new Vector3(0f, HipHeight, 0f));
            rig.torso = Node("Torso", rig.hips, Vector3.zero);
            Part("TorsoMesh", rig.torso, Torso(), body);

            // neck + head
            var neck = Node("Neck", rig.torso, new Vector3(0f, 0.555f, -0.012f));
            neck.localRotation = Quaternion.Euler(-158f, 0f, 0f); // tube points up and ~22° forward
            Part("NeckMesh", neck, Get("Neck", () => MeshGen.Taper("Neck", 0.14f, 0.047f, 0.038f)), body);
            rig.head = Node("Head", rig.torso, new Vector3(0f, 0.66f, 0.03f));
            Part("HeadMesh", rig.head, Get("Head", () => MeshGen.Ellipsoid("Head", new Vector3(0.216f, 0.224f, 0.218f))), body, new Vector3(0f, 0.2f, 0.045f));

            // arms (pivot at the shoulder ball, hanging down)
            rig.shoulderL = Arm("L", -1f, rig.torso, body, out rig.elbowL, out _);
            rig.shoulderR = Arm("R", 1f, rig.torso, body, out rig.elbowR, out var handR);

            // legs
            rig.thighL = Leg("L", -1f, rig.hips, body, out rig.kneeL, out rig.ankleL);
            rig.thighR = Leg("R", 1f, rig.hips, body, out rig.kneeR, out rig.ankleR);

            // staff held in the right hand; PlayerController keeps it upright in world space
            rig.staffRoot = Node("StaffRoot", handR, new Vector3(-0.042f, -0.075f, 0f));
            var staffMesh = Get("Staff", () => MeshGen.Taper("Staff", 1.62f, 0.017f, 0.014f));
            var staff = Part("Staff", rig.staffRoot, staffMesh, wood, new Vector3(0f, 0.66f, 0f));
            staff.transform.localRotation = Quaternion.identity;

            rig.staffGear = rig.staffRoot.gameObject;
            var gear = Node("BackpackGear", rig.torso, Vector3.zero);
            Backpack(gear, canvas, strap);
            rig.backpackGear = gear.gameObject;

            foreach (var t in parent.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            return rig;
        }

        // ------------------------------------------------------------------ body parts

        static Mesh Torso() => Get("Torso", () => MeshGen.LoftKeys("Torso", new List<Vector4>
        {
            // height, half-width, half-depth, forward offset  (relative to hips)
            new(-0.115f, 0f, 0f, -0.01f),
            new(-0.1f, 0.085f, 0.07f, -0.012f),
            new(-0.05f, 0.145f, 0.1f, -0.016f),   // hips / seat
            new(0.04f, 0.155f, 0.104f, -0.01f),
            new(0.16f, 0.13f, 0.092f, 0f),        // waist
            new(0.3f, 0.14f, 0.1f, 0.012f),       // ribs
            new(0.42f, 0.16f, 0.102f, 0.01f),     // chest
            new(0.5f, 0.165f, 0.094f, 0f),        // upper chest
            new(0.55f, 0.14f, 0.08f, -0.008f),    // shoulder slope
            new(0.585f, 0.075f, 0.055f, -0.008f),
            new(0.6f, 0f, 0f, -0.008f),
        }));

        /// <summary>A lone arm for the fire close-up: forearm hanging from the elbow along -Y, a gripping hand at its end
        /// (the fist closes around the hand's local Z) and the upper arm running straight back up toward the shoulder.
        /// Uses the same meshes as the survivor, so it looks like his own arm.</summary>
        public static Transform CloseUpArm(Transform parent, string meshFolder, Material body, string side)
        {
            meshDir = meshFolder;
            float s = side == "R" ? 1f : -1f;
            var elbow = Node("CloseUpArm" + side, parent, Vector3.zero);
            Part("Forearm" + side, elbow, Get("Forearm", () => MeshGen.Taper("Forearm", 0.255f, 0.038f, 0.029f)), body);
            var hand = Node("Hand" + side, elbow, new Vector3(0f, -0.255f, 0f));
            Hand(hand, side, s, body, grip: true);
            var upper = Node("Upper" + side, elbow, Vector3.zero);
            upper.localRotation = Quaternion.Euler(180f, 0f, 0f);
            Part("UpperArm" + side, upper, Get("UpperArm", () => MeshGen.Taper("UpperArm", 0.29f, 0.048f, 0.037f, 1f, 1f, 0.004f)), body);
            return elbow;
        }

        static Transform Arm(string side, float s, Transform torso, Material body, out Transform elbow, out Transform hand)
        {
            var shoulder = Node("Shoulder" + side, torso, new Vector3(s * 0.185f, 0.505f, -0.005f));
            Part("UpperArm" + side, shoulder, Get("UpperArm", () => MeshGen.Taper("UpperArm", 0.29f, 0.048f, 0.037f, 1f, 1f, 0.004f)), body);
            elbow = Node("Elbow" + side, shoulder, new Vector3(0f, -0.29f, 0f));
            Part("Forearm" + side, elbow, Get("Forearm", () => MeshGen.Taper("Forearm", 0.255f, 0.038f, 0.029f)), body);
            hand = Node("Hand" + side, elbow, new Vector3(0f, -0.255f, 0f));
            Hand(hand, side, s, body, grip: side == "R");
            return shoulder;
        }

        /// <summary>
        /// Palm + four two-segment fingers + thumb. The palm is thin across X (it faces the body) and
        /// wide along Z (index finger at the front). grip = fingers wrap around the staff.
        /// </summary>
        static void Hand(Transform hand, string side, float s, Material body, bool grip)
        {
            Part("Palm" + side, hand, Get("Palm", () => MeshGen.Taper("Palm", 0.085f, 0.036f, 0.04f, 0.6f, 1.2f)), body, new Vector3(0f, -0.008f, 0f));

            // curling toward the palm = rotating the finger tip toward the body centre (-s along X)
            float curl1 = grip ? 70f : 16f, curl2 = grip ? 75f : 24f;
            var fingers = new (string name, float z, float len, float r, float spread)[]
            {
                ("Index", 0.03f, 0.08f, 0.0128f, -7f),
                ("Middle", 0.01f, 0.088f, 0.013f, -2f),
                ("Ring", -0.01f, 0.082f, 0.0124f, 3f),
                ("Pinky", -0.029f, 0.064f, 0.011f, 8f),
            };
            foreach (var f in fingers)
            {
                var root = Node(f.name + side, hand, new Vector3(0f, -0.088f, f.z));
                root.localRotation = Quaternion.Euler(f.spread, 0f, -s * curl1);
                var mid = Segment(f.name + "1" + side, root, f.len * 0.55f, f.r, f.r * 0.92f, body);
                mid.localRotation = Quaternion.Euler(0f, 0f, -s * curl2);
                Segment(f.name + "2" + side, mid, f.len * 0.45f, f.r * 0.92f, f.r * 0.8f, body);
            }

            // thumb: from the front edge of the palm, angled forward and across the palm
            var thumb = Node("Thumb" + side, hand, new Vector3(-s * 0.012f, -0.022f, 0.036f));
            thumb.localRotation = Quaternion.Euler(grip ? -22f : -12f, 0f, -s * (grip ? 48f : 30f));
            var tmid = Segment("Thumb1" + side, thumb, 0.042f, 0.0145f, 0.0128f, body);
            tmid.localRotation = Quaternion.Euler(0f, 0f, -s * (grip ? 40f : 18f));
            Segment("Thumb2" + side, tmid, 0.035f, 0.0128f, 0.0108f, body);
        }

        /// <summary>A rounded finger bone hanging along -Y; returns the joint node at its tip.</summary>
        static Transform Segment(string name, Transform parent, float len, float r0, float r1, Material body)
        {
            string key = $"Seg_{len:0.000}_{r0:0.0000}_{r1:0.0000}";
            Part(name, parent, Get(key, () => MeshGen.Loft(key, MeshGen.TaperRings(len, r0, r1, 1f, 1f, 5, 3), 12)), body);
            return Node(name + "Tip", parent, new Vector3(0f, -len, 0f));
        }

        static Transform Leg(string side, float s, Transform hips, Material body, out Transform knee, out Transform ankle)
        {
            var thigh = Node("Thigh" + side, hips, new Vector3(s * 0.088f, -0.005f, -0.005f));
            Part("ThighMesh" + side, thigh, Get("Thigh", () => MeshGen.Taper("Thigh", 0.42f, 0.074f, 0.05f, 1f, 1f, 0.006f)), body);
            knee = Node("Knee" + side, thigh, new Vector3(0f, -0.42f, 0f));
            Part("Shin" + side, knee, Get("Shin", () => MeshGen.Taper("Shin", 0.395f, 0.05f, 0.034f, 1f, 1f, 0.009f)), body);
            ankle = Node("Ankle" + side, knee, new Vector3(0f, -0.395f, 0f));
            Part("Foot" + side, ankle, Get("Foot", Foot), body);
            return thigh;
        }

        static Mesh Foot()
        {
            // rings run heel → toe along +Z; ax = width (X), az = height (Y)
            var rings = new List<MeshGen.Ring>();
            var keys = new (float z, float w, float h, float y)[]
            {
                (-0.06f, 0f, 0f, -0.02f),
                (-0.055f, 0.026f, 0.025f, -0.02f),
                (-0.035f, 0.038f, 0.038f, -0.018f),
                (0.02f, 0.043f, 0.034f, -0.026f),
                (0.09f, 0.046f, 0.026f, -0.034f),
                (0.145f, 0.04f, 0.02f, -0.038f),
                (0.17f, 0.024f, 0.014f, -0.04f),
                (0.178f, 0f, 0f, -0.04f),
            };
            foreach (var k in keys)
                {
                // 1.3x wider/taller, 1.35x longer; shifted up so the sole stays at the same height
                const float s = 1.3f;
                rings.Add(new MeshGen.Ring(new Vector3(0f, k.y + k.h * (s - 1f), k.z * 1.35f), new Vector3(k.w * s, 0f, 0f), new Vector3(0f, k.h * s, 0f)));
            }
            return MeshGen.Loft("Foot", rings, 20);
        }

        static void Backpack(Transform torso, Material canvas, Material strap)
        {
            // big rounded khaki pack: dome top, front pocket, side pockets
            var pack = Node("Backpack", torso, new Vector3(0f, 0.3f, -0.2f));
            Part("PackBody", pack, Get("PackBody", () => MeshGen.RoundedBox("PackBody", new Vector3(0.33f, 0.4f, 0.2f), 0.075f)), canvas);
            Part("PackTop", pack, Get("PackTop", () => MeshGen.Ellipsoid("PackTop", new Vector3(0.158f, 0.07f, 0.095f), 14, 28)), canvas, new Vector3(0f, 0.17f, 0f));
            Part("PackSeam", pack, Get("PackSeam", () => MeshGen.Ribbon("PackSeam",
                new[] { new Vector3(-0.16f, 0.05f, -0.06f), new Vector3(-0.15f, 0.17f, -0.085f), new Vector3(0f, 0.235f, -0.08f), new Vector3(0.15f, 0.17f, -0.085f), new Vector3(0.16f, 0.05f, -0.06f) },
                new[] { new Vector3(-1f, 0f, -1f), new Vector3(-0.6f, 0.4f, -1f), new Vector3(0f, 1f, -1f), new Vector3(0.6f, 0.4f, -1f), new Vector3(1f, 0f, -1f) }, 0.006f, 0.004f)), strap);
            Part("PackPocket", pack, Get("PackPocket", () => MeshGen.RoundedBox("PackPocket", new Vector3(0.24f, 0.17f, 0.07f), 0.03f)), canvas, new Vector3(0f, -0.07f, -0.115f));
            Part("PocketFlap", pack, Get("PocketFlap", () => MeshGen.RoundedBox("PocketFlap", new Vector3(0.245f, 0.05f, 0.075f), 0.02f)), strap, new Vector3(0f, 0.005f, -0.117f));
            foreach (float s in new[] { -1f, 1f })
                Part(s < 0f ? "SidePocketL" : "SidePocketR", pack, Get("SidePocket", () => MeshGen.RoundedBox("SidePocket", new Vector3(0.05f, 0.15f, 0.12f), 0.022f)), canvas, new Vector3(s * 0.175f, -0.08f, 0f));

            foreach (float s in new[] { -1f, 1f })
            {
                // over the shoulder from the chest down into the top of the pack (torso space)
                var pts = new[]
                {
                    new Vector3(s * 0.09f, 0.24f, 0.106f),
                    new Vector3(s * 0.095f, 0.38f, 0.122f),
                    new Vector3(s * 0.105f, 0.49f, 0.108f),
                    new Vector3(s * 0.112f, 0.565f, 0.035f),
                    new Vector3(s * 0.112f, 0.56f, -0.055f),
                    new Vector3(s * 0.105f, 0.5f, -0.115f),
                };
                var nrm = new[]
                {
                    new Vector3(0f, 0f, 1f), new Vector3(0f, 0.05f, 1f), new Vector3(0f, 0.45f, 1f),
                    new Vector3(0f, 1f, 0.2f), new Vector3(0f, 1f, -0.5f), new Vector3(0f, 0.3f, -1f),
                };
                string key = s < 0f ? "StrapL" : "StrapR";
                Part(key, torso, Get(key, () => MeshGen.Ribbon(key, pts, nrm, 0.027f, 0.007f)), strap);
            }
            // chest strap
            Part("ChestStrap", torso, Get("ChestStrap", () => MeshGen.Ribbon("ChestStrap",
                new[] { new Vector3(-0.1f, 0.37f, 0.121f), new Vector3(0f, 0.372f, 0.132f), new Vector3(0.1f, 0.37f, 0.121f) },
                new[] { Vector3.forward, Vector3.forward, Vector3.forward }, 0.009f, 0.005f)), strap);
        }

        // ------------------------------------------------------------------ helpers

        static Transform Node(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3? localPos = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos ?? Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        static Mesh Get(string key, System.Func<Mesh> make)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            m = AssetDatabase.LoadAssetAtPath<Mesh>($"{meshDir}/{key}.asset"); // shared between scenes
            if (m) { cache[key] = m; return m; }
            m = make();
            AssetDatabase.CreateAsset(m, $"{meshDir}/{key}.asset");
            cache[key] = m;
            return m;
        }
    }
}
