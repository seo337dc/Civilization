using Civ;
using UnityEngine;

namespace CivEditor
{
    /// <summary>Every item model framed as on its card. Batch: -executeMethod CivEditor.CaptureItems.Run</summary>
    public static class CaptureItems
    {
        public static void Run()
        {
            EP1SceneBuilder.OpenForCapture(EP1SceneBuilder.EP0Path);
            var show = Object.FindAnyObjectByType<ItemShowcase>();
            foreach (Transform item in show.pivot)
            {
                foreach (Transform o in show.pivot) o.gameObject.SetActive(o == item);
                ItemShowcase.Frame(show.stageCam, show.pivot, item);
                show.pivot.localRotation = Quaternion.Euler(0f, -35f, 0f);
                EP1SceneBuilder.Shot(show.stageCam, "item_" + item.name, 750, 400);
            }
            Debug.Log("[Civ] item shots");
        }
    }
}
