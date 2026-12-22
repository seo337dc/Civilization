using UnityEngine;

namespace Civ
{
    /// <summary>Everything EP.0 hands to EP.1: the bag on his back, what is in it, and the record pages written in the mart.
    /// Coming from EP.0 the record is already full and only the bag needs refilling (the inventory lives in the scene).
    /// Started on its own (testing EP.1 straight from the editor), the EP.0 pages are read back from the last saved
    /// record, or written as plain pages if there is none, so EP.1 plays exactly as it would after EP.0.
    /// Runs before everything else so the HUD sees the pages as old ones, not news.</summary>
    [DefaultExecutionOrder(-1000)]
    public class CarryOver : MonoBehaviour
    {
        public Inventory inventory;

        /// <summary>What EP.0 leaves in the bag.</summary>
        public static readonly string[] Items = { ItemIds.Salt, ItemIds.Knife };

        /// <summary>The record pages EP.0 writes, in the order they happen.</summary>
        public static readonly string[] Pages = { ItemIds.Backpack, ItemIds.Snack, ItemIds.Can, ItemIds.Salt, ItemIds.Knife };

        void Awake()
        {
            if (inventory)
            {
                inventory.HasBag = true;
                foreach (var id in Items) inventory.AddQuiet(id);
            }

            if (Journal.Entries.Count > 0) return;   // came through EP.0: the pages are already there
            var ids = System.Array.ConvertAll(Pages, id => "item_" + id);
            if (Journal.LoadSaved(ids) == ids.Length) return;
            foreach (var id in Pages)
                if (!Journal.Has("item_" + id))
                    Journal.Add("item_" + id, ItemIds.DisplayName(id), ItemIds.Header(id),
                        new[] { $"<color=#a8a8a8>{ItemIds.Describe(id)}</color>" }, null);
            Journal.Entries.Sort((a, b) => System.Array.IndexOf(ids, a.id).CompareTo(System.Array.IndexOf(ids, b.id)));
            Debug.Log("[Civ] EP.1 started on its own: EP.0 carried over (bag, " + string.Join(", ", Items) + ", record pages)");
        }
    }
}
