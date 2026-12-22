using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    public class Inventory : MonoBehaviour
    {
        readonly Dictionary<string, int> counts = new();
        readonly List<string> order = new();
        public event Action<string, int> Changed;

        /// <summary>Set once the hero picks up the backpack. The bag window (I) only opens after that.</summary>
        public bool HasBag;

        /// <summary>Items already in the bag when the scene starts (carried over from the previous episode). Added silently.</summary>
        public string[] startItems;

        void Awake()
        {
            if (startItems == null) return;
            foreach (var id in startItems)
            {
                if (!order.Contains(id)) order.Add(id);
                counts[id] = Count(id) + 1;
            }
        }

        public int Count(string id) => counts.TryGetValue(id, out var c) ? c : 0;
        public bool Has(string id, int n) => Count(id) >= n;

        /// <summary>Items currently held, in the order they were first picked up.</summary>
        public IEnumerable<string> Held()
        {
            foreach (var id in order) if (Count(id) > 0) yield return id;
        }

        public void Add(string id, int n = 1)
        {
            if (!order.Contains(id)) order.Add(id);
            counts[id] = Count(id) + n;
            Changed?.Invoke(id, counts[id]);
        }

        public bool Remove(string id, int n)
        {
            if (!Has(id, n)) return false;
            counts[id] -= n;
            Changed?.Invoke(id, counts[id]);
            return true;
        }
    }
}
