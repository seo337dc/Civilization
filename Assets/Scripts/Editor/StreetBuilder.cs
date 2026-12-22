using UnityEngine;

namespace CivEditor
{
    /// <summary>The dead street all outdoor scenes share: buildings, skyline, props, plants, the empty lot and the invisible walls.</summary>
    public static partial class EP1SceneBuilder
    {
        /// <summary>EP.0 layout: leaves the right-hand lot z 98-122 empty for the supermarket.</summary>
        static bool ep0Layout;

        /// <summary>Builds the whole street. EP.0 leaves room for the supermarket; EP.1 has the open lot with the fire pit.</summary>
        static Transform BuildStreet(bool ep0, bool lot)
        {
            ep0Layout = ep0;
            var env = new GameObject("Environment").transform;
            BuildRoad(env);
            BuildBuildings(env);
            BuildSkyline(env);
            BuildOverpass(env);
            BuildStreetProps(env);
            BuildVegetation(env);
            if (lot) BuildLot(env);
            BuildBounds(env);
            return env;
        }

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
            // litter blown against the kerbs and building bases
            for (int i = 0; i < 18; i++)
            {
                float lx = (Chance(0.5f) ? -1f : 1f) * R(6.9f, 9.6f);
                Litter(g, new Vector3(lx, GroundY(lx), R(-8f, 124f)), R(0.4f, 0.9f), rng.Next(3, 8));
            }
            Rubble(g, new Vector3(0f, 0f, 127f), 11f, 70, 0.8f, 3.5f);
            Rubble(g, new Vector3(0f, 0f, -17f), 11f, 60, 0.8f, 3f);

            // the big foreground chunk from the reference shot
            Box("Chunk", g, new Vector3(3.4f, 0.35f, 3.2f), new Vector3(1.6f, 0.9f, 1.2f), mConcrete[0], new Vector3(8f, 30f, -12f));
            Box("FallenSign", g, new Vector3(-4.5f, 0.12f, 27f), new Vector3(2.6f, 0.08f, 1.2f), mRust, new Vector3(4f, 25f, 3f), false);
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
    }
}
