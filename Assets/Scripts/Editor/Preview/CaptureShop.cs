using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CivEditor
{
    public static class CaptureShop
    {
        static void Shot(Camera cam, Vector3 pos, Vector3 look, string path)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Builds/Screens");
            EditorSceneManager.OpenScene("Assets/Scenes/EP0_Awakening.unity");
            DynamicGI.UpdateEnvironment();
            var pc = Object.FindAnyObjectByType<Civ.PlayerController>();
            if (pc) pc.transform.position = new Vector3(0f, -50f, 0f);
            var cam = Camera.main;
            foreach (var w in Object.FindObjectsByType<Civ.WorldText>()) w.SendMessage("Start");
            Shot(cam, new Vector3(2f, 1.8f, 58f), new Vector3(-10.5f, 4f, 70f), "Builds/Screens/shop_0_front.png");
            Shot(cam, new Vector3(-4f, 1.7f, 74f), new Vector3(-10.5f, 2.6f, 66f), "Builds/Screens/shop_1_close.png");
            Shot(cam, new Vector3(-12f, 1.6f, 69.6f), new Vector3(-22f, 1.2f, 73f), "Builds/Screens/shop_2_inside.png");
            Shot(cam, new Vector3(-21f, 1.7f, 62f), new Vector3(-14f, 1f, 74f), "Builds/Screens/shop_3_inside2.png");
            Shot(cam, new Vector3(-17f, 1.5f, 76f), new Vector3(-20.5f, 1f, 75.5f), "Builds/Screens/shop_4_counter.png");
            Shot(cam, new Vector3(-2f, 1.8f, 96f), new Vector3(10.5f, 5f, 112f), "Builds/Screens/mart_0_front.png");
            Shot(cam, new Vector3(12f, 1.7f, 107.5f), new Vector3(26f, 1.4f, 112f), "Builds/Screens/mart_1_inside.png");
            Shot(cam, new Vector3(30f, 1.7f, 120f), new Vector3(18f, 1.2f, 104f), "Builds/Screens/mart_2_inside2.png");
            Shot(cam, new Vector3(21.7f, 0.75f, 118.7f), new Vector3(21.4f, 0.05f, 119.4f), "Builds/Screens/mart_3_knife.png");
            Shot(cam, new Vector3(22.2f, 1.5f, 117.9f), new Vector3(23.3f, 0.45f, 119.3f), "Builds/Screens/mart_4_paper.png");
            Shot(cam, new Vector3(-1f, 1.4f, 8f), new Vector3(4f, 0.3f, 16f), "Builds/Screens/street_rubble.png");
            Debug.Log("[Civ] shop shots");
        }
    }
}
