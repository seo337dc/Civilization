using UnityEditor.SceneManagement;
using UnityEngine;
namespace CivEditor
{
    public static class CaptureItems
    {
        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Builds/Screens");
            EditorSceneManager.OpenScene("Assets/Scenes/EP0_Awakening.unity");
            var show = Object.FindAnyObjectByType<Civ.ItemShowcase>();
            var cam = show.stageCam;
            foreach (Transform item in show.pivot)
            {
                foreach (Transform o in show.pivot) o.gameObject.SetActive(o == item);
                var rs = item.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float radius = b.extents.magnitude, dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.92f;
                cam.nearClipPlane = 0.01f; cam.farClipPlane = dist + radius * 3f;
                show.pivot.localRotation = Quaternion.Euler(0f, -35f, 0f);
                cam.transform.position = show.pivot.position + new Vector3(0f, radius * 0.25f, -dist);
                cam.transform.LookAt(show.pivot.position);
                var rt = new RenderTexture(750, 400, 24);
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(750, 400, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 750, 400), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes($"Builds/Screens/item_{item.name}.png", tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null;
            }
            Debug.Log("[Civ] item shots");
        }
    }
}
