using Civ;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CivEditor
{
    /// <summary>
    /// EP.0 "깨어남": the same dead city on a misty morning. The survivor wakes on the road,
    /// finds traces of fifty empty years, and an abandoned shop with a backpack on the counter.
    /// Built as part of <see cref="EP1SceneBuilder.Build"/> (generated assets are shared).
    /// </summary>
    public static partial class EP1SceneBuilder
    {
        public const string EP0Path = "Assets/Scenes/EP0_Awakening.unity";

        // shop lot on the left side of the street (gap left by BuildBuildings)
        const float ShopX0 = -10.5f, ShopX1 = -24f, ShopZ0 = 60.2f, ShopZ1 = 79.8f, ShopH = 4.2f;
        static readonly Vector2 HoleC = new(-20.5f, 75.5f);  // collapsed ceiling, light pours in above the counter
        const float HoleHalf = 1.5f;

        static Material mShopFloor, mShopWall, mCardboard, mPoster, mPosterOld, mClockFace, mShaft, pDust;

        [MenuItem("Civilization/Build EP0 Scene")]
        public static void BuildAndOpenEP0()
        {
            Build();
            EditorSceneManager.OpenScene(EP0Path);
        }

        static void BuildEP0Scene()
        {
            rng = new System.Random(50);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            makeStatic = true;

            CreateInteriorMaterials();
            mPoster = Mat("Poster", new Color(0.74f, 0.71f, 0.6f), 0.05f);
            mPosterOld = Mat("PosterOld", new Color(0.6f, 0.58f, 0.5f), 0.05f);
            mClockFace = Mat("ClockFace", new Color(0.66f, 0.64f, 0.56f), 0.2f);
            mShaft = ParticleMat("LightShaft", null, new Color(1f, 0.9f, 0.72f, 0.05f), true);
            pDust = ParticleMat("DustParticle", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Gen}/SoftParticle.asset"), new Color(1f, 0.93f, 0.8f, 0.7f), true);

            var sun = BuildMorningLighting();

            var env = BuildStreet(ep0: true, lot: false);
            BuildShop(env);
            var mart = BuildMart(env);

            var pois = new GameObject("PointsOfInterest").transform;
            TreeCar(pois, new Vector3(2.6f, 0f, 30f));
            BusShelter(pois, new Vector3(8.6f, 0.15f, 44f));
            StreetClock(pois, new Vector3(-7.6f, 0.15f, 36f));

            makeStatic = false;
            var doorGlint = Glint(null, new Vector3(-10.1f, 2.5f, 69.6f));
            doorGlint.name = "DoorGlint";
            doorGlint.AddComponent<Waypoint>().label = "가게 입구";

            var player = BuildPlayer(new Vector3(0f, 0.1f, 6f));
            BuildBackpackProp(player);
            var cam = BuildCamera(player.transform);

            var (sys, hud, _) = SystemsRoot(player, null);
            var dir = sys.AddComponent<EP0Director>();
            dir.player = player;
            dir.interactor = hud.interactor;
            dir.cam = cam;
            dir.hud = hud;
            dir.doorGlint = doorGlint;
            dir.sun = sun;
            dir.martGlint = mart.entranceGlint;
            dir.martLights = mart.lights.ToArray();
            dir.martBeams = mart.beams.ToArray();
            dir.paperCut = mart.paperCut;
            dir.snackScene = mart.snack;
            BuildItemStage(sys, player, hud);
            dir.shopMin = new Vector2(ShopX1 + 0.2f, ShopZ0);
            dir.shopMax = new Vector2(ShopX0 - 0.4f, ShopZ1);

            SaveScene(scene, EP0Path);
            Debug.Log("[Civ] EP0 scene built: " + EP0Path);
        }

        // ============================================================ traces of fifty years

        /// <summary>An invisible anchor: the HUD marker draws its ring at this point.</summary>
        static GameObject Glint(Transform parent, Vector3 pos) => Node("Glint", parent, pos).gameObject;

        static Examine AddExamine(GameObject go, string label, float range, Vector3 glintPos, params string[] lines)
        {
            var ex = go.AddComponent<Examine>();
            ex.label = label;
            ex.lines = lines;
            ex.range = range;
            ex.glint = Glint(go.transform, glintPos);
            return ex;
        }

        static void TreeCar(Transform parent, Vector3 pos)
        {
            var root = Node("POI_TreeThroughCar", parent, pos).gameObject;
            var t = root.transform;
            Car(t, Vector3.zero, 12f, 1, false);
            // the trunk grew up through the cabin and split the roof
            var tree = Group("TreeThroughCar", t);
            Tree(tree, new Vector3(0f, 0f, -0.2f), 10.5f, 0, 0.42f);
            var tearM = mCarPaintT[1];
            Box("RoofTear", tree, new Vector3(0.55f, 1.55f, -0.3f), new Vector3(0.6f, 0.04f, 1.3f), tearM, new Vector3(0f, 12f, -35f), false);
            Box("RoofTear", tree, new Vector3(-0.55f, 1.55f, -0.1f), new Vector3(0.6f, 0.04f, 1.1f), tearM, new Vector3(0f, 12f, 38f), false);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * 360f + R(-20f, 20f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Limb(tree, new Vector3(0f, 0.25f, -0.2f), dir + Vector3.down * 0.25f, R(1.6f, 2.4f), 0.17f, 0.05f);
            }
            for (int i = 0; i < 6; i++)
                GrassTuft(tree, new Vector3(R(-1.6f, 1.6f), 0f, R(-2.6f, 2.4f)), Chance(0.4f) ? mGrassDry : mGrass, rng.Next(5, 9));
            MergeGroup(tree, "TreeCar");
            AddExamine(root, "나무가 뚫고 자란 차", 3.4f, new Vector3(0f, 2.3f, 1.6f),
                "나무가 자동차 지붕을 뚫고 자랐다.",
                "이만큼 자라려면… 몇십 년은 걸렸을 텐데.");
        }

        static void BusShelter(Transform parent, Vector3 pos)
        {
            var root = Node("POI_BusShelter", parent, pos).gameObject;
            var t = root.transform;
            Box("Roof", t, new Vector3(0.1f, 2.55f, 0f), new Vector3(1.7f, 0.1f, 3.8f), mRust, new Vector3(0f, 0f, -3f));
            foreach (float z in new[] { -1.75f, 1.75f })
            {
                Cyl("Post", t, new Vector3(0.7f, 1.25f, z), new Vector3(0.09f, 1.25f, 0.09f), mMetal);
                Box("SidePanel", t, new Vector3(0.25f, 1.3f, z), new Vector3(0.9f, 1.6f, 0.04f), mMetalDark, null, false);
            }
            Box("BackPanel", t, new Vector3(0.72f, 1.3f, 0f), new Vector3(0.05f, 1.9f, 3.5f), mMetalDark);
            Box("Bench", t, new Vector3(0.45f, 0.48f, 0f), new Vector3(0.45f, 0.06f, 2.6f), mRust, new Vector3(0f, 0f, 4f), false);
            Box("BusSign", t, new Vector3(-0.6f, 2.9f, 1.85f), new Vector3(0.05f, 0.55f, 0.55f), mMetal, new Vector3(0f, 0f, 9f), false);
            Cyl("SignPole", t, new Vector3(-0.6f, 1.6f, 1.85f), new Vector3(0.06f, 1.6f, 0.06f), mMetal, new Vector3(0f, 0f, 4f), false);
            // missing-person flyers layered on the back panel, sun-bleached
            for (int i = 0; i < 16; i++)
            {
                float z = R(-1.55f, 1.55f), y = R(0.85f, 2.05f);
                var fly = Group("Flyer", t);
                fly.localPosition = new Vector3(0.69f - i * 0.0015f, y, z);
                fly.localRotation = Quaternion.Euler(R(-9f, 9f), 0f, 0f);
                Box("Paper", fly, Vector3.zero, new Vector3(0.006f, 0.36f, 0.26f), Chance(0.5f) ? mPoster : mPosterOld, null, false);
                Box("Photo", fly, new Vector3(-0.004f, 0.06f, 0f), new Vector3(0.004f, 0.13f, 0.11f), mFar, null, false);
                Box("Text", fly, new Vector3(-0.004f, -0.1f, 0f), new Vector3(0.004f, 0.025f, 0.18f), mFar, null, false);
                if (Chance(0.4f)) Box("Torn", fly, new Vector3(-0.004f, R(-0.15f, 0.1f), R(-0.08f, 0.08f)), new Vector3(0.005f, R(0.05f, 0.12f), R(0.05f, 0.1f)), mMetalDark, new Vector3(R(0f, 40f), 0f, 0f), false);
            }
            for (int i = 0; i < 4; i++)
            {
                float vh = R(0.8f, 2.2f);
                Box("Vine", t, new Vector3(0.76f, 2.5f - vh * 0.5f, R(-1.8f, 1.8f)), new Vector3(0.05f, vh, R(0.3f, 0.7f)), mVine, null, false);
            }
            GrassTuft(t, new Vector3(0.2f, 0f, -1.2f), mGrass, 6);
            GrassTuft(t, new Vector3(0.5f, 0f, 1.3f), mGrassDry, 5);
            AddExamine(root, "버스 정류장", 3.2f, new Vector3(-0.2f, 2.1f, 0f),
                "'사람을 찾습니다'… 빛바랜 전단이 겹겹이 붙어 있다.",
                "글씨는 거의 지워졌다. 다들… 어디로 간 거지?");
        }

        static void StreetClock(Transform parent, Vector3 pos)
        {
            var root = Node("POI_StreetClock", parent, pos).gameObject;
            root.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var t = root.transform;
            Cyl("Base", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.2f, 0.45f), mMetalDark);
            Cyl("Pole", t, new Vector3(0f, 1.7f, 0f), new Vector3(0.14f, 1.5f, 0.14f), mMetalDark);
            Cyl("Housing", t, new Vector3(0f, 3.55f, 0f), new Vector3(0.95f, 0.14f, 0.95f), mRust, new Vector3(0f, 0f, 90f));
            foreach (float s in new[] { 1f, -1f })
            {
                Cyl("Face", t, new Vector3(s * 0.145f, 3.55f, 0f), new Vector3(0.8f, 0.005f, 0.8f), mClockFace, new Vector3(0f, 0f, 90f), false);
                // stopped at 4:43, hands rusted in place
                var hh = Group("HourHand", t);
                hh.localPosition = new Vector3(s * 0.155f, 3.55f, 0f);
                hh.localRotation = Quaternion.Euler(-s * (4f / 12f * 360f + 21f), 0f, 0f);
                Box("H", hh, new Vector3(0f, 0.11f, 0f), new Vector3(0.01f, 0.22f, 0.035f), mMetalDark, null, false);
                var mh = Group("MinuteHand", t);
                mh.localPosition = new Vector3(s * 0.16f, 3.55f, 0f);
                mh.localRotation = Quaternion.Euler(-s * (43f / 60f * 360f), 0f, 0f);
                Box("M", mh, new Vector3(0f, 0.16f, 0f), new Vector3(0.01f, 0.32f, 0.025f), mMetalDark, null, false);
                Box("Stain", t, new Vector3(s * 0.15f, 3.42f, R(-0.15f, 0.15f)), new Vector3(0.005f, R(0.2f, 0.4f), R(0.05f, 0.12f)), mRust, null, false);
            }
            Box("PoleVine", t, new Vector3(0.15f, 1.5f, 0f), new Vector3(0.05f, 2.4f, 0.22f), mVine, null, false);
            GrassTuft(t, new Vector3(0.3f, 0f, 0.2f), mGrass, 6);
            AddExamine(root, "멈춘 시계", 3f, new Vector3(0.6f, 2.2f, 0f),
                "시계가 멈춰 있다.",
                "바늘이 녹슬어 꼼짝도 않는다. 언제부터 이랬을까.");
        }

        // ============================================================ the backpack

        static void BuildBackpackProp(PlayerController player)
        {
            var src = player.backpackGear ? player.backpackGear.transform.Find("Backpack") : null;
            if (src == null) { Debug.LogError("[Civ] backpack node missing on the player rig"); return; }

            var prop = Object.Instantiate(src.gameObject);
            prop.name = "Backpack_Prop";
            foreach (var tr in prop.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 0;
            prop.transform.SetParent(null, false);
            prop.transform.position = new Vector3(HoleC.x, 1.05f + 0.205f, HoleC.y + 0.4f);
            prop.transform.rotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(-10f, 0f, 0f); // pocket faces the door, leaning back
            prop.isStatic = false;
            prop.AddComponent<BackpackPickup>();
        }
    }
}
