using System.Collections.Generic;
using UnityEngine;

namespace CivEditor
{
    /// <summary>Small procedural mesh toolkit: lofted rings, tapered capsules, ribbons and rounded boxes.</summary>
    public static class MeshGen
    {
        /// <summary>An elliptical cross-section: center + two half-axis vectors. Zero-size ring = pole.</summary>
        public struct Ring
        {
            public Vector3 c, ax, az;
            public Ring(Vector3 c, Vector3 ax, Vector3 az) { this.c = c; this.ax = ax; this.az = az; }
            public static Ring Flat(Vector3 c, float rx, float rz) => new(c, new Vector3(rx, 0f, 0f), new Vector3(0f, 0f, rz));
            public bool IsPole => ax.sqrMagnitude < 1e-12f && az.sqrMagnitude < 1e-12f;
        }

        /// <summary>Skins consecutive rings into one closed, smooth-shaded surface.</summary>
        public static Mesh Loft(string name, IList<Ring> rings, int seg = 24)
        {
            var v = new List<Vector3>();
            var tris = new List<int>();
            var start = new int[rings.Count];
            for (int i = 0; i < rings.Count; i++)
            {
                start[i] = v.Count;
                var r = rings[i];
                if (r.IsPole) { v.Add(r.c); continue; }
                for (int s = 0; s < seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    v.Add(r.c + Mathf.Cos(a) * r.ax + Mathf.Sin(a) * r.az);
                }
            }

            for (int i = 0; i < rings.Count - 1; i++)
            {
                bool p0 = rings[i].IsPole, p1 = rings[i + 1].IsPole;
                if (p0 && p1) continue;
                Vector3 axis = (rings[i].c + rings[i + 1].c) * 0.5f;
                for (int s = 0; s < seg; s++)
                {
                    int s1 = (s + 1) % seg;
                    int a = p0 ? start[i] : start[i] + s;
                    int b = p0 ? start[i] : start[i] + s1;
                    int c = p1 ? start[i + 1] : start[i + 1] + s;
                    int d = p1 ? start[i + 1] : start[i + 1] + s1;
                    if (!p1) AddTri(v, tris, a, c, d, axis);
                    if (!p0) AddTri(v, tris, a, d, b, axis);
                }
            }
            return Finish(name, v, tris);
        }

        static void AddTri(List<Vector3> v, List<int> tris, int a, int b, int c, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            Vector3 centroid = (v[a] + v[b] + v[c]) / 3f;
            if (Vector3.Dot(n, centroid - inside) < 0f) (b, c) = (c, b);
            tris.Add(a); tris.Add(b); tris.Add(c);
        }

        static Mesh Finish(string name, List<Vector3> v, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Tapered capsule hanging from the origin along -Y: radius r0 at the joint, r1 at the far end.
        /// sx/sz flatten the cross-section (e.g. a mitten hand).
        /// </summary>
        public static List<Ring> TaperRings(float len, float r0, float r1, float sx = 1f, float sz = 1f, int cap = 7, int mid = 8, float bulge = 0f)
        {
            var rings = new List<Ring>();
            for (int k = 0; k <= cap; k++)
            {
                float th = Mathf.Lerp(-90f, 0f, k / (float)cap) * Mathf.Deg2Rad;
                float r = r1 * Mathf.Cos(th);
                rings.Add(Ring.Flat(new Vector3(0f, -len + r1 * Mathf.Sin(th), 0f), r * sx, r * sz));
            }
            for (int k = 1; k < mid; k++)
            {
                float t = k / (float)mid;
                float r = Mathf.Lerp(r1, r0, t) + bulge * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.5f));
                rings.Add(Ring.Flat(new Vector3(0f, Mathf.Lerp(-len, 0f, t), 0f), r * sx, r * sz));
            }
            for (int k = 0; k <= cap; k++)
            {
                float th = Mathf.Lerp(0f, 90f, k / (float)cap) * Mathf.Deg2Rad;
                float r = r0 * Mathf.Cos(th);
                if (k == cap) r = 0f;
                rings.Add(Ring.Flat(new Vector3(0f, r0 * Mathf.Sin(th), 0f), r * sx, r * sz));
            }
            rings[0] = Ring.Flat(rings[0].c, 0f, 0f);
            return rings;
        }

        public static Mesh Taper(string name, float len, float r0, float r1, float sx = 1f, float sz = 1f, float bulge = 0f) =>
            Loft(name, TaperRings(len, r0, r1, sx, sz, 7, 10, bulge));

        public static Mesh Ellipsoid(string name, Vector3 radii, int stacks = 24, int seg = 32)
        {
            var rings = new List<Ring>();
            for (int k = 0; k <= stacks; k++)
            {
                float th = Mathf.Lerp(-90f, 90f, k / (float)stacks) * Mathf.Deg2Rad;
                float c = (k == 0 || k == stacks) ? 0f : Mathf.Cos(th);
                rings.Add(Ring.Flat(new Vector3(0f, radii.y * Mathf.Sin(th), 0f), radii.x * c, radii.z * c));
            }
            return Loft(name, rings, seg);
        }

        /// <summary>Smooth body from key cross-sections (x=y height, y=rx, z=rz, w=z offset), Catmull-Rom interpolated.</summary>
        public static Mesh LoftKeys(string name, IList<Vector4> keys, int sub = 5, int seg = 28)
        {
            var rings = new List<Ring>();
            for (int i = 0; i < keys.Count - 1; i++)
            {
                Vector4 p0 = keys[Mathf.Max(i - 1, 0)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Mathf.Min(i + 2, keys.Count - 1)];
                for (int s = 0; s < sub; s++)
                {
                    float t = s / (float)sub;
                    Vector4 k = CatmullRom(p0, p1, p2, p3, t);
                    rings.Add(Ring.Flat(new Vector3(0f, k.x, k.w), Mathf.Max(k.y, 0f), Mathf.Max(k.z, 0f)));
                }
            }
            var last = keys[keys.Count - 1];
            rings.Add(Ring.Flat(new Vector3(0f, last.x, last.w), last.y, last.z));
            return Loft(name, rings, seg);
        }

        static Vector4 CatmullRom(Vector4 p0, Vector4 p1, Vector4 p2, Vector4 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Flat strap following a path. normals[i] = direction the strap's face points (away from the body).</summary>
        public static Mesh Ribbon(string name, IList<Vector3> pts, IList<Vector3> normals, float halfWidth, float halfThick, int sub = 6)
        {
            var path = new List<Vector3>();
            var nrm = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Count - 1)];
                for (int s = 0; s < sub; s++)
                {
                    float t = s / (float)sub;
                    path.Add(CatmullRom(p0, p1, p2, p3, t));
                    nrm.Add(Vector3.Slerp(normals[i], normals[i + 1], t).normalized);
                }
            }
            path.Add(pts[pts.Count - 1]);
            nrm.Add(normals[normals.Count - 1].normalized);

            var rings = new List<Ring> { new(path[0], Vector3.zero, Vector3.zero) };
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 tan = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = Vector3.ProjectOnPlane(nrm[i], tan).normalized;
                Vector3 w = Vector3.Cross(tan, n).normalized;
                rings.Add(new Ring(path[i], w * halfWidth, n * halfThick));
            }
            rings.Add(new Ring(path[path.Count - 1], Vector3.zero, Vector3.zero));
            return Loft(name, rings, 8);
        }

        /// <summary>Box with rounded edges/corners (subdivided cube pushed onto an inner box + radius).</summary>
        public static Mesh RoundedBox(string name, Vector3 size, float radius, int n = 10)
        {
            Vector3 half = size * 0.5f;
            Vector3 inner = half - Vector3.one * radius;
            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var tris = new List<int>();
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var N in normals)
            {
                Vector3 U = Mathf.Abs(N.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 V = Vector3.Cross(N, U);
                int baseIdx = v.Count;
                for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    // cluster samples toward the edges so the rounding stays smooth
                    float u = Shape(i / (float)n), w = Shape(j / (float)n);
                    Vector3 p = Vector3.Scale(N + U * u + V * w, half);
                    Vector3 ip = new(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    Vector3 d = p - ip;
                    Vector3 dir = d.sqrMagnitude > 1e-10f ? d.normalized : N;
                    v.Add(ip + dir * radius);
                    nr.Add(dir);
                }
                for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = baseIdx + j * (n + 1) + i, b = a + 1, c = a + (n + 1), d = c + 1;
                    AddTriN(v, tris, a, c, d, N);
                    AddTriN(v, tris, a, d, b, N);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(nr);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static float Shape(float t)
        {
            float x = t * 2f - 1f;
            return Mathf.Sign(x) * (1f - Mathf.Pow(1f - Mathf.Abs(x), 1.6f));
        }

        static void AddTriN(List<Vector3> v, List<int> tris, int a, int b, int c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) < 0f) (b, c) = (c, b);
            tris.Add(a); tris.Add(b); tris.Add(c);
        }
    }
}
