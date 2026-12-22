using System.Collections.Generic;
using Civ;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>The shared toolbox every builder uses: the random stream, primitives, nodes, lights, 3D lettering and
    /// mesh merging. All builders draw from one <see cref="rng"/> in order, so an extra call moves everything after it.</summary>
    public static partial class EP1SceneBuilder
    {
        static System.Random rng;
        static bool makeStatic = true;
        static Object meshBank;
        static int meshCount;

        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static float Rf() => (float)rng.NextDouble();
        static bool Chance(float p) => rng.NextDouble() < p;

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

        /// <summary>Empty, never static object at a local position (story spots, anchors, lights).</summary>
        static Transform Node(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Light AddLight(string name, Transform parent, Vector3 pos, LightType type, Color c, float intensity, float range)
        {
            var l = Node(name, parent, pos).gameObject.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>3D lettering (signs, labels). Reads from its -z side.</summary>
        static WorldText Lettering(string name, Transform parent, Vector3 pos, Quaternion rot, string text, float size, Color c, Material m)
        {
            var t = Node(name, parent, pos);
            t.localRotation = rot;
            var wt = t.gameObject.AddComponent<WorldText>();
            wt.text = text;
            wt.characterSize = size;
            wt.color = c;
            wt.material = m;
            return wt;
        }

        // ============================================================ meshes

        /// <summary>Saves a generated mesh as an asset. Without this (or MergeGroup) it is lost when the scene is saved.</summary>
        static void Bank(Mesh mesh)
        {
            if (meshBank == null) { AssetDatabase.CreateAsset(mesh, $"{Gen}/CityMeshes_{System.DateTime.Now.Ticks}.asset"); meshBank = mesh; }
            else AssetDatabase.AddObjectToAsset(mesh, meshBank);
        }

        static GameObject MeshObj(string n, Transform p, Mesh mesh, Material m, Vector3 pos, Quaternion rot, bool shadows = true)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.isStatic = makeStatic;
            return go;
        }

        /// <summary>Merges every renderer under root into one mesh per (material, shadow) pair. Textured materials get
        /// world-space UVs so brick/plaster run continuously across all the pieces. Colliders are kept.</summary>
        static void MergeGroup(Transform root, string label)
        {
            var groups = new Dictionary<(Material, bool), List<CombineInstance>>();
            var kill = new List<GameObject>();
            var toLocal = root.worldToLocalMatrix;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || mr.GetComponent<ParticleSystem>()) continue;
                var key = (mr.sharedMaterial, mr.shadowCastingMode != ShadowCastingMode.Off);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toLocal * mr.transform.localToWorldMatrix });
                if (mr.GetComponent<Collider>()) { Object.DestroyImmediate(mr); Object.DestroyImmediate(mf); }
                else kill.Add(mr.gameObject);
            }
            foreach (var go in kill) if (go && go.transform.childCount == 0) Object.DestroyImmediate(go);

            var toWorld = root.localToWorldMatrix;
            foreach (var kv in groups)
            {
                var (mat, shadows) = kv.Key;
                var mesh = new Mesh { name = $"{label}_{mat.name}_{meshCount++}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                if (worldUV.TryGetValue(mat, out float tile))
                {
                    var v = mesh.vertices;
                    var nrm = mesh.normals;
                    var uv = new Vector2[v.Length];
                    for (int i = 0; i < v.Length; i++)
                    {
                        Vector3 p = toWorld.MultiplyPoint3x4(v[i]);
                        Vector3 nn = toWorld.MultiplyVector(nrm[i]);
                        float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                        if (ax >= ay && ax >= az) uv[i] = new Vector2(p.z * Mathf.Sign(nn.x), p.y) / tile;
                        else if (ay >= az) uv[i] = new Vector2(p.x, p.z) / tile;
                        else uv[i] = new Vector2(-p.x * Mathf.Sign(nn.z), p.y) / tile;
                    }
                    mesh.uv = uv;
                    mesh.RecalculateTangents();
                }
                mesh.RecalculateBounds();
                Bank(mesh);

                var go = new GameObject("M_" + mat.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                go.isStatic = makeStatic;
            }
        }
    }
}
