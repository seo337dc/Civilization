using System.Collections.Generic;
using Civ;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>Hidden stage far below the map with a close-up model of every item, filmed for the "new item" card.</summary>
    public static partial class EP1SceneBuilder
    {
        static Material mSteel, mBrass, mGlassJar, mSaltWhite, mJarLid;

        static ItemShowcase BuildItemStage(GameObject systems, PlayerController player, HUD hud)
        {
            bool prevStatic = makeStatic;
            makeStatic = false;
            mSteel = Mat("ItemSteel", new Color(0.72f, 0.73f, 0.74f), 0.82f, 1f);
            mBrass = Mat("ItemBrass", new Color(0.62f, 0.5f, 0.28f), 0.6f, 1f);
            mGlassJar = TransparentMat("ItemGlassJar", null, new Color(0.78f, 0.88f, 0.86f, 0.32f));
            mGlassJar.SetFloat("_Smoothness", 0.92f);
            mSaltWhite = Mat("ItemSalt", new Color(0.86f, 0.86f, 0.84f), 0.25f);
            mJarLid = Mat("ItemJarLid", new Color(0.42f, 0.14f, 0.1f), 0.45f, 0.6f);

            var stage = new GameObject("ItemStage").transform;
            stage.position = new Vector3(0f, -500f, 0f);
            var pivot = Group("Pivot", stage);

            var built = new List<Transform>
            {
                StageBackpack(pivot, player),
                StageKnife(pivot),
                StageSalt(pivot),
                StageStick(pivot),
                StageGrass(pivot),
                StageStone(pivot),
            };
            foreach (var item in built)
            {
                if (!item) continue;
                // centre the model on the pivot so it turns in place
                var rs = item.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    item.position -= b.center - pivot.position;
                }
                foreach (var r in rs) r.shadowCastingMode = ShadowCastingMode.Off;
                item.gameObject.SetActive(false);
            }

            // camera + its own lights (they only touch the stage layer)
            var camGo = new GameObject("StageCamera");
            camGo.transform.SetParent(stage, false);
            camGo.transform.localPosition = new Vector3(0f, 0.1f, -1.2f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.075f, 0.07f, 0.065f, 1f);
            cam.fieldOfView = 26f;
            cam.cullingMask = 1 << ItemShowcase.Layer;
            cam.enabled = false;
            void StageLight(string n, Vector3 pos, Color c, float intensity)
            {
                var go = new GameObject(n);
                go.transform.SetParent(stage, false);
                go.transform.localPosition = pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6f;
                l.color = c;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
                l.cullingMask = 1 << ItemShowcase.Layer;
            }
            StageLight("Key", new Vector3(-1.1f, 1.2f, -1.3f), new Color(1f, 0.9f, 0.76f), 4f);
            StageLight("Fill", new Vector3(1.4f, 0.2f, -1.2f), new Color(0.62f, 0.72f, 0.9f), 1.6f);
            StageLight("Rim", new Vector3(0.6f, 0.9f, 1.4f), new Color(1f, 0.85f, 0.65f), 3.2f);

            foreach (var t in stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ItemShowcase.Layer;

            var show = systems.AddComponent<ItemShowcase>();
            show.hud = hud;
            show.interactor = player.GetComponent<Interactor>();
            show.stageCam = cam;
            show.pivot = pivot;
            makeStatic = prevStatic;
            return show;
        }

        static Transform StageItem(Transform pivot, string id, Vector3 euler)
        {
            var t = Group(id, pivot);
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        // ------------------------------------------------------------ the models

        static Transform StageBackpack(Transform pivot, PlayerController player)
        {
            var src = player.backpackGear ? player.backpackGear.transform.Find("Backpack") : null;
            if (!src) return null;
            var t = StageItem(pivot, ItemIds.Backpack, new Vector3(0f, 180f, 0f));
            var copy = Object.Instantiate(src.gameObject, t, false);
            copy.name = "Backpack";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            return t;
        }

        static Transform StageKnife(Transform pivot)
        {
            var t = StageItem(pivot, ItemIds.Knife, new Vector3(0f, 0f, 24f));
            // blade: an extruded side profile, edge along the bottom, belly curving up into the point
            var blade = new[]
            {
                new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.18f, 0.006f), new Vector2(0.205f, 0.02f),
                new Vector2(0.218f, 0.038f), new Vector2(0.17f, 0.046f), new Vector2(0f, 0.046f),
            };
            var bm = Extrude("KnifeBlade", blade, 0.004f);
            Bank(bm);
            MeshObj("Blade", t, bm, mSteel, Vector3.zero, Quaternion.identity);
            Box("Bolster", t, new Vector3(-0.006f, 0.023f, 0f), new Vector3(0.012f, 0.05f, 0.014f), mSteel, null, false);
            var hm = MeshGen.RoundedBox("KnifeHandle", new Vector3(0.115f, 0.026f, 0.02f), 0.008f);
            Bank(hm);
            MeshObj("Handle", t, hm, mWoodDark, new Vector3(-0.07f, 0.02f, 0f), Quaternion.Euler(0f, 0f, -3f));
            for (int i = 0; i < 3; i++)
                foreach (float side in new[] { -1f, 1f })
                    Cyl("Rivet", t, new Vector3(-0.03f - i * 0.035f, 0.02f, side * 0.0102f), new Vector3(0.007f, 0.0008f, 0.007f), mBrass, new Vector3(90f, 0f, 0f), false);
            return t;
        }

        static Transform StageSalt(Transform pivot)
        {
            var t = StageItem(pivot, ItemIds.Salt, new Vector3(0f, 0f, 0f));
            Cyl("Salt", t, new Vector3(0f, 0.05f, 0f), new Vector3(0.082f, 0.05f, 0.082f), mSaltWhite, null, false);
            Cyl("Jar", t, new Vector3(0f, 0.065f, 0f), new Vector3(0.09f, 0.065f, 0.09f), mGlassJar, null, false);
            var sh = MeshGen.Ellipsoid("JarShoulder", new Vector3(0.045f, 0.022f, 0.045f), 12, 24);
            Bank(sh);
            MeshObj("Shoulder", t, sh, mGlassJar, new Vector3(0f, 0.13f, 0f), Quaternion.identity);
            Cyl("Neck", t, new Vector3(0f, 0.155f, 0f), new Vector3(0.066f, 0.012f, 0.066f), mGlassJar, null, false);
            Cyl("Lid", t, new Vector3(0f, 0.172f, 0f), new Vector3(0.074f, 0.012f, 0.074f), mJarLid, null, false);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                Box("LidRidge", t, new Vector3(Mathf.Cos(a) * 0.037f, 0.172f, Mathf.Sin(a) * 0.037f), new Vector3(0.003f, 0.02f, 0.004f), mJarLid,
                    new Vector3(0f, -a * Mathf.Rad2Deg, 0f), false);
            }
            Cyl("Label", t, new Vector3(0f, 0.07f, 0f), new Vector3(0.0915f, 0.032f, 0.0915f), mPaper, null, false);
            return t;
        }

        static Transform StageStick(Transform pivot)
        {
            var t = StageItem(pivot, ItemIds.Stick, new Vector3(0f, 0f, 18f));
            void L(Vector3 o, Vector3 d, float len, float r0, float r1)
            {
                var mesh = MeshGen.Taper("StickLimb", len, r0, r1);
                Bank(mesh);
                MeshObj("Limb", t, mesh, mBarkT, o, Quaternion.FromToRotation(Vector3.down, d.normalized));
            }
            L(Vector3.zero, new Vector3(1f, 0.05f, 0f), 0.55f, 0.016f, 0.009f);
            L(new Vector3(0.22f, 0.012f, 0f), new Vector3(0.7f, 0.6f, 0.2f), 0.16f, 0.007f, 0.003f);
            L(new Vector3(0.36f, 0.02f, 0f), new Vector3(0.8f, -0.4f, -0.3f), 0.11f, 0.006f, 0.003f);
            L(new Vector3(0.1f, 0.005f, 0f), new Vector3(0.6f, 0.3f, -0.6f), 0.08f, 0.005f, 0.002f);
            return t;
        }

        static Transform StageGrass(Transform pivot)
        {
            var t = StageItem(pivot, ItemIds.Grass, new Vector3(0f, 0f, 70f));
            for (int i = 0; i < 34; i++)
            {
                float l = R(0.3f, 0.42f);
                var tilt = new Vector3(R(-9f, 9f), R(0f, 180f), R(-9f, 9f));
                var q = Quaternion.Euler(tilt);
                Box("Blade", t, q * Vector3.up * (l * 0.5f - 0.12f), new Vector3(R(0.004f, 0.008f), l, R(0.001f, 0.002f)), Chance(0.25f) ? mGrass : mGrassDry, tilt, false);
            }
            Cyl("Twine", t, new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.012f, 0.05f), mStrap, null, false);
            return t;
        }

        static Transform StageStone(Transform pivot)
        {
            var t = StageItem(pivot, ItemIds.Stone, new Vector3(12f, 0f, 8f));
            var go = MeshObj("Stone", t, chunkMeshes[5], mStone, Vector3.zero, Quaternion.identity);
            go.transform.localScale = new Vector3(0.15f, 0.1f, 0.12f);
            return t;
        }

        /// <summary>Flat-shaded prism from a convex 2D outline (counter-clockwise, in x/y), thickness along z.</summary>
        static Mesh Extrude(string name, Vector2[] pts, float thick)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            float h = thick * 0.5f;
            var c = Vector2.zero;
            foreach (var p in pts) c += p;
            c /= pts.Length;
            void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 nn)
            {
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                n.Add(nn); n.Add(nn); n.Add(nn);
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            }
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Length];
                Tri(new Vector3(c.x, c.y, -h), new Vector3(b.x, b.y, -h), new Vector3(a.x, a.y, -h), Vector3.back);
                Tri(new Vector3(c.x, c.y, h), new Vector3(a.x, a.y, h), new Vector3(b.x, b.y, h), Vector3.forward);
                var side = new Vector3(b.y - a.y, a.x - b.x, 0f).normalized;
                var p0 = new Vector3(a.x, a.y, -h);
                var p1 = new Vector3(b.x, b.y, -h);
                var p2 = new Vector3(b.x, b.y, h);
                var p3 = new Vector3(a.x, a.y, h);
                Tri(p0, p1, p2, side);
                Tri(p0, p2, p3, side);
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
