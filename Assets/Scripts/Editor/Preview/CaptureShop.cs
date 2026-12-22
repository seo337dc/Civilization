using Civ;
using UnityEngine;

namespace CivEditor
{
    /// <summary>Shop and mart, inside and out, with their signs lit. Batch: -executeMethod CivEditor.CaptureShop.Run</summary>
    public static class CaptureShop
    {
        public static void Run()
        {
            var cam = EP1SceneBuilder.OpenForCapture(EP1SceneBuilder.EP0Path);
            var pc = Object.FindAnyObjectByType<PlayerController>();
            if (pc) pc.transform.position = new Vector3(0f, -50f, 0f);
            foreach (var w in Object.FindObjectsByType<WorldText>()) w.SendMessage("Start");   // signs build their text on Start
            void S(Vector3 pos, Vector3 look, string name) => EP1SceneBuilder.ShotAt(cam, pos, look, name);
            S(new Vector3(2f, 1.8f, 58f), new Vector3(-10.5f, 4f, 70f), "shop_0_front");
            S(new Vector3(-4f, 1.7f, 74f), new Vector3(-10.5f, 2.6f, 66f), "shop_1_close");
            S(new Vector3(-12f, 1.6f, 69.6f), new Vector3(-22f, 1.2f, 73f), "shop_2_inside");
            S(new Vector3(-21f, 1.7f, 62f), new Vector3(-14f, 1f, 74f), "shop_3_inside2");
            S(new Vector3(-17f, 1.5f, 76f), new Vector3(-20.5f, 1f, 75.5f), "shop_4_counter");
            S(new Vector3(-2f, 1.8f, 96f), new Vector3(10.5f, 5f, 112f), "mart_0_front");
            S(new Vector3(12f, 1.7f, 107.5f), new Vector3(26f, 1.4f, 112f), "mart_1_inside");
            S(new Vector3(30f, 1.7f, 120f), new Vector3(18f, 1.2f, 104f), "mart_2_inside2");
            S(new Vector3(21.7f, 0.75f, 118.7f), new Vector3(21.4f, 0.05f, 119.4f), "mart_3_knife");
            S(new Vector3(22.2f, 1.5f, 117.9f), new Vector3(23.3f, 0.45f, 119.3f), "mart_4_paper");
            S(new Vector3(-1f, 1.4f, 8f), new Vector3(4f, 0.3f, 16f), "street_rubble");
            Debug.Log("[Civ] shop shots");
        }
    }
}
